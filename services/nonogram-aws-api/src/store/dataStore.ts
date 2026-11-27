import crypto from "node:crypto";
import { Redis } from "ioredis";
import { computeOfflineVaultReward, DAILY_CALENDAR, findInkMaster, type OfflineCoinDecayConfig } from "../lib/charactersCatalog.js";

export type AuthProviderName = "guest" | "google" | "apple" | "facebook" | "snapchat";

export interface UserRecord {
  id: string;
  status: "ACTIVE" | "SUSPENDED" | "DELETED";
  role: "PLAYER" | "MODERATOR" | "ADMIN";
  displayName: string;
  countryCode: string;
  playerLevel: number;
  playerXp: number;
  eloRating: number;
  brainSpeedIndex: number;
  winStreak: number;
  bestWinStreak: number;
  totalMatches: number;
  totalWins: number;
  equippedCharId: string;
  equippedTileSkin: string;
  createdAt: string;
}

export interface OAuthIdentityRecord {
  userId: string;
  provider: AuthProviderName;
  providerSubject: string;
  emailMasked?: string;
}

export interface RefreshTokenRecord {
  id: string;
  userId: string;
  familyId: string;
  tokenHash: string;
  expiresAt: number;
  revokedAt?: number;
  usedAt?: number;
}

export interface WalletEntry {
  id: string;
  userId: string;
  currency: "coins" | "hints" | "freezes";
  deltaAmount: number;
  reason: string;
  idempotencyKey: string;
  createdAt: string;
}

export interface DailyClaimRecord {
  userId: string;
  utcClaimDate: string;
  streakDay: number;
  doubled: boolean;
  claimedAt: string;
}

export interface SagaNodeRecord {
  levelNumber: number;
  stars: number;
  bestTimeMs: number;
  mistakes: number;
  syncedAt: string;
}

export interface MatchParticipantSummary {
  userId: string;
  finalScore: number;
  solveTimeMs: number;
  mistakes: number;
  progressPct: number;
  eloBefore: number;
  eloDelta: number;
  bsiSample: number;
}

export interface CompletedMatchRecord {
  matchId: string;
  mode: string;
  roomCode?: string;
  puzzleSeed: string;
  boardSize: number;
  difficultyScore: number;
  winnerUserId?: string;
  startedAtIso: string;
  finishedAtIso: string;
  participants: MatchParticipantSummary[];
}

export interface LeaderboardEntry {
  rank: number;
  userId: string;
  displayName: string;
  countryCode: string;
  playerLevel: number;
  eloRating: number;
  brainSpeedIndex: number;
  equippedCharId: string;
}

export interface AuditEntry {
  id: string;
  userId?: string;
  action: string;
  entityType: string;
  entityId?: string;
  meta?: Record<string, unknown>;
  createdAt: string;
}

export type UnlockMeritResult =
  | { ok: true; coinsRemaining: number }
  | { ok: false; code: string; message: string; status: number };

export type DailyClaimStoreResult =
  | { ok: true; dayClaimed: number; coinsAwarded: number; hintsAwarded: number; freezesAwarded: number; streakFreezeUsed: boolean }
  | { ok: false; code: string; message: string; status: number };

export type ChestClaimStoreResult =
  | {
    ok: true;
    rarity: "welcome" | "bronze" | "silver" | "gold" | "emperor";
    coinsAwarded: number;
    xpAwarded: number;
    coinsBalance: number;
    playerLevel: number;
    playerXp: number;
  }
  | { ok: false; code: string; message: string; status: number };

export type ConsumeHintStoreResult =
  | { ok: true; applied: boolean; hintsRemaining: number }
  | { ok: false; code: string; message: string; status: number };

export function resolveWinChestSpec(
  chestType: "welcome" | "win",
  winNumber?: number,
): { rarity: "welcome" | "bronze" | "silver" | "gold" | "emperor"; coins: number; xp: number } {
  if (chestType === "welcome") {
    return { rarity: "welcome", coins: 120, xp: 80 };
  }
  const n = Math.max(1, Math.floor(winNumber ?? 1));
  if (n % 12 === 0) return { rarity: "emperor", coins: 380, xp: 140 };
  if (n % 6 === 0) return { rarity: "gold", coins: 220, xp: 110 };
  if (n % 3 === 0) return { rarity: "silver", coins: 135, xp: 80 };
  return { rarity: "bronze", coins: 75, xp: 50 };
}

export interface IInkClashStore {
  readonly backendType: "memory" | "prisma_aurora";
  checkHealth(): Promise<{ store: "ok" | "degraded"; backend: "memory" | "prisma_aurora"; redis: "connected" | "in_memory_fallback" }>;
  close(): Promise<void>;
  createUser(displayName: string, countryCode?: string, startingCoins?: number): Promise<UserRecord>;
  getUser(userId: string): Promise<UserRecord | undefined>;
  updateDisplayName(userId: string, displayName: string): Promise<void>;
  findIdentity(provider: AuthProviderName, subject: string): Promise<OAuthIdentityRecord | undefined>;
  linkIdentity(record: OAuthIdentityRecord): Promise<void>;
  getUserIdentities(userId: string): Promise<OAuthIdentityRecord[]>;
  storeRefreshToken(record: RefreshTokenRecord): Promise<void>;
  findRefreshToken(tokenHash: string): Promise<RefreshTokenRecord | undefined>;
  markRefreshTokenUsed(tokenHash: string): Promise<void>;
  revokeRefreshFamily(familyId: string): Promise<void>;
  revokeAllUserRefreshTokens(userId: string): Promise<void>;
  getBalance(userId: string, currency: "coins" | "hints" | "freezes"): Promise<number>;
  appendWalletEntry(
    userId: string,
    currency: "coins" | "hints" | "freezes",
    deltaAmount: number,
    reason: string,
    idempotencyKey: string,
  ): Promise<{ applied: boolean; entry?: WalletEntry }>;
  getUnlockedCharacters(userId: string): Promise<string[]>;
  unlockCharacterWithMerit(userId: string, characterId: string): Promise<UnlockMeritResult>;
  equipCharacter(userId: string, characterId: string): Promise<{ ok: true } | { ok: false; code: string; message: string; status: number }>;
  getDailyStatus(userId: string, todayUtcDate: string): Promise<{ currentStreakDay: number; canClaimToday: boolean; lastClaimedUtcDate: string | null }>;
  claimDailyReward(userId: string, utcDate: string, doubledViaRewardedAd: boolean): Promise<DailyClaimStoreResult>;
  hasClaimedWelcomeChest(userId: string): Promise<boolean>;
  claimWinChest(userId: string, chestType: "welcome" | "win", winNumber?: number): Promise<ChestClaimStoreResult>;
  consumeHint(userId: string, idempotencyKey: string, matchId?: string): Promise<ConsumeHintStoreResult>;
  getSagaNodes(userId: string): Promise<SagaNodeRecord[]>;
  syncSagaRuns(
    userId: string,
    runs: Array<{ levelNumber: number; stars: number; solveTimeMs: number; mistakes: number }>,
    decayCfg?: OfflineCoinDecayConfig,
  ): Promise<{ syncedCount: number; xpAwarded: number; coinsAwarded: number; playerLevel: number }>;
  recordMatchOutcome(
    userId: string,
    matchId: string,
    won: boolean,
    eloDelta: number,
    bsiScore: number,
    coinsGain: number,
    xpGain: number,
  ): Promise<UserRecord | undefined>;
  recordCompletedMatch(match: CompletedMatchRecord): Promise<void>;
  getLeaderboard(
    tab: "elo" | "bsi" | "country",
    countryCode: string | undefined,
    limit: number,
    offset: number,
  ): Promise<{ total: number; items: LeaderboardEntry[] }>;
  exportUserData(userId: string): Promise<Record<string, unknown> | undefined>;
  eraseUserAccount(userId: string): Promise<boolean>;
  recordAudit(userId: string | undefined, action: string, entityType: string, entityId?: string, meta?: Record<string, unknown>): Promise<void>;
}

/** Computes day difference between two `YYYY-MM-DD` UTC dates (`b - a` in whole days). */
export function utcDaysBetween(earlierYmd: string, laterYmd: string): number {
  const a = Date.parse(`${earlierYmd}T00:00:00Z`);
  const b = Date.parse(`${laterYmd}T00:00:00Z`);
  if (!Number.isFinite(a) || !Number.isFinite(b)) return 999;
  return Math.round((b - a) / (24 * 60 * 60 * 1000));
}

export class InkClashStore implements IInkClashStore {
  readonly backendType = "memory" as const;
  private readonly users = new Map<string, UserRecord>();
  private readonly identities = new Map<string, OAuthIdentityRecord>(); // key: `${provider}:${subject}`
  private readonly refreshByHash = new Map<string, RefreshTokenRecord>();
  private readonly walletLedger: WalletEntry[] = [];
  private readonly walletIdemKeys = new Set<string>(); // `${userId}:${idempotencyKey}`
  private readonly unlockedChars = new Map<string, Set<string>>();
  private readonly dailyClaims = new Map<string, DailyClaimRecord[]>();
  private readonly sagaNodes = new Map<string, Map<number, SagaNodeRecord>>();
  private readonly matches: CompletedMatchRecord[] = [];
  private readonly auditLogs: AuditEntry[] = [];
  private readonly redis: Redis | null;

  constructor(redisUrl?: string) {
    if (redisUrl) {
      this.redis = new Redis(redisUrl, {
        maxRetriesPerRequest: 2,
        lazyConnect: true,
        enableReadyCheck: true,
      });
    } else {
      this.redis = null;
    }
    this.seedGlobalChampions();
  }

  async checkHealth(): Promise<{ store: "ok" | "degraded"; backend: "memory"; redis: "connected" | "in_memory_fallback" }> {
    if (this.redis) {
      try {
        await this.redis.ping();
        return { store: "ok", backend: "memory", redis: "connected" };
      } catch {
        return { store: "ok", backend: "memory", redis: "in_memory_fallback" };
      }
    }
    return { store: "ok", backend: "memory", redis: "in_memory_fallback" };
  }

  async close(): Promise<void> {
    if (this.redis) {
      await this.redis.quit().catch(() => { });
    }
  }

  private async syncRedisLeaderboard(user: UserRecord): Promise<void> {
    if (!this.redis || user.status !== "ACTIVE") return;
    try {
      await Promise.all([
        this.redis.zadd("inkclash:lb:elo", user.eloRating, user.id),
        this.redis.zadd("inkclash:lb:bsi", user.brainSpeedIndex, user.id),
        this.redis.zadd(`inkclash:lb:country:${user.countryCode}`, user.eloRating, user.id),
      ]);
    } catch {
      // Non-fatal fallback when Redis is unavailable locally
    }
  }

  private seedGlobalChampions(): void {
    const seeds = [
      { id: "00000000-0000-4000-a000-000000000001", name: "EmperorKaito", cc: "JP", lv: 128, elo: 2890, bsi: 192, ch: "char_20_grandmaster_sumi" },
      { id: "00000000-0000-4000-a000-000000000002", name: "VikramInk", cc: "IN", lv: 114, elo: 2765, bsi: 188, ch: "char_18_emperor_ryu" },
      { id: "00000000-0000-4000-a000-000000000003", name: "ClaraZen", cc: "FR", lv: 105, elo: 2680, bsi: 184, ch: "char_19_wave_spirit" },
      { id: "00000000-0000-4000-a000-000000000004", name: "MateoFast", cc: "BR", lv: 96, elo: 2590, bsi: 179, ch: "char_15_shogun_beetle" },
      { id: "00000000-0000-4000-a000-000000000005", name: "HanaKyoto", cc: "KR", lv: 89, elo: 2510, bsi: 175, ch: "char_08_sakura_yuki" },
    ];
    for (const s of seeds) {
      this.users.set(s.id, {
        id: s.id,
        status: "ACTIVE",
        role: "PLAYER",
        displayName: s.name,
        countryCode: s.cc,
        playerLevel: s.lv,
        playerXp: 0,
        eloRating: s.elo,
        brainSpeedIndex: s.bsi,
        winStreak: 12,
        bestWinStreak: 24,
        totalMatches: 420,
        totalWins: 318,
        equippedCharId: s.ch,
        equippedTileSkin: "tile_gold_kintsugi",
        createdAt: new Date("2026-01-01T00:00:00Z").toISOString(),
      });
      this.unlockedChars.set(s.id, new Set(["char_01_kitsune_hiro", s.ch]));
    }
  }

  async createUser(displayName: string, countryCode = "IN", startingCoins = 480): Promise<UserRecord> {
    const id = crypto.randomUUID();
    const user: UserRecord = {
      id,
      status: "ACTIVE",
      role: "PLAYER",
      displayName: displayName.trim().slice(0, 40) || "Master Player",
      countryCode: countryCode.toUpperCase().slice(0, 2) || "US",
      playerLevel: 1,
      playerXp: 0,
      eloRating: 1200,
      brainSpeedIndex: 100,
      winStreak: 0,
      bestWinStreak: 0,
      totalMatches: 0,
      totalWins: 0,
      equippedCharId: "char_01_kitsune_hiro",
      equippedTileSkin: "tile_cobalt_ceramic",
      createdAt: new Date().toISOString(),
    };
    this.users.set(id, user);
    this.unlockedChars.set(id, new Set(["char_01_kitsune_hiro"]));
    if (startingCoins > 0) {
      await this.appendWalletEntry(id, "coins", startingCoins, "starter_welcome_grant", `starter:${id}`);
    }
    await this.appendWalletEntry(id, "hints", 3, "starter_hints_grant", `starter_hints:${id}`);
    await this.syncRedisLeaderboard(user);
    return user;
  }

  async getUser(userId: string): Promise<UserRecord | undefined> {
    const u = this.users.get(userId);
    if (!u || u.status !== "ACTIVE") return undefined;
    return u;
  }

  async updateDisplayName(userId: string, displayName: string): Promise<void> {
    const u = this.users.get(userId);
    if (u && u.status === "ACTIVE") {
      u.displayName = displayName.trim().slice(0, 40) || u.displayName;
    }
  }

  async findIdentity(provider: AuthProviderName, subject: string): Promise<OAuthIdentityRecord | undefined> {
    return this.identities.get(`${provider}:${subject}`);
  }

  async linkIdentity(record: OAuthIdentityRecord): Promise<void> {
    this.identities.set(`${record.provider}:${record.providerSubject}`, record);
  }

  async getUserIdentities(userId: string): Promise<OAuthIdentityRecord[]> {
    return [...this.identities.values()].filter((i) => i.userId === userId);
  }

  async storeRefreshToken(record: RefreshTokenRecord): Promise<void> {
    this.refreshByHash.set(record.tokenHash, record);
  }

  async findRefreshToken(tokenHash: string): Promise<RefreshTokenRecord | undefined> {
    return this.refreshByHash.get(tokenHash);
  }

  async markRefreshTokenUsed(tokenHash: string): Promise<void> {
    const rec = this.refreshByHash.get(tokenHash);
    if (rec) rec.usedAt = Date.now();
  }

  async revokeRefreshFamily(familyId: string): Promise<void> {
    const now = Date.now();
    for (const rec of this.refreshByHash.values()) {
      if (rec.familyId === familyId && !rec.revokedAt) {
        rec.revokedAt = now;
      }
    }
  }

  async revokeAllUserRefreshTokens(userId: string): Promise<void> {
    const now = Date.now();
    for (const rec of this.refreshByHash.values()) {
      if (rec.userId === userId && !rec.revokedAt) {
        rec.revokedAt = now;
      }
    }
  }

  async getBalance(userId: string, currency: "coins" | "hints" | "freezes"): Promise<number> {
    let sum = 0;
    for (const e of this.walletLedger) {
      if (e.userId === userId && e.currency === currency) sum += e.deltaAmount;
    }
    return sum;
  }

  async appendWalletEntry(
    userId: string,
    currency: "coins" | "hints" | "freezes",
    deltaAmount: number,
    reason: string,
    idempotencyKey: string,
  ): Promise<{ applied: boolean; entry?: WalletEntry }> {
    if (!Number.isInteger(deltaAmount) || deltaAmount === 0) {
      throw new Error("Wallet ledger deltaAmount must be a non-zero integer.");
    }
    const key = `${userId}:${idempotencyKey}`;
    if (this.walletIdemKeys.has(key)) {
      return { applied: false };
    }
    const curBal = await this.getBalance(userId, currency);
    if (deltaAmount < 0 && curBal + deltaAmount < 0) {
      throw new Error("INSUFFICIENT_FUNDS");
    }
    const entry: WalletEntry = {
      id: crypto.randomUUID(),
      userId,
      currency,
      deltaAmount,
      reason,
      idempotencyKey,
      createdAt: new Date().toISOString(),
    };
    this.walletIdemKeys.add(key);
    this.walletLedger.push(entry);
    return { applied: true, entry };
  }

  async getUnlockedCharacters(userId: string): Promise<string[]> {
    return [...(this.unlockedChars.get(userId) ?? new Set(["char_01_kitsune_hiro"]))];
  }

  async unlockCharacterWithMerit(userId: string, characterId: string): Promise<UnlockMeritResult> {
    const user = await this.getUser(userId);
    if (!user) return { ok: false, code: "USER_NOT_FOUND", message: "Player not found.", status: 404 };

    const spec = findInkMaster(characterId);
    if (!spec) return { ok: false, code: "CHARACTER_NOT_FOUND", message: "Unknown Ink Master.", status: 404 };

    const owned = this.unlockedChars.get(userId) ?? new Set(["char_01_kitsune_hiro"]);
    if (owned.has(characterId)) {
      return { ok: true, coinsRemaining: await this.getBalance(userId, "coins") };
    }

    if (user.playerLevel < spec.requiredPlayerLevel) {
      return {
        ok: false,
        code: "LEVEL_REQUIREMENT_NOT_MET",
        message: `Reach Player Level ${spec.requiredPlayerLevel} (${spec.chapterName}) before unlocking ${spec.name}.`,
        status: 403,
      };
    }

    const balance = await this.getBalance(userId, "coins");
    if (balance < spec.coinCost) {
      return {
        ok: false,
        code: "INSUFFICIENT_EARNED_COINS",
        message: `Need ${spec.coinCost - balance} more earned coins to unlock ${spec.name}.`,
        status: 400,
      };
    }

    if (spec.coinCost > 0) {
      await this.appendWalletEntry(userId, "coins", -spec.coinCost, `unlock_char:${spec.id}`, `unlock:${spec.id}`);
    }
    owned.add(characterId);
    this.unlockedChars.set(userId, owned);
    await this.recordAudit(userId, "CHARACTER_UNLOCKED", "character", characterId, {
      unlockedAtLevel: user.playerLevel,
      coinCost: spec.coinCost,
    });
    return { ok: true, coinsRemaining: await this.getBalance(userId, "coins") };
  }

  async equipCharacter(
    userId: string,
    characterId: string,
  ): Promise<{ ok: true } | { ok: false; code: string; message: string; status: number }> {
    const user = await this.getUser(userId);
    if (!user) return { ok: false, code: "USER_NOT_FOUND", message: "Player not found.", status: 404 };
    const owned = this.unlockedChars.get(userId);
    if (!owned || !owned.has(characterId)) {
      return { ok: false, code: "CHARACTER_LOCKED", message: "Cannot equip a locked Ink Master.", status: 403 };
    }
    user.equippedCharId = characterId;
    return { ok: true };
  }

  async getDailyStatus(
    userId: string,
    todayUtcDate: string,
  ): Promise<{ currentStreakDay: number; canClaimToday: boolean; lastClaimedUtcDate: string | null }> {
    const history = this.dailyClaims.get(userId) ?? [];
    if (history.length === 0) {
      return { currentStreakDay: 1, canClaimToday: true, lastClaimedUtcDate: null };
    }
    const last = history[history.length - 1];
    if (last.utcClaimDate === todayUtcDate) {
      return { currentStreakDay: (last.streakDay % 7) + 1, canClaimToday: false, lastClaimedUtcDate: last.utcClaimDate };
    }
    const gap = utcDaysBetween(last.utcClaimDate, todayUtcDate);
    if (gap === 1) {
      return { currentStreakDay: (last.streakDay % 7) + 1, canClaimToday: true, lastClaimedUtcDate: last.utcClaimDate };
    }
    const freezes = await this.getBalance(userId, "freezes");
    const preserved = gap === 2 && freezes > 0;
    return {
      currentStreakDay: preserved ? (last.streakDay % 7) + 1 : 1,
      canClaimToday: true,
      lastClaimedUtcDate: last.utcClaimDate,
    };
  }

  async claimDailyReward(userId: string, utcDate: string, doubledViaRewardedAd: boolean): Promise<DailyClaimStoreResult> {
    const user = await this.getUser(userId);
    if (!user) return { ok: false, code: "USER_NOT_FOUND", message: "Player not found.", status: 404 };

    const history = this.dailyClaims.get(userId) ?? [];
    if (history.some((c) => c.utcClaimDate === utcDate)) {
      return {
        ok: false,
        code: "DAILY_ALREADY_CLAIMED",
        message: `Daily reward already claimed for UTC date ${utcDate}.`,
        status: 409,
      };
    }

    let streakDay = 1;
    let streakFreezeUsed = false;
    if (history.length > 0) {
      const last = history[history.length - 1];
      const gap = utcDaysBetween(last.utcClaimDate, utcDate);
      if (gap === 1) {
        streakDay = (last.streakDay % 7) + 1;
      } else if (gap === 2 && (await this.getBalance(userId, "freezes")) > 0) {
        await this.appendWalletEntry(userId, "freezes", -1, "streak_freeze_consumed", `freeze_use:${utcDate}`);
        streakDay = (last.streakDay % 7) + 1;
        streakFreezeUsed = true;
      } else {
        streakDay = 1;
      }
    }

    const spec = DAILY_CALENDAR[streakDay - 1];
    const mult = doubledViaRewardedAd ? 2 : 1;
    const coinsAwarded = spec.coins * mult;
    const hintsAwarded = spec.hints * mult;
    const freezesAwarded = spec.freezes;

    if (coinsAwarded > 0) {
      await this.appendWalletEntry(userId, "coins", coinsAwarded, `daily_day_${streakDay}`, `daily:coins:${utcDate}`);
    }
    if (hintsAwarded > 0) {
      await this.appendWalletEntry(userId, "hints", hintsAwarded, `daily_day_${streakDay}`, `daily:hints:${utcDate}`);
    }
    if (freezesAwarded > 0) {
      await this.appendWalletEntry(userId, "freezes", freezesAwarded, `daily_day_${streakDay}`, `daily:freezes:${utcDate}`);
    }

    history.push({
      userId,
      utcClaimDate: utcDate,
      streakDay,
      doubled: doubledViaRewardedAd,
      claimedAt: new Date().toISOString(),
    });
    this.dailyClaims.set(userId, history);

    return { ok: true, dayClaimed: streakDay, coinsAwarded, hintsAwarded, freezesAwarded, streakFreezeUsed };
  }

  async hasClaimedWelcomeChest(userId: string): Promise<boolean> {
    return this.walletIdemKeys.has(`${userId}:chest:welcome`);
  }

  async claimWinChest(userId: string, chestType: "welcome" | "win", winNumber?: number): Promise<ChestClaimStoreResult> {
    const user = await this.getUser(userId);
    if (!user) return { ok: false, code: "USER_NOT_FOUND", message: "Player not found.", status: 404 };

    let idemKey: string;
    if (chestType === "welcome") {
      idemKey = "chest:welcome";
    } else {
      const targetWin = Math.floor(winNumber ?? user.totalWins);
      if (targetWin < 1 || targetWin > user.totalWins) {
        return {
          ok: false,
          code: "CHEST_NOT_EARNED",
          message: "Win a live 1v1 duel to earn this Win Chest!",
          status: 403,
        };
      }
      idemKey = `chest:win:${targetWin}`;
    }

    if (this.walletIdemKeys.has(`${userId}:${idemKey}`)) {
      return {
        ok: false,
        code: "CHEST_ALREADY_CLAIMED",
        message: "This chest has already been opened.",
        status: 409,
      };
    }

    const spec = resolveWinChestSpec(chestType, winNumber ?? user.totalWins);
    const entry = await this.appendWalletEntry(userId, "coins", spec.coins, `chest_open:${spec.rarity}`, idemKey);
    if (!entry.applied) {
      return {
        ok: false,
        code: "CHEST_ALREADY_CLAIMED",
        message: "This chest has already been opened.",
        status: 409,
      };
    }

    this.grantXpAndLevelUp(user, spec.xp);
    await this.recordAudit(userId, "WIN_CHEST_CLAIMED", "chest", idemKey, {
      rarity: spec.rarity,
      coinsAwarded: spec.coins,
      xpAwarded: spec.xp,
    });
    return {
      ok: true,
      rarity: spec.rarity,
      coinsAwarded: spec.coins,
      xpAwarded: spec.xp,
      coinsBalance: await this.getBalance(userId, "coins"),
      playerLevel: user.playerLevel,
      playerXp: user.playerXp,
    };
  }

  async consumeHint(userId: string, idempotencyKey: string, matchId?: string): Promise<ConsumeHintStoreResult> {
    const user = await this.getUser(userId);
    if (!user) return { ok: false, code: "USER_NOT_FOUND", message: "Player not found.", status: 404 };

    const scopedKey = `hint_consume:${idempotencyKey}`;
    if (this.walletIdemKeys.has(`${userId}:${scopedKey}`)) {
      return { ok: true, applied: false, hintsRemaining: await this.getBalance(userId, "hints") };
    }

    const currentHints = await this.getBalance(userId, "hints");
    if (currentHints <= 0) {
      return {
        ok: false,
        code: "INSUFFICIENT_HINTS",
        message: "No Smart Hint Crystals remaining.",
        status: 400,
      };
    }

    const reason = matchId ? `smart_hint:${matchId.slice(0, 48)}` : "smart_hint_consume";
    const entry = await this.appendWalletEntry(userId, "hints", -1, reason, scopedKey);
    const remaining = await this.getBalance(userId, "hints");
    if (entry.applied) {
      await this.recordAudit(userId, "HINT_CONSUMED", "hint", scopedKey, { matchId, hintsRemaining: remaining });
    }
    return { ok: true, applied: entry.applied, hintsRemaining: remaining };
  }

  async getSagaNodes(userId: string): Promise<SagaNodeRecord[]> {
    return [...(this.sagaNodes.get(userId)?.values() ?? [])].sort((a, b) => a.levelNumber - b.levelNumber);
  }

  async syncSagaRuns(
    userId: string,
    runs: Array<{ levelNumber: number; stars: number; solveTimeMs: number; mistakes: number }>,
    decayCfg?: OfflineCoinDecayConfig,
  ): Promise<{ syncedCount: number; xpAwarded: number; coinsAwarded: number; playerLevel: number }> {
    const user = await this.getUser(userId);
    if (!user) throw new Error("USER_NOT_FOUND");
    const map = this.sagaNodes.get(userId) ?? new Map<number, SagaNodeRecord>();
    let syncedCount = 0;
    let xpAwarded = 0;
    let coinsAwarded = 0;

    for (const r of runs) {
      const vault = computeOfflineVaultReward(r.solveTimeMs, r.levelNumber, r.mistakes, decayCfg, user.equippedCharId);
      const effectiveStars = Math.max(1, Math.min(3, vault.stars));
      const prev = map.get(r.levelNumber);
      const isFirstClear = !prev;
      const improvedStars = prev ? Math.max(0, effectiveStars - prev.stars) : effectiveStars;

      map.set(r.levelNumber, {
        levelNumber: r.levelNumber,
        stars: prev ? Math.max(prev.stars, effectiveStars) : effectiveStars,
        bestTimeMs: prev ? Math.min(prev.bestTimeMs, r.solveTimeMs) : r.solveTimeMs,
        mistakes: prev ? Math.min(prev.mistakes, r.mistakes) : r.mistakes,
        syncedAt: new Date().toISOString(),
      });
      syncedCount++;

      if (isFirstClear) {
        const gainCoins = vault.coins;
        const gainXp = 90 + effectiveStars * 25;
        const entry = await this.appendWalletEntry(
          userId,
          "coins",
          gainCoins,
          `saga_clear_lv_${r.levelNumber}`,
          `saga_first:${r.levelNumber}`,
        );
        if (entry.applied) {
          coinsAwarded += gainCoins;
          xpAwarded += gainXp;
        }
      } else if (improvedStars > 0) {
        const bonusCoins = improvedStars * 25;
        const entry = await this.appendWalletEntry(
          userId,
          "coins",
          bonusCoins,
          `saga_star_upgrade_lv_${r.levelNumber}`,
          `saga_star:${r.levelNumber}:${effectiveStars}`,
        );
        if (entry.applied) coinsAwarded += bonusCoins;
      }
    }

    this.sagaNodes.set(userId, map);
    this.grantXpAndLevelUp(user, xpAwarded);
    return { syncedCount, xpAwarded, coinsAwarded, playerLevel: user.playerLevel };
  }

  private grantXpAndLevelUp(user: UserRecord, xpGain: number): boolean {
    if (xpGain <= 0) return false;
    user.playerXp += xpGain;
    let leveled = false;
    while (user.playerXp >= user.playerLevel * 200) {
      user.playerXp -= user.playerLevel * 200;
      user.playerLevel++;
      leveled = true;
    }
    return leveled;
  }

  async recordMatchOutcome(
    userId: string,
    matchId: string,
    won: boolean,
    eloDelta: number,
    bsiScore: number,
    coinsGain: number,
    xpGain: number,
  ): Promise<UserRecord | undefined> {
    const user = await this.getUser(userId);
    if (!user) return undefined;
    user.totalMatches++;
    if (won) {
      user.totalWins++;
      user.winStreak++;
      if (user.winStreak > user.bestWinStreak) user.bestWinStreak = user.winStreak;
    } else {
      user.winStreak = 0;
    }
    user.eloRating = Math.max(400, Math.min(4000, user.eloRating + eloDelta));
    if (bsiScore > 0 && bsiScore > user.brainSpeedIndex) user.brainSpeedIndex = bsiScore;
    this.grantXpAndLevelUp(user, xpGain);
    if (coinsGain > 0) {
      await this.appendWalletEntry(userId, "coins", coinsGain, won ? "duel_victory" : "duel_participation", `match:${matchId}`);
    }
    await this.syncRedisLeaderboard(user);
    return user;
  }

  async recordCompletedMatch(match: CompletedMatchRecord): Promise<void> {
    this.matches.push(match);
  }

  async getLeaderboard(
    tab: "elo" | "bsi" | "country",
    countryCode: string | undefined,
    limit: number,
    offset: number,
  ): Promise<{ total: number; items: LeaderboardEntry[] }> {
    let active = [...this.users.values()].filter((u) => u.status === "ACTIVE");
    if (tab === "country" && countryCode) {
      const cc = countryCode.toUpperCase();
      active = active.filter((u) => u.countryCode === cc);
    }

    if (tab === "bsi") {
      active.sort((a, b) => b.brainSpeedIndex - a.brainSpeedIndex || b.eloRating - a.eloRating);
    } else {
      active.sort((a, b) => b.eloRating - a.eloRating || b.brainSpeedIndex - a.brainSpeedIndex);
    }

    const slice = active.slice(offset, offset + limit);
    return {
      total: active.length,
      items: slice.map((u, i) => ({
        rank: offset + i + 1,
        userId: u.id,
        displayName: u.displayName,
        countryCode: u.countryCode,
        playerLevel: u.playerLevel,
        eloRating: u.eloRating,
        brainSpeedIndex: u.brainSpeedIndex,
        equippedCharId: u.equippedCharId,
      })),
    };
  }

  async exportUserData(userId: string): Promise<Record<string, unknown> | undefined> {
    const user = await this.getUser(userId);
    if (!user) return undefined;
    return {
      profile: user,
      identities: (await this.getUserIdentities(userId)).map((i) => ({ provider: i.provider, emailMasked: i.emailMasked })),
      balances: {
        coins: await this.getBalance(userId, "coins"),
        hints: await this.getBalance(userId, "hints"),
        freezes: await this.getBalance(userId, "freezes"),
      },
      unlockedCharacters: await this.getUnlockedCharacters(userId),
      sagaLevelsCleared: await this.getSagaNodes(userId),
      dailyClaims: this.dailyClaims.get(userId) ?? [],
    };
  }

  async eraseUserAccount(userId: string): Promise<boolean> {
    const user = await this.getUser(userId);
    if (!user) return false;
    user.status = "DELETED";
    user.displayName = "Deleted Player";
    await this.revokeAllUserRefreshTokens(userId);
    for (const [k, id] of this.identities.entries()) {
      if (id.userId === userId) this.identities.delete(k);
    }
    if (this.redis) {
      await Promise.all([
        this.redis.zrem("inkclash:lb:elo", userId),
        this.redis.zrem("inkclash:lb:bsi", userId),
        this.redis.zrem(`inkclash:lb:country:${user.countryCode}`, userId),
      ]).catch(() => { });
    }
    await this.recordAudit(userId, "ACCOUNT_ERASED_DPDP_GDPR", "user", userId);
    return true;
  }

  async recordAudit(
    userId: string | undefined,
    action: string,
    entityType: string,
    entityId?: string,
    meta?: Record<string, unknown>,
  ): Promise<void> {
    this.auditLogs.push({
      id: crypto.randomUUID(),
      userId,
      action,
      entityType,
      entityId,
      meta,
      createdAt: new Date().toISOString(),
    });
  }
}
