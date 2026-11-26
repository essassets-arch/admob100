using System;

namespace Emperor.NonogramDuel
{
    public struct CuratedArtSpec
    {
        public string Title;
        public string ChapterName;
        public string RevealHex;
        public string[] Rows; // '#' = InkFill, '.' = Empty
    }

    /// <summary>
    /// Hand-crafted Curated Pixel-Art Puzzle Library for InkClash Saga Chapters!
    /// Every solved board transforms from sculpted 3D ceramic tiles into a vibrant named pixel illustration.
    /// </summary>
    public static class CuratedArtLibrary
    {
        public static readonly CuratedArtSpec[] StarterArtworks =
        {
            new CuratedArtSpec
            {
                Title = "Jade Heart", ChapterName = "Kyoto Bamboo Village", RevealHex = "#F43F5E",
                Rows = new[] { ".#.#.", "#####", "#####", ".###.", "..#.." }
            },
            new CuratedArtSpec
            {
                Title = "Imperial Crown", ChapterName = "Kyoto Bamboo Village", RevealHex = "#F59E0B",
                Rows = new[] { "#.#.#", "#####", "#####", ".###.", "#####" }
            },
            new CuratedArtSpec
            {
                Title = "Kyoto Lantern", ChapterName = "Kyoto Bamboo Village", RevealHex = "#F97316",
                Rows = new[] { "..#..", ".###.", "#####", ".###.", "..#.." }
            },
            new CuratedArtSpec
            {
                Title = "Torii Shrine Gate", ChapterName = "Kyoto Bamboo Village", RevealHex = "#DC2626",
                Rows = new[] { "#####", ".#.#.", "#####", ".#.#.", ".#.#." }
            },
            new CuratedArtSpec
            {
                Title = "Kitsune Mask", ChapterName = "Kyoto Bamboo Village", RevealHex = "#EA580C",
                Rows = new[] { "#...#", "##.##", "#####", ".###.", "..#.." }
            },
            new CuratedArtSpec
            {
                Title = "Origami Crane", ChapterName = "Sakura River Crossing", RevealHex = "#0284C7",
                Rows = new[] { "..#..", ".###.", "#####", "..#..", ".#.#." }
            },
            new CuratedArtSpec
            {
                Title = "Sakura Blossom", ChapterName = "Sakura River Crossing", RevealHex = "#EC4899",
                Rows = new[] { ".#.#.", "#####", ".###.", "#####", ".#.#." }
            },
            new CuratedArtSpec
            {
                Title = "Shuriken Star", ChapterName = "Golden Temple Terrace", RevealHex = "#4338CA",
                Rows = new[] { "..#..", ".###.", "#####", ".###.", "..#.." }
            },
            new CuratedArtSpec
            {
                Title = "Kintsugi Cup", ChapterName = "Golden Temple Terrace", RevealHex = "#D97706",
                Rows = new[] { "#####", "#####", ".###.", "..#..", ".###." }
            },
            new CuratedArtSpec
            {
                Title = "Samurai Crest", ChapterName = "Jade Observatory", RevealHex = "#059669",
                Rows = new[] { "#...#", ".###.", "#####", ".###.", "#.#.#" }
            },
            new CuratedArtSpec
            {
                Title = "Crescent Moon", ChapterName = "Imperial Cloud Citadel", RevealHex = "#7C3AED",
                Rows = new[] { ".###.", "##...", "##...", "##...", ".###." }
            },
            new CuratedArtSpec
            {
                Title = "Emperor Trophy", ChapterName = "Emperor Crown Peak", RevealHex = "#F59E0B",
                Rows = new[] { "#####", "#####", ".###.", "..#..", "#####" }
            }
        };

        public static string GetChapterNameForLevel(int level)
        {
            if (level <= 15) return "Kyoto Bamboo Village";
            if (level <= 40) return "Sakura River Crossing";
            if (level <= 80) return "Golden Temple Terrace";
            if (level <= 140) return "Jade Observatory";
            if (level <= 240) return "Imperial Cloud Citadel";
            return "Emperor Crown Peak";
        }

        public static string GetChapterAccentHex(int level)
        {
            if (level <= 15) return "#059669";
            if (level <= 40) return "#EC4899";
            if (level <= 80) return "#D97706";
            if (level <= 140) return "#0284C7";
            if (level <= 240) return "#6D28D9";
            return "#2563EB";
        }

        public static NonogramPuzzleData TryBuildCuratedSagaLevel(int levelNumber)
        {
            if (levelNumber < 1 || levelNumber > StarterArtworks.Length) return null;
            var spec = StarterArtworks[levelNumber - 1];
            int n = spec.Rows.Length;
            var grid = new int[n, n];
            int total = 0;
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    int v = spec.Rows[r][c] == '#' ? 1 : 0;
                    grid[r, c] = v;
                    if (v == 1) total++;
                }
            }
            var (rc, cc) = NonogramSolver.ComputeBoardClues(grid);
            int passes = Math.Max(1, NonogramSolver.MeasureZeroGuessDepth(rc, cc));
            return new NonogramPuzzleData
            {
                PuzzleId = $"saga_art_{levelNumber:D3}",
                Title = spec.Title,
                Size = n,
                TotalInkCells = total,
                LogicPasses = passes,
                DifficultyScore = Math.Clamp(12 + levelNumber * 3 + passes * 4, 1, 100),
                DifficultyTier = levelNumber <= 5 ? "Novice" : "Adept",
                RevealAccentHex = spec.RevealHex,
                Solution = grid,
                RowClues = rc,
                ColClues = cc
            };
        }
    }
}
