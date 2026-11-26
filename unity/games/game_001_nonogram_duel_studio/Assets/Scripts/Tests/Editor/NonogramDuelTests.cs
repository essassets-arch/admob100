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

        [Test]
        public void MeritCharacterUnlock_BlocksLowLevelEvenWithInfiniteCoins_ZeroPayToWin()
        {
            var roster = new CharacterRosterManager();
            int whaleCoins = 99999;

            // Level 5 player CANNOT buy Level 100 Emperor Ryu even with 99,999 coins!
            var blockedLevel = roster.TryUnlockWithLevelAndCoins("char_18_emperor_ryu", playerLevel: 5, ref whaleCoins);
            Assert.IsFalse(blockedLevel.Success);
            Assert.IsTrue(blockedLevel.BlockedByLevel);
            Assert.AreEqual(99999, whaleCoins);

            // Level 100 player with too few coins is blocked cleanly
            int brokeCoins = 500;
            var blockedCoins = roster.TryUnlockWithLevelAndCoins("char_18_emperor_ryu", playerLevel: 100, ref brokeCoins);
            Assert.IsFalse(blockedCoins.Success);
            Assert.IsTrue(blockedCoins.BlockedByCoins);

            // Level 100 player with earned coins unlocks cleanly!
            int earnedCoins = 3000;
            var ok = roster.TryUnlockWithLevelAndCoins("char_18_emperor_ryu", playerLevel: 100, ref earnedCoins);
            Assert.IsTrue(ok.Success);
            Assert.IsTrue(roster.IsUnlocked("char_18_emperor_ryu"));
            Assert.Less(earnedCoins, 3000);
        }

        [Test]
        public void DailyRewardCalendar_IsUtcIdempotentAndAdvancesStreak()
        {
            var daily = new DailyRewardManager();
            var day1 = new System.DateTime(2026, 11, 26, 10, 0, 0, System.DateTimeKind.Utc);
            Assert.IsTrue(daily.CanClaimToday(day1));

            var claim1 = daily.ClaimToday(day1, doubledViaRewardedAd: false);
            Assert.IsTrue(claim1.Claimed);
            Assert.AreEqual(1, claim1.DayClaimed);
            Assert.AreEqual(120, claim1.CoinsAwarded);

            // Duplicate claim on the same UTC date is strictly blocked!
            var dup = daily.ClaimToday(day1.AddHours(3), doubledViaRewardedAd: true);
            Assert.IsFalse(dup.Claimed);

            // Next UTC day advances cleanly to Day 2 with 2x multiplier
            var claim2 = daily.ClaimToday(day1.AddDays(1), doubledViaRewardedAd: true);
            Assert.IsTrue(claim2.Claimed);
            Assert.AreEqual(2, claim2.DayClaimed);
            Assert.AreEqual(4, claim2.HintsAwarded);
        }

        [Test]
        public void BrainSpeedIndex_RewardsFasterAccurateSolversWithHigherGlobalPercentile()
        {
            var fast = BrainSpeedCalculator.EvaluateMatch(boardSize: 5, difficultyScore: 30, solveTimeSeconds: 12f, mistakes: 0, totalInkCells: 16, crossClears: 2);
            var slow = BrainSpeedCalculator.EvaluateMatch(boardSize: 5, difficultyScore: 30, solveTimeSeconds: 58f, mistakes: 4, totalInkCells: 16, crossClears: 0);

            Assert.Greater(fast.BsiScore, slow.BsiScore);
            Assert.Less(fast.GlobalTopPercent, slow.GlobalTopPercent);
            Assert.Less(fast.EstimatedGlobalRank, slow.EstimatedGlobalRank);
        }

        [Test]
        public void CuratedPixelArtLibrary_GeneratesValidZeroGuessSagaLevels()
        {
            for (int lv = 1; lv <= CuratedArtLibrary.StarterArtworks.Length; lv++)
            {
                var p = NonogramSolver.GenerateKyotoSagaLevel(lv);
                Assert.AreEqual(5, p.Size);
                Assert.Greater(p.TotalInkCells, 0);
                Assert.Greater(p.DifficultyScore, 0);
                Assert.IsTrue(NonogramSolver.IsZeroGuessSolvable(p.RowClues, p.ColClues), $"Artwork level {lv} ({p.Title}) must be zero-guess solvable");
            }
        }
    }
}
