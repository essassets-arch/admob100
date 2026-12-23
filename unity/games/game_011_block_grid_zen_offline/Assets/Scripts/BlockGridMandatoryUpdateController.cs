using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace Emperor.BlockGridZen
{
    [Serializable]
    internal sealed class BlockGridPlayUpdateCheckDto
    {
        public bool updateAvailable;
        public int availableVersionCode;
        public bool immediateAllowed;
        public bool inProgress;
    }

    /// <summary>
    /// Dual-source Mandatory App Update (Force Update) Gate for Block Grid Zen:
    /// 1. Native Google Play In-App Updates (`com.google.android.play:app-update:2.1.0`) checked on launch and resume.
    /// 2. Server-side `minSupportedVersionCode` from ESS Master Super Admin bootstrap config.
    /// When a newer version is available, raises a non-dismissible blocking popup with:
    /// - UPDATE NOW: Starts Google Play Immediate Update flow or redirects to the Google Play Store app page.
    /// - CANCEL / EXIT: Closes the app immediately so outdated builds cannot be used.
    /// </summary>
    public sealed class BlockGridMandatoryUpdateController : MonoBehaviour
    {
        public const string DefaultGameObjectName = "BlockGridMandatoryUpdate";
        private const string NativeBridgeClass = "com.emperorsmartsolutions.block_grid_zen_offline.BlockGridPlayUpdateBridge";

        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
        private float _lastCheckRealtime = -999f;
        private bool _playUpdateAvailable;
        private bool _serverUpdateRequired;

        public bool IsMandatoryUpdateRequired { get; private set; }
        public string RequiredVersionLabel { get; private set; } = string.Empty;
        public int AvailablePlayVersionCode { get; private set; }
        public bool PlayImmediateUpdateAllowed { get; private set; }
        public bool PlayUpdateInProgress { get; private set; }

        public event Action<string> OnMandatoryUpdateRequired;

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
                    Debug.LogWarning($"[BlockGrid MandatoryUpdate] Callback warning: {ex.Message}");
                }
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus)
            {
                // Always re-check when returning from Google Play Store or dismissing Play's update overlay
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
                Debug.LogWarning($"[BlockGrid MandatoryUpdate] Native Play update check skipped: {ex.Message}");
            }
#endif
        }

        /// <summary>
        /// Called when remote bootstrap reports a higher `minSupportedVersionCode` than this build.
        /// </summary>
        public void NotifyServerUpdateRequired(int minSupportedVersionCode)
        {
            if (minSupportedVersionCode <= BlockGridBuildConfig.CurrentAndroidVersionCode)
            {
                return;
            }
            _serverUpdateRequired = true;
            RequiredVersionLabel = $"Version {minSupportedVersionCode}";
            EvaluateAndRaiseMandatoryGate();
        }

        /// <summary>
        /// Invoked by `BlockGridPlayUpdateBridge.java` via `UnityPlayer.UnitySendMessage`.
        /// </summary>
        public void OnNativePlayUpdateCheckResult(string jsonPayload)
        {
            _mainThreadQueue.Enqueue(() => ApplyNativeCheckJson(jsonPayload, BlockGridBuildConfig.CurrentAndroidVersionCode));
        }

        public void ApplyNativeCheckJson(string jsonPayload, int installedVersionCode)
        {
            if (string.IsNullOrWhiteSpace(jsonPayload)) return;
            try
            {
                var dto = JsonUtility.FromJson<BlockGridPlayUpdateCheckDto>(jsonPayload);
                if (dto == null) return;

                AvailablePlayVersionCode = Math.Max(0, dto.availableVersionCode);
                PlayImmediateUpdateAllowed = dto.immediateAllowed;
                PlayUpdateInProgress = dto.inProgress;
                _playUpdateAvailable = ShouldEnforceMandatoryUpdate(
                    dto.updateAvailable || dto.inProgress,
                    installedVersionCode,
                    AvailablePlayVersionCode,
                    serverMinVersionFailed: false);

                if (_playUpdateAvailable && string.IsNullOrEmpty(RequiredVersionLabel))
                {
                    RequiredVersionLabel = AvailablePlayVersionCode > 0
                        ? $"Build {AvailablePlayVersionCode}"
                        : "Latest Version";
                }

                EvaluateAndRaiseMandatoryGate();

                // If Google Play already started an immediate update earlier, resume it immediately
                if (PlayUpdateInProgress && PlayImmediateUpdateAllowed)
                {
                    TriggerStoreUpdate();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BlockGrid MandatoryUpdate] Failed to parse Play update JSON: {ex.Message}");
            }
        }

        public void TriggerStoreUpdate()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass(NativeBridgeClass))
                {
                    bridge.CallStatic("startImmediateUpdateOrOpenPlayStore", BlockGridBuildConfig.AndroidPackageId);
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BlockGrid MandatoryUpdate] Native Play update launch fallback: {ex.Message}");
            }
#endif
            string url = BuildAndroidStoreFallbackUrl(BlockGridBuildConfig.AndroidPackageId);
            if (!string.IsNullOrEmpty(url))
            {
                Application.OpenURL(url);
            }
        }

        public void CancelAndExitApp()
        {
            Debug.Log("[BlockGrid MandatoryUpdate] Player chose Cancel / Exit on mandatory update — closing app.");
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass(NativeBridgeClass))
                {
                    bridge.CallStatic("exitApplicationCleanly");
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BlockGrid MandatoryUpdate] Native exit fallback: {ex.Message}");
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
            string pkg = string.IsNullOrWhiteSpace(packageName) ? BlockGridBuildConfig.AndroidPackageId : packageName.Trim();
            return $"https://play.google.com/store/apps/details?id={pkg}";
        }

        private void EvaluateAndRaiseMandatoryGate()
        {
            bool required = _playUpdateAvailable || _serverUpdateRequired;
            IsMandatoryUpdateRequired = required;
            if (required)
            {
                string label = string.IsNullOrWhiteSpace(RequiredVersionLabel) ? "Latest Version" : RequiredVersionLabel;
                OnMandatoryUpdateRequired?.Invoke(label);
            }
        }
    }
}
