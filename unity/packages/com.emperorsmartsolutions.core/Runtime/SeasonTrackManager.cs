using System;

namespace Emperor.Core
{
    public struct SeasonTierSpec
    {
        public int Tier;
        public int RequiredXp;
        public int Coins;
        public int StreakFreezes;
        public string CosmeticId;
    }

    /// <summary>
    /// 100% Free 30-Day Season Track Manager (1:1 parity with Cloudflare `services/game-server-cf/src/lib/elo.ts`).
    /// </summary>
    public class SeasonTrackManager
    {
        public const int MaxTier = 30;
        public int SeasonXp { get; private set; }
        public int HighestTierClaimed { get; private set; }

        public SeasonTrackManager(int seasonXp = 0, int highestTierClaimed = 0)
        {
            SeasonXp = Math.Max(0, seasonXp);
            HighestTierClaimed = Math.Clamp(highestTierClaimed, 0, MaxTier);
        }

        public static SeasonTierSpec GetTierSpec(int tier)
        {
            int clamped = Math.Clamp(tier, 1, MaxTier);
            int reqXp = clamped * 120;
            if (clamped == 13)
                return new SeasonTierSpec { Tier = clamped, RequiredXp = reqXp, Coins = 100, StreakFreezes = 0, CosmeticId = "gold_kintsugi" };
            if (clamped == 30)
                return new SeasonTierSpec { Tier = clamped, RequiredXp = reqXp, Coins = 600, StreakFreezes = 2, CosmeticId = "obsidian_gem" };
            if (clamped % 5 == 0)
                return new SeasonTierSpec { Tier = clamped, RequiredXp = reqXp, Coins = 350, StreakFreezes = 1, CosmeticId = "" };
            return new SeasonTierSpec { Tier = clamped, RequiredXp = reqXp, Coins = 100 + clamped * 15, StreakFreezes = 0, CosmeticId = "" };
        }

        public int UnlockedTierCount => Math.Clamp(SeasonXp / 120, 0, MaxTier);

        public void AddSeasonXp(int xp)
        {
            SeasonXp += Math.Max(0, xp);
        }

        public bool CanClaimNextTier()
        {
            int next = HighestTierClaimed + 1;
            return next <= MaxTier && SeasonXp >= GetTierSpec(next).RequiredXp;
        }

        public bool TryClaimNextTier(out SeasonTierSpec claimedSpec)
        {
            if (!CanClaimNextTier())
            {
                claimedSpec = default;
                return false;
            }
            HighestTierClaimed += 1;
            claimedSpec = GetTierSpec(HighestTierClaimed);
            return true;
        }
    }
}
