using System.Collections.Generic;
using Emperor.Core;
using NUnit.Framework;

namespace Emperor.NonogramDuel.Tests
{
    public class NonogramDuelTests
    {
        [Test]
        public void SameSeedDuelPuzzle_IsDeterministicAndZeroGuessSolvable()
        {
            var a = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-unit-01", 5);
            var b = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-unit-01", 5);
            Assert.AreEqual(a.TotalInkCells, b.TotalInkCells);
            Assert.IsTrue(NonogramSolver.IsZeroGuessSolvable(a.RowClues, a.ColClues));

            var ranked10 = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-ranked-10", 10);
            Assert.AreEqual(10, ranked10.Size);
            Assert.IsTrue(NonogramSolver.IsZeroGuessSolvable(ranked10.RowClues, ranked10.ColClues));
        }

        [Test]
        public void CharacterRoster_HasAll20InkMastersAndReelEndsOnTarget()
        {
            var roster = new CharacterRosterManager();
            Assert.AreEqual(20, roster.Roster.Count);
            Assert.IsTrue(roster.IsUnlocked("char_01_kitsune_hiro"));
            Assert.IsTrue(roster.Unlock("char_18_emperor_ryu"));
            Assert.IsTrue(roster.Equip("char_18_emperor_ryu"));

            var reel = roster.BuildReelSequence("char_08_sakura_yuki", 42);
            Assert.AreEqual(8, reel.Count);
            Assert.AreEqual("char_08_sakura_yuki", reel[7]);
        }

        [Test]
        public void DualReelAnimator_ScrollsOppositeDirectionsAndSettlesAtTarget()
        {
            float leftMid = DualReelMatchmakingAnimator.ComputeCounterDirectionalOffset(0.5f, 1260f, scrollDown: true);
            float rightMid = DualReelMatchmakingAnimator.ComputeCounterDirectionalOffset(0.5f, 1260f, scrollDown: false);
            Assert.Less(leftMid, 0f);
            Assert.Greater(rightMid, 0f);

            float leftEnd = DualReelMatchmakingAnimator.ComputeCounterDirectionalOffset(1f, 1260f, scrollDown: true);
            float rightEnd = DualReelMatchmakingAnimator.ComputeCounterDirectionalOffset(1f, 1260f, scrollDown: false);
            Assert.AreEqual(-1260f, leftEnd, 0.01f);
            Assert.AreEqual(1260f, rightEnd, 0.01f);
        }

        [Test]
        public void CompletingFullBoard_Triggers100PercentAndCrossClear()
        {
            var p = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-cross-test", 5);
            var board = new CellMark[25];
            var rows = new HashSet<int>();
            var cols = new HashSet<int>();
            CellMoveOutcome last = default;
            bool sawCrossSplash = false;

            for (int r = 0; r < 5; r++)
            {
                for (int c = 0; c < 5; c++)
                {
                    if (p.Solution[r, c] == 1)
                    {
                        last = NonogramSolver.ApplyMove(p, board, rows, cols, r, c, true);
                        if (last.TriggeredCrossClearInkSplash) sawCrossSplash = true;
                    }
                }
            }

            Assert.IsTrue(last.CompletedBoard);
            Assert.AreEqual(100, last.ProgressPct);
            Assert.IsTrue(sawCrossSplash);
        }

        [Test]
        public void SharedWinChestsAndSeasonTrack_IntegrateCleanly()
        {
            var chests = new ChestSlotManager();
            var c1 = chests.AwardWinChest(totalWins: 12, startReady: true);
            Assert.AreEqual("emperor", c1.rarity);
            var reward = chests.OpenChest(0);
            Assert.IsTrue(reward.opened);
            Assert.GreaterOrEqual(reward.coinsAwarded, 340);

            var season = new SeasonTrackManager(seasonXp: 360);
            Assert.IsTrue(season.TryClaimNextTier(out var tier1));
            Assert.AreEqual(1, tier1.Tier);
        }
    }
}
