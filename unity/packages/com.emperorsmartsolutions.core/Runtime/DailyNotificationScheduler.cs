using System;
using System.Collections.Generic;
using UnityEngine;

namespace Emperor.Core
{
    [Serializable]
    public struct PlannedUnityNotification
    {
        public string channelId;
        public string title;
        public string body;
        public DateTime fireTime;
        public string deepLinkRoute;
    }

    /// <summary>
    /// Rolling 7-Day Android 14/15-Safe Local Notification Planner for Unity 6.
    /// Enforces quiet hours (22:00 - 08:00), max 2 notifications per calendar day,
    /// explicit Android channels, and NEVER requests SCHEDULE_EXACT_ALARM.
    /// Wire the returned plan directly into `com.unity.mobile.notifications`.
    /// </summary>
    public static class DailyNotificationScheduler
    {
        public const int QuietStartHour = 22;
        public const int QuietEndHour = 8;

        public static DateTime AdjustForQuietHours(DateTime target)
        {
            if (target.Hour >= QuietStartHour)
                return target.Date.AddDays(1).AddHours(QuietEndHour);
            if (target.Hour < QuietEndHour)
                return target.Date.AddHours(QuietEndHour);
            return target;
        }

        public static List<PlannedUnityNotification> BuildRollingPlan(
            DateTime now,
            string appShortName,
            RetentionSaveData state,
            bool hasPlayedToday,
            string rivalAheadName = null,
            int rivalGapPts = 0)
        {
            var result = new List<PlannedUnityNotification>();
            var playerName = string.IsNullOrWhiteSpace(state.displayName) ? "Player" : state.displayName;
            var tier = RetentionManager.DailyCalendar[Math.Clamp(state.cycleDay - 1, 0, 6)];

            // 1. Conditional Evening Streak / Rival Overtake (only if user hasn't played today)
            if (!hasPlayedToday)
            {
                var evening = now.Date.AddHours(20);
                if (evening > now.AddMinutes(10))
                {
                    string body = !string.IsNullOrEmpty(rivalAheadName)
                        ? $"{rivalAheadName} is just {rivalGapPts} pts ahead in your Weekly Queue!"
                        : $"Claim Day {tier.day} (+{tier.coins} coins) before midnight.";
                    result.Add(new PlannedUnityNotification
                    {
                        channelId = "streak_guard",
                        title = state.streakCount > 0 ? $"Protect your {state.streakCount}-day streak, {playerName}!" : $"{appShortName}: Quick zen round?",
                        body = body,
                        fireTime = AdjustForQuietHours(evening),
                        deepLinkRoute = "daily_queue"
                    });
                }
            }

            // 2. Rolling Morning Drops (+1, +2, +3 days at 9:00 AM)
            for (int offset = 1; offset <= 3; offset++)
            {
                result.Add(new PlannedUnityNotification
                {
                    channelId = "daily_drops",
                    title = $"{appShortName} · Fresh Daily Board",
                    body = offset == 1
                        ? $"Day {tier.day} Reward (+{tier.coins} coins) is ready to claim!"
                        : $"New Zen Saga challenge & Weekly Queue points waiting for you, {playerName}.",
                    fireTime = AdjustForQuietHours(now.Date.AddDays(offset).AddHours(9)),
                    deepLinkRoute = "daily_rewards"
                });
            }

            // 3. Comeback Nudges (+48h, +96h, +7d)
            int[] comebackDays = { 2, 4, 7 };
            foreach (int d in comebackDays)
            {
                result.Add(new PlannedUnityNotification
                {
                    channelId = "weekly_league",
                    title = d == 7 ? "7-Day Return Chest Unlocked!" : $"A Zen Coin Gift awaits in {appShortName}",
                    body = "Jump back in for a relaxing 2-minute round and unlock Customize Studio themes.",
                    fireTime = AdjustForQuietHours(now.Date.AddDays(d).AddHours(18).AddMinutes(30)),
                    deepLinkRoute = "daily_rewards"
                });
            }

            // Enforce max 2 per calendar day
            result.Sort((a, b) => a.fireTime.CompareTo(b.fireTime));
            var perDay = new Dictionary<string, int>();
            var filtered = new List<PlannedUnityNotification>();
            foreach (var item in result)
            {
                if (item.fireTime <= now) continue;
                var dk = item.fireTime.ToString("yyyy-MM-dd");
                perDay.TryGetValue(dk, out int cnt);
                if (cnt >= 2) continue;
                perDay[dk] = cnt + 1;
                filtered.Add(item);
            }
            return filtered;
        }
    }
}
