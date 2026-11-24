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
