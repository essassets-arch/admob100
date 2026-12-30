import crypto from "node:crypto";
import { Prisma, type PrismaClient } from "@prisma/client";
import type { AppEnv } from "../../config/env.js";
import { TRICK_SHOT_CATALOG } from "../../engine/trickShotCatalog.js";
import { COSMETICS_CATALOG, getCosmeticById } from "../../lib/cosmeticsCatalog.js";
import {
  InMemoryCarromStore,
  type ICarromStore,
  type PlayerSnapshot,
  formatUtcDate,
} from "../../store/dataStore.js";
import { PrismaCarromStore } from "../../store/prismaStore.js";
import { hashAdminPasswordScrypt } from "./adminSecurity.js";
import {
  type AdminTeamAccount,
  type CarromAdminConfigBlob,
  type CarromAdminRole,
  createDefaultCarromAdminConfig,
  mergeAdminConfig,
} from "./adminTypes.js";

export interface AdminActor {
  id: string;
  email: string;
  role: CarromAdminRole;
  ipHash?: string;
}

export interface PaginatedResult<T> {
  items: T[];
  total: number;
  page: number;
  limit: number;
  totalPages: number;
}

export interface AdminPlayerRow {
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

export interface AdminPlayerDetail {
  player: AdminPlayerRow & {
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
    dailyMissions: unknown[];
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

export interface AdminMatchRow {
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

export interface AdminLedgerRow {
  id: string;
  userId: string;
  displayName: string;
  currency: string;
  deltaAmount: number;
  reason: string;
  idempotencyKey: string;
  createdAt: string;
}

export interface AdminSsvRow {
  transactionId: string;
  userId: string;
  displayName: string | null;
  adUnit: string;
  rewardType: string;
  rewardAmount: number;
  verifiedAt: string;
  consumedAt: string | null;
}

export interface AdminAuditRow {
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

function buildDateBuckets(days: number): string[] {
  const out: string[] = [];
  const now = new Date();
  for (let i = days - 1; i >= 0; i--) {
    const d = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate() - i));
    out.push(formatUtcDate(d));
  }
  return out;
}

function clampPage(page?: number, limit?: number): { page: number; limit: number; offset: number } {
  const safeLimit = Math.max(1, Math.min(100, Math.floor(limit || 20)));
  const safePage = Math.max(1, Math.floor(page || 1));
  return { page: safePage, limit: safeLimit, offset: (safePage - 1) * safeLimit };
}

export class CarromAdminStore {
  private readonly prisma: PrismaClient | null;
  private readonly inMem: ReturnType<InMemoryCarromStore["getInMemoryAdminHandle"]> | null;
  private cachedConfig: CarromAdminConfigBlob | null = null;
  private auditListener:
    | ((action: string, entityType: string, entityId?: string | null) => void)
    | null = null;

  setAuditListener(
    listener: (action: string, entityType: string, entityId?: string | null) => void
  ): void {
    this.auditListener = listener;
  }

  constructor(
    private readonly baseStore: ICarromStore,
    private readonly env: AppEnv
  ) {
    this.prisma = baseStore instanceof PrismaCarromStore ? baseStore.getPrismaClient() : null;
    this.inMem = baseStore instanceof InMemoryCarromStore ? baseStore.getInMemoryAdminHandle() : null;
  }

  private ensureBootstrapOwner(cfg: CarromAdminConfigBlob): CarromAdminConfigBlob {
    if (cfg.adminTeam.length > 0) return cfg;
    const ownerEmail = (this.env.ADMIN_SUPER_EMAIL || "admin@emperorsmartsolutions.com").trim().toLowerCase();
    const rawPassword =
      this.env.ADMIN_SUPER_PASSWORD && this.env.ADMIN_SUPER_PASSWORD.trim().length >= 8
        ? this.env.ADMIN_SUPER_PASSWORD.trim()
        : this.env.NODE_ENV === "production"
          ? ""
          : "CarromAdmin@2026!";

    if (!rawPassword) return cfg;

    const owner: AdminTeamAccount = {
      id: "admin_owner_primary",
      email: ownerEmail,
      displayName: "Studio Owner",
      role: "OWNER",
      active: true,
      passwordHash: hashAdminPasswordScrypt(rawPassword),
      createdAt: new Date().toISOString(),
      lastLoginAt: null,
    };
    return { ...cfg, adminTeam: [owner] };
  }

  async getConfig(forceReload = false): Promise<CarromAdminConfigBlob> {
    if (this.cachedConfig && !forceReload) {
      return this.cachedConfig;
    }

    let merged: CarromAdminConfigBlob;
    if (this.prisma) {
      const row = await this.prisma.remoteConfig.findUnique({
        where: { environment: this.env.NODE_ENV },
      });
      const flags =
        row?.featureFlagsJson && typeof row.featureFlagsJson === "object" && !Array.isArray(row.featureFlagsJson)
          ? (row.featureFlagsJson as Record<string, unknown>)
          : {};
      merged = mergeAdminConfig(flags.carromAdmin ?? flags);
      merged = this.ensureBootstrapOwner(merged);
      if (!row) {
        await this.saveConfig(merged);
      }
    } else if (this.inMem) {
      const existing = this.inMem.getRemoteConfigJson();
      merged = mergeAdminConfig(existing?.carromAdmin ?? existing);
      merged = this.ensureBootstrapOwner(merged);
      if (!existing) {
        this.inMem.setRemoteConfigJson({ carromAdmin: merged });
      }
    } else {
      merged = this.ensureBootstrapOwner(createDefaultCarromAdminConfig());
    }

    this.cachedConfig = merged;
    return merged;
  }

  async saveConfig(next: CarromAdminConfigBlob): Promise<CarromAdminConfigBlob> {
    const stamped: CarromAdminConfigBlob = {
      ...next,
      updatedAt: new Date().toISOString(),
    };
    if (this.prisma) {
      const existing = await this.prisma.remoteConfig.findUnique({
        where: { environment: this.env.NODE_ENV },
      });
      const prevFlags =
        existing?.featureFlagsJson &&
        typeof existing.featureFlagsJson === "object" &&
        !Array.isArray(existing.featureFlagsJson)
          ? (existing.featureFlagsJson as Record<string, unknown>)
          : {};
      const nextFlags = {
        ...prevFlags,
        carromAdmin: stamped,
      } as unknown as Prisma.InputJsonValue;

      await this.prisma.remoteConfig.upsert({
        where: { environment: this.env.NODE_ENV },
        create: {
          environment: this.env.NODE_ENV,
          brandName: "Carrom Clash",
          minBinaryVersion: stamped.appControl.latestVersionName,
          liveopsSeason: this.env.LIVEOPS_SEASON,
          addressablesCatalogUrl: this.env.ADDRESSABLES_CDN_URL,
          featureFlagsJson: nextFlags,
        },
        update: {
          minBinaryVersion: stamped.appControl.latestVersionName,
          featureFlagsJson: nextFlags,
        },
      });
    } else if (this.inMem) {
      const prev = this.inMem.getRemoteConfigJson() ?? {};
      this.inMem.setRemoteConfigJson({ ...prev, carromAdmin: stamped });
    }
    this.cachedConfig = stamped;
    return stamped;
  }

  async checkActiveAdminBan(target: {
    userId?: string;
    deviceKey?: string;
    ipHash?: string;
  }): Promise<{ banned: boolean; reason: string | null }> {
    const cfg = await this.getConfig();
    const nowMs = Date.now();
    for (const ban of cfg.moderation.bans) {
      if (ban.status !== "ACTIVE") continue;
      if (ban.expiresAt && Date.parse(ban.expiresAt) <= nowMs) continue;
      if (ban.targetType === "USER" && target.userId && ban.targetValue === target.userId) {
        return { banned: true, reason: ban.reason };
      }
      if (ban.targetType === "DEVICE" && target.deviceKey && ban.targetValue === target.deviceKey) {
        return { banned: true, reason: ban.reason };
      }
      if (ban.targetType === "IP_HASH" && target.ipHash && ban.targetValue === target.ipHash) {
        return { banned: true, reason: ban.reason };
      }
    }
    return { banned: false, reason: null };
  }

  async recordAudit(params: {
    actor: AdminActor;
    action: string;
    entityType: string;
    entityId?: string | null;
    targetUserId?: string | null;
    reason?: string | null;
    meta?: Record<string, unknown>;
  }): Promise<void> {
    const metaJson: Record<string, unknown> = {
      ...(params.meta ?? {}),
      actorEmail: params.actor.email,
      actorRole: params.actor.role,
      ...(params.reason ? { reason: params.reason } : {}),
    };

    if (this.prisma) {
      await this.prisma.auditLog.create({
        data: {
          userId: params.targetUserId ?? null,
          action: params.action.slice(0, 64),
          entityType: params.entityType.slice(0, 48),
          entityId: params.entityId ? params.entityId.slice(0, 96) : null,
          metaJson: metaJson as unknown as Prisma.InputJsonValue,
          ipHash: params.actor.ipHash ?? null,
        },
      });
      this.auditListener?.(params.action, params.entityType, params.entityId);
      return;
    }

    if (this.inMem) {
      this.inMem.auditLogs.unshift({
        id: crypto.randomUUID(),
        userId: params.targetUserId ?? null,
        action: params.action,
        entityType: params.entityType,
        entityId: params.entityId ?? null,
        metaJson,
        ipHash: params.actor.ipHash ?? null,
        createdAt: new Date().toISOString(),
      });
      if (this.inMem.auditLogs.length > 2000) this.inMem.auditLogs.length = 2000;
      this.auditListener?.(params.action, params.entityType, params.entityId);
    }
  }

  async getDashboardStats(
    rangeDays: 7 | 30 | 90,
    hubLive: {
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
    }
  ) {
    const cfg = await this.getConfig();
    const now = new Date();
    const todayStart = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate()));
    const since24h = new Date(now.getTime() - 24 * 60 * 60 * 1000);
    const rangeStart = new Date(
      Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate() - (rangeDays - 1))
    );
    const buckets = buildDateBuckets(rangeDays);
    const seriesMap = new Map(
      buckets.map((date) => [
        date,
        { date, newUsers: 0, matches: 0, ssvGrants: 0, coinsMinted: 0, coinsSpent: 0 },
      ])
    );

    if (this.prisma) {
      const [
        totalPlayers,
        activePlayers,
        suspendedPlayers,
        newUsersToday,
        identityGroups,
        matchesToday,
        totalMatches,
        modeGroups,
        flaggedMatches,
        ledger24hMinted,
        ledger24hSpent,
        ssv24hTotal,
        ssv24hConsumed,
        recentUsers,
        recentMatches,
        recentSsv,
        recentLedger,
      ] = await Promise.all([
        this.prisma.user.count(),
        this.prisma.user.count({ where: { status: "ACTIVE" } }),
        this.prisma.user.count({ where: { status: "SUSPENDED" } }),
        this.prisma.user.count({ where: { createdAt: { gte: todayStart } } }),
        this.prisma.oAuthIdentity.groupBy({ by: ["provider"], _count: { _all: true } }),
        this.prisma.carromMatch.count({ where: { startedAt: { gte: todayStart } } }),
        this.prisma.carromMatch.count(),
        this.prisma.carromMatch.groupBy({ by: ["mode"], _count: { _all: true } }),
        this.prisma.carromMatch.count({ where: { totalShots: { lt: 3 } } }),
        this.prisma.walletLedger.aggregate({
          where: { currency: "coins", deltaAmount: { gt: 0 }, createdAt: { gte: since24h } },
          _sum: { deltaAmount: true },
        }),
        this.prisma.walletLedger.aggregate({
          where: { currency: "coins", deltaAmount: { lt: 0 }, createdAt: { gte: since24h } },
          _sum: { deltaAmount: true },
        }),
        this.prisma.adMobSsvGrant.count({ where: { verifiedAt: { gte: since24h } } }),
        this.prisma.adMobSsvGrant.count({
          where: { verifiedAt: { gte: since24h }, consumedAt: { not: null } },
        }),
        this.prisma.user.findMany({
          where: { createdAt: { gte: rangeStart } },
          select: { createdAt: true },
        }),
        this.prisma.carromMatch.findMany({
          where: { startedAt: { gte: rangeStart } },
          select: { startedAt: true, participants: { select: { userId: true } } },
        }),
        this.prisma.adMobSsvGrant.findMany({
          where: { verifiedAt: { gte: rangeStart } },
          select: { verifiedAt: true },
        }),
        this.prisma.walletLedger.findMany({
          where: { currency: "coins", createdAt: { gte: rangeStart } },
          select: { createdAt: true, deltaAmount: true },
        }),
      ]);

      const loginSplit = { google: 0, apple: 0, facebook: 0, snapchat: 0, guest: 0 };
      for (const g of identityGroups) {
        const p = g.provider.toLowerCase();
        if (p in loginSplit) loginSplit[p as keyof typeof loginSplit] = g._count._all;
      }

      const matchesByMode = { disc_pool: 0, classic_queen: 0, freestyle: 0 };
      for (const g of modeGroups) {
        if (g.mode in matchesByMode) matchesByMode[g.mode as keyof typeof matchesByMode] = g._count._all;
      }

      let humanMatchesToday = 0;
      let botMatchesToday = 0;
      for (const u of recentUsers) {
        const bucket = seriesMap.get(formatUtcDate(u.createdAt));
        if (bucket) bucket.newUsers += 1;
      }
      for (const m of recentMatches) {
        const bucket = seriesMap.get(formatUtcDate(m.startedAt));
        if (bucket) bucket.matches += 1;
        if (m.startedAt >= todayStart) {
          if (m.participants.length >= 2) humanMatchesToday += 1;
          else botMatchesToday += 1;
        }
      }
      for (const s of recentSsv) {
        const bucket = seriesMap.get(formatUtcDate(s.verifiedAt));
        if (bucket) bucket.ssvGrants += 1;
      }
      for (const l of recentLedger) {
        const bucket = seriesMap.get(formatUtcDate(l.createdAt));
        if (!bucket) continue;
        if (l.deltaAmount > 0) bucket.coinsMinted += l.deltaAmount;
        else bucket.coinsSpent += Math.abs(l.deltaAmount);
      }

      const coinsMinted24h = ledger24hMinted._sum.deltaAmount ?? 0;
      const coinsSpent24h = Math.abs(ledger24hSpent._sum.deltaAmount ?? 0);

      return {
        rangeDays,
        storageMode: "postgresql" as const,
        live: hubLive,
        kpis: {
          totalPlayers,
          activePlayers,
          suspendedPlayers,
          newUsersToday,
          totalMatches,
          matchesToday,
          humanMatchesToday,
          botMatchesToday,
          humanMatchPct:
            matchesToday > 0 ? Math.round((humanMatchesToday / matchesToday) * 100) : 0,
          coinsMinted24h,
          coinsSpent24h,
          netCoinFlow24h: coinsMinted24h - coinsSpent24h,
          ssvGrants24h: ssv24hTotal,
          ssvConsumed24h: ssv24hConsumed,
        },
        loginSplit,
        matchesByMode,
        timeseries: [...seriesMap.values()],
        attention: {
          openChatReports: cfg.moderation.chatReports.filter((r) => r.status === "OPEN").length,
          pendingVoiceClips: cfg.moderation.voiceClips.filter((c) => c.status === "PENDING_APPROVAL").length,
          flaggedMatches,
          suspendedPlayers,
          activeBans: cfg.moderation.bans.filter((b) => b.status === "ACTIVE").length,
          maintenanceMode: cfg.appControl.maintenanceMode,
        },
      };
    }

    // In-memory store dynamic computation
    const users = [...(this.inMem?.users.values() ?? [])];
    const matches = this.inMem?.matches ?? [];
    const ledger = this.inMem?.ledgerLog ?? [];
    const ssvList = [...(this.inMem?.ssvGrants.values() ?? [])];

    const loginSplit = { google: 0, apple: 0, facebook: 0, snapchat: 0, guest: 0 };
    let newUsersToday = 0;
    for (const u of users) {
      const linked = [...(this.inMem?.linkedProvidersByUser.get(u.userId) ?? [])];
      if (linked.length === 0) loginSplit.guest += 1;
      for (const lp of linked) {
        if (lp in loginSplit) loginSplit[lp as keyof typeof loginSplit] += 1;
      }
      const createdIso = this.inMem?.userCreatedAt.get(u.userId) ?? now.toISOString();
      const createdDate = new Date(createdIso);
      if (createdDate >= todayStart) newUsersToday += 1;
      const bucket = seriesMap.get(formatUtcDate(createdDate));
      if (bucket) bucket.newUsers += 1;
    }

    const matchesByMode = { disc_pool: 0, classic_queen: 0, freestyle: 0 };
    let matchesToday = 0;
    let humanMatchesToday = 0;
    let botMatchesToday = 0;
    let flaggedMatches = 0;
    for (const m of matches) {
      if (m.mode in matchesByMode) matchesByMode[m.mode as keyof typeof matchesByMode] += 1;
      if (m.totalShots < 3) flaggedMatches += 1;
      const d = new Date(m.settledAt);
      const bucket = seriesMap.get(formatUtcDate(d));
      if (bucket) bucket.matches += 1;
      if (d >= todayStart) {
        matchesToday += 1;
        const humans = m.participants.filter((p) => !p.isBot).length;
        if (humans >= 2) humanMatchesToday += 1;
        else botMatchesToday += 1;
      }
    }

    let coinsMinted24h = 0;
    let coinsSpent24h = 0;
    for (const l of ledger) {
      if (l.currency !== "coins") continue;
      const d = new Date(l.createdAt);
      const bucket = seriesMap.get(formatUtcDate(d));
      if (bucket) {
        if (l.deltaAmount > 0) bucket.coinsMinted += l.deltaAmount;
        else bucket.coinsSpent += Math.abs(l.deltaAmount);
      }
      if (d >= since24h) {
        if (l.deltaAmount > 0) coinsMinted24h += l.deltaAmount;
        else coinsSpent24h += Math.abs(l.deltaAmount);
      }
    }

    let ssvGrants24h = 0;
    let ssvConsumed24h = 0;
    for (const s of ssvList) {
      const d = new Date(s.verifiedAt);
      const bucket = seriesMap.get(formatUtcDate(d));
      if (bucket) bucket.ssvGrants += 1;
      if (d >= since24h) {
        ssvGrants24h += 1;
        if (s.consumedAt) ssvConsumed24h += 1;
      }
    }

    const activePlayers = users.filter((u) => u.status === "ACTIVE").length;
    const suspendedPlayers = users.filter((u) => u.status === "SUSPENDED").length;

    return {
      rangeDays,
      storageMode: "memory" as const,
      live: hubLive,
      kpis: {
        totalPlayers: users.length,
        activePlayers,
        suspendedPlayers,
        newUsersToday,
        totalMatches: matches.length,
        matchesToday,
        humanMatchesToday,
        botMatchesToday,
        humanMatchPct: matchesToday > 0 ? Math.round((humanMatchesToday / matchesToday) * 100) : 0,
        coinsMinted24h,
        coinsSpent24h,
        netCoinFlow24h: coinsMinted24h - coinsSpent24h,
        ssvGrants24h,
        ssvConsumed24h,
      },
      loginSplit,
      matchesByMode,
      timeseries: [...seriesMap.values()],
      attention: {
        openChatReports: cfg.moderation.chatReports.filter((r) => r.status === "OPEN").length,
        pendingVoiceClips: cfg.moderation.voiceClips.filter((c) => c.status === "PENDING_APPROVAL").length,
        flaggedMatches,
        suspendedPlayers,
        activeBans: cfg.moderation.bans.filter((b) => b.status === "ACTIVE").length,
        maintenanceMode: cfg.appControl.maintenanceMode,
      },
    };
  }

  async getPlayersSummary(onlineUserIds: string[]): Promise<{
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
  }> {
    const now = new Date();
    const todayStart = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate()));
    const since24h = new Date(now.getTime() - 24 * 60 * 60 * 1000);
    const since7d = new Date(now.getTime() - 7 * 24 * 60 * 60 * 1000);
    const socialProviders = ["google", "apple", "facebook", "snapchat"];

    if (this.prisma) {
      const [
        totalPlayers,
        activePlayers,
        suspendedPlayers,
        deletedPlayers,
        newToday,
        newLast7d,
        activeLast24h,
        activeLast7d,
        socialLinkedPlayers,
        providerGroups,
        coinAgg,
        countryGroups,
      ] = await Promise.all([
        this.prisma.user.count(),
        this.prisma.user.count({ where: { status: "ACTIVE" } }),
        this.prisma.user.count({ where: { status: "SUSPENDED" } }),
        this.prisma.user.count({ where: { status: "DELETED" } }),
        this.prisma.user.count({ where: { createdAt: { gte: todayStart } } }),
        this.prisma.user.count({ where: { createdAt: { gte: since7d } } }),
        this.prisma.user.count({ where: { updatedAt: { gte: since24h } } }),
        this.prisma.user.count({ where: { updatedAt: { gte: since7d } } }),
        this.prisma.user.count({
          where: { identities: { some: { provider: { in: socialProviders } } } },
        }),
        this.prisma.oAuthIdentity.groupBy({
          by: ["provider"],
          where: { provider: { in: socialProviders } },
          _count: { userId: true },
        }),
        this.prisma.walletLedger.aggregate({
          where: { currency: "coins" },
          _sum: { deltaAmount: true },
        }),
        this.prisma.carromProfile.groupBy({
          by: ["countryCode"],
          _count: { userId: true },
          orderBy: { _count: { userId: "desc" } },
          take: 5,
        }),
      ]);

      const guestPlayers = Math.max(0, totalPlayers - socialLinkedPlayers);
      // Registered = players with a linked account (Google / Apple / Facebook / Snapchat)
      // Unregistered = guest / unlinked device profiles who have not registered yet
      const registeredPlayers = socialLinkedPlayers;
      const unregisteredPlayers = guestPlayers;
      const providerSplit = { google: 0, apple: 0, facebook: 0, snapchat: 0, guest: guestPlayers };
      for (const g of providerGroups) {
        if (g.provider === "google") providerSplit.google = g._count.userId;
        if (g.provider === "apple") providerSplit.apple = g._count.userId;
        if (g.provider === "facebook") providerSplit.facebook = g._count.userId;
        if (g.provider === "snapchat") providerSplit.snapchat = g._count.userId;
      }

      const totalCoinsHeld = Math.max(0, coinAgg._sum.deltaAmount ?? 0);
      return {
        totalPlayers,
        activePlayers,
        suspendedPlayers,
        deletedPlayers,
        onlineNow: onlineUserIds.length,
        newToday,
        newLast7d,
        activeLast24h,
        activeLast7d,
        registeredPlayers,
        unregisteredPlayers,
        socialLinkedPlayers,
        guestPlayers,
        providerSplit,
        totalCoinsHeld,
        avgCoinsPerPlayer: totalPlayers > 0 ? Math.round(totalCoinsHeld / totalPlayers) : 0,
        topCountries: countryGroups.map((c) => ({
          countryCode: (c.countryCode || "IN").trim().toUpperCase(),
          count: c._count.userId,
        })),
      };
    }

    // In-memory store summary
    const users = [...(this.inMem?.users.values() ?? [])];
    const totalPlayers = users.length;
    let activePlayers = 0;
    let suspendedPlayers = 0;
    let deletedPlayers = 0;
    let newToday = 0;
    let newLast7d = 0;
    let activeLast24h = 0;
    let activeLast7d = 0;
    let socialLinkedPlayers = 0;
    let totalCoinsHeld = 0;
    const providerSplit = { google: 0, apple: 0, facebook: 0, snapchat: 0, guest: 0 };
    const countryMap = new Map<string, number>();

    for (const u of users) {
      if (u.status === "ACTIVE") activePlayers += 1;
      else if (u.status === "SUSPENDED") suspendedPlayers += 1;
      else if (u.status === "DELETED") deletedPlayers += 1;

      const createdIso = this.inMem?.userCreatedAt.get(u.userId);
      const updatedIso = this.inMem?.userUpdatedAt.get(u.userId) ?? createdIso;
      if (createdIso) {
        const createdMs = Date.parse(createdIso);
        if (createdMs >= todayStart.getTime()) newToday += 1;
        if (createdMs >= since7d.getTime()) newLast7d += 1;
      }
      if (updatedIso) {
        const updatedMs = Date.parse(updatedIso);
        if (updatedMs >= since24h.getTime()) activeLast24h += 1;
        if (updatedMs >= since7d.getTime()) activeLast7d += 1;
      }

      const linked = [...(this.inMem?.linkedProvidersByUser.get(u.userId) ?? [])].filter((p) =>
        socialProviders.includes(p)
      );
      if (linked.length > 0) {
        socialLinkedPlayers += 1;
        for (const p of linked) {
          if (p === "google") providerSplit.google += 1;
          else if (p === "apple") providerSplit.apple += 1;
          else if (p === "facebook") providerSplit.facebook += 1;
          else if (p === "snapchat") providerSplit.snapchat += 1;
        }
      } else {
        providerSplit.guest += 1;
      }

      totalCoinsHeld += Math.max(0, u.coins);
      const cc = (u.countryCode || "IN").trim().toUpperCase();
      countryMap.set(cc, (countryMap.get(cc) ?? 0) + 1);
    }

    const topCountries = [...countryMap.entries()]
      .sort((a, b) => b[1] - a[1])
      .slice(0, 5)
      .map(([countryCode, count]) => ({ countryCode, count }));

    return {
      totalPlayers,
      activePlayers,
      suspendedPlayers,
      deletedPlayers,
      onlineNow: onlineUserIds.length,
      newToday,
      newLast7d,
      activeLast24h,
      activeLast7d,
      registeredPlayers: socialLinkedPlayers,
      unregisteredPlayers: Math.max(0, totalPlayers - socialLinkedPlayers),
      socialLinkedPlayers,
      guestPlayers: Math.max(0, totalPlayers - socialLinkedPlayers),
      providerSplit,
      totalCoinsHeld,
      avgCoinsPerPlayer: totalPlayers > 0 ? Math.round(totalCoinsHeld / totalPlayers) : 0,
      topCountries,
    };
  }

  async listPlayers(params: {
    q?: string;
    provider?: string;
    status?: string;
    activity?: string;
    country?: string;
    onlineUserIds?: string[];
    minLevel?: number;
    minElo?: number;
    sortBy?: string;
    sortDir?: "asc" | "desc";
    page?: number;
    limit?: number;
  }): Promise<PaginatedResult<AdminPlayerRow>> {
    const { page, limit, offset } = clampPage(params.page, params.limit);
    const q = params.q?.trim().toLowerCase() ?? "";
    const dir = params.sortDir === "asc" ? "asc" : "desc";
    const activity = params.activity?.trim().toLowerCase() ?? "";
    const country = params.country && /^[A-Z]{2}$/.test(params.country.trim().toUpperCase())
      ? params.country.trim().toUpperCase()
      : "";
    const now = new Date();
    const todayStart = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate()));
    const since24h = new Date(now.getTime() - 24 * 60 * 60 * 1000);
    const socialProviders = ["google", "apple", "facebook", "snapchat"];

    if (activity === "online" && (!params.onlineUserIds || params.onlineUserIds.length === 0)) {
      return { items: [], total: 0, page, limit, totalPages: 1 };
    }

    if (this.prisma) {
      const where: Prisma.UserWhereInput = {};
      if (params.status && ["ACTIVE", "SUSPENDED", "DELETED"].includes(params.status.toUpperCase())) {
        where.status = params.status.toUpperCase();
      }
      if (
        params.provider &&
        ["registered", "unregistered", "social", "google", "apple", "facebook", "snapchat", "guest"].includes(
          params.provider.toLowerCase()
        )
      ) {
        const prov = params.provider.toLowerCase();
        if (prov === "guest" || prov === "unregistered") {
          where.identities = { none: { provider: { in: socialProviders } } };
        } else if (prov === "registered" || prov === "social") {
          where.identities = { some: { provider: { in: socialProviders } } };
        } else {
          where.identities = { some: { provider: prov } };
        }
      }
      if (activity === "online" && params.onlineUserIds) {
        where.id = { in: params.onlineUserIds };
      } else if (activity === "today") {
        where.createdAt = { gte: todayStart };
      } else if (activity === "active24h") {
        where.updatedAt = { gte: since24h };
      }
      const profileWhere: Prisma.CarromProfileWhereInput = {};
      if (country) {
        profileWhere.countryCode = country;
      }
      if (typeof params.minLevel === "number" && params.minLevel > 0) {
        profileWhere.playerLevel = { gte: params.minLevel };
      }
      if (typeof params.minElo === "number" && params.minElo > 0) {
        profileWhere.eloRating = { gte: params.minElo };
      }
      if (Object.keys(profileWhere).length > 0) {
        where.profile = profileWhere;
      }
      if (q) {
        const isUuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(q);
        where.OR = [
          ...(isUuid ? [{ id: q }] : []),
          { profile: { displayName: { contains: q, mode: "insensitive" } } },
          { profile: { countryCode: { equals: q.toUpperCase() } } },
          { identities: { some: { emailMasked: { contains: q, mode: "insensitive" } } } },
        ];
      }

      let orderBy: Prisma.UserOrderByWithRelationInput = { createdAt: dir };
      switch (params.sortBy) {
        case "eloRating":
          orderBy = { profile: { eloRating: dir } };
          break;
        case "playerLevel":
          orderBy = { profile: { playerLevel: dir } };
          break;
        case "totalMatches":
          orderBy = { profile: { totalMatches: dir } };
          break;
        case "updatedAt":
          orderBy = { updatedAt: dir };
          break;
        default:
          orderBy = { createdAt: dir };
          break;
      }

      const [total, users] = await Promise.all([
        this.prisma.user.count({ where }),
        this.prisma.user.findMany({
          where,
          include: {
            profile: true,
            identities: true,
            retentionState: true,
          },
          orderBy,
          skip: offset,
          take: limit,
        }),
      ]);

      const userIds = users.map((u) => u.id);
      const balances =
        userIds.length > 0
          ? await this.prisma.walletLedger.groupBy({
              by: ["userId", "currency"],
              where: { userId: { in: userIds } },
              _sum: { deltaAmount: true },
            })
          : [];
      const coinMap = new Map<string, number>();
      const freezeMap = new Map<string, number>();
      for (const b of balances) {
        if (b.currency === "coins") coinMap.set(b.userId, Math.max(0, b._sum.deltaAmount ?? 0));
        if (b.currency === "freezes") freezeMap.set(b.userId, Math.max(0, b._sum.deltaAmount ?? 0));
      }

      const items: AdminPlayerRow[] = users.map((u) => {
        const linked = u.identities.map((i) => i.provider).filter((p) => p !== "guest");
        const primary = linked[0] ?? "guest";
        const emailMasked = u.identities.find((i) => i.emailMasked)?.emailMasked ?? null;
        const totalMatches = u.profile?.totalMatches ?? 0;
        const totalWins = u.profile?.totalWins ?? 0;
        return {
          userId: u.id,
          displayName: u.profile?.displayName ?? `Player_${u.id.slice(0, 6)}`,
          countryCode: u.profile?.countryCode ?? "IN",
          status: (u.status as "ACTIVE" | "SUSPENDED" | "DELETED") ?? "ACTIVE",
          primaryProvider: primary,
          linkedProviders: linked,
          emailMasked,
          playerLevel: u.profile?.playerLevel ?? 1,
          playerXp: u.profile?.playerXp ?? 0,
          eloRating: u.profile?.eloRating ?? 1200,
          coins: coinMap.get(u.id) ?? 0,
          freezes: freezeMap.get(u.id) ?? 0,
          goldenKeys: u.retentionState?.goldenKeys ?? 0,
          totalMatches,
          totalWins,
          winRatePct: totalMatches > 0 ? Math.round((totalWins / totalMatches) * 100) : 0,
          winStreak: u.profile?.winStreak ?? 0,
          createdAt: u.createdAt.toISOString(),
          updatedAt: u.updatedAt.toISOString(),
        };
      });

      if (params.sortBy === "coins") {
        items.sort((a, b) => (dir === "asc" ? a.coins - b.coins : b.coins - a.coins));
      }

      return { items, total, page, limit, totalPages: Math.max(1, Math.ceil(total / limit)) };
    }

    // In-memory filter & sort
    let rows: AdminPlayerRow[] = [...(this.inMem?.users.values() ?? [])].map((u) => {
      const linked = [...(this.inMem?.linkedProvidersByUser.get(u.userId) ?? [])];
      const primary = linked[0] ?? u.provider ?? "guest";
      return {
        userId: u.userId,
        displayName: u.displayName,
        countryCode: u.countryCode,
        status: u.status,
        primaryProvider: primary,
        linkedProviders: linked,
        emailMasked: u.emailMasked ?? null,
        playerLevel: u.playerLevel,
        playerXp: u.playerXp,
        eloRating: u.eloRating,
        coins: u.coins,
        freezes: u.freezes,
        goldenKeys: u.goldenKeys,
        totalMatches: u.totalMatches,
        totalWins: u.totalWins,
        winRatePct: u.totalMatches > 0 ? Math.round((u.totalWins / u.totalMatches) * 100) : 0,
        winStreak: u.winStreak,
        createdAt: this.inMem?.userCreatedAt.get(u.userId) ?? new Date().toISOString(),
        updatedAt: this.inMem?.userUpdatedAt.get(u.userId) ?? new Date().toISOString(),
      };
    });

    if (params.status && params.status !== "ALL") {
      rows = rows.filter((r) => r.status === params.status!.toUpperCase());
    }
    if (params.provider && params.provider !== "ALL") {
      const prov = params.provider.toLowerCase();
      if (prov === "guest" || prov === "unregistered") {
        rows = rows.filter((r) => r.linkedProviders.length === 0);
      } else if (prov === "registered" || prov === "social") {
        rows = rows.filter((r) => r.linkedProviders.some((p) => socialProviders.includes(p)));
      } else {
        rows = rows.filter((r) => r.linkedProviders.includes(prov) || r.primaryProvider === prov);
      }
    }
    if (activity === "online" && params.onlineUserIds) {
      const set = new Set(params.onlineUserIds);
      rows = rows.filter((r) => set.has(r.userId));
    } else if (activity === "today") {
      rows = rows.filter((r) => Date.parse(r.createdAt) >= todayStart.getTime());
    } else if (activity === "active24h") {
      rows = rows.filter((r) => Date.parse(r.updatedAt) >= since24h.getTime());
    }
    if (country) {
      rows = rows.filter((r) => r.countryCode.toUpperCase() === country);
    }
    if (typeof params.minLevel === "number" && params.minLevel > 0) {
      rows = rows.filter((r) => r.playerLevel >= params.minLevel!);
    }
    if (typeof params.minElo === "number" && params.minElo > 0) {
      rows = rows.filter((r) => r.eloRating >= params.minElo!);
    }
    if (q) {
      rows = rows.filter(
        (r) =>
          r.displayName.toLowerCase().includes(q) ||
          r.userId.toLowerCase().includes(q) ||
          r.countryCode.toLowerCase().includes(q) ||
          (r.emailMasked ?? "").toLowerCase().includes(q)
      );
    }

    const mult = dir === "asc" ? 1 : -1;
    rows.sort((a, b) => {
      switch (params.sortBy) {
        case "eloRating":
          return (a.eloRating - b.eloRating) * mult;
        case "playerLevel":
          return (a.playerLevel - b.playerLevel) * mult;
        case "totalMatches":
          return (a.totalMatches - b.totalMatches) * mult;
        case "coins":
          return (a.coins - b.coins) * mult;
        case "updatedAt":
          return a.updatedAt.localeCompare(b.updatedAt) * mult;
        default:
          return a.createdAt.localeCompare(b.createdAt) * mult;
      }
    });

    const total = rows.length;
    return {
      items: rows.slice(offset, offset + limit),
      total,
      page,
      limit,
      totalPages: Math.max(1, Math.ceil(total / limit)),
    };
  }

  async getPlayerDetail(userId: string): Promise<AdminPlayerDetail | null> {
    const now = new Date();
    const today = formatUtcDate(now);

    if (this.prisma) {
      const u = await this.prisma.user.findUnique({
        where: { id: userId },
        include: {
          profile: true,
          identities: true,
          cosmeticUnlocks: { orderBy: { unlockedAt: "desc" } },
          cosmeticTrials: { where: { expiresAt: { gt: now } }, orderBy: { expiresAt: "desc" } },
          trickShotProgress: { orderBy: { levelId: "asc" } },
          winChests: { orderBy: { createdAt: "desc" }, take: 20 },
          dailySpins: { where: { utcDate: today } },
          dailyClaims: { orderBy: { claimedAt: "desc" }, take: 1 },
          retentionState: true,
          walletEntries: { orderBy: { createdAt: "desc" }, take: 50 },
          matchParticipants: {
            include: { match: true },
            orderBy: { match: { startedAt: "desc" } },
            take: 20,
          },
        },
      });
      if (!u) return null;

      const [coinAgg, freezeAgg, claimsCount, activeRefreshTokenCount] = await Promise.all([
        this.prisma.walletLedger.aggregate({
          where: { userId, currency: "coins" },
          _sum: { deltaAmount: true },
        }),
        this.prisma.walletLedger.aggregate({
          where: { userId, currency: "freezes" },
          _sum: { deltaAmount: true },
        }),
        this.prisma.dailyRewardClaim.count({ where: { userId } }),
        this.prisma.refreshToken.count({
          where: { userId, revokedAt: null, expiresAt: { gt: now } },
        }),
      ]);

      const linked = u.identities.map((i) => i.provider).filter((p) => p !== "guest");
      const totalMatches = u.profile?.totalMatches ?? 0;
      const totalWins = u.profile?.totalWins ?? 0;
      return {
        player: {
          userId: u.id,
          displayName: u.profile?.displayName ?? `Player_${u.id.slice(0, 6)}`,
          countryCode: u.profile?.countryCode ?? "IN",
          status: u.status as "ACTIVE" | "SUSPENDED" | "DELETED",
          primaryProvider: linked[0] ?? "guest",
          linkedProviders: linked,
          emailMasked: u.identities.find((i) => i.emailMasked)?.emailMasked ?? null,
          playerLevel: u.profile?.playerLevel ?? 1,
          playerXp: u.profile?.playerXp ?? 0,
          eloRating: u.profile?.eloRating ?? 1200,
          coins: Math.max(0, coinAgg._sum.deltaAmount ?? 0),
          freezes: Math.max(0, freezeAgg._sum.deltaAmount ?? 0),
          goldenKeys: u.retentionState?.goldenKeys ?? 0,
          totalMatches,
          totalWins,
          winRatePct: totalMatches > 0 ? Math.round((totalWins / totalMatches) * 100) : 0,
          winStreak: u.profile?.winStreak ?? 0,
          bestWinStreak: u.profile?.bestWinStreak ?? 0,
          queensCovered: u.profile?.queensCovered ?? 0,
          avatarUrl: u.profile?.avatarUrl ?? null,
          equippedStrikerId: u.profile?.equippedStrikerId ?? "striker_cobalt_comet",
          equippedBoardId: u.profile?.equippedBoardId ?? "board_hinoki_maple",
          equippedPuckId: u.profile?.equippedPuckId ?? "puck_ivory_obsidian",
          equippedTrailId: u.profile?.equippedTrailId ?? "trail_cobalt_spark",
          socialLinkBonusClaimed: u.retentionState?.socialLinkBonusClaimed ?? false,
          dailyStreakDay: u.dailyClaims[0]?.streakDay ?? 0,
          lastDailyClaimUtc: u.dailyClaims[0]?.utcClaimDate ?? null,
          activeRefreshTokenCount,
          createdAt: u.createdAt.toISOString(),
          updatedAt: u.updatedAt.toISOString(),
        },
        identities: u.identities.map((i) => ({
          provider: i.provider,
          emailMasked: i.emailMasked ?? null,
          createdAt: i.createdAt.toISOString(),
        })),
        recentLedger: u.walletEntries.map((l) => ({
          id: l.id,
          currency: l.currency,
          deltaAmount: l.deltaAmount,
          reason: l.reason,
          idempotencyKey: l.idempotencyKey,
          createdAt: l.createdAt.toISOString(),
        })),
        cosmetics: {
          owned: u.cosmeticUnlocks.map((c) => ({
            cosmeticId: c.cosmeticId,
            category: c.category,
            unlockedAtLevel: c.unlockedAtLevel,
            unlockedAt: c.unlockedAt.toISOString(),
          })),
          trials: u.cosmeticTrials.map((t) => ({
            cosmeticId: t.cosmeticId,
            category: t.category,
            expiresAt: t.expiresAt.toISOString(),
          })),
        },
        progress: {
          trickShots: u.trickShotProgress.map((ts) => ({
            levelId: ts.levelId,
            stars: ts.stars,
            bestShots: ts.bestShots,
            syncedAt: ts.syncedAt.toISOString(),
          })),
          winChests: u.winChests.map((c) => ({
            id: c.id,
            slotIndex: c.slotIndex,
            rarity: c.rarity,
            unlocksAt: c.unlocksAt.toISOString(),
            openedAt: c.openedAt ? c.openedAt.toISOString() : null,
          })),
          dailySpinsToday: u.dailySpins.length,
          dailyClaimsCount: claimsCount,
          dailyMissions: Array.isArray(u.retentionState?.missionsJson)
            ? (u.retentionState.missionsJson as unknown[])
            : [],
          coinBucketStartedAt: u.retentionState?.coinBucketStartedAt?.toISOString() ?? null,
        },
        recentMatches: u.matchParticipants.map((mp) => ({
          matchId: mp.matchId,
          mode: mp.match.mode,
          format: mp.match.format,
          won: mp.team === mp.match.winnerTeam,
          finalScore: mp.finalScore,
          pocketsCount: mp.pocketsCount,
          queenCovered: mp.queenCovered,
          eloDelta: mp.eloDelta,
          startedAt: mp.match.startedAt.toISOString(),
        })),
      };
    }

    const raw = this.inMem?.users.get(userId);
    if (!raw || !this.inMem) return null;
    const p = this.inMem.clonePlayer(raw);
    const linked = [...(this.inMem.linkedProvidersByUser.get(userId) ?? [])];
    const recentLedger = this.inMem.ledgerLog
      .filter((l) => l.userId === userId)
      .slice(-50)
      .reverse()
      .map((l, idx) => ({
        id: `${userId.slice(0, 8)}_${idx}_${l.idempotencyKey}`,
        currency: l.currency,
        deltaAmount: l.deltaAmount,
        reason: l.reason,
        idempotencyKey: l.idempotencyKey,
        createdAt: l.createdAt,
      }));
    const activeRefreshTokenCount = [...this.inMem.refreshTokens.values()].filter(
      (rt) => rt.userId === userId && !rt.revokedAt && rt.expiresAt > now
    ).length;

    const recentMatches = this.inMem.matches
      .filter((m) => m.participants.some((mp) => mp.userId === userId))
      .slice(-20)
      .reverse()
      .map((m) => {
        const part = m.participants.find((mp) => mp.userId === userId)!;
        const settled = m.perUserSettlement?.[userId];
        return {
          matchId: m.matchId,
          mode: m.mode,
          format: m.format,
          won: part.team === m.winnerTeam,
          finalScore: part.finalScore,
          pocketsCount: part.pocketsCount,
          queenCovered: part.queenCovered,
          eloDelta: settled?.eloDelta ?? 0,
          startedAt: m.settledAt,
        };
      });

    return {
      player: {
        userId: p.userId,
        displayName: p.displayName,
        countryCode: p.countryCode,
        status: p.status,
        primaryProvider: linked[0] ?? p.provider ?? "guest",
        linkedProviders: linked,
        emailMasked: p.emailMasked ?? null,
        playerLevel: p.playerLevel,
        playerXp: p.playerXp,
        eloRating: p.eloRating,
        coins: p.coins,
        freezes: p.freezes,
        goldenKeys: p.goldenKeys,
        totalMatches: p.totalMatches,
        totalWins: p.totalWins,
        winRatePct: p.totalMatches > 0 ? Math.round((p.totalWins / p.totalMatches) * 100) : 0,
        winStreak: p.winStreak,
        bestWinStreak: p.bestWinStreak,
        queensCovered: p.queensCovered,
        avatarUrl: p.avatarUrl ?? null,
        equippedStrikerId: p.equippedStrikerId,
        equippedBoardId: p.equippedBoardId,
        equippedPuckId: p.equippedPuckId,
        equippedTrailId: p.equippedTrailId,
        socialLinkBonusClaimed: p.socialLinkBonusClaimed,
        dailyStreakDay: p.dailyStreakDay,
        lastDailyClaimUtc: p.lastDailyClaimUtc,
        activeRefreshTokenCount,
        createdAt: this.inMem.userCreatedAt.get(userId) ?? now.toISOString(),
        updatedAt: this.inMem.userUpdatedAt.get(userId) ?? now.toISOString(),
      },
      identities:
        linked.length > 0
          ? linked.map((prov) => ({
              provider: prov,
              emailMasked: p.emailMasked ?? null,
              createdAt: this.inMem!.userCreatedAt.get(userId) ?? now.toISOString(),
            }))
          : [
              {
                provider: "guest",
                emailMasked: null,
                createdAt: this.inMem.userCreatedAt.get(userId) ?? now.toISOString(),
              },
            ],
      recentLedger,
      cosmetics: {
        owned: p.ownedCosmetics.map((cid) => ({
          cosmeticId: cid,
          category: getCosmeticById(cid)?.category ?? "striker",
          unlockedAtLevel: p.playerLevel,
          unlockedAt: this.inMem!.userCreatedAt.get(userId) ?? now.toISOString(),
        })),
        trials: Object.entries(p.activeTrials).map(([cid, exp]) => ({
          cosmeticId: cid,
          category: getCosmeticById(cid)?.category ?? "striker",
          expiresAt: exp,
        })),
      },
      progress: {
        trickShots: p.trickShotProgress.map((ts) => ({ ...ts, syncedAt: now.toISOString() })),
        winChests: p.winChests,
        dailySpinsToday: this.inMem.spinRecords.filter((s) => s.userId === userId && s.utcDate === today).length,
        dailyClaimsCount: p.dailyStreakDay,
        dailyMissions: p.dailyMissions,
        coinBucketStartedAt: this.inMem.bucketStartedAtByUser.get(userId)?.toISOString() ?? null,
      },
      recentMatches,
    };
  }

  async adjustPlayerWallet(
    userId: string,
    input: {
      currency: "coins" | "freezes" | "golden_keys";
      direction: "CREDIT" | "DEBIT";
      amount: number;
      reason: string;
      idempotencyKey: string;
    },
    actor: AdminActor
  ): Promise<{ coins: number; freezes: number; goldenKeys: number; replay: boolean }> {
    const signedDelta = input.direction === "CREDIT" ? input.amount : -input.amount;
    const idem = `admin_${input.idempotencyKey.trim()}`;

    if (this.prisma) {
      const res = await this.prisma.$transaction(async (tx) => {
        const user = await tx.user.findUnique({ where: { id: userId }, include: { profile: true } });
        if (!user || !user.profile) {
          throw Object.assign(new Error("Player not found."), { statusCode: 404, code: "PLAYER_NOT_FOUND" });
        }
        await tx.$queryRaw`SELECT user_id FROM carrom_profiles WHERE user_id = ${userId}::uuid FOR UPDATE`;

        if (input.currency === "golden_keys") {
          const ret = await tx.playerRetentionState.upsert({
            where: { userId },
            create: { userId, goldenKeys: 0 },
            update: {},
          });
          const nextKeys = Math.max(0, ret.goldenKeys + signedDelta);
          await tx.playerRetentionState.update({
            where: { userId },
            data: { goldenKeys: nextKeys },
          });
          const [cAgg, fAgg] = await Promise.all([
            tx.walletLedger.aggregate({ where: { userId, currency: "coins" }, _sum: { deltaAmount: true } }),
            tx.walletLedger.aggregate({ where: { userId, currency: "freezes" }, _sum: { deltaAmount: true } }),
          ]);
          return {
            coins: Math.max(0, cAgg._sum.deltaAmount ?? 0),
            freezes: Math.max(0, fAgg._sum.deltaAmount ?? 0),
            goldenKeys: nextKeys,
            replay: false,
          };
        }

        const existing = await tx.walletLedger.findUnique({
          where: { userId_idempotencyKey: { userId, idempotencyKey: idem } },
        });
        const [cAggBefore, fAggBefore, retRow] = await Promise.all([
          tx.walletLedger.aggregate({ where: { userId, currency: "coins" }, _sum: { deltaAmount: true } }),
          tx.walletLedger.aggregate({ where: { userId, currency: "freezes" }, _sum: { deltaAmount: true } }),
          tx.playerRetentionState.findUnique({ where: { userId } }),
        ]);
        const curCoins = Math.max(0, cAggBefore._sum.deltaAmount ?? 0);
        const curFreezes = Math.max(0, fAggBefore._sum.deltaAmount ?? 0);

        if (existing) {
          return {
            coins: curCoins,
            freezes: curFreezes,
            goldenKeys: retRow?.goldenKeys ?? 0,
            replay: true,
          };
        }

        const currentBal = input.currency === "coins" ? curCoins : curFreezes;
        if (signedDelta < 0 && currentBal + signedDelta < 0) {
          throw Object.assign(new Error(`Insufficient ${input.currency} balance (${currentBal}) for debit.`), {
            statusCode: 409,
            code: "INSUFFICIENT_BALANCE",
          });
        }

        await tx.walletLedger.create({
          data: {
            userId,
            currency: input.currency,
            deltaAmount: signedDelta,
            reason: `admin_${input.direction.toLowerCase()}:${input.reason.slice(0, 40)}`,
            idempotencyKey: idem,
          },
        });

        return {
          coins: input.currency === "coins" ? curCoins + signedDelta : curCoins,
          freezes: input.currency === "freezes" ? curFreezes + signedDelta : curFreezes,
          goldenKeys: retRow?.goldenKeys ?? 0,
          replay: false,
        };
      });

      if (!res.replay) {
        await this.recordAudit({
          actor,
          action: "WALLET_ADJUSTED",
          entityType: "player_wallet",
          entityId: userId,
          targetUserId: userId,
          reason: input.reason,
          meta: { currency: input.currency, direction: input.direction, amount: input.amount, idempotencyKey: idem },
        });
      }
      return res;
    }

    const u = this.inMem?.users.get(userId);
    if (!u || !this.inMem) {
      throw Object.assign(new Error("Player not found."), { statusCode: 404, code: "PLAYER_NOT_FOUND" });
    }
    if (input.currency === "golden_keys") {
      u.goldenKeys = Math.max(0, u.goldenKeys + signedDelta);
      await this.recordAudit({
        actor,
        action: "WALLET_ADJUSTED",
        entityType: "player_wallet",
        entityId: userId,
        targetUserId: userId,
        reason: input.reason,
        meta: { currency: input.currency, direction: input.direction, amount: input.amount },
      });
      return { coins: u.coins, freezes: u.freezes, goldenKeys: u.goldenKeys, replay: false };
    }
    const cur = input.currency === "coins" ? u.coins : u.freezes;
    if (signedDelta < 0 && cur + signedDelta < 0) {
      throw Object.assign(new Error(`Insufficient ${input.currency} balance (${cur}) for debit.`), {
        statusCode: 409,
        code: "INSUFFICIENT_BALANCE",
      });
    }
    const applied = this.inMem.addLedgerEntry(
      u,
      input.currency,
      signedDelta,
      `admin_${input.direction.toLowerCase()}:${input.reason.slice(0, 40)}`,
      idem
    );
    if (applied) {
      await this.recordAudit({
        actor,
        action: "WALLET_ADJUSTED",
        entityType: "player_wallet",
        entityId: userId,
        targetUserId: userId,
        reason: input.reason,
        meta: { currency: input.currency, direction: input.direction, amount: input.amount, idempotencyKey: idem },
      });
    }
    return { coins: u.coins, freezes: u.freezes, goldenKeys: u.goldenKeys, replay: !applied };
  }

  async managePlayerCosmetic(
    userId: string,
    input: { action: "grant" | "revoke" | "trial_24h"; cosmeticId: string; reason: string },
    actor: AdminActor
  ): Promise<{ ok: true }> {
    const item = getCosmeticById(input.cosmeticId);
    if (!item) {
      throw Object.assign(new Error("Cosmetic item not found."), { statusCode: 404, code: "COSMETIC_NOT_FOUND" });
    }

    if (this.prisma) {
      const user = await this.prisma.user.findUnique({ where: { id: userId }, include: { profile: true } });
      if (!user || !user.profile) {
        throw Object.assign(new Error("Player not found."), { statusCode: 404 });
      }
      if (input.action === "grant") {
        await this.prisma.cosmeticUnlock.upsert({
          where: { userId_cosmeticId: { userId, cosmeticId: item.id } },
          create: {
            userId,
            cosmeticId: item.id,
            category: item.category,
            unlockedAtLevel: user.profile.playerLevel,
          },
          update: {},
        });
      } else if (input.action === "trial_24h") {
        const expiresAt = new Date(Date.now() + 24 * 60 * 60 * 1000);
        await this.prisma.cosmeticTrial.upsert({
          where: { userId_cosmeticId: { userId, cosmeticId: item.id } },
          create: { userId, cosmeticId: item.id, category: item.category, expiresAt },
          update: { expiresAt },
        });
      } else {
        await this.prisma.cosmeticUnlock.deleteMany({ where: { userId, cosmeticId: item.id } });
        await this.prisma.cosmeticTrial.deleteMany({ where: { userId, cosmeticId: item.id } });
        const resetData: Prisma.CarromProfileUpdateInput = {};
        if (user.profile.equippedStrikerId === item.id) resetData.equippedStrikerId = "striker_cobalt_comet";
        if (user.profile.equippedBoardId === item.id) resetData.equippedBoardId = "board_hinoki_maple";
        if (user.profile.equippedPuckId === item.id) resetData.equippedPuckId = "puck_ivory_obsidian";
        if (user.profile.equippedTrailId === item.id) resetData.equippedTrailId = "trail_cobalt_spark";
        if (Object.keys(resetData).length > 0) {
          await this.prisma.carromProfile.update({ where: { userId }, data: resetData });
        }
      }
    } else if (this.inMem) {
      const u = this.inMem.users.get(userId);
      if (!u) throw Object.assign(new Error("Player not found."), { statusCode: 404 });
      if (input.action === "grant") {
        if (!u.ownedCosmetics.includes(item.id)) u.ownedCosmetics.push(item.id);
      } else if (input.action === "trial_24h") {
        u.activeTrials[item.id] = new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString();
      } else {
        u.ownedCosmetics = u.ownedCosmetics.filter((c) => c !== item.id);
        delete u.activeTrials[item.id];
        if (u.equippedStrikerId === item.id) u.equippedStrikerId = "striker_cobalt_comet";
        if (u.equippedBoardId === item.id) u.equippedBoardId = "board_hinoki_maple";
        if (u.equippedPuckId === item.id) u.equippedPuckId = "puck_ivory_obsidian";
        if (u.equippedTrailId === item.id) u.equippedTrailId = "trail_cobalt_spark";
      }
    }

    await this.recordAudit({
      actor,
      action: `COSMETIC_${input.action.toUpperCase()}`,
      entityType: "cosmetic",
      entityId: item.id,
      targetUserId: userId,
      reason: input.reason,
      meta: { cosmeticName: item.name, category: item.category },
    });
    return { ok: true };
  }

  async updatePlayerStatus(
    userId: string,
    status: "ACTIVE" | "SUSPENDED",
    reason: string,
    actor: AdminActor
  ): Promise<{ ok: true; status: "ACTIVE" | "SUSPENDED" }> {
    if (this.prisma) {
      const u = await this.prisma.user.findUnique({ where: { id: userId } });
      if (!u) throw Object.assign(new Error("Player not found."), { statusCode: 404 });
      await this.prisma.user.update({ where: { id: userId }, data: { status } });
    } else if (this.inMem) {
      const u = this.inMem.users.get(userId);
      if (!u) throw Object.assign(new Error("Player not found."), { statusCode: 404 });
      u.status = status;
    }

    if (status === "SUSPENDED") {
      await this.baseStore.revokeAllRefreshTokens(userId);
    }

    await this.recordAudit({
      actor,
      action: status === "SUSPENDED" ? "PLAYER_SUSPENDED" : "PLAYER_RESTORED",
      entityType: "user",
      entityId: userId,
      targetUserId: userId,
      reason,
      meta: { status },
    });
    return { ok: true, status };
  }

  async listMatches(params: {
    q?: string;
    mode?: string;
    format?: string;
    flaggedOnly?: boolean;
    sortBy?: string;
    sortDir?: "asc" | "desc";
    page?: number;
    limit?: number;
  }): Promise<PaginatedResult<AdminMatchRow>> {
    const { page, limit, offset } = clampPage(params.page, params.limit);
    const q = params.q?.trim().toLowerCase() ?? "";
    const dir = params.sortDir === "asc" ? "asc" : "desc";

    if (this.prisma) {
      const where: Prisma.CarromMatchWhereInput = {};
      if (params.mode && ["disc_pool", "classic_queen", "freestyle"].includes(params.mode)) {
        where.mode = params.mode;
      }
      if (params.format && ["1v1", "2v2", "3p"].includes(params.format)) {
        where.format = params.format;
      }
      if (params.flaggedOnly) {
        where.totalShots = { lt: 3 };
      }
      if (q) {
        const isUuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(q);
        where.OR = [
          ...(isUuid ? [{ id: q }] : []),
          { roomCode: { contains: q.toUpperCase(), mode: "insensitive" } },
          {
            participants: {
              some: {
                user: { profile: { displayName: { contains: q, mode: "insensitive" } } },
              },
            },
          },
        ];
      }

      const orderBy: Prisma.CarromMatchOrderByWithRelationInput =
        params.sortBy === "totalShots" ? { totalShots: dir } : { startedAt: dir };

      const [total, matches] = await Promise.all([
        this.prisma.carromMatch.count({ where }),
        this.prisma.carromMatch.findMany({
          where,
          include: {
            participants: {
              include: { user: { include: { profile: true } } },
              orderBy: { seat: "asc" },
            },
          },
          orderBy,
          skip: offset,
          take: limit,
        }),
      ]);

      const items: AdminMatchRow[] = matches.map((m) => ({
        matchId: m.id,
        mode: m.mode,
        format: m.format,
        roomCode: m.roomCode,
        winnerTeam: m.winnerTeam,
        totalShots: m.totalShots,
        finalStateHash: m.finalStateHash,
        matchSeed: m.matchSeed,
        flagged: m.totalShots < 3,
        startedAt: m.startedAt.toISOString(),
        finishedAt: m.finishedAt ? m.finishedAt.toISOString() : null,
        durationSec: m.finishedAt
          ? Math.max(0, Math.round((m.finishedAt.getTime() - m.startedAt.getTime()) / 1000))
          : 0,
        participants: m.participants.map((p) => ({
          userId: p.userId,
          displayName: p.user.profile?.displayName ?? `Player_${p.userId.slice(0, 6)}`,
          seat: p.seat,
          team: p.team,
          finalScore: p.finalScore,
          pocketsCount: p.pocketsCount,
          queenCovered: p.queenCovered,
          eloBefore: p.eloBefore,
          eloDelta: p.eloDelta,
          won: p.team === m.winnerTeam,
        })),
      }));

      return { items, total, page, limit, totalPages: Math.max(1, Math.ceil(total / limit)) };
    }

    let rows: AdminMatchRow[] = (this.inMem?.matches ?? []).map((m) => ({
      matchId: m.matchId,
      mode: m.mode,
      format: m.format,
      roomCode: m.roomCode ?? null,
      winnerTeam: m.winnerTeam,
      totalShots: m.totalShots,
      finalStateHash: m.finalStateHash,
      matchSeed: m.matchSeed,
      flagged: m.totalShots < 3,
      startedAt: m.settledAt,
      finishedAt: m.settledAt,
      durationSec: Math.max(15, m.totalShots * 9),
      participants: m.participants.map((p) => {
        const u = this.inMem?.users.get(p.userId);
        const settled = m.perUserSettlement?.[p.userId];
        return {
          userId: p.userId,
          displayName: p.isBot ? `Bot_${p.seat + 1}` : u?.displayName ?? `Player_${p.userId.slice(0, 6)}`,
          seat: p.seat,
          team: p.team,
          finalScore: p.finalScore,
          pocketsCount: p.pocketsCount,
          queenCovered: p.queenCovered,
          eloBefore: settled?.eloBefore ?? u?.eloRating ?? 1200,
          eloDelta: settled?.eloDelta ?? 0,
          won: p.team === m.winnerTeam,
        };
      }),
    }));

    if (params.mode && params.mode !== "ALL") rows = rows.filter((r) => r.mode === params.mode);
    if (params.format && params.format !== "ALL") rows = rows.filter((r) => r.format === params.format);
    if (params.flaggedOnly) rows = rows.filter((r) => r.flagged);
    if (q) {
      rows = rows.filter(
        (r) =>
          r.matchId.toLowerCase().includes(q) ||
          (r.roomCode ?? "").toLowerCase().includes(q) ||
          r.participants.some((p) => p.displayName.toLowerCase().includes(q) || p.userId.toLowerCase().includes(q))
      );
    }

    const mult = dir === "asc" ? 1 : -1;
    rows.sort((a, b) =>
      params.sortBy === "totalShots"
        ? (a.totalShots - b.totalShots) * mult
        : a.startedAt.localeCompare(b.startedAt) * mult
    );

    const total = rows.length;
    return { items: rows.slice(offset, offset + limit), total, page, limit, totalPages: Math.max(1, Math.ceil(total / limit)) };
  }

  async listWalletLedger(params: {
    q?: string;
    currency?: string;
    direction?: string;
    reason?: string;
    minAmount?: number;
    page?: number;
    limit?: number;
  }): Promise<PaginatedResult<AdminLedgerRow>> {
    const { page, limit, offset } = clampPage(params.page, params.limit);
    const q = params.q?.trim().toLowerCase() ?? "";

    if (this.prisma) {
      const where: Prisma.WalletLedgerWhereInput = {};
      if (params.currency && ["coins", "freezes"].includes(params.currency)) {
        where.currency = params.currency;
      }
      if (params.direction === "credit") where.deltaAmount = { gt: 0 };
      else if (params.direction === "debit") where.deltaAmount = { lt: 0 };
      if (typeof params.minAmount === "number" && params.minAmount > 0) {
        where.OR = [
          { deltaAmount: { gte: params.minAmount } },
          { deltaAmount: { lte: -params.minAmount } },
        ];
      }
      if (params.reason && params.reason.trim()) {
        where.reason = { contains: params.reason.trim(), mode: "insensitive" };
      }
      if (q) {
        const isUuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(q);
        where.AND = [
          {
            OR: [
              ...(isUuid ? [{ userId: q }] : []),
              { reason: { contains: q, mode: "insensitive" } },
              { user: { profile: { displayName: { contains: q, mode: "insensitive" } } } },
            ],
          },
        ];
      }

      const [total, entries] = await Promise.all([
        this.prisma.walletLedger.count({ where }),
        this.prisma.walletLedger.findMany({
          where,
          include: { user: { include: { profile: true } } },
          orderBy: { createdAt: "desc" },
          skip: offset,
          take: limit,
        }),
      ]);

      return {
        items: entries.map((e) => ({
          id: e.id,
          userId: e.userId,
          displayName: e.user.profile?.displayName ?? `Player_${e.userId.slice(0, 6)}`,
          currency: e.currency,
          deltaAmount: e.deltaAmount,
          reason: e.reason,
          idempotencyKey: e.idempotencyKey,
          createdAt: e.createdAt.toISOString(),
        })),
        total,
        page,
        limit,
        totalPages: Math.max(1, Math.ceil(total / limit)),
      };
    }

    let rows: AdminLedgerRow[] = [...(this.inMem?.ledgerLog ?? [])]
      .reverse()
      .map((l, idx) => ({
        id: `led_${idx}_${l.idempotencyKey}`,
        userId: l.userId,
        displayName: this.inMem?.users.get(l.userId)?.displayName ?? `Player_${l.userId.slice(0, 6)}`,
        currency: l.currency,
        deltaAmount: l.deltaAmount,
        reason: l.reason,
        idempotencyKey: l.idempotencyKey,
        createdAt: l.createdAt,
      }));

    if (params.currency && params.currency !== "ALL") rows = rows.filter((r) => r.currency === params.currency);
    if (params.direction === "credit") rows = rows.filter((r) => r.deltaAmount > 0);
    if (params.direction === "debit") rows = rows.filter((r) => r.deltaAmount < 0);
    if (params.reason && params.reason.trim()) {
      const rr = params.reason.trim().toLowerCase();
      rows = rows.filter((r) => r.reason.toLowerCase().includes(rr));
    }
    if (typeof params.minAmount === "number" && params.minAmount > 0) {
      rows = rows.filter((r) => Math.abs(r.deltaAmount) >= params.minAmount!);
    }
    if (q) {
      rows = rows.filter(
        (r) =>
          r.displayName.toLowerCase().includes(q) ||
          r.userId.toLowerCase().includes(q) ||
          r.reason.toLowerCase().includes(q)
      );
    }

    const total = rows.length;
    return { items: rows.slice(offset, offset + limit), total, page, limit, totalPages: Math.max(1, Math.ceil(total / limit)) };
  }

  async getWalletSummary(rangeDays: 7 | 30) {
    const buckets = buildDateBuckets(rangeDays);
    const map = new Map(buckets.map((date) => [date, { date, minted: 0, spent: 0 }]));
    const now = new Date();
    const start = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate() - (rangeDays - 1)));

    if (this.prisma) {
      const [recent, groupedBalances] = await Promise.all([
        this.prisma.walletLedger.findMany({
          where: { currency: "coins", createdAt: { gte: start } },
          select: { deltaAmount: true, createdAt: true },
        }),
        this.prisma.walletLedger.groupBy({
          by: ["userId"],
          where: { currency: "coins" },
          _sum: { deltaAmount: true },
          orderBy: { _sum: { deltaAmount: "desc" } },
          take: 12,
        }),
      ]);

      let totalMinted = 0;
      let totalSpent = 0;
      for (const r of recent) {
        const b = map.get(formatUtcDate(r.createdAt));
        if (r.deltaAmount > 0) {
          totalMinted += r.deltaAmount;
          if (b) b.minted += r.deltaAmount;
        } else {
          totalSpent += Math.abs(r.deltaAmount);
          if (b) b.spent += Math.abs(r.deltaAmount);
        }
      }

      const ids = groupedBalances.map((g) => g.userId);
      const profiles =
        ids.length > 0
          ? await this.prisma.carromProfile.findMany({
              where: { userId: { in: ids } },
              select: { userId: true, displayName: true, playerLevel: true, eloRating: true, countryCode: true },
            })
          : [];
      const pMap = new Map(profiles.map((p) => [p.userId, p]));

      return {
        rangeDays,
        totalMinted,
        totalSpent,
        netChange: totalMinted - totalSpent,
        dailyFlow: [...map.values()],
        topHolders: groupedBalances.map((g) => {
          const prof = pMap.get(g.userId);
          return {
            userId: g.userId,
            displayName: prof?.displayName ?? `Player_${g.userId.slice(0, 6)}`,
            countryCode: prof?.countryCode ?? "IN",
            playerLevel: prof?.playerLevel ?? 1,
            eloRating: prof?.eloRating ?? 1200,
            coins: Math.max(0, g._sum.deltaAmount ?? 0),
          };
        }),
      };
    }

    let totalMinted = 0;
    let totalSpent = 0;
    for (const r of this.inMem?.ledgerLog ?? []) {
      if (r.currency !== "coins") continue;
      const d = new Date(r.createdAt);
      if (d < start) continue;
      const b = map.get(formatUtcDate(d));
      if (r.deltaAmount > 0) {
        totalMinted += r.deltaAmount;
        if (b) b.minted += r.deltaAmount;
      } else {
        totalSpent += Math.abs(r.deltaAmount);
        if (b) b.spent += Math.abs(r.deltaAmount);
      }
    }

    const topHolders = [...(this.inMem?.users.values() ?? [])]
      .sort((a, b) => b.coins - a.coins)
      .slice(0, 12)
      .map((u) => ({
        userId: u.userId,
        displayName: u.displayName,
        countryCode: u.countryCode,
        playerLevel: u.playerLevel,
        eloRating: u.eloRating,
        coins: u.coins,
      }));

    return {
      rangeDays,
      totalMinted,
      totalSpent,
      netChange: totalMinted - totalSpent,
      dailyFlow: [...map.values()],
      topHolders,
    };
  }

  async getArmoryCatalogWithStats() {
    const cfg = await this.getConfig();
    const ownedMap = new Map<string, number>();
    const trialMap = new Map<string, number>();
    const equippedMap = new Map<string, number>();
    const now = new Date();

    if (this.prisma) {
      const [unlocks, trials, eqStrikers, eqBoards, eqPucks, eqTrails] = await Promise.all([
        this.prisma.cosmeticUnlock.groupBy({ by: ["cosmeticId"], _count: { _all: true } }),
        this.prisma.cosmeticTrial.groupBy({
          by: ["cosmeticId"],
          where: { expiresAt: { gt: now } },
          _count: { _all: true },
        }),
        this.prisma.carromProfile.groupBy({ by: ["equippedStrikerId"], _count: { _all: true } }),
        this.prisma.carromProfile.groupBy({ by: ["equippedBoardId"], _count: { _all: true } }),
        this.prisma.carromProfile.groupBy({ by: ["equippedPuckId"], _count: { _all: true } }),
        this.prisma.carromProfile.groupBy({ by: ["equippedTrailId"], _count: { _all: true } }),
      ]);
      for (const u of unlocks) ownedMap.set(u.cosmeticId, u._count._all);
      for (const t of trials) trialMap.set(t.cosmeticId, t._count._all);
      for (const e of eqStrikers) equippedMap.set(e.equippedStrikerId, e._count._all);
      for (const e of eqBoards) equippedMap.set(e.equippedBoardId, e._count._all);
      for (const e of eqPucks) equippedMap.set(e.equippedPuckId, e._count._all);
      for (const e of eqTrails) equippedMap.set(e.equippedTrailId, e._count._all);
    } else if (this.inMem) {
      for (const raw of this.inMem.users.values()) {
        const u = this.inMem.clonePlayer(raw);
        for (const cid of u.ownedCosmetics) ownedMap.set(cid, (ownedMap.get(cid) ?? 0) + 1);
        for (const cid of Object.keys(u.activeTrials)) trialMap.set(cid, (trialMap.get(cid) ?? 0) + 1);
        equippedMap.set(u.equippedStrikerId, (equippedMap.get(u.equippedStrikerId) ?? 0) + 1);
        equippedMap.set(u.equippedBoardId, (equippedMap.get(u.equippedBoardId) ?? 0) + 1);
        equippedMap.set(u.equippedPuckId, (equippedMap.get(u.equippedPuckId) ?? 0) + 1);
        equippedMap.set(u.equippedTrailId, (equippedMap.get(u.equippedTrailId) ?? 0) + 1);
      }
    }

    return COSMETICS_CATALOG.map((item) => {
      const ov = cfg.armoryOverrides[item.id];
      return {
        ...item,
        coinCost: ov?.coinCost ?? item.coinCost,
        requiredLevel: ov?.requiredLevel ?? item.requiredLevel,
        rarity: ov?.rarity ?? item.rarity,
        allow24hTrial: ov?.allow24hTrial ?? item.coinCost > 0,
        featured: ov?.featured ?? false,
        enabled: ov?.enabled ?? true,
        stats: {
          ownedCount: ownedMap.get(item.id) ?? 0,
          equippedCount: equippedMap.get(item.id) ?? 0,
          activeTrialCount: trialMap.get(item.id) ?? 0,
        },
      };
    });
  }

  async getTrickShotsWithAnalytics() {
    const cfg = await this.getConfig();
    const statMap = new Map<
      number,
      { clears: number; totalShots: number; stars1: number; stars2: number; stars3: number }
    >();

    if (this.prisma) {
      const rows = await this.prisma.trickShotProgress.findMany({
        select: { levelId: true, stars: true, bestShots: true },
      });
      for (const r of rows) {
        const cur = statMap.get(r.levelId) ?? { clears: 0, totalShots: 0, stars1: 0, stars2: 0, stars3: 0 };
        cur.clears += 1;
        cur.totalShots += r.bestShots;
        if (r.stars === 1) cur.stars1 += 1;
        else if (r.stars === 2) cur.stars2 += 1;
        else if (r.stars >= 3) cur.stars3 += 1;
        statMap.set(r.levelId, cur);
      }
    } else if (this.inMem) {
      for (const u of this.inMem.users.values()) {
        for (const r of u.trickShotProgress) {
          const cur = statMap.get(r.levelId) ?? { clears: 0, totalShots: 0, stars1: 0, stars2: 0, stars3: 0 };
          cur.clears += 1;
          cur.totalShots += r.bestShots;
          if (r.stars === 1) cur.stars1 += 1;
          else if (r.stars === 2) cur.stars2 += 1;
          else if (r.stars >= 3) cur.stars3 += 1;
          statMap.set(r.levelId, cur);
        }
      }
    }

    const level1Clears = Math.max(1, statMap.get(1)?.clears ?? 0);
    return TRICK_SHOT_CATALOG.map((lvl) => {
      const ov = cfg.trickShotOverrides[String(lvl.id)];
      const st = statMap.get(lvl.id) ?? { clears: 0, totalShots: 0, stars1: 0, stars2: 0, stars3: 0 };
      return {
        id: lvl.id,
        chapter: lvl.chapter,
        title: lvl.title,
        pieceCount: lvl.pieces.length,
        requireQueenCover: lvl.requireQueenCover,
        parShots: ov?.parShots ?? lvl.parShots,
        maxShots: ov?.maxShots ?? lvl.maxShots,
        coinReward: ov?.coinReward ?? lvl.coinReward,
        enabled: ov?.enabled ?? true,
        analytics: {
          clears: st.clears,
          progressionPct: st.clears > 0 ? Math.min(100, Math.round((st.clears / level1Clears) * 100)) : 0,
          avgShots: st.clears > 0 ? Number((st.totalShots / st.clears).toFixed(2)) : 0,
          stars1: st.stars1,
          stars2: st.stars2,
          stars3: st.stars3,
        },
      };
    });
  }

  async getRewardsWithAnalytics() {
    const cfg = await this.getConfig();
    const spinCounts: Record<number, number> = {};
    let totalSpins = 0;
    let rewardedSpins = 0;
    let totalDailyClaims = 0;
    let doubledDailyClaims = 0;
    const chestCounts = { bronze: 0, silver: 0, gold: 0, emperor: 0, opened: 0, unopened: 0 };

    if (this.prisma) {
      const [spinsBySeg, rewardedSpinsCount, dailyAll, dailyDoubled, chestsByRarity, chestsOpened] =
        await Promise.all([
          this.prisma.dailySpinRecord.groupBy({ by: ["segmentIndex"], _count: { _all: true } }),
          this.prisma.dailySpinRecord.count({ where: { usedRewardedAd: true } }),
          this.prisma.dailyRewardClaim.count(),
          this.prisma.dailyRewardClaim.count({ where: { doubled: true } }),
          this.prisma.winChest.groupBy({ by: ["rarity"], _count: { _all: true } }),
          this.prisma.winChest.count({ where: { openedAt: { not: null } } }),
        ]);

      for (const s of spinsBySeg) {
        spinCounts[s.segmentIndex] = s._count._all;
        totalSpins += s._count._all;
      }
      rewardedSpins = rewardedSpinsCount;
      totalDailyClaims = dailyAll;
      doubledDailyClaims = dailyDoubled;
      let totalChests = 0;
      for (const c of chestsByRarity) {
        totalChests += c._count._all;
        if (c.rarity in chestCounts) {
          chestCounts[c.rarity as "bronze" | "silver" | "gold" | "emperor"] = c._count._all;
        }
      }
      chestCounts.opened = chestsOpened;
      chestCounts.unopened = Math.max(0, totalChests - chestsOpened);
    } else if (this.inMem) {
      for (const s of this.inMem.spinRecords) {
        spinCounts[s.segmentIndex] = (spinCounts[s.segmentIndex] ?? 0) + 1;
        totalSpins += 1;
        if (s.usedRewardedAd) rewardedSpins += 1;
      }
      totalDailyClaims = this.inMem.dailyClaimRecords.length;
      doubledDailyClaims = this.inMem.dailyClaimRecords.filter((c) => c.doubled).length;
      for (const u of this.inMem.users.values()) {
        for (const c of u.winChests) {
          if (c.rarity in chestCounts) {
            chestCounts[c.rarity as "bronze" | "silver" | "gold" | "emperor"] += 1;
          }
          if (c.openedAt) chestCounts.opened += 1;
          else chestCounts.unopened += 1;
        }
      }
    }

    return {
      config: cfg.rewards,
      analytics: {
        totalSpins,
        freeSpins: Math.max(0, totalSpins - rewardedSpins),
        rewardedSpins,
        spinBySegment: spinCounts,
        totalDailyClaims,
        doubledDailyClaims,
        chestCounts,
      },
    };
  }

  async listSsvGrants(params: {
    q?: string;
    rewardType?: string;
    status?: string;
    page?: number;
    limit?: number;
  }): Promise<
    PaginatedResult<AdminSsvRow> & {
      summary: { totalAll: number; total24h: number; consumedAll: number; pendingAll: number };
    }
  > {
    const { page, limit, offset } = clampPage(params.page, params.limit);
    const q = params.q?.trim().toLowerCase() ?? "";
    const since24h = new Date(Date.now() - 24 * 60 * 60 * 1000);

    if (this.prisma) {
      const where: Prisma.AdMobSsvGrantWhereInput = {};
      if (params.rewardType && params.rewardType !== "ALL") {
        where.rewardType = params.rewardType;
      }
      if (params.status === "consumed") where.consumedAt = { not: null };
      else if (params.status === "pending") where.consumedAt = null;
      if (q) {
        where.OR = [
          { transactionId: { contains: q, mode: "insensitive" } },
          { userId: { contains: q, mode: "insensitive" } },
          { rewardType: { contains: q, mode: "insensitive" } },
          { adUnit: { contains: q, mode: "insensitive" } },
        ];
      }

      const [total, grants, totalAll, total24h, consumedAll] = await Promise.all([
        this.prisma.adMobSsvGrant.count({ where }),
        this.prisma.adMobSsvGrant.findMany({
          where,
          orderBy: { verifiedAt: "desc" },
          skip: offset,
          take: limit,
        }),
        this.prisma.adMobSsvGrant.count(),
        this.prisma.adMobSsvGrant.count({ where: { verifiedAt: { gte: since24h } } }),
        this.prisma.adMobSsvGrant.count({ where: { consumedAt: { not: null } } }),
      ]);

      const uuidUserIds = grants
        .map((g) => g.userId)
        .filter((id) => /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(id));
      const profiles =
        uuidUserIds.length > 0
          ? await this.prisma.carromProfile.findMany({
              where: { userId: { in: uuidUserIds } },
              select: { userId: true, displayName: true },
            })
          : [];
      const nameMap = new Map(profiles.map((p) => [p.userId, p.displayName]));

      return {
        items: grants.map((g) => ({
          transactionId: g.transactionId,
          userId: g.userId,
          displayName: nameMap.get(g.userId) ?? null,
          adUnit: g.adUnit,
          rewardType: g.rewardType,
          rewardAmount: g.rewardAmount,
          verifiedAt: g.verifiedAt.toISOString(),
          consumedAt: g.consumedAt ? g.consumedAt.toISOString() : null,
        })),
        total,
        page,
        limit,
        totalPages: Math.max(1, Math.ceil(total / limit)),
        summary: {
          totalAll,
          total24h,
          consumedAll,
          pendingAll: Math.max(0, totalAll - consumedAll),
        },
      };
    }

    const all = [...(this.inMem?.ssvGrants.values() ?? [])].sort((a, b) =>
      b.verifiedAt.localeCompare(a.verifiedAt)
    );
    let rows = all.map((g) => ({
      transactionId: g.transactionId,
      userId: g.userId,
      displayName: this.inMem?.users.get(g.userId)?.displayName ?? null,
      adUnit: g.adUnit,
      rewardType: g.rewardType,
      rewardAmount: g.rewardAmount,
      verifiedAt: g.verifiedAt,
      consumedAt: g.consumedAt,
    }));

    if (params.rewardType && params.rewardType !== "ALL") {
      rows = rows.filter((r) => r.rewardType === params.rewardType);
    }
    if (params.status === "consumed") rows = rows.filter((r) => Boolean(r.consumedAt));
    else if (params.status === "pending") rows = rows.filter((r) => !r.consumedAt);
    if (q) {
      rows = rows.filter(
        (r) =>
          r.transactionId.toLowerCase().includes(q) ||
          r.userId.toLowerCase().includes(q) ||
          (r.displayName ?? "").toLowerCase().includes(q) ||
          r.rewardType.toLowerCase().includes(q)
      );
    }

    const total = rows.length;
    const total24h = all.filter((g) => new Date(g.verifiedAt) >= since24h).length;
    const consumedAll = all.filter((g) => Boolean(g.consumedAt)).length;
    return {
      items: rows.slice(offset, offset + limit),
      total,
      page,
      limit,
      totalPages: Math.max(1, Math.ceil(total / limit)),
      summary: { totalAll: all.length, total24h, consumedAll, pendingAll: all.length - consumedAll },
    };
  }

  async listAuditLogs(params: {
    q?: string;
    action?: string;
    entityType?: string;
    page?: number;
    limit?: number;
  }): Promise<PaginatedResult<AdminAuditRow>> {
    const { page, limit, offset } = clampPage(params.page, params.limit);
    const q = params.q?.trim().toLowerCase() ?? "";

    const mapRow = (row: {
      id: string;
      userId: string | null;
      action: string;
      entityType: string;
      entityId: string | null;
      metaJson: unknown;
      createdAt: Date | string;
    }): AdminAuditRow => {
      const meta =
        row.metaJson && typeof row.metaJson === "object" && !Array.isArray(row.metaJson)
          ? (row.metaJson as Record<string, unknown>)
          : null;
      return {
        id: row.id,
        userId: row.userId,
        actorEmail: typeof meta?.actorEmail === "string" ? meta.actorEmail : "system",
        actorRole: typeof meta?.actorRole === "string" ? meta.actorRole : "SYSTEM",
        action: row.action,
        entityType: row.entityType,
        entityId: row.entityId,
        reason: typeof meta?.reason === "string" ? meta.reason : null,
        metaJson: meta,
        createdAt: typeof row.createdAt === "string" ? row.createdAt : row.createdAt.toISOString(),
      };
    };

    if (this.prisma) {
      const where: Prisma.AuditLogWhereInput = {};
      if (params.action && params.action !== "ALL") where.action = params.action;
      if (params.entityType && params.entityType !== "ALL") where.entityType = params.entityType;
      if (q) {
        where.OR = [
          { action: { contains: q, mode: "insensitive" } },
          { entityType: { contains: q, mode: "insensitive" } },
          { entityId: { contains: q, mode: "insensitive" } },
        ];
      }
      const [total, logs] = await Promise.all([
        this.prisma.auditLog.count({ where }),
        this.prisma.auditLog.findMany({
          where,
          orderBy: { createdAt: "desc" },
          skip: offset,
          take: limit,
        }),
      ]);
      return {
        items: logs.map(mapRow),
        total,
        page,
        limit,
        totalPages: Math.max(1, Math.ceil(total / limit)),
      };
    }

    let rows = (this.inMem?.auditLogs ?? []).map(mapRow);
    if (params.action && params.action !== "ALL") rows = rows.filter((r) => r.action === params.action);
    if (params.entityType && params.entityType !== "ALL") rows = rows.filter((r) => r.entityType === params.entityType);
    if (q) {
      rows = rows.filter(
        (r) =>
          r.action.toLowerCase().includes(q) ||
          r.actorEmail.toLowerCase().includes(q) ||
          (r.entityId ?? "").toLowerCase().includes(q) ||
          (r.reason ?? "").toLowerCase().includes(q)
      );
    }
    const total = rows.length;
    return { items: rows.slice(offset, offset + limit), total, page, limit, totalPages: Math.max(1, Math.ceil(total / limit)) };
  }

  getStorageMode(): "postgresql" | "memory" {
    return this.prisma ? "postgresql" : "memory";
  }

  async estimatePushRecipients(audience: string, countryCode: string): Promise<number> {
    if (this.prisma) {
      const where: Prisma.UserWhereInput = { status: "ACTIVE" };
      if (countryCode && countryCode !== "ALL") {
        where.profile = { countryCode: countryCode.toUpperCase() };
      }
      if (audience === "REGISTERED") {
        where.identities = { some: { provider: { in: ["google", "apple", "facebook", "snapchat"] } } };
      } else if (audience === "NEW_USERS") {
        where.createdAt = { gte: new Date(Date.now() - 3 * 24 * 60 * 60 * 1000) };
      } else if (audience === "INACTIVE_3D") {
        where.updatedAt = { lt: new Date(Date.now() - 3 * 24 * 60 * 60 * 1000) };
      }
      return this.prisma.user.count({ where });
    }
    let users = [...(this.inMem?.users.values() ?? [])].filter((u) => u.status === "ACTIVE");
    if (countryCode && countryCode !== "ALL") {
      users = users.filter((u) => u.countryCode.toUpperCase() === countryCode.toUpperCase());
    }
    if (audience === "REGISTERED") {
      users = users.filter((u) => (this.inMem?.linkedProvidersByUser.get(u.userId)?.size ?? 0) > 0);
    } else if (audience === "NEW_USERS") {
      const since = Date.now() - 3 * 24 * 60 * 60 * 1000;
      users = users.filter((u) => {
        const created = this.inMem?.userCreatedAt.get(u.userId);
        return created ? Date.parse(created) >= since : true;
      });
    } else if (audience === "INACTIVE_3D") {
      const before = Date.now() - 3 * 24 * 60 * 60 * 1000;
      users = users.filter((u) => {
        const updated = this.inMem?.userUpdatedAt.get(u.userId);
        return updated ? Date.parse(updated) < before : false;
      });
    }
    return users.length;
  }

  async filterEligiblePushDevices(
    audience: "ALL" | "INACTIVE_3D" | "NEW_USERS" | "REGISTERED",
    platform: "ALL" | "ANDROID" | "IOS",
    countryCode: string
  ) {
    const cfg = await this.getConfig();
    const normCountry = (countryCode || "ALL").toUpperCase();
    let devices = cfg.pushDevices.filter((d) => {
      if (platform !== "ALL" && d.platform !== platform) return false;
      if (normCountry !== "ALL" && d.countryCode.toUpperCase() !== normCountry) return false;
      return true;
    });
    if (devices.length === 0 || audience === "ALL") {
      return devices;
    }

    const userIds = [...new Set(devices.map((d) => d.userId))];
    const since3d = new Date(Date.now() - 3 * 24 * 60 * 60 * 1000);
    let eligibleUserIds = new Set<string>();

    if (this.prisma) {
      const where: Prisma.UserWhereInput = { id: { in: userIds }, status: "ACTIVE" };
      if (audience === "REGISTERED") {
        where.identities = { some: { provider: { in: ["google", "apple", "facebook", "snapchat"] } } };
      } else if (audience === "NEW_USERS") {
        where.createdAt = { gte: since3d };
      } else if (audience === "INACTIVE_3D") {
        where.updatedAt = { lt: since3d };
      }
      const rows = await this.prisma.user.findMany({ where, select: { id: true } });
      eligibleUserIds = new Set(rows.map((r) => r.id));
    } else {
      for (const uid of userIds) {
        const u = this.inMem?.users.get(uid);
        if (!u || u.status !== "ACTIVE") continue;
        if (audience === "REGISTERED") {
          if ((this.inMem?.linkedProvidersByUser.get(uid)?.size ?? 0) > 0) eligibleUserIds.add(uid);
        } else if (audience === "NEW_USERS") {
          const created = this.inMem?.userCreatedAt.get(uid);
          if (!created || Date.parse(created) >= since3d.getTime()) eligibleUserIds.add(uid);
        } else if (audience === "INACTIVE_3D") {
          const updated = this.inMem?.userUpdatedAt.get(uid);
          if (updated && Date.parse(updated) < since3d.getTime()) eligibleUserIds.add(uid);
        }
      }
    }

    return devices.filter((d) => eligibleUserIds.has(d.userId));
  }
}

export function createCarromAdminStore(baseStore: ICarromStore, env: AppEnv): CarromAdminStore {
  return new CarromAdminStore(baseStore, env);
}
