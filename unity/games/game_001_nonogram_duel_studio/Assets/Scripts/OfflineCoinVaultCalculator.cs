using System;

namespace Emperor.NonogramDuel
{
    [Serializable]
    public class OfflineCoinDecayConfig
    {
        public int tier1MaxSec = 180;   // 0:00 - 3:00 -> 500 coins (3 stars)
        public int tier1Coins = 500;
        public int tier2MaxSec = 240;   // 3:01 - 4:00 -> 400 coins (2 stars)
        public int tier2Coins = 400;
        public int tier3MaxSec = 300;   // 4:01 - 5:00 -> 300 coins (2 stars)
        public int tier3Coins = 300;
        public int tier4MaxSec = 420;   // 5:01 - 7:00 -> 200 coins (1 star)
        public int tier4Coins = 200;
        public int floorCoins = 100;    // 7:01+ -> permanent 100-coin floor (1 star, never 0!)
    }

    public struct OfflineVaultQuote
    {
        public int Coins;
        public int Stars;
        public string TierLabel;
        public int SecondsUntilNextDrop;
        public bool IsAtFloor;
    }

    /// <summary>
    /// Zero-Time-Limit Offline Saga "Decaying Golden Coin Vault" Engine.
    /// Players NEVER fail an offline puzzle due to a timer; faster mastery preserves the full 500-coin vault,
    /// while longer solves smoothly step down toward a dignified 100-coin floor.
    /// Supports grid-size time scaling, Ink Master Specialty grace/coin perks, and live Admin Panel overrides.
    /// </summary>
    public static class OfflineCoinVaultCalculator
    {
        public static OfflineVaultQuote Evaluate(
            float elapsedSeconds,
            int boardSize,
            int mistakes,
            OfflineCoinDecayConfig config = null,
            int specialtyGraceSeconds = 0,
            float specialtyDecaySlowdownPct = 0f,
            float specialtyCoinBonusPct = 0f,
            bool isBossStage = false)
        {
            var cfg = config ?? new OfflineCoinDecayConfig();
            float sizeScale = boardSize <= 5 ? 1.0f : boardSize <= 7 ? 1.25f : boardSize <= 10 ? 1.6f : 2.5f;

            float t1 = cfg.tier1MaxSec * sizeScale + Math.Max(0, specialtyGraceSeconds);
            float rawOverT1 = Math.Max(0f, elapsedSeconds - t1);
            float decayFactor = Math.Clamp(1f - specialtyDecaySlowdownPct, 0.5f, 1.0f);
            float effectiveElapsed = elapsedSeconds <= t1 ? elapsedSeconds : t1 + rawOverT1 * decayFactor;

            float t2 = t1 + (cfg.tier2MaxSec - cfg.tier1MaxSec) * sizeScale;
            float t3 = t2 + (cfg.tier3MaxSec - cfg.tier2MaxSec) * sizeScale;
            float t4 = t3 + (cfg.tier4MaxSec - cfg.tier3MaxSec) * sizeScale;

            int baseCoins;
            int stars;
            string label;
            int nextDropSec;
            bool atFloor = false;

            if (effectiveElapsed <= t1)
            {
                baseCoins = cfg.tier1Coins;
                stars = mistakes <= 1 ? 3 : 2;
                label = "MASTER VAULT · 3 STARS";
                nextDropSec = Math.Max(1, (int)Math.Ceiling(t1 - effectiveElapsed));
            }
            else if (effectiveElapsed <= t2)
            {
                baseCoins = cfg.tier2Coins;
                stars = 2;
                label = "GOLD VAULT · 2 STARS";
                nextDropSec = Math.Max(1, (int)Math.Ceiling(t2 - effectiveElapsed));
            }
            else if (effectiveElapsed <= t3)
            {
                baseCoins = cfg.tier3Coins;
                stars = 2;
                label = "SILVER VAULT · 2 STARS";
                nextDropSec = Math.Max(1, (int)Math.Ceiling(t3 - effectiveElapsed));
            }
            else if (effectiveElapsed <= t4)
            {
                baseCoins = cfg.tier4Coins;
                stars = 1;
                label = "BRONZE VAULT · 1 STAR";
                nextDropSec = Math.Max(1, (int)Math.Ceiling(t4 - effectiveElapsed));
            }
            else
            {
                baseCoins = cfg.floorCoins;
                stars = 1;
                label = "STEADY FLOOR · 1 STAR";
                nextDropSec = 0;
                atFloor = true;
            }

            float mult = 1f + Math.Max(0f, specialtyCoinBonusPct) + (isBossStage ? 0.25f : 0f);
            int finalCoins = Math.Max(cfg.floorCoins, (int)Math.Round(baseCoins * mult));

            return new OfflineVaultQuote
            {
                Coins = finalCoins,
                Stars = stars,
                TierLabel = label,
                SecondsUntilNextDrop = nextDropSec,
                IsAtFloor = atFloor
            };
        }
    }
}
