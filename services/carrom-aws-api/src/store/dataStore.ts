import crypto from "node:crypto";
import {
  COSMETICS_CATALOG,
  DEFAULT_OWNED_COSMETICS,
  getCosmeticById,
  type CosmeticCategory,
} from "../lib/cosmeticsCatalog.js";

export type ChestRarity = "bronze" | "silver" | "gold" | "emperor";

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
  format: "1v1" | "2v2";
  roomCode?: string;
  matchSeed: string;
  winnerTeam: number;
  finalStateHash: string;
  totalShots: number;
  antiFarmSuppressed: boolean;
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

  unlockCosmetic(userId: string, cosmeticId: string): Promise<PlayerSnapshot>;
  equipCosmetic(userId: string, cosmeticId: string): Promise<PlayerSnapshot>;
  activateCosmeticTrial(userId: string, cosmeticId: string): Promise<PlayerSnapshot>;

  claimDailyReward(
    userId: string,
    doubled: boolean,
    nowUtc?: Date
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
    idempotencyKey?: string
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

export function xpToLevel(xp: number): number {
  return Math.max(1, 1 + Math.floor(Math.max(0, xp) / 250));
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
  private identityToUser = new Map<string, string>(); // `${provider}:${subject}` -> userId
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
  private matches: Array<MatchSettlementInput & { settledAt: string }> = [];

  async isHealthy(): Promise<boolean> {
    return true;
  }

  async close(): Promise<void> {}

  private clone(p: PlayerSnapshot): PlayerSnapshot {
    return {
      ...p,
      ownedCosmetics: [...p.ownedCosmetics],
      activeTrials: { ...p.activeTrials },
      winChests: p.winChests.map((c) => ({ ...c })),
      trickShotProgress: p.trickShotProgress.map((t) => ({ ...t })),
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
      if (existing && existing.status === "ACTIVE") return this.clone(existing);
    }

    const userId = crypto.randomUUID();
    const safeName = (displayName || `Striker_${userId.slice(0, 4).toUpperCase()}`)
      .trim()
      .slice(0, 32);
    const safeCountry = (countryCode || "US").toUpperCase().slice(0, 2);

    const welcomeChest: WinChestRecord = {
      id: `welcome_${userId.slice(0, 8)}`,
      slotIndex: 0,
      rarity: "bronze",
      unlocksAt: new Date(Date.now() - 1000).toISOString(), // Immediately ready starter reward
      openedAt: null,
    };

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
      equippedStrikerId: "striker_cobalt_comet",
      equippedBoardId: "board_hinoki_maple",
      equippedPuckId: "puck_ivory_obsidian",
      equippedTrailId: "trail_cobalt_spark",
      ownedCosmetics: [...DEFAULT_OWNED_COSMETICS],
      activeTrials: {},
      winChests: [welcomeChest],
      trickShotProgress: [],
      dailyStreakDay: 0,
      lastDailyClaimUtc: null,
    };

    this.users.set(userId, profile);
    this.identityToUser.set(key, userId);
    this.ledgerLog.push({
      userId,
      currency: "coins",
      deltaAmount: 500,
      reason: "starter_grant",
      idempotencyKey: `starter_coins_${userId}`,
      createdAt: new Date().toISOString(),
    });
    return this.clone(profile);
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

    // Reuse detection: revoke entire family immediately!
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
      if (target && target.status === "ACTIVE") {
        if (avatarUrl) target.avatarUrl = avatarUrl;
        if (avatarProvider) target.avatarProvider = avatarProvider;
        return this.clone(target);
      }
    }

    this.identityToUser.set(oauthKey, userId);
    current.provider = provider;
    if (emailMasked) current.emailMasked = emailMasked;
    if (avatarUrl) current.avatarUrl = avatarUrl;
    if (avatarProvider) current.avatarProvider = avatarProvider;
    if (displayName && current.displayName.startsWith("Striker_")) {
      current.displayName = displayName.slice(0, 32);
    }
    return this.clone(current);
  }

  async unlockCosmetic(userId: string, cosmeticId: string): Promise<PlayerSnapshot> {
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
    // Dual-gate merit unlock enforcement (Level + Earned Coins, zero pay-to-win)
    if (user.playerLevel < item.requiredLevel) {
      throw Object.assign(
        new Error(`Requires Player Level ${item.requiredLevel} (current: ${user.playerLevel}).`),
        { statusCode: 403 }
      );
    }
    if (user.coins < item.coinCost) {
      throw Object.assign(
        new Error(`Insufficient coins: requires ${item.coinCost}, have ${user.coins}.`),
        { statusCode: 400 }
      );
    }

    if (item.coinCost > 0) {
      this.addLedger(user, "coins", -item.coinCost, `unlock_${item.id}`, `unlock_${item.id}`);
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

  async activateCosmeticTrial(userId: string, cosmeticId: string): Promise<PlayerSnapshot> {
    const user = this.users.get(userId);
    if (!user || user.status !== "ACTIVE") {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    const item = getCosmeticById(cosmeticId);
    if (!item) {
      throw Object.assign(new Error("Cosmetic item not found."), { statusCode: 404 });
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
    nowUtc: Date = new Date()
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

    const baseCoins = 100 + nextStreak * 40;
    const coinsAwarded = doubled ? baseCoins * 2 : baseCoins;
    const freezesAwarded = nextStreak === 7 ? 1 : 0;

    this.addLedger(user, "coins", coinsAwarded, "daily_reward", `daily_coins_${today}`);
    if (freezesAwarded > 0) {
      this.addLedger(user, "freezes", freezesAwarded, "daily_day7_freeze", `daily_freeze_${today}`);
    }
    user.dailyStreakDay = nextStreak;
    user.lastDailyClaimUtc = today;

    return {
      snapshot: this.clone(user),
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
    idempotencyKey?: string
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
      // Idempotent duplicate claim returns 409 cleanly
      throw Object.assign(new Error("Win chest already opened."), { statusCode: 409 });
    }
    if (!instantViaRewardedAd && Date.parse(chest.unlocksAt) > Date.now()) {
      throw Object.assign(
        new Error("Chest countdown still active. Wait or watch an opt-in rewarded ad."),
        { statusCode: 409 }
      );
    }

    const reward = CHEST_REWARDS[chest.rarity];
    const key = idempotencyKey || `chest_${chest.id}`;
    this.addLedger(user, "coins", reward.coins, `chest_${chest.rarity}`, key);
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
      if (stars > existing.stars) {
        const bonus = (stars - existing.stars) * 25;
        if (
          this.addLedger(
            user,
            "coins",
            bonus,
            `saga_lv_${levelId}_stars`,
            `saga_stars_${levelId}_${stars}`
          )
        ) {
          coinsAwarded = bonus;
        }
        existing.stars = stars;
      }
      if (shotsUsed < existing.bestShots) existing.bestShots = shotsUsed;
    }

    return { snapshot: this.clone(user), coinsAwarded };
  }

  async settleMatch(input: MatchSettlementInput): Promise<MatchSettlementResult> {
    this.matches.push({ ...input, settledAt: new Date().toISOString() });
    const perUser: MatchSettlementResult["perUser"] = {};

    const humans = input.participants.filter((p) => !p.isBot);
    const avgTeam0Elo =
      input.participants
        .filter((p) => p.team === 0)
        .reduce((acc, p) => acc + (this.users.get(p.userId)?.eloRating ?? 1200), 0) /
      Math.max(1, input.participants.filter((p) => p.team === 0).length);
    const avgTeam1Elo =
      input.participants
        .filter((p) => p.team === 1)
        .reduce((acc, p) => acc + (this.users.get(p.userId)?.eloRating ?? 1200), 0) /
      Math.max(1, input.participants.filter((p) => p.team === 1).length);

    for (const part of humans) {
      const user = this.users.get(part.userId);
      if (!user || user.status !== "ACTIVE") continue;

      const won = part.team === input.winnerTeam;
      const oppElo = part.team === 0 ? avgTeam1Elo : avgTeam0Elo;
      const expected = 1 / (1 + Math.pow(10, (oppElo - user.eloRating) / 400));
      const rawDelta = Math.round(32 * ((won ? 1 : 0) - expected));
      const eloDelta = input.antiFarmSuppressed ? 0 : won ? Math.max(8, rawDelta) : Math.min(-6, rawDelta);

      const eloBefore = user.eloRating;
      user.eloRating = Math.max(400, user.eloRating + eloDelta);
      user.totalMatches++;
      if (part.queenCovered) user.queensCovered++;

      let coinsAwarded = 0;
      let xpAwarded = 0;
      let chestDropped: WinChestRecord | null = null;

      if (won) {
        user.totalWins++;
        user.winStreak++;
        if (user.winStreak > user.bestWinStreak) user.bestWinStreak = user.winStreak;
        if (!input.antiFarmSuppressed) {
          coinsAwarded = 250 + (part.queenCovered ? 50 : 0);
          xpAwarded = 90 + (part.queenCovered ? 25 : 0);
          this.addLedger(user, "coins", coinsAwarded, "match_win", `match_win_${input.matchId}_${user.userId}`);
          user.playerXp += xpAwarded;
          user.playerLevel = xpToLevel(user.playerXp);

          // Drop timed Win Chest into first free slot (0..3)
          const usedSlots = new Set(user.winChests.map((c) => c.slotIndex));
          for (let slot = 0; slot < 4; slot++) {
            if (!usedSlots.has(slot)) {
              const rarity = pickChestRarity(user.totalWins);
              chestDropped = {
                id: crypto.randomUUID(),
                slotIndex: slot,
                rarity,
                unlocksAt: new Date(Date.now() + CHEST_DURATION_MS[rarity]).toISOString(),
                openedAt: null,
              };
              user.winChests.push(chestDropped);
              break;
            }
          }
        }
      } else {
        user.winStreak = 0;
        if (!input.antiFarmSuppressed) {
          xpAwarded = 30;
          user.playerXp += xpAwarded;
          user.playerLevel = xpToLevel(user.playerXp);
        }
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
    await this.revokeAllRefreshTokens(userId);
    return true;
  }
}
