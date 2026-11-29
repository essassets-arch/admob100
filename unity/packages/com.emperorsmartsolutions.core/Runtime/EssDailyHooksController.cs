using System;
using System.Globalization;

namespace Emperor.Core
{
    [Serializable]
    public class EssDailyHooksSaveData
    {
        public string lastFreeSpinUtcDate = "";
        public int rewardedSpinsUsedToday = 0;
        public string rewardedSpinsUtcDate = "";
        public string coinBucketStartedUtc = "";
        public int goldenKeys = 0;
        public int offlinePracticeXpToday = 0;
        public string offlinePracticeXpUtcDate = "";
    }

    public struct EssSpinnerSegment
    {
        public int Index;
        public string Id;
        public string Label;
        public int Coins;
        public int GoldenKeys;
        public int Weight;
    }

    public struct EssSpinnerOutcome
    {
        public bool Spun;
        public string RejectReason;
        public int SegmentIndex;
        public string SegmentLabel;
        public int CoinsAwarded;
        public int GoldenKeysAwarded;
        public bool UsedRewardedAd;
    }

    public struct EssCoinBucketSnapshot
    {
        public int AccumulatedCoins;
        public int MaxCapacityCoins;
        public float FillRatio;
        public bool IsFull;
        public int SecondsUntilFull;
    }

    public struct EssCoinBucketClaimResult
    {
        public bool Claimed;
        public int CoinsAwarded;
        public bool DoubledViaRewardedAd;
        public string RejectReason;
    }

    public struct EssOfflinePracticeResult
    {
        public int RequestedXp;
        public int AwardedXp;
        public int DailyUsedXp;
        public int DailyCapXp;
        public int CoinsAwarded;      // Always 0 — strict Offline vs. Online Anti-Cheat Economy Split!
        public int TrophiesAwarded;   // Always 0
        public int GoldenKeysAwarded; // Always 0
        public bool CapReached;
    }

    /// <summary>
    /// Universal Daily Return Hooks + Offline vs. Online Anti-Cheat Economy Split controller
    /// shared across all ESS flagship games (Carrom Clash #021, InkClash Nonogram #001, etc.).
    /// Pure deterministic C# — zero MonoBehaviour, 100% NUnit testable.
    /// </summary>
    public class EssDailyHooksController
    {
        public const int DefaultBucketCapacityCoins = 600;
        public const int DefaultBucketFillDurationSec = 3 * 3600 + 30 * 60; // 3.5 hours (210 min)
        public const int MaxRewardedSpinsPerDay = 2;
        public const int GoldenKeysPerVaultChest = 10;
        public const int DefaultDailyOfflineXpCap = 300;

        public static readonly EssSpinnerSegment[] DefaultWheelSegments =
        {
            new EssSpinnerSegment { Index = 0, Id = "seg_100", Label = "100 COINS", Coins = 100, GoldenKeys = 0, Weight = 28 },
            new EssSpinnerSegment { Index = 1, Id = "seg_150", Label = "150 COINS", Coins = 150, GoldenKeys = 0, Weight = 22 },
            new EssSpinnerSegment { Index = 2, Id = "seg_250", Label = "250 COINS", Coins = 250, GoldenKeys = 0, Weight = 18 },
            new EssSpinnerSegment { Index = 3, Id = "seg_key1", Label = "1 GOLD KEY", Coins = 75, GoldenKeys = 1, Weight = 12 },
            new EssSpinnerSegment { Index = 4, Id = "seg_400", Label = "400 COINS", Coins = 400, GoldenKeys = 0, Weight = 9 },
            new EssSpinnerSegment { Index = 5, Id = "seg_600", Label = "600 COINS", Coins = 600, GoldenKeys = 0, Weight = 6 },
            new EssSpinnerSegment { Index = 6, Id = "seg_key2", Label = "2 GOLD KEYS", Coins = 150, GoldenKeys = 2, Weight = 3 },
            new EssSpinnerSegment { Index = 7, Id = "seg_jackpot", Label = "1,500 JACKPOT", Coins = 1500, GoldenKeys = 1, Weight = 2 }
        };

        public EssDailyHooksSaveData State { get; private set; }
        public int BucketCapacityCoins { get; set; } = DefaultBucketCapacityCoins;
        public int BucketFillDurationSec { get; set; } = DefaultBucketFillDurationSec;
        public int DailyOfflineXpCap { get; set; } = DefaultDailyOfflineXpCap;

        public EssDailyHooksController(EssDailyHooksSaveData initialState = null, DateTime? nowUtc = null)
        {
            State = initialState ?? new EssDailyHooksSaveData();
            EnsureInitialized(nowUtc ?? DateTime.UtcNow);
        }

        public void EnsureInitialized(DateTime nowUtc)
        {
            if (State == null) State = new EssDailyHooksSaveData();
            if (string.IsNullOrWhiteSpace(State.coinBucketStartedUtc))
            {
                // Seed new players with a 45-minute warm start so the bucket feels alive immediately!
                State.coinBucketStartedUtc = nowUtc.AddMinutes(-45).ToString("O", CultureInfo.InvariantCulture);
            }
            string today = nowUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (State.rewardedSpinsUtcDate != today)
            {
                State.rewardedSpinsUtcDate = today;
                State.rewardedSpinsUsedToday = 0;
            }
            if (State.offlinePracticeXpUtcDate != today)
            {
                State.offlinePracticeXpUtcDate = today;
                State.offlinePracticeXpToday = 0;
            }
        }

        public bool CanSpinFreeToday(DateTime nowUtc)
        {
            EnsureInitialized(nowUtc);
            string today = nowUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return State.lastFreeSpinUtcDate != today;
        }

        public int RemainingRewardedSpinsToday(DateTime nowUtc)
        {
            EnsureInitialized(nowUtc);
            return Math.Max(0, MaxRewardedSpinsPerDay - State.rewardedSpinsUsedToday);
        }

        public EssSpinnerOutcome SpinLuckyWheel(DateTime nowUtc, bool viaRewardedAd, int deterministicRoll = -1)
        {
            EnsureInitialized(nowUtc);
            string today = nowUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            if (!viaRewardedAd)
            {
                if (State.lastFreeSpinUtcDate == today)
                {
                    return new EssSpinnerOutcome { Spun = false, RejectReason = "FREE_SPIN_ALREADY_USED_TODAY" };
                }
            }
            else
            {
                if (State.rewardedSpinsUsedToday >= MaxRewardedSpinsPerDay)
                {
                    return new EssSpinnerOutcome { Spun = false, RejectReason = "DAILY_REWARDED_SPIN_LIMIT_REACHED" };
                }
            }

            int totalWeight = 0;
            for (int i = 0; i < DefaultWheelSegments.Length; i++) totalWeight += DefaultWheelSegments[i].Weight;
            int roll = deterministicRoll >= 0
                ? deterministicRoll % totalWeight
                : new System.Random().Next(totalWeight);

            int acc = 0;
            EssSpinnerSegment chosen = DefaultWheelSegments[0];
            for (int i = 0; i < DefaultWheelSegments.Length; i++)
            {
                acc += DefaultWheelSegments[i].Weight;
                if (roll < acc)
                {
                    chosen = DefaultWheelSegments[i];
                    break;
                }
            }

            if (!viaRewardedAd) State.lastFreeSpinUtcDate = today;
            else State.rewardedSpinsUsedToday += 1;

            State.goldenKeys = Math.Max(0, State.goldenKeys + chosen.GoldenKeys);

            return new EssSpinnerOutcome
            {
                Spun = true,
                SegmentIndex = chosen.Index,
                SegmentLabel = chosen.Label,
                CoinsAwarded = chosen.Coins,
                GoldenKeysAwarded = chosen.GoldenKeys,
                UsedRewardedAd = viaRewardedAd
            };
        }

        public EssCoinBucketSnapshot GetCoinBucketSnapshot(DateTime nowUtc)
        {
            EnsureInitialized(nowUtc);
            if (!DateTime.TryParse(State.coinBucketStartedUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime startedUtc))
            {
                startedUtc = nowUtc.AddMinutes(-30);
                State.coinBucketStartedUtc = startedUtc.ToString("O", CultureInfo.InvariantCulture);
            }

            double elapsed = Math.Max(0.0, (nowUtc - startedUtc).TotalSeconds);
            float fillRatio = (float)Math.Clamp(elapsed / Math.Max(60, BucketFillDurationSec), 0.0, 1.0);
            int coins = (int)Math.Floor(fillRatio * BucketCapacityCoins);
            int remaining = Math.Max(0, (int)Math.Ceiling(BucketFillDurationSec - elapsed));

            return new EssCoinBucketSnapshot
            {
                AccumulatedCoins = coins,
                MaxCapacityCoins = BucketCapacityCoins,
                FillRatio = fillRatio,
                IsFull = fillRatio >= 0.999f,
                SecondsUntilFull = remaining
            };
        }

        public EssCoinBucketClaimResult ClaimCoinBucket(DateTime nowUtc, bool doubledViaRewardedAd)
        {
            var snap = GetCoinBucketSnapshot(nowUtc);
            if (snap.AccumulatedCoins < 25)
            {
                return new EssCoinBucketClaimResult
                {
                    Claimed = false,
                    RejectReason = "BUCKET_MIN_25_COINS_REQUIRED"
                };
            }

            int mult = doubledViaRewardedAd ? 2 : 1;
            int total = snap.AccumulatedCoins * mult;
            State.coinBucketStartedUtc = nowUtc.ToString("O", CultureInfo.InvariantCulture);

            return new EssCoinBucketClaimResult
            {
                Claimed = true,
                CoinsAwarded = total,
                DoubledViaRewardedAd = doubledViaRewardedAd
            };
        }

        /// <summary>
        /// Online matches ONLY award Golden Keys toward the 10-Key Golden Vault Chest.
        /// Offline Pass & Play / Bot matches MUST NEVER call this method.
        /// </summary>
        public bool AwardOnlineMatchGoldenKey(out int newKeyCount)
        {
            State.goldenKeys = Math.Max(0, State.goldenKeys) + 1;
            newKeyCount = State.goldenKeys;
            return State.goldenKeys >= GoldenKeysPerVaultChest;
        }

        public bool TryOpenGoldenKeyVault(out int coinsAwarded, out int xpAwarded)
        {
            if (State.goldenKeys < GoldenKeysPerVaultChest)
            {
                coinsAwarded = 0;
                xpAwarded = 0;
                return false;
            }
            State.goldenKeys -= GoldenKeysPerVaultChest;
            coinsAwarded = 850;
            xpAwarded = 220;
            return true;
        }

        /// <summary>
        /// Strict Offline vs. Online Anti-Cheat Economy Split:
        /// Offline Pass & Play (1v1/2v2) and vs AI Bot matches ONLY earn capped Practice XP
        /// (0 Online Coins, 0 Ranked Trophies, 0 Golden Keys, 0 Win Chests).
        /// </summary>
        public EssOfflinePracticeResult RecordOfflinePracticeMatch(DateTime nowUtc, int requestedXp)
        {
            EnsureInitialized(nowUtc);
            int cleanReq = Math.Max(0, requestedXp);
            int remaining = Math.Max(0, DailyOfflineXpCap - State.offlinePracticeXpToday);
            int awarded = Math.Min(cleanReq, remaining);
            State.offlinePracticeXpToday += awarded;

            return new EssOfflinePracticeResult
            {
                RequestedXp = cleanReq,
                AwardedXp = awarded,
                DailyUsedXp = State.offlinePracticeXpToday,
                DailyCapXp = DailyOfflineXpCap,
                CoinsAwarded = 0,
                TrophiesAwarded = 0,
                GoldenKeysAwarded = 0,
                CapReached = State.offlinePracticeXpToday >= DailyOfflineXpCap
            };
        }

        public static string FormatCountdown(int totalSeconds)
        {
            int s = Math.Max(0, totalSeconds);
            int h = s / 3600;
            int m = (s % 3600) / 60;
            int rem = s % 60;
            return h > 0 ? $"{h:00}:{m:00}:{rem:00}" : $"{m:00}:{rem:00}";
        }
    }
}
