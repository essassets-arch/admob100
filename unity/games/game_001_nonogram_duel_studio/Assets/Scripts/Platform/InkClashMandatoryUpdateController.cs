using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    [Serializable]
    internal sealed class NativePlayUpdateCheckDto
    {
        public string status;
        public int installedVersionCode;
        public bool updateAvailable;
        public int availableVersionCode;
        public bool immediateAllowed;
        public bool inProgress;
    }

    /// <summary>
    /// Dual-source Mandatory Store Update Gate for InkClash:
    /// 1. Native Google Play In-App Updates (`com.google.android.play:app-update:2.1.0`) checked on launch and resume.
    /// 2. Server-side `OtaLiveOpsManager.RequiresStoreBinaryUpdate` (`minBinaryVersion`) gate.
    /// When an update is detected, forces the blocking Mandatory Update modal:
    /// - UPDATE NOW -> starts Google Play Immediate Update flow or redirects straight to Google Play Store.
    /// - CANCEL -> exits the app cleanly (no bypass).
    /// </summary>
    public sealed class InkClashMandatoryUpdateController : MonoBehaviour
    {
        public const string DefaultGameObjectName = "InkClashMandatoryUpdate";
        public const string AndroidPackageId = "com.emperorsmartsolutions.nonogramduelstudio";
        private const string NativeBridgeClass = "com.emperorsmartsolutions.nonogramduelstudio.InkClashPlayUpdateBridge";

        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
        private float _lastCheckRealtime = -999f;
        private float _lastResumeTriggerRealtime = -999f;
        private bool _playUpdateAvailable;
        private bool _serverUpdateRequired;

        public bool IsMandatoryUpdateRequired { get; private set; }
        public string RequiredVersionLabel { get; private set; } = string.Empty;
        public int AvailablePlayVersionCode { get; private set; }
        public int InstalledPlayVersionCode { get; private set; }
        public bool PlayImmediateUpdateAllowed { get; private set; }
        public bool PlayUpdateInProgress { get; private set; }

        public event Action<string> OnMandatoryUpdateRequired;
        public event Action OnMandatoryUpdateCleared;

        private void Awake()
        {
            gameObject.name = DefaultGameObjectName;
        }

        private void Start()
        {
            CheckForMandatoryUpdate(force: true);
        }

        private void Update()
        {
            while (_mainThreadQueue.TryDequeue(out Action action))
            {
                try
                {
                    action?.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[InkClash MandatoryUpdate] Main-thread callback warning: {ex.Message}");
                }
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus)
            {
                // Re-check whenever the player returns from Play Store or cancels Play's immediate update screen
                CheckForMandatoryUpdate(force: IsMandatoryUpdateRequired);
            }
        }

        public void CheckForMandatoryUpdate(bool force = false)
        {
            float now = Time.realtimeSinceStartup;
            if (!force && (now - _lastCheckRealtime) < 10f) return;
            _lastCheckRealtime = now;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass(NativeBridgeClass))
                {
                    bridge.CallStatic("checkForUpdate", gameObject.name);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash MandatoryUpdate] Native Play update check skipped: {ex.Message}");
            }
#endif
        }

        /// <summary>
        /// Invoked by `OtaLiveOpsManager` / `NonogramStudioApp` when backend `minBinaryVersion` exceeds `Application.version`.
        /// </summary>
        public void NotifyServerUpdateRequired(string minRequiredVersion)
        {
            _serverUpdateRequired = true;
            if (!string.IsNullOrWhiteSpace(minRequiredVersion))
            {
                RequiredVersionLabel = $"v{minRequiredVersion.Trim()}";
            }
            EvaluateAndRaiseMandatoryGate();
        }

        /// <summary>
        /// Native callback from `InkClashPlayUpdateBridge.java` via `UnityPlayer.UnitySendMessage`.
        /// </summary>
        public void OnNativePlayUpdateCheckResult(string jsonPayload)
        {
            _mainThreadQueue.Enqueue(() => ApplyNativeCheckJson(jsonPayload, InkClashBuildConfig.CurrentAndroidVersionCode));
        }

        public void ApplyNativeCheckJson(string jsonPayload, int installedVersionCode)
        {
            if (string.IsNullOrWhiteSpace(jsonPayload)) return;
            try
            {
                var dto = JsonUtility.FromJson<NativePlayUpdateCheckDto>(jsonPayload);
                if (dto == null) return;

                int effectiveInstalled = dto.installedVersionCode > 0
                    ? dto.installedVersionCode
                    : installedVersionCode;
                if (effectiveInstalled > 0) InstalledPlayVersionCode = effectiveInstalled;

                string status = string.IsNullOrWhiteSpace(dto.status)
                    ? string.Empty
                    : dto.status.Trim().ToLowerInvariant();

                // Never clear an active mandatory gate on offline/API errors (prevents airplane-mode bypass).
                if (status == "error") return;

                if (status == "none")
                {
                    AvailablePlayVersionCode = 0;
                    PlayImmediateUpdateAllowed = false;
                    PlayUpdateInProgress = false;
                    _playUpdateAvailable = false;
                    if (!_serverUpdateRequired) RequiredVersionLabel = string.Empty;
                    EvaluateAndRaiseMandatoryGate();
                    return;
                }

                AvailablePlayVersionCode = Math.Max(0, dto.availableVersionCode);
                PlayImmediateUpdateAllowed = dto.immediateAllowed;
                PlayUpdateInProgress = dto.inProgress;
                _playUpdateAvailable = ShouldEnforceMandatoryUpdate(
                    dto.updateAvailable || dto.inProgress || status == "available",
                    effectiveInstalled,
                    AvailablePlayVersionCode,
                    serverMinVersionFailed: false);

                if (_playUpdateAvailable && string.IsNullOrEmpty(RequiredVersionLabel))
                {
                    RequiredVersionLabel = AvailablePlayVersionCode > 0
                        ? $"Build {AvailablePlayVersionCode}"
                        : "Latest Version";
                }

                EvaluateAndRaiseMandatoryGate();

                // If Google Play already has an immediate update in progress, resume it automatically (throttled).
                float now = Time.realtimeSinceStartup;
                if (PlayUpdateInProgress && PlayImmediateUpdateAllowed && (now - _lastResumeTriggerRealtime) > 2f)
                {
                    _lastResumeTriggerRealtime = now;
                    TriggerStoreUpdate();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash MandatoryUpdate] Failed to parse Play update JSON: {ex.Message}");
            }
        }

        public void TriggerStoreUpdate()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass(NativeBridgeClass))
                {
                    bridge.CallStatic("startImmediateUpdateOrOpenPlayStore", AndroidPackageId);
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash MandatoryUpdate] Native Play update launch fallback: {ex.Message}");
            }
#endif
#if UNITY_IOS
            Application.OpenURL($"https://apps.apple.com/app/id{InkClashBuildConfig.IosAppStoreId}");
#else
            string url = BuildAndroidStoreFallbackUrl(AndroidPackageId);
            if (!string.IsNullOrEmpty(url))
            {
                Application.OpenURL(url);
            }
#endif
        }

        public void CancelAndExitApp()
        {
            Debug.Log("[InkClash MandatoryUpdate] Player selected CANCEL on mandatory update — exiting app.");
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass(NativeBridgeClass))
                {
                    bridge.CallStatic("exitApplicationCleanly");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash MandatoryUpdate] Native exit warning: {ex.Message}");
            }
#endif
            Application.Quit();
        }

        public static bool ShouldEnforceMandatoryUpdate(
            bool playUpdateReported,
            int installedVersionCode,
            int playAvailableVersionCode,
            bool serverMinVersionFailed)
        {
            if (serverMinVersionFailed) return true;
            if (!playUpdateReported) return false;
            if (playAvailableVersionCode <= 0) return true;
            return playAvailableVersionCode > installedVersionCode;
        }

        public static string BuildAndroidStoreFallbackUrl(string packageName)
        {
#if UNITY_IOS
            return string.Empty;
#else
            string pkg = string.IsNullOrWhiteSpace(packageName) ? AndroidPackageId : packageName.Trim();
            return $"https://play.google.com/store/apps/details?id={pkg}";
#endif
        }

        private void EvaluateAndRaiseMandatoryGate()
        {
            bool wasRequired = IsMandatoryUpdateRequired;
            bool required = _playUpdateAvailable || _serverUpdateRequired;
            IsMandatoryUpdateRequired = required;
            if (required)
            {
                string label = string.IsNullOrWhiteSpace(RequiredVersionLabel) ? "Latest Version" : RequiredVersionLabel;
                OnMandatoryUpdateRequired?.Invoke(label);
            }
            else if (wasRequired)
            {
                OnMandatoryUpdateCleared?.Invoke();
            }
        }
    }
}
