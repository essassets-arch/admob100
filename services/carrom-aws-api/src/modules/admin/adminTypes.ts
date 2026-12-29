import { CLUB_STAKES, DEFAULT_APPROVED_AUDIO_CLIPS } from "../../lib/clubStakes.js";
import { COSMETICS_CATALOG } from "../../lib/cosmeticsCatalog.js";
import { TRICK_SHOT_CATALOG } from "../../engine/trickShotCatalog.js";
import {
  BUCKET_MAX_COINS,
  GOLDEN_KEY_VAULT_REWARD,
  GOLDEN_KEYS_FOR_VAULT,
  LUCKY_WHEEL_SEGMENTS,
  MAX_REWARDED_SPINS_PER_DAY,
  createDefaultDailyMissions,
} from "../../store/dataStore.js";

export type CarromAdminRole = "OWNER" | "LIVE_OPS" | "SUPPORT" | "MODERATOR";

export interface AdminTeamAccount {
  id: string;
  email: string;
  displayName: string;
  role: CarromAdminRole;
  active: boolean;
  passwordHash: string;
  createdAt: string;
  lastLoginAt: string | null;
}

export interface PublicAdminAccount {
  id: string;
  email: string;
  displayName: string;
  role: CarromAdminRole;
  active: boolean;
  createdAt: string;
  lastLoginAt: string | null;
}

export interface AdminClubConfig {
  id: string;
  name: string;
  boardId: string;
  entryCoins: number;
  prizeCoins: number;
  unlockLevel: number;
  mode: "classic_queen" | "disc_pool" | "freestyle";
  turnTimerSec: number;
  botDifficulty: "casual" | "club" | "pro" | "master";
  enabled: boolean;
}

export interface AdminPlayModesConfig {
  online1v1: boolean;
  online2v2: boolean;
  onlinePrivateRoom: boolean;
  offlineVsBot: boolean;
  offlinePassAndPlay: boolean;
  trickShots: boolean;
}

export interface AdminXpRulesConfig {
  online1v1Win: number;
  online2v2Win: number;
  onlineLoss: number;
  offlineVsBot: number;
  offlinePassAndPlay: number;
  offlineDailyXpCap: number;
  xpPerLevel: number;
  milestones: Array<{
    level: number;
    rewardCoins: number;
    unlockLabel: string;
  }>;
}

export interface AdminMatchmakingConfig {
  botFallbackDelayMs: number;
  turnTimeoutMs: number;
  allowBotFallbackGlobal: boolean;
  clubBotDifficulty: Record<string, "casual" | "club" | "pro" | "master">;
}

export interface AdminArmoryOverride {
  coinCost: number;
  requiredLevel: number;
  rarity: "starter" | "classic" | "artisan" | "signature";
  allow24hTrial: boolean;
  featured: boolean;
  enabled: boolean;
}

export interface AdminTrickShotOverride {
  parShots: number;
  maxShots: number;
  coinReward: number;
  enabled: boolean;
}

export interface AdminLuckyWheelSlice {
  index: number;
  id: string;
  label: string;
  rewardType: "coins" | "golden_keys" | "freezes" | "trial_cosmetic";
  coins: number;
  keys: number;
  weight: number;
}

export interface AdminRewardsConfig {
  luckyWheel: {
    freeSpinsPerDay: number;
    maxRewardedSpinsPerDay: number;
    slices: AdminLuckyWheelSlice[];
  };
  coinBucket: {
    refillMinutes: number;
    baseCoins: number;
    levelBonusPerLevel: number;
    rewardedMultiplier: number;
  };
  dailyStreak: {
    days: Array<{ day: number; coins: number; freezes: number }>;
    allow2xRewarded: boolean;
  };
  winChests: {
    slots: number;
    winsPerGoldenKey: number;
    vaultKeyCost: number;
    vaultRewardCoins: number;
    vaultRewardXp: number;
    rarities: Record<
      "bronze" | "silver" | "gold" | "emperor",
      { unlockMinutes: number; coins: number; xp: number }
    >;
  };
  dailyQuests: Array<{
    id: string;
    title: string;
    target: number;
    rewardCoins: number;
    enabled: boolean;
  }>;
}

export interface AdminAdPlacementConfig {
  id: string;
  label: string;
  group: "banner" | "interstitial" | "native_321" | "rewarded" | "app_open";
  enabled: boolean;
  dailyCap: number;
  cooldownSec: number;
  unitIdOverrideAndroid: string;
  unitIdOverrideIos: string;
}

export interface AdminAdsConfig {
  masterAndroidEnabled: boolean;
  masterIosEnabled: boolean;
  adFreeFirstNGames: number;
  interstitialCooldownSec: number;
  bannerRefreshSec: number;
  appOpenCooldownHours: number;
  maxAdsPerSession: number;
  bannerTopInGameplayEnabled: boolean;
  androidAppId: string;
  iosAppId: string;
  androidUnitIds: {
    banner: string;
    interstitial: string;
    rewarded: string;
    rewardedInterstitial: string;
    nativeAdvanced: string;
    appOpen: string;
  };
  iosUnitIds: {
    banner: string;
    interstitial: string;
    rewarded: string;
    rewardedInterstitial: string;
    nativeAdvanced: string;
    appOpen: string;
  };
  metaMediation: {
    enabled: boolean;
    appId: string;
    androidPlacementIds: {
      banner: string;
      interstitial: string;
      rewarded: string;
      rewardedInterstitial: string;
      native: string;
      nativeBanner: string;
      mediumRectangle: string;
    };
    iosPlacementIds: {
      banner: string;
      interstitial: string;
      rewarded: string;
      rewardedInterstitial: string;
      native: string;
      nativeBanner: string;
      mediumRectangle: string;
    };
  };
  placements: AdminAdPlacementConfig[];
}

export interface AdminBanRecord {
  id: string;
  targetType: "USER" | "DEVICE" | "IP_HASH";
  targetValue: string;
  targetDisplayName?: string;
  reason: string;
  expiresAt: string | null;
  status: "ACTIVE" | "REVOKED";
  createdBy: string;
  createdAt: string;
  revokedBy?: string | null;
  revokedAt?: string | null;
  revokeReason?: string | null;
}

export interface AdminChatReportRecord {
  id: string;
  reporterUserId: string;
  reportedUserId: string;
  reportedDisplayName?: string;
  reason: string;
  roomId?: string;
  transcript: Array<{ senderId: string; senderName: string; body: string; atUtc?: string }>;
  status: "OPEN" | "RESOLVED";
  resolutionAction?: "MUTE_1H" | "MUTE_24H" | "SHADOW_MUTE" | "BAN" | "DISMISS" | null;
  resolutionReason?: string | null;
  resolvedBy?: string | null;
  resolvedAt?: string | null;
  createdAt: string;
}

export interface AdminVoiceClipRecord {
  clipId: string;
  title: string;
  captionText: string;
  language: string;
  triggerType: string;
  durationMs: number;
  status: "APPROVED" | "PENDING_APPROVAL" | "MUTED" | "REJECTED";
  audioDataUrl?: string;
  updatedBy: string;
  updatedAt: string;
}

export interface AdminPushDeviceRecord {
  token: string;
  userId: string;
  platform: "ANDROID" | "IOS";
  countryCode: string;
  appVersion: string;
  updatedAt: string;
}

export interface AdminPushCampaignRecord {
  id: string;
  title: string;
  body: string;
  deepLink: string;
  audience: "ALL" | "INACTIVE_3D" | "NEW_USERS" | "REGISTERED";
  platform: "ALL" | "ANDROID" | "IOS";
  countryCode: string;
  scheduledFor: string | null;
  status: "SENT" | "PARTIAL" | "NO_DEVICES" | "FAILED" | "SCHEDULED" | "CANCELLED" | "DRY_RUN";
  deliveryMode?: "FCM_LIVE" | "PUSH_CENTER" | "TEST_PREVIEW";
  remoteCampaignId?: string | null;
  estimatedRecipients: number;
  targetedDevices?: number;
  deliveredCount?: number;
  failedCount?: number;
  sentAt?: string | null;
  errorSummary?: string | null;
  createdBy: string;
  createdAt: string;
}

export interface AdminAppControlConfig {
  maintenanceMode: boolean;
  maintenanceMessage: string;
  minAndroidVersionCode: number;
  minIosBuildNumber: number;
  latestVersionName: string;
  forceUpdate: boolean;
  lobbyAnnouncementBanner: string;
  eventCoinMultiplier: number;
  playStoreUrl: string;
  appStoreUrl: string;
}

export interface CarromAdminConfigBlob {
  clubs: AdminClubConfig[];
  playModes: AdminPlayModesConfig;
  xpRules: AdminXpRulesConfig;
  matchmaking: AdminMatchmakingConfig;
  armoryOverrides: Record<string, AdminArmoryOverride>;
  trickShotOverrides: Record<string, AdminTrickShotOverride>;
  rewards: AdminRewardsConfig;
  ads: AdminAdsConfig;
  moderation: {
    bans: AdminBanRecord[];
    chatReports: AdminChatReportRecord[];
    blockedWords: string[];
    voiceClips: AdminVoiceClipRecord[];
    globalVoiceMute: boolean;
  };
  pushCampaigns: AdminPushCampaignRecord[];
  pushDevices: AdminPushDeviceRecord[];
  appControl: AdminAppControlConfig;
  adminTeam: AdminTeamAccount[];
  updatedAt: string;
}

export function createDefaultCarromAdminConfig(): CarromAdminConfigBlob {
  const now = new Date().toISOString();
  const clubs: AdminClubConfig[] = CLUB_STAKES.map((c, idx) => ({
    id: c.id,
    name: c.name,
    boardId: c.boardId,
    entryCoins: c.entryCoins,
    prizeCoins: c.prizeCoins,
    unlockLevel: c.unlockLevel,
    mode: "classic_queen",
    turnTimerSec: 25,
    botDifficulty: idx <= 1 ? "casual" : idx <= 3 ? "club" : idx === 4 ? "pro" : "master",
    enabled: true,
  }));

  const clubBotDifficulty: Record<string, "casual" | "club" | "pro" | "master"> = {};
  for (const c of clubs) clubBotDifficulty[c.id] = c.botDifficulty;

  const armoryOverrides: Record<string, AdminArmoryOverride> = {};
  for (const item of COSMETICS_CATALOG) {
    armoryOverrides[item.id] = {
      coinCost: item.coinCost,
      requiredLevel: item.requiredLevel,
      rarity: item.rarity,
      allow24hTrial: item.coinCost > 0,
      featured: item.rarity === "signature",
      enabled: true,
    };
  }

  const trickShotOverrides: Record<string, AdminTrickShotOverride> = {};
  for (const level of TRICK_SHOT_CATALOG) {
    trickShotOverrides[String(level.id)] = {
      parShots: level.parShots,
      maxShots: level.maxShots,
      coinReward: level.coinReward,
      enabled: true,
    };
  }

  const defaultVoiceClips: AdminVoiceClipRecord[] = [...DEFAULT_APPROVED_AUDIO_CLIPS].map((clipId) => ({
    clipId,
    title: clipId
      .replace(/^(meme|sfx|clip)_/, "")
      .split("_")
      .map((w) => w.charAt(0).toUpperCase() + w.slice(1))
      .join(" "),
    captionText: clipId.startsWith("meme_") ? "Club Reaction Line" : "Table Audio Cue",
    language: clipId.includes("guj") || clipId.includes("rani") || clipId.includes("gayo") ? "gu-IN" : "hi-IN",
    triggerType: clipId.includes("queen") || clipId.includes("rani")
      ? "ON_QUEEN_POCKET"
      : clipId.includes("foul") || clipId.includes("gayo")
        ? "ON_FOUL"
        : "MANUAL_SOUNDBOARD",
    durationMs: 1450,
    status: "APPROVED",
    updatedBy: "system",
    updatedAt: now,
  }));

  return {
    clubs,
    playModes: {
      online1v1: true,
      online2v2: true,
      onlinePrivateRoom: true,
      offlineVsBot: true,
      offlinePassAndPlay: true,
      trickShots: true,
    },
    xpRules: {
      online1v1Win: 90,
      online2v2Win: 90,
      onlineLoss: 30,
      offlineVsBot: 15,
      offlinePassAndPlay: 20,
      offlineDailyXpCap: 100,
      xpPerLevel: 250,
      milestones: [
        { level: 2, rewardCoins: 1000, unlockLabel: "Jaipur Haveli Club" },
        { level: 3, rewardCoins: 1500, unlockLabel: "Delhi Durbar Club" },
        { level: 5, rewardCoins: 2500, unlockLabel: "London Club & 2v2 Ranked" },
        { level: 8, rewardCoins: 4000, unlockLabel: "Dubai Majlis High-Stakes" },
      ],
    },
    matchmaking: {
      botFallbackDelayMs: 5000,
      turnTimeoutMs: 25000,
      allowBotFallbackGlobal: true,
      clubBotDifficulty,
    },
    armoryOverrides,
    trickShotOverrides,
    rewards: {
      luckyWheel: {
        freeSpinsPerDay: 1,
        maxRewardedSpinsPerDay: MAX_REWARDED_SPINS_PER_DAY,
        slices: LUCKY_WHEEL_SEGMENTS.map((s) => ({
          index: s.index,
          id: s.id,
          label: s.label,
          rewardType: s.keys > 0 && s.coins < 500 ? "golden_keys" : "coins",
          coins: s.coins,
          keys: s.keys,
          weight: s.weight,
        })),
      },
      coinBucket: {
        refillMinutes: 210,
        baseCoins: BUCKET_MAX_COINS,
        levelBonusPerLevel: 0,
        rewardedMultiplier: 2,
      },
      dailyStreak: {
        days: [
          { day: 1, coins: 140, freezes: 0 },
          { day: 2, coins: 180, freezes: 0 },
          { day: 3, coins: 220, freezes: 0 },
          { day: 4, coins: 260, freezes: 0 },
          { day: 5, coins: 300, freezes: 0 },
          { day: 6, coins: 340, freezes: 0 },
          { day: 7, coins: 380, freezes: 1 },
        ],
        allow2xRewarded: true,
      },
      winChests: {
        slots: 4,
        winsPerGoldenKey: 1,
        vaultKeyCost: GOLDEN_KEYS_FOR_VAULT,
        vaultRewardCoins: GOLDEN_KEY_VAULT_REWARD.coins,
        vaultRewardXp: GOLDEN_KEY_VAULT_REWARD.xp,
        rarities: {
          bronze: { unlockMinutes: 15, coins: 120, xp: 40 },
          silver: { unlockMinutes: 60, coins: 260, xp: 85 },
          gold: { unlockMinutes: 180, coins: 520, xp: 160 },
          emperor: { unlockMinutes: 360, coins: 1100, xp: 320 },
        },
      },
      dailyQuests: createDefaultDailyMissions().map((m) => ({
        id: m.id,
        title: m.title,
        target: m.target,
        rewardCoins: m.rewardCoins,
        enabled: true,
      })),
    },
    ads: {
      masterAndroidEnabled: true,
      masterIosEnabled: true,
      adFreeFirstNGames: 1,
      interstitialCooldownSec: 30,
      bannerRefreshSec: 50,
      appOpenCooldownHours: 1,
      maxAdsPerSession: 24,
      bannerTopInGameplayEnabled: true,
      androidAppId: "ca-app-pub-9242941777849545~8872725952",
      iosAppId: "ca-app-pub-9242941777849545~2247928657",
      androidUnitIds: {
        banner: "ca-app-pub-9242941777849545/5076262810",
        interstitial: "ca-app-pub-9242941777849545/3383907196",
        rewarded: "ca-app-pub-9242941777849545/9994235932",
        rewardedInterstitial: "ca-app-pub-9242941777849545/4798070379",
        nativeAdvanced: "ca-app-pub-9242941777849545/8401952667",
        appOpen: "ca-app-pub-9242941777849545/7731355475",
      },
      iosUnitIds: {
        banner: "ca-app-pub-9242941777849545/3389299136",
        interstitial: "ca-app-pub-9242941777849545/7834288091",
        rewarded: "ca-app-pub-9242941777849545/3495587832",
        rewardedInterstitial: "ca-app-pub-9242941777849545/1596182806",
        nativeAdvanced: "ca-app-pub-9242941777849545/1413359137",
        appOpen: "ca-app-pub-9242941777849545/1772965139",
      },
      metaMediation: {
        enabled: true,
        appId: "1797934894631469",
        androidPlacementIds: {
          banner: "1797934894631469_1797935021298123",
          interstitial: "1797934894631469_1797935037964788",
          rewarded: "1797934894631469_1797935047964787",
          rewardedInterstitial: "1797934894631469_1797935031298122",
          native: "1797934894631469_1797935044631454",
          nativeBanner: "1797934894631469_1797935034631455",
          mediumRectangle: "1797934894631469_1797935024631456",
        },
        iosPlacementIds: {
          banner: "1797934894631469_1797935014631457",
          interstitial: "1797934894631469_1797935051298120",
          rewarded: "1797934894631469_1797935041298121",
          rewardedInterstitial: "1797934894631469_1797935027964789",
          native: "1797934894631469_1797935011298124",
          nativeBanner: "1797934894631469_1797935007964791",
          mediumRectangle: "1797934894631469_1797935017964790",
        },
      },
      placements: [
        { id: "lobby_banner", label: "Bottom Banner (Lounge / Tricks / Armory / Ranks)", group: "banner", enabled: true, dailyCap: 0, cooldownSec: 50, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "gameplay_top_banner", label: "Top Fixed Gameplay Banner Dock (Online & Offline)", group: "banner", enabled: true, dailyCap: 0, cooldownSec: 50, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "app_open_resume", label: "Warm App Resume Open Ad", group: "app_open", enabled: true, dailyCap: 10, cooldownSec: 3600, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "post_match_interstitial", label: "Post-Match Finished Interstitial", group: "interstitial", enabled: true, dailyCap: 24, cooldownSec: 30, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "interstitial_lobby_play_online", label: "Play Online Hero Button (Ad-Free)", group: "native_321", enabled: false, dailyCap: 0, cooldownSec: 30, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "interstitial_lobby_play_computer", label: "Play vs Computer (Native 3-2-1)", group: "native_321", enabled: true, dailyCap: 0, cooldownSec: 30, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "interstitial_lobby_play_offline", label: "Pass & Play (Native 3-2-1)", group: "native_321", enabled: true, dailyCap: 0, cooldownSec: 30, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "interstitial_lobby_private_table", label: "Private Table (Native 3-2-1)", group: "native_321", enabled: true, dailyCap: 0, cooldownSec: 30, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "interstitial_lucky_wheel_free", label: "Lucky Wheel Free Spin (Native 3-2-1)", group: "native_321", enabled: true, dailyCap: 0, cooldownSec: 30, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "interstitial_coin_bucket_collect", label: "Coin Bucket Free Collect (Native 3-2-1)", group: "native_321", enabled: true, dailyCap: 0, cooldownSec: 30, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "interstitial_daily_streak_claim", label: "Daily Streak Free Claim (Native 3-2-1)", group: "native_321", enabled: true, dailyCap: 0, cooldownSec: 30, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "interstitial_golden_key_vault", label: "Golden Key Vault Open (Native 3-2-1)", group: "native_321", enabled: true, dailyCap: 0, cooldownSec: 30, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "rewarded_double_coins", label: "Victory 2X Coins / Post-Loss Rebate", group: "rewarded", enabled: true, dailyCap: 10, cooldownSec: 0, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "rewarded_daily_spin", label: "Lucky Wheel Extra Spin", group: "rewarded", enabled: true, dailyCap: 2, cooldownSec: 0, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "rewarded_bucket_2x", label: "Coin Bucket 2X Coin Boost", group: "rewarded", enabled: true, dailyCap: 4, cooldownSec: 0, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "rewarded_daily_2x", label: "Daily Streak 2X Reward", group: "rewarded", enabled: true, dailyCap: 1, cooldownSec: 0, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "rewarded_chest_boost", label: "Bonus Kit Box (+250 Coins & +1 Key)", group: "rewarded", enabled: true, dailyCap: 3, cooldownSec: 0, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "rewarded_armory_trial", label: "Armory 24H Free Trial", group: "rewarded", enabled: true, dailyCap: 4, cooldownSec: 0, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
        { id: "rewarded_coin_rescue", label: "Low-Coin Club Rescue (+300 Coins)", group: "rewarded", enabled: true, dailyCap: 3, cooldownSec: 0, unitIdOverrideAndroid: "", unitIdOverrideIos: "" },
      ],
    },
    moderation: {
      bans: [],
      chatReports: [],
      blockedWords: ["scam", "free-coins", "hack", "cheat-apk", "telegram-coins", "mod-apk"],
      voiceClips: defaultVoiceClips,
      globalVoiceMute: false,
    },
    pushCampaigns: [],
    pushDevices: [],
    appControl: {
      maintenanceMode: false,
      maintenanceMessage: "Carrom Clash servers are undergoing quick maintenance. Back in a few minutes.",
      minAndroidVersionCode: 5,
      minIosBuildNumber: 1,
      latestVersionName: "1.0.42",
      forceUpdate: false,
      lobbyAnnouncementBanner: "",
      eventCoinMultiplier: 1,
      playStoreUrl: "https://play.google.com/store/apps/details?id=com.emperorsmartsolutions.carromclash",
      appStoreUrl: "https://apps.apple.com/app/id6843290784",
    },
    adminTeam: [],
    updatedAt: now,
  };
}

export function mergeAdminConfig(raw: unknown): CarromAdminConfigBlob {
  const defaults = createDefaultCarromAdminConfig();
  if (!raw || typeof raw !== "object" || Array.isArray(raw)) return defaults;
  const src = raw as Partial<CarromAdminConfigBlob>;

  return {
    clubs: Array.isArray(src.clubs) && src.clubs.length > 0 ? src.clubs : defaults.clubs,
    playModes: { ...defaults.playModes, ...(src.playModes ?? {}) },
    xpRules: {
      ...defaults.xpRules,
      ...(src.xpRules ?? {}),
      milestones:
        Array.isArray(src.xpRules?.milestones) && src.xpRules.milestones.length > 0
          ? src.xpRules.milestones
          : defaults.xpRules.milestones,
    },
    matchmaking: {
      ...defaults.matchmaking,
      ...(src.matchmaking ?? {}),
      clubBotDifficulty: {
        ...defaults.matchmaking.clubBotDifficulty,
        ...(src.matchmaking?.clubBotDifficulty ?? {}),
      },
    },
    armoryOverrides: {
      ...defaults.armoryOverrides,
      ...(src.armoryOverrides ?? {}),
    },
    trickShotOverrides: {
      ...defaults.trickShotOverrides,
      ...(src.trickShotOverrides ?? {}),
    },
    rewards: {
      luckyWheel: {
        ...defaults.rewards.luckyWheel,
        ...(src.rewards?.luckyWheel ?? {}),
        slices:
          Array.isArray(src.rewards?.luckyWheel?.slices) && src.rewards.luckyWheel.slices.length > 0
            ? src.rewards.luckyWheel.slices
            : defaults.rewards.luckyWheel.slices,
      },
      coinBucket: {
        ...defaults.rewards.coinBucket,
        ...(src.rewards?.coinBucket ?? {}),
      },
      dailyStreak: {
        days:
          Array.isArray(src.rewards?.dailyStreak?.days) && src.rewards.dailyStreak.days.length === 7
            ? src.rewards.dailyStreak.days
            : defaults.rewards.dailyStreak.days,
        allow2xRewarded:
          src.rewards?.dailyStreak?.allow2xRewarded ?? defaults.rewards.dailyStreak.allow2xRewarded,
      },
      winChests: {
        ...defaults.rewards.winChests,
        ...(src.rewards?.winChests ?? {}),
        rarities: {
          ...defaults.rewards.winChests.rarities,
          ...(src.rewards?.winChests?.rarities ?? {}),
        },
      },
      dailyQuests:
        Array.isArray(src.rewards?.dailyQuests) && src.rewards.dailyQuests.length > 0
          ? src.rewards.dailyQuests
          : defaults.rewards.dailyQuests,
    },
    ads: (() => {
      const mergedAds: Record<string, unknown> = { ...defaults.ads, ...(src.ads ?? {}) };
      delete mergedAds.unityFallback;
      return {
        ...(mergedAds as unknown as AdminAdsConfig),
        androidUnitIds: { ...defaults.ads.androidUnitIds, ...(src.ads?.androidUnitIds ?? {}) },
        iosUnitIds: { ...defaults.ads.iosUnitIds, ...(src.ads?.iosUnitIds ?? {}) },
        metaMediation: {
          ...defaults.ads.metaMediation,
          ...(src.ads?.metaMediation ?? {}),
          androidPlacementIds: {
            ...defaults.ads.metaMediation.androidPlacementIds,
            ...(src.ads?.metaMediation?.androidPlacementIds ?? {}),
          },
          iosPlacementIds: {
            ...defaults.ads.metaMediation.iosPlacementIds,
            ...(src.ads?.metaMediation?.iosPlacementIds ?? {}),
          },
        },
        placements:
          Array.isArray(src.ads?.placements) && src.ads.placements.length > 0
            ? src.ads.placements
            : defaults.ads.placements,
      };
    })(),
    moderation: {
      bans: Array.isArray(src.moderation?.bans) ? src.moderation.bans : defaults.moderation.bans,
      chatReports: Array.isArray(src.moderation?.chatReports)
        ? src.moderation.chatReports
        : defaults.moderation.chatReports,
      blockedWords: Array.isArray(src.moderation?.blockedWords)
        ? src.moderation.blockedWords
        : defaults.moderation.blockedWords,
      voiceClips:
        Array.isArray(src.moderation?.voiceClips) && src.moderation.voiceClips.length > 0
          ? src.moderation.voiceClips
          : defaults.moderation.voiceClips,
      globalVoiceMute: Boolean(src.moderation?.globalVoiceMute ?? false),
    },
    pushCampaigns: Array.isArray(src.pushCampaigns) ? src.pushCampaigns : defaults.pushCampaigns,
    pushDevices: Array.isArray(src.pushDevices) ? src.pushDevices : defaults.pushDevices,
    appControl: { ...defaults.appControl, ...(src.appControl ?? {}) },
    adminTeam: Array.isArray(src.adminTeam) ? src.adminTeam : defaults.adminTeam,
    updatedAt: typeof src.updatedAt === "string" ? src.updatedAt : defaults.updatedAt,
  };
}
