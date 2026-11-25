using System;
using System.IO;
using Emperor.Core;
using UnityEngine;

namespace Emperor.BlockGridZen
{
    /// <summary>
    /// Top-level Unity 6 Brand Shell bootstrapper for #011 Block Grid Zen: Live 1v1 Battle + Solo Saga.
    /// Wires:
    /// - Offline Solo Saga + Infinite Zen (`BlockGridEngine`, AES-256-GCM `.essbackup` v2)
    /// - Cloudflare Workers + Durable Objects Live 90s Same-Seed 1v1 Multiplayer (`CloudSyncClient` + `LiveDuelWebSocketClient`)
    /// - 4-Slot Win Chest Manager (`ChestSlotManager`) + 30-Day Free Season Track (`SeasonTrackManager`)
    /// - Lobby-Only Adaptive Banner & Opt-In Rewarded-First AdMob Compliance (`AdMobManager`)
    /// </summary>
    public class BlockGridZenController : MonoBehaviour
    {
        [SerializeField] private AdMobManager adMobManager;
        [SerializeField] private AudioHapticsManager audioManager;
        [SerializeField] private CloudSyncClient cloudSyncClient;
        [SerializeField] private LiveDuelWebSocketClient duelWebSocketClient;
        [SerializeField] private AudioClip placeClip;
        [SerializeField] private AudioClip clearClip;
        [SerializeField] private AudioClip attackStoneClip;

        public RetentionManager Retention { get; private set; }
        public BlockGridEngine Engine { get; private set; }
        public ChestSlotManager Chests { get; private set; }
        public SeasonTrackManager Season { get; private set; }

        public bool IsLive1v1MatchActive { get; private set; }
        public string ActiveRoomId { get; private set; }
        public string ActiveMatchSeed { get; private set; }
        public int CurrentTrayIndex { get; private set; }

        private string SavePath => Path.Combine(Application.persistentDataPath, "emperor_011_state.json");

        private void Awake()
        {
            Retention = new RetentionManager("011", "hinoki_alabaster", DateTime.Now);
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
            Chests = new ChestSlotManager();
            Season = new SeasonTrackManager(Retention.Data.xp, 0);

            if (adMobManager != null)
            {
                adMobManager.InitializeConsentAndPreload(() => adMobManager.SetGameplayActive(false));
            }

            if (duelWebSocketClient != null)
            {
                duelWebSocketClient.OnMessageReceived += HandleDuelWsMessage;
            }

            if (cloudSyncClient != null)
            {
                cloudSyncClient.AuthenticateGuestSilent(Retention.Data.displayName, (ok, info) =>
                {
                    Debug.Log(ok
                        ? "[BlockGridZen] Silent Cloudflare Guest Auth ready."
                        : $"[BlockGridZen] Offline mode active (Cloud auth skipped: {info})");
                });
            }

            SyncNotifications();
        }

        public void EnterSoloSagaMode(int sagaTargetScore = 600)
        {
            IsLive1v1MatchActive = false;
            Engine = new BlockGridEngine(gridSize: 9, sagaTargetScore: sagaTargetScore);
            adMobManager?.SetGameplayActive(true);
        }

        public void EnterLive1v1Room(string roomId, string matchSeed)
        {
            IsLive1v1MatchActive = true;
            ActiveRoomId = roomId;
            ActiveMatchSeed = matchSeed;
            CurrentTrayIndex = 0;
            Engine = new BlockGridEngine(gridSize: 9, sagaTargetScore: 0);
            adMobManager?.SetGameplayActive(true);

            if (cloudSyncClient != null && duelWebSocketClient != null && cloudSyncClient.IsAuthenticated)
            {
                duelWebSocketClient.ConnectAsync(cloudSyncClient.BuildRoomWebSocketUrl(roomId));
            }
        }

        public void ReturnToArenaHub()
        {
            IsLive1v1MatchActive = false;
            duelWebSocketClient?.Disconnect();
            adMobManager?.SetGameplayActive(false);
        }

        public PlacementOutcome HandlePlayerPlacement(BlockPiece piece, int row, int col, int pieceSlot = -1, int rotations = 0)
        {
            var outcome = Engine.PlacePiece(piece, row, col);
            if (!outcome.Placed) return outcome;

            if (outcome.TotalClears > 0)
            {
                audioManager?.PlayClip(clearClip, 0.9f, outcome.ComboStreak);
                audioManager?.TriggerLightHaptic();
            }
            else
            {
                audioManager?.PlayClip(placeClip, 0.7f, 0);
            }

            if (IsLive1v1MatchActive && pieceSlot >= 0 && duelWebSocketClient != null && duelWebSocketClient.IsConnected)
            {
                duelWebSocketClient.SendMove(CurrentTrayIndex, pieceSlot, row, col, rotations);
            }

            if (!IsLive1v1MatchActive && outcome.SagaGoalReached)
            {
                Retention.AwardGameplayProgress(coins: 45, xp: 60, leaguePoints: 35, stars: 3);
                Season.AddSeasonXp(60);
                SaveState();
                SyncOfflineSoloToCloud(coinsEarned: 45, xpEarned: 60);
                SyncNotifications();
            }
            return outcome;
        }

        public void OpenWinChestSlot(int slotIndex, bool instantViaRewardedAd, Action<WinChestReward> onResult = null)
        {
            if (instantViaRewardedAd && adMobManager != null)
            {
                adMobManager.ShowRewardedAd(rewarded =>
                {
                    var res = Chests.OpenChest(slotIndex, instantViaRewardedAd: rewarded);
                    if (res.opened)
                    {
                        Retention.AwardGameplayProgress(res.coinsAwarded, res.xpAwarded, 15);
                        Season.AddSeasonXp(res.xpAwarded);
                        SaveState();
                    }
                    onResult?.Invoke(res);
                });
                return;
            }

            var opened = Chests.OpenChest(slotIndex, instantViaRewardedAd: false);
            if (opened.opened)
            {
                Retention.AwardGameplayProgress(opened.coinsAwarded, opened.xpAwarded, 15);
                Season.AddSeasonXp(opened.xpAwarded);
                SaveState();
            }
            onResult?.Invoke(opened);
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

        private void HandleDuelWsMessage(string msgType, string rawJson)
        {
            if (msgType == "ATTACK_CRACKED_STONE")
            {
                audioManager?.PlayClip(attackStoneClip != null ? attackStoneClip : placeClip, 0.95f, 0);
                audioManager?.TriggerLightHaptic();
            }
            else if (msgType == "MATCH_END")
            {
                adMobManager?.SetGameplayActive(false);
            }
        }

        private void SyncOfflineSoloToCloud(int coinsEarned, int xpEarned)
        {
            if (cloudSyncClient == null || !cloudSyncClient.IsAuthenticated) return;
            var batch = new SoloSyncBatchRequest
            {
                eventId = Guid.NewGuid().ToString("N"),
                coinsEarned = coinsEarned,
                xpEarned = xpEarned,
                seasonXpEarned = xpEarned,
                highestSagaLevel = Math.Max(1, Retention.Data.completedCoreActions),
                infiniteBestScore = Engine.Score,
                completedDailyDates = new[] { DateTime.UtcNow.ToString("yyyy-MM-dd") }
            };
            cloudSyncClient.SyncOfflineSoloBatch(batch, (ok, _) =>
            {
                if (ok) Debug.Log("[BlockGridZen] Reconciled Solo Saga progress with Cloudflare D1.");
            });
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
