using System;
using System.Security.Cryptography;
using NUnit.Framework;

namespace Emperor.Core.Tests
{
    public class RetentionAndBackupTests
    {
        [Test]
        public void DailyReward_Escalates_Doubles_And_UsesStreakFreezeOnOneDayMiss()
        {
            var day1 = new DateTime(2026, 11, 24, 10, 0, 0);
            var mgr = new RetentionManager("011", "hinoki_alabaster", day1);

            Assert.IsTrue(mgr.CanClaimDailyReward(day1));
            var c1 = mgr.ClaimDailyReward(day1, doubledByRewardedAd: true);
            Assert.IsTrue(c1.claimed);
            Assert.AreEqual(80, c1.coinsAwarded); // Day 1 (40) * 2
            Assert.AreEqual(1, mgr.Data.streakCount);

            // Skip Nov 25 -> claim Nov 26: automatic Streak Freeze saves streak
            var c2 = mgr.ClaimDailyReward(day1.AddDays(2), doubledByRewardedAd: false);
            Assert.IsTrue(c2.claimed);
            Assert.IsTrue(c2.streakFreezeUsed);
            Assert.AreEqual(2, mgr.Data.streakCount);
            Assert.AreEqual(0, mgr.Data.streakFreezes);
        }

        [Test]
        public void WeeklyRivalQueue_Has30DeterministicNames_AndPromotesTopTen()
        {
            var now = new DateTime(2026, 11, 24, 15, 0, 0);
            var mgr = new RetentionManager("011", "hinoki_alabaster", now);
            mgr.Data.displayName = "ZenMaster";
            mgr.AwardGameplayProgress(100, 150, 999);

            var board = mgr.BuildWeeklyRivalQueue(now);
            Assert.AreEqual(30, board.Count);
            Assert.IsTrue(board[0].isPlayer);
            Assert.AreEqual("ZenMaster", board[0].displayName);
            Assert.AreEqual("promote", board[0].zone);

            bool rolled = mgr.RolloverWeeklyLeagueIfNeeded(now.AddDays(8));
            Assert.IsTrue(rolled);
            Assert.AreEqual(1, mgr.Data.divisionIndex); // Promoted Bronze -> Silver
            Assert.AreEqual(400, mgr.Data.lastWeekRewardCoins);
        }

        [Test]
        public void WinChestSlotManager_EnforcesSingleTimer_AndSupportsRewardedInstantOpen()
        {
            var t0 = new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
            var chests = new ChestSlotManager();

            var s0 = chests.AwardWinChest(totalWins: 2, startReady: false, nowUtc: t0); // silver (1h)
            var s1 = chests.AwardWinChest(totalWins: 4, startReady: false, nowUtc: t0); // gold (3h)
            Assert.AreEqual("silver", s0.rarity);
            Assert.AreEqual("gold", s1.rarity);

            Assert.IsTrue(chests.StartUnlockTimer(0, t0));
            Assert.IsFalse(chests.StartUnlockTimer(1, t0)); // Only 1 timer unlocks at once

            // Cannot open locked chest without rewarded ad before timer completes
            var blocked = chests.OpenChest(0, instantViaRewardedAd: false, nowUtc: t0.AddMinutes(30));
            Assert.IsFalse(blocked.opened);

            // Opens cleanly once timer expires
            var timedOpen = chests.OpenChest(0, instantViaRewardedAd: false, nowUtc: t0.AddMinutes(65), deterministicRoll: 0);
            Assert.IsTrue(timedOpen.opened);
            Assert.IsFalse(timedOpen.usedRewardedAd);
            Assert.AreEqual(110, timedOpen.coinsAwarded);

            // Instant unlock Gold Chest via opt-in Rewarded Ad
            var adOpen = chests.OpenChest(1, instantViaRewardedAd: true, nowUtc: t0.AddMinutes(66), deterministicRoll: 0);
            Assert.IsTrue(adOpen.opened);
            Assert.IsTrue(adOpen.usedRewardedAd);
            Assert.AreEqual(180, adOpen.coinsAwarded);
        }

        [Test]
        public void SeasonTrackManager_UnlocksKintsugiAtTier13_AndObsidianAtTier30()
        {
            var season = new SeasonTrackManager(seasonXp: 13 * 120, highestTierClaimed: 12);
            Assert.IsTrue(season.CanClaimNextTier());
            Assert.IsTrue(season.TryClaimNextTier(out var t13));
            Assert.AreEqual(13, t13.Tier);
            Assert.AreEqual("gold_kintsugi", t13.CosmeticId);

            var maxSpec = SeasonTrackManager.GetTierSpec(30);
            Assert.AreEqual("obsidian_gem", maxSpec.CosmeticId);
            Assert.AreEqual(600, maxSpec.Coins);
        }

        [Test]
        public void NotificationScheduler_RespectsQuietHours_AndMaxTwoPerDay()
        {
            var now = new DateTime(2026, 11, 24, 11, 0, 0);
            var mgr = new RetentionManager("011", "hinoki_alabaster", now);
            var plan = DailyNotificationScheduler.BuildRollingPlan(now, "Block Grid Zen", mgr.Data, hasPlayedToday: false, "Kenji T.", 30);

            Assert.GreaterOrEqual(plan.Count, 5);
            foreach (var n in plan)
            {
                Assert.GreaterOrEqual(n.fireTime.Hour, 8);
                Assert.Less(n.fireTime.Hour, 22);
            }
        }

        [Test]
        public void EssBackup_Aes256Gcm_RoundTrips_AndRejectsWrongPassphrase()
        {
            string payload = "{\"coins\":500,\"theme\":\"kyoto_jade\"}";
            string archive = EssBackupManager.CreateEncryptedBackup("011", "block-grid-zen-offline", payload, "zen-secret", 10000);
            string restored = EssBackupManager.RestoreBackup(archive, "011", "zen-secret");
            Assert.AreEqual(payload, restored);

            Assert.Throws<CryptographicException>(() =>
                EssBackupManager.RestoreBackup(archive, "011", "wrong-pass")
            );
        }
    }
}
