using NUnit.Framework;

namespace Emperor.BlockGridZen.Tests
{
    public class BlockGridEngineTests
    {
        [Test]
        public void NineByNineMode_ClearsCompleted3x3Subgrid_AndAwardsComboScore()
        {
            var engine = new BlockGridEngine(9, sagaTargetScore: 500);
            var bar3 = BlockGridEngine.PieceLibrary[2]; // 1x3 horizontal

            engine.PlacePiece(bar3, 0, 0);
            engine.PlacePiece(bar3, 1, 0);
            var res = engine.PlacePiece(bar3, 2, 0);

            Assert.IsTrue(res.Placed);
            Assert.AreEqual(1, res.SubgridsCleared);
            Assert.AreEqual(1, res.ComboStreak);
            Assert.AreEqual(0, engine.GetCell(0, 0));
            Assert.Greater(engine.Score, 70);
        }

        [Test]
        public void DeterministicSameSeedTray_ProducesIdenticalPiecesForBothPlayers()
        {
            int[] p1Tray0 = BlockGridEngine.GenerateDeterministicTray("zen-seed-beta-1050", 0);
            int[] p2Tray0 = BlockGridEngine.GenerateDeterministicTray("zen-seed-beta-1050", 0);
            int[] tray1 = BlockGridEngine.GenerateDeterministicTray("zen-seed-beta-1050", 1);

            CollectionAssert.AreEqual(p1Tray0, p2Tray0);
            Assert.AreEqual(3, p1Tray0.Length);
            Assert.AreEqual(3, tray1.Length);
            foreach (int idx in p1Tray0)
            {
                Assert.GreaterOrEqual(idx, 0);
                Assert.Less(idx, BlockGridEngine.PieceLibrary.Length);
            }
        }

        [Test]
        public void CrackedStoneInjection_ClearsWithLineAndAwardsBonus()
        {
            var engine = new BlockGridEngine(9, sagaTargetScore: 0);
            var injected = engine.InjectCrackedStones(2, "seed-atk-1");
            Assert.AreEqual(2, injected.Count);
            Assert.AreEqual(BlockGridEngine.CellCrackedStone, engine.GetCell(injected[0].Row, injected[0].Col));

            // Fill remaining cells in injected[0].Row to trigger a full row clear
            var dot = BlockGridEngine.PieceLibrary[0];
            PlacementOutcome last = default;
            for (int c = 0; c < 9; c++)
            {
                if (engine.GetCell(injected[0].Row, c) == BlockGridEngine.CellEmpty)
                {
                    last = engine.PlacePiece(dot, injected[0].Row, c);
                }
            }

            Assert.IsTrue(last.Placed);
            Assert.GreaterOrEqual(last.LinesCleared, 1);
            Assert.GreaterOrEqual(last.CrackedStonesCleared, 1);
            Assert.AreEqual(BlockGridEngine.CellEmpty, engine.GetCell(injected[0].Row, injected[0].Col));
        }

        [Test]
        public void TwoUnitClear_TriggersCrackedStoneAttack_AndEncodes81BitMiniGrid()
        {
            var engine = new BlockGridEngine(9, sagaTargetScore: 0);
            var dot = BlockGridEngine.PieceLibrary[0];

            // Fill top-left 3x3 box EXCEPT (0, 2) AND fill row 0 cols 3..8
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                    if (!(r == 0 && c == 2))
                        engine.PlacePiece(dot, r, c);

            for (int c = 3; c < 9; c++)
                engine.PlacePiece(dot, 0, c);

            // Placing dot at (0, 2) simultaneously completes Row 0 AND 3x3 Box (0,0) => 2 clears => 1 Cracked Stone attack!
            var res = engine.PlacePiece(dot, 0, 2);
            Assert.IsTrue(res.Placed);
            Assert.AreEqual(1, res.LinesCleared);
            Assert.AreEqual(1, res.SubgridsCleared);
            Assert.AreEqual(2, res.TotalClears);
            Assert.AreEqual(1, res.AttackStonesTriggered);

            // Verify 81-bit mini-grid round trip
            engine.PlacePiece(BlockGridEngine.PieceLibrary[5], 4, 4); // 2x2 square at (4..5, 4..5)
            string hex = engine.EncodeMiniGridHex();
            Assert.AreEqual(21, hex.Length);
            int[] decoded = BlockGridEngine.DecodeMiniGridHex(hex, 9);
            Assert.AreEqual(1, decoded[4 * 9 + 4]);
            Assert.AreEqual(1, decoded[5 * 9 + 5]);
            Assert.AreEqual(0, decoded[0]);
        }

        [Test]
        public void ReviveCenterBlast_ClearsCenterCells()
        {
            var engine = new BlockGridEngine(9);
            var sq3 = BlockGridEngine.PieceLibrary[10]; // 3x3 block
            engine.PlacePiece(sq3, 3, 3); // fills center (3..5, 3..5) -> auto-clears subgrid immediately!
            Assert.AreEqual(0, engine.GetCell(4, 4));

            var sq2 = BlockGridEngine.PieceLibrary[5];
            engine.PlacePiece(sq2, 3, 3);
            int blasted = engine.TriggerCenterReviveBlast();
            Assert.AreEqual(4, blasted);
        }
    }
}
