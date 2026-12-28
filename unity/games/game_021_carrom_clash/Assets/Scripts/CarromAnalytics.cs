using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Cross-platform Firebase Google Analytics (GA4) bridge for Carrom Clash.
    /// - Forwards session, match, Queen, ad, and social-auth milestones to native Android
    ///   (`CarromFirebaseAnalyticsBridge.java`) and native iOS (`CarromFirebaseAnalyticsBridge.mm` /
    ///   `FIRAnalytics`) with zero PII and zero runtime allocation spikes.
    /// - Pure JSON/identifier sanitization helpers remain deterministic for EditMode tests.
    /// </summary>
    public static class CarromAnalytics
    {
        private const string BridgeClass = "com.emperorsmartsolutions.carromclash.CarromFirebaseAnalyticsBridge";
        private static bool _initialized;

        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            InvokeBridge("initialize");
#elif UNITY_IOS && !UNITY_EDITOR
            InvokeIosSafe(() => CarromIosAnalytics_Initialize(), "initialize");
#endif
        }

        public static void SetUserId(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return;
            Initialize();
#if UNITY_ANDROID && !UNITY_EDITOR
            InvokeBridge("setUserId", userId.Trim());
#elif UNITY_IOS && !UNITY_EDITOR
            string trimmed = userId.Trim();
            InvokeIosSafe(() => CarromIosAnalytics_SetUserId(trimmed), "setUserId");
#endif
        }

        public static void SetClubTierProperty(string clubId, int playerLevel)
        {
            string tier = $"{SanitizeIdentifier(clubId, "mumbai")}_lv{Mathf.Max(1, playerLevel)}";
            Initialize();
#if UNITY_ANDROID && !UNITY_EDITOR
            InvokeBridge("setUserProperty", "club_tier", SanitizeValue(tier, 36));
#elif UNITY_IOS && !UNITY_EDITOR
            string val = SanitizeValue(tier, 36);
            InvokeIosSafe(() => CarromIosAnalytics_SetUserProperty("club_tier", val), "setUserProperty");
#endif
        }

        public static void LogSessionStart(string appVersion, string platform)
        {
#if UNITY_IOS
            const string defaultPlatform = "ios";
#else
            const string defaultPlatform = "android";
#endif
            string json = $"{{\"app_version\":\"{EscapeJson(SanitizeValue(appVersion, 24))}\",\"platform\":\"{EscapeJson(SanitizeIdentifier(platform, defaultPlatform))}\"}}";
            LogEvent("carrom_session_start", json);
        }

        public static void LogSocialLogin(string provider)
        {
            string cleanMethod = SanitizeIdentifier(provider, "guest");
            LogEvent("login", $"{{\"method\":\"{EscapeJson(cleanMethod)}\"}}");
        }

        public static void LogAdEvent(string eventType, string formatOrPlacement)
        {
            string mappedEvent = MapAdEventName(eventType);
            string raw = formatOrPlacement ?? "";
            string adPlatform = "admob";
            if (raw.StartsWith("unity_ads:", StringComparison.OrdinalIgnoreCase))
            {
                adPlatform = "unity_ads";
                raw = raw.Substring("unity_ads:".Length);
            }
            string detail = SanitizeIdentifier(raw, "unknown");
            string json = string.Equals(mappedEvent, "ad_impression", StringComparison.Ordinal)
                ? $"{{\"ad_platform\":\"{adPlatform}\",\"ad_format\":\"{EscapeJson(detail)}\"}}"
                : $"{{\"ad_platform\":\"{adPlatform}\",\"placement\":\"{EscapeJson(detail)}\"}}";
            LogEvent(mappedEvent, json);
        }

        public static void LogMatchStart(string mode, int playerCount, string matchType, string clubId, bool isPrivateFree)
        {
            LogEvent("match_start", BuildMatchStartJson(mode, playerCount, matchType, clubId, isPrivateFree));
        }

        public static void LogMatchComplete(
            string mode,
            int playerCount,
            string matchType,
            string clubId,
            bool isPrivateFree,
            bool won,
            int scoreSelf,
            int scoreRival,
            int eloDelta,
            int coinsWon,
            bool queenCovered,
            int shots)
        {
            LogEvent(
                "match_complete",
                BuildMatchCompleteJson(mode, playerCount, matchType, clubId, isPrivateFree, won, scoreSelf, scoreRival, eloDelta, coinsWon, queenCovered, shots));
        }

        public static void LogQueenCovered(string clubId, string matchType)
        {
            string json = $"{{\"club_id\":\"{EscapeJson(SanitizeIdentifier(clubId, "mumbai"))}\",\"match_type\":\"{EscapeJson(SanitizeIdentifier(matchType, "offline"))}\"}}";
            LogEvent("queen_covered", json);
        }

        public static void LogEvent(string eventName, string paramsJson = null)
        {
            string cleanName = SanitizeIdentifier(eventName, "");
            if (string.IsNullOrEmpty(cleanName)) return;
            Initialize();
#if UNITY_ANDROID && !UNITY_EDITOR
            InvokeBridge("logEvent", cleanName, paramsJson ?? "");
#elif UNITY_IOS && !UNITY_EDITOR
            string safeJson = paramsJson ?? "";
            InvokeIosSafe(() => CarromIosAnalytics_LogEvent(cleanName, safeJson), "logEvent");
#endif
        }

        public static string MapAdEventName(string rawEventType)
        {
            if (string.Equals(rawEventType, "AD_IMPRESSION", StringComparison.OrdinalIgnoreCase))
                return "ad_impression";
            if (string.Equals(rawEventType, "AD_REWARDED_COMPLETE", StringComparison.OrdinalIgnoreCase))
                return "carrom_ad_rewarded";
            return SanitizeIdentifier(rawEventType, "carrom_ad_event");
        }

        public static string BuildMatchStartJson(string mode, int playerCount, string matchType, string clubId, bool isPrivateFree)
        {
            return $"{{\"mode\":\"{EscapeJson(SanitizeIdentifier(mode, "classic_queen"))}\"," +
                   $"\"player_count\":{Math.Max(1, playerCount)}," +
                   $"\"match_type\":\"{EscapeJson(SanitizeIdentifier(matchType, "offline"))}\"," +
                   $"\"club_id\":\"{EscapeJson(SanitizeIdentifier(clubId, "mumbai"))}\"," +
                   $"\"is_private\":{(isPrivateFree ? 1 : 0)}}}";
        }

        public static string BuildMatchCompleteJson(
            string mode,
            int playerCount,
            string matchType,
            string clubId,
            bool isPrivateFree,
            bool won,
            int scoreSelf,
            int scoreRival,
            int eloDelta,
            int coinsWon,
            bool queenCovered,
            int shots)
        {
            return $"{{\"mode\":\"{EscapeJson(SanitizeIdentifier(mode, "classic_queen"))}\"," +
                   $"\"player_count\":{Math.Max(1, playerCount)}," +
                   $"\"match_type\":\"{EscapeJson(SanitizeIdentifier(matchType, "offline"))}\"," +
                   $"\"club_id\":\"{EscapeJson(SanitizeIdentifier(clubId, "mumbai"))}\"," +
                   $"\"is_private\":{(isPrivateFree ? 1 : 0)}," +
                   $"\"won\":{(won ? 1 : 0)}," +
                   $"\"score_self\":{scoreSelf}," +
                   $"\"score_rival\":{scoreRival}," +
                   $"\"elo_delta\":{eloDelta}," +
                   $"\"coins_won\":{coinsWon}," +
                   $"\"queen_covered\":{(queenCovered ? 1 : 0)}," +
                   $"\"shots\":{Math.Max(0, shots)}}}";
        }

        public static string SanitizeIdentifier(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            var sb = new StringBuilder(Math.Min(raw.Length, 40));
            for (int i = 0; i < raw.Length && sb.Length < 40; i++)
            {
                char ch = char.ToLowerInvariant(raw[i]);
                bool ok = (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_';
                if (ok)
                {
                    sb.Append(ch);
                }
                else if ((ch == '-' || ch == ' ') && sb.Length > 0 && sb[sb.Length - 1] != '_')
                {
                    sb.Append('_');
                }
            }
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
                if (_cachedUnityPlayer == null)
                    _cachedUnityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = _cachedUnityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null) return;
                if (_cachedBridge == null)
                    _cachedBridge = new AndroidJavaClass(BridgeClass);
                object[] fullArgs = new object[args.Length + 1];
                fullArgs[0] = activity;
                for (int i = 0; i < args.Length; i++) fullArgs[i + 1] = args[i];
                _cachedBridge.CallStatic(methodName, fullArgs);
            }
            catch (Exception ex)
            {
                _cachedUnityPlayer = null;
                _cachedBridge = null;
                Debug.LogWarning($"[CarromAnalytics] Bridge call '{methodName}' skipped: {ex.Message}");
            }
        }
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void CarromIosAnalytics_Initialize();

        [DllImport("__Internal")]
        private static extern void CarromIosAnalytics_SetUserId(string userId);

        [DllImport("__Internal")]
        private static extern void CarromIosAnalytics_SetUserProperty(string name, string value);

        [DllImport("__Internal")]
        private static extern void CarromIosAnalytics_LogEvent(string eventName, string paramsJson);

        private static void InvokeIosSafe(Action call, string methodName)
        {
            try
            {
                call?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CarromAnalytics] iOS bridge call '{methodName}' skipped: {ex.Message}");
            }
        }
#endif
    }
}
