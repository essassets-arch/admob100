using System;
using System.Text;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Firebase Google Analytics bridge for InkClash: Nonogram Duel.
    /// - Forwards session, match, ad (AdMob vs Unity Ads), and sign-in milestones to the Android
    ///   <c>InkClashFirebaseAnalyticsBridge</c> (default FirebaseApp from the per-game google-services.json).
    /// - Sends zero PII: only sanitized identifiers, the pseudonymous server userId, and numeric metrics.
    /// - Pure JSON / identifier helpers stay deterministic for EditMode tests. No-op in Editor, WebGL, and iOS.
    /// </summary>
    public static class InkClashAnalytics
    {
        public const string BridgeClass = "com.emperorsmartsolutions.nonogramduelstudio.InkClashFirebaseAnalyticsBridge";
        private static bool _initialized;

        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            InvokeBridge("initialize");
#endif
        }

        public static void SetUserId(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return;
            Initialize();
#if UNITY_ANDROID && !UNITY_EDITOR
            InvokeBridge("setUserId", SanitizeValue(userId, 64));
#endif
        }

        public static void SetAuthProviderProperty(string provider)
        {
            string clean = SanitizeIdentifier(provider, "guest");
            Initialize();
#if UNITY_ANDROID && !UNITY_EDITOR
            InvokeBridge("setUserProperty", "auth_provider", SanitizeValue(clean, 36));
#else
            _ = clean;
#endif
        }

        public static void LogSessionStart(string appVersion, string platform)
        {
            LogEvent("inkclash_session_start", BuildSessionStartJson(appVersion, platform));
        }

        public static void LogSocialLogin(string provider)
        {
            LogEvent("login", $"{{\"method\":\"{EscapeJson(SanitizeIdentifier(provider, "guest"))}\"}}");
        }

        public static void LogAdEvent(string eventType, string formatOrPlacement)
        {
            LogEvent(MapAdEventName(eventType), BuildAdEventJson(eventType, formatOrPlacement));
        }

        public static void LogMatchStart(string mode, int puzzleSize)
        {
            LogEvent("match_start", BuildMatchStartJson(mode, puzzleSize));
        }

        public static void LogMatchComplete(string mode, int puzzleSize, bool won, int eloDelta, int coinsWon, float solveSec, int mistakes)
        {
            LogEvent("match_complete", BuildMatchCompleteJson(mode, puzzleSize, won, eloDelta, coinsWon, solveSec, mistakes));
        }

        public static void LogEvent(string eventName, string paramsJson = null)
        {
            string cleanName = SanitizeIdentifier(eventName, "");
            if (string.IsNullOrEmpty(cleanName)) return;
            Initialize();
#if UNITY_ANDROID && !UNITY_EDITOR
            InvokeBridge("logEvent", cleanName, paramsJson ?? "");
#endif
        }

        // ---------- Pure helpers (EditMode-testable) ----------

        public static string MapAdEventName(string rawEventType)
        {
            if (string.Equals(rawEventType, "AD_IMPRESSION", StringComparison.OrdinalIgnoreCase)) return "ad_impression";
            if (string.Equals(rawEventType, "AD_REWARDED_COMPLETE", StringComparison.OrdinalIgnoreCase)) return "inkclash_ad_rewarded";
            return SanitizeIdentifier(rawEventType, "inkclash_ad_event");
        }

        public static string BuildAdEventJson(string eventType, string formatOrPlacement)
        {
            string mapped = MapAdEventName(eventType);
            string raw = formatOrPlacement ?? "";
            string adPlatform = "admob";
            if (raw.StartsWith("unity_ads:", StringComparison.OrdinalIgnoreCase))
            {
                adPlatform = "unity_ads";
                raw = raw.Substring("unity_ads:".Length);
            }
            string detail = EscapeJson(SanitizeIdentifier(raw, "unknown"));
            return string.Equals(mapped, "ad_impression", StringComparison.Ordinal)
                ? $"{{\"ad_platform\":\"{adPlatform}\",\"ad_format\":\"{detail}\"}}"
                : $"{{\"ad_platform\":\"{adPlatform}\",\"placement\":\"{detail}\"}}";
        }

        public static string BuildSessionStartJson(string appVersion, string platform)
        {
            return $"{{\"app_version\":\"{EscapeJson(SanitizeValue(appVersion, 24))}\",\"platform\":\"{EscapeJson(SanitizeIdentifier(platform, "android"))}\"}}";
        }

        public static string BuildMatchStartJson(string mode, int puzzleSize)
        {
            return $"{{\"mode\":\"{EscapeJson(SanitizeIdentifier(mode, "saga"))}\",\"puzzle_size\":{Math.Max(1, puzzleSize)}}}";
        }

        public static string BuildMatchCompleteJson(string mode, int puzzleSize, bool won, int eloDelta, int coinsWon, float solveSec, int mistakes)
        {
            int solveSecInt = float.IsNaN(solveSec) || float.IsInfinity(solveSec) ? 0 : Math.Max(0, (int)Math.Round(solveSec));
            return $"{{\"mode\":\"{EscapeJson(SanitizeIdentifier(mode, "saga"))}\"," +
                   $"\"puzzle_size\":{Math.Max(1, puzzleSize)}," +
                   $"\"won\":{(won ? 1 : 0)}," +
                   $"\"elo_delta\":{eloDelta}," +
                   $"\"coins_won\":{Math.Max(0, coinsWon)}," +
                   $"\"solve_sec\":{solveSecInt}," +
                   $"\"mistakes\":{Math.Max(0, mistakes)}}}";
        }

        public static string SanitizeIdentifier(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            var sb = new StringBuilder(Math.Min(raw.Length, 40));
            for (int i = 0; i < raw.Length && sb.Length < 40; i++)
            {
                char ch = char.ToLowerInvariant(raw[i]);
                bool ok = (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_';
                if (ok) sb.Append(ch);
                else if ((ch == '-' || ch == ' ' || ch == '.' || ch == ':') && sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_');
            }
            while (sb.Length > 0 && sb[sb.Length - 1] == '_') sb.Length--;
            if (sb.Length == 0) return fallback;
            if (sb[0] >= '0' && sb[0] <= '9')
            {
                sb.Insert(0, 'e');
                if (sb.Length > 40) sb.Length = 40;
            }
            return sb.ToString();
        }

        public static string SanitizeValue(string raw, int maxLen = 100)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string trimmed = raw.Trim();
            return trimmed.Length <= maxLen ? trimmed : trimmed.Substring(0, maxLen);
        }

        public static string EscapeJson(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            return raw.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ").Replace("\r", "");
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaClass _cachedUnityPlayer;
        private static AndroidJavaClass _cachedBridge;

        private static void InvokeBridge(string methodName, params object[] args)
        {
            try
            {
                if (_cachedUnityPlayer == null) _cachedUnityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = _cachedUnityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null) return;
                if (_cachedBridge == null) _cachedBridge = new AndroidJavaClass(BridgeClass);
                object[] fullArgs = new object[args.Length + 1];
                fullArgs[0] = activity;
                for (int i = 0; i < args.Length; i++) fullArgs[i + 1] = args[i];
                _cachedBridge.CallStatic(methodName, fullArgs);
            }
            catch (Exception ex)
            {
                _cachedUnityPlayer = null;
                _cachedBridge = null;
                Debug.LogWarning($"[InkClashAnalytics] Bridge call '{methodName}' skipped: {ex.Message}");
            }
        }
#endif
    }
}
