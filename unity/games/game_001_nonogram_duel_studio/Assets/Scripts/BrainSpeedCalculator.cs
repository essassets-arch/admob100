using System;

namespace Emperor.NonogramDuel
{
    public struct BrainSpeedReport
    {
        public int BsiScore;          // 50 .. 200
        public float GlobalTopPercent; // e.g., 2.8 => "Top 2.8% Worldwide"
        public int EstimatedGlobalRank;
        public string SpeedBadge;
    }

    /// <summary>
    /// Computes InkClash's signature "Brain Speed Index" (BSI) measuring how fast and accurately
    /// a player thinks, deduces, and executes cross-clear combos — powering Global Rankings & Share Cards.
    /// </summary>
    public static class BrainSpeedCalculator
    {
        public static BrainSpeedReport EvaluateMatch(
            int boardSize,
            int difficultyScore,
            float solveTimeSeconds,
            int mistakes,
            int totalInkCells,
            int crossClears)
        {
            // Calibrated global par time per difficulty tier
            float parSec = boardSize <= 5
                ? 22f + difficultyScore * 0.25f
                : boardSize <= 10
                    ? 68f + difficultyScore * 0.65f
                    : 150f + difficultyScore * 1.1f;

            float effSec = Math.Max(3.5f, solveTimeSeconds);
            float mistakeRate = (float)mistakes / Math.Max(1, totalInkCells);

            double rawBsi = 100.0
                + 38.0 * Math.Log(parSec / effSec, 2.0)
                - 60.0 * mistakeRate
                + 4.5 * Math.Min(8, crossClears);

            int bsi = (int)Math.Round(Math.Clamp(rawBsi, 55.0, 198.0));

            // Normal-like percentile mapping from BSI
            float topPct = EstimateTopPercentFromBsi(bsi);
            int globalRank = Math.Max(1, (int)Math.Round(topPct * 1240.0));

            string badge = bsi >= 165 ? "GENIUS LIGHTNING"
                : bsi >= 145 ? "GRANDMASTER MIND"
                : bsi >= 125 ? "SHARP TACTICIAN"
                : bsi >= 105 ? "RISING THINKER"
                : "WARMING UP";

            return new BrainSpeedReport
            {
                BsiScore = bsi,
                GlobalTopPercent = topPct,
                EstimatedGlobalRank = globalRank,
                SpeedBadge = badge
            };
        }

        public static float EstimateTopPercentFromBsi(int bsi)
        {
            double z = (Math.Clamp(bsi, 50, 200) - 105.0) / 22.0;
            double topPct = Math.Clamp(50.0 * Math.Exp(-0.72 * Math.Max(0.0, z) * Math.Max(0.0, z) - 0.55 * z), 0.1, 99.0);
            return (float)Math.Round(topPct, 1);
        }
    }
}
