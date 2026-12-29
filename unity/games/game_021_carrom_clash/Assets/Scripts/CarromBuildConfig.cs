using System;
using UnityEngine;

namespace Emperor.CarromClash
{
    public enum CarromEnvironment
    {
        Dev = 0,
        Staging = 1,
        Production = 2
    }

    /// <summary>
    /// Authoritative endpoint configuration for Carrom Clash (strictly isolated on ports 4176 / 4201).
    /// Validates optional `?api=` query overrides to allow strictly http/https schemes only.
    /// </summary>
    [CreateAssetMenu(fileName = "CarromBuildConfig", menuName = "Emperor/Carrom Clash Build Config")]
    public class CarromBuildConfig : ScriptableObject
    {
        public const int CurrentAndroidVersionCode = 43;
        public const int CurrentIosBuildNumber = 33;

        public CarromEnvironment activeEnvironment = CarromEnvironment.Dev;
        public string devApiUrl = "http://127.0.0.1:4201";
        public string stagingApiUrl = "https://carrom-staging.emperorsmartsolutions.com";
        public string prodApiUrl = "https://carrom.emperorsmartsolutions.com";
        public string prodCoreApiUrl = "https://api.emperorsmartsolutions.com";
        public string deepLinkBaseUrl = "https://carrom.emperorsmartsolutions.com";
        public bool allowSameOriginPort4176InWebGl = true;

        // Verified Google AdMob Android Production IDs (pub-9242941777849545 ~8872725952; Test-ID guard active in Editor & Debug builds!)
        public string androidAdMobAppId = "ca-app-pub-9242941777849545~8872725952";
        public string androidBannerUnitId = "ca-app-pub-9242941777849545/5076262810";
        public string androidInterstitialUnitId = "ca-app-pub-9242941777849545/3383907196";
        public string androidRewardedInterstitialUnitId = "ca-app-pub-9242941777849545/4798070379";
        public string androidRewardedUnitId = "ca-app-pub-9242941777849545/9994235932";
        public string androidAppOpenUnitId = "ca-app-pub-9242941777849545/7731355475";
        public string androidNativeUnitId = "ca-app-pub-9242941777849545/8401952667";

        // Verified Google AdMob iOS Production IDs (pub-9242941777849545 ~2247928657, Store ID 6843290784)
        public string iosAdMobAppId = "ca-app-pub-9242941777849545~2247928657";
        public string iosBannerUnitId = "ca-app-pub-9242941777849545/3389299136";
        public string iosInterstitialUnitId = "ca-app-pub-9242941777849545/7834288091";
        public string iosRewardedInterstitialUnitId = "ca-app-pub-9242941777849545/1596182806";
        public string iosRewardedUnitId = "ca-app-pub-9242941777849545/3495587832";
        public string iosAppOpenUnitId = "ca-app-pub-9242941777849545/1772965139";
        public string iosNativeUnitId = "ca-app-pub-9242941777849545/1413359137";

        // Verified Meta Audience Network Bidding Mediation IDs (App ID 1797934894631469; Bidding-only via Google AdMob Mediation)
        public string metaAppId = "1797934894631469";
        public string androidMetaBannerPlacementId = "1797934894631469_1797935021298123";
        public string androidMetaInterstitialPlacementId = "1797934894631469_1797935037964788";
        public string androidMetaRewardedPlacementId = "1797934894631469_1797935047964787";
        public string androidMetaRewardedInterstitialPlacementId = "1797934894631469_1797935031298122";
        public string androidMetaNativePlacementId = "1797934894631469_1797935044631454";
        public string androidMetaNativeBannerPlacementId = "1797934894631469_1797935034631455";
        public string androidMetaMediumRectanglePlacementId = "1797934894631469_1797935024631456";

        public string iosMetaBannerPlacementId = "1797934894631469_1797935014631457";
        public string iosMetaInterstitialPlacementId = "1797934894631469_1797935051298120";
        public string iosMetaRewardedPlacementId = "1797934894631469_1797935041298121";
        public string iosMetaRewardedInterstitialPlacementId = "1797934894631469_1797935027964789";
        public string iosMetaNativePlacementId = "1797934894631469_1797935011298124";
        public string iosMetaNativeBannerPlacementId = "1797934894631469_1797935007964791";
        public string iosMetaMediumRectanglePlacementId = "1797934894631469_1797935017964790";

        // Public Google OAuth 2.0 Web Server Client ID (used by Android Credential Manager as serverClientId)
        public string googleWebClientId = "186676048596-cjr8b1a61ggrdtn7fhi0511a2lteaelj.apps.googleusercontent.com";

        public string ResolveBaseApiUrl(string webAbsoluteUrl = null)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR && !DEVELOPMENT_BUILD
            if (!string.IsNullOrWhiteSpace(prodApiUrl))
            {
                return TrimTrailingSlash(prodApiUrl);
            }
#endif
            string fallback = activeEnvironment switch
            {
                CarromEnvironment.Production => prodApiUrl,
                CarromEnvironment.Staging => stagingApiUrl,
                _ => devApiUrl
            };

            if (string.IsNullOrWhiteSpace(webAbsoluteUrl))
            {
#if UNITY_STANDALONE || UNITY_EDITOR
                string desktopOverride = ResolveDesktopLocalOverride();
                if (!string.IsNullOrWhiteSpace(desktopOverride))
                {
                    return TrimTrailingSlash(desktopOverride);
                }
#endif
                return TrimTrailingSlash(fallback);
            }

            if (!Uri.TryCreate(webAbsoluteUrl, UriKind.Absolute, out Uri pageUri))
            {
                return TrimTrailingSlash(fallback);
            }

            // Optional `?api=https://...` override — strictly http/https only (blocks javascript:, file:, data:)
            string apiParam = ExtractQueryParam(pageUri.Query, "api");
            if (!string.IsNullOrWhiteSpace(apiParam) &&
                Uri.TryCreate(apiParam, UriKind.Absolute, out Uri apiUri) &&
                (apiUri.Scheme == Uri.UriSchemeHttp || apiUri.Scheme == Uri.UriSchemeHttps))
            {
                return TrimTrailingSlash(apiUri.GetLeftPart(UriPartial.Authority) + apiUri.AbsolutePath);
            }

            // Same-origin port 4176 reverse proxy in WebGL (IPv4 + IPv6 safe via Authority)
            if (allowSameOriginPort4176InWebGl && pageUri.Port == 4176 &&
                (pageUri.Scheme == Uri.UriSchemeHttp || pageUri.Scheme == Uri.UriSchemeHttps))
            {
                return TrimTrailingSlash($"{pageUri.Scheme}://{pageUri.Authority}");
            }

            return TrimTrailingSlash(fallback);
        }

        public static string BuildWebSocketUrl(string baseHttpUrl, string accessToken)
        {
            string clean = TrimTrailingSlash(baseHttpUrl);
            string wsBase = clean.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? "wss://" + clean.Substring("https://".Length)
                : clean.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    ? "ws://" + clean.Substring("http://".Length)
                    : clean;

            return $"{wsBase}/v1/ws/carrom?token={Uri.EscapeDataString(accessToken ?? string.Empty)}";
        }

        private static string TrimTrailingSlash(string url)
        {
            return string.IsNullOrEmpty(url) ? string.Empty : url.TrimEnd('/');
        }

#if UNITY_STANDALONE || UNITY_EDITOR
        private static string ResolveDesktopLocalOverride()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] != null && args[i].StartsWith("-apiUrl=", StringComparison.OrdinalIgnoreCase))
                    {
                        string raw = args[i].Substring("-apiUrl=".Length).Trim().Trim('"');
                        if (TryValidateHttpUrl(raw, out string clean)) return clean;
                    }
                }
                string envUrl = Environment.GetEnvironmentVariable("CARROM_API_URL");
                if (TryValidateHttpUrl(envUrl, out string cleanEnv)) return cleanEnv;
            }
            catch
            {
                // Ignore environment access issues and fall back to configured environment.
            }
            return null;
        }

        private static bool TryValidateHttpUrl(string raw, out string normalized)
        {
            normalized = null;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            if (Uri.TryCreate(raw.Trim(), UriKind.Absolute, out Uri uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                normalized = uri.GetLeftPart(UriPartial.Authority) + uri.AbsolutePath.TrimEnd('/');
                return true;
            }
            return false;
        }
#endif

        private static string ExtractQueryParam(string query, string key)
        {
            if (string.IsNullOrEmpty(query)) return null;
            string trimmed = query.StartsWith("?") ? query.Substring(1) : query;
            string[] pairs = trimmed.Split('&');
            for (int i = 0; i < pairs.Length; i++)
            {
                string[] kv = pairs[i].Split(new[] { '=' }, 2);
                if (kv.Length == 2 && string.Equals(kv[0], key, StringComparison.OrdinalIgnoreCase))
                {
                    return Uri.UnescapeDataString(kv[1]);
                }
            }
            return null;
        }
    }
}
