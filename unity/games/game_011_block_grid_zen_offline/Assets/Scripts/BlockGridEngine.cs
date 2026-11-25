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

        public int GridSize { get; }
        public bool EnableSubgrids { get; }
        public int Score { get; private set; }
        public int ComboStreak { get; private set; }
        public int TotalClears { get; private set; }
        public int StonesSent { get; private set; }
        public int SagaTargetScore { get; private set; }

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
                    _grid[r, c] = v == CellCrackedStone ? CellCrackedStone : v == CellBlock ? CellBlock : CellEmpty;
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
            void ClearCell(int r, int c)
            {
                if (_grid[r, c] == CellCrackedStone) crackedCleared++;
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
                TotalClears += clears;
            }
            else
            {
                ComboStreak = 0;
            }

            int basePts = piece.Cells.Length * 4;
            int clearBonus = clears > 0 ? clears * 36 * (1 + Math.Min(ComboStreak, 5)) : 0;
            int stoneBonus = crackedCleared * 25;
            int totalPts = basePts + clearBonus + stoneBonus;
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
                SagaGoalReached = SagaTargetScore > 0 && Score >= SagaTargetScore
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

        /// <summary>
        /// Rewarded Ad Revive Power-Up: clears a centered 3x3 Zen Blast zone to rescue a full board.
        /// </summary>
        public int TriggerCenterReviveBlast()
        {
            int center = GridSize / 2;
            int clearedCells = 0;
            for (int r = center - 1; r <= center + 1; r++)
            {
                for (int c = center - 1; c <= center + 1; c++)
                {
                    if (r >= 0 && r < GridSize && c >= 0 && c < GridSize && _grid[r, c] != CellEmpty)
                    {
                        _grid[r, c] = CellEmpty;
                        clearedCells++;
                    }
                }
            }
            return clearedCells;
        }
    }
}
