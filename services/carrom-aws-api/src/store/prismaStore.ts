import crypto from "node:crypto";
import { Prisma, PrismaClient } from "@prisma/client";
import Redis from "ioredis";
import { getClubStakeById } from "../lib/clubStakes.js";
import {
  DEFAULT_OWNED_COSMETICS,
  getCosmeticById,
} from "../lib/cosmeticsCatalog.js";
import {
  applyMatchMissionProgress,
  type ChestRarity,
  type ChestRuntimeOverride,
  type ClubRuntimeOverride,
  type CoinBucketRuntimeOverride,
  computeCoinBucketSnapshot,
  computeEloDelta,
  type CosmeticRuntimeOverride,
  createDefaultDailyMissions,
  type DailyQuestRuntimeOverride,
  type DailySpinResult,
  type DailyStreakRuntimeOverride,
  daysBetweenUtcDates,
  formatUtcDate,
  GOLDEN_KEY_VAULT_REWARD,
  GOLDEN_KEYS_FOR_VAULT,
  type ICarromStore,
  InMemoryCarromStore,
  type LeaderboardEntry,
  type LuckyWheelRuntimeOverride,
  type MatchSettlementInput,
  type MatchSettlementResult,
  MAX_REWARDED_SPINS_PER_DAY,
  parseDailyMissions,
  pickChestRarity,
  pickWeightedSpinSegment,
  type PlayerSnapshot,
  REWARDED_BONUS_CATALOG,
  type RewardedBonusResult,
  type RewardedBonusType,
  sanitizeEquippedAgainstTrials,
  SOCIAL_LINK_BONUS_COINS,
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
 * Enforces atomic `$transaction` boundaries with `SELECT ... FOR UPDATE` row locks,
 * append-only idempotent wallet ledger, persisted 24h cosmetic trials, AdMob SSV grants,
 * and Redis ZSET leaderboard caching with automatic PostgreSQL fallback.
 */
export class PrismaCarromStore implements ICarromStore {
  private readonly prisma: PrismaClient;
  private readonly redis: Redis | null;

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

  getRedisClient(): Redis | null {
    return this.redis;
  }

  getPrismaClient(): PrismaClient {
    return this.prisma;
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

  private async lockProfileRow(tx: Prisma.TransactionClient, userId: string): Promise<void> {
    await tx.$queryRaw`SELECT user_id FROM carrom_profiles WHERE user_id = ${userId}::uuid FOR UPDATE`;
  }

  private async getCoinsBalance(tx: Prisma.TransactionClient, userId: string): Promise<number> {
    const agg = await tx.walletLedger.aggregate({
      where: { userId, currency: "coins" },
      _sum: { deltaAmount: true },
    });
    return Math.max(0, agg._sum.deltaAmount ?? 0);
  }

  private async ensureRetentionState(
    tx: Prisma.TransactionClient,
    userId: string,
    nowUtc: Date = new Date()
  ) {
    const today = formatUtcDate(nowUtc);
    let state = await tx.playerRetentionState.findUnique({ where: { userId } });
    if (!state) {
      state = await tx.playerRetentionState.create({
        data: {
          userId,
          coinBucketStartedAt: nowUtc,
          goldenKeys: 0,
          socialLinkBonusClaimed: false,
          dailyMissionsUtcDate: today,
          missionsJson: createDefaultDailyMissions() as unknown as Prisma.InputJsonValue,
          rewardedCapsUtcDate: today,
          rewardedCapsJson: {} as Prisma.InputJsonValue,
        },
      });
    } else if (state.dailyMissionsUtcDate !== today || state.rewardedCapsUtcDate !== today) {
      state = await tx.playerRetentionState.update({
        where: { userId },
        data: {
          ...(state.dailyMissionsUtcDate !== today
            ? {
                dailyMissionsUtcDate: today,
                missionsJson: createDefaultDailyMissions() as unknown as Prisma.InputJsonValue,
              }
            : {}),
          ...(state.rewardedCapsUtcDate !== today
            ? {
                rewardedCapsUtcDate: today,
                rewardedCapsJson: {} as Prisma.InputJsonValue,
              }
            : {}),
        },
      });
    }
    return state;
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
    const now = new Date();
    const today = formatUtcDate(now);
    const user = await this.prisma.user.findUnique({
      where: { id: userId },
      include: {
        profile: true,
        identities: true,
        cosmeticUnlocks: true,
        cosmeticTrials: { where: { expiresAt: { gt: now } } },
        dailySpins: { where: { utcDate: today } },
        retentionState: true,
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

    const ownedCosmetics = [
      ...new Set([
        ...DEFAULT_OWNED_COSMETICS,
        ...user.cosmeticUnlocks.map((u) => u.cosmeticId),
      ]),
    ];

    const rawTrials: Record<string, string> = {};
    for (const t of user.cosmeticTrials) {
      rawTrials[t.cosmeticId] = t.expiresAt.toISOString();
    }

    const sanitized = sanitizeEquippedAgainstTrials(
      {
        equippedStrikerId: user.profile.equippedStrikerId,
        equippedBoardId: user.profile.equippedBoardId,
        equippedPuckId: user.profile.equippedPuckId,
        equippedTrailId: user.profile.equippedTrailId,
      },
      ownedCosmetics,
      rawTrials,
      now.getTime()
    );

    if (sanitized.changed) {
      await this.prisma.carromProfile
        .update({
          where: { userId },
          data: {
            equippedStrikerId: sanitized.equippedStrikerId,
            equippedBoardId: sanitized.equippedBoardId,
            equippedPuckId: sanitized.equippedPuckId,
            equippedTrailId: sanitized.equippedTrailId,
          },
        })
        .catch(() => undefined);
    }

    const linkedProviders = [
      ...new Set(user.identities.filter((i) => i.provider !== "guest").map((i) => i.provider)),
    ];
    const oauthIdentity =
      user.identities.find((i) => i.provider !== "guest") ?? user.identities[0];

    const freeUsed = user.dailySpins.filter((s) => !s.usedRewardedAd).length;
    const rewardedUsed = user.dailySpins.filter((s) => s.usedRewardedAd).length;
    const ret = user.retentionState;
    const bucketStarted = ret?.coinBucketStartedAt ?? now;
    const missions =
      ret && ret.dailyMissionsUtcDate === today
        ? parseDailyMissions(ret.missionsJson)
        : createDefaultDailyMissions();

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
      equippedStrikerId: sanitized.equippedStrikerId,
      equippedBoardId: sanitized.equippedBoardId,
      equippedPuckId: sanitized.equippedPuckId,
      equippedTrailId: sanitized.equippedTrailId,
      ownedCosmetics,
      activeTrials: sanitized.activeTrials,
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
      goldenKeys: ret?.goldenKeys ?? 0,
      socialLinkBonusClaimed: ret?.socialLinkBonusClaimed ?? false,
      linkedProviders,
      dailyMissions: missions,
      freeSpinsRemainingToday: Math.max(0, 1 - freeUsed),
      rewardedSpinsRemainingToday: Math.max(0, MAX_REWARDED_SPINS_PER_DAY - rewardedUsed),
      coinBucket: computeCoinBucketSnapshot(bucketStarted, now),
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
    const loadExistingGuest = async (): Promise<PlayerSnapshot | null> => {
      const existing = await this.prisma.oAuthIdentity.findUnique({
        where: { provider_providerSubject: { provider: "guest", providerSubject: deviceKey } },
        include: {
          user: {
            include: {
              identities: { select: { provider: true } },
            },
          },
        },
      });
      if (!existing?.user) return null;
      if (existing.user.status === "SUSPENDED") {
        throw Object.assign(new Error("Account is suspended."), {
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
        });
      }
      if (existing.user.status === "ACTIVE") {
        const hasOAuth = existing.user.identities.some((i) => i.provider !== "guest");
        if (hasOAuth) {
          throw Object.assign(
            new Error("This account is protected by social login. Please sign in with your linked provider."),
            { statusCode: 403, code: "ACCOUNT_REQUIRES_OAUTH" }
          );
        }
        const snap = await this.getPlayer(existing.userId);
        if (snap) return snap;
      }
      return null;
    };

    const existingSnap = await loadExistingGuest();
    if (existingSnap) return existingSnap;

    const userId = crypto.randomUUID();
    const safeName = (displayName || `Striker_${userId.slice(0, 4).toUpperCase()}`)
      .trim()
      .slice(0, 32);
    const safeCountry = (countryCode || "US").toUpperCase().slice(0, 2);
    const now = new Date();
    const today = formatUtcDate(now);

    try {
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
            retentionState: {
              create: {
                coinBucketStartedAt: now,
                goldenKeys: 0,
                socialLinkBonusClaimed: false,
                dailyMissionsUtcDate: today,
                missionsJson: createDefaultDailyMissions() as unknown as Prisma.InputJsonValue,
                rewardedCapsUtcDate: today,
                rewardedCapsJson: {} as Prisma.InputJsonValue,
              },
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
                unlocksAt: new Date(now.getTime() - 1000),
              },
            },
          },
        });
      });
    } catch (err) {
      // Idempotent concurrency recovery when two startup requests race to create the same guest deviceKey.
      if (
        typeof err === "object" &&
        err !== null &&
        "code" in err &&
        (err as { code?: unknown }).code === "P2002"
      ) {
        const raced = await loadExistingGuest();
        if (raced) return raced;
      }
      throw err;
    }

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
      include: { user: { select: { status: true } } },
    });
    if (existing && existing.userId !== userId) {
      if (existing.user?.status === "SUSPENDED") {
        throw Object.assign(new Error("Account is suspended."), {
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
        });
      }
      if (avatarUrl || avatarProvider) {
        await this.prisma.carromProfile
          .update({
            where: { userId: existing.userId },
            data: {
              ...(avatarUrl ? { avatarUrl } : {}),
              ...(avatarProvider ? { avatarProvider } : {}),
            },
          })
          .catch(() => undefined);
      }
      const target = await this.getPlayer(existing.userId);
      if (target) return target;
    }

    await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);

      await tx.oAuthIdentity.upsert({
        where: { provider_providerSubject: { provider, providerSubject } },
        update: { emailMasked },
        create: { userId, provider, providerSubject, emailMasked },
      });
      if (displayName || avatarUrl || avatarProvider) {
        const curProfile = await tx.carromProfile.findUnique({ where: { userId } });
        const shouldRename =
          Boolean(displayName) && Boolean(curProfile?.displayName.startsWith("Striker_"));
        await tx.carromProfile.update({
          where: { userId },
          data: {
            ...(shouldRename && displayName ? { displayName: displayName.slice(0, 32) } : {}),
            ...(avatarUrl ? { avatarUrl } : {}),
            ...(avatarProvider ? { avatarProvider } : {}),
          },
        });
      }

      const ret = await this.ensureRetentionState(tx, userId);
      if (!ret.socialLinkBonusClaimed) {
        await tx.walletLedger.createMany({
          data: [
            {
              userId,
              currency: "coins",
              deltaAmount: SOCIAL_LINK_BONUS_COINS,
              reason: "social_link_bonus",
              idempotencyKey: "social_link_bonus",
            },
          ],
          skipDuplicates: true,
        });
        await tx.playerRetentionState.update({
          where: { userId },
          data: { socialLinkBonusClaimed: true },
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

  async signInWithOAuthIdentity(
    provider: "google" | "apple" | "facebook" | "snapchat",
    providerSubject: string,
    emailMasked?: string,
    displayName?: string,
    avatarUrl?: string,
    avatarProvider?: string,
    countryCode?: string
  ): Promise<PlayerSnapshot> {
    const loadExistingOAuth = async (): Promise<PlayerSnapshot | null> => {
      const existing = await this.prisma.oAuthIdentity.findUnique({
        where: { provider_providerSubject: { provider, providerSubject } },
        include: { user: { select: { status: true } } },
      });
      if (!existing?.user) return null;
      if (existing.user.status === "SUSPENDED") {
        throw Object.assign(new Error("Account is suspended."), {
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
        });
      }
      if (existing.user.status !== "ACTIVE") return null;

      if (emailMasked) {
        await this.prisma.oAuthIdentity
          .update({
            where: { provider_providerSubject: { provider, providerSubject } },
            data: { emailMasked },
          })
          .catch(() => undefined);
      }
      if (avatarUrl || avatarProvider) {
        await this.prisma.carromProfile
          .update({
            where: { userId: existing.userId },
            data: {
              ...(avatarUrl ? { avatarUrl } : {}),
              ...(avatarProvider ? { avatarProvider } : {}),
            },
          })
          .catch(() => undefined);
      }
      return this.getPlayer(existing.userId);
    };

    const existingSnap = await loadExistingOAuth();
    if (existingSnap) return existingSnap;

    const userId = crypto.randomUUID();
    const safeName = (displayName || `Striker_${userId.slice(0, 4).toUpperCase()}`)
      .trim()
      .slice(0, 32);
    const safeCountry = (countryCode || "US").toUpperCase().slice(0, 2);
    const now = new Date();
    const today = formatUtcDate(now);

    try {
      await this.prisma.$transaction(async (tx) => {
        await tx.user.create({
          data: {
            id: userId,
            status: "ACTIVE",
            role: "PLAYER",
            identities: {
              create: { provider, providerSubject, emailMasked },
            },
            profile: {
              create: {
                displayName: safeName,
                countryCode: safeCountry,
                avatarUrl: avatarUrl ?? null,
                avatarProvider: avatarProvider ?? provider,
              },
            },
            retentionState: {
              create: {
                coinBucketStartedAt: now,
                goldenKeys: 0,
                socialLinkBonusClaimed: true,
                dailyMissionsUtcDate: today,
                missionsJson: createDefaultDailyMissions() as unknown as Prisma.InputJsonValue,
                rewardedCapsUtcDate: today,
                rewardedCapsJson: {} as Prisma.InputJsonValue,
              },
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
                    currency: "coins",
                    deltaAmount: SOCIAL_LINK_BONUS_COINS,
                    reason: "social_link_bonus",
                    idempotencyKey: "social_link_bonus",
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
                unlocksAt: new Date(now.getTime() - 1000),
              },
            },
            auditLogs: {
              create: {
                action: "OAUTH_SIGNIN_CREATED",
                entityType: "user",
                entityId: userId,
                metaJson: { provider, hasAvatar: Boolean(avatarUrl) },
              },
            },
          },
        });
      });
    } catch (err) {
      if (
        typeof err === "object" &&
        err !== null &&
        "code" in err &&
        (err as { code?: unknown }).code === "P2002"
      ) {
        const raced = await loadExistingOAuth();
        if (raced) return raced;
      }
      throw err;
    }

    await this.syncLeaderboardCache(userId, safeCountry, 1200);
    return (await this.getPlayer(userId))!;
  }

  async unlockCosmetic(
    userId: string,
    cosmeticId: string,
    override?: CosmeticRuntimeOverride
  ): Promise<PlayerSnapshot> {
    const item = getCosmeticById(cosmeticId);
    if (!item) throw Object.assign(new Error("Cosmetic item not found."), { statusCode: 404 });
    if (override && override.enabled === false) {
      throw Object.assign(new Error("This item is currently unavailable in the Armory."), {
        statusCode: 403,
        code: "ITEM_DISABLED",
      });
    }
    const requiredLevel = override?.requiredLevel ?? item.requiredLevel;
    const coinCost = override?.coinCost ?? item.coinCost;

    await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);
      const profile = await tx.carromProfile.findUnique({ where: { userId } });
      if (!profile) throw Object.assign(new Error("Account not found."), { statusCode: 404 });

      const already = await tx.cosmeticUnlock.findUnique({
        where: { userId_cosmeticId: { userId, cosmeticId } },
      });
      if (already) return;

      if (profile.playerLevel < requiredLevel) {
        throw Object.assign(
          new Error(`Requires Player Level ${requiredLevel}.`),
          { statusCode: 403 }
        );
      }

      const coins = await this.getCoinsBalance(tx, userId);
      if (coins < coinCost) {
        throw Object.assign(new Error("Insufficient coins."), { statusCode: 400 });
      }

      if (coinCost > 0) {
        await tx.walletLedger.create({
          data: {
            userId,
            currency: "coins",
            deltaAmount: -coinCost,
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

  async activateCosmeticTrial(
    userId: string,
    cosmeticId: string,
    override?: CosmeticRuntimeOverride
  ): Promise<PlayerSnapshot> {
    const item = getCosmeticById(cosmeticId);
    if (!item) throw Object.assign(new Error("Cosmetic item not found."), { statusCode: 404 });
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

    const expiresAt = new Date(Date.now() + 24 * 60 * 60 * 1000);
    await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);
      const profile = await tx.carromProfile.findUnique({ where: { userId } });
      if (!profile) throw Object.assign(new Error("Account not found."), { statusCode: 404 });

      await tx.cosmeticTrial.upsert({
        where: { userId_cosmeticId: { userId, cosmeticId: item.id } },
        update: { expiresAt, category: item.category },
        create: { userId, cosmeticId: item.id, category: item.category, expiresAt },
      });

      const field =
        item.category === "striker"
          ? { equippedStrikerId: item.id }
          : item.category === "board"
            ? { equippedBoardId: item.id }
            : item.category === "puck"
              ? { equippedPuckId: item.id }
              : { equippedTrailId: item.id };
      await tx.carromProfile.update({ where: { userId }, data: field });
    });

    return (await this.getPlayer(userId))!;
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
    if (doubled && override && override.allow2xRewarded === false) {
      throw Object.assign(new Error("2X daily streak bonus is currently disabled."), {
        statusCode: 403,
        code: "DAILY_2X_DISABLED",
      });
    }
    const today = formatUtcDate(nowUtc);
    const result = await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);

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

      const dayCfg = override?.days?.find((d) => d.day === nextStreak);
      const baseCoins = dayCfg ? dayCfg.coins : 100 + nextStreak * 40;
      const coinsAwarded = doubled ? baseCoins * 2 : baseCoins;
      const freezesAwarded = dayCfg ? dayCfg.freezes : nextStreak === 7 ? 1 : 0;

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
    _idempotencyKey?: string,
    override?: ChestRuntimeOverride
  ): Promise<{
    snapshot: PlayerSnapshot;
    coinsAwarded: number;
    xpAwarded: number;
    rarity: ChestRarity;
  }> {
    const out = await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);

      const chest = await tx.winChest.findFirst({ where: { id: chestId, userId } });
      if (!chest) throw Object.assign(new Error("Win chest not found."), { statusCode: 404 });
      if (chest.openedAt) throw Object.assign(new Error("Win chest already opened."), { statusCode: 409 });
      if (!instantViaRewardedAd && chest.unlocksAt > new Date()) {
        throw Object.assign(new Error("Chest countdown still active."), { statusCode: 409 });
      }

      const rarity = chest.rarity as ChestRarity;
      const reward = override?.rarities?.[rarity] ?? CHEST_REWARDS[rarity];
      await tx.winChest.update({ where: { id: chest.id }, data: { openedAt: new Date() } });
      // Server-derived deterministic idempotency key (never trust client-supplied key!)
      await tx.walletLedger.create({
        data: {
          userId,
          currency: "coins",
          deltaAmount: reward.coins,
          reason: `chest_${rarity}`,
          idempotencyKey: `chest_claim_${chest.id}`,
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
      await this.lockProfileRow(tx, userId);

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

      // Zero coin farming on replays/star upgrades; only update personal best stars & shots
      await tx.trickShotProgress.update({
        where: { userId_levelId: { userId, levelId } },
        data: {
          stars: Math.max(existing.stars, stars),
          bestShots: Math.min(existing.bestShots, shotsUsed),
          syncedAt: new Date(),
        },
      });
      return 0;
    });

    return { snapshot: (await this.getPlayer(userId))!, coinsAwarded };
  }

  async settleMatch(input: MatchSettlementInput): Promise<MatchSettlementResult> {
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

    await this.prisma.$transaction(async (tx) => {
      // Lock all human profiles in deterministic lexicographical order to prevent deadlocks
      const sortedIds = [...new Set(humans.map((h) => h.userId))].sort();
      for (const uid of sortedIds) {
        await this.lockProfileRow(tx, uid);
      }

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
          finishedAt: now,
        },
      });

      const profiles = await tx.carromProfile.findMany({
        where: { userId: { in: sortedIds } },
      });
      const byId = new Map(profiles.map((p) => [p.userId, p]));

      for (const part of humans) {
        const prof = byId.get(part.userId);
        if (!prof) continue;

        const opps = input.participants.filter((p) => p.team !== part.team);
        const oppElo =
          opps.length > 0
            ? opps.reduce((acc, p) => acc + (byId.get(p.userId)?.eloRating ?? 1200), 0) / opps.length
            : 1200;
        const won = part.team === input.winnerTeam;
        const suppressRanked = input.antiFarmSuppressed || !isRanked;
        const eloDelta = computeEloDelta(prof.eloRating, oppElo, won, suppressRanked);
        const eloAfter = Math.max(400, prof.eloRating + eloDelta);
        const nextStreak = isRanked ? (won ? prof.winStreak + 1 : 0) : prof.winStreak;
        const xpPerLevel = input.xpRules?.xpPerLevel ?? 250;
        const winXp = input.format === "2v2" ? (input.xpRules?.online2v2Win ?? 90) : (input.xpRules?.online1v1Win ?? 90);
        const lossXp = input.xpRules?.onlineLoss ?? 30;
        const coinsAwarded =
          won && !suppressRanked ? basePrize + (part.queenCovered ? 50 : 0) : 0;
        const xpAwarded = input.antiFarmSuppressed
          ? 0
          : won
            ? isRanked
              ? winXp + (part.queenCovered ? 25 : 0)
              : 30
            : isRanked
              ? lossXp
              : 10;
        const nextXp = prof.playerXp + xpAwarded;

        await tx.carromProfile.update({
          where: { userId: part.userId },
          data: {
            eloRating: eloAfter,
            totalMatches: { increment: 1 },
            totalWins: won && isRanked ? { increment: 1 } : undefined,
            queensCovered: part.queenCovered ? { increment: 1 } : undefined,
            winStreak: nextStreak,
            bestWinStreak: Math.max(prof.bestWinStreak, nextStreak),
            playerXp: nextXp,
            playerLevel: xpToLevel(nextXp, xpPerLevel),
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

        if (!input.antiFarmSuppressed) {
          const ret = await this.ensureRetentionState(tx, part.userId, now);
          const updatedMissions = applyMatchMissionProgress(
            parseDailyMissions(ret.missionsJson),
            part.pocketsCount,
            part.queenCovered,
            won && isRanked
          );
          const winsPerKey = Math.max(1, input.chestConfig?.winsPerGoldenKey ?? 1);
          const grantKey = won && !suppressRanked && (prof.totalWins + 1) % winsPerKey === 0;
          await tx.playerRetentionState.update({
            where: { userId: part.userId },
            data: {
              goldenKeys: grantKey ? { increment: 1 } : undefined,
              missionsJson: updatedMissions as unknown as Prisma.InputJsonValue,
            },
          });
        }

        let chestDropped: WinChestRecord | null = null;
        if (won && !suppressRanked) {
          const chestSlots = Math.max(1, Math.min(6, input.chestConfig?.slots ?? 4));
          const openChests = await tx.winChest.findMany({
            where: { userId: part.userId, openedAt: null },
            select: { slotIndex: true },
          });
          const used = new Set(openChests.map((c) => c.slotIndex));
          for (let slot = 0; slot < chestSlots; slot++) {
            if (!used.has(slot)) {
              const rarity = pickChestRarity(prof.totalWins + 1);
              const durationMs = input.chestConfig?.rarities?.[rarity]
                ? Math.max(60_000, input.chestConfig.rarities[rarity]!.unlockMinutes * 60_000)
                : CHEST_DURATION_MS[rarity];
              const unlocksAt = new Date(now.getTime() + durationMs);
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
    const existing = await this.prisma.user.findUnique({
      where: { id: userId },
      include: { profile: { select: { countryCode: true } } },
    });
    if (!existing || existing.status === "DELETED") return false;

    const countryCode = existing.profile?.countryCode?.toUpperCase();

    await this.prisma.$transaction(async (tx) => {
      await tx.user.update({
        where: { id: userId },
        data: { status: "DELETED", deletedAt: new Date() },
      });
      await tx.carromProfile.updateMany({
        where: { userId },
        data: {
          displayName: "Deleted Player",
          avatarUrl: null,
          avatarProvider: "default",
        },
      });
      await tx.oAuthIdentity.deleteMany({ where: { userId } });
      await tx.cosmeticTrial.deleteMany({ where: { userId } });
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
      const pipeline = this.redis.multi().zrem("carrom:lb:global", userId);
      if (countryCode) {
        pipeline.zrem(`carrom:lb:country:${countryCode}`, userId);
      }
      await pipeline.exec().catch(() => undefined);
    }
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
    const baseClub = getClubStakeById(clubId);
    const clubName = clubOverride?.name ?? baseClub.name;
    const unlockLevel = clubOverride?.unlockLevel ?? baseClub.unlockLevel;
    const entryCoins = clubOverride?.entryCoins ?? baseClub.entryCoins;
    if (clubOverride && clubOverride.enabled === false) {
      return { ok: false, code: "CLUB_DISABLED", message: `${clubName} is temporarily closed.` };
    }
    const txOut = await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);
      const profile = await tx.carromProfile.findUnique({ where: { userId } });
      if (!profile) {
        return { ok: false as const, code: "ACCOUNT_NOT_FOUND", message: "Account not found." };
      }
      if (profile.playerLevel < unlockLevel) {
        return {
          ok: false as const,
          code: "CLUB_LEVEL_LOCKED",
          message: `${clubName} unlocks at Level ${unlockLevel}.`,
        };
      }
      const coins = await this.getCoinsBalance(tx, userId);
      if (coins < entryCoins) {
        return {
          ok: false as const,
          code: "INSUFFICIENT_COINS",
          message: `Requires ${entryCoins} coins to enter ${clubName}.`,
        };
      }
      if (entryCoins > 0) {
        await tx.walletLedger.createMany({
          data: [
            {
              userId,
              currency: "coins",
              deltaAmount: -entryCoins,
              reason: `club_entry_${baseClub.id}`,
              idempotencyKey: `entry_${matchRef}_${userId}`,
            },
          ],
          skipDuplicates: true,
        });
      }
      return { ok: true as const, entryCoins };
    });

    if (!txOut.ok) return txOut;
    return { ok: true, entryCoins: txOut.entryCoins, snapshot: (await this.getPlayer(userId))! };
  }

  async refundMatchEntry(userId: string, entryCoins: number, matchRef: string): Promise<void> {
    if (entryCoins <= 0) return;
    await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);
      await tx.walletLedger.createMany({
        data: [
          {
            userId,
            currency: "coins",
            deltaAmount: entryCoins,
            reason: "club_entry_refund",
            idempotencyKey: `refund_${matchRef}_${userId}`,
          },
        ],
        skipDuplicates: true,
      });
    });
  }

  async debitTableGift(
    userId: string,
    giftId: string,
    coinCost: number,
    txRef: string
  ): Promise<boolean> {
    if (coinCost <= 0) return true;
    return this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);
      const coins = await this.getCoinsBalance(tx, userId);
      if (coins < coinCost) return false;
      await tx.walletLedger.createMany({
        data: [
          {
            userId,
            currency: "coins",
            deltaAmount: -coinCost,
            reason: `gift_${giftId}`,
            idempotencyKey: `gift_${txRef}`,
          },
        ],
        skipDuplicates: true,
      });
      return true;
    });
  }

  async spinLuckyWheel(
    userId: string,
    usedRewardedAd: boolean,
    nowUtc: Date = new Date(),
    override?: LuckyWheelRuntimeOverride
  ): Promise<DailySpinResult> {
    const maxFreeSpins = Math.max(0, override?.freeSpinsPerDay ?? 1);
    const maxRewardedSpins = Math.max(0, override?.maxRewardedSpinsPerDay ?? MAX_REWARDED_SPINS_PER_DAY);
    const today = formatUtcDate(nowUtc);
    const out = await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);
      const existing = await tx.dailySpinRecord.findMany({
        where: { userId, utcDate: today },
      });
      const freeUsed = existing.filter((s) => !s.usedRewardedAd).length;
      const rewardedUsed = existing.filter((s) => s.usedRewardedAd).length;

      if (!usedRewardedAd) {
        if (freeUsed >= maxFreeSpins) {
          throw Object.assign(new Error("Daily free spin already used (UTC)."), {
            statusCode: 409,
            code: "FREE_SPIN_USED",
          });
        }
      } else {
        if (rewardedUsed >= maxRewardedSpins) {
          throw Object.assign(new Error("Daily bonus spins exhausted (UTC)."), {
            statusCode: 409,
            code: "REWARDED_SPINS_EXHAUSTED",
          });
        }
      }

      const spinIndex = existing.length + 1;
      const seg = pickWeightedSpinSegment(override?.slices);

      await tx.dailySpinRecord.create({
        data: {
          userId,
          utcDate: today,
          spinIndex,
          usedRewardedAd,
          segmentIndex: seg.index,
          coinsAwarded: seg.coins,
          keysAwarded: seg.keys,
        },
      });

      if (seg.coins > 0) {
        await tx.walletLedger.create({
          data: {
            userId,
            currency: "coins",
            deltaAmount: seg.coins,
            reason: "lucky_spin",
            idempotencyKey: `spin_${today}_${spinIndex}`,
          },
        });
      }

      if (seg.keys > 0) {
        await this.ensureRetentionState(tx, userId, nowUtc);
        await tx.playerRetentionState.update({
          where: { userId },
          data: { goldenKeys: { increment: seg.keys } },
        });
      }

      return {
        segmentIndex: seg.index,
        segmentLabel: seg.label,
        coinsAwarded: seg.coins,
        keysAwarded: seg.keys,
        usedRewardedAd,
        freeSpinsRemaining: Math.max(0, maxFreeSpins - (freeUsed + (usedRewardedAd ? 0 : 1))),
        rewardedSpinsRemaining: Math.max(
          0,
          maxRewardedSpins - (rewardedUsed + (usedRewardedAd ? 1 : 0))
        ),
      };
    });

    return { ...out, snapshot: (await this.getPlayer(userId))! };
  }

  async claimCoinBucket(
    userId: string,
    doubled: boolean,
    nowUtc: Date = new Date(),
    override?: CoinBucketRuntimeOverride
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number; doubled: boolean }> {
    const coinsAwarded = await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);
      const [ret, prof] = await Promise.all([
        this.ensureRetentionState(tx, userId, nowUtc),
        tx.carromProfile.findUniqueOrThrow({ where: { userId }, select: { playerLevel: true } }),
      ]);
      const snap = computeCoinBucketSnapshot(ret.coinBucketStartedAt, nowUtc, override, prof.playerLevel);
      if (snap.accumulatedCoins < 1) {
        throw Object.assign(new Error("Coin bucket has no coins ready yet."), {
          statusCode: 409,
          code: "BUCKET_EMPTY",
        });
      }

      const mult = Math.max(1, override?.rewardedMultiplier ?? 2);
      const award = doubled ? Math.round(snap.accumulatedCoins * mult) : snap.accumulatedCoins;
      await tx.walletLedger.create({
        data: {
          userId,
          currency: "coins",
          deltaAmount: award,
          reason: doubled ? "coin_bucket_2x" : "coin_bucket",
          idempotencyKey: `bucket_${ret.coinBucketStartedAt.getTime()}`,
        },
      });
      await tx.playerRetentionState.update({
        where: { userId },
        data: { coinBucketStartedAt: nowUtc },
      });
      return award;
    });

    return { snapshot: (await this.getPlayer(userId))!, coinsAwarded, doubled };
  }

  async openGoldenKeyVault(
    userId: string,
    override?: ChestRuntimeOverride
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number; xpAwarded: number }> {
    const keyCost = Math.max(1, override?.vaultKeyCost ?? GOLDEN_KEYS_FOR_VAULT);
    const rewardCoins = Math.max(0, override?.vaultRewardCoins ?? GOLDEN_KEY_VAULT_REWARD.coins);
    const rewardXp = Math.max(0, override?.vaultRewardXp ?? GOLDEN_KEY_VAULT_REWARD.xp);
    await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);
      const ret = await this.ensureRetentionState(tx, userId);
      if (ret.goldenKeys < keyCost) {
        throw Object.assign(
          new Error(`Need ${keyCost} Golden Keys to open the Royal Vault.`),
          { statusCode: 409, code: "INSUFFICIENT_GOLDEN_KEYS" }
        );
      }

      await tx.playerRetentionState.update({
        where: { userId },
        data: { goldenKeys: { decrement: keyCost } },
      });
      await tx.walletLedger.create({
        data: {
          userId,
          currency: "coins",
          deltaAmount: rewardCoins,
          reason: "golden_key_vault",
          idempotencyKey: `vault_${Date.now()}_${crypto.randomUUID().slice(0, 8)}`,
        },
      });
      const prof = await tx.carromProfile.findUniqueOrThrow({ where: { userId } });
      const nextXp = prof.playerXp + rewardXp;
      await tx.carromProfile.update({
        where: { userId },
        data: { playerXp: nextXp, playerLevel: xpToLevel(nextXp) },
      });
    });

    return {
      snapshot: (await this.getPlayer(userId))!,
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
    const ov = questOverrides?.find((q) => q.id === missionId);
    if (ov && !ov.enabled) {
      throw Object.assign(new Error("This daily quest is currently disabled."), {
        statusCode: 403,
        code: "MISSION_DISABLED",
      });
    }
    const today = formatUtcDate(nowUtc);
    const coinsAwarded = await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);
      const ret = await this.ensureRetentionState(tx, userId, nowUtc);
      const missions = parseDailyMissions(ret.missionsJson);
      const target = missions.find((m) => m.id === missionId);
      if (!target) throw Object.assign(new Error("Daily mission not found."), { statusCode: 404 });
      if (target.claimed) throw Object.assign(new Error("Daily mission already claimed."), { statusCode: 409 });
      const effectiveTarget = ov?.target ?? target.target;
      const effectiveReward = ov?.rewardCoins ?? target.rewardCoins;
      if (target.progress < effectiveTarget) {
        throw Object.assign(new Error("Daily mission is not complete yet."), {
          statusCode: 409,
          code: "MISSION_INCOMPLETE",
        });
      }

      target.claimed = true;
      await tx.playerRetentionState.update({
        where: { userId },
        data: { missionsJson: missions as unknown as Prisma.InputJsonValue },
      });
      await tx.walletLedger.create({
        data: {
          userId,
          currency: "coins",
          deltaAmount: effectiveReward,
          reason: `daily_mission_${target.id}`,
          idempotencyKey: `mission_${today}_${target.id}`,
        },
      });
      return effectiveReward;
    });

    return { snapshot: (await this.getPlayer(userId))!, coinsAwarded, missionId };
  }

  async doubleMatchReward(
    userId: string,
    matchId: string
  ): Promise<{ snapshot: PlayerSnapshot; coinsAwarded: number }> {
    const coinsAwarded = await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);

      const winEntry = await tx.walletLedger.findUnique({
        where: { userId_idempotencyKey: { userId, idempotencyKey: `match_win_${matchId}_${userId}` } },
      });
      if (!winEntry || winEntry.deltaAmount <= 0) {
        throw Object.assign(new Error("No eligible won match reward found to double."), {
          statusCode: 404,
        });
      }

      const dupKey = `match_2x_${matchId}_${userId}`;
      const existingDouble = await tx.walletLedger.findUnique({
        where: { userId_idempotencyKey: { userId, idempotencyKey: dupKey } },
      });
      if (existingDouble) {
        throw Object.assign(new Error("Match reward was already doubled."), { statusCode: 409 });
      }

      const bonusCoins = Math.min(winEntry.deltaAmount, 1000);
      await tx.walletLedger.create({
        data: {
          userId,
          currency: "coins",
          deltaAmount: bonusCoins,
          reason: "match_win_2x_ad",
          idempotencyKey: dupKey,
        },
      });
      return bonusCoins;
    });

    return { snapshot: (await this.getPlayer(userId))!, coinsAwarded };
  }

  async recordAdMobSsvGrant(grant: {
    transactionId: string;
    userId: string;
    adUnit: string;
    rewardType: string;
    rewardAmount: number;
  }): Promise<boolean> {
    const res = await this.prisma.adMobSsvGrant.createMany({
      data: [
        {
          transactionId: grant.transactionId,
          userId: grant.userId,
          adUnit: grant.adUnit,
          rewardType: grant.rewardType,
          rewardAmount: grant.rewardAmount,
        },
      ],
      skipDuplicates: true,
    });
    return res.count > 0;
  }

  async consumeAdMobRewardOrCap(
    userId: string,
    rewardType: string,
    enforceSsv: boolean,
    dailyCap: number,
    nowUtc: Date = new Date()
  ): Promise<{ ok: true; verifiedViaSsv: boolean } | { ok: false; code: string; message: string }> {
    return this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);
      const ret = await this.ensureRetentionState(tx, userId, nowUtc);
      const caps =
        ret.rewardedCapsJson && typeof ret.rewardedCapsJson === "object" && !Array.isArray(ret.rewardedCapsJson)
          ? { ...(ret.rewardedCapsJson as Record<string, number>) }
          : {};
      const used = Number(caps[rewardType] ?? 0);

      if (used >= dailyCap) {
        return {
          ok: false as const,
          code: "REWARDED_DAILY_CAP",
          message: `Daily rewarded limit reached for ${rewardType} (${dailyCap}/day UTC).`,
        };
      }

      const minValid = new Date(nowUtc.getTime() - 15 * 60 * 1000);
      const grant = await tx.adMobSsvGrant.findFirst({
        where: {
          userId,
          consumedAt: null,
          verifiedAt: { gte: minValid },
          rewardType: { in: [rewardType, "rewarded_any"] },
        },
        orderBy: { verifiedAt: "asc" },
      });

      if (grant) {
        await tx.adMobSsvGrant.update({
          where: { transactionId: grant.transactionId },
          data: { consumedAt: nowUtc },
        });
        caps[rewardType] = used + 1;
        await tx.playerRetentionState.update({
          where: { userId },
          data: { rewardedCapsJson: caps as unknown as Prisma.InputJsonValue },
        });
        return { ok: true as const, verifiedViaSsv: true };
      }

      if (enforceSsv) {
        return {
          ok: false as const,
          code: "ADMOB_SSV_REQUIRED",
          message: "Verified AdMob rewarded completion required.",
        };
      }

      caps[rewardType] = used + 1;
      await tx.playerRetentionState.update({
        where: { userId },
        data: { rewardedCapsJson: caps as unknown as Prisma.InputJsonValue },
      });
      return { ok: true as const, verifiedViaSsv: false };
    });
  }

  async claimRewardedBonus(
    userId: string,
    bonusType: RewardedBonusType,
    idempotencyKey: string,
    enforceSsv: boolean,
    nowUtc: Date = new Date()
  ): Promise<RewardedBonusResult> {
    const cfg = REWARDED_BONUS_CATALOG[bonusType];
    const cleanKey = idempotencyKey.trim();
    const fullKey = `rwd_${bonusType}_${cleanKey}`;
    const altTag = `rewarded_${bonusType}`;

    const txRes = await this.prisma.$transaction(async (tx) => {
      await this.lockProfileRow(tx, userId);
      const ret = await this.ensureRetentionState(tx, userId, nowUtc);
      const caps =
        ret.rewardedCapsJson && typeof ret.rewardedCapsJson === "object" && !Array.isArray(ret.rewardedCapsJson)
          ? { ...(ret.rewardedCapsJson as Record<string, number>) }
          : {};
      const used = Number(caps[bonusType] ?? 0);

      const existing = await tx.walletLedger.findUnique({
        where: { userId_idempotencyKey: { userId, idempotencyKey: fullKey } },
      });
      if (existing) {
        return {
          replay: true,
          verifiedViaSsv: false,
          dailyRemaining: Math.max(0, cfg.dailyCap - used),
        };
      }

      if (used >= cfg.dailyCap) {
        throw Object.assign(
          new Error(`Daily rewarded limit reached for ${bonusType} (${cfg.dailyCap}/day UTC).`),
          { statusCode: 429, code: "REWARDED_DAILY_CAP" }
        );
      }

      const minValid = new Date(nowUtc.getTime() - 15 * 60 * 1000);
      const grant = await tx.adMobSsvGrant.findFirst({
        where: {
          userId,
          consumedAt: null,
          verifiedAt: { gte: minValid },
          rewardType: { in: [bonusType, altTag, "rewarded_any"] },
        },
        orderBy: { verifiedAt: "asc" },
      });

      if (!grant && enforceSsv) {
        throw Object.assign(new Error("Verified AdMob rewarded completion required."), {
          statusCode: 403,
          code: "ADMOB_SSV_REQUIRED",
        });
      }

      if (grant) {
        await tx.adMobSsvGrant.update({
          where: { transactionId: grant.transactionId },
          data: { consumedAt: nowUtc },
        });
      }

      caps[bonusType] = used + 1;
      await tx.playerRetentionState.update({
        where: { userId },
        data: {
          rewardedCapsJson: caps as unknown as Prisma.InputJsonValue,
          ...(cfg.keys > 0 ? { goldenKeys: { increment: cfg.keys } } : {}),
        },
      });
      await tx.walletLedger.create({
        data: {
          userId,
          currency: "coins",
          deltaAmount: cfg.coins,
          reason: `rewarded_${bonusType}`,
          idempotencyKey: fullKey,
        },
      });

      return {
        replay: false,
        verifiedViaSsv: Boolean(grant),
        dailyRemaining: Math.max(0, cfg.dailyCap - (used + 1)),
      };
    });

    const snapshot = await this.getPlayer(userId);
    if (!snapshot) {
      throw Object.assign(new Error("Account not found."), { statusCode: 404 });
    }
    return {
      bonusType,
      coinsAwarded: cfg.coins,
      keysAwarded: cfg.keys,
      dailyRemaining: txRes.dailyRemaining,
      replay: txRes.replay,
      verifiedViaSsv: txRes.verifiedViaSsv,
      snapshot,
    };
  }
}

export function createCarromStore(databaseUrl?: string, redisUrl?: string): ICarromStore {
  if (databaseUrl && databaseUrl.trim().length > 0) {
    return new PrismaCarromStore(databaseUrl, redisUrl);
  }
  return new InMemoryCarromStore();
}
