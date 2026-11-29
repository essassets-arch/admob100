using System;
using System.Collections.Generic;
using Emperor.Core;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    [Serializable]
    public class SagaStarEntryDto
    {
        public int levelNumber;
        public int stars;
    }

    [Serializable]
    public class PendingSagaRunDto
    {
        public int levelNumber;
        public int stars;
        public int solveTimeMs;
        public int mistakes;
    }

    [Serializable]
    public class InkClashSavedState
    {
        public int schemaVersion = 3;
        public string deviceId;
        public string authProvider = "guest";
        public string displayName = "Master Player";
        public string accessToken = "";
        public string refreshToken = "";
        public int playerLevel = 1;
        public int playerXp = 0;
        public int coins = 480;
        public int hintsOwned = 3;
        public int elo = 1200;
        public int bestBsi = 100;
        public int winStreak = 0;
        public int totalWins = 0;
        public int gamesPlayedCount = 0; // Drives AdMob New-User Honeymoon Shield (first 4 games ad-free)
        public int highestSagaLevel = 1; // Truthful Stage 1 start (zero fake pre-completed stages!)
        public string equippedCharId = "char_01_kitsune_hiro";
        public string activeTileSkin = "tile_cobalt_ceramic";
        public int dailyStreakDay = 1;
        public string lastDailyUtcDate = "";
        public bool welcomeChestClaimed = false;
        public int claimedWinChests = 0;
        public bool audioSettingsInitialized = true;
        public float masterVolume = 0.92f;
        public float musicVolume = 0.42f;
        public float sfxVolume = 0.92f;
        public float voiceVolume = 0.95f;
        public bool audioMuted = false;
        public bool isUnder13SafeChat = false;
        public string firstInstallUtcDate = "";
        public bool sentTutorialComplete = false;
        public bool sentFirstDuelWin = false;
        public bool sentD1Return = false;
        public bool sentD7Return = false;
        public bool hasSharedStoryCard = false;
        public bool hasJoinedFriendRoom = false;
        public EssDailyHooksSaveData dailyHooks = new EssDailyHooksSaveData();
        public List<string> unlockedCharIds = new List<string>();
        public List<SagaStarEntryDto> sagaStars = new List<SagaStarEntryDto>();
        public List<PendingSagaRunDto> pendingSagaSync = new List<PendingSagaRunDto>();
    }

    /// <summary>
    /// Durable Offline-First Save Store for InkClash wrapped in Emperor `.essbackup` v2 integrity envelopes.
    /// Enforces truthful Stage 1 SSOT parity with AWS PostgreSQL, AdMob honeymoon counter, audio preferences,
    /// and Airplane Mode offline Saga sync queues.
    /// </summary>
    public static class InkClashSaveStore
    {
        private const string PrefKey = "inkclash_profile_v3_envelope";
        private const string AppId = "001";
        private const string AppSlug = "inkclash-nonogram-duel";

        public static InkClashSavedState CreateDefault()
        {
            return new InkClashSavedState
            {
                schemaVersion = 3,
                deviceId = "ink-" + Guid.NewGuid().ToString("N").Substring(0, 16),
                authProvider = "guest",
                displayName = "Master Player",
                playerLevel = 1,
                playerXp = 0,
                coins = 480,
                hintsOwned = 3,
                elo = 1200,
                bestBsi = 100,
                winStreak = 0,
                totalWins = 0,
                gamesPlayedCount = 0,
                highestSagaLevel = 1,
                equippedCharId = "char_01_kitsune_hiro",
                activeTileSkin = "tile_cobalt_ceramic",
                dailyStreakDay = 1,
                lastDailyUtcDate = "",
                welcomeChestClaimed = false,
                claimedWinChests = 0,
                audioSettingsInitialized = true,
                masterVolume = 0.92f,
                musicVolume = 0.42f,
                sfxVolume = 0.92f,
                voiceVolume = 0.95f,
                audioMuted = false,
                isUnder13SafeChat = false,
                firstInstallUtcDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                unlockedCharIds = new List<string> { "char_01_kitsune_hiro" },
                sagaStars = new List<SagaStarEntryDto>(),
                pendingSagaSync = new List<PendingSagaRunDto>()
            };
        }

        public static string SerializeEnvelope(InkClashSavedState state)
        {
            string rawJson = JsonUtility.ToJson(state);
            return EssBackupManager.CreateEncryptedBackup(AppId, AppSlug, rawJson, passphrase: null);
        }

        public static InkClashSavedState DeserializeEnvelope(string envelopeJson)
        {
            if (string.IsNullOrWhiteSpace(envelopeJson)) return CreateDefault();
            string rawJson = EssBackupManager.RestoreBackup(envelopeJson, AppId, passphrase: null);
            var parsed = JsonUtility.FromJson<InkClashSavedState>(rawJson);
            if (parsed == null) return CreateDefault();
            if (string.IsNullOrEmpty(parsed.deviceId)) parsed.deviceId = "ink-" + Guid.NewGuid().ToString("N").Substring(0, 16);
            if (string.IsNullOrEmpty(parsed.firstInstallUtcDate)) parsed.firstInstallUtcDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (parsed.highestSagaLevel < 1) parsed.highestSagaLevel = 1;
            if (!parsed.audioSettingsInitialized)
            {
                parsed.audioSettingsInitialized = true;
                parsed.masterVolume = 0.92f;
                parsed.voiceVolume = 0.95f;
                parsed.audioMuted = false;
            }
            if (parsed.musicVolume <= 0f && parsed.schemaVersion < 3) parsed.musicVolume = 0.42f;
            if (parsed.sfxVolume <= 0f && parsed.schemaVersion < 3) parsed.sfxVolume = 0.92f;
            if (parsed.unlockedCharIds == null || parsed.unlockedCharIds.Count == 0)
                parsed.unlockedCharIds = new List<string> { "char_01_kitsune_hiro" };
            if (parsed.sagaStars == null) parsed.sagaStars = new List<SagaStarEntryDto>();
            if (parsed.pendingSagaSync == null) parsed.pendingSagaSync = new List<PendingSagaRunDto>();
            if (parsed.dailyHooks == null) parsed.dailyHooks = new EssDailyHooksSaveData();
            parsed.schemaVersion = 3;
            return parsed;
        }

        public static void Save(InkClashSavedState state)
        {
            try
            {
                string envelope = SerializeEnvelope(state);
                PlayerPrefs.SetString(PrefKey, envelope);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClashSave] Save warning: {ex.Message}");
            }
        }

        public static InkClashSavedState LoadOrCreate()
        {
            try
            {
                string raw = PlayerPrefs.GetString(PrefKey, string.Empty);
                if (!string.IsNullOrEmpty(raw))
                {
                    return DeserializeEnvelope(raw);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClashSave] Load fallback to fresh state: {ex.Message}");
            }
            var fresh = CreateDefault();
            Save(fresh);
            return fresh;
        }
    }
}
