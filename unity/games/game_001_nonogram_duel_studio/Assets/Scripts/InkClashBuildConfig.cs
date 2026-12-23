using System;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    public enum InkClashEnvironment
    {
        Dev = 0,
        Staging = 1,
        Prod = 2
    }

    /// <summary>
    /// Environment-aware API & Deep-Link endpoint configuration asset (`Assets/Resources/InkClashBuildConfig.asset`).
    /// Guarantees Release native APK/IPA builds NEVER point at `127.0.0.1:4200` while preserving
    /// WebGL same-origin port-4175 reverse-proxy routing for local/LAN iPhone Safari testing.
    /// </summary>
    [CreateAssetMenu(fileName = "InkClashBuildConfig", menuName = "Emperor/InkClash Build Config")]
    public class InkClashBuildConfig : ScriptableObject
    {
        public const string ProductionApiHost = "https://nonogram.emperorsmartsolutions.com";
        public const string PlatformGameId = "inkclash_001";
        public const string AndroidVersionName = "2.2.8";
        public const int CurrentAndroidVersionCode = 13;

        /// <summary>
        /// v2.2.8 (versionCode 13) ships with Google Play-linked Ready AdMob App ID (pub-9661048212416719~1335674414)
        /// + Unity Ads Bidding Mediation &amp; Direct SDK Fallback (Game ID 800543724)
        /// + Firebase Google Analytics (inkclash_session_start, login, match_start/complete, ad_impression/rewarded)
        /// + Hardened Google Play Mandatory In-App Update Gate (runtime PackageManager versionCode, non-bypassable UPDATE NOW / CANCEL / EXIT)
        /// + UMP EEA/UK GDPR Consent + ESS Central Push Notifications (FID + Play Integrity App Check + one-time Android 13+ permission prompt)
        /// + Live ESS AWS Master Super Admin policy control. Zero banners in gameplay.
        /// </summary>
        public const bool AdsEnabledInRelease = true;

        public const string AndroidAdMobAppId = "ca-app-pub-9661048212416719~1335674414";
        public const string AndroidBannerUnitId = "ca-app-pub-9661048212416719/2075703147";
        public const string AndroidInterstitialUnitId = "ca-app-pub-9661048212416719/8462303044";
        public const string AndroidRewardedUnitId = "ca-app-pub-9661048212416719/6957649683";
        public const string AndroidAppOpenUnitId = "ca-app-pub-9661048212416719/5644568015";

        // Public Unity Ads Android identifiers (AdMob Bidding Mediation + Direct SDK Fallback; Stats API Key stays strictly server-side)
        public const string AndroidUnityAdsGameId = "800543724";
        public const string AndroidUnityAdsBannerPlacement = "BP_Banner_Android";
        public const string AndroidUnityAdsInterstitialPlacement = "BP_Interstitial_Android";
        public const string AndroidUnityAdsRewardedPlacement = "BP_Rewarded_Android";

        // Apple App Store (iOS) Production Release Identifiers (App ID 6849505401)
        public const string IosVersionName = "1.0";
        public const int CurrentIosBuildNumber = 1;
        public const string IosAppStoreId = "6849505401";
        public const string IosAdMobAppId = "ca-app-pub-9661048212416719~3290244711";
        public const string IosBannerUnitId = "ca-app-pub-9661048212416719/8350999701";
        public const string IosInterstitialUnitId = "ca-app-pub-9661048212416719/1569968934";
        public const string IosRewardedUnitId = "ca-app-pub-9661048212416719/9014857456";
        public const string IosAppOpenUnitId = "ca-app-pub-9661048212416719/4004560581";

        // Public Unity Ads iOS identifiers (AdMob Bidding Mediation + Direct SDK Fallback; Stats API Key stays strictly server-side)
        public const string IosUnityAdsGameId = "800543768";
        public const string IosUnityAdsBannerPlacement = "BP_Banner_iOS";
        public const string IosUnityAdsInterstitialPlacement = "BP_Interstitial_iOS";
        public const string IosUnityAdsRewardedPlacement = "BP_Rewarded_iOS";

        [Header("Active Environment (Auto-Promoted to Prod on Release Native Builds)")]
        public InkClashEnvironment activeEnvironment = InkClashEnvironment.Dev;

        [Header("API Endpoints")]
        public string devApiUrl = "http://127.0.0.1:4200";
        public string stagingApiUrl = ProductionApiHost;
        public string prodApiUrl = ProductionApiHost;

        [Header("Deep Link & WebGL Local Proxy Rules")]
        public string deepLinkBaseUrl = ProductionApiHost;
        public bool allowSameOriginPort4175InWebGl = true;

        public static InkClashBuildConfig LoadFromResourcesOrDefault()
        {
            var asset = Resources.Load<InkClashBuildConfig>("InkClashBuildConfig");
            if (asset != null) return asset;
            return CreateInstance<InkClashBuildConfig>();
        }

        public string GetConfiguredUrlForEnvironment(InkClashEnvironment env)
        {
            string raw = env switch
            {
                InkClashEnvironment.Staging => stagingApiUrl,
                InkClashEnvironment.Prod => prodApiUrl,
                _ => devApiUrl
            };
            return NormalizeBaseUrl(raw, ProductionApiHost);
        }

        /// <summary>
        /// Deterministically resolves the effective API base URL for any build/platform combination.
        /// - Release native builds (Android/iOS non-dev) NEVER return loopback (`127.0.0.1` / `localhost`).
        /// - WebGL builds honor `?api=https://...` (http/https only) and same-origin port `4175` LAN proxy.
        /// </summary>
        public string ResolveEffectiveApiUrl(bool isReleaseBuild, bool isWebGl, string pageUrl = "")
        {
            string prodFallback = NormalizeBaseUrl(prodApiUrl, ProductionApiHost);
            string configured = GetConfiguredUrlForEnvironment(activeEnvironment);

            if (isWebGl)
            {
                string webFallback = isReleaseBuild && IsLoopbackUrl(configured) ? prodFallback : configured;
                return ResolveWebGlEndpoint(pageUrl, webFallback, allowSameOriginPort4175InWebGl);
            }

            if (isReleaseBuild)
            {
                if (activeEnvironment == InkClashEnvironment.Dev || IsLoopbackUrl(configured))
                {
                    return prodFallback;
                }
                return configured;
            }

            return configured;
        }

        public static string ResolveWebGlEndpoint(string pageUrl, string fallbackEndpoint, bool allowPort4175SameOrigin = true)
        {
            string fallback = NormalizeBaseUrl(fallbackEndpoint, "http://127.0.0.1:4200");
            try
            {
                if (!string.IsNullOrEmpty(pageUrl) && Uri.TryCreate(pageUrl, UriKind.Absolute, out Uri uri))
                {
                    string query = uri.Query;
                    if (!string.IsNullOrEmpty(query))
                    {
                        foreach (string pair in query.TrimStart('?').Split('&'))
                        {
                            int eq = pair.IndexOf('=');
                            if (eq > 0 && pair.Substring(0, eq) == "api")
                            {
                                string rawVal = pair.Substring(eq + 1);
                                if (!string.IsNullOrEmpty(rawVal))
                                {
                                    string candidate = Uri.UnescapeDataString(rawVal).Trim().TrimEnd('/');
                                    if (Uri.TryCreate(candidate, UriKind.Absolute, out Uri apiUri) &&
                                        (apiUri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) ||
                                         apiUri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase)))
                                    {
                                        return candidate;
                                    }
                                }
                            }
                        }
                    }

                    if (allowPort4175SameOrigin &&
                        uri.Port == 4175 &&
                        (uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) ||
                         uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase)))
                    {
                        return $"{uri.Scheme}://{uri.Authority}";
                    }
                }
            }
            catch
            {
                // Keep fallback endpoint
            }
            return fallback;
        }

        public static bool IsLoopbackUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return true;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri uri)) return true;
            if (uri.IsLoopback) return true;
            string host = uri.Host.ToLowerInvariant();
            return host == "localhost" || host == "127.0.0.1" || host == "::1" || host == "0.0.0.0";
        }

        private static string NormalizeBaseUrl(string url, string defaultUrl)
        {
            return string.IsNullOrWhiteSpace(url) ? defaultUrl : url.Trim().TrimEnd('/');
        }
    }
}
