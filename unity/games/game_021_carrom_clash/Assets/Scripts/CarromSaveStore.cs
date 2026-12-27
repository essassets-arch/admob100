using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Emperor.Core;
using UnityEngine;

namespace Emperor.CarromClash
{
    [Serializable]
    public class CarromSagaEntry
    {
        public int levelId;
        public int stars;
        public int bestShots;
    }

    [Serializable]
    public class CarromChestSave
    {
        public string id;
        public int slotIndex;
        public string rarity;
        public string unlocksAtIso;
    }

    [Serializable]
    public class CarromSaveData
    {
        public int schemaVersion = 2;
        public string deviceKey;
        public string userId;
        public string provider = "guest";
        public string displayName = "Striker_Pro";
        public string avatarUrl = "";
        public string avatarProvider = "default";
        public string countryCode = "IN";
        public int playerLevel = 1;
        public int playerXp = 0;
        public int eloRating = 1200;
        public int winStreak = 0;
        public int bestWinStreak = 0;
        public int totalMatches = 0;
        public int totalWins = 0;
        public int queensCovered = 0;
        public int coins = 500;
        public int freezes = 1;
        public string equippedStrikerId = "striker_cobalt_comet";
        public string equippedBoardId = "board_hinoki_maple";
        public string equippedPuckId = "puck_ivory_obsidian";
        public string equippedTrailId = "trail_cobalt_spark";
        public List<string> ownedCosmetics = new List<string>
        {
            "striker_cobalt_comet",
            "board_hinoki_maple",
            "puck_ivory_obsidian",
            "trail_cobalt_spark"
        };
        public List<CarromChestSave> winChests = new List<CarromChestSave>();
        public List<CarromSagaEntry> sagaProgress = new List<CarromSagaEntry>();
        public int dailyStreakDay = 0;
        public string lastDailyClaimUtc = "";
        public bool soundMuted = false;
        public bool musicMuted = false;
        public bool vibrationMuted = false;
        public string aimSensitivity = "normal";
        public bool isUnder13QuickChatOnly = false;
        public bool passPlayRotateBoard = false;
        public bool socialLinkBonusClaimed = false;
        public bool hasSeenFirstLaunchRegisterPrompt = false;
        public bool completedFirstBreak = false;
        public List<string> linkedProviders = new List<string>();
        public EssDailyHooksSaveData dailyHooks = new EssDailyHooksSaveData();
        public string languageCode = "";
        public string accessToken = "";
        public string refreshToken = "";
    }

    [Serializable]
    public class CarromEssBackupEnvelope
    {
        public int formatVersion = 2;
        public string appId = "game_021_carrom_clash";
        public string checksumSha256;
        public string payloadJson;
    }

    /// <summary>
    /// Local persistence + `.essbackup` v2 portable checksummed save manager for Carrom Clash.
    /// Zero dependency on network so Offline Trick-Shot Saga works 100% seamlessly offline.
    /// </summary>
    public static class CarromSaveStore
    {
        private const string PrefsKey = "emperor.carrom_clash.save.v2";
        private static string _lastSavedJson;
        private static bool _dirtyPendingFlush;

        public static CarromSaveData CreateFresh()
        {
            string devKey = "carrom-" + Guid.NewGuid().ToString("N").Substring(0, 16);
            return new CarromSaveData
            {
                deviceKey = devKey,
                displayName = "Striker_" + devKey.Substring(devKey.Length - 4).ToUpperInvariant()
            };
        }

        public static CarromSaveData Load()
        {
            try
            {
                string raw = PlayerPrefs.GetString(PrefsKey, string.Empty);
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    var data = JsonUtility.FromJson<CarromSaveData>(raw);
                    if (data != null && !string.IsNullOrEmpty(data.deviceKey))
                    {
                        EnsureDefaults(data);
                        return data;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CarromSaveStore] Load fallback: {ex.Message}");
            }
            var fresh = CreateFresh();
            Save(fresh);
            return fresh;
        }

        public static void Save(CarromSaveData data, bool flushToDisk = true)
        {
            if (data == null) return;
            EnsureDefaults(data);
            string json = JsonUtility.ToJson(data);
            if (string.Equals(json, _lastSavedJson, StringComparison.Ordinal) && PlayerPrefs.HasKey(PrefsKey))
            {
                if (flushToDisk && _dirtyPendingFlush)
                {
                    _dirtyPendingFlush = false;
                    PlayerPrefs.Save();
                }
                return;
            }
            _lastSavedJson = json;
            PlayerPrefs.SetString(PrefsKey, json);
            if (flushToDisk)
            {
                _dirtyPendingFlush = false;
                PlayerPrefs.Save();
            }
            else
            {
                _dirtyPendingFlush = true;
            }
        }

        public static void FlushIfDirty()
        {
            if (!_dirtyPendingFlush) return;
            _dirtyPendingFlush = false;
            PlayerPrefs.Save();
        }

        public static string ExportEssBackupJson(CarromSaveData data)
        {
            EnsureDefaults(data);
            // Strip ephemeral session tokens from portable backups for security hygiene
            var safeCopy = JsonUtility.FromJson<CarromSaveData>(JsonUtility.ToJson(data));
            safeCopy.accessToken = string.Empty;
            safeCopy.refreshToken = string.Empty;

            string payload = JsonUtility.ToJson(safeCopy);
            var env = new CarromEssBackupEnvelope
            {
                formatVersion = 2,
                appId = "game_021_carrom_clash",
                checksumSha256 = ComputeSha256Hex(payload),
                payloadJson = payload
            };
            return JsonUtility.ToJson(env, true);
        }

        public static bool TryImportEssBackupJson(string backupJson, out CarromSaveData restored)
        {
            restored = null;
            if (string.IsNullOrWhiteSpace(backupJson)) return false;
            try
            {
                var env = JsonUtility.FromJson<CarromEssBackupEnvelope>(backupJson);
                if (env == null || env.formatVersion != 2 || env.appId != "game_021_carrom_clash")
                    return false;
                if (string.IsNullOrEmpty(env.payloadJson) || string.IsNullOrEmpty(env.checksumSha256))
                    return false;

                string actual = ComputeSha256Hex(env.payloadJson);
                if (!string.Equals(actual, env.checksumSha256, StringComparison.OrdinalIgnoreCase))
                    return false;

                var parsed = JsonUtility.FromJson<CarromSaveData>(env.payloadJson);
                if (parsed == null || string.IsNullOrEmpty(parsed.deviceKey)) return false;
                EnsureDefaults(parsed);
                restored = parsed;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string WriteBackupFile(CarromSaveData data, string directory)
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "carrom_clash_backup.essbackup");
            File.WriteAllText(path, ExportEssBackupJson(data), Encoding.UTF8);
            return path;
        }

        public static int GetTotalSagaStars(CarromSaveData data)
        {
            if (data == null || data.sagaProgress == null) return 0;
            int total = 0;
            for (int i = 0; i < data.sagaProgress.Count; i++)
                total += data.sagaProgress[i].stars;
            return total;
        }

        public static void UpsertSagaProgress(CarromSaveData data, int levelId, int stars, int shotsUsed)
        {
            if (data.sagaProgress == null) data.sagaProgress = new List<CarromSagaEntry>();
            for (int i = 0; i < data.sagaProgress.Count; i++)
            {
                if (data.sagaProgress[i].levelId == levelId)
                {
                    data.sagaProgress[i].stars = Math.Max(data.sagaProgress[i].stars, stars);
                    data.sagaProgress[i].bestShots = Math.Min(data.sagaProgress[i].bestShots, shotsUsed);
                    return;
                }
            }
            data.sagaProgress.Add(new CarromSagaEntry { levelId = levelId, stars = stars, bestShots = shotsUsed });
        }

        private static void EnsureDefaults(CarromSaveData d)
        {
            if (string.IsNullOrEmpty(d.deviceKey)) d.deviceKey = "carrom-" + Guid.NewGuid().ToString("N").Substring(0, 16);
            if (d.ownedCosmetics == null) d.ownedCosmetics = new List<string>();
            if (!d.ownedCosmetics.Contains("striker_cobalt_comet")) d.ownedCosmetics.Add("striker_cobalt_comet");
            if (!d.ownedCosmetics.Contains("board_hinoki_maple")) d.ownedCosmetics.Add("board_hinoki_maple");
            if (!d.ownedCosmetics.Contains("puck_ivory_obsidian")) d.ownedCosmetics.Add("puck_ivory_obsidian");
            if (!d.ownedCosmetics.Contains("trail_cobalt_spark")) d.ownedCosmetics.Add("trail_cobalt_spark");
            if (d.winChests == null) d.winChests = new List<CarromChestSave>();
            if (d.sagaProgress == null) d.sagaProgress = new List<CarromSagaEntry>();
            if (d.linkedProviders == null) d.linkedProviders = new List<string>();
            if (d.dailyHooks == null) d.dailyHooks = new EssDailyHooksSaveData();
            d.languageCode = NormalizeLanguageCodeOrEmpty(d.languageCode);
            d.aimSensitivity = NormalizeAimSensitivity(d.aimSensitivity);
        }

        public static string NormalizeLanguageCodeOrEmpty(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string clean = raw.Trim().ToLowerInvariant();
            if (clean == "en" || clean == "hi" || clean == "es" || clean == "pt" ||
                clean == "fr" || clean == "id" || clean == "tr" || clean == "ar")
                return clean;
            return string.Empty;
        }

        public static string NormalizeAimSensitivity(string raw)
        {
            if (string.Equals(raw, "low", StringComparison.OrdinalIgnoreCase)) return "low";
            if (string.Equals(raw, "high", StringComparison.OrdinalIgnoreCase)) return "high";
            return "normal";
        }

        private static string ComputeSha256Hex(string input)
        {
            using var sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            var sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }
    }
}
