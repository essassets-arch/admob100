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
        public CarromEnvironment activeEnvironment = CarromEnvironment.Dev;
        public string devApiUrl = "http://127.0.0.1:4201";
        public string stagingApiUrl = "https://api-staging.carromclash.app";
        public string prodApiUrl = "https://api.carromclash.app";
        public string deepLinkBaseUrl = "https://play.carromclash.app";
        public bool allowSameOriginPort4176InWebGl = true;

        public string ResolveBaseApiUrl(string webAbsoluteUrl = null)
        {
            string fallback = activeEnvironment switch
            {
                CarromEnvironment.Production => prodApiUrl,
                CarromEnvironment.Staging => stagingApiUrl,
                _ => devApiUrl
            };

            if (string.IsNullOrWhiteSpace(webAbsoluteUrl))
            {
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

        private static string ExtractQueryParam(string query, string key)
        {
            if (string.IsNullOrEmpty(query)) return null;
            string trimmed = query.StartsWith("?") ? query.Substring(1) : query;
            string[] pairs = trimmed.Split('&');
            for (int i = 0; i < pairs.Length; i++)
            {
                string[] kv = pairs[i].Split('=');
                if (kv.Length == 2 && string.Equals(kv[0], key, StringComparison.OrdinalIgnoreCase))
                {
                    return Uri.UnescapeDataString(kv[1]);
                }
            }
            return null;
        }
    }
}
