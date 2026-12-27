using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ESS.MultiGameNotifications.Core;
using ESS.MultiGameNotifications.Networking;
using ESS.MultiGameNotifications.Utilities;
using UnityEngine;

namespace Emperor.CarromClash.Push
{
    /// <summary>
    /// Non-blocking startup bootstrap registering Carrom Clash (`com.emperorsmartsolutions.carromclash`)
    /// with the central ESS Multi-Game Firebase Push Notification Center (`ess-multigame-notifications`).
    /// Preserves CarromAnalytics (`firebase-analytics`), AdMob/Unity Ads, and `carromclash://oauth`.
    /// </summary>
    public static class ESSGamePushBootstrap
    {
        private const string GameDisplayName          = "Carrom Clash";
        private const string ExpectedPackageName      = "com.emperorsmartsolutions.carromclash";
        private const string ExpectedFirebaseAppId    = "1:403886749307:android:ee1e52da3229272296d4de";
        private const string ExpectedIosFirebaseAppId = "1:403886749307:ios:cbd7e265a15a3f1196d4de";
        private const string AppleTeamId              = "TK76923XQR";
        private const string DefaultChannelId         = "ess_carrom_alerts";
        private const string DefaultChannelName       = "Carrom Clash Alerts";
        private const string GameDeepLinkScheme       = "carromclash";

        // Shared central ESS infrastructure
        private const string CentralFirebaseProjectId = "ess-multigame-notifications";
        private const string CentralBackendBaseUrl    = "https://push-api.emperorsmartsolutions.com";

        public static string LatestPushToken { get; private set; }
        public static event System.Action<string> OnPushTokenCaptured;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializePushNotifications()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if ((Application.platform != RuntimePlatform.Android && Application.platform != RuntimePlatform.IPhonePlayer) || Application.isEditor)
            {
                return;
            }

            ESSNotificationSettings settings = ScriptableObject.CreateInstance<ESSNotificationSettings>();
            settings.GameDisplayName           = GameDisplayName;
            settings.ExpectedPackageName       = ExpectedPackageName;
            settings.ExpectedFirebaseProjectId = CentralFirebaseProjectId;
            settings.ExpectedFirebaseAppId     = ExpectedFirebaseAppId;
            settings.ExpectedIosBundleId       = ExpectedPackageName;
            settings.ExpectedIosFirebaseAppId  = ExpectedIosFirebaseAppId;
            settings.AppleTeamId               = AppleTeamId;
            settings.EnableAppleAppCheck       = true;
            settings.AutoGenerateIosPodfile    = true;

            settings.BackendBaseUrl            = CentralBackendBaseUrl;
            settings.RegistrationEndpointPath  = "/api/v1/installations/register";
            settings.RevocationEndpointPath    = "/api/v1/installations/revoke";
            settings.TelemetryEndpointPath     = "/api/v1/events/ingest";
            settings.AllowCleartextHttpInDevBuilds = false;

            settings.EnableNotifications       = true;
            settings.EnableBackendRegistration = true;
            settings.EnableTelemetryReporting  = true;
#if DEVELOPMENT_BUILD
            settings.EnableDebugLogging        = true;
#else
            settings.EnableDebugLogging        = false;
#endif
            settings.ProviderPreference        = ESSPushProviderPreference.AutoDetect;

            // Production Play Integrity (Android) + App Attest (iOS) App Check (zero static secrets)
            settings.EnablePlayIntegrityAppCheck  = true;
            settings.AllowDebugAppCheckInDevBuilds = false;

            // Prompt notification permission cleanly ONCE on first launch (never nags if denied)
            settings.PermissionPromptMode      = ESSPermissionPromptMode.PromptOnceOnFirstInit;
            settings.DefaultChannelId          = DefaultChannelId;
            settings.DefaultChannelName        = DefaultChannelName;
            settings.DefaultChannelDescription = $"Match alerts, daily rewards, and club updates for {GameDisplayName}.";
            settings.AllowedDeepLinkSchemes    = new[] { "essgame", GameDeepLinkScheme, "https" };
            settings.AutoOpenHttpsClickUrls    = true;
            settings.ReservedNonPushDeepLinkPrefixes = new[] { "carromclash://oauth" };

            IESSAttestationProvider attestationProvider = null;

#if DEVELOPMENT_BUILD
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
                    attestationProvider = new DevQaAttestationProvider(devToken.Trim());
                }
            }
#endif

            ESSNotificationManager manager = ESSNotificationManager.EnsureInstance(settings, autoInitialize: false);

            manager.OnRegistrationUpdated += reg =>
            {
                if (!string.IsNullOrWhiteSpace(reg.Identifier))
                {
                    LatestPushToken = reg.Identifier.Trim();
                    OnPushTokenCaptured?.Invoke(LatestPushToken);
                }
                ESSNotificationLogger.Info(
                    $"{GameDisplayName} push registered ({reg.RegistrationType}, {ESSNotificationLogger.MaskIdentifier(reg.Identifier)}).");
            };

            manager.OnRegistrationFailed += err =>
            {
                ESSNotificationLogger.Warn($"{GameDisplayName} push registration deferred: [{err.Code}] {err.Message}");
            };

            manager.OnForegroundNotification += payload =>
            {
                ESSNotificationLogger.Info($"{GameDisplayName} foreground push: {payload.Title}");
            };

            manager.OnNotificationOpened += payload =>
            {
                ESSNotificationLogger.Info($"{GameDisplayName} opened from push campaign '{payload.CampaignId}'.");
            };

            manager.OnDeepLinkRequested += (deepLink, _payload) =>
            {
                ESSNotificationLogger.Info($"{GameDisplayName} validated push deep link: {deepLink}");
            };

            _ = manager.InitializeAsync(settings, attestationProvider);
#endif
        }

        /// <summary>
        /// Safe manual trigger if PermissionPromptMode is ever switched to ManualOnly.
        /// </summary>
        public static void RequestPermissionAtGoodMoment()
        {
            ESSNotificationManager.Instance?.RequestNotificationPermission();
        }

#if DEVELOPMENT_BUILD
        private sealed class DevQaAttestationProvider : IESSAttestationProvider
        {
            private readonly string _token;

            public DevQaAttestationProvider(string token) => _token = token;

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
