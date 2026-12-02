export interface GameRecord {
  gameId: string;
  registrySlot: string;
  displayName: string;
  shortName: string;
  genre: string;
  category: string;
  engine: string;
  status: "ACTIVE" | "QA" | "PLANNED" | "MAINTENANCE";
  isFlagshipUnity: boolean;
  podLocalUrl: string | null;
  podProdUrl?: string | null;
  webglLocalUrl: string | null;
  worldTheme: {
    name: string;
    bgPrimary: string;
    bgSurface: string;
    accentPrimary: string;
    accentSecondary: string;
    accentDanger: string;
    textPrimary: string;
  };
  capabilities: string[];
  livePodTelemetry: {
    ccu: number;
    activeTables: number;
    modeBreakdown?: {
      oneVsOne: number;
      twoVsTwo: number;
      privateRooms: number;
    };
    lastHeartbeatAt: string | null;
    healthy: boolean;
  };
}

export interface PortfolioOverview {
  storageMode?: "memory" | "prisma";
  kpis: {
    totalPortfolioApps: number;
    totalCcu: number;
    activeTables: number;
    economyVolume24h: number;
    pendingAudioCount: number;
    openChatReports: number;
    activeGlobalBans?: number;
    unhealthyPods: number;
  };
  pinnedFlagships: GameRecord[];
  urgentQueue: Array<{ severity: string; label: string; route: string }>;
  recentAudit: AuditLogItem[];
}

export interface LivePodEntry {
  gameId: string;
  registrySlot: string;
  displayName: string;
  genre: string;
  status: string;
  podLocalUrl: string | null;
  webglLocalUrl: string | null;
  worldTheme: GameRecord["worldTheme"];
  ccu: number;
  activeTables: number;
  mode1v1Tables: number;
  mode2v2Tables: number;
  privateRooms: number;
  healthy: boolean;
  lastHeartbeatAt: string | null;
  heartbeatAgeSec: number | null;
}

export interface LiveTablesResponse {
  summary: {
    totalPods: number;
    healthyPods: number;
    totalCcu: number;
    totalActiveTables: number;
    total1v1Tables: number;
    total2v2Tables: number;
  };
  pods: LivePodEntry[];
}

export interface GlobalBanItem {
  id: string;
  targetType: "USER" | "DEVICE" | "IP_HASH";
  targetValue: string;
  reason: string;
  bannedBy: string;
  active: boolean;
  createdAt: string;
}

export interface ExecutableBible {
  bibleVersion: number;
  playModes: {
    offlinePassAndPlay1v1: boolean;
    offlinePassAndPlay2v2: boolean;
    offlineVsBot: boolean;
    online1v1: boolean;
    online2v2: boolean;
    onlinePrivateRoom: boolean;
  };
  currencies: string[];
  progression: {
    baseXp: number;
    exponent: number;
    xpAwards: {
      online1v1Win: number;
      online2v2Win: number;
      onlineLoss: number;
      bonusHighlight: number;
      offlinePassPlay: number;
      offlineVsBot: number;
      offlinePassPlayDailyXpCap: number;
      offlineVsBotDailyXpCap: number;
    };
    levelMilestones: Array<{ level: number; rewardCoins: number; rewardGems: number; unlock: string }>;
  };
  dailyHooks: {
    spinner: {
      freePerDay: number;
      maxRewardedSpinsPerDay: number;
      slices: Array<{ id: string; label: string; rewardType: string; amount: number; weight: number }>;
    };
    coinBucket: {
      refillMinutes: number;
      baseCoins: number;
      levelBonusPerLevel: number;
      rewardedMultiplier: number;
    };
    winChests: {
      slots: 4;
      winsPerGoldenKey: number;
    };
  };
  admob: {
    enabled: boolean;
    adFreeFirstNGames: number;
    adFreeFirstHours: number;
    interstitialCooldownSec: number;
    interstitialEveryNMatches: number;
    maxInterstitialsPerSession: number;
    suppressInterstitialAfterRewardedSec: number;
    rewardedWinMultiplier: number;
    bannerInGameplay: false;
    bannerAllowedScreens: string[];
    appOpenCooldownHours: number;
    skipAppOpenOnFirstLaunch: true;
    androidUnitIds: { rewarded: string; interstitial: string; banner: string; appOpen: string };
    iosUnitIds: { rewarded: string; interstitial: string; banner: string; appOpen: string };
    placements?: Array<{
      id: string;
      label: string;
      enabled: boolean;
      format: "banner" | "interstitial" | "rewarded" | "app_open";
      dailyCap: number;
      cooldownSec: number;
      unitIdOverrideAndroid: string;
      unitIdOverrideIos: string;
    }>;
    futureIapSkus: Array<{ sku: string; title: string; priceUsd: number; keepsRewarded: true }>;
  };
}

export interface AudioVaultItem {
  clipId: string;
  gameId: string | null;
  title: string;
  captionText: string;
  language: string;
  triggerType: string;
  audioUrl: string;
  durationMs: number;
  loudnessLufs: number;
  status: "PENDING_APPROVAL" | "APPROVED" | "REJECTED" | "MUTED";
  approvedByAdminId: string | null;
  rejectionReason: string | null;
  unlockMethod: string;
  priceCoins: number;
}

export interface AuditLogItem {
  id: string;
  actorId: string;
  role: string;
  gameId: string | null;
  action: string;
  targetType: string;
  targetId: string;
  reason: string;
  createdAt: string;
}
