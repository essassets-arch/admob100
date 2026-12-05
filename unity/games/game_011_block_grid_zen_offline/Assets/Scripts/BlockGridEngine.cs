using System;
using System.Collections.Generic;
using System.Text;

namespace Emperor.BlockGridZen
{
    public struct CellCoord
    {
        public int Row;
        public int Col;
        public CellCoord(int r, int c) { Row = r; Col = c; }
    }

    public class BlockPiece
    {
        public string Id;
        public CellCoord[] Cells;

        public BlockPiece RotateClockwise(int turns = 1)
        {
            int normTurns = ((turns % 4) + 4) % 4;
            if (normTurns == 0) return this;

            var current = Cells;
            for (int t = 0; t < normTurns; t++)
            {
                int maxR = 0;
                foreach (var c in current) if (c.Row > maxR) maxR = c.Row;
                var rotated = new CellCoord[current.Length];
                for (int i = 0; i < current.Length; i++)
                    rotated[i] = new CellCoord(current[i].Col, maxR - current[i].Row);
                current = Normalize(rotated);
            }
            return new BlockPiece { Id = $"{Id}_r{normTurns}", Cells = current };
        }

        private static CellCoord[] Normalize(CellCoord[] raw)
        {
            int minR = int.MaxValue, minC = int.MaxValue;
            foreach (var c in raw)
            {
                if (c.Row < minR) minR = c.Row;
                if (c.Col < minC) minC = c.Col;
            }
            var norm = new CellCoord[raw.Length];
            for (int i = 0; i < raw.Length; i++)
                norm[i] = new CellCoord(raw[i].Row - minR, raw[i].Col - minC);
            return norm;
        }
    }

    public enum ZenLevelObjectiveType
    {
        ScoreTarget = 0,
        ShatterStones = 1,
        CollectGems = 2,
        ComboMastery = 3,
        GrandmasterMix = 4
    }

    public struct ZenChapterDef
    {
        public int ChapterIndex; // 0..4
        public string Name;
        public string Subtitle;
        public int StartLevel;
        public int EndLevel;
        public string RecommendedThemeId;
    }

    public struct ZenLevelDef
    {
        public int LevelNumber; // 1..25
        public int ChapterIndex;
        public string Title;
        public ZenLevelObjectiveType ObjectiveType;
        public int TargetScore;
        public int TargetStones;
        public int TargetGems;
        public int TargetCombos;
        public int PreSeedStones;
        public int PreSeedGems;
        public int Star2Score;
        public int Star3Score;

        public string GetObjectiveSummary() => ObjectiveType switch
        {
            ZenLevelObjectiveType.ShatterStones => $"SHATTER {TargetStones} STONES",
            ZenLevelObjectiveType.CollectGems => $"COLLECT {TargetGems} AMBER GEMS",
            ZenLevelObjectiveType.ComboMastery => $"SCORE {TargetScore} + {TargetCombos} COMBOS",
            ZenLevelObjectiveType.GrandmasterMix => $"{TargetGems} GEMS + {TargetStones} STONES",
            _ => $"REACH {TargetScore:N0} PTS"
        };

        public int ComputeStars(int score, bool objectiveMet)
        {
            if (!objectiveMet) return 0;
            if (score >= Star3Score) return 3;
            if (score >= Star2Score) return 2;
            return 1;
        }
    }

    public struct PlacementOutcome
    {
        public bool Placed;
        public int LinesCleared;
        public int SubgridsCleared;
        public int TotalClears;
        public int PointsEarned;
        public int ComboStreak;
        public int AttackStonesTriggered;
        public int CrackedStonesCleared;
        public int GemsCollected;
        public bool BoardClearedBonus;
        public bool SagaGoalReached;
    }

    /// <summary>
    /// Pure deterministic C# 9x9 Woodoku & 10x10 Classic Block Grid Engine.
    /// Byte-for-byte 1:1 parity with Cloudflare `services/game-server-cf/src/engine/blockGrid.ts`:
    /// - Identical 12-piece library & FNV-1a + XorShift32 seeded tray generator for Same-Seed 1v1 Duels.
    /// - Cell values: 0 = Empty, 1 = Player Block, 2 = Cracked Stone Attack Block.
    /// - 2+ simultaneous clears trigger 1..2 Cracked Stone attacks against rival in 1v1 mode.
    /// - Compact 21-hex-char 81-bit occupancy serialization for real-time opponent mini-board HUD.
    /// </summary>
    public class BlockGridEngine
    {
        public const int CellEmpty = 0;
        public const int CellBlock = 1;
        public const int CellCrackedStone = 2;
        public const int CellAmberGem = 3;

        public int GridSize { get; }
        public bool EnableSubgrids { get; }
        public int Score { get; private set; }
        public int ComboStreak { get; private set; }
        public int MaxComboStreak { get; private set; }
        public int MultiClearCount { get; private set; }
        public int TotalClears { get; private set; }
        public int StonesSent { get; private set; }
        public int TotalStonesCleared { get; private set; }
        public int TotalGemsCollected { get; private set; }
        public int BoardClearsCount { get; private set; }
        public int SagaTargetScore { get; private set; }
        public int TargetStones { get; private set; }
        public int TargetGems { get; private set; }
        public int TargetCombos { get; private set; }

        public static readonly ZenChapterDef[] Chapters =
        {
            new ZenChapterDef { ChapterIndex = 0, Name = "Kyoto Bamboo Grove", Subtitle = "Learn smooth flow & 3x3 harmony", StartLevel = 1, EndLevel = 5, RecommendedThemeId = "hinoki_alabaster" },
            new ZenChapterDef { ChapterIndex = 1, Name = "Hinoki Tea House", Subtitle = "Shatter ancient cracked stones", StartLevel = 6, EndLevel = 10, RecommendedThemeId = "walnut_brass" },
            new ZenChapterDef { ChapterIndex = 2, Name = "Jade Koi Pond", Subtitle = "Harvest luminous golden amber gems", StartLevel = 11, EndLevel = 15, RecommendedThemeId = "kyoto_jade" },
            new ZenChapterDef { ChapterIndex = 3, Name = "Kintsugi Pavilion", Subtitle = "Chain combos & master golden seams", StartLevel = 16, EndLevel = 20, RecommendedThemeId = "gold_kintsugi" },
            new ZenChapterDef { ChapterIndex = 4, Name = "Obsidian Mountain Shrine", Subtitle = "Grandmaster trials of stones & gems", StartLevel = 21, EndLevel = 25, RecommendedThemeId = "obsidian_gem" }
        };

        public static ZenLevelDef GetLevelDef(int levelNumber)
        {
            int lv = Math.Max(1, Math.Min(25, levelNumber));
            int ch = (lv - 1) / 5;
            int idxInCh = (lv - 1) % 5; // 0..4
            switch (ch)
            {
                case 0: // Kyoto Bamboo Grove — Score Mastery + intro stone on Lv 5
                    if (idxInCh == 4)
                    {
                        return new ZenLevelDef
                        {
                            LevelNumber = lv, ChapterIndex = ch, Title = "Stone Gate Trial",
                            ObjectiveType = ZenLevelObjectiveType.ShatterStones,
                            TargetScore = 0, TargetStones = 4, PreSeedStones = 4,
                            Star2Score = 720, Star3Score = 1080
                        };
                    }
                    int sc0 = 360 + idxInCh * 120;
                    return new ZenLevelDef
                    {
                        LevelNumber = lv, ChapterIndex = ch, Title = $"Bamboo Flow {idxInCh + 1}",
                        ObjectiveType = ZenLevelObjectiveType.ScoreTarget,
                        TargetScore = sc0, Star2Score = sc0 + 260, Star3Score = sc0 + 540
                    };

                case 1: // Hinoki Tea House — Shatter Cracked Stones
                    int st1 = 4 + idxInCh;
                    return new ZenLevelDef
                    {
                        LevelNumber = lv, ChapterIndex = ch, Title = $"Cedar Carving {idxInCh + 1}",
                        ObjectiveType = ZenLevelObjectiveType.ShatterStones,
                        TargetScore = 0, TargetStones = st1, PreSeedStones = st1,
                        Star2Score = 760 + idxInCh * 110, Star3Score = 1160 + idxInCh * 140
                    };

                case 2: // Jade Koi Pond — Collect Golden Amber Gems
                    int gm2 = 4 + idxInCh;
                    return new ZenLevelDef
                    {
                        LevelNumber = lv, ChapterIndex = ch, Title = $"Amber Harvest {idxInCh + 1}",
                        ObjectiveType = ZenLevelObjectiveType.CollectGems,
                        TargetScore = 0, TargetGems = gm2, PreSeedGems = gm2,
                        Star2Score = 820 + idxInCh * 120, Star3Score = 1240 + idxInCh * 150
                    };

                case 3: // Kintsugi Pavilion — Combo Mastery + Stones
                    int sc3 = 820 + idxInCh * 120;
                    int cb3 = 2 + (idxInCh >= 2 ? 1 : 0) + (idxInCh == 4 ? 1 : 0);
                    return new ZenLevelDef
                    {
                        LevelNumber = lv, ChapterIndex = ch, Title = $"Golden Seam {idxInCh + 1}",
                        ObjectiveType = ZenLevelObjectiveType.ComboMastery,
                        TargetScore = sc3, TargetCombos = cb3, PreSeedStones = 3 + idxInCh / 2,
                        Star2Score = sc3 + 320, Star3Score = sc3 + 640
                    };

                default: // Obsidian Mountain Shrine — Grandmaster Mix
                    int gm4 = 4 + (idxInCh + 1) / 2;
                    int st4 = 4 + idxInCh / 2;
                    return new ZenLevelDef
                    {
                        LevelNumber = lv, ChapterIndex = ch, Title = $"Shrine Trial {idxInCh + 1}",
                        ObjectiveType = ZenLevelObjectiveType.GrandmasterMix,
                        TargetScore = 0, TargetGems = gm4, TargetStones = st4,
                        PreSeedGems = gm4, PreSeedStones = st4,
                        Star2Score = 1050 + idxInCh * 140, Star3Score = 1520 + idxInCh * 180
                    };
            }
        }

        private readonly int[,] _grid;

        public static readonly BlockPiece[] PieceLibrary =
        {
            new BlockPiece { Id = "dot", Cells = new[] { new CellCoord(0, 0) } },
            new BlockPiece { Id = "bar2h", Cells = new[] { new CellCoord(0, 0), new CellCoord(0, 1) } },
            new BlockPiece { Id = "bar3h", Cells = new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(0, 2) } },
            new BlockPiece { Id = "bar4h", Cells = new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(0, 2), new CellCoord(0, 3) } },
            new BlockPiece { Id = "bar3v", Cells = new[] { new CellCoord(0, 0), new CellCoord(1, 0), new CellCoord(2, 0) } },
            new BlockPiece { Id = "sq2", Cells = new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(1, 0), new CellCoord(1, 1) } },
            new BlockPiece { Id = "l3", Cells = new[] { new CellCoord(0, 0), new CellCoord(1, 0), new CellCoord(1, 1) } },
            new BlockPiece { Id = "l4", Cells = new[] { new CellCoord(0, 0), new CellCoord(1, 0), new CellCoord(2, 0), new CellCoord(2, 1) } },
            new BlockPiece { Id = "t4", Cells = new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(0, 2), new CellCoord(1, 1) } },
            new BlockPiece { Id = "z4", Cells = new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(1, 1), new CellCoord(1, 2) } },
            new BlockPiece { Id = "sq3", Cells = new[] {
                new CellCoord(0,0), new CellCoord(0,1), new CellCoord(0,2),
                new CellCoord(1,0), new CellCoord(1,1), new CellCoord(1,2),
                new CellCoord(2,0), new CellCoord(2,1), new CellCoord(2,2)
            }},
            new BlockPiece { Id = "plus5", Cells = new[] {
                new CellCoord(0,1), new CellCoord(1,0), new CellCoord(1,1), new CellCoord(1,2), new CellCoord(2,1)
            }}
        };

        public BlockGridEngine(int gridSize = 9, int sagaTargetScore = 600)
        {
            GridSize = gridSize == 10 ? 10 : 9;
            EnableSubgrids = GridSize == 9;
            SagaTargetScore = sagaTargetScore;
            _grid = new int[GridSize, GridSize];
        }

        public static uint Fnv1a32(string input)
        {
            unchecked
            {
                uint h = 2166136261u;
                for (int i = 0; i < input.Length; i++)
                {
                    h ^= input[i];
                    h *= 16777619u;
                }
                return h;
            }
        }

        public static uint XorShift32(uint state)
        {
            unchecked
            {
                uint x = state == 0u ? 0x6D2B79F5u : state;
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
                return x;
            }
        }

        /// <summary>
        /// Generates identical 3-piece tray indices matching Cloudflare MatchRoomDO bit-for-bit.
        /// </summary>
        public static int[] GenerateDeterministicTray(string matchSeed, int trayIndex)
        {
            uint s = Fnv1a32($"{matchSeed}:tray:{trayIndex}");
            var indices = new int[3];
            uint libLen = (uint)PieceLibrary.Length;
            for (int i = 0; i < 3; i++)
            {
                s = XorShift32(s);
                indices[i] = (int)(s % libLen);
            }
            return indices;
        }

        public static int ComputeAttackStones(int totalClears)
        {
            if (totalClears >= 3) return 2;
            if (totalClears >= 2) return 1;
            return 0;
        }

        public int GetCell(int r, int c) => _grid[r, c];

        public int[] ExportCells()
        {
            var flat = new int[GridSize * GridSize];
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    flat[r * GridSize + c] = _grid[r, c];
            return flat;
        }

        public void LoadCells(int[] flatCells)
        {
            if (flatCells == null || flatCells.Length != GridSize * GridSize)
                throw new ArgumentException($"Expected {GridSize * GridSize} cells.");

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    int v = flatCells[r * GridSize + c];
                    _grid[r, c] = (v >= CellEmpty && v <= CellAmberGem) ? v : CellEmpty;
                }
            }
        }

        public bool CanPlace(BlockPiece piece, int originRow, int originCol)
        {
            foreach (var cell in piece.Cells)
            {
                int r = originRow + cell.Row;
                int c = originCol + cell.Col;
                if (r < 0 || r >= GridSize || c < 0 || c >= GridSize) return false;
                if (_grid[r, c] != CellEmpty) return false;
            }
            return true;
        }

        public bool HasAnyValidMove(IEnumerable<BlockPiece> trayPieces)
        {
            foreach (var p in trayPieces)
            {
                if (p == null) continue;
                for (int r = 0; r < GridSize; r++)
                    for (int c = 0; c < GridSize; c++)
                        if (CanPlace(p, r, c)) return true;
            }
            return false;
        }

        public PlacementOutcome PlacePiece(BlockPiece piece, int originRow, int originCol)
        {
            if (!CanPlace(piece, originRow, originCol))
                return new PlacementOutcome { Placed = false, ComboStreak = ComboStreak };

            foreach (var cell in piece.Cells)
                _grid[originRow + cell.Row, originCol + cell.Col] = CellBlock;

            var fullRows = new List<int>();
            var fullCols = new List<int>();
            var fullBoxes = new List<CellCoord>();

            for (int r = 0; r < GridSize; r++)
            {
                bool full = true;
                for (int c = 0; c < GridSize; c++) if (_grid[r, c] == CellEmpty) { full = false; break; }
                if (full) fullRows.Add(r);
            }

            for (int c = 0; c < GridSize; c++)
            {
                bool full = true;
                for (int r = 0; r < GridSize; r++) if (_grid[r, c] == CellEmpty) { full = false; break; }
                if (full) fullCols.Add(c);
            }

            if (EnableSubgrids)
            {
                for (int br = 0; br < 9; br += 3)
                {
                    for (int bc = 0; bc < 9; bc += 3)
                    {
                        bool full = true;
                        for (int r = br; r < br + 3 && full; r++)
                            for (int c = bc; c < bc + 3; c++)
                                if (_grid[r, c] == CellEmpty) { full = false; break; }
                        if (full) fullBoxes.Add(new CellCoord(br, bc));
                    }
                }
            }

            int crackedCleared = 0;
            int gemsCleared = 0;
            void ClearCell(int r, int c)
            {
                if (_grid[r, c] == CellCrackedStone) crackedCleared++;
                else if (_grid[r, c] == CellAmberGem) gemsCleared++;
                _grid[r, c] = CellEmpty;
            }

            foreach (int r in fullRows)
                for (int c = 0; c < GridSize; c++) ClearCell(r, c);

            foreach (int c in fullCols)
                for (int r = 0; r < GridSize; r++) ClearCell(r, c);

            foreach (var box in fullBoxes)
                for (int r = box.Row; r < box.Row + 3; r++)
                    for (int c = box.Col; c < box.Col + 3; c++)
                        ClearCell(r, c);

            int clears = fullRows.Count + fullCols.Count + fullBoxes.Count;
            if (clears > 0)
            {
                ComboStreak += 1;
                if (ComboStreak > MaxComboStreak) MaxComboStreak = ComboStreak;
                if (clears >= 2 || ComboStreak >= 2) MultiClearCount += 1;
                TotalClears += clears;
            }
            else
            {
                ComboStreak = 0;
            }

            TotalStonesCleared += crackedCleared;
            TotalGemsCollected += gemsCleared;

            bool boardClearBonus = clears > 0 && IsBoardCompletelyEmpty();
            if (boardClearBonus) BoardClearsCount += 1;

            int basePts = piece.Cells.Length * 4;
            int clearBonus = clears > 0 ? clears * 36 * (1 + Math.Min(ComboStreak, 5)) : 0;
            int stoneBonus = crackedCleared * 25;
            int gemBonus = gemsCleared * 45;
            int emptyBonus = boardClearBonus ? 300 : 0;
            int totalPts = basePts + clearBonus + stoneBonus + gemBonus + emptyBonus;
            Score += totalPts;

            int attackStones = ComputeAttackStones(clears);
            StonesSent += attackStones;

            return new PlacementOutcome
            {
                Placed = true,
                LinesCleared = fullRows.Count + fullCols.Count,
                SubgridsCleared = fullBoxes.Count,
                TotalClears = clears,
                PointsEarned = totalPts,
                ComboStreak = ComboStreak,
                AttackStonesTriggered = attackStones,
                CrackedStonesCleared = crackedCleared,
                GemsCollected = gemsCleared,
                BoardClearedBonus = boardClearBonus,
                SagaGoalReached = IsObjectiveComplete()
            };
        }

        /// <summary>
        /// Deterministically injects Cracked Stone attack blocks (state 2) sent by opponent combos.
        /// Exact 1:1 parity with `MatchRoomDO` server injection.
        /// </summary>
        public List<CellCoord> InjectCrackedStones(int count, string seedKey)
        {
            var empty = new List<int>(GridSize * GridSize);
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    if (_grid[r, c] == CellEmpty) empty.Add(r * GridSize + c);

            var placed = new List<CellCoord>();
            if (empty.Count == 0 || count <= 0) return placed;

            uint rng = Fnv1a32(seedKey);
            int target = Math.Min(count, empty.Count);
            for (int n = 0; n < target; n++)
            {
                rng = XorShift32(rng);
                int pickIdx = (int)(rng % (uint)empty.Count);
                int flat = empty[pickIdx];
                empty.RemoveAt(pickIdx);
                int row = flat / GridSize;
                int col = flat % GridSize;
                _grid[row, col] = CellCrackedStone;
                placed.Add(new CellCoord(row, col));
            }
            return placed;
        }

        /// <summary>
        /// Compact 21-hex-char (81-bit) occupancy bitmask for live opponent silhouette mini-board HUD.
        /// </summary>
        public string EncodeMiniGridHex()
        {
            int total = GridSize * GridSize;
            var sb = new StringBuilder((total + 3) / 4);
            for (int i = 0; i < total; i += 4)
            {
                int nibble = 0;
                for (int b = 0; b < 4 && i + b < total; b++)
                {
                    int flat = i + b;
                    if (_grid[flat / GridSize, flat % GridSize] != CellEmpty)
                        nibble |= (1 << b);
                }
                sb.Append(nibble.ToString("x"));
            }
            return sb.ToString();
        }

        public static int[] DecodeMiniGridHex(string hex, int gridSize = 9)
        {
            int total = gridSize * gridSize;
            var result = new int[total];
            if (string.IsNullOrEmpty(hex)) return result;

            for (int i = 0; i < total; i += 4)
            {
                int charIdx = i >> 2;
                int nibble = charIdx < hex.Length ? Convert.ToInt32(hex[charIdx].ToString(), 16) : 0;
                for (int b = 0; b < 4 && i + b < total; b++)
                    result[i + b] = (nibble & (1 << b)) != 0 ? 1 : 0;
            }
            return result;
        }

        public bool IsBoardCompletelyEmpty()
        {
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    if (_grid[r, c] != CellEmpty) return false;
            return true;
        }

        public bool IsObjectiveComplete()
        {
            bool hasAnyObjective = SagaTargetScore > 0 || TargetStones > 0 || TargetGems > 0 || TargetCombos > 0;
            if (!hasAnyObjective) return false;
            if (SagaTargetScore > 0 && Score < SagaTargetScore) return false;
            if (TargetStones > 0 && TotalStonesCleared < TargetStones) return false;
            if (TargetGems > 0 && TotalGemsCollected < TargetGems) return false;
            if (TargetCombos > 0 && MultiClearCount < TargetCombos) return false;
            return true;
        }

        public void ConfigureObjectives(int targetScore, int targetStones, int targetGems, int targetCombos)
        {
            SagaTargetScore = Math.Max(0, targetScore);
            TargetStones = Math.Max(0, targetStones);
            TargetGems = Math.Max(0, targetGems);
            TargetCombos = Math.Max(0, targetCombos);
        }

        public void ApplyLevelSetup(ZenLevelDef level)
        {
            Array.Clear(_grid, 0, _grid.Length);
            Score = 0;
            ComboStreak = 0;
            MaxComboStreak = 0;
            MultiClearCount = 0;
            TotalClears = 0;
            TotalStonesCleared = 0;
            TotalGemsCollected = 0;
            BoardClearsCount = 0;
            ConfigureObjectives(level.TargetScore, level.TargetStones, level.TargetGems, level.TargetCombos);

            if (level.PreSeedStones > 0)
            {
                SeedSpecialCells(CellCrackedStone, level.PreSeedStones, $"bgz-lv-{level.LevelNumber}-stones");
            }
            if (level.PreSeedGems > 0)
            {
                SeedSpecialCells(CellAmberGem, level.PreSeedGems, $"bgz-lv-{level.LevelNumber}-gems");
            }
        }

        public void ApplyDailyPuzzleSetup(string yyyyMmDd, out int targetGems, out int targetStones, out int targetScore)
        {
            Array.Clear(_grid, 0, _grid.Length);
            Score = 0;
            ComboStreak = 0;
            MaxComboStreak = 0;
            MultiClearCount = 0;
            TotalClears = 0;
            TotalStonesCleared = 0;
            TotalGemsCollected = 0;
            BoardClearsCount = 0;

            uint h = Fnv1a32($"daily-zen-{yyyyMmDd}");
            targetGems = 4 + (int)(h % 3u);          // 4..6 gems
            targetStones = 3 + (int)((h >> 4) % 3u); // 3..5 stones
            targetScore = 0;
            ConfigureObjectives(targetScore, targetStones, targetGems, 0);
            SeedSpecialCells(CellCrackedStone, targetStones, $"daily-{yyyyMmDd}-stones");
            SeedSpecialCells(CellAmberGem, targetGems, $"daily-{yyyyMmDd}-gems");
        }

        public List<CellCoord> SeedSpecialCells(int cellValue, int count, string seedKey)
        {
            // Keep seeding inside rows 1..7, cols 1..7 so players always have clean perimeter openings
            var candidates = new List<int>(49);
            for (int r = 1; r < GridSize - 1; r++)
                for (int c = 1; c < GridSize - 1; c++)
                    if (_grid[r, c] == CellEmpty) candidates.Add(r * GridSize + c);

            var placed = new List<CellCoord>();
            if (candidates.Count == 0 || count <= 0) return placed;

            uint rng = Fnv1a32(seedKey);
            int target = Math.Min(count, candidates.Count);
            for (int n = 0; n < target; n++)
            {
                rng = XorShift32(rng);
                int pickIdx = (int)(rng % (uint)candidates.Count);
                int flat = candidates[pickIdx];
                candidates.RemoveAt(pickIdx);
                int row = flat / GridSize;
                int col = flat % GridSize;
                _grid[row, col] = cellValue;
                placed.Add(new CellCoord(row, col));
            }
            return placed;
        }

        /// <summary>
        /// Power-Up: Rotate all non-null pieces in the 3-slot tray 90 degrees clockwise.
        /// </summary>
        public static bool RotateTrayPieces(BlockPiece[] tray)
        {
            if (tray == null) return false;
            bool rotatedAny = false;
            for (int i = 0; i < tray.Length; i++)
            {
                if (tray[i] != null)
                {
                    tray[i] = tray[i].RotateClockwise(1);
                    rotatedAny = true;
                }
            }
            return rotatedAny;
        }

        /// <summary>
        /// Power-Up: Targeted 3x3 Zen Blast centered on (centerRow, centerCol).
        /// Shatters Cracked Stones and collects Amber Gems inside the 3x3 area toward active objectives.
        /// </summary>
        public List<CellCoord> ApplyZenBlast3x3(int centerRow, int centerCol, out int stonesCleared, out int gemsCleared)
        {
            stonesCleared = 0;
            gemsCleared = 0;
            var cleared = new List<CellCoord>(9);
            for (int r = centerRow - 1; r <= centerRow + 1; r++)
            {
                for (int c = centerCol - 1; c <= centerCol + 1; c++)
                {
                    if (r < 0 || r >= GridSize || c < 0 || c >= GridSize) continue;
                    int v = _grid[r, c];
                    if (v != CellEmpty)
                    {
                        if (v == CellCrackedStone) stonesCleared++;
                        else if (v == CellAmberGem) gemsCleared++;
                        _grid[r, c] = CellEmpty;
                        cleared.Add(new CellCoord(r, c));
                    }
                }
            }
            TotalStonesCleared += stonesCleared;
            TotalGemsCollected += gemsCleared;
            Score += cleared.Count * 15 + stonesCleared * 25 + gemsCleared * 45;
            return cleared;
        }

        /// <summary>
        /// Deals 3 pieces ensuring at least 1 fits the current board if any library piece fits (fair Swap Tray).
        /// </summary>
        public BlockPiece[] GenerateFittingTray(string seed, int trayIndex)
        {
            int[] idx = GenerateDeterministicTray(seed, trayIndex);
            var tray = new BlockPiece[3];
            for (int i = 0; i < 3; i++) tray[i] = PieceLibrary[idx[i]];
            if (HasAnyValidMove(tray)) return tray;

            for (int p = 0; p < PieceLibrary.Length; p++)
            {
                for (int r = 0; r < GridSize; r++)
                {
                    for (int c = 0; c < GridSize; c++)
                    {
                        if (CanPlace(PieceLibrary[p], r, c))
                        {
                            tray[0] = PieceLibrary[p];
                            return tray;
                        }
                    }
                }
            }
            return tray;
        }

        /// <summary>
        /// Rewarded Ad Revive Power-Up: clears a centered 3x3 Zen Blast zone to rescue a full board.
        /// </summary>
        public int TriggerCenterReviveBlast()
        {
            int center = GridSize / 2;
            var cleared = ApplyZenBlast3x3(center, center, out _, out _);
            return cleared.Count;
        }
    }
}
