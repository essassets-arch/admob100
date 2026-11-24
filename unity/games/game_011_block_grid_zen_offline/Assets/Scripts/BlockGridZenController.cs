using System;
using System.IO;
using Emperor.Core;
using UnityEngine;

namespace Emperor.BlockGridZen
{
    /// <summary>
    /// Top-level Unity 6 Brand Shell bootstrapper for #011 Block Grid Zen Offline.
    /// Wires the shared `com.emperorsmartsolutions.core` retention loop:
    /// - 7-Day Daily Rewards & 2x Rewarded Claim
    /// - 30-Name Weekly Rival Queue
    /// - Customize Studio Themes (Hinoki, Walnut, Matcha, Kyoto Slate)
    /// - Rolling 7-Day Android 14/15-Safe Local Notifications
    /// - Preloaded Leak-Free AdMob + UMP/ATT + Settings GDPR Privacy Options
    /// - AES-256-GCM `.essbackup` v2 Export/Restore
    /// </summary>
    public class BlockGridZenController : MonoBehaviour
    {
        [SerializeField] private AdMobManager adMobManager;
        [SerializeField] private AudioHapticsManager audioManager;
        [SerializeField] private AudioClip placeClip;
        [SerializeField] private AudioClip clearClip;

        public RetentionManager Retention { get; private set; }
        public BlockGridEngine Engine { get; private set; }

        private string SavePath => Path.Combine(Application.persistentDataPath, "emperor_011_state.json");

        private void Awake()
        {
            Retention = new RetentionManager("011", "hinoki_light", DateTime.Now);
            if (File.Exists(SavePath))
            {
                try
                {
                    Retention.LoadFromJson(File.ReadAllText(SavePath), DateTime.Now);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[BlockGridZen] State load fallback: {ex.Message}");
                }
            }

            Engine = new BlockGridEngine(gridSize: 9, sagaTargetScore: 600);
            if (adMobManager != null)
            {
                adMobManager.InitializeConsentAndPreload();
            }
            SyncNotifications();
        }

        public PlacementOutcome HandlePlayerPlacement(BlockPiece piece, int row, int col)
        {
            var outcome = Engine.PlacePiece(piece, row, col);
            if (!outcome.Placed) return outcome;

            if (outcome.LinesCleared + outcome.SubgridsCleared > 0)
            {
                audioManager?.PlayClip(clearClip, 0.9f, outcome.ComboStreak);
                audioManager?.TriggerLightHaptic();
            }
            else
            {
                audioManager?.PlayClip(placeClip, 0.7f, 0);
            }

            if (outcome.SagaGoalReached)
            {
                Retention.AwardGameplayProgress(coins: 45, xp: 60, leaguePoints: 35, stars: 3);
                SaveState();
                SyncNotifications();
            }
            return outcome;
        }

        public void ClaimDailyGift(bool doubleWithAd)
        {
            if (doubleWithAd && adMobManager != null)
            {
                adMobManager.ShowRewardedAd(rewarded =>
                {
                    Retention.ClaimDailyReward(DateTime.Now, doubledByRewardedAd: rewarded);
                    SaveState();
                    SyncNotifications();
                });
                return;
            }

            Retention.ClaimDailyReward(DateTime.Now, doubledByRewardedAd: false);
            SaveState();
            SyncNotifications();
        }

        public void OpenGdprPrivacyOptions()
        {
            adMobManager?.OpenPrivacyOptionsForm();
        }

        public string ExportEncryptedVault(string passphrase)
        {
            return EssBackupManager.CreateEncryptedBackup(
                "011",
                "block-grid-zen-offline",
                Retention.ToJson(),
                passphrase
            );
        }

        public void RestoreEncryptedVault(string archiveJson, string passphrase)
        {
            string restoredJson = EssBackupManager.RestoreBackup(archiveJson, "011", passphrase);
            Retention.LoadFromJson(restoredJson, DateTime.Now);
            SaveState();
        }

        private void SyncNotifications()
        {
            var standings = Retention.BuildWeeklyRivalQueue(DateTime.Now);
            int idx = standings.FindIndex(s => s.isPlayer);
            string rivalAhead = idx > 0 ? standings[idx - 1].displayName : null;
            int gap = idx > 0 ? Math.Max(1, standings[idx - 1].score - standings[idx].score + 1) : 0;

            var plan = DailyNotificationScheduler.BuildRollingPlan(
                DateTime.Now,
                "Block Grid Zen",
                Retention.Data,
                hasPlayedToday: !Retention.CanClaimDailyReward(DateTime.Now),
                rivalAheadName: rivalAhead,
                rivalGapPts: gap
            );
            Debug.Log($"[BlockGridZen] Prepared {plan.Count} inexact Android 14/15-safe local notifications.");
        }

        private void SaveState()
        {
            try
            {
                File.WriteAllText(SavePath, Retention.ToJson());
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BlockGridZen] Save warning: {ex.Message}");
            }
        }
    }
}
