using System;
using System.Collections.Generic;

namespace Emperor.NonogramDuel
{
    public enum CellMark : byte
    {
        Blank = 0,
        InkFill = 1,
        CrossOut = 2
    }

    public sealed class NonogramPuzzleData
    {
        public string PuzzleId;
        public string Title;
        public int Size;
        public int TotalInkCells;
        public int LogicPasses;
        public int DifficultyScore; // 1..100
        public string DifficultyTier; // Novice | Adept | Tactician | Master | Grandmaster
        public string RevealAccentHex;
        public int[,] Solution;
        public int[][] RowClues;
        public int[][] ColClues;
    }

    public struct SagaChapterInfo
    {
        public int ChapterIndex;
        public string Name;
        public string AccentHex;
        public int StartLevel;
        public int EndLevel;
        public bool IsBossLevel;
        public string BossCharacterId;
    }

    public struct CellMoveOutcome
    {
        public bool Accepted;
        public bool IsMistake;
        public CellMark AppliedMark;
        public int NewlyClearedRows;
        public int NewlyClearedCols;
        public bool TriggeredCrossClearInkSplash;
        public int PointsEarned;
        public int ProgressPct;
        public bool CompletedBoard;
    }

    /// <summary>
    /// Zero-Guess O(N*K) Dynamic Programming Nonogram Solver & Deterministic Same-Seed Duel Generator.
    /// 1:1 mathematical parity with `services/nonogram-duel-cf/src/engine/nonogramDuel.ts`.
    /// Also drives the 1,050-level offline Kyoto Saga campaign (5x5 -> 20x20).
    /// </summary>
    public static class NonogramSolver
    {
        private static readonly string[] DuelTitles =
        {
            "Kyoto Lantern", "Origami Crest", "Kintsugi Seal", "Bamboo Shrine", "Sakura Fan",
            "Jade Pavilion", "Golden Koi", "Paper Crane", "Obsidian Gate", "Autumn Torii"
        };

        public static int[] ComputeLineClues(int[] line)
        {
            var clues = new List<int>(line.Length / 2 + 1);
            int run = 0;
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == 1) run++;
                else if (run > 0)
                {
                    clues.Add(run);
                    run = 0;
                }
            }
            if (run > 0) clues.Add(run);
            return clues.Count > 0 ? clues.ToArray() : new[] { 0 };
        }

        public static (int[][] rowClues, int[][] colClues) ComputeBoardClues(int[,] solution)
        {
            int n = solution.GetLength(0);
            var rowClues = new int[n][];
            var colClues = new int[n][];
            var buf = new int[n];

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++) buf[c] = solution[r, c];
                rowClues[r] = ComputeLineClues(buf);
            }
            for (int c = 0; c < n; c++)
            {
                for (int r = 0; r < n; r++) buf[r] = solution[r, c];
                colClues[c] = ComputeLineClues(buf);
            }
            return (rowClues, colClues);
        }

        public static bool DeduceLineForcedCells(int[] clues, CellMark[] currentLine, out CellMark[] forced)
        {
            int n = currentLine.Length;
            int[] eff = (clues.Length == 1 && clues[0] == 0) ? Array.Empty<int>() : clues;
            int k = eff.Length;

            var crossPre = new int[n + 1];
            var fillPre = new int[n + 1];
            for (int i = 0; i < n; i++)
            {
                crossPre[i + 1] = crossPre[i] + (currentLine[i] == CellMark.CrossOut ? 1 : 0);
                fillPre[i + 1] = fillPre[i] + (currentLine[i] == CellMark.InkFill ? 1 : 0);
            }

            bool HasCross(int l, int r) => crossPre[r] - crossPre[l] > 0;
            bool HasFill(int l, int r) => fillPre[r] - fillPre[l] > 0;

            var memo = new sbyte[n + 2, k + 1];
            var visited = new bool[n + 2, k + 1];
            var canFill = new bool[n];
            var canEmpty = new bool[n];

            bool Solve(int pos, int ci)
            {
                if (pos > n) pos = n;
                if (memo[pos, ci] != 0) return memo[pos, ci] == 1;
                if (ci == k)
                {
                    bool okEnd = !HasFill(pos, n);
                    memo[pos, ci] = (sbyte)(okEnd ? 1 : -1);
                    return okEnd;
                }

                int len = eff[ci];
                bool ok = false;
                if (pos < n && currentLine[pos] != CellMark.InkFill && Solve(pos + 1, ci)) ok = true;
                if (pos + len <= n && !HasCross(pos, pos + len))
                {
                    int nextPos = pos + len;
                    if (nextPos == n && Solve(n, ci + 1)) ok = true;
                    else if (nextPos < n && currentLine[nextPos] != CellMark.InkFill && Solve(nextPos + 1, ci + 1)) ok = true;
                }

                memo[pos, ci] = (sbyte)(ok ? 1 : -1);
                return ok;
            }

            if (!Solve(0, 0))
            {
                forced = (CellMark[])currentLine.Clone();
                return false;
            }

            void Mark(int pos, int ci)
            {
                if (pos > n) pos = n;
                if (visited[pos, ci]) return;
                visited[pos, ci] = true;
                if (ci == k)
                {
                    for (int i = pos; i < n; i++) canEmpty[i] = true;
                    return;
                }

                int len = eff[ci];
                if (pos < n && currentLine[pos] != CellMark.InkFill && Solve(pos + 1, ci))
                {
                    canEmpty[pos] = true;
                    Mark(pos + 1, ci);
                }
                if (pos + len <= n && !HasCross(pos, pos + len))
                {
                    int nextPos = pos + len;
                    if (nextPos == n && Solve(n, ci + 1))
                    {
                        for (int i = pos; i < nextPos; i++) canFill[i] = true;
                        Mark(n, ci + 1);
                    }
                    else if (nextPos < n && currentLine[nextPos] != CellMark.InkFill && Solve(nextPos + 1, ci + 1))
                    {
                        for (int i = pos; i < nextPos; i++) canFill[i] = true;
                        canEmpty[nextPos] = true;
                        Mark(nextPos + 1, ci + 1);
                    }
                }
            }

            Mark(0, 0);
            forced = new CellMark[n];
            for (int i = 0; i < n; i++)
            {
                if (currentLine[i] != CellMark.Blank) forced[i] = currentLine[i];
                else if (canFill[i] && !canEmpty[i]) forced[i] = CellMark.InkFill;
                else if (canEmpty[i] && !canFill[i]) forced[i] = CellMark.CrossOut;
                else forced[i] = CellMark.Blank;
            }
            return true;
        }

        public static bool IsZeroGuessSolvable(int[][] rowClues, int[][] colClues)
        {
            return MeasureZeroGuessDepth(rowClues, colClues) > 0;
        }

        /// <summary>
        /// Returns exact number of deduction passes required for zero-guess solve (0 if guessing would be needed).
        /// Drives our 6-tier difficulty curve and Brain Speed Index (BSI) par calibration.
        /// </summary>
        public static int MeasureZeroGuessDepth(int[][] rowClues, int[][] colClues)
        {
            int n = rowClues.Length;
            var board = new CellMark[n, n];
            var lineBuf = new CellMark[n];
            bool changed = true;
            int iter = 0;

            while (changed && iter < n * n + 8)
            {
                changed = false;
                iter++;
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++) lineBuf[c] = board[r, c];
                    if (!DeduceLineForcedCells(rowClues[r], lineBuf, out var forced)) return 0;
                    for (int c = 0; c < n; c++)
                    {
                        if (board[r, c] == CellMark.Blank && forced[c] != CellMark.Blank)
                        {
                            board[r, c] = forced[c];
                            changed = true;
                        }
                    }
                }
                for (int c = 0; c < n; c++)
                {
                    for (int r = 0; r < n; r++) lineBuf[r] = board[r, c];
                    if (!DeduceLineForcedCells(colClues[c], lineBuf, out var forced)) return 0;
                    for (int r = 0; r < n; r++)
                    {
                        if (board[r, c] == CellMark.Blank && forced[r] != CellMark.Blank)
                        {
                            board[r, c] = forced[r];
                            changed = true;
                        }
                    }
                }
            }

            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                    if (board[r, c] == CellMark.Blank) return 0;
            return Math.Max(1, iter - 1);
        }

        private static uint Fnv1a(string input, uint salt = 0)
        {
            uint h = 2166136261u ^ salt;
            for (int i = 0; i < input.Length; i++)
            {
                h ^= input[i];
                h *= 16777619u;
            }
            return h;
        }

        private static double NextMulberry(ref uint state)
        {
            state += 0x6D2B79F5u;
            uint t = (state ^ (state >> 15)) * (1u | state);
            t ^= t + ((t ^ (t >> 7)) * (61u | t));
            return ((t ^ (t >> 14)) / 4294967296.0);
        }

        public static NonogramPuzzleData GenerateDeterministicDuelPuzzle(string matchSeed, int boardSize = 5)
        {
            double density = boardSize <= 5 ? 0.62 : 0.65;
            string title = DuelTitles[Fnv1a(matchSeed, 17u) % (uint)DuelTitles.Length];

            for (int attempt = 0; attempt < 96; attempt++)
            {
                uint rng = Fnv1a(matchSeed, (uint)(attempt * 9973 + boardSize * 41));
                var grid = new int[boardSize, boardSize];
                bool useSym = attempt % 3 != 2;
                int half = (boardSize + 1) / 2;

                for (int r = 0; r < boardSize; r++)
                {
                    for (int c = 0; c < (useSym ? half : boardSize); c++)
                    {
                        int v = NextMulberry(ref rng) < density ? 1 : 0;
                        grid[r, c] = v;
                        if (useSym) grid[r, boardSize - 1 - c] = v;
                    }
                }

                bool allValid = true;
                for (int r = 0; r < boardSize && allValid; r++)
                {
                    bool any = false;
                    for (int c = 0; c < boardSize; c++) if (grid[r, c] == 1) any = true;
                    if (!any) allValid = false;
                }
                for (int c = 0; c < boardSize && allValid; c++)
                {
                    bool any = false;
                    for (int r = 0; r < boardSize; r++) if (grid[r, c] == 1) any = true;
                    if (!any) allValid = false;
                }
                if (!allValid) continue;

                var (rc, cc) = ComputeBoardClues(grid);
                if (IsZeroGuessSolvable(rc, cc))
                {
                    return BuildPuzzle(matchSeed, title, boardSize, grid, rc, cc);
                }
            }

            // Deterministic verified diamond crest fallback
            var fb = new int[boardSize, boardSize];
            for (int r = 0; r < boardSize; r++)
                for (int c = 0; c < boardSize; c++)
                    fb[r, c] = (r == 0 || r == boardSize - 1) && (c == 0 || c == boardSize - 1) ? 0 : 1;
            var (frc, fcc) = ComputeBoardClues(fb);
            return BuildPuzzle(matchSeed, title, boardSize, fb, frc, fcc);
        }

        public static NonogramPuzzleData GenerateKyotoSagaLevel(int levelNumber)
        {
            int clamped = Math.Clamp(levelNumber, 1, 1050);
            var curated = CuratedArtLibrary.TryBuildCuratedSagaLevel(clamped);
            if (curated != null) return curated;

            int size = clamped <= 60 ? 5 : clamped <= 450 ? 10 : 15;
            var puzzle = GenerateDeterministicDuelPuzzle($"kyoto-saga-v1-lv-{clamped}", size);
            puzzle.PuzzleId = $"saga_{clamped:D4}";
            puzzle.Title = $"{CuratedArtLibrary.GetChapterNameForLevel(clamped)} #{clamped}";
            puzzle.RevealAccentHex = CuratedArtLibrary.GetChapterAccentHex(clamped);
            return puzzle;
        }

        public static int ComputeDifficultyScore(int boardSize, int logicPasses, int totalClueSegments)
        {
            int sizeBase = boardSize <= 5 ? 12 : boardSize <= 7 ? 32 : boardSize <= 10 ? 54 : 76;
            int passWeight = Math.Min(22, logicPasses * 4);
            int clueWeight = Math.Min(12, totalClueSegments / Math.Max(1, boardSize));
            return Math.Clamp(sizeBase + passWeight + clueWeight, 1, 100);
        }

        public static string GetDifficultyTierName(int difficultyScore)
        {
            if (difficultyScore < 25) return "Novice";
            if (difficultyScore < 45) return "Adept";
            if (difficultyScore < 65) return "Tactician";
            if (difficultyScore < 85) return "Master";
            return "Grandmaster";
        }

        private static NonogramPuzzleData BuildPuzzle(string id, string title, int size, int[,] grid, int[][] rc, int[][] cc)
        {
            int total = 0;
            for (int r = 0; r < size; r++)
                for (int c = 0; c < size; c++)
                    if (grid[r, c] == 1) total++;
            int passes = Math.Max(1, MeasureZeroGuessDepth(rc, cc));
            int segs = 0;
            for (int i = 0; i < size; i++) segs += rc[i].Length + cc[i].Length;
            int diffScore = ComputeDifficultyScore(size, passes, segs);
            return new NonogramPuzzleData
            {
                PuzzleId = id,
                Title = title,
                Size = size,
                TotalInkCells = total,
                Solution = grid,
                RowClues = rc,
                ColClues = cc,
                LogicPasses = passes,
                DifficultyScore = diffScore,
                DifficultyTier = GetDifficultyTierName(diffScore),
                RevealAccentHex = size <= 5 ? "#2563EB" : size <= 10 ? "#059669" : "#F59E0B"
            };
        }

        public static CellMoveOutcome ApplyMove(
            NonogramPuzzleData puzzle,
            CellMark[] board,
            HashSet<int> clearedRows,
            HashSet<int> clearedCols,
            int row,
            int col,
            bool isFill)
        {
            int n = puzzle.Size;
            int idx = row * n + col;
            bool isMistake = false;
            int pts = 0;

            if (isFill)
            {
                if (puzzle.Solution[row, col] == 1)
                {
                    if (board[idx] != CellMark.InkFill) { board[idx] = CellMark.InkFill; pts += 25; }
                }
                else
                {
                    isMistake = true;
                    board[idx] = CellMark.CrossOut;
                    pts -= 20;
                }
            }
            else
            {
                if (board[idx] != CellMark.InkFill)
                {
                    if (puzzle.Solution[row, col] == 1)
                    {
                        isMistake = true;
                        board[idx] = CellMark.InkFill;
                        pts -= 15;
                    }
                    else
                    {
                        board[idx] = board[idx] == CellMark.CrossOut ? CellMark.Blank : CellMark.CrossOut;
                        if (board[idx] == CellMark.CrossOut) pts += 5;
                    }
                }
            }

            int newRows = 0, newCols = 0;
            for (int r = 0; r < n; r++)
            {
                if (clearedRows.Contains(r)) continue;
                bool done = true;
                for (int c = 0; c < n; c++) if (puzzle.Solution[r, c] == 1 && board[r * n + c] != CellMark.InkFill) { done = false; break; }
                if (done)
                {
                    clearedRows.Add(r);
                    newRows++;
                    pts += 65;
                    for (int c = 0; c < n; c++) if (puzzle.Solution[r, c] == 0 && board[r * n + c] == CellMark.Blank) board[r * n + c] = CellMark.CrossOut;
                }
            }
            for (int c = 0; c < n; c++)
            {
                if (clearedCols.Contains(c)) continue;
                bool done = true;
                for (int r = 0; r < n; r++) if (puzzle.Solution[r, c] == 1 && board[r * n + c] != CellMark.InkFill) { done = false; break; }
                if (done)
                {
                    clearedCols.Add(c);
                    newCols++;
                    pts += 65;
                    for (int r = 0; r < n; r++) if (puzzle.Solution[r, c] == 0 && board[r * n + c] == CellMark.Blank) board[r * n + c] = CellMark.CrossOut;
                }
            }

            bool crossSplash = newRows > 0 && newCols > 0;
            if (crossSplash) pts += 90;

            int filled = 0;
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                    if (puzzle.Solution[r, c] == 1 && board[r * n + c] == CellMark.InkFill) filled++;
            int pct = Math.Min(100, (int)Math.Round(filled * 100.0 / Math.Max(1, puzzle.TotalInkCells)));
            if (pct == 100) pts += 200;

            return new CellMoveOutcome
            {
                Accepted = true,
                IsMistake = isMistake,
                AppliedMark = board[idx],
                NewlyClearedRows = newRows,
                NewlyClearedCols = newCols,
                TriggeredCrossClearInkSplash = crossSplash,
                PointsEarned = pts,
                ProgressPct = pct,
                CompletedBoard = pct == 100
            };
        }
    }
}
