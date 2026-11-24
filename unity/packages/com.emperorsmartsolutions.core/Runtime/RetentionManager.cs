using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Emperor.Core
{
    [Serializable]
    public class DailyRewardTier
    {
        public int day;
        public int coins;
        public int xp;
        public int streakFreezes;
        public string label;
    }

    [Serializable]
    public class LeagueStanding
    {
        public string id;
        public int rank;
        public string displayName;
        public int score;
        public bool isPlayer;
        public string zone; // "promote" | "safe" | "relegate"
    }

    [Serializable]
    public class RetentionSaveData
    {
        public int version = 1;
        public string appId = "011";
        public string displayName = "You";
        public string avatarId = "crown";
        public string frameId = "classic_clean";
        public int xp = 0;

        public int coins = 120;
        public int stars = 0;
        public int streakFreezes = 1;
        public int totalEarnedCoins = 120;

        public int cycleDay = 1;
        public string lastClaimDate = "";
        public int totalDaysClaimed = 0;
        public string monthlyStampMonth = "";
        public List<string> monthlyStampDates = new List<string>();
        public int streakCount = 0;
        public int bestStreak = 0;

        public string weekKey = "";
        public int divisionIndex = 0; // 0=Bronze .. 5=Emperor Crown
        public int playerWeeklyScore = 0;
        public int lastWeekFinalRank = 0;
        public int lastWeekRewardCoins = 0;

        public List<string> unlockedCosmeticIds = new List<string> { "hinoki_light", "classic_clean" };
        public string equippedThemeId = "hinoki_light";
        public bool notificationPrimed = false;
        public bool notificationsEnabled = false;
        public int completedCoreActions = 0;
    }

    public struct DailyClaimResult
    {
        public bool claimed;
        public int claimedDay;
        public int coinsAwarded;
        public int xpAwarded;
        public int monthlyBonusCoins;
        public bool streakFreezeUsed;
    }

    /// <summary>
    /// 1:1 C# mirror of `@emperor/core-retention` (Expo TypeScript track).
    /// Powers 7-day login rewards, automatic Streak-Freeze, 30-name Weekly Rival Queue,
    /// Design Customize Studio unlocks, and Mastery XP progression in all Unity 6 games.
    /// </summary>
    public class RetentionManager
    {
        public static readonly DailyRewardTier[] DailyCalendar =
        {
            new DailyRewardTier { day = 1, coins = 40, xp = 25, streakFreezes = 0, label = "Day 1 Warmup" },
            new DailyRewardTier { day = 2, coins = 65, xp = 35, streakFreezes = 0, label = "Day 2 Spark" },
            new DailyRewardTier { day = 3, coins = 90, xp = 50, streakFreezes = 0, label = "Day 3 Momentum" },
            new DailyRewardTier { day = 4, coins = 120, xp = 65, streakFreezes = 0, label = "Day 4 Craft" },
            new DailyRewardTier { day = 5, coins = 150, xp = 85, streakFreezes = 1, label = "Day 5 + Freeze" },
            new DailyRewardTier { day = 6, coins = 210, xp = 110, streakFreezes = 0, label = "Day 6 Surge" },
            new DailyRewardTier { day = 7, coins = 350, xp = 180, streakFreezes = 1, label = "Day 7 Grand Chest" }
        };

        public static readonly string[] DivisionNames =
        {
            "Bronze Queue", "Silver Queue", "Gold Queue", "Emerald Queue", "Obsidian Queue", "Emperor Crown"
        };

        private static readonly int[] DivisionMinPts = { 60, 140, 260, 420, 650, 950 };
        private static readonly int[] DivisionMaxPts = { 420, 720, 1150, 1680, 2400, 3400 };

        private static readonly string[] RivalNames =
        {
            "Kenji T.", "Maya R.", "Lucas V.", "Priya S.", "Elena M.", "Mateo G.",
            "Hana W.", "Noah B.", "Aisha K.", "Liam O.", "Yuki N.", "Sofia D.",
            "Owen P.", "Zara H.", "Kai L.", "Clara F.", "Arjun M.", "Freya J.",
            "Daniel C.", "Nadia Z.", "Sora K.", "Leo A.", "Mina P.", "Ethan W.",
            "Ananya R.", "Hugo B.", "Chloe S.", "Tarek E.", "Rina O.", "Miles D.",
            "Isla C.", "Devon H.", "Aoi T.", "Samira N.", "Felix G.", "Nora V.",
            "Rohan K.", "Tessa L.", "Julian M.", "Mei Y.", "Caleb S.", "Layla A."
        };

        public RetentionSaveData Data { get; private set; }

        public RetentionManager(string appId, string defaultThemeId = "hinoki_light", DateTime? now = null)
        {
            var dt = now ?? DateTime.Now;
            Data = new RetentionSaveData
            {
                appId = appId,
                equippedThemeId = defaultThemeId,
                unlockedCosmeticIds = new List<string> { defaultThemeId, "classic_clean" },
                monthlyStampMonth = dt.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                weekKey = GetIsoWeekKey(dt)
            };
        }

        public void LoadFromJson(string json, DateTime? now = null)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            var loaded = JsonUtility.FromJson<RetentionSaveData>(json);
            if (loaded != null)
            {
                Data = loaded;
                RolloverWeeklyLeagueIfNeeded(now ?? DateTime.Now);
            }
        }

        public string ToJson() => JsonUtility.ToJson(Data, true);

        public static string GetIsoWeekKey(DateTime date)
        {
            var cal = CultureInfo.InvariantCulture.Calendar;
            int week = cal.GetWeekOfYear(date, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            return $"{date.Year}-W{week:00}";
        }

        public bool CanClaimDailyReward(DateTime today)
        {
            var iso = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return Data.lastClaimDate != iso;
        }

        public DailyClaimResult ClaimDailyReward(DateTime today, bool doubledByRewardedAd = false)
        {
            var iso = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (Data.lastClaimDate == iso)
                return new DailyClaimResult { claimed = false };

            int nextStreak = 1;
            bool freezeUsed = false;
            int claimedDay = Math.Clamp(Data.cycleDay, 1, 7);

            if (!string.IsNullOrEmpty(Data.lastClaimDate) &&
                DateTime.TryParseExact(Data.lastClaimDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var prevDate))
            {
                int gap = (int)Math.Round((today.Date - prevDate.Date).TotalDays);
                if (gap == 1)
                {
                    nextStreak = Data.streakCount + 1;
                }
                else if (gap == 2 && Data.streakFreezes > 0)
                {
                    Data.streakFreezes -= 1;
                    freezeUsed = true;
                    nextStreak = Data.streakCount + 1;
                }
                else if (gap > 1)
                {
                    nextStreak = 1;
                    claimedDay = 1;
                }
            }

            var tier = DailyCalendar[(claimedDay - 1) % 7];
            int mult = doubledByRewardedAd ? 2 : 1;
            int coinsGain = tier.coins * mult;
            int xpGain = tier.xp * mult;

            var monthKey = iso.Substring(0, 7);
            if (Data.monthlyStampMonth != monthKey)
            {
                Data.monthlyStampMonth = monthKey;
                Data.monthlyStampDates.Clear();
            }
            if (!Data.monthlyStampDates.Contains(iso))
                Data.monthlyStampDates.Add(iso);

            int monthlyBonus = Data.monthlyStampDates.Count switch
            {
                7 => 200,
                15 => 450,
                25 => 900,
                _ => 0
            };

            Data.coins += coinsGain + monthlyBonus;
            Data.totalEarnedCoins += coinsGain + monthlyBonus;
            Data.xp += xpGain;
            Data.streakFreezes += tier.streakFreezes;
            Data.lastClaimDate = iso;
            Data.totalDaysClaimed += 1;
            Data.cycleDay = claimedDay >= 7 ? 1 : claimedDay + 1;
            Data.streakCount = nextStreak;
            Data.bestStreak = Math.Max(Data.bestStreak, nextStreak);
            Data.playerWeeklyScore += doubledByRewardedAd ? 30 : 20;

            return new DailyClaimResult
            {
                claimed = true,
                claimedDay = claimedDay,
                coinsAwarded = coinsGain,
                xpAwarded = xpGain,
                monthlyBonusCoins = monthlyBonus,
                streakFreezeUsed = freezeUsed
            };
        }

        public void AwardGameplayProgress(int coins, int xp, int leaguePoints, int stars = 0)
        {
            Data.coins += Math.Max(0, coins);
            Data.totalEarnedCoins += Math.Max(0, coins);
            Data.xp += Math.Max(0, xp);
            Data.stars += Math.Max(0, stars);
            Data.playerWeeklyScore += Math.Max(0, leaguePoints);
            Data.completedCoreActions += 1;
        }

        public bool UnlockAndEquipTheme(string themeId, int costCoins)
        {
            if (Data.unlockedCosmeticIds.Contains(themeId))
            {
                Data.equippedThemeId = themeId;
                return true;
            }
            if (Data.coins < costCoins) return false;
            Data.coins -= costCoins;
            Data.unlockedCosmeticIds.Add(themeId);
            Data.equippedThemeId = themeId;
            return true;
        }

        public List<LeagueStanding> BuildWeeklyRivalQueue(DateTime now)
        {
            int div = Math.Clamp(Data.divisionIndex, 0, DivisionNames.Length - 1);
            int dayMon0 = ((int)now.DayOfWeek + 6) % 7;
            double fraction = Math.Clamp((dayMon0 * 24.0 + now.Hour) / 168.0, 0.06, 1.0);

            int seed = StableHash($"{Data.appId}:{Data.weekKey}:div{div}");
            var rng = new System.Random(seed);
            var names = RivalNames.OrderBy(_ => rng.Next()).Take(29).ToList();

            var list = new List<LeagueStanding>(30);
            for (int i = 0; i < names.Count; i++)
            {
                double u = (rng.NextDouble() + rng.NextDouble()) / 2.0;
                double weeklyTarget = DivisionMinPts[div] + u * (DivisionMaxPts[div] - DivisionMinPts[div]);
                int score = Math.Max(15, (int)Math.Round(weeklyTarget * fraction));
                list.Add(new LeagueStanding
                {
                    id = $"rival_{i}",
                    displayName = names[i],
                    score = score,
                    isPlayer = false
                });
            }

            list.Add(new LeagueStanding
            {
                id = "player_self",
                displayName = string.IsNullOrWhiteSpace(Data.displayName) ? "You" : Data.displayName,
                score = Data.playerWeeklyScore,
                isPlayer = true
            });

            list.Sort((a, b) =>
            {
                int cmp = b.score.CompareTo(a.score);
                if (cmp != 0) return cmp;
                if (a.isPlayer) return -1;
                if (b.isPlayer) return 1;
                return string.CompareOrdinal(a.displayName, b.displayName);
            });

            int promoteMax = div < DivisionNames.Length - 1 ? 10 : 3;
            int relegateMin = div > 0 ? 26 : 31;
            for (int i = 0; i < list.Count; i++)
            {
                list[i].rank = i + 1;
                list[i].zone = list[i].rank <= promoteMax ? "promote" : list[i].rank >= relegateMin ? "relegate" : "safe";
            }
            return list;
        }

        public bool RolloverWeeklyLeagueIfNeeded(DateTime now)
        {
            string currentWeek = GetIsoWeekKey(now);
            if (Data.weekKey == currentWeek) return false;

            var standings = BuildWeeklyRivalQueue(now.AddDays(-1));
            var player = standings.First(s => s.isPlayer);
            int reward = player.rank switch
            {
                1 => 400,
                2 => 260,
                3 => 180,
                <= 10 => 110,
                _ => 40
            };

            if (player.zone == "promote" && Data.divisionIndex < DivisionNames.Length - 1)
                Data.divisionIndex += 1;
            else if (player.zone == "relegate" && Data.divisionIndex > 0)
                Data.divisionIndex -= 1;

            Data.coins += reward;
            Data.totalEarnedCoins += reward;
            Data.lastWeekFinalRank = player.rank;
            Data.lastWeekRewardCoins = reward;
            Data.weekKey = currentWeek;
            Data.playerWeeklyScore = 0;
            return true;
        }

        private static int StableHash(string text)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in text)
                {
                    h ^= c;
                    h *= 16777619;
                }
                return (int)(h & 0x7FFFFFFF);
            }
        }
    }
}
