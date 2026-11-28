namespace Emperor.CarromClash.Core
{
    /// <summary>
    /// 20 Curated Deterministic Offline Trick-Shot Saga Puzzles.
    /// 1:1 Parity with TypeScript `trickShotCatalog.ts`.
    /// </summary>
    public static class CarromTrickShotCatalog
    {
        public static readonly TrickShotDefinition[] All =
        {
            // Chapter 1: Fundamentals & Clean Cuts (Levels 1-7)
            new TrickShotDefinition
            {
                Id = 1, Chapter = 1, Title = "Direct Top-Right", ParShots = 1, MaxShots = 2, CoinReward = 60, RequireQueenCover = false,
                Pieces = new[] { new TrickShotPieceSpec(PieceKind.White, 250_000L, 250_000L) }
            },
            new TrickShotDefinition
            {
                Id = 2, Chapter = 1, Title = "Mirror Diagonal", ParShots = 1, MaxShots = 2, CoinReward = 60, RequireQueenCover = false,
                Pieces = new[] { new TrickShotPieceSpec(PieceKind.White, -240_000L, 240_000L) }
            },
            new TrickShotDefinition
            {
                Id = 3, Chapter = 1, Title = "Center Tap Cut", ParShots = 1, MaxShots = 2, CoinReward = 75, RequireQueenCover = false,
                Pieces = new[] { new TrickShotPieceSpec(PieceKind.White, 140_000L, 140_000L) }
            },
            new TrickShotDefinition
            {
                Id = 4, Chapter = 1, Title = "Twin Corner Sweep", ParShots = 2, MaxShots = 3, CoinReward = 90, RequireQueenCover = false,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.White, -250_000L, 250_000L),
                    new TrickShotPieceSpec(PieceKind.White, 250_000L, 250_000L)
                }
            },
            new TrickShotDefinition
            {
                Id = 5, Chapter = 1, Title = "Straight Train", ParShots = 1, MaxShots = 2, CoinReward = 100, RequireQueenCover = false,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.White, 260_000L, 260_000L),
                    new TrickShotPieceSpec(PieceKind.White, 320_000L, 320_000L)
                }
            },
            new TrickShotDefinition
            {
                Id = 6, Chapter = 1, Title = "Back-Pocket Cut", ParShots = 1, MaxShots = 3, CoinReward = 110, RequireQueenCover = false,
                Pieces = new[] { new TrickShotPieceSpec(PieceKind.White, 330_000L, -330_000L) }
            },
            new TrickShotDefinition
            {
                Id = 7, Chapter = 1, Title = "Triad Formation", ParShots = 2, MaxShots = 4, CoinReward = 120, RequireQueenCover = false,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.White, -220_000L, 220_000L),
                    new TrickShotPieceSpec(PieceKind.White, 0L, 180_000L),
                    new TrickShotPieceSpec(PieceKind.White, 220_000L, 220_000L)
                }
            },

            // Chapter 2: Cushion Mastery & Queen Covers (Levels 8-14)
            new TrickShotDefinition
            {
                Id = 8, Chapter = 2, Title = "Top Rail Rebound", ParShots = 1, MaxShots = 3, CoinReward = 130, RequireQueenCover = false,
                Pieces = new[] { new TrickShotPieceSpec(PieceKind.White, 350_000L, -220_000L) }
            },
            new TrickShotDefinition
            {
                Id = 9, Chapter = 2, Title = "Queen First Cover", ParShots = 2, MaxShots = 3, CoinReward = 140, RequireQueenCover = true,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.Queen, -240_000L, 240_000L),
                    new TrickShotPieceSpec(PieceKind.White, 240_000L, 240_000L)
                }
            },
            new TrickShotDefinition
            {
                Id = 10, Chapter = 2, Title = "Side Wall Bank", ParShots = 1, MaxShots = 3, CoinReward = 150, RequireQueenCover = false,
                Pieces = new[] { new TrickShotPieceSpec(PieceKind.White, -340_000L, -200_000L) }
            },
            new TrickShotDefinition
            {
                Id = 11, Chapter = 2, Title = "Bank Shot Basics", ParShots = 1, MaxShots = 3, CoinReward = 150, RequireQueenCover = false,
                Pieces = new[] { new TrickShotPieceSpec(PieceKind.White, 310_000L, 80_000L) }
            },
            new TrickShotDefinition
            {
                Id = 12, Chapter = 2, Title = "Corner Cut Pocket", ParShots = 2, MaxShots = 4, CoinReward = 160, RequireQueenCover = false,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.White, 340_000L, 310_000L),
                    new TrickShotPieceSpec(PieceKind.White, -340_000L, 310_000L)
                }
            },
            new TrickShotDefinition
            {
                Id = 13, Chapter = 2, Title = "Crimson Cover Drill", ParShots = 2, MaxShots = 4, CoinReward = 180, RequireQueenCover = true,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.Queen, 0L, 0L),
                    new TrickShotPieceSpec(PieceKind.White, 200_000L, 200_000L),
                    new TrickShotPieceSpec(PieceKind.White, -200_000L, 200_000L)
                }
            },
            new TrickShotDefinition
            {
                Id = 14, Chapter = 2, Title = "Double Cushion Cover", ParShots = 2, MaxShots = 4, CoinReward = 200, RequireQueenCover = true,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.Queen, 180_000L, 180_000L),
                    new TrickShotPieceSpec(PieceKind.White, 300_000L, -260_000L)
                }
            },

            // Chapter 3: Grandmaster Splits & Cascades (Levels 15-20)
            new TrickShotDefinition
            {
                Id = 15, Chapter = 3, Title = "Twin Split Pocket", ParShots = 1, MaxShots = 3, CoinReward = 220, RequireQueenCover = false,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.White, -28_000L, 140_000L),
                    new TrickShotPieceSpec(PieceKind.White, 28_000L, 140_000L)
                }
            },
            new TrickShotDefinition
            {
                Id = 16, Chapter = 3, Title = "Club Ustad Queen", ParShots = 2, MaxShots = 4, CoinReward = 250, RequireQueenCover = true,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.Queen, 0L, 120_000L),
                    new TrickShotPieceSpec(PieceKind.White, -160_000L, 280_000L),
                    new TrickShotPieceSpec(PieceKind.White, 160_000L, 280_000L)
                }
            },
            new TrickShotDefinition
            {
                Id = 17, Chapter = 3, Title = "Four-Corner Compass", ParShots = 3, MaxShots = 5, CoinReward = 280, RequireQueenCover = false,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.White, -290_000L, -290_000L),
                    new TrickShotPieceSpec(PieceKind.White, 290_000L, -290_000L),
                    new TrickShotPieceSpec(PieceKind.White, 290_000L, 290_000L),
                    new TrickShotPieceSpec(PieceKind.White, -290_000L, 290_000L)
                }
            },
            new TrickShotDefinition
            {
                Id = 18, Chapter = 3, Title = "Center Rose Break", ParShots = 3, MaxShots = 5, CoinReward = 320, RequireQueenCover = true,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.Queen, 0L, 0L),
                    new TrickShotPieceSpec(PieceKind.White, 0L, -55_000L),
                    new TrickShotPieceSpec(PieceKind.White, 48_000L, 28_000L),
                    new TrickShotPieceSpec(PieceKind.White, -48_000L, 28_000L)
                }
            },
            new TrickShotDefinition
            {
                Id = 19, Chapter = 3, Title = "Diagonal Gauntlet", ParShots = 3, MaxShots = 5, CoinReward = 350, RequireQueenCover = false,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.White, -260_000L, 260_000L),
                    new TrickShotPieceSpec(PieceKind.White, -120_000L, 120_000L),
                    new TrickShotPieceSpec(PieceKind.White, 120_000L, 120_000L),
                    new TrickShotPieceSpec(PieceKind.White, 260_000L, 260_000L)
                }
            },
            new TrickShotDefinition
            {
                Id = 20, Chapter = 3, Title = "Championship Break Finale", ParShots = 3, MaxShots = 6, CoinReward = 500, RequireQueenCover = true,
                Pieces = new[]
                {
                    new TrickShotPieceSpec(PieceKind.Queen, 0L, 0L),
                    new TrickShotPieceSpec(PieceKind.White, -240_000L, 240_000L),
                    new TrickShotPieceSpec(PieceKind.White, 240_000L, 240_000L),
                    new TrickShotPieceSpec(PieceKind.White, -240_000L, -240_000L),
                    new TrickShotPieceSpec(PieceKind.White, 240_000L, -240_000L)
                }
            }
        };

        public static TrickShotDefinition GetById(int id)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Id == id) return All[i];
            }
            return null;
        }
    }
}
