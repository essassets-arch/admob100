import crypto from "node:crypto";
import { PrismaClient } from "@prisma/client";
import Redis from "ioredis";
import {
  DEFAULT_OWNED_COSMETICS,
  getCosmeticById,
} from "../lib/cosmeticsCatalog.js";
import {
  type ChestRarity,
  daysBetweenUtcDates,
  formatUtcDate,
  type ICarromStore,
  InMemoryCarromStore,
  type LeaderboardEntry,
  type MatchSettlementInput,
  type MatchSettlementResult,
  pickChestRarity,
  type PlayerSnapshot,
  type WinChestRecord,
  xpToLevel,
} from "./dataStore.js";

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

/**
 * Production Aurora PostgreSQL (Prisma) + ElastiCache Valkey (Redis) Store.
 * Enforces atomic `$transaction` boundaries, append-only idempotent wallet ledger,
 * and Redis ZSET leaderboard caching with automatic PostgreSQL fallback.
 */
export class PrismaCarromStore implements ICarromStore {
  private readonly prisma: PrismaClient;
  private readonly redis: Redis | null;
  private readonly activeTrials = new Map<string, Record<string, string>>();

  constructor(databaseUrl: string, redisUrl?: string, customPrisma?: PrismaClient) {
    this.prisma =
      customPrisma ??
      new PrismaClient({
        datasources: { db: { url: databaseUrl } },
      });
    this.redis = redisUrl
      ? new Redis(redisUrl, { maxRetriesPerRequest: 2, lazyConnect: true })
      : null;
  }

  async isHealthy(): Promise<boolean> {
    try {
      await this.prisma.$queryRaw`SELECT 1`;
      if (this.redis) {
        if (this.redis.status === "wait") await this.redis.connect();
        await this.redis.ping();
      }
      return true;
    } catch {
      return false;
    }
  }

  async close(): Promise<void> {
    await this.prisma.$disconnect();
    if (this.redis) {
      await this.redis.quit().catch(() => undefined);
    }
  }

  private async syncLeaderboardCache(userId: string, countryCode: string, eloRating: number) {
    if (!this.redis) return;
    try {
      if (this.redis.status === "wait") await this.redis.connect();
      await this.redis
        .multi()
        .zadd("carrom:lb:global", eloRating, userId)
        .zadd(`carrom:lb:country:${countryCode.toUpperCase()}`, eloRating, userId)
        .exec();
    } catch {
      // Non-fatal: PostgreSQL index remains authoritative
    }
  }

  async getPlayer(userId: string): Promise<PlayerSnapshot | null> {
    const user = await this.prisma.user.findUnique({
      where: { id: userId },
      include: {
        profile: true,
        identities: true,
        cosmeticUnlocks: true,
        winChests: { where: { openedAt: null }, orderBy: { slotIndex: "asc" } },
        trickShotProgress: { orderBy: { levelId: "asc" } },
        dailyClaims: { orderBy: { claimedAt: "desc" }, take: 1 },
      },
    });
    if (!user || user.status !== "ACTIVE" || !user.profile) return null;

    const ledgerAgg = await this.prisma.walletLedger.groupBy({
      by: ["currency"],
      where: { userId },
      _sum: { deltaAmount: true },
    });
    let coins = 0;
    let freezes = 0;
    for (const row of ledgerAgg) {
      if (row.currency === "coins") coins = Math.max(0, row._sum.deltaAmount ?? 0);
      if (row.currency === "freezes") freezes = Math.max(0, row._sum.deltaAmount ?? 0);
    }

    const oauthIdentity =
      user.identities.find((i) => i.provider !== "guest") ?? user.identities[0];

    return {
      userId: user.id,
      role: user.role,
      status: user.status as "ACTIVE" | "SUSPENDED" | "DELETED",
      provider: oauthIdentity?.provider ?? "guest",
      emailMasked: oauthIdentity?.emailMasked ?? undefined,
      displayName: user.profile.displayName,
      countryCode: user.profile.countryCode,
      avatarUrl: user.profile.avatarUrl ?? undefined,
      avatarProvider: user.profile.avatarProvider ?? "default",
      playerLevel: user.profile.playerLevel,
      playerXp: user.profile.playerXp,
      eloRating: user.profile.eloRating,
      winStreak: user.profile.winStreak,
      bestWinStreak: user.profile.bestWinStreak,
      totalMatches: user.profile.totalMatches,
      totalWins: user.profile.totalWins,
      queensCovered: user.profile.queensCovered,
      coins,
      freezes,
      equippedStrikerId: user.profile.equippedStrikerId,
      equippedBoardId: user.profile.equippedBoardId,
      equippedPuckId: user.profile.equippedPuckId,
      equippedTrailId: user.profile.equippedTrailId,
      ownedCosmetics: [
        ...new Set([
          ...DEFAULT_OWNED_COSMETICS,
          ...user.cosmeticUnlocks.map((u) => u.cosmeticId),
        ]),
      ],
      activeTrials: { ...(this.activeTrials.get(user.id) ?? {}) },
      winChests: user.winChests.map((c) => ({
        id: c.id,
        slotIndex: c.slotIndex,
        rarity: c.rarity as ChestRarity,
        unlocksAt: c.unlocksAt.toISOString(),
        openedAt: c.openedAt ? c.openedAt.toISOString() : null,
      })),
      trickShotProgress: user.trickShotProgress.map((t) => ({
        levelId: t.levelId,
        stars: t.stars,
        bestShots: t.bestShots,
      })),
      dailyStreakDay: user.dailyClaims[0]?.streakDay ?? 0,
      lastDailyClaimUtc: user.dailyClaims[0]?.utcClaimDate ?? null,
    };
  }

  async isUserActive(userId: string): Promise<boolean> {
    const u = await this.prisma.user.findUnique({
      where: { id: userId },
      select: { status: true },
    });
    return Boolean(u && u.status === "ACTIVE");
  }

  async createOrLoadGuest(
    deviceKey: string,
    displayName?: string,
    countryCode?: string
  ): Promise<PlayerSnapshot> {
    const existing = await this.prisma.oAuthIdentity.findUnique({
      where: { provider_providerSubject: { provider: "guest", providerSubject: deviceKey } },
      select: { userId: true },
    });
    if (existing) {
      const snap = await this.getPlayer(existing.userId);
      if (snap) return snap;
    }

    const userId = crypto.randomUUID();
    const safeName = (displayName || `Striker_${userId.slice(0, 4).toUpperCase()}`)
      .trim()
      .slice(0, 32);
    const safeCountry = (countryCode || "US").toUpperCase().slice(0, 2);

    await this.prisma.$transaction(async (tx) => {
      await tx.user.create({
        data: {
          id: userId,
          status: "ACTIVE",
          role: "PLAYER",
          identities: {
            create: { provider: "guest", providerSubject: deviceKey },
          },
          profile: {
            create: { displayName: safeName, countryCode: safeCountry },
          },
          walletEntries: {
            createMany: {
              data: [
                {
                  currency: "coins",
                  deltaAmount: 500,
                  reason: "starter_grant",
                  idempotencyKey: `starter_coins_${userId}`,
                },
                {
                  currency: "freezes",
                  deltaAmount: 1,
                  reason: "starter_freeze",
                  idempotencyKey: `starter_freezes_${userId}`,
                },
              ],
            },
          },
          winChests: {
            create: {
              slotIndex: 0,
              rarity: "bronze",
              unlocksAt: new Date(Date.now() - 1000),
            },
          },
        },
      });
    });

    await this.syncLeaderboardCache(userId, safeCountry, 1200);
    return (await this.getPlayer(userId))!;
  }

  async saveRefreshToken(rec: {
    userId: string;
    familyId: string;
    tokenHash: string;
    deviceInfo?: string;
    expiresAt: Date;
  }): Promise<void> {
    await this.prisma.refreshToken.create({ data: rec });
  }

  async rotateRefreshToken(
    oldTokenHash: string,
    newTokenHash: string,
    newExpiresAt: Date
  ): Promise<{ userId: string; familyId: string } | null> {
    return this.prisma.$transaction(async (tx) => {
      const existing = await tx.refreshToken.findUnique({ where: { tokenHash: oldTokenHash } });
      if (!existing) return null;
      const now = new Date();
      if (existing.usedAt || existing.revokedAt) {
        await tx.refreshToken.updateMany({
          where: { familyId: existing.familyId, revokedAt: null },
          data: { revokedAt: now },
        });
        return null;
      }
      if (existing.expiresAt <= now) return null;
      const user = await tx.user.findUnique({
        where: { id: existing.userId },
        select: { status: true },
      });
      if (!user || user.status !== "ACTIVE") return null;

      await tx.refreshToken.update({
        where: { id: existing.id },
        data: { usedAt: now },
      });
      await tx.refreshToken.create({
        data: {
          userId: existing.userId,
          familyId: existing.familyId,
          tokenHash: newTokenHash,
          deviceInfo: existing.deviceInfo,
          expiresAt: newExpiresAt,
        },
      });
      return { userId: existing.userId, familyId: existing.familyId };
    });
  }

  async revokeAllRefreshTokens(userId: string): Promise<void> {
    await this.prisma.refreshToken.updateMany({
      where: { userId, revokedAt: null },
      data: { revokedAt: new Date() },
    });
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
    const existing = await this.prisma.oAuthIdentity.findUnique({
      where: { provider_providerSubject: { provider, providerSubject } },
      select: { userId: true },
    });
    if (existing && existing.userId !== userId) {
      if (avatarUrl || avatarProvider) {
        await this.prisma.carromProfile.update({
          where: { userId: existing.userId },
          data: {
            ...(avatarUrl ? { avatarUrl } : {}),
            ...(avatarProvider ? { avatarProvider } : {}),
          },
        }).catch(() => undefined);
      }
      const target = await this.getPlayer(existing.userId);
      if (target) return target;
    }

    await this.prisma.$transaction(async (tx) => {
      await tx.oAuthIdentity.upsert({
        where: { provider_providerSubject: { provider, providerSubject } },
        update: { emailMasked },
        create: { userId, provider, providerSubject, emailMasked },
      });
      if (displayName || avatarUrl || avatarProvider) {
        await tx.carromProfile.update({
          where: { userId },
          data: {
            ...(displayName ? { displayName: displayName.slice(0, 32) } : {}),
            ...(avatarUrl ? { avatarUrl } : {}),
            ...(avatarProvider ? { avatarProvider } : {}),
          },
        });
      }
      await tx.auditLog.create({
        data: {
          userId,
          action: "OAUTH_LINKED",
          entityType: "user",
          entityId: userId,
          metaJson: { provider, hasAvatar: Boolean(avatarUrl) },
        },
      });
    });

    return (await this.getPlayer(userId))!;
  }

  async unlockCosmetic(userId: string, cosmeticId: string): Promise<PlayerSnapshot> {
    const item = getCosmeticById(cosmeticId);
    if (!item) throw Object.assign(new Error("Cosmetic item not found."), { statusCode: 404 });

    await this.prisma.$transaction(async (tx) => {
      const profile = await tx.carromProfile.findUnique({ where: { userId } });
      if (!profile) throw Object.assign(new Error("Account not found."), { statusCode: 404 });

      const already = await tx.cosmeticUnlock.findUnique({
        where: { userId_cosmeticId: { userId, cosmeticId } },
      });
      if (already) return;

      if (profile.playerLevel < item.requiredLevel) {
        throw Object.assign(
          new Error(`Requires Player Level ${item.requiredLevel}.`),
          { statusCode: 403 }
        );
      }

      const agg = await tx.walletLedger.aggregate({
        where: { userId, currency: "coins" },
        _sum: { deltaAmount: true },
      });
      const coins = agg._sum.deltaAmount ?? 0;
      if (coins < item.coinCost) {
        throw Object.assign(new Error("Insufficient coins."), { statusCode: 400 });
      }

      if (item.coinCost > 0) {
        await tx.walletLedger.create({
          data: {
            userId,
            currency: "coins",
            deltaAmount: -item.coinCost,
            reason: `unlock_${item.id}`,
            idempotencyKey: `unlock_${item.id}`,
          },
        });
      }
      await tx.cosmeticUnlock.create({
        data: {
          userId,
          cosmeticId: item.id,
          category: item.category,
          unlockedAtLevel: profile.playerLevel,
        },
      });
    });

    return (await this.getPlayer(userId))!;
  }

  async equipCosmetic(userId: string, cosmeticId: string): Promise<PlayerSnapshot> {
    const item = getCosmeticById(cosmeticId);
    if (!item) throw Object.assign(new Error("Cosmetic item not found."), { statusCode: 404 });

    const snap = await this.getPlayer(userId);
    if (!snap) throw Object.assign(new Error("Account not found."), { statusCode: 404 });

    const trialExpiry = snap.activeTrials[item.id];
    const hasTrial = Boolean(trialExpiry && Date.parse(trialExpiry) > Date.now());
    if (!snap.ownedCosmetics.includes(item.id) && !hasTrial) {
      throw Object.assign(new Error("Cosmetic not unlocked."), { statusCode: 403 });
    }

    const field =
      item.category === "striker"
        ? { equippedStrikerId: item.id }
        : item.category === "board"
          ? { equippedBoardId: item.id }
          : item.category === "puck"
            ? { equippedPuckId: item.id }
            : { equippedTrailId: item.id };

    await this.prisma.carromProfile.update({ where: { userId }, data: field });
    return (await this.getPlayer(userId))!;
  }

  async activateCosmeticTrial(userId: string, cosmeticId: string): Promise<PlayerSnapshot> {
    const item = getCosmeticById(cosmeticId);
    if (!item) throw Object.assign(new Error("Cosmetic item not found."), { statusCode: 404 });
    const map = this.activeTrials.get(userId) ?? {};
    map[item.id] = new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString();
    this.activeTrials.set(userId, map);
    return this.equipCosmetic(userId, cosmeticId);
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
    const today = formatUtcDate(nowUtc);
    const result = await this.prisma.$transaction(async (tx) => {
      const existing = await tx.dailyRewardClaim.findUnique({
        where: { userId_utcClaimDate: { userId, utcClaimDate: today } },
      });
      if (existing) {
        throw Object.assign(new Error("Daily reward already claimed for today (UTC)."), {
          statusCode: 409,
        });
      }

      const lastClaim = await tx.dailyRewardClaim.findFirst({
        where: { userId },
        orderBy: { claimedAt: "desc" },
      });
      const freezeAgg = await tx.walletLedger.aggregate({
        where: { userId, currency: "freezes" },
        _sum: { deltaAmount: true },
      });
      const freezes = freezeAgg._sum.deltaAmount ?? 0;

      let freezeShieldUsed = false;
      let nextStreak = 1;
      if (lastClaim) {
        const gap = daysBetweenUtcDates(lastClaim.utcClaimDate, today);
        if (gap === 1) {
          nextStreak = (lastClaim.streakDay % 7) + 1;
        } else if (gap === 2 && freezes > 0) {
          await tx.walletLedger.create({
            data: {
              userId,
              currency: "freezes",
              deltaAmount: -1,
              reason: "daily_freeze_shield",
              idempotencyKey: `freeze_shield_${today}`,
            },
          });
          freezeShieldUsed = true;
          nextStreak = (lastClaim.streakDay % 7) + 1;
        }
      }

      const baseCoins = 100 + nextStreak * 40;
      const coinsAwarded = doubled ? baseCoins * 2 : baseCoins;
      const freezesAwarded = nextStreak === 7 ? 1 : 0;

      await tx.dailyRewardClaim.create({
        data: { userId, utcClaimDate: today, streakDay: nextStreak, doubled },
      });
      await tx.walletLedger.create({
        data: {
          userId,
          currency: "coins",
          deltaAmount: coinsAwarded,
          reason: "daily_reward",
          idempotencyKey: `daily_coins_${today}`,
        },
      });
      if (freezesAwarded > 0) {
        await tx.walletLedger.create({
          data: {
            userId,
            currency: "freezes",
            deltaAmount: freezesAwarded,
            reason: "daily_day7_freeze",
            idempotencyKey: `daily_freeze_${today}`,
          },
        });
      }

      return { coinsAwarded, freezesAwarded, streakDay: nextStreak, freezeShieldUsed };
    });

    return { snapshot: (await this.getPlayer(userId))!, ...result };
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
    const out = await this.prisma.$transaction(async (tx) => {
      const chest = await tx.winChest.findFirst({ where: { id: chestId, userId } });
      if (!chest) throw Object.assign(new Error("Win chest not found."), { statusCode: 404 });
      if (chest.openedAt) throw Object.assign(new Error("Win chest already opened."), { statusCode: 409 });
      if (!instantViaRewardedAd && chest.unlocksAt > new Date()) {
        throw Object.assign(new Error("Chest countdown still active."), { statusCode: 409 });
      }

      const rarity = chest.rarity as ChestRarity;
      const reward = CHEST_REWARDS[rarity];
      await tx.winChest.update({ where: { id: chest.id }, data: { openedAt: new Date() } });
      await tx.walletLedger.create({
        data: {
          userId,
          currency: "coins",
          deltaAmount: reward.coins,
          reason: `chest_${rarity}`,
          idempotencyKey: idempotencyKey || `chest_${chest.id}`,
        },
      });
      const prof = await tx.carromProfile.findUniqueOrThrow({ where: { userId } });
      const nextXp = prof.playerXp + reward.xp;
      await tx.carromProfile.update({
        where: { userId },
        data: { playerXp: nextXp, playerLevel: xpToLevel(nextXp) },
      });
      return { coinsAwarded: reward.coins, xpAwarded: reward.xp, rarity };
    });

    return { snapshot: (await this.getPlayer(userId))!, ...out };
  }

  async recordTrickShotCompletion(
    userId: string,
    levelId: number,
    stars: number,
    shotsUsed: number,
    coinReward: number
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number }> {
    const coinsAwarded = await this.prisma.$transaction(async (tx) => {
      const existing = await tx.trickShotProgress.findUnique({
        where: { userId_levelId: { userId, levelId } },
      });
      if (!existing) {
        await tx.trickShotProgress.create({
          data: { userId, levelId, stars, bestShots: shotsUsed },
        });
        await tx.walletLedger.create({
          data: {
            userId,
            currency: "coins",
            deltaAmount: coinReward,
            reason: `saga_lv_${levelId}`,
            idempotencyKey: `saga_first_${levelId}`,
          },
        });
        const prof = await tx.carromProfile.findUniqueOrThrow({ where: { userId } });
        const nextXp = prof.playerXp + 60;
        await tx.carromProfile.update({
          where: { userId },
          data: { playerXp: nextXp, playerLevel: xpToLevel(nextXp) },
        });
        return coinReward;
      }

      let awarded = 0;
      if (stars > existing.stars) {
        awarded = (stars - existing.stars) * 25;
        await tx.walletLedger.create({
          data: {
            userId,
            currency: "coins",
            deltaAmount: awarded,
            reason: `saga_lv_${levelId}_stars`,
            idempotencyKey: `saga_stars_${levelId}_${stars}`,
          },
        });
      }
      await tx.trickShotProgress.update({
        where: { userId_levelId: { userId, levelId } },
        data: {
          stars: Math.max(existing.stars, stars),
          bestShots: Math.min(existing.bestShots, shotsUsed),
          syncedAt: new Date(),
        },
      });
      return awarded;
    });

    return { snapshot: (await this.getPlayer(userId))!, coinsAwarded };
  }

  async settleMatch(input: MatchSettlementInput): Promise<MatchSettlementResult> {
    const perUser: MatchSettlementResult["perUser"] = {};
    const humans = input.participants.filter((p) => !p.isBot);

    await this.prisma.$transaction(async (tx) => {
      await tx.carromMatch.create({
        data: {
          id: input.matchId,
          mode: input.mode,
          format: input.format,
          roomCode: input.roomCode ?? null,
          matchSeed: input.matchSeed,
          winnerTeam: input.winnerTeam,
          finalStateHash: input.finalStateHash,
          totalShots: input.totalShots,
          finishedAt: new Date(),
        },
      });

      const profiles = await tx.carromProfile.findMany({
        where: { userId: { in: humans.map((h) => h.userId) } },
      });
      const byId = new Map(profiles.map((p) => [p.userId, p]));

      for (const part of humans) {
        const prof = byId.get(part.userId);
        if (!prof) continue;

        const won = part.team === input.winnerTeam;
        const eloDelta = input.antiFarmSuppressed ? 0 : won ? 24 : -18;
        const eloAfter = Math.max(400, prof.eloRating + eloDelta);
        const nextStreak = won ? prof.winStreak + 1 : 0;
        const coinsAwarded = won && !input.antiFarmSuppressed ? 250 + (part.queenCovered ? 50 : 0) : 0;
        const xpAwarded = input.antiFarmSuppressed ? 0 : won ? 90 : 30;
        const nextXp = prof.playerXp + xpAwarded;

        await tx.carromProfile.update({
          where: { userId: part.userId },
          data: {
            eloRating: eloAfter,
            totalMatches: { increment: 1 },
            totalWins: won ? { increment: 1 } : undefined,
            queensCovered: part.queenCovered ? { increment: 1 } : undefined,
            winStreak: nextStreak,
            bestWinStreak: Math.max(prof.bestWinStreak, nextStreak),
            playerXp: nextXp,
            playerLevel: xpToLevel(nextXp),
          },
        });

        await tx.carromMatchParticipant.create({
          data: {
            matchId: input.matchId,
            userId: part.userId,
            seat: part.seat,
            team: part.team,
            finalScore: part.finalScore,
            pocketsCount: part.pocketsCount,
            queenCovered: part.queenCovered,
            eloBefore: prof.eloRating,
            eloDelta,
          },
        });

        if (coinsAwarded > 0) {
          await tx.walletLedger.create({
            data: {
              userId: part.userId,
              currency: "coins",
              deltaAmount: coinsAwarded,
              reason: "match_win",
              idempotencyKey: `match_win_${input.matchId}_${part.userId}`,
            },
          });
        }

        let chestDropped: WinChestRecord | null = null;
        if (won && !input.antiFarmSuppressed) {
          const openChests = await tx.winChest.findMany({
            where: { userId: part.userId, openedAt: null },
            select: { slotIndex: true },
          });
          const used = new Set(openChests.map((c) => c.slotIndex));
          for (let slot = 0; slot < 4; slot++) {
            if (!used.has(slot)) {
              const rarity = pickChestRarity(prof.totalWins + 1);
              const unlocksAt = new Date(Date.now() + CHEST_DURATION_MS[rarity]);
              const created = await tx.winChest.create({
                data: { userId: part.userId, slotIndex: slot, rarity, unlocksAt },
              });
              chestDropped = {
                id: created.id,
                slotIndex: slot,
                rarity,
                unlocksAt: unlocksAt.toISOString(),
                openedAt: null,
              };
              break;
            }
          }
        }

        perUser[part.userId] = {
          eloBefore: prof.eloRating,
          eloDelta,
          eloAfter,
          coinsAwarded,
          xpAwarded,
          chestDropped,
          winStreak: nextStreak,
        };
      }
    });

    for (const part of humans) {
      const res = perUser[part.userId];
      if (!res) continue;
      const p = await this.prisma.carromProfile.findUnique({
        where: { userId: part.userId },
        select: { countryCode: true },
      });
      if (p) await this.syncLeaderboardCache(part.userId, p.countryCode, res.eloAfter);
    }

    return { perUser };
  }

  async getLeaderboard(params: {
    countryCode?: string;
    limit: number;
    offset: number;
  }): Promise<{ entries: LeaderboardEntry[]; total: number }> {
    const where = {
      user: { status: "ACTIVE" },
      ...(params.countryCode ? { countryCode: params.countryCode.toUpperCase() } : {}),
    };
    const [rows, total] = await Promise.all([
      this.prisma.carromProfile.findMany({
        where,
        orderBy: [{ eloRating: "desc" }, { userId: "asc" }],
        skip: params.offset,
        take: params.limit,
      }),
      this.prisma.carromProfile.count({ where }),
    ]);

    return {
      total,
      entries: rows.map((r, i) => ({
        rank: params.offset + i + 1,
        userId: r.userId,
        displayName: r.displayName,
        countryCode: r.countryCode,
        eloRating: r.eloRating,
        playerLevel: r.playerLevel,
        winStreak: r.winStreak,
        totalWins: r.totalWins,
        equippedStrikerId: r.equippedStrikerId,
      })),
    };
  }

  async exportUserData(userId: string): Promise<Record<string, unknown> | null> {
    const snap = await this.getPlayer(userId);
    if (!snap) return null;
    const ledger = await this.prisma.walletLedger.findMany({
      where: { userId },
      orderBy: { createdAt: "desc" },
      take: 250,
    });
    return { exportedAt: new Date().toISOString(), profile: snap, walletLedger: ledger };
  }

  async eraseUserAccount(userId: string): Promise<boolean> {
    const existing = await this.prisma.user.findUnique({ where: { id: userId } });
    if (!existing || existing.status === "DELETED") return false;

    await this.prisma.$transaction(async (tx) => {
      await tx.user.update({
        where: { id: userId },
        data: { status: "DELETED", deletedAt: new Date() },
      });
      await tx.carromProfile.updateMany({
        where: { userId },
        data: { displayName: "Deleted Player" },
      });
      await tx.oAuthIdentity.deleteMany({ where: { userId } });
      await tx.refreshToken.updateMany({
        where: { userId, revokedAt: null },
        data: { revokedAt: new Date() },
      });
      await tx.auditLog.create({
        data: {
          userId,
          action: "ACCOUNT_ERASED",
          entityType: "user",
          entityId: userId,
        },
      });
    });

    if (this.redis) {
      await this.redis.zrem("carrom:lb:global", userId).catch(() => undefined);
    }
    return true;
  }
}

export function createCarromStore(databaseUrl?: string, redisUrl?: string): ICarromStore {
  if (databaseUrl && databaseUrl.trim().length > 0) {
    return new PrismaCarromStore(databaseUrl, redisUrl);
  }
  return new InMemoryCarromStore();
}
