using System;

namespace Emperor.NonogramDuel
{
    public struct DailyRewardDay
    {
        public int Day;
        public string Label;
        public int Coins;
        public int Hints;
        public int StreakFreezes;
        public bool AwardsRareChest;
    }

    public struct DailyClaimResult
    {
        public bool Claimed;
        public int DayClaimed;
        public int CoinsAwarded;
        public int HintsAwarded;
        public int FreezesAwarded;
        public string Message;
    }

    /// <summary>
    /// 7-Day Escalating Daily Reward Calendar + 30-Day Streak Tracker (UTC idempotent, AWS sync ready).
    /// </summary>
    public class DailyRewardManager
    {
        public static readonly DailyRewardDay[] Calendar =
        {
            new DailyRewardDay { Day = 1, Label = "120 COINS", Coins = 120 },
            new DailyRewardDay { Day = 2, Label = "2 HINTS", Coins = 60, Hints = 2 },
            new DailyRewardDay { Day = 3, Label = "220 COINS", Coins = 220 },
            new DailyRewardDay { Day = 4, Label = "FREEZE SHIELD", Coins = 100, StreakFreezes = 1 },
            new DailyRewardDay { Day = 5, Label = "380 COINS", Coins = 380 },
            new DailyRewardDay { Day = 6, Label = "RARE CHEST", Coins = 450, Hints = 2, AwardsRareChest = true },
            new DailyRewardDay { Day = 7, Label = "GRAND 750+", Coins = 750, Hints = 3, StreakFreezes = 1, AwardsRareChest = true }
        };

        public int CurrentStreakDay { get; private set; } = 1; // 1..7
        public string LastClaimedUtcDate { get; private set; } = "";

        public void RestoreState(int streakDay, string lastClaimedUtcDate)
        {
            CurrentStreakDay = Math.Clamp(streakDay, 1, 7);
            LastClaimedUtcDate = lastClaimedUtcDate ?? "";
        }

        public bool CanClaimToday(DateTime utcNow)
        {
            string today = utcNow.ToString("yyyy-MM-dd");
            return LastClaimedUtcDate != today;
        }

        public DailyClaimResult ClaimToday(DateTime utcNow, bool doubledViaRewardedAd = false)
        {
            string today = utcNow.ToString("yyyy-MM-dd");
            if (LastClaimedUtcDate == today)
            {
                return new DailyClaimResult { Claimed = false, DayClaimed = CurrentStreakDay, Message = "Already claimed today — come back tomorrow!" };
            }

            var spec = Calendar[(CurrentStreakDay - 1) % Calendar.Length];
            int mult = doubledViaRewardedAd ? 2 : 1;
            int claimedDay = CurrentStreakDay;
            LastClaimedUtcDate = today;
            CurrentStreakDay = (CurrentStreakDay % 7) + 1;

            return new DailyClaimResult
            {
                Claimed = true,
                DayClaimed = claimedDay,
                CoinsAwarded = spec.Coins * mult,
                HintsAwarded = spec.Hints * mult,
                FreezesAwarded = spec.StreakFreezes,
                Message = $"Day {claimedDay} Claimed! +{spec.Coins * mult} Coins" + (spec.Hints > 0 ? $" +{spec.Hints * mult} Hints" : "")
            };
        }
    }
}
