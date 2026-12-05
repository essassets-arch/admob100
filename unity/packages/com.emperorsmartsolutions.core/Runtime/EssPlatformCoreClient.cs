using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Emperor.Core
{
    [Serializable]
    public class EssRemoteAudioClipDto
    {
        public string clipId;
        public string title;
        public string captionText;
        public string language;
        public string triggerType;
        public string audioUrl;
    }

    [Serializable]
    public class EssRemoteAdUnitIdsDto
    {
        public string rewarded = "";
        public string interstitial = "";
        public string banner = "";
        public string appOpen = "";
    }

    [Serializable]
    public class EssRemoteAdPlacementDto
    {
        public string id = "";
        public string label = "";
        public bool enabled = true;
        public string format = "rewarded";
        public int dailyCap = 0;
        public int cooldownSec = 0;
        public string unitIdOverrideAndroid = "";
        public string unitIdOverrideIos = "";
    }

    [Serializable]
    public class EssRemoteAdMobPolicyDto
    {
        public bool enabled = true;
        public int adFreeFirstNGames = 3;
        public int adFreeFirstHours = 0;
        public int interstitialCooldownSec = 180;
        public int interstitialEveryNMatches = 2;
        public int maxInterstitialsPerSession = 5;
        public int suppressInterstitialAfterRewardedSec = 120;
        public float rewardedWinMultiplier = 2f;
        public bool bannerInGameplay = false;
        public string[] bannerAllowedScreens;
        public int appOpenCooldownHours = 4;
        public bool skipAppOpenOnFirstLaunch = true;
        public EssRemoteAdUnitIdsDto androidUnitIds;
        public EssRemoteAdUnitIdsDto iosUnitIds;
        public EssRemoteAdPlacementDto[] placements;
    }

    [Serializable]
    public class EssRemoteConfigDto
    {
        public string gameId = "";
        public bool maintenanceMode = false;
        public int minSupportedVersionCode = 1;
        public bool bannerInGameplayEnabled = false;
        public int botFallbackDelayMs = 5000;
        public float eventCoinMultiplier = 1f;
        public string announcementBanner = "";
    }

    [Serializable]
    public class EssOfflinePracticeSyncDto
    {
        public string gameId;
        public string mode;
        public int awardedXp;
    }

    [Serializable]
    public class EssRemoteLiveBibleDto
    {
        public int bibleVersion = 1;
        public EssRemoteAdMobPolicyDto admob;
    }

    [Serializable]
    public class EssRemoteBootstrapDto
    {
        public string gameId;
        public string displayName;
        public string status;
        public string podUrl;
        public string podProdUrl;
        public int bibleVersion = 1;
        public EssRemoteAdMobPolicyDto admob;
        public EssRemoteLiveBibleDto liveBible;
        public EssRemoteConfigDto remoteConfig;
        public EssRemoteAudioClipDto[] approvedAudioPack;
    }

    /// <summary>
    /// Shared Unity client for the ONE consolidated `ess-platform-core-api` (Port 4250 local / CloudFront prod).
    /// Fetches Executable Live Game Bible & Approved Audio/Meme Pack (`/v1/public/games/:gameId/bootstrap`)
    /// and forwards in-match Chat Safety Report snapshots (`/v1/games/:gameId/social/report`).
    /// Gracefully degrades to offline local defaults whenever unreachable.
    /// </summary>
    public class EssPlatformCoreClient : MonoBehaviour
    {
        [SerializeField] private string localCoreApiUrl = "http://127.0.0.1:4250";
        [SerializeField] private string productionCoreApiUrl = "https://api.emperorsmartsolutions.com";

        public string ActiveCoreApiUrl { get; private set; }
        public EssRemoteBootstrapDto LastBootstrap { get; private set; }
        public bool IsCoreReachable { get; private set; }

        private void Awake()
        {
            ActiveCoreApiUrl = ResolveCoreBaseUrl();
        }

        public string ResolveCoreBaseUrl()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string page = Application.absoluteURL ?? "";
            if (Uri.TryCreate(page, UriKind.Absolute, out Uri uri) && !string.IsNullOrEmpty(uri.Host))
            {
                // When served via our ESS unified local/LAN iPhone proxies (:4175 / :4176 / :3300),
                // use same-origin so /v1/public/games/* & /v1/games/* proxy cleanly over localhost OR LAN Wi-Fi.
                if (uri.Port == 4175 || uri.Port == 4176 || uri.Port == 3300)
                {
                    return uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
                }
                if (uri.Host == "127.0.0.1" || uri.Host == "localhost")
                {
                    return $"{uri.Scheme}://{uri.Host}:4250";
                }
            }
            return productionCoreApiUrl;
#elif UNITY_EDITOR || DEVELOPMENT_BUILD
            return localCoreApiUrl;
#else
            return productionCoreApiUrl;
#endif
        }

        public void FetchGameBootstrap(string gameId, Action<EssRemoteBootstrapDto, List<EssAudioMemeSlot>> onSuccess = null, Action<string> onError = null)
        {
            if (string.IsNullOrEmpty(ActiveCoreApiUrl)) ActiveCoreApiUrl = ResolveCoreBaseUrl();
            string url = $"{ActiveCoreApiUrl}/v1/public/games/{UnityWebRequest.EscapeURL(gameId)}/bootstrap";
            StartCoroutine(GetJsonRoutine(url,
                json =>
                {
                    IsCoreReachable = true;
                    try
                    {
                        var parsed = JsonUtility.FromJson<EssRemoteBootstrapDto>(json);
                        if (parsed != null)
                        {
                            if (parsed.admob == null && parsed.liveBible != null && parsed.liveBible.admob != null)
                            {
                                parsed.admob = parsed.liveBible.admob;
                            }
                            LastBootstrap = parsed;
                            var slots = new List<EssAudioMemeSlot>();
                            if (parsed.approvedAudioPack != null)
                            {
                                for (int i = 0; i < parsed.approvedAudioPack.Length; i++)
                                {
                                    var c = parsed.approvedAudioPack[i];
                                    if (c == null || string.IsNullOrEmpty(c.clipId)) continue;
                                    slots.Add(new EssAudioMemeSlot
                                    {
                                        clipId = c.clipId,
                                        title = string.IsNullOrEmpty(c.title) ? c.clipId : c.title,
                                        language = string.IsNullOrEmpty(c.language) ? "EN" : c.language,
                                        triggerEvent = c.triggerType ?? "manual",
                                        approved = true,
                                        killSwitched = false
                                    });
                                }
                            }
                            onSuccess?.Invoke(parsed, slots);
                            return;
                        }
                    }
                    catch { }
                    onError?.Invoke("PARSE_BOOTSTRAP_FAILED");
                },
                err =>
                {
                    IsCoreReachable = false;
                    onError?.Invoke(err);
                }));
        }

        public void SubmitSocialReport(string gameId, string bearerToken, EssSocialReportPayload payload, Action<bool> onComplete = null)
        {
            if (string.IsNullOrEmpty(ActiveCoreApiUrl)) ActiveCoreApiUrl = ResolveCoreBaseUrl();
            string url = $"{ActiveCoreApiUrl}/v1/games/{UnityWebRequest.EscapeURL(gameId)}/social/report";
            string body = JsonUtility.ToJson(payload);
            StartCoroutine(PostJsonRoutine(url, bearerToken, body, _ => onComplete?.Invoke(true), _ => onComplete?.Invoke(false)));
        }

        public void SyncOfflinePracticeXp(string gameId, string bearerToken, string mode, int awardedXp, Action<bool> onComplete = null)
        {
            if (awardedXp <= 0 || string.IsNullOrEmpty(bearerToken))
            {
                onComplete?.Invoke(false);
                return;
            }
            if (string.IsNullOrEmpty(ActiveCoreApiUrl)) ActiveCoreApiUrl = ResolveCoreBaseUrl();
            string url = $"{ActiveCoreApiUrl}/v1/games/{UnityWebRequest.EscapeURL(gameId)}/offline-practice/sync";
            var dto = new EssOfflinePracticeSyncDto { gameId = gameId, mode = mode ?? "offline_practice", awardedXp = awardedXp };
            StartCoroutine(PostJsonRoutine(url, bearerToken, JsonUtility.ToJson(dto), _ => onComplete?.Invoke(true), _ => onComplete?.Invoke(false)));
        }

        public void TrackTelemetryEvent(string gameId, string eventType, string deviceKey, string countryCode = "IN", string metadataJson = "{}")
        {
            if (string.IsNullOrEmpty(gameId) || string.IsNullOrEmpty(eventType)) return;
            if (string.IsNullOrEmpty(ActiveCoreApiUrl)) ActiveCoreApiUrl = ResolveCoreBaseUrl();
#if UNITY_ANDROID && !UNITY_EDITOR
            const string plat = "android";
#elif UNITY_IOS && !UNITY_EDITOR
            const string plat = "ios";
#elif UNITY_WEBGL && !UNITY_EDITOR
            const string plat = "webgl";
#else
            const string plat = "android";
#endif
            string safeDev = (deviceKey ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
            string safeCc = string.IsNullOrEmpty(countryCode) || countryCode.Length != 2 ? "IN" : countryCode.ToUpperInvariant();
            string safeMeta = string.IsNullOrWhiteSpace(metadataJson) ? "{}" : metadataJson;
            string payload = $"{{\"events\":[{{\"gameId\":\"{gameId}\",\"eventType\":\"{eventType}\",\"deviceKey\":\"{safeDev}\",\"platform\":\"{plat}\",\"countryCode\":\"{safeCc}\",\"metadata\":{safeMeta}}}]}}";
            string url = $"{ActiveCoreApiUrl}/v1/telemetry/events";
            StartCoroutine(PostJsonRoutine(url, null, payload, _ => { }, _ => { }));
        }

        private IEnumerator GetJsonRoutine(string url, Action<string> onOk, Action<string> onErr)
        {
            using var req = UnityWebRequest.Get(url);
            req.timeout = 4;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
                onOk?.Invoke(req.downloadHandler.text);
            else
                onErr?.Invoke(req.error ?? "NETWORK_ERROR");
        }

        private IEnumerator PostJsonRoutine(string url, string bearerToken, string jsonBody, Action<string> onOk, Action<string> onErr)
        {
            using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(bearerToken))
            {
                req.SetRequestHeader("Authorization", $"Bearer {bearerToken}");
            }
            req.timeout = 4;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
                onOk?.Invoke(req.downloadHandler.text);
            else
                onErr?.Invoke(req.error ?? "NETWORK_ERROR");
        }
    }
}
