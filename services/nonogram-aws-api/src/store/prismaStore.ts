import { Prisma, PrismaClient } from "@prisma/client";
import { Redis } from "ioredis";
import { computeOfflineVaultReward, DAILY_CALENDAR, findInkMaster, type OfflineCoinDecayConfig } from "../lib/charactersCatalog.js";
import {
  InkClashStore,
  resolveWinChestSpec,
  utcDaysBetween,
  type AuthProviderName,
  type ChestClaimStoreResult,
  type CompletedMatchRecord,
  type ConsumeHintStoreResult,
  type DailyClaimStoreResult,
  type IInkClashStore,
  type LeaderboardEntry,
  type OAuthIdentityRecord,
  type RefreshTokenRecord,
  type SagaNodeRecord,
  type UnlockMeritResult,
  type UserRecord,
  type WalletEntry,
} from "./dataStore.js";

function computeLevelUp(currentLevel: number, currentXp: number, xpGain: number): { playerLevel: number; playerXp: number } {
  let lv = currentLevel;
  let xp = currentXp + Math.max(0, xpGain);
  while (xp >= lv * 200) {
    xp -= lv * 200;
    lv++;
  }
  return { playerLevel: lv, playerXp: xp };
}

function mapUserWithProfile(row: {
  id: string;
  status: string;
  role: string;
  createdAt: Date;
  profile: {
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
  } | null;
}): UserRecord | undefined {
  if (!row.profile || row.status !== "ACTIVE") return undefined;
  return {
    id: row.id,
    status: row.status as UserRecord["status"],
    role: row.role as UserRecord["role"],
    displayName: row.profile.displayName,
    countryCode: row.profile.countryCode.trim(),
    playerLevel: row.profile.playerLevel,
    playerXp: row.profile.playerXp,
    eloRating: row.profile.eloRating,
    brainSpeedIndex: row.profile.brainSpeedIndex,
    winStreak: row.profile.winStreak,
    bestWinStreak: row.profile.bestWinStreak,
    totalMatches: row.profile.totalMatches,
    totalWins: row.profile.totalWins,
    equippedCharId: row.profile.equippedCharId,
    equippedTileSkin: row.profile.equippedTileSkin,
    createdAt: row.createdAt.toISOString(),
  };
}

/**
 * Production Aurora PostgreSQL (Prisma) + ElastiCache Valkey/Redis Persistence Store.
 * Activated automatically when `DATABASE_URL` is configured.
 * Enforces append-only integer `wallet_ledger` idempotency, atomic `$transaction` dual-gate unlocks,
 * UTC daily idempotency + Streak Freeze Shield consumption, and bounded indexed leaderboard queries.
 */
export class PrismaInkClashStore implements IInkClashStore {
  readonly backendType = "prisma_aurora" as const;
  private readonly prisma: PrismaClient;
  private readonly redis: Redis | null;

  constructor(prismaClient?: PrismaClient, redisUrl?: string) {
    this.prisma = prismaClient ?? new PrismaClient();
    this.redis = redisUrl
      ? new Redis(redisUrl, {
        maxRetriesPerRequest: 2,
        lazyConnect: true,
        enableReadyCheck: true,
      })
      : null;
  }

  async checkHealth(): Promise<{ store: "ok" | "degraded"; backend: "prisma_aurora"; redis: "connected" | "in_memory_fallback" }> {
    let storeStatus: "ok" | "degraded" = "ok";
    try {
      await this.prisma.$queryRaw`SELECT 1`;
    } catch {
      storeStatus = "degraded";
    }

    let redisStatus: "connected" | "in_memory_fallback" = "in_memory_fallback";
    if (this.redis) {
      try {
        await this.redis.ping();
        redisStatus = "connected";
      } catch {
        redisStatus = "in_memory_fallback";
      }
    }
    return { store: storeStatus, backend: "prisma_aurora", redis: redisStatus };
  }

  async close(): Promise<void> {
    await this.prisma.$disconnect().catch(() => { });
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
      // Non-fatal cache sync miss; Aurora remains source of truth
    }
  }

  async createUser(displayName: string, countryCode = "IN", startingCoins = 480): Promise<UserRecord> {
    const cleanName = displayName.trim().slice(0, 40) || "Master Player";
    const cleanCc = countryCode.toUpperCase().slice(0, 2) || "US";

    const created = await this.prisma.$transaction(async (tx) => {
      const u = await tx.user.create({
        data: {
          status: "ACTIVE",
          role: "PLAYER",
          profile: {
            create: {
              displayName: cleanName,
              countryCode: cleanCc,
              playerLevel: 1,
              playerXp: 0,
              eloRating: 1200,
              brainSpeedIndex: 100,
              equippedCharId: "char_01_kitsune_hiro",
              equippedTileSkin: "tile_cobalt_ceramic",
            },
          },
          characterUnlocks: {
            create: {
              characterId: "char_01_kitsune_hiro",
              unlockedAtLevel: 1,
            },
          },
        },
        include: { profile: true },
      });

      const entries: Prisma.WalletLedgerCreateManyInput[] = [
        {
          userId: u.id,
          currency: "hints",
          deltaAmount: 3,
          reason: "starter_hints_grant",
          idempotencyKey: `starter_hints:${u.id}`,
        },
      ];
      if (startingCoins > 0) {
        entries.push({
          userId: u.id,
          currency: "coins",
          deltaAmount: startingCoins,
          reason: "starter_welcome_grant",
          idempotencyKey: `starter:${u.id}`,
        });
      }
      await tx.walletLedger.createMany({ data: entries, skipDuplicates: true });
      return u;
    });

    const mapped = mapUserWithProfile(created)!;
    await this.syncRedisLeaderboard(mapped);
    return mapped;
  }

  async getUser(userId: string): Promise<UserRecord | undefined> {
    const row = await this.prisma.user.findUnique({
      where: { id: userId },
      include: { profile: true },
    });
    if (!row) return undefined;
    return mapUserWithProfile(row);
  }

  async updateDisplayName(userId: string, displayName: string): Promise<void> {
    const clean = displayName.trim().slice(0, 40);
    if (!clean) return;
    await this.prisma.playerProfile.updateMany({
      where: { userId },
      data: { displayName: clean },
    });
  }

  async findIdentity(provider: AuthProviderName, subject: string): Promise<OAuthIdentityRecord | undefined> {
    const row = await this.prisma.oAuthIdentity.findUnique({
      where: { provider_providerSubject: { provider, providerSubject: subject } },
    });
    if (!row) return undefined;
    return {
      userId: row.userId,
      provider: row.provider as OAuthIdentityRecord["provider"],
      providerSubject: row.providerSubject,
      emailMasked: row.emailMasked ?? undefined,
    };
  }

  async linkIdentity(record: OAuthIdentityRecord): Promise<void> {
    await this.prisma.oAuthIdentity.upsert({
      where: {
        provider_providerSubject: { provider: record.provider, providerSubject: record.providerSubject },
      },
      create: {
        userId: record.userId,
        provider: record.provider,
        providerSubject: record.providerSubject,
        emailMasked: record.emailMasked,
      },
      update: {
        userId: record.userId,
        emailMasked: record.emailMasked,
      },
    });
  }

  async getUserIdentities(userId: string): Promise<OAuthIdentityRecord[]> {
    const rows = await this.prisma.oAuthIdentity.findMany({ where: { userId } });
    return rows.map((r) => ({
      userId: r.userId,
      provider: r.provider as OAuthIdentityRecord["provider"],
      providerSubject: r.providerSubject,
      emailMasked: r.emailMasked ?? undefined,
    }));
  }

  async storeRefreshToken(record: RefreshTokenRecord): Promise<void> {
    await this.prisma.refreshToken.create({
      data: {
        id: record.id,
        userId: record.userId,
        familyId: record.familyId,
        tokenHash: record.tokenHash,
        expiresAt: new Date(record.expiresAt),
      },
    });
  }

  async findRefreshToken(tokenHash: string): Promise<RefreshTokenRecord | undefined> {
    const row = await this.prisma.refreshToken.findUnique({ where: { tokenHash } });
    if (!row) return undefined;
    return {
      id: row.id,
      userId: row.userId,
      familyId: row.familyId,
      tokenHash: row.tokenHash,
      expiresAt: row.expiresAt.getTime(),
      revokedAt: row.revokedAt?.getTime(),
      usedAt: row.usedAt?.getTime(),
    };
  }

  async markRefreshTokenUsed(tokenHash: string): Promise<void> {
    await this.prisma.refreshToken.updateMany({
      where: { tokenHash, usedAt: null },
      data: { usedAt: new Date() },
    });
  }

  async revokeRefreshFamily(familyId: string): Promise<void> {
    await this.prisma.refreshToken.updateMany({
      where: { familyId, revokedAt: null },
      data: { revokedAt: new Date() },
    });
  }

  async revokeAllUserRefreshTokens(userId: string): Promise<void> {
    await this.prisma.refreshToken.updateMany({
      where: { userId, revokedAt: null },
      data: { revokedAt: new Date() },
    });
  }

  private async getBalanceTx(tx: Prisma.TransactionClient, userId: string, currency: "coins" | "hints" | "freezes"): Promise<number> {
    const agg = await tx.walletLedger.aggregate({
      where: { userId, currency },
      _sum: { deltaAmount: true },
    });
    return agg._sum.deltaAmount ?? 0;
  }

  async getBalance(userId: string, currency: "coins" | "hints" | "freezes"): Promise<number> {
    const agg = await this.prisma.walletLedger.aggregate({
      where: { userId, currency },
      _sum: { deltaAmount: true },
    });
    return agg._sum.deltaAmount ?? 0;
  }

  private async appendWalletEntryTx(
    tx: Prisma.TransactionClient,
    userId: string,
    currency: "coins" | "hints" | "freezes",
    deltaAmount: number,
    reason: string,
    idempotencyKey: string,
  ): Promise<{ applied: boolean; entry?: WalletEntry }> {
    if (!Number.isInteger(deltaAmount) || deltaAmount === 0) {
      throw new Error("Wallet ledger deltaAmount must be a non-zero integer.");
    }
    const existing = await tx.walletLedger.findUnique({
      where: { userId_idempotencyKey: { userId, idempotencyKey } },
    });
    if (existing) return { applied: false };

    if (deltaAmount < 0) {
      const bal = await this.getBalanceTx(tx, userId, currency);
      if (bal + deltaAmount < 0) throw new Error("INSUFFICIENT_FUNDS");
    }

    const row = await tx.walletLedger.create({
      data: { userId, currency, deltaAmount, reason, idempotencyKey },
    });
    return {
      applied: true,
      entry: {
        id: row.id,
        userId: row.userId,
        currency: row.currency as WalletEntry["currency"],
        deltaAmount: row.deltaAmount,
        reason: row.reason,
        idempotencyKey: row.idempotencyKey,
        createdAt: row.createdAt.toISOString(),
      },
    };
  }

  async appendWalletEntry(
    userId: string,
    currency: "coins" | "hints" | "freezes",
    deltaAmount: number,
    reason: string,
    idempotencyKey: string,
  ): Promise<{ applied: boolean; entry?: WalletEntry }> {
    return this.prisma.$transaction((tx) =>
      this.appendWalletEntryTx(tx, userId, currency, deltaAmount, reason, idempotencyKey),
    );
  }

  async getUnlockedCharacters(userId: string): Promise<string[]> {
    const rows = await this.prisma.characterUnlock.findMany({
      where: { userId },
      select: { characterId: true },
    });
    const set = new Set<string>(["char_01_kitsune_hiro"]);
    for (const r of rows) set.add(r.characterId);
    return [...set];
  }

  async unlockCharacterWithMerit(userId: string, characterId: string): Promise<UnlockMeritResult> {
    const spec = findInkMaster(characterId);
    if (!spec) return { ok: false, code: "CHARACTER_NOT_FOUND", message: "Unknown Ink Master.", status: 404 };

    return this.prisma.$transaction(async (tx) => {
      await tx.$queryRaw`SELECT id FROM users WHERE id = ${userId}::uuid FOR UPDATE`;
      const user = await tx.user.findUnique({ where: { id: userId }, include: { profile: true } });
      if (!user || !user.profile || user.status !== "ACTIVE") {
        return { ok: false, code: "USER_NOT_FOUND", message: "Player not found.", status: 404 };
      }

      const existing = await tx.characterUnlock.findUnique({
        where: { userId_characterId: { userId, characterId } },
      });
      if (existing) {
        return { ok: true, coinsRemaining: await this.getBalanceTx(tx, userId, "coins") };
      }

      if (user.profile.playerLevel < spec.requiredPlayerLevel) {
        return {
          ok: false,
          code: "LEVEL_REQUIREMENT_NOT_MET",
          message: `Reach Player Level ${spec.requiredPlayerLevel} (${spec.chapterName}) before unlocking ${spec.name}.`,
          status: 403,
        };
      }

      const bal = await this.getBalanceTx(tx, userId, "coins");
      if (bal < spec.coinCost) {
        return {
          ok: false,
          code: "INSUFFICIENT_EARNED_COINS",
          message: `Need ${spec.coinCost - bal} more earned coins to unlock ${spec.name}.`,
          status: 400,
        };
      }

      if (spec.coinCost > 0) {
        await this.appendWalletEntryTx(tx, userId, "coins", -spec.coinCost, `unlock_char:${spec.id}`, `unlock:${spec.id}`);
      }
      await tx.characterUnlock.create({
        data: { userId, characterId, unlockedAtLevel: user.profile.playerLevel },
      });
      await tx.auditLog.create({
        data: {
          userId,
          action: "CHARACTER_UNLOCKED",
          entityType: "character",
          entityId: characterId,
          metaJson: { unlockedAtLevel: user.profile.playerLevel, coinCost: spec.coinCost },
        },
      });
      return { ok: true, coinsRemaining: await this.getBalanceTx(tx, userId, "coins") };
    });
  }

  async equipCharacter(
    userId: string,
    characterId: string,
  ): Promise<{ ok: true } | { ok: false; code: string; message: string; status: number }> {
    const user = await this.getUser(userId);
    if (!user) return { ok: false, code: "USER_NOT_FOUND", message: "Player not found.", status: 404 };

    const unlocked = await this.getUnlockedCharacters(userId);
    if (!unlocked.includes(characterId)) {
      return { ok: false, code: "CHARACTER_LOCKED", message: "Cannot equip a locked Ink Master.", status: 403 };
    }
    await this.prisma.playerProfile.update({
      where: { userId },
      data: { equippedCharId: characterId },
    });
    return { ok: true };
  }

  async getDailyStatus(
    userId: string,
    todayUtcDate: string,
  ): Promise<{ currentStreakDay: number; canClaimToday: boolean; lastClaimedUtcDate: string | null }> {
    const last = await this.prisma.dailyRewardClaim.findFirst({
      where: { userId },
      orderBy: { claimedAt: "desc" },
    });
    if (!last) return { currentStreakDay: 1, canClaimToday: true, lastClaimedUtcDate: null };
    const lastDate = last.utcClaimDate.trim();
    if (lastDate === todayUtcDate) {
      return { currentStreakDay: (last.streakDay % 7) + 1, canClaimToday: false, lastClaimedUtcDate: lastDate };
    }
    const gap = utcDaysBetween(lastDate, todayUtcDate);
    if (gap === 1) return { currentStreakDay: (last.streakDay % 7) + 1, canClaimToday: true, lastClaimedUtcDate: lastDate };
    const freezes = await this.getBalance(userId, "freezes");
    return {
      currentStreakDay: gap === 2 && freezes > 0 ? (last.streakDay % 7) + 1 : 1,
      canClaimToday: true,
      lastClaimedUtcDate: lastDate,
    };
  }

  async claimDailyReward(userId: string, utcDate: string, doubledViaRewardedAd: boolean): Promise<DailyClaimStoreResult> {
    return this.prisma.$transaction(async (tx) => {
      await tx.$queryRaw`SELECT id FROM users WHERE id = ${userId}::uuid FOR UPDATE`;
      const user = await tx.user.findUnique({ where: { id: userId }, include: { profile: true } });
      if (!user || !user.profile || user.status !== "ACTIVE") {
        return { ok: false, code: "USER_NOT_FOUND", message: "Player not found.", status: 404 };
      }

      const existing = await tx.dailyRewardClaim.findUnique({
        where: { userId_utcClaimDate: { userId, utcClaimDate: utcDate } },
      });
      if (existing) {
        return {
          ok: false,
          code: "DAILY_ALREADY_CLAIMED",
          message: `Daily reward already claimed for UTC date ${utcDate}.`,
          status: 409,
        };
      }

      const last = await tx.dailyRewardClaim.findFirst({
        where: { userId },
        orderBy: { claimedAt: "desc" },
      });

      let streakDay = 1;
      let streakFreezeUsed = false;
      if (last) {
        const gap = utcDaysBetween(last.utcClaimDate.trim(), utcDate);
        if (gap === 1) {
          streakDay = (last.streakDay % 7) + 1;
        } else if (gap === 2 && (await this.getBalanceTx(tx, userId, "freezes")) > 0) {
          await this.appendWalletEntryTx(tx, userId, "freezes", -1, "streak_freeze_consumed", `freeze_use:${utcDate}`);
          streakDay = (last.streakDay % 7) + 1;
          streakFreezeUsed = true;
        }
      }

      const spec = DAILY_CALENDAR[streakDay - 1];
      const mult = doubledViaRewardedAd ? 2 : 1;
      const coinsAwarded = spec.coins * mult;
      const hintsAwarded = spec.hints * mult;
      const freezesAwarded = spec.freezes;

      if (coinsAwarded > 0) {
        await this.appendWalletEntryTx(tx, userId, "coins", coinsAwarded, `daily_day_${streakDay}`, `daily:coins:${utcDate}`);
      }
      if (hintsAwarded > 0) {
        await this.appendWalletEntryTx(tx, userId, "hints", hintsAwarded, `daily_day_${streakDay}`, `daily:hints:${utcDate}`);
      }
      if (freezesAwarded > 0) {
        await this.appendWalletEntryTx(tx, userId, "freezes", freezesAwarded, `daily_day_${streakDay}`, `daily:freezes:${utcDate}`);
      }

      await tx.dailyRewardClaim.create({
        data: { userId, utcClaimDate: utcDate, streakDay, doubled: doubledViaRewardedAd },
      });

      return { ok: true, dayClaimed: streakDay, coinsAwarded, hintsAwarded, freezesAwarded, streakFreezeUsed };
    });
  }

  async hasClaimedWelcomeChest(userId: string): Promise<boolean> {
    const existing = await this.prisma.walletLedger.findUnique({
      where: { userId_idempotencyKey: { userId, idempotencyKey: "chest:welcome" } },
    });
    return Boolean(existing);
  }

  async claimWinChest(userId: string, chestType: "welcome" | "win", winNumber?: number): Promise<ChestClaimStoreResult> {
    return this.prisma.$transaction(async (tx) => {
      await tx.$queryRaw`SELECT id FROM users WHERE id = ${userId}::uuid FOR UPDATE`;
      const user = await tx.user.findUnique({ where: { id: userId }, include: { profile: true } });
      if (!user || !user.profile || user.status !== "ACTIVE") {
        return { ok: false, code: "USER_NOT_FOUND", message: "Player not found.", status: 404 };
      }

      let idemKey: string;
      if (chestType === "welcome") {
        idemKey = "chest:welcome";
      } else {
        const targetWin = Math.floor(winNumber ?? user.profile.totalWins);
        if (targetWin < 1 || targetWin > user.profile.totalWins) {
          return {
            ok: false,
            code: "CHEST_NOT_EARNED",
            message: "Win a live 1v1 duel to earn this Win Chest!",
            status: 403,
          };
        }
        idemKey = `chest:win:${targetWin}`;
      }

      const spec = resolveWinChestSpec(chestType, winNumber ?? user.profile.totalWins);
      const entry = await this.appendWalletEntryTx(tx, userId, "coins", spec.coins, `chest_open:${spec.rarity}`, idemKey);
      if (!entry.applied) {
        return {
          ok: false,
          code: "CHEST_ALREADY_CLAIMED",
          message: "This chest has already been opened.",
          status: 409,
        };
      }

      const leveled = computeLevelUp(user.profile.playerLevel, user.profile.playerXp, spec.xp);
      await tx.playerProfile.update({
        where: { userId },
        data: { playerLevel: leveled.playerLevel, playerXp: leveled.playerXp },
      });

      await tx.auditLog.create({
        data: {
          userId,
          action: "WIN_CHEST_CLAIMED",
          entityType: "chest",
          entityId: idemKey,
          metaJson: { rarity: spec.rarity, coinsAwarded: spec.coins, xpAwarded: spec.xp } as Prisma.InputJsonValue,
        },
      });

      return {
        ok: true,
        rarity: spec.rarity,
        coinsAwarded: spec.coins,
        xpAwarded: spec.xp,
        coinsBalance: await this.getBalanceTx(tx, userId, "coins"),
        playerLevel: leveled.playerLevel,
        playerXp: leveled.playerXp,
      };
    });
  }

  async consumeHint(userId: string, idempotencyKey: string, matchId?: string): Promise<ConsumeHintStoreResult> {
    const scopedKey = `hint_consume:${idempotencyKey}`;
    try {
      return await this.prisma.$transaction(async (tx) => {
        const user = await tx.user.findUnique({ where: { id: userId }, include: { profile: true } });
        if (!user || !user.profile || user.status !== "ACTIVE") {
          return { ok: false, code: "USER_NOT_FOUND", message: "Player not found.", status: 404 };
        }

        const existing = await tx.walletLedger.findUnique({
          where: { userId_idempotencyKey: { userId, idempotencyKey: scopedKey } },
        });
        if (existing) {
          return {
            ok: true,
            applied: false,
            hintsRemaining: await this.getBalanceTx(tx, userId, "hints"),
          };
        }

        const bal = await this.getBalanceTx(tx, userId, "hints");
        if (bal <= 0) {
          return {
            ok: false,
            code: "INSUFFICIENT_HINTS",
            message: "No Smart Hint Crystals remaining.",
            status: 400,
          };
        }

        const reason = matchId ? `smart_hint:${matchId.slice(0, 48)}` : "smart_hint_consume";
        await tx.walletLedger.create({
          data: {
            userId,
            currency: "hints",
            deltaAmount: -1,
            reason,
            idempotencyKey: scopedKey,
          },
        });

        const remaining = await this.getBalanceTx(tx, userId, "hints");
        await tx.auditLog.create({
          data: {
            userId,
            action: "HINT_CONSUMED",
            entityType: "hint",
            entityId: scopedKey,
            metaJson: { matchId: matchId ?? null, hintsRemaining: remaining } as Prisma.InputJsonValue,
          },
        });
        return { ok: true, applied: true, hintsRemaining: remaining };
      });
    } catch (err) {
      if (err instanceof Prisma.PrismaClientKnownRequestError && err.code === "P2002") {
        return {
          ok: true,
          applied: false,
          hintsRemaining: await this.getBalance(userId, "hints"),
        };
      }
      throw err;
    }
  }

  async getSagaNodes(userId: string): Promise<SagaNodeRecord[]> {
    const rows = await this.prisma.sagaProgress.findMany({
      where: { userId },
      orderBy: { levelNumber: "asc" },
    });
    return rows.map((r) => ({
      levelNumber: r.levelNumber,
      stars: r.stars,
      bestTimeMs: r.bestTimeMs,
      mistakes: r.mistakes,
      syncedAt: r.syncedAt.toISOString(),
    }));
  }

  async syncSagaRuns(
    userId: string,
    runs: Array<{ levelNumber: number; stars: number; solveTimeMs: number; mistakes: number }>,
    decayCfg?: OfflineCoinDecayConfig,
  ): Promise<{ syncedCount: number; xpAwarded: number; coinsAwarded: number; playerLevel: number }> {
    return this.prisma.$transaction(async (tx) => {
      await tx.$queryRaw`SELECT id FROM users WHERE id = ${userId}::uuid FOR UPDATE`;
      const user = await tx.user.findUnique({ where: { id: userId }, include: { profile: true } });
      if (!user || !user.profile || user.status !== "ACTIVE") {
        throw new Error("USER_NOT_FOUND");
      }

      let syncedCount = 0;
      let xpAwarded = 0;
      let coinsAwarded = 0;

      for (const r of runs) {
        const vault = computeOfflineVaultReward(r.solveTimeMs, r.levelNumber, r.mistakes, decayCfg, user.profile.equippedCharId);
        const effectiveStars = Math.max(1, Math.min(3, vault.stars));
        const prev = await tx.sagaProgress.findUnique({
          where: { userId_levelNumber: { userId, levelNumber: r.levelNumber } },
        });
        const isFirstClear = !prev;
        const improvedStars = prev ? Math.max(0, effectiveStars - prev.stars) : effectiveStars;

        await tx.sagaProgress.upsert({
          where: { userId_levelNumber: { userId, levelNumber: r.levelNumber } },
          create: {
            userId,
            levelNumber: r.levelNumber,
            stars: effectiveStars,
            bestTimeMs: r.solveTimeMs,
            mistakes: r.mistakes,
          },
          update: {
            stars: prev ? Math.max(prev.stars, effectiveStars) : effectiveStars,
            bestTimeMs: prev ? Math.min(prev.bestTimeMs, r.solveTimeMs) : r.solveTimeMs,
            mistakes: prev ? Math.min(prev.mistakes, r.mistakes) : r.mistakes,
            syncedAt: new Date(),
          },
        });
        syncedCount++;

        if (isFirstClear) {
          const gainCoins = vault.coins;
          const gainXp = 90 + effectiveStars * 25;
          const entry = await this.appendWalletEntryTx(
            tx,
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
          const entry = await this.appendWalletEntryTx(
            tx,
            userId,
            "coins",
            bonusCoins,
            `saga_star_upgrade_lv_${r.levelNumber}`,
            `saga_star:${r.levelNumber}:${effectiveStars}`,
          );
          if (entry.applied) coinsAwarded += bonusCoins;
        }
      }

      const leveled = computeLevelUp(user.profile.playerLevel, user.profile.playerXp, xpAwarded);
      await tx.playerProfile.update({
        where: { userId },
        data: { playerLevel: leveled.playerLevel, playerXp: leveled.playerXp },
      });

      return { syncedCount, xpAwarded, coinsAwarded, playerLevel: leveled.playerLevel };
    });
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
    const updated = await this.prisma.$transaction(async (tx) => {
      const user = await tx.user.findUnique({ where: { id: userId }, include: { profile: true } });
      if (!user || !user.profile || user.status !== "ACTIVE") return undefined;

      const p = user.profile;
      const nextStreak = won ? p.winStreak + 1 : 0;
      const nextBestStreak = Math.max(p.bestWinStreak, nextStreak);
      const nextElo = Math.max(400, Math.min(4000, p.eloRating + eloDelta));
      const nextBsi = bsiScore > 0 ? Math.max(p.brainSpeedIndex, Math.min(200, Math.max(50, bsiScore))) : p.brainSpeedIndex;
      const leveled = computeLevelUp(p.playerLevel, p.playerXp, xpGain);

      const newProfile = await tx.playerProfile.update({
        where: { userId },
        data: {
          totalMatches: { increment: 1 },
          totalWins: won ? { increment: 1 } : undefined,
          winStreak: nextStreak,
          bestWinStreak: nextBestStreak,
          eloRating: nextElo,
          brainSpeedIndex: nextBsi,
          playerLevel: leveled.playerLevel,
          playerXp: leveled.playerXp,
        },
      });

      if (coinsGain > 0) {
        await this.appendWalletEntryTx(
          tx,
          userId,
          "coins",
          coinsGain,
          won ? "duel_victory" : "duel_participation",
          `match:${matchId}`,
        );
      }

      return mapUserWithProfile({ ...user, profile: newProfile });
    });

    if (updated) await this.syncRedisLeaderboard(updated);
    return updated;
  }

  async recordCompletedMatch(match: CompletedMatchRecord): Promise<void> {
    await this.prisma.match.create({
      data: {
        id: match.matchId,
        mode: match.mode,
        roomCode: match.roomCode,
        puzzleSeed: match.puzzleSeed,
        boardSize: match.boardSize,
        difficultyScore: match.difficultyScore,
        winnerUserId: match.winnerUserId,
        startedAt: new Date(match.startedAtIso),
        finishedAt: new Date(match.finishedAtIso),
        participants: {
          create: match.participants.map((p) => ({
            userId: p.userId,
            finalScore: p.finalScore,
            solveTimeMs: p.solveTimeMs,
            mistakes: p.mistakes,
            progressPct: p.progressPct,
            eloBefore: p.eloBefore,
            eloDelta: p.eloDelta,
            bsiSample: p.bsiSample,
          })),
        },
      },
    });
  }

  async getLeaderboard(
    tab: "elo" | "bsi" | "country",
    countryCode: string | undefined,
    limit: number,
    offset: number,
  ): Promise<{ total: number; items: LeaderboardEntry[] }> {
    const where: Prisma.PlayerProfileWhereInput = {
      user: { status: "ACTIVE", deletedAt: null },
      ...(tab === "country" && countryCode ? { countryCode: countryCode.toUpperCase() } : {}),
    };
    const orderBy: Prisma.PlayerProfileOrderByWithRelationInput[] =
      tab === "bsi"
        ? [{ brainSpeedIndex: "desc" }, { eloRating: "desc" }, { userId: "asc" }]
        : [{ eloRating: "desc" }, { brainSpeedIndex: "desc" }, { userId: "asc" }];

    const [total, rows] = await Promise.all([
      this.prisma.playerProfile.count({ where }),
      this.prisma.playerProfile.findMany({ where, orderBy, take: limit, skip: offset }),
    ]);

    return {
      total,
      items: rows.map((p, idx) => ({
        rank: offset + idx + 1,
        userId: p.userId,
        displayName: p.displayName,
        countryCode: p.countryCode.trim(),
        playerLevel: p.playerLevel,
        eloRating: p.eloRating,
        brainSpeedIndex: p.brainSpeedIndex,
        equippedCharId: p.equippedCharId,
      })),
    };
  }

  async exportUserData(userId: string): Promise<Record<string, unknown> | undefined> {
    const user = await this.getUser(userId);
    if (!user) return undefined;
    const [identities, coins, hints, freezes, unlockedCharacters, sagaLevelsCleared, dailyClaims] = await Promise.all([
      this.getUserIdentities(userId),
      this.getBalance(userId, "coins"),
      this.getBalance(userId, "hints"),
      this.getBalance(userId, "freezes"),
      this.getUnlockedCharacters(userId),
      this.getSagaNodes(userId),
      this.prisma.dailyRewardClaim.findMany({ where: { userId }, orderBy: { claimedAt: "desc" } }),
    ]);
    return {
      profile: user,
      identities: identities.map((i) => ({ provider: i.provider, emailMasked: i.emailMasked })),
      balances: { coins, hints, freezes },
      unlockedCharacters,
      sagaLevelsCleared,
      dailyClaims,
    };
  }

  async eraseUserAccount(userId: string): Promise<boolean> {
    const existing = await this.getUser(userId);
    if (!existing) return false;

    await this.prisma.$transaction(async (tx) => {
      await tx.user.update({
        where: { id: userId },
        data: { status: "DELETED", deletedAt: new Date() },
      });
      await tx.playerProfile.updateMany({
        where: { userId },
        data: { displayName: "Deleted Player" },
      });
      await tx.refreshToken.updateMany({
        where: { userId, revokedAt: null },
        data: { revokedAt: new Date() },
      });
      await tx.oAuthIdentity.deleteMany({ where: { userId } });
      await tx.auditLog.create({
        data: {
          userId,
          action: "ACCOUNT_ERASED_DPDP_GDPR",
          entityType: "user",
          entityId: userId,
        },
      });
    });

    if (this.redis) {
      await Promise.all([
        this.redis.zrem("inkclash:lb:elo", userId),
        this.redis.zrem("inkclash:lb:bsi", userId),
        this.redis.zrem(`inkclash:lb:country:${existing.countryCode}`, userId),
      ]).catch(() => { });
    }
    return true;
  }

  async recordAudit(
    userId: string | undefined,
    action: string,
    entityType: string,
    entityId?: string,
    meta?: Record<string, unknown>,
  ): Promise<void> {
    await this.prisma.auditLog.create({
      data: {
        userId,
        action,
        entityType,
        entityId,
        metaJson: meta as Prisma.InputJsonValue | undefined,
      },
    });
  }
}

export function createInkClashStore(databaseUrl?: string, redisUrl?: string): IInkClashStore {
  if (databaseUrl && databaseUrl.trim().length > 0) {
    return new PrismaInkClashStore(undefined, redisUrl);
  }
  return new InkClashStore(redisUrl);
}
