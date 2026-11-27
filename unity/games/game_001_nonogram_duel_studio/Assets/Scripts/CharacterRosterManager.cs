using System;
using System.Collections.Generic;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    [Serializable]
    public class InkMasterCharacter
    {
        public string id;
        public int index;
        public string name;
        public string title;
        public string rarity; // common | rare | epic | legendary
        public string unlockSource;
        public int requiredPlayerLevel;
        public int coinCost;
        public string chapterName;
        public string themeWorld;
        public string specialtyName;
        public string specialtyCode;
        public int specialtyValue;
        public string specialtyDescription;
        public string voiceProfile;
        public string voiceCue => string.IsNullOrEmpty(voiceProfile) ? "sfx_voice_playful" : voiceProfile;
        public string inkColorHex;
        public string accentHex;
        public string cardBgHex;
        public string trailStyle;
        public string chimeKey;
        public string tauntLine;
        public string comboLine;
        public string victoryLine;
        public string portraitPath;
    }

    [Serializable]
    public class CharacterCatalogFile
    {
        public int schemaVersion;
        public string brandName;
        public int totalCharacters;
        public InkMasterCharacter[] characters;
    }

    public struct CharacterUnlockResult
    {
        public bool Success;
        public bool BlockedByLevel;
        public bool BlockedByCoins;
        public string Reason;
    }

    /// <summary>
    /// Skill-First Level-Gated + Earned Coins Character Roster Manager for InkClash (20 Ink Masters).
    /// Enforces Dual-Gate Merit Progression: characters require BOTH reaching their target Player Level
    /// AND spending earned in-game Coins (zero direct real-money pay-to-win shortcuts!).
    /// </summary>
    public class CharacterRosterManager
    {
        private readonly List<InkMasterCharacter> _roster = new List<InkMasterCharacter>();
        private readonly HashSet<string> _unlockedIds = new HashSet<string> { "char_01_kitsune_hiro" };
        public string EquippedCharacterId { get; private set; } = "char_01_kitsune_hiro";

        public IReadOnlyList<InkMasterCharacter> Roster => _roster;
        public IReadOnlyCollection<string> UnlockedIds => _unlockedIds;

        public CharacterRosterManager(string rawCatalogJson = null)
        {
            if (string.IsNullOrEmpty(rawCatalogJson))
            {
                var asset = Resources.Load<TextAsset>("characters_catalog");
                rawCatalogJson = asset != null ? asset.text : null;
            }

            if (!string.IsNullOrEmpty(rawCatalogJson))
            {
                var parsed = JsonUtility.FromJson<CharacterCatalogFile>(rawCatalogJson);
                if (parsed?.characters != null) _roster.AddRange(parsed.characters);
            }

            if (_roster.Count == 0)
            {
                SeedFallbackRoster();
            }
        }

        public InkMasterCharacter GetById(string characterId)
        {
            for (int i = 0; i < _roster.Count; i++)
            {
                if (_roster[i].id == characterId) return _roster[i];
            }
            return _roster.Count > 0 ? _roster[0] : null;
        }

        public InkMasterCharacter GetEquipped() => GetById(EquippedCharacterId);

        public bool IsUnlocked(string characterId) => _unlockedIds.Contains(characterId);

        public bool Unlock(string characterId)
        {
            if (GetById(characterId) == null) return false;
            return _unlockedIds.Add(characterId);
        }

        /// <summary>
        /// Enforces InkClash's strict dual-gate merit unlock: player MUST reach `requiredPlayerLevel`
        /// AND spend earned in-game coins (zero direct real-money pay-to-win shortcuts).
        /// </summary>
        public CharacterUnlockResult TryUnlockWithLevelAndCoins(string characterId, int playerLevel, ref int earnedCoins)
        {
            var ch = GetById(characterId);
            if (ch == null)
            {
                return new CharacterUnlockResult { Success = false, Reason = "Character not found." };
            }
            if (_unlockedIds.Contains(characterId))
            {
                return new CharacterUnlockResult { Success = true, Reason = "Already unlocked!" };
            }
            int reqLv = Math.Max(1, ch.requiredPlayerLevel);
            if (playerLevel < reqLv)
            {
                return new CharacterUnlockResult
                {
                    Success = false,
                    BlockedByLevel = true,
                    Reason = $"LOCKED — Reach Level {reqLv} ({ch.chapterName}) first!"
                };
            }
            if (earnedCoins < ch.coinCost)
            {
                return new CharacterUnlockResult
                {
                    Success = false,
                    BlockedByCoins = true,
                    Reason = $"Need {ch.coinCost - earnedCoins} more earned coins!"
                };
            }

            earnedCoins -= ch.coinCost;
            _unlockedIds.Add(characterId);
            return new CharacterUnlockResult { Success = true, Reason = $"Unlocked {ch.name}!" };
        }

        public bool TryUnlockWithMerit(string characterId, int playerLevel, ref int earnedCoins, out string statusMessage)
        {
            var res = TryUnlockWithLevelAndCoins(characterId, playerLevel, ref earnedCoins);
            statusMessage = res.Reason;
            return res.Success;
        }

        public bool Equip(string characterId)
        {
            if (!_unlockedIds.Contains(characterId)) return false;
            EquippedCharacterId = characterId;
            return true;
        }

        public void RestoreState(IEnumerable<string> unlockedIds, string equippedId)
        {
            _unlockedIds.Clear();
            _unlockedIds.Add("char_01_kitsune_hiro");
            if (unlockedIds != null)
            {
                foreach (string id in unlockedIds)
                {
                    if (!string.IsNullOrEmpty(id) && GetById(id) != null) _unlockedIds.Add(id);
                }
            }
            if (!string.IsNullOrEmpty(equippedId) && _unlockedIds.Contains(equippedId))
            {
                EquippedCharacterId = equippedId;
            }
            else
            {
                EquippedCharacterId = "char_01_kitsune_hiro";
            }
        }

        public List<string> BuildReelSequence(string targetCharacterId, int seed)
        {
            var seq = new List<string>(8);
            var rng = new System.Random(seed);
            for (int i = 0; i < 7; i++)
            {
                int idx = rng.Next(_roster.Count);
                string pick = _roster[idx].id;
                if (pick == targetCharacterId) pick = _roster[(idx + 1) % _roster.Count].id;
                seq.Add(pick);
            }
            seq.Add(GetById(targetCharacterId)?.id ?? "char_01_kitsune_hiro");
            return seq;
        }

        private void SeedFallbackRoster()
        {
            string[] ids =
            {
                "char_01_kitsune_hiro","char_02_mochi_tanuki","char_03_sora_crane","char_04_bento_shiba",
                "char_05_pebble_kappa","char_06_nori_cat","char_07_koi_ren","char_08_sakura_yuki",
                "char_09_daruma_ken","char_10_panda_bao","char_11_lantern_owl","char_12_frog_kero",
                "char_13_tengu_raijin","char_14_kintsugi_fox","char_15_shogun_beetle","char_16_moon_usagi",
                "char_17_obsidian_kuro","char_18_emperor_ryu","char_19_wave_spirit","char_20_grandmaster_sumi"
            };
            int[] reqLevels = { 1, 3, 5, 8, 11, 14, 18, 22, 26, 32, 38, 45, 55, 65, 75, 85, 92, 100, 110, 120 };
            for (int i = 0; i < ids.Length; i++)
            {
                string rarity = i < 6 ? "common" : i < 12 ? "rare" : i < 17 ? "epic" : "legendary";
                _roster.Add(new InkMasterCharacter
                {
                    id = ids[i],
                    index = i + 1,
                    name = ids[i],
                    rarity = rarity,
                    requiredPlayerLevel = reqLevels[i],
                    coinCost = i == 0 ? 0 : 180 + i * 110,
                    chapterName = i < 6 ? "Kyoto Bamboo Village" : i < 12 ? "Golden Temple" : "Emperor Crown Peak",
                    voiceProfile = i >= 16 ? "sfx_voice_emperor" : i >= 12 ? "sfx_voice_noble" : "sfx_voice_playful",
                    inkColorHex = "#2563EB",
                    tauntLine = "Show me your speed!",
                    comboLine = "Unstoppable combo!",
                    victoryLine = "Pure logic wins!"
                });
            }
        }
    }
}
