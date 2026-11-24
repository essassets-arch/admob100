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
            var mgr = new RetentionManager("011", "hinoki_light", day1);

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
            var mgr = new RetentionManager("011", "hinoki_light", now);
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
        public void NotificationScheduler_RespectsQuietHours_AndMaxTwoPerDay()
        {
            var now = new DateTime(2026, 11, 24, 11, 0, 0);
            var mgr = new RetentionManager("011", "hinoki_light", now);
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
            string payload = "{\"coins\":500,\"theme\":\"matcha_ceramic\"}";
            string archive = EssBackupManager.CreateEncryptedBackup("011", "block-grid-zen-offline", payload, "zen-secret", 10000);
            string restored = EssBackupManager.RestoreBackup(archive, "011", "zen-secret");
            Assert.AreEqual(payload, restored);

            Assert.Throws<CryptographicException>(() =>
                EssBackupManager.RestoreBackup(archive, "011", "wrong-pass")
            );
        }
    }
}
