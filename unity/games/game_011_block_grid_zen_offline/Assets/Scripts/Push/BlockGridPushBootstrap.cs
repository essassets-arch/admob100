using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ESS.MultiGameNotifications.Core;
using ESS.MultiGameNotifications.Networking;
using ESS.MultiGameNotifications.Utilities;
using UnityEngine;

namespace Emperor.BlockGridZen.Push
{
    /// <summary>
    /// Non-destructive startup hook wiring ESS.MultiGameNotifications (v1.1.0) into Block Grid Zen
    /// (`com.emperorsmartsolutions.block_grid_zen_offline`) without altering existing scenes,
    /// gameplay loops, AdMob, UMP, or monetization code.
    /// </summary>
    public static class BlockGridPushBootstrap
    {
        // =========================================================================
        // Block Grid Zen (#11) — Verified Constants from ESS Multi-Game Push Registry
        // =========================================================================
        private const string GameDisplayName       = "Block Grid Zen";
        private const string ExpectedPackageName   = "com.emperorsmartsolutions.block_grid_zen_offline";
        private const string ExpectedFirebaseAppId = "1:403886749307:android:84e86a26eebf5b0a96d4de";
        private const string DefaultChannelId      = "ess_block_grid_alerts";
        private const string DefaultChannelName    = "Block Grid Zen Alerts";
        private const string GameDeepLinkScheme    = "blockgrid";

        // Shared central ESS infrastructure
        private const string CentralFirebaseProjectId = "ess-multigame-notifications";
        private const string CentralBackendBaseUrl    = "https://push-api.emperorsmartsolutions.com";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializePushNotifications()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Application.platform != RuntimePlatform.Android || Application.isEditor)
            {
                return;
            }

            ESSNotificationSettings settings = ScriptableObject.CreateInstance<ESSNotificationSettings>();
            settings.GameDisplayName                 = GameDisplayName;
            settings.ExpectedPackageName             = ExpectedPackageName;
            settings.ExpectedFirebaseProjectId       = CentralFirebaseProjectId;
            settings.ExpectedFirebaseAppId           = ExpectedFirebaseAppId;

            settings.BackendBaseUrl                  = CentralBackendBaseUrl;
            settings.RegistrationEndpointPath        = "/api/v1/installations/register";
            settings.RevocationEndpointPath          = "/api/v1/installations/revoke";
            settings.TelemetryEndpointPath           = "/api/v1/events/ingest";
            settings.AllowCleartextHttpInDevBuilds   = false;

            settings.EnableNotifications             = true;
            settings.EnableBackendRegistration       = true;
            settings.EnableTelemetryReporting        = true;
#if DEVELOPMENT_BUILD
            settings.EnableDebugLogging              = true;
#else
            settings.EnableDebugLogging              = false;
#endif
            settings.ProviderPreference              = ESSPushProviderPreference.NativeAndroidFidBridge;

            // Production Play Integrity App Check (zero static secrets inside APK/AAB)
            settings.EnablePlayIntegrityAppCheck     = true;
            settings.AllowDebugAppCheckInDevBuilds   = false;

            // Prompt Android 13-17 POST_NOTIFICATIONS cleanly ONCE on first launch (never nags if denied)
            settings.PermissionPromptMode            = ESSPermissionPromptMode.PromptOnceOnFirstInit;
            settings.DefaultChannelId                = DefaultChannelId;
            settings.DefaultChannelName              = DefaultChannelName;
            settings.DefaultChannelDescription       = $"Daily puzzle alerts, rewards, and updates for {GameDisplayName}.";
            settings.AllowedDeepLinkSchemes          = new[] { "essgame", GameDeepLinkScheme, "https" };
            settings.ReservedNonPushDeepLinkPrefixes = new[] { "carromclash://oauth" };

            IESSAttestationProvider attestationProvider = null;

#if DEVELOPMENT_BUILD
            // Strictly compiled into Development builds ONLY (completely stripped from Play Store Release AABs).
            // Never commit `ess_pilot_dev_override.json` to Git or leave it in Assets/Resources/.
            TextAsset devOverride = Resources.Load<TextAsset>("ess_pilot_dev_override");
            if (devOverride != null && !string.IsNullOrWhiteSpace(devOverride.text))
            {
                Dictionary<string, object> parsed = ESSJsonCodec.ParseObject(devOverride.text, out _);
                string tunnelUrl = ESSJsonCodec.GetString(parsed, "backendBaseUrl");
                string devToken  = ESSJsonCodec.GetString(parsed, "devAttestationToken");
                if (!string.IsNullOrWhiteSpace(tunnelUrl) && tunnelUrl.StartsWith("https://"))
                {
                    settings.BackendBaseUrl = tunnelUrl.Trim();
                    ESSNotificationLogger.Info($"{GameDisplayName} [DEV]: Using QA HTTPS backend {settings.BackendBaseUrl}");
                }
                if (!string.IsNullOrWhiteSpace(devToken))
                {
                    attestationProvider = new DevPilotAttestationProvider(devToken.Trim());
                }
            }
#endif

            ESSNotificationManager manager = ESSNotificationManager.EnsureInstance(settings, autoInitialize: false);

            manager.OnRegistrationUpdated += reg =>
            {
                ESSNotificationLogger.Info(
                    $"{GameDisplayName} push registered ({reg.RegistrationType}, {ESSNotificationLogger.MaskIdentifier(reg.Identifier)}).");
            };

            manager.OnRegistrationFailed += err =>
            {
                ESSNotificationLogger.Warn($"{GameDisplayName} push registration deferred: [{err.Code}] {err.Message}");
            };

            manager.OnForegroundNotification += payload =>
            {
                // Non-intrusive foreground handling (never interrupts active puzzle play)
                ESSNotificationLogger.Info($"{GameDisplayName} foreground push: {payload.Title}");
            };

            manager.OnNotificationOpened += payload =>
            {
                ESSNotificationLogger.Info($"{GameDisplayName} opened from push campaign '{payload.CampaignId}'.");
            };

            manager.OnDeepLinkRequested += (deepLink, _payload) =>
            {
                ESSNotificationLogger.Info($"{GameDisplayName} validated push deep link '{deepLink}'.");
            };

            // Initialize asynchronously without blocking gameplay (Play Integrity auto-wired by v1.1.0)
            _ = manager.InitializeAsync(settings, attestationProvider);
#endif
        }

        /// <summary>
        /// Safe manual trigger if PermissionPromptMode is ever switched to ManualOnly.
        /// Safe no-op on Android 12 and below or if already granted/denied.
        /// </summary>
        public static void RequestPermissionAtGoodMoment()
        {
            ESSNotificationManager.Instance?.RequestNotificationPermission();
        }

#if DEVELOPMENT_BUILD
        private sealed class DevPilotAttestationProvider : IESSAttestationProvider
        {
            private readonly string _token;

            public DevPilotAttestationProvider(string token)
            {
                _token = token;
            }

            public Task<ESSAttestationProof> GetAttestationProofAsync(string packageName, CancellationToken cancellationToken)
            {
                return Task.FromResult(new ESSAttestationProof
                {
                    HeaderName   = "X-ESS-Dev-Attestation",
                    TokenValue   = _token,
                    ProviderType = "DEV_PILOT"
                });
            }
        }
#endif
    }
}
