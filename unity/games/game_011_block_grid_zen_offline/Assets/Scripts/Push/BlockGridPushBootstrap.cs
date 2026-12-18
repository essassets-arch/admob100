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
    /// Non-destructive startup hook wiring ESS.MultiGameNotifications into Block Grid Zen
    /// without altering existing scenes, gameplay loops, AdMob, or monetization code.
    /// </summary>
    public static class BlockGridPushBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializePushNotifications()
        {
            ESSNotificationSettings baseSettings = Resources.Load<ESSNotificationSettings>("ESSNotificationSettings");
            if (baseSettings == null)
            {
                ESSNotificationLogger.Warn("BlockGridPushBootstrap: Resources/ESSNotificationSettings.asset not found.");
                return;
            }

            ESSNotificationSettings runtimeSettings = Object.Instantiate(baseSettings);
            IESSAttestationProvider attestationProvider = null;

#if DEVELOPMENT_BUILD
            // Strictly compiled into Development builds ONLY (completely stripped from Play Store Release builds).
            // Loads ephemeral build-time HTTPS tunnel URL & dev attestation token injected during Phase D.2 QA.
            TextAsset devOverride = Resources.Load<TextAsset>("ess_pilot_dev_override");
            if (devOverride != null && !string.IsNullOrWhiteSpace(devOverride.text))
            {
                Dictionary<string, object> parsed = ESSJsonCodec.ParseObject(devOverride.text, out _);
                string tunnelUrl = ESSJsonCodec.GetString(parsed, "backendBaseUrl");
                string devToken = ESSJsonCodec.GetString(parsed, "devAttestationToken");
                if (!string.IsNullOrWhiteSpace(tunnelUrl) && tunnelUrl.StartsWith("https://"))
                {
                    runtimeSettings.BackendBaseUrl = tunnelUrl.Trim();
                    ESSNotificationLogger.Info($"BlockGridPushBootstrap [DEV]: Using approved HTTPS pilot tunnel {runtimeSettings.BackendBaseUrl}");
                }
                if (!string.IsNullOrWhiteSpace(devToken))
                {
                    attestationProvider = new DevPilotAttestationProvider(devToken.Trim());
                }
            }
#endif

            ESSNotificationManager manager = ESSNotificationManager.EnsureInstance(runtimeSettings, autoInitialize: false);
            manager.OnRegistrationUpdated += reg =>
            {
                ESSNotificationLogger.Info(
                    $"Block Grid Zen push registered ({reg.RegistrationType}, {ESSNotificationLogger.MaskIdentifier(reg.Identifier)}).");
            };
            manager.OnRegistrationFailed += err =>
            {
                ESSNotificationLogger.Warn($"Block Grid Zen push registration deferred: [{err.Code}] {err.Message}");
            };
            manager.OnNotificationOpened += payload =>
            {
                ESSNotificationLogger.Info($"Block Grid Zen opened from push campaign '{payload.CampaignId}'.");
            };
            manager.OnDeepLinkRequested += (deepLink, _payload) =>
            {
                ESSNotificationLogger.Info($"Block Grid Zen validated push deep link '{deepLink}'.");
            };

            _ = manager.InitializeAsync(runtimeSettings, attestationProvider);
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
                    HeaderName = "X-ESS-Dev-Attestation",
                    TokenValue = _token,
                    ProviderType = "DEV_PILOT"
                });
            }
        }
#endif
    }
}
