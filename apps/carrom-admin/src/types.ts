export type AdminRole = "OWNER" | "LIVE_OPS" | "SUPPORT" | "MODERATOR";

export type NavPageId =
  | "dashboard"
  | "live-tables"
  | "matches"
  | "players"
  | "wallet"
  | "clubs-rules"
  | "armory"
  | "trick-shots"
  | "rewards"
  | "ads"
  | "moderation"
  | "system";

export interface AdminSessionUser {
  id: string;
  email: string;
  displayName: string;
  role: AdminRole;
}

export interface Paginated<T> {
  items: T[];
  total: number;
  page: number;
  limit: number;
  totalPages: number;
}

export interface DashboardPayload {
  rangeDays: 7 | 30 | 90;
  storageMode: "postgresql" | "memory";
  live: {
    connectedClients: number;
    activeRooms: number;
    queuedPlayers: number;
    mode1v1Tables: number;
    mode2v2Tables: number;
    privateRooms: number;
    humanVsHumanTables?: number;
    humanVsBotTables?: number;
    activeHumanPlayers?: number;
    activeBotPlayers?: number;
  };
  kpis: {
    totalPlayers: number;
    activePlayers: number;
    suspendedPlayers: number;
    newUsersToday: number;
    totalMatches: number;
    matchesToday: number;
    humanMatchesToday: number;
    botMatchesToday: number;
    humanMatchPct: number;
    coinsMinted24h: number;
    coinsSpent24h: number;
    netCoinFlow24h: number;
    ssvGrants24h: number;
    ssvConsumed24h: number;
  };
  loginSplit: {
    google: number;
    apple: number;
    facebook: number;
    snapchat: number;
    guest: number;
  };
  matchesByMode: {
    disc_pool: number;
    classic_queen: number;
    freestyle: number;
  };
  timeseries: Array<{
    date: string;
    newUsers: number;
    matches: number;
    ssvGrants: number;
    coinsMinted: number;
    coinsSpent: number;
  }>;
  attention: {
    openChatReports: number;
    pendingVoiceClips: number;
    flaggedMatches: number;
    suspendedPlayers: number;
    activeBans: number;
    maintenanceMode: boolean;
  };
}

export interface LiveRoomItem {
  roomId: string;
  roomCode: string | null;
  clubId: string;
  mode: string;
  format: string;
  status: string;
  entryCoins: number;
  prizeCoins: number;
  shotCount: number;
  turnSeat: number;
  createdAt: string;
  elapsedSec: number;
  hasBot: boolean;
  humanCount: number;
  botCount: number;
  seats: Array<{
    seat: number;
    team: number;
    userId: string;
    displayName: string;
    eloRating: number;
    isBot: boolean;
    connected: boolean;
    pocketsCount: number;
    queenCovered: boolean;
  }>;
}

export interface MatchmakingConfig {
  botFallbackDelayMs: number;
  turnTimeoutMs: number;
  allowBotFallbackGlobal: boolean;
  clubBotDifficulty: Record<string, "casual" | "club" | "pro" | "master">;
}

export interface LiveTelemetrySnapshot {
  stats: { connectedClients: number; activeRooms: number; queuedPlayers: number };
  breakdown: {
    ccu: number;
    activeTables: number;
    mode1v1Tables: number;
    mode2v2Tables: number;
    privateRooms: number;
    humanVsHumanTables?: number;
    humanVsBotTables?: number;
    activeHumanPlayers?: number;
    activeBotPlayers?: number;
  };
  clubCounts: Record<string, { players: number; tables: number }>;
  rooms: LiveRoomItem[];
  onlineUserIds?: string[];
}

export interface LiveTablesPayload {
  stats: { connectedClients: number; activeRooms: number; queuedPlayers: number };
  breakdown: {
    ccu: number;
    activeTables: number;
    mode1v1Tables: number;
    mode2v2Tables: number;
    privateRooms: number;
    humanVsHumanTables?: number;
    humanVsBotTables?: number;
    activeHumanPlayers?: number;
    activeBotPlayers?: number;
  };
  clubCounts: Record<string, { players: number; tables: number }>;
  matchmaking: MatchmakingConfig & { runtime: { botFallbackDelayMs: number; turnTimeoutMs: number } };
  rooms: LiveRoomItem[];
}

export interface MatchRow {
  matchId: string;
  mode: string;
  format: string;
  roomCode: string | null;
  winnerTeam: number;
  totalShots: number;
  finalStateHash: string;
  matchSeed: string;
  flagged: boolean;
  startedAt: string;
  finishedAt: string | null;
  durationSec: number;
  participants: Array<{
    userId: string;
    displayName: string;
    seat: number;
    team: number;
    finalScore: number;
    pocketsCount: number;
    queenCovered: boolean;
    eloBefore: number;
    eloDelta: number;
    won: boolean;
  }>;
}

export interface PlayersSummaryPayload {
  totalPlayers: number;
  activePlayers: number;
  suspendedPlayers: number;
  deletedPlayers: number;
  onlineNow: number;
  newToday: number;
  newLast7d: number;
  activeLast24h: number;
  activeLast7d: number;
  registeredPlayers: number;
  unregisteredPlayers: number;
  socialLinkedPlayers: number;
  guestPlayers: number;
  providerSplit: {
    google: number;
    apple: number;
    facebook: number;
    snapchat: number;
    guest: number;
  };
  totalCoinsHeld: number;
  avgCoinsPerPlayer: number;
  topCountries: Array<{ countryCode: string; count: number }>;
}

export interface PlayerRow {
  userId: string;
  displayName: string;
  countryCode: string;
  status: "ACTIVE" | "SUSPENDED" | "DELETED";
  primaryProvider: string;
  linkedProviders: string[];
  emailMasked: string | null;
  playerLevel: number;
  playerXp: number;
  eloRating: number;
  coins: number;
  freezes: number;
  goldenKeys: number;
  totalMatches: number;
  totalWins: number;
  winRatePct: number;
  winStreak: number;
  createdAt: string;
  updatedAt: string;
}

export interface PlayerDetailPayload {
  player: PlayerRow & {
    bestWinStreak: number;
    queensCovered: number;
    avatarUrl: string | null;
    equippedStrikerId: string;
    equippedBoardId: string;
    equippedPuckId: string;
    equippedTrailId: string;
    socialLinkBonusClaimed: boolean;
    dailyStreakDay: number;
    lastDailyClaimUtc: string | null;
    activeRefreshTokenCount: number;
  };
  identities: Array<{ provider: string; emailMasked: string | null; createdAt: string }>;
  recentLedger: Array<{
    id: string;
    currency: string;
    deltaAmount: number;
    reason: string;
    idempotencyKey: string;
    createdAt: string;
  }>;
  cosmetics: {
    owned: Array<{ cosmeticId: string; category: string; unlockedAtLevel: number; unlockedAt: string }>;
    trials: Array<{ cosmeticId: string; category: string; expiresAt: string }>;
  };
  progress: {
    trickShots: Array<{ levelId: number; stars: number; bestShots: number; syncedAt: string }>;
    winChests: Array<{ id: string; slotIndex: number; rarity: string; unlocksAt: string; openedAt: string | null }>;
    dailySpinsToday: number;
    dailyClaimsCount: number;
    dailyMissions: Array<{ id: string; title: string; target: number; progress: number; rewardCoins: number; claimed: boolean }>;
    coinBucketStartedAt: string | null;
  };
  recentMatches: Array<{
    matchId: string;
    mode: string;
    format: string;
    won: boolean;
    finalScore: number;
    pocketsCount: number;
    queenCovered: boolean;
    eloDelta: number;
    startedAt: string;
  }>;
}

export interface LedgerRow {
  id: string;
  userId: string;
  displayName: string;
  currency: string;
  deltaAmount: number;
  reason: string;
  idempotencyKey: string;
  createdAt: string;
}

export interface WalletSummaryPayload {
  rangeDays: 7 | 30;
  totalMinted: number;
  totalSpent: number;
  netChange: number;
  dailyFlow: Array<{ date: string; minted: number; spent: number }>;
  topHolders: Array<{
    userId: string;
    displayName: string;
    countryCode: string;
    playerLevel: number;
    eloRating: number;
    coins: number;
  }>;
}

export interface ClubConfig {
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

export interface PlayModesConfig {
  online1v1: boolean;
  online2v2: boolean;
  onlinePrivateRoom: boolean;
  offlineVsBot: boolean;
  offlinePassAndPlay: boolean;
  trickShots: boolean;
}

export interface XpRulesConfig {
  online1v1Win: number;
  online2v2Win: number;
  onlineLoss: number;
  offlineVsBot: number;
  offlinePassAndPlay: number;
  offlineDailyXpCap: number;
  xpPerLevel: number;
  milestones: Array<{ level: number; rewardCoins: number; unlockLabel: string }>;
}

export interface ArmoryItem {
  id: string;
  category: "striker" | "board" | "puck" | "trail";
  name: string;
  subtitle: string;
  rarity: "starter" | "classic" | "artisan" | "signature";
  requiredLevel: number;
  coinCost: number;
  primaryHex: string;
  accentHex: string;
  allow24hTrial: boolean;
  featured: boolean;
  enabled: boolean;
  stats: { ownedCount: number; equippedCount: number; activeTrialCount: number };
}

export interface TrickShotLevel {
  id: number;
  chapter: number;
  title: string;
  pieceCount: number;
  requireQueenCover: boolean;
  parShots: number;
  maxShots: number;
  coinReward: number;
  enabled: boolean;
  analytics: {
    clears: number;
    progressionPct: number;
    avgShots: number;
    stars1: number;
    stars2: number;
    stars3: number;
  };
}

export interface RewardsConfig {
  luckyWheel: {
    freeSpinsPerDay: number;
    maxRewardedSpinsPerDay: number;
    slices: Array<{
      index: number;
      id: string;
      label: string;
      rewardType: "coins" | "golden_keys" | "freezes" | "trial_cosmetic";
      coins: number;
      keys: number;
      weight: number;
    }>;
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
    rarities: Record<"bronze" | "silver" | "gold" | "emperor", { unlockMinutes: number; coins: number; xp: number }>;
  };
  dailyQuests: Array<{ id: string; title: string; target: number; rewardCoins: number; enabled: boolean }>;
}

export interface RewardsPayload {
  config: RewardsConfig;
  analytics: {
    totalSpins: number;
    freeSpins: number;
    rewardedSpins: number;
    spinBySegment: Record<string, number>;
    totalDailyClaims: number;
    doubledDailyClaims: number;
    chestCounts: { bronze: number; silver: number; gold: number; emperor: number; opened: number; unopened: number };
  };
}

export interface AdPlacement {
  id: string;
  label: string;
  group: "banner" | "interstitial" | "native_321" | "rewarded" | "app_open";
  enabled: boolean;
  dailyCap: number;
  cooldownSec: number;
  unitIdOverrideAndroid: string;
  unitIdOverrideIos: string;
}

export interface AdsConfig {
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
  placements: AdPlacement[];
}

export interface SsvGrantRow {
  transactionId: string;
  userId: string;
  displayName: string | null;
  adUnit: string;
  rewardType: string;
  rewardAmount: number;
  verifiedAt: string;
  consumedAt: string | null;
}

export interface ModerationPayload {
  bans: Array<{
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
  }>;
  chatReports: Array<{
    id: string;
    reporterUserId: string;
    reportedUserId: string;
    reportedDisplayName?: string;
    reason: string;
    roomId?: string;
    transcript: Array<{ senderId: string; senderName: string; body: string; atUtc?: string }>;
    status: "OPEN" | "RESOLVED";
    resolutionAction?: string | null;
    resolutionReason?: string | null;
    resolvedBy?: string | null;
    resolvedAt?: string | null;
    createdAt: string;
  }>;
  blockedWords: string[];
  voiceClips: Array<{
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
  }>;
  globalVoiceMute: boolean;
}

export interface ServerContextInfo {
  environment: string;
  isLocal: boolean;
  hostLabel: string;
  publicApiBaseUrl: string;
  storageMode: "postgresql" | "memory";
  liveClients: number;
  activeRooms: number;
  queuedPlayers: number;
}

export interface PushProviderStatus {
  fcmConfigured: boolean;
  pushCenterConfigured: boolean;
  mode: "FCM_LIVE" | "PUSH_CENTER" | "TEST_PREVIEW";
  projectId: string | null;
  pushCenterUrl: string | null;
  registeredDevices: {
    total: number;
    android: number;
    ios: number;
  };
}

export interface PushCampaign {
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
  estimatedRecipients: number;
  targetedDevices?: number;
  deliveredCount?: number;
  failedCount?: number;
  sentAt?: string | null;
  errorSummary?: string | null;
  createdBy: string;
  createdAt: string;
}

export interface LiveVersionCheckPayload {
  minSupportedVersionCode: number;
  minSupportedIosBuildNumber: number;
  latestVersionName: string;
  playStoreUrl: string;
  appStoreUrl: string;
  forceUpdate: boolean;
  maintenanceMode: boolean;
  maintenanceMessage?: string;
  lobbyAnnouncementBanner?: string;
  eventCoinMultiplier?: number;
  message?: string;
}

export interface AppControlConfig {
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

export interface TeamMember {
  id: string;
  email: string;
  displayName: string;
  role: AdminRole;
  active: boolean;
  createdAt: string;
  lastLoginAt: string | null;
}

export interface AuditLogRow {
  id: string;
  userId: string | null;
  actorEmail: string;
  actorRole: string;
  action: string;
  entityType: string;
  entityId: string | null;
  reason: string | null;
  metaJson: Record<string, unknown> | null;
  createdAt: string;
}
