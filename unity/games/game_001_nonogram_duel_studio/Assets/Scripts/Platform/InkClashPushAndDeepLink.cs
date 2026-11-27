using System;
using System.Text.RegularExpressions;
using Emperor.Core;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif
#if UNITY_IOS
using Unity.Notifications.iOS;
#endif

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Native Push Notification Custom Brand Sound Channel + Universal Deep-Link Room Auto-Join Controller.
    /// - Android: Registers `NotificationChannel("emperor_duel_alerts")` bound to `android.resource://<pkg>/raw/brand_notify`
    ///   and schedules Android 14/15 quiet-hours-compliant reminders via `com.unity.mobile.notifications`.
    /// - iOS: Schedules `UNNotificationSound` referencing `brand_notify.caf` (`< 5s`, copied into Xcode bundle root).
    /// - Deep Links: Parses `https://play.inkclash.app/r/INK-XXXX`, `inkclash://room/INK-XXXX`, and WebGL `?room=INK-XXXX`
    ///   both on cold launch (`Application.absoluteURL`) and warm resume (`Application.deepLinkActivated`).
    /// </summary>
    public class InkClashPushAndDeepLink : MonoBehaviour
    {
        public const string AndroidDuelChannelId = "emperor_duel_alerts";
        public const string AndroidBrandRawResource = "brand_notify";
        public const string IosBrandSoundFile = "brand_notify.caf";

        private static readonly Regex StrictRoomCodeRegex = new Regex(@"^INK-[A-HJ-NP-Z2-9]{4}$", RegexOptions.Compiled);

        public event Action<string> OnRoomDeepLinkReceived;

        public string PendingRoomCode { get; private set; } = string.Empty;
        public bool NotificationChannelRegistered { get; private set; }

        private void Awake()
        {
            Application.deepLinkActivated += HandleIncomingDeepLink;
            RegisterBrandPushChannel();

            // Cold launch deep link (WebGL ?room=INK-XXXX or native App Links / Universal Links)
            if (!string.IsNullOrEmpty(Application.absoluteURL))
            {
                HandleIncomingDeepLink(Application.absoluteURL);
            }
        }

        private void OnDestroy()
        {
            Application.deepLinkActivated -= HandleIncomingDeepLink;
        }

        public string ConsumePendingRoomCode()
        {
            string code = PendingRoomCode;
            PendingRoomCode = string.Empty;
            return code;
        }

        public void HandleIncomingDeepLink(string url)
        {
            if (TryExtractRoomCodeFromUrl(url, out string roomCode))
            {
                PendingRoomCode = roomCode;
                Debug.Log($"[InkClash DeepLink] Parsed live invite room code: {roomCode}");
                OnRoomDeepLinkReceived?.Invoke(roomCode);
            }
        }

        /// <summary>
        /// Pure deep-link parser supporting:
        /// - Universal Link: `https://play.inkclash.app/r/INK-48K9` (or `/r/48K9`)
        /// - Custom Scheme:  `inkclash://room/INK-48K9` (or `inkclash://r/INK-48K9`)
        /// - WebGL Query:    `http://127.0.0.1:4175/?room=INK-48K9`
        /// Strictly validates normalized output against `^INK-[A-HJ-NP-Z2-9]{4}$`.
        /// </summary>
        public static bool TryExtractRoomCodeFromUrl(string rawUrl, out string roomCode)
        {
            roomCode = string.Empty;
            if (string.IsNullOrWhiteSpace(rawUrl) || rawUrl.Length > 512) return false;

            if (!Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out Uri uri)) return false;

            string scheme = uri.Scheme.ToLowerInvariant();
            if (scheme != "http" && scheme != "https" && scheme != "inkclash") return false;

            // 1. Check `?room=...` query parameter on any supported scheme (WebGL, Universal Links, custom scheme)
            if (!string.IsNullOrEmpty(uri.Query))
            {
                foreach (string pair in uri.Query.TrimStart('?').Split('&'))
                {
                    int eq = pair.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = pair.Substring(0, eq).ToLowerInvariant();
                    if (key == "room" || key == "code")
                    {
                        string val = Uri.UnescapeDataString(pair.Substring(eq + 1));
                        if (TryNormalizeValidRoomCode(val, out roomCode)) return true;
                    }
                }
            }

            // 2. Check `inkclash://room/INK-XXXX` or `inkclash://r/INK-XXXX`
            if (scheme == "inkclash")
            {
                string host = uri.Host.ToLowerInvariant();
                string[] segs = uri.AbsolutePath.Trim('/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                if ((host == "room" || host == "r") && segs.Length >= 1)
                {
                    if (TryNormalizeValidRoomCode(Uri.UnescapeDataString(segs[0]), out roomCode)) return true;
                }
                if (TryNormalizeValidRoomCode(uri.Host, out roomCode)) return true;
            }

            // 3. Check `https://play.inkclash.app/r/INK-XXXX` or `/room/INK-XXXX`
            if (scheme == "http" || scheme == "https")
            {
                string[] segs = uri.AbsolutePath.Trim('/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                if (segs.Length >= 2)
                {
                    string prefix = segs[0].ToLowerInvariant();
                    if (prefix == "r" || prefix == "room")
                    {
                        if (TryNormalizeValidRoomCode(Uri.UnescapeDataString(segs[1]), out roomCode)) return true;
                    }
                }
            }

            return false;
        }

        public static bool TryNormalizeValidRoomCode(string rawCandidate, out string normalized)
        {
            normalized = string.Empty;
            if (string.IsNullOrWhiteSpace(rawCandidate)) return false;
            string clean = rawCandidate.Trim().ToUpperInvariant().Replace(" ", "");
            if (clean.Length == 4 && !clean.StartsWith("INK-", StringComparison.Ordinal))
            {
                clean = "INK-" + clean;
            }
            if (!StrictRoomCodeRegex.IsMatch(clean)) return false;
            normalized = clean;
            return true;
        }

        public static string BuildAndroidBrandSoundUri(string packageName)
        {
            string pkg = string.IsNullOrWhiteSpace(packageName) ? Application.identifier : packageName.Trim();
            return $"android.resource://{pkg}/raw/{AndroidBrandRawResource}";
        }

        public void RegisterBrandPushChannel()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidNotificationCenter.Initialize();
                RegisterNativeAndroidChannelWithCustomSound();
                NotificationChannelRegistered = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash Push] Native Android channel fallback: {ex.Message}");
                try
                {
                    var fallbackChannel = new AndroidNotificationChannel
                    {
                        Id = AndroidDuelChannelId,
                        Name = "InkClash Duel Alerts",
                        Importance = Importance.High,
                        Description = "Live 1v1 Duel challenges, Daily Streak reminders, and Win Chest unlocks.",
                        EnableVibration = true,
                        CanShowBadge = true,
                        LockScreenVisibility = LockScreenVisibility.Public
                    };
                    AndroidNotificationCenter.RegisterNotificationChannel(fallbackChannel);
                    NotificationChannelRegistered = true;
                }
                catch (Exception inner)
                {
                    Debug.LogWarning($"[InkClash Push] Channel registration skipped: {inner.Message}");
                }
            }
#else
            NotificationChannelRegistered = true;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void RegisterNativeAndroidChannelWithCustomSound()
        {
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                int sdkInt = version.GetStatic<int>("SDK_INT");
                if (sdkInt < 26) return;
            }

            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var context = activity.Call<AndroidJavaObject>("getApplicationContext"))
            using (var notifMgr = context.Call<AndroidJavaObject>("getSystemService", "notification"))
            using (var uriClass = new AndroidJavaClass("android.net.Uri"))
            using (var audioAttrBuilder = new AndroidJavaObject("android.media.AudioAttributes$Builder"))
            using (var audioAttrClass = new AndroidJavaClass("android.media.AudioAttributes"))
            {
                string pkgName = context.Call<string>("getPackageName");
                string soundUriStr = BuildAndroidBrandSoundUri(pkgName);
                var soundUri = uriClass.CallStatic<AndroidJavaObject>("parse", soundUriStr);

                audioAttrBuilder.Call<AndroidJavaObject>("setUsage", audioAttrClass.GetStatic<int>("USAGE_NOTIFICATION"));
                audioAttrBuilder.Call<AndroidJavaObject>("setContentType", audioAttrClass.GetStatic<int>("CONTENT_TYPE_SONIFICATION"));
                var audioAttrs = audioAttrBuilder.Call<AndroidJavaObject>("build");

                const int importanceHigh = 4;
                using (var channel = new AndroidJavaObject("android.app.NotificationChannel", AndroidDuelChannelId, "InkClash Duel Alerts", importanceHigh))
                {
                    channel.Call("setDescription", "Live 1v1 Duel challenges, Daily Streak reminders, and Win Chest unlocks.");
                    channel.Call("enableVibration", true);
                    channel.Call("setShowBadge", true);
                    channel.Call("setSound", soundUri, audioAttrs);
                    notifMgr.Call("createNotificationChannel", channel);
                }
                Debug.Log($"[InkClash Push] Registered Android NotificationChannel '{AndroidDuelChannelId}' with custom sound {soundUriStr}");
            }
        }
#endif

        /// <summary>
        /// Schedules an opt-in Daily Streak reminder respecting quiet hours (22:00 - 08:00)
        /// and using our mastered custom InkClash brand chime (`brand_notify.wav` / `brand_notify.caf`).
        /// </summary>
        public void ScheduleOptInDailyStreakReminder(int streakDay, string playerName, TimeSpan? overrideDelay = null)
        {
            DateTime targetLocal = overrideDelay.HasValue
                ? DateTime.Now.Add(overrideDelay.Value)
                : DailyNotificationScheduler.AdjustForQuietHours(DateTime.Now.Date.AddDays(1).AddHours(10));

            string title = $"Day {Math.Clamp(streakDay, 1, 7)} InkClash Vault Ready!";
            string body = $"Keep your Brain Speed sharp, {(string.IsNullOrWhiteSpace(playerName) ? "Master" : playerName)} — claim your daily Coins & Hint Crystals.";

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var notification = new AndroidNotification
                {
                    Title = title,
                    Text = body,
                    FireTime = targetLocal,
                    ShouldAutoCancel = true,
                    IntentData = "inkclash://daily",
                    ShowInForeground = true
                };
                AndroidNotificationCenter.SendNotification(notification, AndroidDuelChannelId);
                Debug.Log($"[InkClash Push] Scheduled Android brand chime notification on '{AndroidDuelChannelId}' at {targetLocal:O}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash Push] Android schedule warning: {ex.Message}");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                int delaySec = Math.Max(5, (int)(targetLocal - DateTime.Now).TotalSeconds);
                var notification = new iOSNotification
                {
                    Identifier = "inkclash_daily_streak",
                    Title = title,
                    Body = body,
                    ShowInForeground = true,
                    ForegroundPresentationOption = PresentationOption.Banner | PresentationOption.Sound,
                    SoundType = NotificationSoundType.Default,
                    SoundName = IosBrandSoundFile,
                    Trigger = new iOSNotificationTimeIntervalTrigger
                    {
                        TimeInterval = TimeSpan.FromSeconds(delaySec),
                        Repeats = false
                    }
                };
                iOSNotificationCenter.ScheduleNotification(notification);
                Debug.Log($"[InkClash Push] Scheduled iOS '{IosBrandSoundFile}' notification in {delaySec}s");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash Push] iOS schedule warning: {ex.Message}");
            }
#else
            Debug.Log($"[InkClash Push] Scheduled preview reminder '{title}' for {targetLocal:O} (channel={AndroidDuelChannelId}, sound={IosBrandSoundFile})");
#endif
        }
    }
}
