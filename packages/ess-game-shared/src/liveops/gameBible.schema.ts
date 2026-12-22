import { z } from "zod";

export const CurrencyEnum = z.enum(["coins", "gems", "trophies", "golden_keys", "stars", "hints", "freezes"]);
export type CurrencyKind = z.infer<typeof CurrencyEnum>;

export const SpinnerSliceSchema = z
  .object({
    id: z.string().min(1).max(32),
    label: z.string().min(1).max(48),
    rewardType: z.enum(["coins", "gems", "golden_keys", "freezes", "hints", "trial_cosmetic"]),
    amount: z.number().int().min(1).max(100_000),
    weight: z.number().int().min(1).max(100),
  })
  .strict();

export const LevelMilestoneSchema = z
  .object({
    level: z.number().int().min(2).max(200),
    rewardCoins: z.number().int().min(0).max(500_000).default(0),
    rewardGems: z.number().int().min(0).max(10_000).default(0),
    unlock: z.string().min(2).max(64),
  })
  .strict();

export const IapSkuSchema = z
  .object({
    sku: z.string().regex(/^[a-z0-9_.-]{3,64}$/),
    title: z.string().min(2).max(64),
    priceUsd: z.number().min(0.49).max(999.99),
    keepsRewarded: z.literal(true),
  })
  .strict();

export const AdPlacementRuleSchema = z
  .object({
    id: z.string().regex(/^[a-z0-9_]{3,48}$/),
    label: z.string().min(2).max(64).default(""),
    enabled: z.boolean(),
    format: z.enum(["banner", "interstitial", "rewarded", "app_open"]),
    dailyCap: z.number().int().min(0).max(50).default(0),
    cooldownSec: z.number().int().min(0).max(86_400).default(0),
    unitIdOverrideAndroid: z.string().max(128).default(""),
    unitIdOverrideIos: z.string().max(128).default(""),
  })
  .strict();

export type AdPlacementRule = z.infer<typeof AdPlacementRuleSchema>;

export const AdMobPolicySchema = z
  .object({
    enabled: z.boolean(),
    adFreeFirstNGames: z.number().int().min(0).max(20),
    adFreeFirstHours: z.number().int().min(0).max(168),
    interstitialCooldownSec: z.number().int().min(30).max(600),
    interstitialEveryNMatches: z.number().int().min(1).max(10),
    maxInterstitialsPerSession: z.number().int().min(0).max(30),
    suppressInterstitialAfterRewardedSec: z.number().int().min(15).max(600),
    rewardedWinMultiplier: z.number().min(1).max(4),
    bannerInGameplay: z.literal(false), // Hard-locked FALSE across all 100 ESS games!
    bannerAllowedScreens: z.array(z.enum(["LOBBY", "LEAGUES", "SHOP"])).max(3),
    appOpenCooldownHours: z.number().int().min(1).max(24),
    skipAppOpenOnFirstLaunch: z.literal(true),
    androidUnitIds: z
      .object({
        rewarded: z.string().max(128),
        interstitial: z.string().max(128),
        banner: z.string().max(128),
        appOpen: z.string().max(128),
      })
      .strict(),
    iosUnitIds: z
      .object({
        rewarded: z.string().max(128),
        interstitial: z.string().max(128),
        banner: z.string().max(128),
        appOpen: z.string().max(128),
      })
      .strict(),
    placements: z.array(AdPlacementRuleSchema).max(32).default([]),
    futureIapSkus: z.array(IapSkuSchema).max(20).default([]),
  })
  .strict();

export const ExecutableGameBibleSchema = z
  .object({
    bibleVersion: z.number().int().min(1),
    playModes: z
      .object({
        offlinePassAndPlay1v1: z.boolean(),
        offlinePassAndPlay2v2: z.boolean(),
        offlineVsBot: z.boolean(),
        online1v1: z.boolean(),
        online2v2: z.boolean(),
        onlinePrivateRoom: z.boolean(),
      })
      .strict(),
    currencies: z.array(CurrencyEnum).min(1),
    progression: z
      .object({
        baseXp: z.number().int().min(20).max(2000),
        exponent: z.number().min(1.05).max(2.5),
        xpAwards: z
          .object({
            online1v1Win: z.number().int().min(10).max(1000),
            online2v2Win: z.number().int().min(10).max(1000),
            onlineLoss: z.number().int().min(0).max(500),
            bonusHighlight: z.number().int().min(0).max(500),
            offlinePassPlay: z.number().int().min(0).max(100),
            offlineVsBot: z.number().int().min(0).max(100),
            offlinePassPlayDailyXpCap: z.number().int().min(0).max(300),
            offlineVsBotDailyXpCap: z.number().int().min(0).max(300),
          })
          .strict(),
        levelMilestones: z.array(LevelMilestoneSchema).max(50),
      })
      .strict(),
    dailyHooks: z
      .object({
        spinner: z
          .object({
            freePerDay: z.number().int().min(1).max(3),
            maxRewardedSpinsPerDay: z.number().int().min(0).max(5),
            slices: z.array(SpinnerSliceSchema).min(4).max(12),
          })
          .strict()
          .refine((s) => s.slices.reduce((sum, x) => sum + x.weight, 0) === 100, {
            message: "Spinner slice weights must sum to exactly 100.",
          }),
        coinBucket: z
          .object({
            refillMinutes: z.number().int().min(60).max(480),
            baseCoins: z.number().int().min(100).max(20_000),
            levelBonusPerLevel: z.number().int().min(0).max(1000),
            rewardedMultiplier: z.number().int().min(1).max(3),
          })
          .strict(),
        winChests: z
          .object({
            slots: z.literal(4),
            winsPerGoldenKey: z.number().int().min(1).max(10),
          })
          .strict(),
      })
      .strict(),
    admob: AdMobPolicySchema,
  })
  .strict();

export type ExecutableGameBible = z.infer<typeof ExecutableGameBibleSchema>;
export type AdMobPolicy = z.infer<typeof AdMobPolicySchema>;

export const AudioClipStatusEnum = z.enum(["PENDING_APPROVAL", "APPROVED", "REJECTED", "MUTED"]);
export const AudioTriggerEnum = z.enum([
  "ON_VIP_ENTER",
  "ON_QUEEN_POCKET",
  "ON_QUEEN_COVER",
  "ON_CROSS_CLEAR",
  "ON_FOUL",
  "ON_WIN",
  "ON_STREAK_3",
  "MANUAL_SOUNDBOARD",
]);

export const AudioMemeClipSchema = z
  .object({
    clipId: z.string().regex(/^[a-z0-9_-]{4,64}$/),
    gameId: z.string().min(2).max(64).nullable(),
    title: z.string().min(2).max(80),
    captionText: z.string().min(2).max(100),
    language: z.enum(["gu-IN", "hi-IN", "en-IN", "mr-IN", "pa-IN", "ta-IN", "te-IN", "bn-IN", "ja-JP"]),
    triggerType: AudioTriggerEnum,
    audioUrl: z.string().min(1).max(512),
    durationMs: z.number().int().min(200).max(5000),
    loudnessLufs: z.number().min(-24).max(-6),
    status: AudioClipStatusEnum,
    approvedByAdminId: z.string().nullable(),
    unlockMethod: z.enum(["FREE_DEFAULT", "SHOP_COINS", "SEASON_PASS", "ACHIEVEMENT"]),
    priceCoins: z.number().int().min(0).max(500_000),
  })
  .strict();

export type AudioMemeClip = z.infer<typeof AudioMemeClipSchema>;

/**
 * Deterministic ESS XP curve formula shared across Server, Super Admin & Unity clients.
 */
export function xpRequiredForLevel(level: number, baseXp = 100, exponent = 1.45): number {
  return Math.floor(baseXp * Math.pow(Math.max(1, level), exponent));
}

export function computeLevelFromTotalXp(totalXp: number, baseXp = 100, exponent = 1.45): {
  level: number;
  xpIntoLevel: number;
  xpForNextLevel: number;
} {
  let level = 1;
  let remaining = Math.max(0, Math.floor(totalXp));
  while (level < 200) {
    const req = xpRequiredForLevel(level, baseXp, exponent);
    if (remaining < req) {
      return { level, xpIntoLevel: remaining, xpForNextLevel: req };
    }
    remaining -= req;
    level += 1;
  }
  return { level: 200, xpIntoLevel: remaining, xpForNextLevel: xpRequiredForLevel(200, baseXp, exponent) };
}
