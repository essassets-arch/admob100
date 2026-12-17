using System;
using System.Collections.Generic;
using UnityEngine;

namespace Emperor.Core
{
    /// <summary>
    /// 1-Line Drop-In Entrypoint for ANY independent ESS game (Flipora, Carrom, Nonogram, #001..#100).
    /// Call EssPlatformHub.Boot("flipora_022", onReady: boot => { ... }) inside your Boot scene.
    /// Automatically provisions EssPlatformCoreClient + AdMobManager, syncs live AdMob Placement Matrix
    /// & Remote Config from api.emperorsmartsolutions.com, initializes UMP consent, and reports telemetry.
    /// </summary>
    public sealed class EssPlatformHub : MonoBehaviour
    {
        private const string PrefDeviceKey = "ESS_Hub_DeviceKey_V1";

        public static EssPlatformHub Instance { get; private set; }

        public string GameId { get; private set; } = "";
        public string DeviceKey { get; private set; } = "";
        public EssPlatformCoreClient CoreClient { get; private set; }
        public AdMobManager AdMob { get; private set; }
        public EssRemoteBootstrapDto LastBootstrap { get; private set; }
        public EssRemoteConfigDto RemoteConfig { get; private set; }
        public bool IsBootstrapped { get; private set; }

        public string ActivePodUrl
        {
            get
            {
                if (LastBootstrap == null) return "";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return !string.IsNullOrEmpty(LastBootstrap.podUrl) ? LastBootstrap.podUrl : LastBootstrap.podProdUrl ?? "";
#else
                return !string.IsNullOrEmpty(LastBootstrap.podProdUrl) ? LastBootstrap.podProdUrl : LastBootstrap.podUrl ?? "";
#endif
            }
        }

        public bool IsMaintenanceMode => RemoteConfig != null && RemoteConfig.maintenanceMode;

        public event Action<EssRemoteBootstrapDto> OnBootstrapUpdated;

        public static EssPlatformHub Boot(
            string gameId,
            Action<EssRemoteBootstrapDto> onReady = null,
            string fallbackBannerId = "",
            string fallbackInterstitialId = "",
            string fallbackRewardedId = "",
            string fallbackAppOpenId = "")
        {
            if (Instance == null)
            {
                var go = new GameObject("EssPlatformHub");
                DontDestroyOnLoad(go);
                Instance = go.AddComponent<EssPlatformHub>();
            }
            Instance.InitializeAndSync(gameId, onReady, fallbackBannerId, fallbackInterstitialId, fallbackRewardedId, fallbackAppOpenId);
            return Instance;
        }

        public static EssPlatformHub BootPublisher(
            string apiBaseUrl,
            string gameKey,
            string sdkClientKey,
            string signingPublicKeyRawBase64 = null,
            Action<EssRemoteBootstrapDto> onReady = null,
            string fallbackBannerId = "",
            string fallbackInterstitialId = "",
            string fallbackRewardedId = "",
            string fallbackAppOpenId = "")
        {
            if (Instance == null)
            {
                var go = new GameObject("EssPlatformHub");
                DontDestroyOnLoad(go);
                Instance = go.AddComponent<EssPlatformHub>();
            }
            Instance.CoreClient.ConfigurePublisherControlCenter(apiBaseUrl, gameKey, sdkClientKey, signingPublicKeyRawBase64);
            Instance.InitializeAndSync(gameKey, onReady, fallbackBannerId, fallbackInterstitialId, fallbackRewardedId, fallbackAppOpenId);
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            DeviceKey = PlayerPrefs.GetString(PrefDeviceKey, "");
            if (string.IsNullOrEmpty(DeviceKey))
            {
                DeviceKey = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(PrefDeviceKey, DeviceKey);
                PlayerPrefs.Save();
            }

            CoreClient = GetComponent<EssPlatformCoreClient>();
            if (CoreClient == null) CoreClient = gameObject.AddComponent<EssPlatformCoreClient>();

            AdMob = GetComponent<AdMobManager>();
            if (AdMob == null) AdMob = gameObject.AddComponent<AdMobManager>();

            AdMob.OnAdTelemetryEvent -= HandleAdTelemetry;
            AdMob.OnAdTelemetryEvent += HandleAdTelemetry;
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused && IsBootstrapped && AdMob != null && !AdMob.IsGameplayActive && !AdMob.IsModalOverlayOpen)
            {
                AdMob.TryShowAppOpen("app_open_resume");
            }
        }

        private void HandleAdTelemetry(string eventType, string placementOrFormat)
        {
            if (CoreClient == null || string.IsNullOrEmpty(GameId)) return;
            string safeVal = (placementOrFormat ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
            CoreClient.TrackTelemetryEvent(GameId, eventType, DeviceKey, "IN", $"{{\"placement\":\"{safeVal}\"}}");
        }

        private void InitializeAndSync(
            string gameId,
            Action<EssRemoteBootstrapDto> onReady,
            string fallbackBannerId,
            string fallbackInterstitialId,
            string fallbackRewardedId,
            string fallbackAppOpenId)
        {
            GameId = string.IsNullOrWhiteSpace(gameId) ? "ess_unknown" : gameId.Trim();

            if (!string.IsNullOrEmpty(fallbackBannerId) || !string.IsNullOrEmpty(fallbackInterstitialId) || !string.IsNullOrEmpty(fallbackRewardedId))
            {
                AdMob.ConfigureProductionUnitIds(fallbackBannerId, fallbackInterstitialId, fallbackRewardedId, fallbackAppOpenId);
            }

            CoreClient.FetchGameBootstrap(
                GameId,
                (bootstrap, _audioSlots) =>
                {
                    LastBootstrap = bootstrap;
                    RemoteConfig = bootstrap?.remoteConfig;
                    IsBootstrapped = true;

                    if (bootstrap?.admob != null)
                    {
                        AdMob.ApplyRemotePolicy(bootstrap.admob);
                    }
                    AdMob.InitializeConsentAndPreload();
                    CoreClient.TrackTelemetryEvent(GameId, "SESSION_START", DeviceKey, "IN", $"{{\"bibleVersion\":{bootstrap?.bibleVersion ?? 1}}}");
                    OnBootstrapUpdated?.Invoke(bootstrap);
                    onReady?.Invoke(bootstrap);
                },
                err =>
                {
                    Debug.LogWarning($"[EssPlatformHub] Offline/fallback boot for '{GameId}': {err}");
                    IsBootstrapped = true;
                    AdMob.InitializeConsentAndPreload();
                    onReady?.Invoke(null);
                });
        }
    }
}
