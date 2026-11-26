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
        public string voiceProfile;
        public string inkColorHex;
        public string accentHex;
        public string cardBgHex;
        public string trailStyle;
        public string chimeKey;
        public string tauntLine;
        public string comboLine;
        public string victoryLine;
        public string portraitPath;

        public string voiceCue => string.IsNullOrEmpty(voiceProfile) ? "sfx_voice_playful" : voiceProfile;
    }

    [Serializable]
    public class CharacterCatalogFile
    {
        public int schemaVersion;
        public string brandName;
        public int totalCharacters;
        public InkMasterCharacter[] characters;
    }

    public struct CharacterUnlockAttempt
    {
        public bool Success;
        public bool BlockedByLevel;
        public bool BlockedByCoins;
        public int RequiredLevel;
        public int CoinCost;
        public string Reason;
    }

    /// <summary>
    /// Manages all 20 Sculpted "Ink Master" Characters for InkClash.
    /// STRICTLY enforces Skill-First Dual-Gate Progression:
    /// Characters unlock ONLY when Player Level >= requiredPlayerLevel AND earned Coins >= coinCost
    /// (ZERO direct pay-to-win cash unlocks!).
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

        public CharacterUnlockAttempt TryUnlockWithLevelAndCoins(string characterId, int playerLevel, ref int playerCoins)
        {
            var ch = GetById(characterId);
            if (ch == null) return new CharacterUnlockAttempt { Success = false, Reason = "Character not found." };
            if (_unlockedIds.Contains(characterId)) return new CharacterUnlockAttempt { Success = true, Reason = "Already unlocked." };

            int reqLv = Math.Max(1, ch.requiredPlayerLevel);
            if (playerLevel < reqLv)
            {
                return new CharacterUnlockAttempt
                {
                    Success = false,
                    BlockedByLevel = true,
                    RequiredLevel = reqLv,
                    CoinCost = ch.coinCost,
                    Reason = $"Reach Level {reqLv} ({ch.chapterName}) first!"
                };
            }

            if (playerCoins < ch.coinCost)
            {
                return new CharacterUnlockAttempt
                {
                    Success = false,
                    BlockedByCoins = true,
                    RequiredLevel = reqLv,
                    CoinCost = ch.coinCost,
                    Reason = $"Need {ch.coinCost - playerCoins} more earned coins!"
                };
            }

            playerCoins -= ch.coinCost;
            _unlockedIds.Add(characterId);
            return new CharacterUnlockAttempt
            {
                Success = true,
                RequiredLevel = reqLv,
                CoinCost = ch.coinCost,
                Reason = $"Unlocked {ch.name}!"
            };
        }

        public bool Equip(string characterId)
        {
            if (!_unlockedIds.Contains(characterId)) return false;
            EquippedCharacterId = characterId;
            return true;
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
            int[] levels = { 1, 3, 5, 8, 11, 14, 18, 22, 26, 32, 38, 45, 55, 65, 75, 85, 92, 100, 110, 120 };
            for (int i = 0; i < ids.Length; i++)
            {
                string rarity = i < 6 ? "common" : i < 12 ? "rare" : i < 17 ? "epic" : "legendary";
                _roster.Add(new InkMasterCharacter
                {
                    id = ids[i],
                    index = i + 1,
                    name = ids[i],
                    rarity = rarity,
                    requiredPlayerLevel = levels[i],
                    coinCost = i == 0 ? 0 : 180 + i * 110,
                    chapterName = CuratedArtLibrary.GetChapterNameForLevel(levels[i]),
                    voiceProfile = i >= 17 ? "sfx_voice_emperor" : i >= 12 ? "sfx_voice_noble" : "sfx_voice_playful",
                    inkColorHex = "#2563EB",
                    tauntLine = "Show me your speed!",
                    comboLine = "Unstoppable flow!",
                    victoryLine = "Pure logic wins!"
                });
            }
        }
    }
}
