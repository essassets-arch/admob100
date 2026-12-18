using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ESS.MultiGameNotifications.Core;
using ESS.MultiGameNotifications.Networking;
using ESS.MultiGameNotifications.Utilities;
using UnityEngine;

namespace ESS.GamePush
{
    public static class ESSGamePushBootstrap
    {
        // === CHANGE ONLY THESE 6 VALUES PER GAME (FROM SECTION 3 TABLE) ===
        private const string GameDisplayName = "InkClash: Nonogram Duel";
        private const string ExpectedPackageName = "com.emperorsmartsolutions.nonogramduelstudio";
        private const string ExpectedFirebaseAppId = "1:403886749307:android:23ab97e7aa02b11c96d4de";
        private const string DefaultChannelId = "emperor_duel_alerts";
        private const string DefaultChannelName = "InkClash Alerts";
        private const string GameDeepLinkScheme = "inkclash";

        // Shared central ESS infrastructure (same for ALL 17 games)
        private const string CentralFirebaseProjectId = "ess-multigame-notifications";
        private const string CentralBackendBaseUrl = "https://push-api.emperorsmartsolutions.com";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializePushNotifications()
        {
            ESSNotificationSettings settings = ScriptableObject.CreateInstance<ESSNotificationSettings>();
            settings.GameDisplayName = GameDisplayName;
            settings.ExpectedPackageName = ExpectedPackageName;
            settings.ExpectedFirebaseProjectId = CentralFirebaseProjectId;
            settings.ExpectedFirebaseAppId = ExpectedFirebaseAppId;

            settings.BackendBaseUrl = CentralBackendBaseUrl;
            settings.RegistrationEndpointPath = "/api/v1/installations/register";
            settings.RevocationEndpointPath = "/api/v1/installations/revoke";
            settings.TelemetryEndpointPath = "/api/v1/events/ingest";
            settings.AllowCleartextHttpInDevBuilds = false;

            settings.EnableNotifications = true;
            settings.EnableBackendRegistration = true;
            settings.EnableTelemetryReporting = true;
#if DEVELOPMENT_BUILD
            settings.EnableDebugLogging = true;
#else
            settings.EnableDebugLogging = false;
#endif
            settings.ProviderPreference = ESSPushProviderPreference.NativeAndroidFidBridge;

            // Production Play Integrity App Check (zero static secrets in APK/AAB)
            settings.EnablePlayIntegrityAppCheck = true;
            settings.AllowDebugAppCheckInDevBuilds = false;

            // Ask Android 13+ notification permission at a natural moment (e.g., lobby / after first round)
            // by calling ESSGamePushBootstrap.RequestPermissionAtGoodMoment();
            settings.PermissionPromptMode = ESSPermissionPromptMode.ManualOnly;
            settings.DefaultChannelId = DefaultChannelId;
            settings.DefaultChannelName = DefaultChannelName;
            settings.DefaultChannelDescription = $"Daily rewards, events, and updates for {GameDisplayName}.";
            settings.AllowedDeepLinkSchemes = new[] { "essgame", GameDeepLinkScheme, "https" };
            settings.ReservedNonPushDeepLinkPrefixes = new[] { "carromclash://oauth" };

            IESSAttestationProvider attestationProvider = null;

#if DEVELOPMENT_BUILD
            // Strictly compiled into Development builds ONLY (completely stripped from Play Store Release builds).
            // Allows ephemeral build-time QA override without ever storing credentials or tunnel URLs in Git.
            TextAsset devOverride = Resources.Load<TextAsset>("ess_pilot_dev_override");
            if (devOverride != null && !string.IsNullOrWhiteSpace(devOverride.text))
            {
                Dictionary<string, object> parsed = ESSJsonCodec.ParseObject(devOverride.text, out _);
                string tunnelUrl = ESSJsonCodec.GetString(parsed, "backendBaseUrl");
                string devToken = ESSJsonCodec.GetString(parsed, "devAttestationToken");
                if (!string.IsNullOrWhiteSpace(tunnelUrl) && tunnelUrl.StartsWith("https://"))
                {
                    settings.BackendBaseUrl = tunnelUrl.Trim();
                    ESSNotificationLogger.Info($"{GameDisplayName} [DEV]: Using approved HTTPS QA backend {settings.BackendBaseUrl}");
                }
                if (!string.IsNullOrWhiteSpace(devToken))
                {
                    attestationProvider = new DevQaAttestationProvider(devToken.Trim());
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
                // Optional: show non-intrusive in-game banner (never interrupt active gameplay)
                ESSNotificationLogger.Info($"{GameDisplayName} foreground push: {payload.Title}");
            };

            manager.OnNotificationOpened += payload =>
            {
                ESSNotificationLogger.Info($"{GameDisplayName} opened from push campaign '{payload.CampaignId}'.");
            };

            manager.OnDeepLinkRequested += (deepLink, _payload) =>
            {
                // Optional: route to rewards/tournament/store screen based on deepLink
                ESSNotificationLogger.Info($"{GameDisplayName} validated push deep link: {deepLink}");
            };

            // Initialize asynchronously without blocking gameplay (Play Integrity App Check auto-wired by v1.1.0)
            _ = manager.InitializeAsync(settings, attestationProvider);
        }

        /// <summary>
        /// Call once after lobby loads or first match completes to prompt Android 13+ notification permission cleanly.
        /// Safe no-op on Android 12 and below or if already granted/denied.
        /// </summary>
        public static void RequestPermissionAtGoodMoment()
        {
            ESSNotificationManager.Instance?.RequestNotificationPermission();
        }

#if DEVELOPMENT_BUILD
        private sealed class DevQaAttestationProvider : IESSAttestationProvider
        {
            private readonly string _token;

            public DevQaAttestationProvider(string token)
            {
                _token = token;
            }

            public Task<ESSAttestationProof> GetAttestationProofAsync(string packageName, CancellationToken cancellationToken)
            {
                return Task.FromResult(new ESSAttestationProof
                {
                    HeaderName = "X-ESS-Dev-Attestation",
                    TokenValue = _token,
                    ProviderType = "DEV_PILOT"
                });
            }
        }
#endif
    }
}
