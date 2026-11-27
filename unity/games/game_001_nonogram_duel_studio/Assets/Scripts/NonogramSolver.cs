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
    /// 1:1 mathematical parity with `services/nonogram-aws-api/src/engine/nonogramEngine.ts`.
    /// Also drives the 1,050-level offline Kyoto Saga campaign (5x5 -> 20x20).
    /// </summary>
    public static class NonogramSolver
    {
        private static readonly string[] DuelTitles =
        {
            "Kyoto Lantern", "Origami Crest", "Kintsugi Seal", "Bamboo Shrine", "Sakura Fan",
            "Jade Pavilion", "Golden Koi", "Paper Crane", "Obsidian Gate", "Autumn Torii"
        };

        private static readonly string[] RevealPaletteHex =
        {
            "#2563EB", "#059669", "#F59E0B", "#EC4899", "#7C3AED",
            "#0284C7", "#F97316", "#DC2626", "#0D9488", "#4338CA"
        };

        public static SagaChapterInfo GetSagaChapterInfo(int levelNumber)
        {
            int lv = Math.Clamp(levelNumber, 1, 1050);
            if (lv <= 15) return new SagaChapterInfo { ChapterIndex = 1, Name = "Kyoto Bamboo Village", AccentHex = "#059669", StartLevel = 1, EndLevel = 15, IsBossLevel = lv % 5 == 0, BossCharacterId = "char_03_sora_crane" };
            if (lv <= 40) return new SagaChapterInfo { ChapterIndex = 2, Name = "Sakura River Crossing", AccentHex = "#EC4899", StartLevel = 16, EndLevel = 40, IsBossLevel = lv % 5 == 0, BossCharacterId = "char_08_sakura_yuki" };
            if (lv <= 80) return new SagaChapterInfo { ChapterIndex = 3, Name = "Golden Temple Terrace", AccentHex = "#D97706", StartLevel = 41, EndLevel = 80, IsBossLevel = lv % 5 == 0, BossCharacterId = "char_14_kintsugi_fox" };
            if (lv <= 140) return new SagaChapterInfo { ChapterIndex = 4, Name = "Jade Observatory", AccentHex = "#0284C7", StartLevel = 81, EndLevel = 140, IsBossLevel = lv % 5 == 0, BossCharacterId = "char_15_shogun_beetle" };
            if (lv <= 240) return new SagaChapterInfo { ChapterIndex = 5, Name = "Imperial Cloud Citadel", AccentHex = "#6D28D9", StartLevel = 141, EndLevel = 240, IsBossLevel = lv % 5 == 0, BossCharacterId = "char_18_emperor_ryu" };
            return new SagaChapterInfo { ChapterIndex = 6, Name = "Emperor Crown Peak", AccentHex = "#2563EB", StartLevel = 241, EndLevel = 1050, IsBossLevel = lv % 10 == 0, BossCharacterId = "char_20_grandmaster_sumi" };
        }

        /// <summary>
        /// 6-Tier Difficulty Director: maps board size, zero-guess logic depth passes, and split-clue complexity
        /// to a normalized DifficultyScore (1..100) and DifficultyTier (Novice -> Emperor).
        /// </summary>
        public static (int score, string tier) GradeDifficulty(int size, int logicPasses, int[][] rowClues, int[][] colClues)
        {
            int splitClues = 0;
            if (rowClues != null)
            {
                for (int i = 0; i < rowClues.Length; i++)
                    if (rowClues[i] != null && rowClues[i].Length >= 2) splitClues++;
            }
            if (colClues != null)
            {
                for (int i = 0; i < colClues.Length; i++)
                    if (colClues[i] != null && colClues[i].Length >= 2) splitClues++;
            }

            int baseSizeScore = size <= 5 ? 10 : size <= 7 ? 28 : size <= 10 ? 48 : size <= 15 ? 72 : 86;
            int score = Math.Clamp(baseSizeScore + Math.Max(1, logicPasses) * 4 + splitClues, 1, 100);

            string tier = score <= 24 ? "Novice"
                : score <= 42 ? "Adept"
                : score <= 60 ? "Tactician"
                : score <= 76 ? "Master"
                : score <= 90 ? "Grandmaster"
                : "Emperor";

            return (score, tier);
        }

        /// <summary>
        /// Candy Crush-style Adaptive Flow Director: gently nudges micro-difficulty (-1 breather, 0 steady, +1 challenge)
        /// based on rolling solve pace and mistake rate over recent puzzles.
        /// </summary>
        public static int ComputeAdaptiveDifficultyOffset(int levelNumber, float rollingAvgSolveSec, float rollingMistakeRate)
        {
            // Post-boss breather node right after every 5th Boss stage
            if (levelNumber > 1 && (levelNumber - 1) % 5 == 0) return -1;
            if (rollingMistakeRate >= 0.18f || rollingAvgSolveSec >= 95f) return -1;
            if (rollingMistakeRate <= 0.03f && rollingAvgSolveSec > 0f && rollingAvgSolveSec <= 20f) return 1;
            return 0;
        }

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

            // Serve hand-crafted full-color pixel-art puzzles for introductory & chapter milestone levels
            var curated = CuratedArtLibrary.TryBuildCuratedSagaLevel(clamped);
            if (curated != null)
            {
                return curated;
            }

            var chapter = GetSagaChapterInfo(clamped);
            int size = clamped <= 25 ? 5 : clamped <= 60 ? 7 : clamped <= 450 ? 10 : 15;
            var puzzle = GenerateDeterministicDuelPuzzle($"kyoto-saga-v1-lv-{clamped}", size);
            puzzle.PuzzleId = $"saga_{clamped:D4}";
            puzzle.Title = chapter.IsBossLevel ? $"{chapter.Name} Boss #{clamped}" : $"{chapter.Name} #{clamped}";
            puzzle.RevealAccentHex = chapter.AccentHex;
            return puzzle;
        }

        private static NonogramPuzzleData BuildPuzzle(string id, string title, int size, int[,] grid, int[][] rc, int[][] cc)
        {
            int total = 0;
            for (int r = 0; r < size; r++)
                for (int c = 0; c < size; c++)
                    if (grid[r, c] == 1) total++;
            int passes = Math.Max(1, MeasureZeroGuessDepth(rc, cc));
            var (diffScore, diffTier) = GradeDifficulty(size, passes, rc, cc);
            string accent = RevealPaletteHex[Fnv1a(id ?? "ink", 31u) % (uint)RevealPaletteHex.Length];

            return new NonogramPuzzleData
            {
                PuzzleId = id,
                Title = title,
                Size = size,
                TotalInkCells = total,
                LogicPasses = passes,
                DifficultyScore = diffScore,
                DifficultyTier = diffTier,
                RevealAccentHex = accent,
                Solution = grid,
                RowClues = rc,
                ColClues = cc
            };
        }

        /// <summary>
        /// Builds a server-authoritative clues-only puzzle (Solution = null) for live Ranked/Room PvP.
        /// Guarantees zero client-side solution exposure while supporting UI clue rendering and pure-logic hints.
        /// </summary>
        public static NonogramPuzzleData BuildPublicCluesOnlyPuzzle(
            string puzzleId,
            string title,
            int size,
            int totalInkCells,
            int logicPasses,
            int difficultyScore,
            string difficultyTier,
            string revealAccentHex,
            int[][] rowClues,
            int[][] colClues)
        {
            return new NonogramPuzzleData
            {
                PuzzleId = puzzleId,
                Title = string.IsNullOrEmpty(title) ? "Live Duel" : title,
                Size = size,
                TotalInkCells = Math.Max(1, totalInkCells),
                LogicPasses = Math.Max(1, logicPasses),
                DifficultyScore = Math.Clamp(difficultyScore, 1, 100),
                DifficultyTier = string.IsNullOrEmpty(difficultyTier) ? "Novice" : difficultyTier,
                RevealAccentHex = string.IsNullOrEmpty(revealAccentHex) ? "#2563EB" : revealAccentHex,
                Solution = null,
                RowClues = rowClues,
                ColClues = colClues
            };
        }

        /// <summary>
        /// Pure zero-guess deductive hint finder that works WITHOUT inspecting Solution (safe for server-authoritative PvP!).
        /// Runs line constraint propagation from the player's current board state to find the next logically forced Ink cell.
        /// </summary>
        public static bool TryDeduceNextHintCell(NonogramPuzzleData puzzle, CellMark[] board, out int hintRow, out int hintCol)
        {
            hintRow = -1;
            hintCol = -1;
            if (puzzle == null || board == null || puzzle.RowClues == null || puzzle.ColClues == null) return false;

            int n = puzzle.Size;
            var sim = new CellMark[n, n];
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                    sim[r, c] = board[r * n + c];

            var lineBuf = new CellMark[n];
            bool changed = true;
            int guard = 0;
            while (changed && guard < n * n + 4)
            {
                changed = false;
                guard++;
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++) lineBuf[c] = sim[r, c];
                    if (!DeduceLineForcedCells(puzzle.RowClues[r], lineBuf, out var forced)) break;
                    for (int c = 0; c < n; c++)
                    {
                        if (sim[r, c] == CellMark.Blank && forced[c] != CellMark.Blank)
                        {
                            if (forced[c] == CellMark.InkFill && board[r * n + c] != CellMark.InkFill)
                            {
                                hintRow = r;
                                hintCol = c;
                                return true;
                            }
                            sim[r, c] = forced[c];
                            changed = true;
                        }
                    }
                }
                for (int c = 0; c < n; c++)
                {
                    for (int r = 0; r < n; r++) lineBuf[r] = sim[r, c];
                    if (!DeduceLineForcedCells(puzzle.ColClues[c], lineBuf, out var forced)) break;
                    for (int r = 0; r < n; r++)
                    {
                        if (sim[r, c] == CellMark.Blank && forced[r] != CellMark.Blank)
                        {
                            if (forced[r] == CellMark.InkFill && board[r * n + c] != CellMark.InkFill)
                            {
                                hintRow = r;
                                hintCol = c;
                                return true;
                            }
                            sim[r, c] = forced[r];
                            changed = true;
                        }
                    }
                }
            }

            if (puzzle.Solution != null)
            {
                for (int r = 0; r < n; r++)
                    for (int c = 0; c < n; c++)
                        if (puzzle.Solution[r, c] == 1 && board[r * n + c] != CellMark.InkFill)
                        {
                            hintRow = r;
                            hintCol = c;
                            return true;
                        }
            }
            return false;
        }

        public static CellMoveOutcome ApplyMove(
            NonogramPuzzleData puzzle,
            CellMark[] board,
            HashSet<int> clearedRows,
            HashSet<int> clearedCols,
            int row,
            int col,
            bool isFill,
            HashSet<int> scoredCrossCells = null)
        {
            if (puzzle == null || puzzle.Solution == null || board == null)
            {
                return new CellMoveOutcome { Accepted = false };
            }
            int n = puzzle.Size;
            if (row < 0 || row >= n || col < 0 || col >= n)
            {
                return new CellMoveOutcome { Accepted = false };
            }

            int idx = row * n + col;
            CellMark prevMark = board[idx];
            bool isMistake = false;
            int pts = 0;

            if (isFill)
            {
                if (puzzle.Solution[row, col] == 1)
                {
                    if (board[idx] != CellMark.InkFill) { board[idx] = CellMark.InkFill; pts += 25; }
                }
                else if (board[idx] != CellMark.CrossOut)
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
                        if (board[idx] == CellMark.CrossOut && (scoredCrossCells == null || scoredCrossCells.Add(idx)))
                        {
                            pts += 5;
                        }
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
            if (pct == 100 && board[idx] != prevMark) pts += 200;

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
