import crypto from "node:crypto";
import type Redis from "ioredis";
import { getClubStakeById } from "../lib/clubStakes.js";
import {
  COSMETICS_CATALOG,
  DEFAULT_OWNED_COSMETICS,
  getCosmeticById,
  type CosmeticCategory,
} from "../lib/cosmeticsCatalog.js";

export type ChestRarity = "bronze" | "silver" | "gold" | "emperor";

export interface DailyMissionProgress {
  id: string;
  title: string;
  target: number;
  progress: number;
  rewardCoins: number;
  claimed: boolean;
}

export interface CoinBucketSnapshot {
  accumulatedCoins: number;
  maxCapacityCoins: number;
  fillRatio: number;
  isFull: boolean;
  secondsUntilFull: number;
}

export interface DailySpinResult {
  segmentIndex: number;
  segmentLabel: string;
  coinsAwarded: number;
  keysAwarded: number;
  usedRewardedAd: boolean;
  freeSpinsRemaining: number;
  rewardedSpinsRemaining: number;
  snapshot: PlayerSnapshot;
}

export const LUCKY_WHEEL_SEGMENTS = [
  { index: 0, id: "seg_100", label: "100 COINS", coins: 100, keys: 0, weight: 28 },
  { index: 1, id: "seg_150", label: "150 COINS", coins: 150, keys: 0, weight: 22 },
  { index: 2, id: "seg_250", label: "250 COINS", coins: 250, keys: 0, weight: 18 },
  { index: 3, id: "seg_key1", label: "1 GOLD KEY", coins: 75, keys: 1, weight: 12 },
  { index: 4, id: "seg_400", label: "400 COINS", coins: 400, keys: 0, weight: 9 },
  { index: 5, id: "seg_600", label: "600 COINS", coins: 600, keys: 0, weight: 6 },
  { index: 6, id: "seg_key2", label: "2 GOLD KEYS", coins: 150, keys: 2, weight: 3 },
  { index: 7, id: "seg_jackpot", label: "1,500 JACKPOT", coins: 1500, keys: 1, weight: 2 },
] as const;

export const BUCKET_MAX_COINS = 600;
export const BUCKET_FILL_SEC = 3 * 3600 + 30 * 60; // 3.5 hours
export const MAX_REWARDED_SPINS_PER_DAY = 2;
export const GOLDEN_KEYS_FOR_VAULT = 10;
export const GOLDEN_KEY_VAULT_REWARD = { coins: 1200, xp: 250 } as const;
export const SOCIAL_LINK_BONUS_COINS = 500;

export const REWARDED_BONUS_CATALOG = {
  coin_rescue: { coins: 300, keys: 0, dailyCap: 3 },
  chest_boost: { coins: 250, keys: 1, dailyCap: 3 },
  match_consolation: { coins: 150, keys: 0, dailyCap: 5 },
} as const;

export type RewardedBonusType = keyof typeof REWARDED_BONUS_CATALOG;

export interface RewardedBonusResult {
  bonusType: RewardedBonusType;
  coinsAwarded: number;
  keysAwarded: number;
  dailyRemaining: number;
  replay: boolean;
  verifiedViaSsv: boolean;
  snapshot: PlayerSnapshot;
}

export const DEFAULT_EQUIPPED_COSMETICS = {
  striker: "striker_cobalt_comet",
  board: "board_hinoki_maple",
  puck: "puck_ivory_obsidian",
  trail: "trail_cobalt_spark",
} as const;

export function createDefaultDailyMissions(): DailyMissionProgress[] {
  return [
    { id: "m_pocket_10", title: "Pocket 10 Coins", target: 10, progress: 0, rewardCoins: 150, claimed: false },
    { id: "m_cover_queen", title: "Cover the Red Queen", target: 1, progress: 0, rewardCoins: 250, claimed: false },
    { id: "m_win_2", title: "Win 2 Club Matches", target: 2, progress: 0, rewardCoins: 300, claimed: false },
  ];
}

export function parseDailyMissions(raw: unknown): DailyMissionProgress[] {
  if (!Array.isArray(raw) || raw.length === 0) return createDefaultDailyMissions();
  const valid = raw.filter(
    (m): m is DailyMissionProgress =>
      Boolean(m) &&
      typeof m === "object" &&
      typeof (m as DailyMissionProgress).id === "string" &&
      typeof (m as DailyMissionProgress).target === "number" &&
      typeof (m as DailyMissionProgress).rewardCoins === "number"
  );
  if (valid.length === 0) return createDefaultDailyMissions();
  return valid.map((m) => ({
    id: m.id,
    title: String(m.title ?? m.id),
    target: Math.max(1, Math.floor(m.target)),
    progress: Math.max(0, Math.floor(m.progress ?? 0)),
    rewardCoins: Math.max(0, Math.floor(m.rewardCoins)),
    claimed: Boolean(m.claimed),
  }));
}

export function applyMatchMissionProgress(
  missions: DailyMissionProgress[],
  pocketsCount: number,
  queenCovered: boolean,
  won: boolean
): DailyMissionProgress[] {
  return missions.map((m) => {
    let next = m.progress;
    if (m.id === "m_pocket_10" && pocketsCount > 0) {
      next = Math.min(m.target, next + pocketsCount);
    } else if (m.id === "m_cover_queen" && queenCovered) {
      next = Math.min(m.target, next + 1);
    } else if (m.id === "m_win_2" && won) {
      next = Math.min(m.target, next + 1);
    }
    return { ...m, progress: next };
  });
}

export function sanitizeEquippedAgainstTrials(
  equipped: {
    equippedStrikerId: string;
    equippedBoardId: string;
    equippedPuckId: string;
    equippedTrailId: string;
  },
  ownedCosmetics: string[],
  rawTrials: Record<string, string>,
  nowMs: number = Date.now()
): {
  changed: boolean;
  equippedStrikerId: string;
  equippedBoardId: string;
  equippedPuckId: string;
  equippedTrailId: string;
  activeTrials: Record<string, string>;
} {
  const activeTrials: Record<string, string> = {};
  for (const [id, exp] of Object.entries(rawTrials)) {
    if (Date.parse(exp) > nowMs) activeTrials[id] = exp;
  }
  const owned = new Set(ownedCosmetics);
  const canWear = (id: string) => owned.has(id) || Boolean(activeTrials[id]);

  const equippedStrikerId = canWear(equipped.equippedStrikerId)
    ? equipped.equippedStrikerId
    : DEFAULT_EQUIPPED_COSMETICS.striker;
  const equippedBoardId = canWear(equipped.equippedBoardId)
    ? equipped.equippedBoardId
    : DEFAULT_EQUIPPED_COSMETICS.board;
  const equippedPuckId = canWear(equipped.equippedPuckId)
    ? equipped.equippedPuckId
    : DEFAULT_EQUIPPED_COSMETICS.puck;
  const equippedTrailId = canWear(equipped.equippedTrailId)
    ? equipped.equippedTrailId
    : DEFAULT_EQUIPPED_COSMETICS.trail;

  const changed =
    equippedStrikerId !== equipped.equippedStrikerId ||
    equippedBoardId !== equipped.equippedBoardId ||
    equippedPuckId !== equipped.equippedPuckId ||
    equippedTrailId !== equipped.equippedTrailId;

  return {
    changed,
    equippedStrikerId,
    equippedBoardId,
    equippedPuckId,
    equippedTrailId,
    activeTrials,
  };
}

export interface CosmeticRuntimeOverride {
  coinCost?: number;
  requiredLevel?: number;
  enabled?: boolean;
  allow24hTrial?: boolean;
}

export interface ClubRuntimeOverride {
  id?: string;
  name?: string;
  entryCoins?: number;
  prizeCoins?: number;
  unlockLevel?: number;
  mode?: "classic_queen" | "disc_pool" | "freestyle";
  turnTimerSec?: number;
  botDifficulty?: "casual" | "club" | "pro" | "master";
  enabled?: boolean;
}

export interface XpRulesRuntimeOverride {
  online1v1Win?: number;
  online2v2Win?: number;
  onlineLoss?: number;
  xpPerLevel?: number;
}

export interface ChestRuntimeOverride {
  slots?: number;
  winsPerGoldenKey?: number;
  vaultKeyCost?: number;
  vaultRewardCoins?: number;
  vaultRewardXp?: number;
  rarities?: Partial<Record<ChestRarity, { unlockMinutes: number; coins: number; xp: number }>>;
}

export interface LuckyWheelSliceRuntime {
  index: number;
  id: string;
  label: string;
  rewardType?: "coins" | "golden_keys" | "freezes" | "trial_cosmetic";
  coins: number;
  keys: number;
  weight: number;
}

export interface LuckyWheelRuntimeOverride {
  freeSpinsPerDay?: number;
  maxRewardedSpinsPerDay?: number;
  slices?: readonly LuckyWheelSliceRuntime[];
}

export interface CoinBucketRuntimeOverride {
  refillMinutes?: number;
  baseCoins?: number;
  levelBonusPerLevel?: number;
  rewardedMultiplier?: number;
}

export interface DailyStreakRuntimeOverride {
  days?: ReadonlyArray<{ day: number; coins: number; freezes: number }>;
  allow2xRewarded?: boolean;
}

export interface DailyQuestRuntimeOverride {
  id: string;
  title: string;
  target: number;
  rewardCoins: number;
  enabled: boolean;
}

export function computeCoinBucketSnapshot(
  startedAt: Date,
  nowUtc: Date = new Date(),
  override?: CoinBucketRuntimeOverride,
  playerLevel: number = 1
): CoinBucketSnapshot {
  const fillSec = Math.max(60, Math.round((override?.refillMinutes ?? 210) * 60));
  const maxCapacityCoins = Math.max(
    1,
    Math.round((override?.baseCoins ?? BUCKET_MAX_COINS) + Math.max(0, playerLevel - 1) * (override?.levelBonusPerLevel ?? 0))
  );
  const elapsedSec = Math.max(0, (nowUtc.getTime() - startedAt.getTime()) / 1000);
  const fillRatio = Math.min(1, Math.max(0, elapsedSec / fillSec));
  const accumulatedCoins = Math.floor(fillRatio * maxCapacityCoins);
  const secondsUntilFull = Math.max(0, Math.ceil(fillSec - elapsedSec));
  return {
    accumulatedCoins,
    maxCapacityCoins,
    fillRatio,
    isFull: fillRatio >= 0.999,
    secondsUntilFull,
  };
}

export function pickWeightedSpinSegment(
  slices: readonly LuckyWheelSliceRuntime[] = LUCKY_WHEEL_SEGMENTS
): LuckyWheelSliceRuntime {
  const active = slices.filter((s) => Number(s.weight) > 0);
  const pool = active.length > 0 ? active : LUCKY_WHEEL_SEGMENTS;
  const totalWeight = pool.reduce((sum, s) => sum + Math.max(0, Math.floor(s.weight)), 0);
  const roll = crypto.randomInt(0, Math.max(1, totalWeight));
  let acc = 0;
  for (const seg of pool) {
    acc += Math.max(0, Math.floor(seg.weight));
    if (roll < acc) return seg;
  }
  return pool[0];
}

export function computeEloDelta(
  playerElo: number,
  oppElo: number,
  won: boolean,
  suppressed: boolean
): number {
  if (suppressed) return 0;
  const expected = 1 / (1 + Math.pow(10, (oppElo - playerElo) / 400));
  const rawDelta = Math.round(32 * ((won ? 1 : 0) - expected));
  return won ? Math.max(8, rawDelta) : Math.min(-6, rawDelta);
}

export interface WinChestRecord {
  id: string;
  slotIndex: number;
  rarity: ChestRarity;
  unlocksAt: string;
  openedAt: string | null;
}

export interface TrickShotRecord {
  levelId: number;
  stars: number;
  bestShots: number;
}

export interface PlayerSnapshot {
  userId: string;
  role: string;
  status: "ACTIVE" | "SUSPENDED" | "DELETED";
  provider: string;
  emailMasked?: string;
  displayName: string;
  countryCode: string;
  avatarUrl?: string;
  avatarProvider?: string;
  playerLevel: number;
  playerXp: number;
  eloRating: number;
  winStreak: number;
  bestWinStreak: number;
  totalMatches: number;
  totalWins: number;
  queensCovered: number;
  coins: number;
  freezes: number;
  equippedStrikerId: string;
  equippedBoardId: string;
  equippedPuckId: string;
  equippedTrailId: string;
  ownedCosmetics: string[];
  activeTrials: Record<string, string>; // cosmeticId -> expiresAt ISO
  winChests: WinChestRecord[];
  trickShotProgress: TrickShotRecord[];
  dailyStreakDay: number;
  lastDailyClaimUtc: string | null;
  goldenKeys: number;
  socialLinkBonusClaimed: boolean;
  linkedProviders: string[];
  dailyMissions: DailyMissionProgress[];
  freeSpinsRemainingToday: number;
  rewardedSpinsRemainingToday: number;
  coinBucket: CoinBucketSnapshot;
}

export interface LeaderboardEntry {
  rank: number;
  userId: string;
  displayName: string;
  countryCode: string;
  eloRating: number;
  playerLevel: number;
  winStreak: number;
  totalWins: number;
  equippedStrikerId: string;
}

export interface MatchSettlementInput {
  matchId: string;
  mode: "disc_pool" | "classic_queen" | "freestyle";
  format: "1v1" | "2v2" | "3p";
  roomCode?: string;
  matchSeed: string;
  winnerTeam: number;
  finalStateHash: string;
  totalShots: number;
  antiFarmSuppressed: boolean;
  clubId?: string;
  prizeCoins?: number;
  isRanked?: boolean;
  xpRules?: XpRulesRuntimeOverride;
  chestConfig?: ChestRuntimeOverride;
  participants: Array<{
    userId: string;
    isBot: boolean;
    seat: number;
    team: number;
    finalScore: number;
    pocketsCount: number;
    queenCovered: boolean;
  }>;
}

export interface MatchSettlementResult {
  perUser: Record<
    string,
    {
      eloBefore: number;
      eloDelta: number;
      eloAfter: number;
      coinsAwarded: number;
      xpAwarded: number;
      chestDropped: WinChestRecord | null;
      winStreak: number;
    }
  >;
}

export interface RefreshTokenRecord {
  tokenHash: string;
  userId: string;
  familyId: string;
  expiresAt: Date;
  usedAt: Date | null;
  revokedAt: Date | null;
}

export interface ICarromStore {
  isHealthy(): Promise<boolean>;
  close(): Promise<void>;

  createOrLoadGuest(
    deviceKey: string,
    displayName?: string,
    countryCode?: string
  ): Promise<PlayerSnapshot>;
  getPlayer(userId: string): Promise<PlayerSnapshot | null>;
  isUserActive(userId: string): Promise<boolean>;

  saveRefreshToken(rec: {
    userId: string;
    familyId: string;
    tokenHash: string;
    deviceInfo?: string;
    expiresAt: Date;
  }): Promise<void>;
  rotateRefreshToken(
    oldTokenHash: string,
    newTokenHash: string,
    newExpiresAt: Date
  ): Promise<{ userId: string; familyId: string } | null>;
  revokeAllRefreshTokens(userId: string): Promise<void>;

  linkOAuthIdentity(
    userId: string,
    provider: "google" | "apple" | "facebook" | "snapchat",
    providerSubject: string,
    emailMasked?: string,
    displayName?: string,
    avatarUrl?: string,
    avatarProvider?: string
  ): Promise<PlayerSnapshot>;

  signInWithOAuthIdentity(
    provider: "google" | "apple" | "facebook" | "snapchat",
    providerSubject: string,
    emailMasked?: string,
    displayName?: string,
    avatarUrl?: string,
    avatarProvider?: string,
    countryCode?: string
  ): Promise<PlayerSnapshot>;

  unlockCosmetic(
    userId: string,
    cosmeticId: string,
    override?: CosmeticRuntimeOverride
  ): Promise<PlayerSnapshot>;
  equipCosmetic(userId: string, cosmeticId: string): Promise<PlayerSnapshot>;
  activateCosmeticTrial(
    userId: string,
    cosmeticId: string,
    override?: CosmeticRuntimeOverride
  ): Promise<PlayerSnapshot>;

  claimDailyReward(
    userId: string,
    doubled: boolean,
    nowUtc?: Date,
    override?: DailyStreakRuntimeOverride
  ): Promise<{
    snapshot: PlayerSnapshot;
    coinsAwarded: number;
    freezesAwarded: number;
    streakDay: number;
    freezeShieldUsed: boolean;
  }>;

  claimChest(
    userId: string,
    chestId: string,
    instantViaRewardedAd: boolean,
    idempotencyKey?: string,
    override?: ChestRuntimeOverride
  ): Promise<{
    snapshot: PlayerSnapshot;
    coinsAwarded: number;
    xpAwarded: number;
    rarity: ChestRarity;
  }>;

  recordTrickShotCompletion(
    userId: string,
    levelId: number,
    stars: number,
    shotsUsed: number,
    coinReward: number
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number }>;

  settleMatch(input: MatchSettlementInput): Promise<MatchSettlementResult>;

  getLeaderboard(params: {
    countryCode?: string;
    limit: number;
    offset: number;
  }): Promise<{ entries: LeaderboardEntry[]; total: number }>;

  exportUserData(userId: string): Promise<Record<string, unknown> | null>;
  eraseUserAccount(userId: string): Promise<boolean>;

  // Hardened Server-Authoritative Stakes, Retention & AdMob SSV Methods
  debitMatchEntry(
    userId: string,
    clubId: string,
    matchRef: string,
    clubOverride?: ClubRuntimeOverride
  ): Promise<
    | { ok: true; entryCoins: number; snapshot: PlayerSnapshot }
    | { ok: false; code: string; message: string }
  >;
  refundMatchEntry(userId: string, entryCoins: number, matchRef: string): Promise<void>;
  debitTableGift(userId: string, giftId: string, coinCost: number, txRef: string): Promise<boolean>;

  spinLuckyWheel(
    userId: string,
    usedRewardedAd: boolean,
    nowUtc?: Date,
    override?: LuckyWheelRuntimeOverride
  ): Promise<DailySpinResult>;
  claimCoinBucket(
    userId: string,
    doubled: boolean,
    nowUtc?: Date,
    override?: CoinBucketRuntimeOverride
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number; doubled: boolean }>;
  openGoldenKeyVault(
    userId: string,
    override?: ChestRuntimeOverride
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number; xpAwarded: number }>;
  claimDailyMission(
    userId: string,
    missionId: string,
    nowUtc?: Date,
    questOverrides?: readonly DailyQuestRuntimeOverride[]
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number; missionId: string }>;
  doubleMatchReward(
    userId: string,
    matchId: string,
    nowUtc?: Date
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number }>;
  recordAdMobSsvGrant(grant: {
    transactionId: string;
    userId: string;
    adUnit: string;
    rewardType: string;
    rewardAmount: number;
  }): Promise<boolean>;
  consumeAdMobRewardOrCap(
    userId: string,
    rewardType: string,
    enforceSsv: boolean,
    dailyCap: number,
    nowUtc?: Date
  ): Promise<{ ok: true; verifiedViaSsv: boolean } | { ok: false; code: string; message: string }>;
  claimRewardedBonus(
    userId: string,
    bonusType: RewardedBonusType,
    idempotencyKey: string,
    enforceSsv: boolean,
    nowUtc?: Date
  ): Promise<RewardedBonusResult>;
  getRedisClient?(): Redis | null;
}

const CHEST_DURATION_MS: Record<ChestRarity, number> = {
  bronze: 15 * 60 * 1000,
  silver: 60 * 60 * 1000,
  gold: 3 * 60 * 60 * 1000,
  emperor: 6 * 60 * 60 * 1000,
};

const CHEST_REWARDS: Record<ChestRarity, { coins: number; xp: number }> = {
  bronze: { coins: 120, xp: 40 },
  silver: { coins: 260, xp: 85 },
  gold: { coins: 520, xp: 160 },
  emperor: { coins: 1100, xp: 320 },
};

export function xpToLevel(xp: number, xpPerLevel: number = 250): number {
  const step = Math.max(50, Math.round(xpPerLevel || 250));
  return Math.max(1, 1 + Math.floor(Math.max(0, xp) / step));
}

export function formatUtcDate(date: Date): string {
  return date.toISOString().slice(0, 10);
}

export function daysBetweenUtcDates(earlierYmd: string, laterYmd: string): number {
  const a = Date.parse(`${earlierYmd}T00:00:00Z`);
  const b = Date.parse(`${laterYmd}T00:00:00Z`);
  return Math.round((b - a) / (24 * 60 * 60 * 1000));
}

export function pickChestRarity(totalWins: number): ChestRarity {
  if (totalWins > 0 && totalWins % 10 === 0) return "emperor";
  if (totalWins > 0 && totalWins % 5 === 0) return "gold";
  if (totalWins > 0 && totalWins % 2 === 0) return "silver";
  return "bronze";
}

export class InMemoryCarromStore implements ICarromStore {
  private users = new Map<string, PlayerSnapshot>();
  private userCreatedAt = new Map<string, string>();
  private userUpdatedAt = new Map<string, string>();
  private identityToUser = new Map<string, string>(); // `${provider}:${subject}` -> userId
  private linkedProvidersByUser = new Map<string, Set<string>>();
  private bucketStartedAtByUser = new Map<string, Date>();
  private spinsByUserDay = new Map<string, { freeUsed: number; rewardedUsed: number }>();
  private spinRecords: Array<{
    id: string;
    userId: string;
    utcDate: string;
    segmentIndex: number;
    usedRewardedAd: boolean;
    coinsAwarded: number;
    keysAwarded: number;
    createdAt: string;
  }> = [];
  private dailyClaimRecords: Array<{
    userId: string;
    utcDate: string;
    streakDay: number;
    doubled: boolean;
    claimedAt: string;
  }> = [];
  private adminAuditLogs: Array<{
    id: string;
    userId: string | null;
    action: string;
    entityType: string;
    entityId: string | null;
    metaJson: Record<string, unknown> | null;
    ipHash: string | null;
    createdAt: string;
  }> = [];
  private remoteConfigJson: Record<string, unknown> | null = null;
  private missionsByUser = new Map<string, { utcDate: string; missions: DailyMissionProgress[] }>();
  private rewardedCapsByUserDay = new Map<string, Record<string, number>>();
  private ssvGrants = new Map<
    string,
    {
      transactionId: string;
      userId: string;
      adUnit: string;
      rewardType: string;
      rewardAmount: number;
      verifiedAt: string;
      consumedAt: string | null;
    }
  >();
  private matchWinPayouts = new Map<string, number>(); // `${matchId}:${userId}` -> coins
  private ledgerKeys = new Set<string>(); // `${userId}:${idempotencyKey}`
  private ledgerLog: Array<{
    userId: string;
    currency: string;
    deltaAmount: number;
    reason: string;
    idempotencyKey: string;
    createdAt: string;
  }> = [];
  private refreshTokens = new Map<string, RefreshTokenRecord>();
  private matches: Array<
    MatchSettlementInput & {
      settledAt: string;
      perUserSettlement?: MatchSettlementResult["perUser"];
    }
  > = [];

  async isHealthy(): Promise<boolean> {
    return true;
  }

  async close(): Promise<void> {}

  getRedisClient(): Redis | null {
    return null;
  }

  getInMemoryAdminHandle() {
    return {
      users: this.users,
      userCreatedAt: this.userCreatedAt,
      userUpdatedAt: this.userUpdatedAt,
      linkedProvidersByUser: this.linkedProvidersByUser,
      bucketStartedAtByUser: this.bucketStartedAtByUser,
      spinRecords: this.spinRecords,
      ssvGrants: this.ssvGrants,
      ledgerLog: this.ledgerLog,
      ledgerKeys: this.ledgerKeys,
      matches: this.matches,
      refreshTokens: this.refreshTokens,
      auditLogs: this.adminAuditLogs,
      dailyClaimRecords: this.dailyClaimRecords,
      getRemoteConfigJson: () => this.remoteConfigJson,
      setRemoteConfigJson: (cfg: Record<string, unknown>) => {
        this.remoteConfigJson = cfg;
      },
      clonePlayer: (p: PlayerSnapshot) => this.clone(p),
      addLedgerEntry: (
        user: PlayerSnapshot,
        currency: "coins" | "freezes",
        deltaAmount: number,
        reason: string,
        idempotencyKey: string
      ) => this.addLedger(user, currency, deltaAmount, reason, idempotencyKey),
    };
  }

  private getOrInitMissions(userId: string, nowUtc: Date = new Date()): DailyMissionProgress[] {
    const today = formatUtcDate(nowUtc);
    const cur = this.missionsByUser.get(userId);
    if (cur && cur.utcDate === today) return cur.missions;
    const fresh = createDefaultDailyMissions();
    this.missionsByUser.set(userId, { utcDate: today, missions: fresh });
    return fresh;
  }

  private getSpinCounters(userId: string, nowUtc: Date = new Date()) {
    const key = `${userId}:${formatUtcDate(nowUtc)}`;
    let rec = this.spinsByUserDay.get(key);
    if (!rec) {
      rec = { freeUsed: 0, rewardedUsed: 0 };
      this.spinsByUserDay.set(key, rec);
    }
    return rec;
  }

  private clone(p: PlayerSnapshot, nowUtc: Date = new Date()): PlayerSnapshot {
    const sanitized = sanitizeEquippedAgainstTrials(
      {
        equippedStrikerId: p.equippedStrikerId,
        equippedBoardId: p.equippedBoardId,
        equippedPuckId: p.equippedPuckId,
        equippedTrailId: p.equippedTrailId,
      },
      p.ownedCosmetics,
      p.activeTrials,
      nowUtc.getTime()
    );
    p.equippedStrikerId = sanitized.equippedStrikerId;
    p.equippedBoardId = sanitized.equippedBoardId;
    p.equippedPuckId = sanitized.equippedPuckId;
    p.equippedTrailId = sanitized.equippedTrailId;
    p.activeTrials = sanitized.activeTrials;

    const spinRec = this.getSpinCounters(p.userId, nowUtc);
    const bucketStarted = this.bucketStartedAtByUser.get(p.userId) ?? nowUtc;
    const missions = this.getOrInitMissions(p.userId, nowUtc);
    const linked = [...(this.linkedProvidersByUser.get(p.userId) ?? [])];

    return {
      ...p,
      ownedCosmetics: [...p.ownedCosmetics],
      activeTrials: { ...sanitized.activeTrials },
      winChests: p.winChests.map((c) => ({ ...c })),
      trickShotProgress: p.trickShotProgress.map((t) => ({ ...t })),
      linkedProviders: linked,
      dailyMissions: missions.map((m) => ({ ...m })),
      freeSpinsRemainingToday: Math.max(0, 1 - spinRec.freeUsed),
      rewardedSpinsRemainingToday: Math.max(0, MAX_REWARDED_SPINS_PER_DAY - spinRec.rewardedUsed),
      coinBucket: computeCoinBucketSnapshot(bucketStarted, nowUtc),
    };
  }

  private addLedger(
    user: PlayerSnapshot,
    currency: "coins" | "freezes",
    deltaAmount: number,
    reason: string,
    idempotencyKey: string
  ): boolean {
    const composite = `${user.userId}:${idempotencyKey}`;
    if (this.ledgerKeys.has(composite)) return false;
    this.ledgerKeys.add(composite);
    if (currency === "coins") user.coins = Math.max(0, user.coins + deltaAmount);
    else user.freezes = Math.max(0, user.freezes + deltaAmount);
    this.ledgerLog.push({
      userId: user.userId,
      currency,
      deltaAmount,
      reason,
      idempotencyKey,
      createdAt: new Date().toISOString(),
    });
    return true;
  }

  async createOrLoadGuest(
    deviceKey: string,
    displayName?: string,
    countryCode?: string
  ): Promise<PlayerSnapshot> {
    const key = `guest:${deviceKey}`;
    const existingId = this.identityToUser.get(key);
    if (existingId) {
      const existing = this.users.get(existingId);
      if (existing) {
        if (existing.status === "SUSPENDED") {
          throw Object.assign(new Error("Account is suspended."), {
            statusCode: 403,
            code: "ACCOUNT_SUSPENDED",
          });
        }
        if (existing.status === "ACTIVE") {
          const linked = this.linkedProvidersByUser.get(existing.userId);
          if (linked && linked.size > 0) {
            throw Object.assign(
              new Error("This account is protected by social login. Please sign in with your linked provider."),
              { statusCode: 403, code: "ACCOUNT_REQUIRES_OAUTH" }
            );
          }
          return this.clone(existing);
        }
      }
    }

    const userId = crypto.randomUUID();
    const safeName = (displayName || `Striker_${userId.slice(0, 4).toUpperCase()}`)
      .trim()
      .slice(0, 32);
    const safeCountry = (countryCode || "US").toUpperCase().slice(0, 2);
    const now = new Date();

    const welcomeChest: WinChestRecord = {
      id: `welcome_${userId.slice(0, 8)}`,
      slotIndex: 0,
      rarity: "bronze",
      unlocksAt: new Date(now.getTime() - 1000).toISOString(),
      openedAt: null,
    };

    this.bucketStartedAtByUser.set(userId, now);
    this.linkedProvidersByUser.set(userId, new Set());
    const initialMissions = createDefaultDailyMissions();
    this.missionsByUser.set(userId, { utcDate: formatUtcDate(now), missions: initialMissions });

    const profile: PlayerSnapshot = {
      userId,
      role: "PLAYER",
      status: "ACTIVE",
      provider: "guest",
      displayName: safeName,
      countryCode: safeCountry,
      playerLevel: 1,
      playerXp: 0,
      eloRating: 1200,
      winStreak: 0,
      bestWinStreak: 0,
      totalMatches: 0,
      totalWins: 0,
      queensCovered: 0,
      coins: 500,
      freezes: 1,
      equippedStrikerId: DEFAULT_EQUIPPED_COSMETICS.striker,
      equippedBoardId: DEFAULT_EQUIPPED_COSMETICS.board,
      equippedPuckId: DEFAULT_EQUIPPED_COSMETICS.puck,
      equippedTrailId: DEFAULT_EQUIPPED_COSMETICS.trail,
      ownedCosmetics: [...DEFAULT_OWNED_COSMETICS],
      activeTrials: {},
      winChests: [welcomeChest],
      trickShotProgress: [],
      dailyStreakDay: 0,
      lastDailyClaimUtc: null,
      goldenKeys: 0,
      socialLinkBonusClaimed: false,
      linkedProviders: [],
      dailyMissions: initialMissions,
      freeSpinsRemainingToday: 1,
      rewardedSpinsRemainingToday: MAX_REWARDED_SPINS_PER_DAY,
      coinBucket: computeCoinBucketSnapshot(now, now),
    };

    this.users.set(userId, profile);
    this.userCreatedAt.set(userId, now.toISOString());
    this.userUpdatedAt.set(userId, now.toISOString());
    this.identityToUser.set(key, userId);
    this.ledgerLog.push({
      userId,
      currency: "coins",
      deltaAmount: 500,
      reason: "starter_grant",
      idempotencyKey: `starter_coins_${userId}`,
      createdAt: now.toISOString(),
    });
    return this.clone(profile, now);
  }

  async getPlayer(userId: string): Promise<PlayerSnapshot | null> {
    const u = this.users.get(userId);
    if (!u || u.status !== "ACTIVE") return null;
    return this.clone(u);
  }

  async isUserActive(userId: string): Promise<boolean> {
    const u = this.users.get(userId);
    return Boolean(u && u.status === "ACTIVE");
  }

  async saveRefreshToken(rec: {
    userId: string;
    familyId: string;
    tokenHash: string;
    deviceInfo?: string;
    expiresAt: Date;
  }): Promise<void> {
    this.refreshTokens.set(rec.tokenHash, {
      tokenHash: rec.tokenHash,
      userId: rec.userId,
      familyId: rec.familyId,
      expiresAt: rec.expiresAt,
      usedAt: null,
      revokedAt: null,
    });
  }

  async rotateRefreshToken(
    oldTokenHash: string,
    newTokenHash: string,
    newExpiresAt: Date
  ): Promise<{ userId: string; familyId: string } | null> {
    const existing = this.refreshTokens.get(oldTokenHash);
    if (!existing) return null;
    const now = new Date();

    if (existing.usedAt || existing.revokedAt) {
      for (const rec of this.refreshTokens.values()) {
        if (rec.familyId === existing.familyId) rec.revokedAt = now;
      }
      return null;
    }

    if (existing.expiresAt <= now) return null;
    if (!(await this.isUserActive(existing.userId))) return null;

    existing.usedAt = now;
    this.refreshTokens.set(newTokenHash, {
      tokenHash: newTokenHash,
      userId: existing.userId,
      familyId: existing.familyId,
      expiresAt: newExpiresAt,
      usedAt: null,
      revokedAt: null,
    });

    return { userId: existing.userId, familyId: existing.familyId };
  }

  async revokeAllRefreshTokens(userId: string): Promise<void> {
    const now = new Date();
    for (const rec of this.refreshTokens.values()) {
      if (rec.userId === userId && !rec.revokedAt) rec.revokedAt = now;
    }
  }

  async linkOAuthIdentity(
    userId: string,
    provider: "google" | "apple" | "facebook" | "snapchat",
    providerSubject: string,
    emailMasked?: string,
    displayName?: string,
    avatarUrl?: string,
    avatarProvider?: string
  ): Promise<PlayerSnapshot> {
    const current = this.users.get(userId);
    if (!current || current.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }

    const oauthKey = `${provider}:${providerSubject}`;
    const existingOwner = this.identityToUser.get(oauthKey);
    if (existingOwner && existingOwner !== userId) {
      const target = this.users.get(existingOwner);
      if (target && target.status === "SUSPENDED") {
        throw Object.assign(new Error("Account is suspended."), {
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
        });
      }
      if (target && target.status === "ACTIVE") {
        if (avatarUrl) target.avatarUrl = avatarUrl;
        if (avatarProvider) target.avatarProvider = avatarProvider;
        return this.clone(target);
      }
    }

    this.identityToUser.set(oauthKey, userId);
    const providers = this.linkedProvidersByUser.get(userId) ?? new Set<string>();
    providers.add(provider);
    this.linkedProvidersByUser.set(userId, providers);

    current.provider = provider;
    if (emailMasked) current.emailMasked = emailMasked;
    if (avatarUrl) current.avatarUrl = avatarUrl;
    if (avatarProvider) current.avatarProvider = avatarProvider;
    if (displayName && current.displayName.startsWith("Striker_")) {
      current.displayName = displayName.slice(0, 32);
    }

    if (!current.socialLinkBonusClaimed) {
      if (
        this.addLedger(
          current,
          "coins",
          SOCIAL_LINK_BONUS_COINS,
          "social_link_bonus",
          "social_link_bonus"
        )
      ) {
        current.socialLinkBonusClaimed = true;
      }
    }

    return this.clone(current);
  }

  async signInWithOAuthIdentity(
    provider: "google" | "apple" | "facebook" | "snapchat",
    providerSubject: string,
    emailMasked?: string,
    displayName?: string,
    avatarUrl?: string,
    avatarProvider?: string,
    countryCode?: string
  ): Promise<PlayerSnapshot> {
    const oauthKey = `${provider}:${providerSubject}`;
    const existingOwner = this.identityToUser.get(oauthKey);
    if (existingOwner) {
      const target = this.users.get(existingOwner);
      if (target) {
        if (target.status === "SUSPENDED") {
          throw Object.assign(new Error("Account is suspended."), {
            statusCode: 403,
            code: "ACCOUNT_SUSPENDED",
          });
        }
        if (target.status === "ACTIVE") {
          if (emailMasked) target.emailMasked = emailMasked;
          if (avatarUrl) target.avatarUrl = avatarUrl;
          if (avatarProvider) target.avatarProvider = avatarProvider;
          const providers = this.linkedProvidersByUser.get(target.userId) ?? new Set<string>();
          providers.add(provider);
          this.linkedProvidersByUser.set(target.userId, providers);
          return this.clone(target);
        }
      }
    }

    const userId = crypto.randomUUID();
    const safeName = (displayName || `Striker_${userId.slice(0, 4).toUpperCase()}`)
      .trim()
      .slice(0, 32);
    const safeCountry = (countryCode || "US").toUpperCase().slice(0, 2);
    const now = new Date();

    const welcomeChest: WinChestRecord = {
      id: `welcome_${userId.slice(0, 8)}`,
      slotIndex: 0,
      rarity: "bronze",
      unlocksAt: new Date(now.getTime() - 1000).toISOString(),
      openedAt: null,
    };

    this.bucketStartedAtByUser.set(userId, now);
    this.linkedProvidersByUser.set(userId, new Set([provider]));
    const initialMissions = createDefaultDailyMissions();
    this.missionsByUser.set(userId, { utcDate: formatUtcDate(now), missions: initialMissions });

    const profile: PlayerSnapshot = {
      userId,
      role: "PLAYER",
      status: "ACTIVE",
      provider,
      emailMasked,
      displayName: safeName,
      countryCode: safeCountry,
      avatarUrl,
      avatarProvider: avatarProvider ?? provider,
      playerLevel: 1,
      playerXp: 0,
      eloRating: 1200,
      winStreak: 0,
      bestWinStreak: 0,
      totalMatches: 0,
      totalWins: 0,
      queensCovered: 0,
      coins: 500 + SOCIAL_LINK_BONUS_COINS,
      freezes: 1,
      equippedStrikerId: DEFAULT_EQUIPPED_COSMETICS.striker,
      equippedBoardId: DEFAULT_EQUIPPED_COSMETICS.board,
      equippedPuckId: DEFAULT_EQUIPPED_COSMETICS.puck,
      equippedTrailId: DEFAULT_EQUIPPED_COSMETICS.trail,
      ownedCosmetics: [...DEFAULT_OWNED_COSMETICS],
      activeTrials: {},
      winChests: [welcomeChest],
      trickShotProgress: [],
      dailyStreakDay: 0,
      lastDailyClaimUtc: null,
      goldenKeys: 0,
      socialLinkBonusClaimed: true,
      linkedProviders: [provider],
      dailyMissions: initialMissions,
      freeSpinsRemainingToday: 1,
      rewardedSpinsRemainingToday: MAX_REWARDED_SPINS_PER_DAY,
      coinBucket: computeCoinBucketSnapshot(now, now),
    };

    this.users.set(userId, profile);
    this.identityToUser.set(oauthKey, userId);
    this.ledgerKeys.add(`${userId}:starter_coins_${userId}`);
    this.ledgerKeys.add(`${userId}:social_link_bonus`);
    this.ledgerLog.push(
      {
        userId,
        currency: "coins",
        deltaAmount: 500,
        reason: "starter_grant",
        idempotencyKey: `starter_coins_${userId}`,
        createdAt: now.toISOString(),
      },
      {
        userId,
        currency: "coins",
        deltaAmount: SOCIAL_LINK_BONUS_COINS,
        reason: "social_link_bonus",
        idempotencyKey: "social_link_bonus",
        createdAt: now.toISOString(),
      }
    );
    return this.clone(profile, now);
  }

  async unlockCosmetic(
    userId: string,
    cosmeticId: string,
    override?: CosmeticRuntimeOverride
  ): Promise<PlayerSnapshot> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const item = getCosmeticById(cosmeticId);
    if (!item) {
      throw Object.assign(new Error("Cosmetic item not found."), { statusCode: 404 });
    }
    if (user.ownedCosmetics.includes(item.id)) {
      return this.clone(user);
    }
    if (override && override.enabled === false) {
      throw Object.assign(new Error("This item is currently unavailable in the Armory."), {
        statusCode: 403,
        code: "ITEM_DISABLED",
      });
    }
    const requiredLevel = override?.requiredLevel ?? item.requiredLevel;
    const coinCost = override?.coinCost ?? item.coinCost;
    if (user.playerLevel < requiredLevel) {
      throw Object.assign(
        new Error(`Requires Player Level ${requiredLevel} (current: ${user.playerLevel}).`),
        { statusCode: 403 }
      );
    }
    if (user.coins < coinCost) {
      throw Object.assign(
        new Error(`Insufficient coins: requires ${coinCost}, have ${user.coins}.`),
        { statusCode: 400 }
      );
    }

    if (coinCost > 0) {
      this.addLedger(user, "coins", -coinCost, `unlock_${item.id}`, `unlock_${item.id}`);
    }
    user.ownedCosmetics.push(item.id);
    return this.clone(user);
  }

  async equipCosmetic(userId: string, cosmeticId: string): Promise<PlayerSnapshot> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const item = getCosmeticById(cosmeticId);
    if (!item) {
      throw Object.assign(new Error("Cosmetic item not found."), { statusCode: 404 });
    }

    const trialExpiry = user.activeTrials[item.id];
    const hasActiveTrial = Boolean(trialExpiry && Date.parse(trialExpiry) > Date.now());
    if (!user.ownedCosmetics.includes(item.id) && !hasActiveTrial) {
      throw Object.assign(new Error("Cosmetic not unlocked or on active trial."), {
        statusCode: 403,
      });
    }

    const applyEquip = (cat: CosmeticCategory, id: string) => {
      if (cat === "striker") user.equippedStrikerId = id;
      else if (cat === "board") user.equippedBoardId = id;
      else if (cat === "puck") user.equippedPuckId = id;
      else user.equippedTrailId = id;
    };
    applyEquip(item.category, item.id);
    return this.clone(user);
  }

  async activateCosmeticTrial(
    userId: string,
    cosmeticId: string,
    override?: CosmeticRuntimeOverride
  ): Promise<PlayerSnapshot> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const item = getCosmeticById(cosmeticId);
    if (!item) {
      throw Object.assign(new Error("Cosmetic item not found."), { statusCode: 404 });
    }
    if (override && override.enabled === false) {
      throw Object.assign(new Error("This item is currently unavailable in the Armory."), {
        statusCode: 403,
        code: "ITEM_DISABLED",
      });
    }
    if (override && override.allow24hTrial === false) {
      throw Object.assign(new Error("24-hour free trial is disabled for this item."), {
        statusCode: 403,
        code: "TRIAL_DISABLED",
      });
    }
    const expiresAt = new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString();
    user.activeTrials[item.id] = expiresAt;
    if (item.category === "striker") user.equippedStrikerId = item.id;
    else if (item.category === "board") user.equippedBoardId = item.id;
    else if (item.category === "puck") user.equippedPuckId = item.id;
    else user.equippedTrailId = item.id;
    return this.clone(user);
  }

  async claimDailyReward(
    userId: string,
    doubled: boolean,
    nowUtc: Date = new Date(),
    override?: DailyStreakRuntimeOverride
  ): Promise<{
    snapshot: PlayerSnapshot;
    coinsAwarded: number;
    freezesAwarded: number;
    streakDay: number;
    freezeShieldUsed: boolean;
  }> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    if (doubled && override && override.allow2xRewarded === false) {
      throw Object.assign(new Error("2X daily streak bonus is currently disabled."), {
        statusCode: 403,
        code: "DAILY_2X_DISABLED",
      });
    }

    const today = formatUtcDate(nowUtc);
    if (user.lastDailyClaimUtc === today) {
      throw Object.assign(new Error("Daily reward already claimed for today (UTC)."), {
        statusCode: 409,
      });
    }

    let freezeShieldUsed = false;
    let nextStreak = 1;
    if (user.lastDailyClaimUtc) {
      const gap = daysBetweenUtcDates(user.lastDailyClaimUtc, today);
      if (gap === 1) {
        nextStreak = (user.dailyStreakDay % 7) + 1;
      } else if (gap === 2 && user.freezes > 0) {
        this.addLedger(user, "freezes", -1, "daily_freeze_shield", `freeze_shield_${today}`);
        freezeShieldUsed = true;
        nextStreak = (user.dailyStreakDay % 7) + 1;
      } else {
        nextStreak = 1;
      }
    }

    const dayCfg = override?.days?.find((d) => d.day === nextStreak);
    const baseCoins = dayCfg ? dayCfg.coins : 100 + nextStreak * 40;
    const coinsAwarded = doubled ? baseCoins * 2 : baseCoins;
    const freezesAwarded = dayCfg ? dayCfg.freezes : nextStreak === 7 ? 1 : 0;

    this.addLedger(user, "coins", coinsAwarded, "daily_reward", `daily_coins_${today}`);
    if (freezesAwarded > 0) {
      this.addLedger(user, "freezes", freezesAwarded, "daily_day7_freeze", `daily_freeze_${today}`);
    }
    user.dailyStreakDay = nextStreak;
    user.lastDailyClaimUtc = today;
    this.dailyClaimRecords.push({
      userId,
      utcDate: today,
      streakDay: nextStreak,
      doubled,
      claimedAt: nowUtc.toISOString(),
    });

    return {
      snapshot: this.clone(user, nowUtc),
      coinsAwarded,
      freezesAwarded,
      streakDay: nextStreak,
      freezeShieldUsed,
    };
  }

  async claimChest(
    userId: string,
    chestId: string,
    instantViaRewardedAd: boolean,
    _idempotencyKey?: string,
    override?: ChestRuntimeOverride
  ): Promise<{
    snapshot: PlayerSnapshot;
    coinsAwarded: number;
    xpAwarded: number;
    rarity: ChestRarity;
  }> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const chest = user.winChests.find((c) => c.id === chestId);
    if (!chest) {
      throw Object.assign(new Error("Win chest not found."), { statusCode: 404 });
    }
    if (chest.openedAt) {
      throw Object.assign(new Error("Win chest already opened."), { statusCode: 409 });
    }
    if (!instantViaRewardedAd && Date.parse(chest.unlocksAt) > Date.now()) {
      throw Object.assign(
        new Error("Chest countdown still active. Wait or watch an opt-in rewarded ad."),
        { statusCode: 409 }
      );
    }

    const reward = override?.rarities?.[chest.rarity] ?? CHEST_REWARDS[chest.rarity];
    // Server-derived deterministic idempotency key (never trust client-supplied key!)
    const key = `chest_claim_${chest.id}`;
    if (!this.addLedger(user, "coins", reward.coins, `chest_${chest.rarity}`, key)) {
      throw Object.assign(new Error("Win chest already opened."), { statusCode: 409 });
    }
    user.playerXp += reward.xp;
    user.playerLevel = xpToLevel(user.playerXp);
    chest.openedAt = new Date().toISOString();
    user.winChests = user.winChests.filter((c) => !c.openedAt);

    return {
      snapshot: this.clone(user),
      coinsAwarded: reward.coins,
      xpAwarded: reward.xp,
      rarity: chest.rarity,
    };
  }

  async recordTrickShotCompletion(
    userId: string,
    levelId: number,
    stars: number,
    shotsUsed: number,
    coinReward: number
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number }> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const existing = user.trickShotProgress.find((p) => p.levelId === levelId);
    let coinsAwarded = 0;

    if (!existing) {
      user.trickShotProgress.push({ levelId, stars, bestShots: shotsUsed });
      if (this.addLedger(user, "coins", coinReward, `saga_lv_${levelId}`, `saga_first_${levelId}`)) {
        coinsAwarded = coinReward;
        user.playerXp += 60;
        user.playerLevel = xpToLevel(user.playerXp);
      }
    } else {
      // Zero coin farming on replays/star step-ups; only record personal best stars & shots
      if (stars > existing.stars) existing.stars = stars;
      if (shotsUsed < existing.bestShots) existing.bestShots = shotsUsed;
    }

    return { snapshot: this.clone(user), coinsAwarded };
  }

  async settleMatch(input: MatchSettlementInput): Promise<MatchSettlementResult> {
    const matchEntry: MatchSettlementInput & {
      settledAt: string;
      perUserSettlement?: MatchSettlementResult["perUser"];
    } = { ...input, settledAt: new Date().toISOString() };
    this.matches.push(matchEntry);
    const perUser: MatchSettlementResult["perUser"] = {};

    const humans = input.participants.filter((p) => !p.isBot);
    const isRanked = input.isRanked !== false && !input.roomCode;

    const now = new Date();
    const club = input.clubId ? getClubStakeById(input.clubId) : null;
    const basePrize =
      typeof input.prizeCoins === "number" && input.prizeCoins > 0
        ? input.prizeCoins
        : club
          ? club.prizeCoins
          : 250;

    for (const part of humans) {
      const user = this.users.get(part.userId);
      if (!user || user.status !== "ACTIVE") continue;

      const opps = input.participants.filter((p) => p.team !== part.team);
      const oppElo =
        opps.length > 0
          ? opps.reduce((acc, p) => acc + (this.users.get(p.userId)?.eloRating ?? 1200), 0) / opps.length
          : 1200;
      const won = part.team === input.winnerTeam;
      const suppressRanked = input.antiFarmSuppressed || !isRanked;
      const eloDelta = computeEloDelta(user.eloRating, oppElo, won, suppressRanked);

      const eloBefore = user.eloRating;
      user.eloRating = Math.max(400, user.eloRating + eloDelta);
      user.totalMatches++;
      if (part.queenCovered) user.queensCovered++;

      let coinsAwarded = 0;
      let xpAwarded = 0;
      let chestDropped: WinChestRecord | null = null;

      if (won) {
        if (isRanked) {
          user.totalWins++;
          user.winStreak++;
          if (user.winStreak > user.bestWinStreak) user.bestWinStreak = user.winStreak;
        }
        if (!suppressRanked) {
          const xpPerLevel = input.xpRules?.xpPerLevel ?? 250;
          const winXp = input.format === "2v2" ? (input.xpRules?.online2v2Win ?? 90) : (input.xpRules?.online1v1Win ?? 90);
          const winsPerKey = Math.max(1, input.chestConfig?.winsPerGoldenKey ?? 1);
          const chestSlots = Math.max(1, Math.min(6, input.chestConfig?.slots ?? 4));
          coinsAwarded = basePrize + (part.queenCovered ? 50 : 0);
          xpAwarded = winXp + (part.queenCovered ? 25 : 0);
          if (
            this.addLedger(
              user,
              "coins",
              coinsAwarded,
              "match_win",
              `match_win_${input.matchId}_${user.userId}`
            )
          ) {
            this.matchWinPayouts.set(`${input.matchId}:${user.userId}`, coinsAwarded);
            if (user.totalWins % winsPerKey === 0) user.goldenKeys += 1;
          }
          user.playerXp += xpAwarded;
          user.playerLevel = xpToLevel(user.playerXp, xpPerLevel);

          const usedSlots = new Set(user.winChests.map((c) => c.slotIndex));
          for (let slot = 0; slot < chestSlots; slot++) {
            if (!usedSlots.has(slot)) {
              const rarity = pickChestRarity(user.totalWins);
              const durationMs = input.chestConfig?.rarities?.[rarity]
                ? Math.max(60_000, input.chestConfig.rarities[rarity]!.unlockMinutes * 60_000)
                : CHEST_DURATION_MS[rarity];
              chestDropped = {
                id: crypto.randomUUID(),
                slotIndex: slot,
                rarity,
                unlocksAt: new Date(now.getTime() + durationMs).toISOString(),
                openedAt: null,
              };
              user.winChests.push(chestDropped);
              break;
            }
          }
        } else if (!input.antiFarmSuppressed) {
          xpAwarded = 30;
          user.playerXp += xpAwarded;
          user.playerLevel = xpToLevel(user.playerXp, input.xpRules?.xpPerLevel ?? 250);
        }
      } else {
        if (isRanked) user.winStreak = 0;
        if (!input.antiFarmSuppressed) {
          xpAwarded = isRanked ? (input.xpRules?.onlineLoss ?? 30) : 10;
          user.playerXp += xpAwarded;
          user.playerLevel = xpToLevel(user.playerXp, input.xpRules?.xpPerLevel ?? 250);
        }
      }

      if (!input.antiFarmSuppressed) {
        const missions = this.getOrInitMissions(user.userId, now);
        const updatedMissions = applyMatchMissionProgress(
          missions,
          part.pocketsCount,
          part.queenCovered,
          won && isRanked
        );
        this.missionsByUser.set(user.userId, { utcDate: formatUtcDate(now), missions: updatedMissions });
      }

      perUser[user.userId] = {
        eloBefore,
        eloDelta,
        eloAfter: user.eloRating,
        coinsAwarded,
        xpAwarded,
        chestDropped,
        winStreak: user.winStreak,
      };
    }

    matchEntry.perUserSettlement = perUser;
    return { perUser };
  }

  async getLeaderboard(params: {
    countryCode?: string;
    limit: number;
    offset: number;
  }): Promise<{ entries: LeaderboardEntry[]; total: number }> {
    const active = [...this.users.values()].filter(
      (u) =>
        u.status === "ACTIVE" &&
        (!params.countryCode || u.countryCode === params.countryCode.toUpperCase())
    );
    active.sort((a, b) => {
      if (b.eloRating !== a.eloRating) return b.eloRating - a.eloRating;
      return a.userId.localeCompare(b.userId);
    });

    const slice = active.slice(params.offset, params.offset + params.limit);
    return {
      total: active.length,
      entries: slice.map((u, i) => ({
        rank: params.offset + i + 1,
        userId: u.userId,
        displayName: u.displayName,
        countryCode: u.countryCode,
        eloRating: u.eloRating,
        playerLevel: u.playerLevel,
        winStreak: u.winStreak,
        totalWins: u.totalWins,
        equippedStrikerId: u.equippedStrikerId,
      })),
    };
  }

  async exportUserData(userId: string): Promise<Record<string, unknown> | null> {
    const u = this.users.get(userId);
    if (!u || u.status !== "ACTIVE") return null;
    return {
      exportedAt: new Date().toISOString(),
      profile: this.clone(u),
      walletLedger: this.ledgerLog.filter((l) => l.userId === userId),
      cosmeticsCatalogCount: COSMETICS_CATALOG.length,
    };
  }

  async eraseUserAccount(userId: string): Promise<boolean> {
    const u = this.users.get(userId);
    if (!u || u.status === "DELETED") return false;
    u.status = "DELETED";
    u.displayName = "Deleted Player";
    u.emailMasked = undefined;
    u.avatarUrl = undefined;
    u.avatarProvider = "default";
    for (const [k, uid] of this.identityToUser.entries()) {
      if (uid === userId) this.identityToUser.delete(k);
    }
    this.linkedProvidersByUser.delete(userId);
    await this.revokeAllRefreshTokens(userId);
    return true;
  }

  async debitMatchEntry(
    userId: string,
    clubId: string,
    matchRef: string,
    clubOverride?: ClubRuntimeOverride
  ): Promise<
    | { ok: true; entryCoins: number; snapshot: PlayerSnapshot }
    | { ok: false; code: string; message: string }
  > {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      return { ok: false, code: "ACCOUNT_NOT_FOUND", message: "Account not found." };
    }
    const baseClub = getClubStakeById(clubId);
    const clubName = clubOverride?.name ?? baseClub.name;
    const unlockLevel = clubOverride?.unlockLevel ?? baseClub.unlockLevel;
    const entryCoins = clubOverride?.entryCoins ?? baseClub.entryCoins;
    if (clubOverride && clubOverride.enabled === false) {
      return {
        ok: false,
        code: "CLUB_DISABLED",
        message: `${clubName} is temporarily closed.`,
      };
    }
    if (user.playerLevel < unlockLevel) {
      return {
        ok: false,
        code: "CLUB_LEVEL_LOCKED",
        message: `${clubName} unlocks at Level ${unlockLevel}.`,
      };
    }
    if (user.coins < entryCoins) {
      return {
        ok: false,
        code: "INSUFFICIENT_COINS",
        message: `Requires ${entryCoins} coins to enter ${clubName}.`,
      };
    }
    if (entryCoins > 0) {
      this.addLedger(user, "coins", -entryCoins, `club_entry_${baseClub.id}`, `entry_${matchRef}_${userId}`);
    }
    return { ok: true, entryCoins, snapshot: this.clone(user) };
  }

  async refundMatchEntry(userId: string, entryCoins: number, matchRef: string): Promise<void> {
    if (entryCoins <= 0) return;
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") return;
    this.addLedger(user, "coins", entryCoins, "club_entry_refund", `refund_${matchRef}_${userId}`);
  }

  async debitTableGift(
    userId: string,
    giftId: string,
    coinCost: number,
    txRef: string
  ): Promise<boolean> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") return false;
    if (coinCost <= 0) return true;
    if (user.coins < coinCost) return false;
    this.addLedger(user, "coins", -coinCost, `gift_${giftId}`, `gift_${txRef}`);
    return true;
  }

  async spinLuckyWheel(
    userId: string,
    usedRewardedAd: boolean,
    nowUtc: Date = new Date(),
    override?: LuckyWheelRuntimeOverride
  ): Promise<DailySpinResult> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const maxFreeSpins = Math.max(0, override?.freeSpinsPerDay ?? 1);
    const maxRewardedSpins = Math.max(0, override?.maxRewardedSpinsPerDay ?? MAX_REWARDED_SPINS_PER_DAY);
    const today = formatUtcDate(nowUtc);
    const counters = this.getSpinCounters(userId, nowUtc);
    if (!usedRewardedAd) {
      if (counters.freeUsed >= maxFreeSpins) {
        throw Object.assign(new Error("Daily free spin already used (UTC)."), {
          statusCode: 409,
          code: "FREE_SPIN_USED",
        });
      }
      counters.freeUsed += 1;
    } else {
      if (counters.rewardedUsed >= maxRewardedSpins) {
        throw Object.assign(new Error("Daily bonus spins exhausted (UTC)."), {
          statusCode: 409,
          code: "REWARDED_SPINS_EXHAUSTED",
        });
      }
      counters.rewardedUsed += 1;
    }

    const spinIndex = counters.freeUsed + counters.rewardedUsed;
    const seg = pickWeightedSpinSegment(override?.slices);
    if (seg.coins > 0) {
      this.addLedger(user, "coins", seg.coins, "lucky_spin", `spin_${today}_${spinIndex}`);
    }
    if (seg.keys > 0) {
      user.goldenKeys += seg.keys;
    }
    this.spinRecords.push({
      id: crypto.randomUUID(),
      userId,
      utcDate: today,
      segmentIndex: seg.index,
      usedRewardedAd,
      coinsAwarded: seg.coins,
      keysAwarded: seg.keys,
      createdAt: nowUtc.toISOString(),
    });

    return {
      segmentIndex: seg.index,
      segmentLabel: seg.label,
      coinsAwarded: seg.coins,
      keysAwarded: seg.keys,
      usedRewardedAd,
      freeSpinsRemaining: Math.max(0, maxFreeSpins - counters.freeUsed),
      rewardedSpinsRemaining: Math.max(0, maxRewardedSpins - counters.rewardedUsed),
      snapshot: this.clone(user, nowUtc),
    };
  }

  async claimCoinBucket(
    userId: string,
    doubled: boolean,
    nowUtc: Date = new Date(),
    override?: CoinBucketRuntimeOverride
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number; doubled: boolean }> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const started = this.bucketStartedAtByUser.get(userId) ?? nowUtc;
    const snap = computeCoinBucketSnapshot(started, nowUtc, override, user.playerLevel);
    if (snap.accumulatedCoins < 1) {
      throw Object.assign(new Error("Coin bucket has no coins ready yet."), {
        statusCode: 409,
        code: "BUCKET_EMPTY",
      });
    }

    const mult = Math.max(1, override?.rewardedMultiplier ?? 2);
    const coinsAwarded = doubled ? Math.round(snap.accumulatedCoins * mult) : snap.accumulatedCoins;
    this.addLedger(
      user,
      "coins",
      coinsAwarded,
      doubled ? "coin_bucket_2x" : "coin_bucket",
      `bucket_${started.getTime()}`
    );
    this.bucketStartedAtByUser.set(userId, nowUtc);

    return {
      snapshot: this.clone(user, nowUtc),
      coinsAwarded,
      doubled,
    };
  }

  async openGoldenKeyVault(
    userId: string,
    override?: ChestRuntimeOverride
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number; xpAwarded: number }> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const keyCost = Math.max(1, override?.vaultKeyCost ?? GOLDEN_KEYS_FOR_VAULT);
    const rewardCoins = Math.max(0, override?.vaultRewardCoins ?? GOLDEN_KEY_VAULT_REWARD.coins);
    const rewardXp = Math.max(0, override?.vaultRewardXp ?? GOLDEN_KEY_VAULT_REWARD.xp);
    if (user.goldenKeys < keyCost) {
      throw Object.assign(
        new Error(`Need ${keyCost} Golden Keys to open the Royal Vault.`),
        { statusCode: 409, code: "INSUFFICIENT_GOLDEN_KEYS" }
      );
    }

    user.goldenKeys -= keyCost;
    this.addLedger(
      user,
      "coins",
      rewardCoins,
      "golden_key_vault",
      `vault_${Date.now()}_${crypto.randomUUID().slice(0, 8)}`
    );
    user.playerXp += rewardXp;
    user.playerLevel = xpToLevel(user.playerXp);

    return {
      snapshot: this.clone(user),
      coinsAwarded: rewardCoins,
      xpAwarded: rewardXp,
    };
  }

  async claimDailyMission(
    userId: string,
    missionId: string,
    nowUtc: Date = new Date(),
    questOverrides?: readonly DailyQuestRuntimeOverride[]
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number; missionId: string }> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const ov = questOverrides?.find((q) => q.id === missionId);
    if (ov && !ov.enabled) {
      throw Object.assign(new Error("This daily quest is currently disabled."), {
        statusCode: 403,
        code: "MISSION_DISABLED",
      });
    }
    const today = formatUtcDate(nowUtc);
    const missions = this.getOrInitMissions(userId, nowUtc);
    const mission = missions.find((m) => m.id === missionId);
    if (!mission) {
      throw Object.assign(new Error("Daily mission not found."), { statusCode: 404 });
    }
    if (mission.claimed) {
      throw Object.assign(new Error("Daily mission already claimed."), { statusCode: 409 });
    }
    const effectiveTarget = ov?.target ?? mission.target;
    const effectiveReward = ov?.rewardCoins ?? mission.rewardCoins;
    if (mission.progress < effectiveTarget) {
      throw Object.assign(new Error("Daily mission is not complete yet."), {
        statusCode: 409,
        code: "MISSION_INCOMPLETE",
      });
    }

    mission.claimed = true;
    this.addLedger(
      user,
      "coins",
      effectiveReward,
      `daily_mission_${mission.id}`,
      `mission_${today}_${mission.id}`
    );

    return {
      snapshot: this.clone(user, nowUtc),
      coinsAwarded: effectiveReward,
      missionId: mission.id,
    };
  }

  async doubleMatchReward(
    userId: string,
    matchId: string,
    nowUtc: Date = new Date()
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number }> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const baseCoins = this.matchWinPayouts.get(`${matchId}:${userId}`);
    if (!baseCoins || baseCoins <= 0) {
      throw Object.assign(new Error("No eligible won match reward found to double."), {
        statusCode: 404,
      });
    }
    const bonusCoins = Math.min(baseCoins, 1000);
    const added = this.addLedger(
      user,
      "coins",
      bonusCoins,
      "match_win_2x_ad",
      `match_2x_${matchId}_${userId}`
    );
    if (!added) {
      throw Object.assign(new Error("Match reward was already doubled."), { statusCode: 409 });
    }
    return { snapshot: this.clone(user, nowUtc), coinsAwarded: bonusCoins };
  }

  async recordAdMobSsvGrant(grant: {
    transactionId: string;
    userId: string;
    adUnit: string;
    rewardType: string;
    rewardAmount: number;
  }): Promise<boolean> {
    if (this.ssvGrants.has(grant.transactionId)) return false;
    this.ssvGrants.set(grant.transactionId, {
      ...grant,
      verifiedAt: new Date().toISOString(),
      consumedAt: null,
    });
    return true;
  }

  async consumeAdMobRewardOrCap(
    userId: string,
    rewardType: string,
    enforceSsv: boolean,
    dailyCap: number,
    nowUtc: Date = new Date()
  ): Promise<{ ok: true; verifiedViaSsv: boolean } | { ok: false; code: string; message: string }> {
    const today = formatUtcDate(nowUtc);
    const capKey = `${userId}:${today}`;
    const caps = this.rewardedCapsByUserDay.get(capKey) ?? {};
    const used = caps[rewardType] ?? 0;

    // 1. Always enforce hard server UTC daily cap
    if (used >= dailyCap) {
      return {
        ok: false,
        code: "REWARDED_DAILY_CAP",
        message: `Daily rewarded limit reached for ${rewardType} (${dailyCap}/day UTC).`,
      };
    }

    // 2. Consume a matching verified AdMob SSV grant if one exists (within last 15 min)
    const minValidTs = nowUtc.getTime() - 15 * 60 * 1000;
    let matchedGrant: (typeof this.ssvGrants extends Map<string, infer V> ? V : never) | null = null;
    for (const g of this.ssvGrants.values()) {
      if (
        g.userId === userId &&
        !g.consumedAt &&
        Date.parse(g.verifiedAt) >= minValidTs &&
        (g.rewardType === rewardType || g.rewardType === "rewarded_any")
      ) {
        matchedGrant = g;
        break;
      }
    }

    if (matchedGrant) {
      matchedGrant.consumedAt = nowUtc.toISOString();
      caps[rewardType] = used + 1;
      this.rewardedCapsByUserDay.set(capKey, caps);
      return { ok: true, verifiedViaSsv: true };
    }

    if (enforceSsv) {
      return {
        ok: false,
        code: "ADMOB_SSV_REQUIRED",
        message: "Verified AdMob rewarded completion required.",
      };
    }

    caps[rewardType] = used + 1;
    this.rewardedCapsByUserDay.set(capKey, caps);
    return { ok: true, verifiedViaSsv: false };
  }

  async claimRewardedBonus(
    userId: string,
    bonusType: RewardedBonusType,
    idempotencyKey: string,
    enforceSsv: boolean,
    nowUtc: Date = new Date()
  ): Promise<RewardedBonusResult> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const cfg = REWARDED_BONUS_CATALOG[bonusType];
    const cleanKey = idempotencyKey.trim();
    const fullKey = `rwd_${bonusType}_${cleanKey}`;
    const today = formatUtcDate(nowUtc);
    const capKey = `${userId}:${today}`;
    const caps = this.rewardedCapsByUserDay.get(capKey) ?? {};

    const alreadyLedger = this.ledgerLog.some(
      (l) => l.userId === userId && l.idempotencyKey === fullKey
    );
    if (alreadyLedger) {
      const usedNow = caps[bonusType] ?? 0;
      return {
        bonusType,
        coinsAwarded: cfg.coins,
        keysAwarded: cfg.keys,
        dailyRemaining: Math.max(0, cfg.dailyCap - usedNow),
        replay: true,
        verifiedViaSsv: false,
        snapshot: this.clone(user, nowUtc),
      };
    }

    const used = caps[bonusType] ?? 0;
    if (used >= cfg.dailyCap) {
      throw Object.assign(
        new Error(`Daily rewarded limit reached for ${bonusType} (${cfg.dailyCap}/day UTC).`),
        { statusCode: 429, code: "REWARDED_DAILY_CAP" }
      );
    }

    const minValidTs = nowUtc.getTime() - 15 * 60 * 1000;
    const altTag = `rewarded_${bonusType}`;
    let matchedGrant: (typeof this.ssvGrants extends Map<string, infer V> ? V : never) | null = null;
    for (const g of this.ssvGrants.values()) {
      if (
        g.userId === userId &&
        !g.consumedAt &&
        Date.parse(g.verifiedAt) >= minValidTs &&
        (g.rewardType === bonusType || g.rewardType === altTag || g.rewardType === "rewarded_any")
      ) {
        matchedGrant = g;
        break;
      }
    }
    if (!matchedGrant && enforceSsv) {
      throw Object.assign(new Error("Verified AdMob rewarded completion required."), {
        statusCode: 403,
        code: "ADMOB_SSV_REQUIRED",
      });
    }
    if (matchedGrant) {
      matchedGrant.consumedAt = nowUtc.toISOString();
    }

    caps[bonusType] = used + 1;
    this.rewardedCapsByUserDay.set(capKey, caps);
    this.addLedger(user, "coins", cfg.coins, `rewarded_${bonusType}`, fullKey);
    if (cfg.keys > 0) {
      user.goldenKeys += cfg.keys;
    }

    return {
      bonusType,
      coinsAwarded: cfg.coins,
      keysAwarded: cfg.keys,
      dailyRemaining: Math.max(0, cfg.dailyCap - caps[bonusType]),
      replay: false,
      verifiedViaSsv: Boolean(matchedGrant),
      snapshot: this.clone(user, nowUtc),
    };
  }
}
