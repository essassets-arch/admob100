using System;
using UnityEngine;

namespace Emperor.NonogramDuel.Core
{
    public struct NonogramViewportSpec
    {
        public float Width;
        public float Height;
        public float HudTopFraction;
        public float HudBottomFraction;
        public float HorizontalMarginFraction;
    }

    public struct NonogramRectCenter
    {
        public float Cx;
        public float Cy;
        public float Width;
        public float Height;
    }

    public struct NonogramBoardLayoutSpec
    {
        public int GridSize;
        public NonogramRectCenter BoardFrame;
        public float ClueGutterPx;
        public float GridOriginX;
        public float GridOriginY;
        public float GridTotalPx;
        public float CellPitchPx;
        public float CellGapPx;
        public float CellSizePx;
        public int[] MajorDividerIndices;
    }

    /// <summary>
    /// Single-Source Mathematical WorldGeometry for InkClash Nonogram (#001).
    /// Mirrored 1:1 with TypeScript `packages/ess-game-shared/src/geometry/nonogram.geometry.ts`.
    /// Guarantees 0.00px alignment between clue gutters and center-anchored (0.5, 0.5) grid cells
    /// across 5x5, 10x10, 15x15, and 20x20 boards on every mobile viewport.
    /// </summary>
    public static class NonogramWorldGeometry
    {
        public static readonly int[] SupportedSizes = { 5, 10, 15, 20 };
        public const float DefaultHudTopFraction = 0.18f;
        public const float DefaultHudBottomFraction = 0.24f;
        public const float DefaultHorizontalMarginFraction = 0.04f;
        public const float CellGapRatio = 0.06f;

        public static float GetClueGutterRatio(int gridSize)
        {
            return gridSize switch
            {
                <= 5 => 0.24f,
                <= 10 => 0.26f,
                <= 15 => 0.28f,
                _ => 0.30f
            };
        }

        public static NonogramBoardLayoutSpec ComputeBoardLayout(int gridSize, NonogramViewportSpec vp)
        {
            int n = Math.Clamp(gridSize, 5, 20);
            float usableTop = vp.Height * vp.HudTopFraction;
            float usableBottom = vp.Height * (1f - vp.HudBottomFraction);
            float availH = Math.Max(1f, usableBottom - usableTop);
            float availW = Math.Max(1f, vp.Width * (1f - vp.HorizontalMarginFraction * 2f));
            float boardSquarePx = Math.Min(availW, availH);

            float cx = vp.Width * 0.5f;
            float cy = usableTop + availH * 0.5f;
            float boardLeft = cx - boardSquarePx * 0.5f;
            float boardTop = cy - boardSquarePx * 0.5f;

            float gutterRatio = GetClueGutterRatio(n);
            float clueGutterPx = boardSquarePx * gutterRatio;
            float gridTotalPx = boardSquarePx - clueGutterPx;
            float gridOriginX = boardLeft + clueGutterPx;
            float gridOriginY = boardTop + clueGutterPx;

            float cellPitchPx = gridTotalPx / n;
            float cellGapPx = Math.Max(1f, cellPitchPx * CellGapRatio);
            float cellSizePx = Math.Max(1f, cellPitchPx - cellGapPx);

            int divCount = Math.Max(0, (n - 1) / 5);
            int[] dividers = new int[divCount];
            for (int i = 0; i < divCount; i++) dividers[i] = (i + 1) * 5;

            return new NonogramBoardLayoutSpec
            {
                GridSize = n,
                BoardFrame = new NonogramRectCenter { Cx = cx, Cy = cy, Width = boardSquarePx, Height = boardSquarePx },
                ClueGutterPx = clueGutterPx,
                GridOriginX = gridOriginX,
                GridOriginY = gridOriginY,
                GridTotalPx = gridTotalPx,
                CellPitchPx = cellPitchPx,
                CellGapPx = cellGapPx,
                CellSizePx = cellSizePx,
                MajorDividerIndices = dividers
            };
        }

        public static NonogramRectCenter GetCellRect(NonogramBoardLayoutSpec layout, int row, int col)
        {
            if (row < 0 || row >= layout.GridSize || col < 0 || col >= layout.GridSize)
                throw new ArgumentOutOfRangeException($"Cell ({row},{col}) out of bounds for {layout.GridSize}x{layout.GridSize}");

            return new NonogramRectCenter
            {
                Cx = layout.GridOriginX + (col + 0.5f) * layout.CellPitchPx,
                Cy = layout.GridOriginY + (row + 0.5f) * layout.CellPitchPx,
                Width = layout.CellSizePx,
                Height = layout.CellSizePx
            };
        }

        public static NonogramRectCenter GetRowClueRect(NonogramBoardLayoutSpec layout, int row)
        {
            float boardLeft = layout.BoardFrame.Cx - layout.BoardFrame.Width * 0.5f;
            return new NonogramRectCenter
            {
                Cx = boardLeft + layout.ClueGutterPx * 0.5f,
                Cy = layout.GridOriginY + (row + 0.5f) * layout.CellPitchPx,
                Width = layout.ClueGutterPx - 4f,
                Height = layout.CellSizePx
            };
        }

        public static NonogramRectCenter GetColClueRect(NonogramBoardLayoutSpec layout, int col)
        {
            float boardTop = layout.BoardFrame.Cy - layout.BoardFrame.Height * 0.5f;
            return new NonogramRectCenter
            {
                Cx = layout.GridOriginX + (col + 0.5f) * layout.CellPitchPx,
                Cy = boardTop + layout.ClueGutterPx * 0.5f,
                Width = layout.CellSizePx,
                Height = layout.ClueGutterPx - 4f
            };
        }
    }
}
