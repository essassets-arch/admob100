using System;
using System.Collections.Generic;
using System.Globalization;

namespace Emperor.Core
{
    public enum WinChestRarity
    {
        Bronze,
        Silver,
        Gold,
        Emperor
    }

    public enum WinChestStatus
    {
        Locked,
        Unlocking,
        Ready
    }

    [Serializable]
    public class WinChestSlot
    {
        public int slotIndex;
        public string rarity = "bronze";
        public string status = "locked"; // "locked" | "unlocking" | "ready"
        public int durationSec = 900;
        public string unlockReadyAtUtc = "";
        public int coinsMin = 55;
        public int coinsMax = 90;
    }

    public struct WinChestReward
    {
        public bool opened;
        public WinChestRarity rarity;
        public int coinsAwarded;
        public int xpAwarded;
        public int streakFreezesAwarded;
        public bool usedRewardedAd;
    }

    /// <summary>
    /// Clash-Royale-style 4-Slot Win Chest Manager (Zeigarnik Appointment + Opt-In Rewarded Ad Speedup).
    /// 1:1 parity with Cloudflare `services/game-server-cf/src/lib/elo.ts` and `progression.ts`.
    /// </summary>
    public class ChestSlotManager
    {
        public const int MaxSlots = 4;
        private readonly WinChestSlot[] _slots = new WinChestSlot[MaxSlots];

        public IReadOnlyList<WinChestSlot> Slots => _slots;

        public static WinChestRarity SelectRarityForTotalWins(int totalWins)
        {
            int pos = Math.Max(0, totalWins) % 12;
            if (pos == 0 && totalWins > 0) return WinChestRarity.Emperor;
            if (pos == 4 || pos == 9) return WinChestRarity.Gold;
            if (pos == 2 || pos == 6 || pos == 10) return WinChestRarity.Silver;
            return WinChestRarity.Bronze;
        }

        public static (int durationSec, int coinsMin, int coinsMax, int xp) GetSpec(WinChestRarity rarity) => rarity switch
        {
            WinChestRarity.Silver => (60 * 60, 110, 165, 85),
            WinChestRarity.Gold => (3 * 60 * 60, 180, 260, 150),
            WinChestRarity.Emperor => (6 * 60 * 60, 340, 480, 280),
            _ => (15 * 60, 55, 90, 40)
        };

        public WinChestSlot AwardWinChest(int totalWins, bool startReady = false, DateTime? nowUtc = null)
        {
            int freeSlot = -1;
            for (int i = 0; i < MaxSlots; i++)
            {
                if (_slots[i] == null) { freeSlot = i; break; }
            }
            if (freeSlot < 0) return null;

            var rarity = SelectRarityForTotalWins(totalWins);
            var spec = GetSpec(rarity);
            var now = nowUtc ?? DateTime.UtcNow;

            var chest = new WinChestSlot
            {
                slotIndex = freeSlot,
                rarity = rarity.ToString().ToLowerInvariant(),
                status = startReady ? "ready" : "locked",
                durationSec = spec.durationSec,
                unlockReadyAtUtc = startReady ? now.ToString("O", CultureInfo.InvariantCulture) : "",
                coinsMin = spec.coinsMin,
                coinsMax = spec.coinsMax
            };
            _slots[freeSlot] = chest;
            return chest;
        }

        public bool StartUnlockTimer(int slotIndex, DateTime? nowUtc = null)
        {
            if (slotIndex < 0 || slotIndex >= MaxSlots) return false;
            var chest = _slots[slotIndex];
            if (chest == null || chest.status != "locked") return false;

            for (int i = 0; i < MaxSlots; i++)
            {
                if (_slots[i] != null && _slots[i].status == "unlocking") return false;
            }

            var readyAt = (nowUtc ?? DateTime.UtcNow).AddSeconds(chest.durationSec);
            chest.status = "unlocking";
            chest.unlockReadyAtUtc = readyAt.ToString("O", CultureInfo.InvariantCulture);
            return true;
        }

        public void RefreshStatuses(DateTime? nowUtc = null)
        {
            var now = nowUtc ?? DateTime.UtcNow;
            for (int i = 0; i < MaxSlots; i++)
            {
                var c = _slots[i];
                if (c != null && c.status == "unlocking" &&
                    DateTime.TryParse(c.unlockReadyAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var readyAt) &&
                    readyAt <= now)
                {
                    c.status = "ready";
                }
            }
        }

        public WinChestReward OpenChest(int slotIndex, bool instantViaRewardedAd = false, DateTime? nowUtc = null, int deterministicRoll = -1)
        {
            if (slotIndex < 0 || slotIndex >= MaxSlots) return new WinChestReward { opened = false };
            RefreshStatuses(nowUtc);
            var chest = _slots[slotIndex];
            if (chest == null) return new WinChestReward { opened = false };

            bool readyByTimer = chest.status == "ready";
            if (!readyByTimer && !instantViaRewardedAd)
                return new WinChestReward { opened = false };

            Enum.TryParse<WinChestRarity>(chest.rarity, ignoreCase: true, out var rarity);
            var spec = GetSpec(rarity);
            int span = Math.Max(1, chest.coinsMax - chest.coinsMin + 1);
            int roll = deterministicRoll >= 0 ? deterministicRoll : new System.Random().Next(span);
            int coins = chest.coinsMin + (roll % span);
            int freezes = rarity == WinChestRarity.Emperor ? 1 : 0;

            _slots[slotIndex] = null;
            return new WinChestReward
            {
                opened = true,
                rarity = rarity,
                coinsAwarded = coins,
                xpAwarded = spec.xp,
                streakFreezesAwarded = freezes,
                usedRewardedAd = !readyByTimer && instantViaRewardedAd
            };
        }
    }
}
