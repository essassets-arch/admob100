using System;
using System.Collections.Generic;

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

        public BlockPiece RotateClockwise()
        {
            int maxR = 0;
            foreach (var c in Cells) if (c.Row > maxR) maxR = c.Row;
            var rotated = new CellCoord[Cells.Length];
            for (int i = 0; i < Cells.Length; i++)
                rotated[i] = new CellCoord(Cells[i].Col, maxR - Cells[i].Row);
            return new BlockPiece { Id = Id + "_rot", Cells = Normalize(rotated) };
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
        public int PointsEarned;
        public int ComboStreak;
        public bool SagaGoalReached;
    }

    /// <summary>
    /// Pure deterministic C# 9x9 Woodoku & 10x10 Classic Block Grid Engine.
    /// Supports row clears, column clears, 3x3 subgrid clears (on 9x9 mode),
    /// combo streak pitch/score escalation, rewarded 3x3 revive blast, and Saga target goals.
    /// </summary>
    public class BlockGridEngine
    {
        public int GridSize { get; }
        public bool EnableSubgrids { get; }
        public int Score { get; private set; }
        public int ComboStreak { get; private set; }
        public int TotalClears { get; private set; }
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

        public int GetCell(int r, int c) => _grid[r, c];

        public bool CanPlace(BlockPiece piece, int originRow, int originCol)
        {
            foreach (var cell in piece.Cells)
            {
                int r = originRow + cell.Row;
                int c = originCol + cell.Col;
                if (r < 0 || r >= GridSize || c < 0 || c >= GridSize) return false;
                if (_grid[r, c] != 0) return false;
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
                return new PlacementOutcome { Placed = false };

            foreach (var cell in piece.Cells)
                _grid[originRow + cell.Row, originCol + cell.Col] = 1;

            var fullRows = new List<int>();
            var fullCols = new List<int>();
            var fullBoxes = new List<CellCoord>();

            for (int r = 0; r < GridSize; r++)
            {
                bool full = true;
                for (int c = 0; c < GridSize; c++) if (_grid[r, c] == 0) { full = false; break; }
                if (full) fullRows.Add(r);
            }

            for (int c = 0; c < GridSize; c++)
            {
                bool full = true;
                for (int r = 0; r < GridSize; r++) if (_grid[r, c] == 0) { full = false; break; }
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
                                if (_grid[r, c] == 0) { full = false; break; }
                        if (full) fullBoxes.Add(new CellCoord(br, bc));
                    }
                }
            }

            foreach (int r in fullRows)
                for (int c = 0; c < GridSize; c++) _grid[r, c] = 0;

            foreach (int c in fullCols)
                for (int r = 0; r < GridSize; r++) _grid[r, c] = 0;

            foreach (var box in fullBoxes)
                for (int r = box.Row; r < box.Row + 3; r++)
                    for (int c = box.Col; c < box.Col + 3; c++)
                        _grid[r, c] = 0;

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
            int totalPts = basePts + clearBonus;
            Score += totalPts;

            return new PlacementOutcome
            {
                Placed = true,
                LinesCleared = fullRows.Count + fullCols.Count,
                SubgridsCleared = fullBoxes.Count,
                PointsEarned = totalPts,
                ComboStreak = ComboStreak,
                SagaGoalReached = SagaTargetScore > 0 && Score >= SagaTargetScore
            };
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
                    if (r >= 0 && r < GridSize && c >= 0 && c < GridSize && _grid[r, c] != 0)
                    {
                        _grid[r, c] = 0;
                        clearedCells++;
                    }
                }
            }
            return clearedCells;
        }
    }
}
