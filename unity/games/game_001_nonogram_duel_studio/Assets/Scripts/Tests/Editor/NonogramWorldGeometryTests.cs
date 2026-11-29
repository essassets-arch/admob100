using Emperor.NonogramDuel.Core;
using NUnit.Framework;
using UnityEngine;

namespace Emperor.NonogramDuel.Tests
{
    /// <summary>
    /// Single-Source Mathematical WorldGeometry Alignment Tests for InkClash Nonogram (#001).
    /// Verifies 0.00px drift between clue gutters and center-anchored grid cells across all sizes & mobile viewports.
    /// </summary>
    public class NonogramWorldGeometryTests
    {
        [Test]
        public void AllGridSizes_AlignRowAndColClueCentersExactlyWithCellsAcrossMobileViewports()
        {
            var viewports = new[]
            {
                new NonogramViewportSpec { Width = 390f, Height = 664f, HudTopFraction = 0.18f, HudBottomFraction = 0.24f, HorizontalMarginFraction = 0.04f },
                new NonogramViewportSpec { Width = 390f, Height = 844f, HudTopFraction = 0.18f, HudBottomFraction = 0.24f, HorizontalMarginFraction = 0.04f },
                new NonogramViewportSpec { Width = 393f, Height = 852f, HudTopFraction = 0.18f, HudBottomFraction = 0.24f, HorizontalMarginFraction = 0.04f },
                new NonogramViewportSpec { Width = 430f, Height = 932f, HudTopFraction = 0.18f, HudBottomFraction = 0.24f, HorizontalMarginFraction = 0.04f },
                new NonogramViewportSpec { Width = 360f, Height = 800f, HudTopFraction = 0.18f, HudBottomFraction = 0.24f, HorizontalMarginFraction = 0.04f },
                new NonogramViewportSpec { Width = 1080f, Height = 1920f, HudTopFraction = 0.18f, HudBottomFraction = 0.24f, HorizontalMarginFraction = 0.04f }
            };

            foreach (var vp in viewports)
            {
                foreach (int size in NonogramWorldGeometry.SupportedSizes)
                {
                    var layout = NonogramWorldGeometry.ComputeBoardLayout(size, vp);
                    Assert.AreEqual(size, layout.GridSize);
                    Assert.Greater(layout.CellSizePx, 0f);
                    Assert.AreEqual((size - 1) / 5, layout.MajorDividerIndices.Length);
                    if (size == 5 && vp.Width >= 360f)
                    {
                        Assert.GreaterOrEqual(layout.CellSizePx, 45f, $"5x5 cell tap target below 45px on {vp.Width}x{vp.Height}");
                    }

                    float frameLeft = layout.BoardFrame.Cx - layout.BoardFrame.Width * 0.5f;
                    float frameRight = layout.BoardFrame.Cx + layout.BoardFrame.Width * 0.5f;
                    float frameTop = layout.BoardFrame.Cy - layout.BoardFrame.Height * 0.5f;
                    float frameBottom = layout.BoardFrame.Cy + layout.BoardFrame.Height * 0.5f;

                    for (int r = 0; r < size; r++)
                    {
                        var rowClue = NonogramWorldGeometry.GetRowClueRect(layout, r);
                        var firstCell = NonogramWorldGeometry.GetCellRect(layout, r, 0);
                        var lastCell = NonogramWorldGeometry.GetCellRect(layout, r, size - 1);
                        Assert.AreEqual(firstCell.Cy, rowClue.Cy, 0.001f, $"Row {r} clue drifted from cell center on {size}x{size}");
                        Assert.AreEqual(firstCell.Cy, lastCell.Cy, 0.001f);
                        Assert.GreaterOrEqual(firstCell.Cx - firstCell.Width * 0.5f, frameLeft - 0.01f);
                        Assert.LessOrEqual(lastCell.Cx + lastCell.Width * 0.5f, frameRight + 0.01f);
                    }

                    for (int c = 0; c < size; c++)
                    {
                        var colClue = NonogramWorldGeometry.GetColClueRect(layout, c);
                        var topCell = NonogramWorldGeometry.GetCellRect(layout, 0, c);
                        var botCell = NonogramWorldGeometry.GetCellRect(layout, size - 1, c);
                        Assert.AreEqual(topCell.Cx, colClue.Cx, 0.001f, $"Col {c} clue drifted from cell center on {size}x{size}");
                        Assert.AreEqual(topCell.Cx, botCell.Cx, 0.001f);
                        Assert.GreaterOrEqual(topCell.Cy - topCell.Height * 0.5f, frameTop - 0.01f);
                        Assert.LessOrEqual(botCell.Cy + botCell.Height * 0.5f, frameBottom + 0.01f);
                    }
                }
            }
        }

        [Test]
        public void NonogramStudioApp_ContainsZeroCreatePrimitiveCallsForWebGlSafety()
        {
            string full = System.IO.Path.Combine(Application.dataPath, "Scripts", "NonogramStudioApp.cs");
            Assert.IsTrue(System.IO.File.Exists(full));
            string src = System.IO.File.ReadAllText(full);
            Assert.IsFalse(src.Contains("CreatePrimitive("), "NonogramStudioApp.cs MUST NOT call GameObject.CreatePrimitive!");
        }
    }
}
