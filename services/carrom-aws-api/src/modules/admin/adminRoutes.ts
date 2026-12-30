import crypto from "node:crypto";
import type { FastifyInstance } from "fastify";
import { z } from "zod";
import type { AppEnv } from "../../config/env.js";
import type { ICarromStore } from "../../store/dataStore.js";
import type { AuthoritativeCarromHub } from "../carrom/carromGateway.js";
import {
  AdminRateLimiter,
  AdminTokenService,
  buildClearSessionCookieHeaders,
  buildSessionCookieHeaders,
  extractTrustedClientIp,
  hashAdminPasswordScrypt,
  parseCookieHeader,
  ADMIN_SESSION_COOKIE,
  requireCarromAdmin,
  sha256Hex,
  verifyAdminPasswordScrypt,
  verifyAudioDataUrlMagicBytes,
} from "./adminSecurity.js";
import type { AdminLiveBroker } from "./adminLiveBroker.js";
import type { CarromAdminStore } from "./adminStore.js";
import { CarromPushDispatcher } from "./fcmPushService.js";
import type {
  AdminBanRecord,
  AdminPushCampaignRecord,
  AdminTeamAccount,
  AdminVoiceClipRecord,
  CarromAdminRole,
  PublicAdminAccount,
} from "./adminTypes.js";

const ALL_ROLES: readonly CarromAdminRole[] = ["OWNER", "LIVE_OPS", "SUPPORT", "MODERATOR"];
const LIVEOPS_ROLES: readonly CarromAdminRole[] = ["OWNER", "LIVE_OPS"];
const SUPPORT_ROLES: readonly CarromAdminRole[] = ["OWNER", "SUPPORT"];
const MOD_ROLES: readonly CarromAdminRole[] = ["OWNER", "MODERATOR"];
const MOD_OR_SUPPORT: readonly CarromAdminRole[] = ["OWNER", "SUPPORT", "MODERATOR"];
const OWNER_ONLY: readonly CarromAdminRole[] = ["OWNER"];

function toPublicAdmin(a: AdminTeamAccount): PublicAdminAccount {
  return {
    id: a.id,
    email: a.email,
    displayName: a.displayName,
    role: a.role,
    active: a.active,
    createdAt: a.createdAt,
    lastLoginAt: a.lastLoginAt,
  };
}

const LoginSchema = z
  .object({
    email: z.string().trim().email().max(160),
    password: z.string().min(6).max(128),
    rememberMe: z.boolean().optional().default(true),
  })
  .strict();

const ForceCloseRoomSchema = z
  .object({
    reason: z.string().trim().min(3).max(200),
  })
  .strict();

const MatchmakingUpdateSchema = z
  .object({
    botFallbackDelayMs: z.number().int().min(1000).max(30000),
    turnTimeoutMs: z.number().int().min(10000).max(90000),
    allowBotFallbackGlobal: z.boolean(),
    clubBotDifficulty: z.record(z.string(), z.enum(["casual", "club", "pro", "master"])),
  })
  .strict();

const MatchRefundSchema = z
  .object({
    userId: z.string().uuid(),
    amountCoins: z.number().int().min(1).max(500000),
    reason: z.string().trim().min(4).max(180),
  })
  .strict();

const WalletAdjustSchema = z
  .object({
    currency: z.enum(["coins", "freezes", "golden_keys"]),
    direction: z.enum(["CREDIT", "DEBIT"]),
    amount: z.number().int().min(1).max(1_000_000),
    reason: z.string().trim().min(4).max(180),
    idempotencyKey: z.string().trim().min(6).max(96).optional(),
  })
  .strict();

const PlayerCosmeticSchema = z
  .object({
    action: z.enum(["grant", "revoke", "trial_24h"]),
    cosmeticId: z.string().trim().min(3).max(64),
    reason: z.string().trim().min(3).max(180),
  })
  .strict();

const PlayerStatusSchema = z
  .object({
    status: z.enum(["ACTIVE", "SUSPENDED"]),
    reason: z.string().trim().min(4).max(200),
  })
  .strict();

const ClubsRulesUpdateSchema = z
  .object({
    clubs: z
      .array(
        z.object({
          id: z.string().trim().min(2).max(32),
          name: z.string().trim().min(2).max(64),
          boardId: z.string().trim().min(2).max(64),
          entryCoins: z.number().int().min(0).max(5_000_000),
          prizeCoins: z.number().int().min(0).max(10_000_000),
          unlockLevel: z.number().int().min(1).max(100),
          mode: z.enum(["classic_queen", "disc_pool", "freestyle"]),
          turnTimerSec: z.number().int().min(10).max(90),
          botDifficulty: z.enum(["casual", "club", "pro", "master"]),
          enabled: z.boolean(),
        })
      )
      .min(1)
      .max(20),
    playModes: z.object({
      online1v1: z.boolean(),
      online2v2: z.boolean(),
      onlinePrivateRoom: z.boolean(),
      offlineVsBot: z.boolean(),
      offlinePassAndPlay: z.boolean(),
      trickShots: z.boolean(),
    }),
    xpRules: z.object({
      online1v1Win: z.number().int().min(1).max(2000),
      online2v2Win: z.number().int().min(1).max(2000),
      onlineLoss: z.number().int().min(0).max(1000),
      offlineVsBot: z.number().int().min(0).max(500),
      offlinePassAndPlay: z.number().int().min(0).max(500),
      offlineDailyXpCap: z.number().int().min(0).max(5000),
      xpPerLevel: z.number().int().min(50).max(5000),
      milestones: z
        .array(
          z.object({
            level: z.number().int().min(1).max(100),
            rewardCoins: z.number().int().min(0).max(1_000_000),
            unlockLabel: z.string().trim().min(2).max(80),
          })
        )
        .max(20),
    }),
  })
  .strict();

const ArmoryUpdateSchema = z
  .object({
    coinCost: z.number().int().min(0).max(500_000),
    requiredLevel: z.number().int().min(1).max(100),
    rarity: z.enum(["starter", "classic", "artisan", "signature"]),
    allow24hTrial: z.boolean(),
    featured: z.boolean(),
    enabled: z.boolean(),
  })
  .strict();

const TrickShotUpdateSchema = z
  .object({
    parShots: z.number().int().min(1).max(10),
    maxShots: z.number().int().min(1).max(15),
    coinReward: z.number().int().min(0).max(50_000),
    enabled: z.boolean(),
  })
  .strict();

const RewardsUpdateSchema = z
  .object({
    luckyWheel: z.object({
      freeSpinsPerDay: z.number().int().min(0).max(5),
      maxRewardedSpinsPerDay: z.number().int().min(0).max(10),
      slices: z
        .array(
          z.object({
            index: z.number().int().min(0).max(7),
            id: z.string().min(2).max(32),
            label: z.string().trim().min(2).max(40),
            rewardType: z.enum(["coins", "golden_keys", "freezes", "trial_cosmetic"]),
            coins: z.number().int().min(0).max(500_000),
            keys: z.number().int().min(0).max(50),
            weight: z.number().int().min(0).max(100),
          })
        )
        .length(8),
    }),
    coinBucket: z.object({
      refillMinutes: z.number().int().min(15).max(1440),
      baseCoins: z.number().int().min(50).max(50_000),
      levelBonusPerLevel: z.number().int().min(0).max(5000),
      rewardedMultiplier: z.number().int().min(1).max(5),
    }),
    dailyStreak: z.object({
      days: z
        .array(
          z.object({
            day: z.number().int().min(1).max(7),
            coins: z.number().int().min(0).max(100_000),
            freezes: z.number().int().min(0).max(10),
          })
        )
        .length(7),
      allow2xRewarded: z.boolean(),
    }),
    winChests: z.object({
      slots: z.number().int().min(1).max(6),
      winsPerGoldenKey: z.number().int().min(1).max(20),
      vaultKeyCost: z.number().int().min(1).max(50),
      vaultRewardCoins: z.number().int().min(50).max(500_000),
      vaultRewardXp: z.number().int().min(0).max(50_000),
      rarities: z.object({
        bronze: z.object({ unlockMinutes: z.number().int().min(1).max(1440), coins: z.number().int().min(0).max(100_000), xp: z.number().int().min(0).max(10_000) }),
        silver: z.object({ unlockMinutes: z.number().int().min(1).max(1440), coins: z.number().int().min(0).max(100_000), xp: z.number().int().min(0).max(10_000) }),
        gold: z.object({ unlockMinutes: z.number().int().min(1).max(1440), coins: z.number().int().min(0).max(100_000), xp: z.number().int().min(0).max(10_000) }),
        emperor: z.object({ unlockMinutes: z.number().int().min(1).max(1440), coins: z.number().int().min(0).max(100_000), xp: z.number().int().min(0).max(10_000) }),
      }),
    }),
    dailyQuests: z
      .array(
        z.object({
          id: z.string().trim().min(2).max(40),
          title: z.string().trim().min(3).max(80),
          target: z.number().int().min(1).max(500),
          rewardCoins: z.number().int().min(0).max(50_000),
          enabled: z.boolean(),
        })
      )
      .min(1)
      .max(12),
  })
  .strict();

const AdsUpdateSchema = z
  .object({
    masterAndroidEnabled: z.boolean(),
    masterIosEnabled: z.boolean(),
    adFreeFirstNGames: z.number().int().min(0).max(20),
    interstitialCooldownSec: z.number().int().min(15).max(600),
    bannerRefreshSec: z.number().int().min(30).max(180),
    appOpenCooldownHours: z.number().int().min(1).max(24),
    maxAdsPerSession: z.number().int().min(0).max(100),
    bannerTopInGameplayEnabled: z.boolean(),
    androidAppId: z.string().trim().max(120),
    iosAppId: z.string().trim().max(120),
    androidUnitIds: z.object({
      banner: z.string().trim().max(120),
      interstitial: z.string().trim().max(120),
      rewarded: z.string().trim().max(120),
      rewardedInterstitial: z.string().trim().max(120),
      nativeAdvanced: z.string().trim().max(120),
      appOpen: z.string().trim().max(120),
    }),
    iosUnitIds: z.object({
      banner: z.string().trim().max(120),
      interstitial: z.string().trim().max(120),
      rewarded: z.string().trim().max(120),
      rewardedInterstitial: z.string().trim().max(120),
      nativeAdvanced: z.string().trim().max(120),
      appOpen: z.string().trim().max(120),
    }),
    metaMediation: z.object({
      enabled: z.boolean(),
      appId: z.string().trim().max(64),
      androidPlacementIds: z.object({
        banner: z.string().trim().max(120),
        interstitial: z.string().trim().max(120),
        rewarded: z.string().trim().max(120),
        rewardedInterstitial: z.string().trim().max(120),
        native: z.string().trim().max(120),
        nativeBanner: z.string().trim().max(120),
        mediumRectangle: z.string().trim().max(120),
      }),
      iosPlacementIds: z.object({
        banner: z.string().trim().max(120),
        interstitial: z.string().trim().max(120),
        rewarded: z.string().trim().max(120),
        rewardedInterstitial: z.string().trim().max(120),
        native: z.string().trim().max(120),
        nativeBanner: z.string().trim().max(120),
        mediumRectangle: z.string().trim().max(120),
      }),
    }),
    placements: z
      .array(
        z.object({
          id: z.string().trim().min(3).max(64),
          label: z.string().trim().min(2).max(120),
          group: z.enum(["banner", "interstitial", "native_321", "rewarded", "app_open"]),
          enabled: z.boolean(),
          dailyCap: z.number().int().min(0).max(100),
          cooldownSec: z.number().int().min(0).max(86400),
          unitIdOverrideAndroid: z.string().trim().max(120).default(""),
          unitIdOverrideIos: z.string().trim().max(120).default(""),
        })
      )
      .min(1)
      .max(60),
  })
  .strict();

const CreateBanSchema = z
  .object({
    targetType: z.enum(["USER", "DEVICE", "IP_HASH"]),
    targetValue: z.string().trim().min(2).max(160),
    durationHours: z.number().int().min(0).max(8760).default(0), // 0 = permanent
    reason: z.string().trim().min(4).max(240),
  })
  .strict();

const RevokeBanSchema = z
  .object({
    reason: z.string().trim().min(3).max(240),
  })
  .strict();

const ChatReportActionSchema = z
  .object({
    action: z.enum(["MUTE_1H", "MUTE_24H", "SHADOW_MUTE", "BAN", "DISMISS"]),
    reason: z.string().trim().min(3).max(200),
  })
  .strict();

const BlockedWordsSchema = z
  .object({
    words: z.array(z.string().trim().min(2).max(40)).max(500),
  })
  .strict();

const CreateVoiceClipSchema = z
  .object({
    clipId: z.string().trim().regex(/^[a-z0-9_-]{4,64}$/),
    title: z.string().trim().min(2).max(80),
    captionText: z.string().trim().min(2).max(100),
    language: z.enum(["hi-IN", "gu-IN", "en-IN", "mr-IN", "pa-IN", "ta-IN", "te-IN", "bn-IN"]),
    triggerType: z.enum(["MANUAL_SOUNDBOARD", "ON_QUEEN_POCKET", "ON_QUEEN_COVER", "ON_FOUL", "ON_WIN"]),
    durationMs: z.number().int().min(200).max(5000),
    audioDataUrl: z.string().max(400_000).optional(),
  })
  .strict();

const VoiceClipStatusSchema = z
  .object({
    status: z.enum(["APPROVED", "MUTED", "REJECTED"]),
    reason: z.string().trim().min(3).max(200),
  })
  .strict();

const PushCreateSchema = z
  .object({
    title: z.string().trim().min(2).max(80),
    body: z.string().trim().min(3).max(240),
    deepLink: z.string().trim().max(120).default("carromclash://lobby"),
    audience: z.enum(["ALL", "INACTIVE_3D", "NEW_USERS", "REGISTERED"]).default("ALL"),
    platform: z.enum(["ALL", "ANDROID", "IOS"]).default("ALL"),
    countryCode: z.string().trim().min(2).max(3).default("ALL"),
    scheduledFor: z.string().trim().max(40).nullable().optional(),
  })
  .strict();

const AppControlUpdateSchema = z
  .object({
    maintenanceMode: z.boolean(),
    maintenanceMessage: z.string().trim().min(4).max(240),
    minAndroidVersionCode: z.number().int().min(1).max(9999),
    minIosBuildNumber: z.number().int().min(1).max(9999),
    latestVersionName: z.string().trim().min(3).max(24),
    forceUpdate: z.boolean(),
    lobbyAnnouncementBanner: z.string().trim().max(160),
    eventCoinMultiplier: z.number().min(1).max(5),
    playStoreUrl: z.string().trim().url().max(240),
    appStoreUrl: z.string().trim().url().max(240),
  })
  .strict();

const MaintenanceToggleSchema = z
  .object({
    enabled: z.boolean(),
    message: z.string().trim().min(4).max(240).optional(),
    clearQueues: z.boolean().optional().default(true),
    closeWaitingRooms: z.boolean().optional().default(true),
  })
  .strict();

const CreateTeamMemberSchema = z
  .object({
    email: z.string().trim().email().max(160),
    displayName: z.string().trim().min(2).max(60),
    role: z.enum(["OWNER", "LIVE_OPS", "SUPPORT", "MODERATOR"]),
    password: z.string().min(10).max(128),
  })
  .strict();

const UpdateTeamMemberSchema = z
  .object({
    displayName: z.string().trim().min(2).max(60).optional(),
    role: z.enum(["OWNER", "LIVE_OPS", "SUPPORT", "MODERATOR"]).optional(),
    active: z.boolean().optional(),
    newPassword: z.string().min(10).max(128).optional(),
  })
  .strict();

function mapCoreRoleToCarromRole(coreRole?: string): CarromAdminRole {
  switch (coreRole) {
    case "SUPER_ADMIN":
      return "OWNER";
    case "LIVE_OPS":
      return "LIVE_OPS";
    case "RISK":
      return "MODERATOR";
    default:
      return "SUPPORT";
  }
}

export function registerCarromAdminRoutes(
  app: FastifyInstance,
  env: AppEnv,
  baseStore: ICarromStore,
  adminStore: CarromAdminStore,
  hub: AuthoritativeCarromHub,
  liveBroker?: AdminLiveBroker
) {
  const adminTokens = new AdminTokenService(env);
  const limiter = new AdminRateLimiter(baseStore.getRedisClient?.() ?? null);
  const pushDispatcher = new CarromPushDispatcher(env);
  const isProd = env.NODE_ENV === "production";

  if (liveBroker) {
    liveBroker.registerWsRoute(app, adminTokens);
  }

  const buildServerContext = () => {
    const stats = hub.getStats();
    const isLocal = env.NODE_ENV !== "production";
    return {
      environment: env.NODE_ENV,
      isLocal,
      hostLabel: isLocal
        ? `Local Test Server (${env.HOST === "0.0.0.0" ? "127.0.0.1" : env.HOST}:${env.PORT})`
        : env.PUBLIC_API_BASE_URL.replace(/^https?:\/\//, ""),
      publicApiBaseUrl: isLocal
        ? `http://127.0.0.1:${env.PORT}`
        : env.PUBLIC_API_BASE_URL,
      storageMode: adminStore.getStorageMode(),
      liveClients: stats.connectedClients,
      activeRooms: stats.activeRooms,
      queuedPlayers: stats.queuedPlayers,
    };
  };

  const executeCampaignDispatch = async (campaignId: string): Promise<AdminPushCampaignRecord | null> => {
    const cfg = await adminStore.getConfig();
    const campaign = cfg.pushCampaigns.find((c) => c.id === campaignId);
    if (!campaign) return null;
    const devices = await adminStore.filterEligiblePushDevices(
      campaign.audience,
      campaign.platform,
      campaign.countryCode
    );
    const result = await pushDispatcher.dispatchCampaign(campaign, devices);
    const freshCfg = await adminStore.getConfig();
    const target = freshCfg.pushCampaigns.find((c) => c.id === campaignId);
    if (!target) return null;
    target.status = result.status;
    target.deliveryMode = result.deliveryMode;
    if (result.remoteCampaignId) target.remoteCampaignId = result.remoteCampaignId;
    target.targetedDevices = result.targetedDevices;
    target.deliveredCount = result.deliveredCount;
    target.failedCount = result.failedCount;
    target.errorSummary = result.errorSummary;
    target.sentAt = new Date().toISOString();
    if (result.invalidTokens.length > 0) {
      const dead = new Set(result.invalidTokens);
      freshCfg.pushDevices = freshCfg.pushDevices.filter((d) => !dead.has(d.token));
    }
    await adminStore.saveConfig(freshCfg);
    return target;
  };

  // Automatic 15s scheduler for scheduled push campaigns (unref'd so tests exit cleanly)
  if (env.NODE_ENV !== "test") {
    const pushScheduleTimer = setInterval(() => {
      void (async () => {
        try {
          const cfg = await adminStore.getConfig();
          const nowMs = Date.now();
          const due = cfg.pushCampaigns.filter(
            (c) => c.status === "SCHEDULED" && c.scheduledFor && Date.parse(c.scheduledFor) <= nowMs
          );
          for (const c of due) {
            await executeCampaignDispatch(c.id);
            liveBroker?.publish("push", { action: "PUSH_SCHEDULED_DISPATCHED", entityId: c.id });
          }
        } catch {
          // keep scheduler resilient
        }
      })();
    }, 15_000);
    pushScheduleTimer.unref();
    app.addHook("onClose", async () => {
      clearInterval(pushScheduleTimer);
    });
  }

  // Hydrate live hub matchmaking settings from persisted config on startup
  void adminStore
    .getConfig()
    .then((cfg) => {
      if (env.NODE_ENV !== "test") {
        hub.updateMatchmakingRuntime({
          botFallbackDelayMs: cfg.matchmaking.botFallbackDelayMs,
          turnTimeoutMs: cfg.matchmaking.turnTimeoutMs,
          clubBotDifficulty: cfg.matchmaking.clubBotDifficulty,
        });
      }
    })
    .catch(() => undefined);

  // ---------------------------------------------------------------------------
  // 0. ADMIN AUTHENTICATION
  // ---------------------------------------------------------------------------
  app.post("/v1/admin/auth/login", async (req, reply) => {
    const parsed = LoginSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Please enter a valid email and password.",
      });
    }

    const clientIp = extractTrustedClientIp(req, env.TRUST_PROXY_HOPS);
    const ipHash = sha256Hex(clientIp);
    const emailKey = parsed.data.email.toLowerCase();

    const rl = await limiter.consume(`login:${ipHash}:${emailKey}`, 10, 5 * 60_000, isProd);
    if (!rl.allowed) {
      return reply.code(429).send({
        statusCode: 429,
        code: "LOGIN_RATE_LIMITED",
        retryAfterSec: rl.retryAfterSec,
        message: `Too many login attempts. Please wait ${rl.retryAfterSec} seconds and try again.`,
      });
    }

    const cfg = await adminStore.getConfig();
    let matchedAccount = cfg.adminTeam.find((a) => a.email.toLowerCase() === emailKey);
    let authedAdmin: { id: string; email: string; displayName: string; role: CarromAdminRole } | null = null;

    if (matchedAccount && matchedAccount.active && verifyAdminPasswordScrypt(parsed.data.password, matchedAccount.passwordHash)) {
      matchedAccount.lastLoginAt = new Date().toISOString();
      await adminStore.saveConfig(cfg);
      authedAdmin = {
        id: matchedAccount.id,
        email: matchedAccount.email,
        displayName: matchedAccount.displayName,
        role: matchedAccount.role,
      };
    } else if (env.PLATFORM_CORE_URL && env.NODE_ENV !== "test") {
      // Optional federated login against Platform Core so existing founder account works seamlessly
      try {
        const coreRes = await fetch(`${env.PLATFORM_CORE_URL.replace(/\/+$/, "")}/v1/admin/login`, {
          method: "POST",
          headers: { "content-type": "application/json" },
          body: JSON.stringify({ email: emailKey, password: parsed.data.password }),
          signal: AbortSignal.timeout(3000),
        });
        if (coreRes.ok) {
          const coreBody = (await coreRes.json()) as {
            admin?: { id?: string; email?: string; displayName?: string; role?: string };
          };
          if (coreBody.admin?.email) {
            authedAdmin = {
              id: coreBody.admin.id ?? `core_${sha256Hex(emailKey).slice(0, 12)}`,
              email: coreBody.admin.email,
              displayName: coreBody.admin.displayName ?? "Studio Owner",
              role: mapCoreRoleToCarromRole(coreBody.admin.role),
            };
          }
        }
      } catch {
        // Fall through to standard 401
      }
    }

    if (!authedAdmin) {
      return reply.code(401).send({
        statusCode: 401,
        code: "INVALID_CREDENTIALS",
        message: "Invalid email or password.",
      });
    }

    const token = await adminTokens.signToken({
      sub: authedAdmin.id,
      email: authedAdmin.email,
      displayName: authedAdmin.displayName,
      role: authedAdmin.role,
    });
    const csrfToken = crypto.randomBytes(24).toString("base64url");
    const maxAgeSec = parsed.data.rememberMe ? 8 * 3600 : 2 * 3600;

    reply.header("Set-Cookie", buildSessionCookieHeaders(token, csrfToken, isProd, maxAgeSec));

    await adminStore.recordAudit({
      actor: { id: authedAdmin.id, email: authedAdmin.email, role: authedAdmin.role, ipHash },
      action: "ADMIN_LOGIN",
      entityType: "admin_session",
      entityId: authedAdmin.id,
      reason: "Admin Console sign-in",
    });

    return reply.send({
      admin: authedAdmin,
      csrfToken,
      accessToken: token,
      expiresInSec: maxAgeSec,
    });
  });

  app.post("/v1/admin/auth/logout", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    reply.header("Set-Cookie", buildClearSessionCookieHeaders(isProd));
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "ADMIN_LOGOUT",
      entityType: "admin_session",
      entityId: claims.sub,
      reason: "Signed out",
    });
    return reply.send({ ok: true });
  });

  app.get("/v1/admin/auth/session", async (req, reply) => {
    const cookies = parseCookieHeader(req.headers.cookie);
    const authHeader = req.headers.authorization;
    const rawToken = authHeader?.startsWith("Bearer ")
      ? authHeader.slice(7).trim()
      : cookies[ADMIN_SESSION_COOKIE] ?? "";
    if (!rawToken) {
      return reply.send({ authenticated: false, admin: null });
    }
    const claims = await adminTokens.verifyToken(rawToken);
    if (!claims) {
      return reply.send({ authenticated: false, admin: null });
    }
    return reply.send({
      authenticated: true,
      admin: {
        id: claims.sub,
        email: claims.email,
        displayName: claims.displayName,
        role: claims.role,
      },
    });
  });

  app.get("/v1/admin/auth/me", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    return reply.send({
      admin: {
        id: claims.sub,
        email: claims.email,
        displayName: claims.displayName,
        role: claims.role,
      },
    });
  });

  // ---------------------------------------------------------------------------
  // 1. DASHBOARD
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/dashboard", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const q = req.query as { range?: string };
    const rangeDays: 7 | 30 | 90 = q.range === "90d" ? 90 : q.range === "30d" ? 30 : 7;
    const stats = hub.getStats();
    const breakdown = hub.getTelemetryBreakdown();
    const dashboard = await adminStore.getDashboardStats(rangeDays, {
      connectedClients: stats.connectedClients,
      activeRooms: stats.activeRooms,
      queuedPlayers: stats.queuedPlayers,
      mode1v1Tables: breakdown.mode1v1Tables,
      mode2v2Tables: breakdown.mode2v2Tables,
      privateRooms: breakdown.privateRooms,
      humanVsHumanTables: breakdown.humanVsHumanTables ?? 0,
      humanVsBotTables: breakdown.humanVsBotTables ?? 0,
      activeHumanPlayers: breakdown.activeHumanPlayers ?? 0,
      activeBotPlayers: breakdown.activeBotPlayers ?? 0,
    });
    return reply.send(dashboard);
  });

  // ---------------------------------------------------------------------------
  // 2. LIVE TABLES & MATCHMAKING
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/live-tables", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const cfg = await adminStore.getConfig();
    const q = req.query as { clubId?: string; format?: string; humansOnly?: string; opponent?: string };
    const opponent = q.opponent === "human" || q.opponent === "bot" ? q.opponent : q.humansOnly === "true" ? "human" : "all";
    let rooms = hub.getLiveRoomsSnapshot({ includeBots: opponent !== "human" });
    if (opponent === "bot") rooms = rooms.filter((r) => r.hasBot);
    if (q.clubId && q.clubId !== "ALL") rooms = rooms.filter((r) => r.clubId === q.clubId);
    if (q.format && q.format !== "ALL") rooms = rooms.filter((r) => r.format === q.format);

    return reply.send({
      stats: hub.getStats(),
      breakdown: hub.getTelemetryBreakdown(),
      clubCounts: hub.getClubLiveCounts(),
      matchmaking: {
        ...cfg.matchmaking,
        runtime: hub.getMatchmakingRuntime(),
      },
      rooms,
    });
  });

  app.post("/v1/admin/live-tables/:roomId/force-close", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, MOD_ROLES);
    if (!claims) return;
    const { roomId } = req.params as { roomId: string };
    const parsed = ForceCloseRoomSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "A reason is required." });
    }
    const res = await hub.forceCloseRoom(roomId, parsed.data.reason);
    if (!res.closed) {
      return reply.code(404).send({ statusCode: 404, code: "ROOM_NOT_FOUND", message: "Live room not found." });
    }
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "LIVE_ROOM_FORCE_CLOSED",
      entityType: "live_room",
      entityId: roomId,
      reason: parsed.data.reason,
      meta: res,
    });
    return reply.send(res);
  });

  app.put("/v1/admin/matchmaking", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, LIVEOPS_ROLES);
    if (!claims) return;
    const parsed = MatchmakingUpdateSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid matchmaking settings.",
      });
    }
    const cfg = await adminStore.getConfig();
    cfg.matchmaking = parsed.data;
    await adminStore.saveConfig(cfg);
    hub.updateMatchmakingRuntime({
      botFallbackDelayMs: parsed.data.botFallbackDelayMs,
      turnTimeoutMs: parsed.data.turnTimeoutMs,
      clubBotDifficulty: parsed.data.clubBotDifficulty,
    });
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "MATCHMAKING_UPDATED",
      entityType: "matchmaking",
      entityId: "global",
      reason: "Updated matchmaking and bot settings",
      meta: parsed.data,
    });
    return reply.send({ ok: true, matchmaking: cfg.matchmaking });
  });

  // ---------------------------------------------------------------------------
  // 3. MATCH HISTORY & DISPUTES
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/matches", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const q = req.query as Record<string, string | undefined>;
    const res = await adminStore.listMatches({
      q: q.q,
      mode: q.mode,
      format: q.format,
      flaggedOnly: q.flaggedOnly === "true",
      sortBy: q.sortBy,
      sortDir: q.sortDir === "asc" ? "asc" : "desc",
      page: Number(q.page) || 1,
      limit: Number(q.limit) || 20,
    });
    return reply.send(res);
  });

  app.post("/v1/admin/matches/:matchId/refund", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, SUPPORT_ROLES);
    if (!claims) return;
    const { matchId } = req.params as { matchId: string };
    const parsed = MatchRefundSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid refund request.",
      });
    }
    const res = await adminStore.adjustPlayerWallet(
      parsed.data.userId,
      {
        currency: "coins",
        direction: "CREDIT",
        amount: parsed.data.amountCoins,
        reason: `Match refund (${matchId.slice(0, 8)}): ${parsed.data.reason}`,
        idempotencyKey: `match_refund_${matchId}_${parsed.data.userId}`,
      },
      { id: claims.sub, email: claims.email, role: claims.role }
    );
    return reply.send({ ok: true, ...res });
  });

  // ---------------------------------------------------------------------------
  // 4. PLAYERS DIRECTORY & 360 DETAIL
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/players/summary", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const summary = await adminStore.getPlayersSummary(hub.getConnectedUserIds());
    return reply.send(summary);
  });

  app.get("/v1/admin/players", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const q = req.query as Record<string, string | undefined>;
    const res = await adminStore.listPlayers({
      q: q.q,
      provider: q.provider,
      status: q.status,
      activity: q.activity,
      country: q.country,
      onlineUserIds: q.activity === "online" ? hub.getConnectedUserIds() : undefined,
      minLevel: q.minLevel ? Number(q.minLevel) : undefined,
      minElo: q.minElo ? Number(q.minElo) : undefined,
      sortBy: q.sortBy,
      sortDir: q.sortDir === "asc" ? "asc" : "desc",
      page: Number(q.page) || 1,
      limit: Number(q.limit) || 20,
    });
    return reply.send(res);
  });

  app.get("/v1/admin/players/:userId", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const { userId } = req.params as { userId: string };
    const detail = await adminStore.getPlayerDetail(userId);
    if (!detail) {
      return reply.code(404).send({ statusCode: 404, code: "PLAYER_NOT_FOUND", message: "Player not found." });
    }
    return reply.send(detail);
  });

  app.post("/v1/admin/players/:userId/wallet", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, SUPPORT_ROLES);
    if (!claims) return;
    const { userId } = req.params as { userId: string };
    const parsed = WalletAdjustSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid wallet adjustment.",
      });
    }
    const res = await adminStore.adjustPlayerWallet(
      userId,
      {
        currency: parsed.data.currency,
        direction: parsed.data.direction,
        amount: parsed.data.amount,
        reason: parsed.data.reason,
        idempotencyKey: parsed.data.idempotencyKey ?? `${Date.now()}_${crypto.randomBytes(4).toString("hex")}`,
      },
      { id: claims.sub, email: claims.email, role: claims.role }
    );
    return reply.send({ ok: true, ...res });
  });

  app.post("/v1/admin/players/:userId/cosmetics", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, SUPPORT_ROLES);
    if (!claims) return;
    const { userId } = req.params as { userId: string };
    const parsed = PlayerCosmeticSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid cosmetic request.",
      });
    }
    const res = await adminStore.managePlayerCosmetic(userId, parsed.data, {
      id: claims.sub,
      email: claims.email,
      role: claims.role,
    });
    return reply.send(res);
  });

  app.post("/v1/admin/players/:userId/sessions/revoke", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, MOD_OR_SUPPORT);
    if (!claims) return;
    const { userId } = req.params as { userId: string };
    const body = (req.body ?? {}) as { reason?: string };
    const reason = (body.reason || "Forced sign-out by admin").trim().slice(0, 180);
    await baseStore.revokeAllRefreshTokens(userId);
    hub.disconnectUser(userId);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "PLAYER_SESSIONS_REVOKED",
      entityType: "user",
      entityId: userId,
      targetUserId: userId,
      reason,
    });
    return reply.send({ ok: true });
  });

  app.post("/v1/admin/players/:userId/status", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, MOD_ROLES);
    if (!claims) return;
    const { userId } = req.params as { userId: string };
    const parsed = PlayerStatusSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Invalid status payload." });
    }
    const res = await adminStore.updatePlayerStatus(userId, parsed.data.status, parsed.data.reason, {
      id: claims.sub,
      email: claims.email,
      role: claims.role,
    });
    if (parsed.data.status === "SUSPENDED") {
      hub.disconnectUser(userId);
    }
    return reply.send(res);
  });

  // ---------------------------------------------------------------------------
  // 5. WALLET & COIN LEDGER
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/wallet/ledger", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const q = req.query as Record<string, string | undefined>;
    const res = await adminStore.listWalletLedger({
      q: q.q,
      currency: q.currency,
      direction: q.direction,
      reason: q.reason,
      minAmount: q.minAmount ? Number(q.minAmount) : undefined,
      page: Number(q.page) || 1,
      limit: Number(q.limit) || 25,
    });
    return reply.send(res);
  });

  app.get("/v1/admin/wallet/summary", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const q = req.query as { range?: string };
    const rangeDays: 7 | 30 = q.range === "30d" ? 30 : 7;
    const summary = await adminStore.getWalletSummary(rangeDays);
    return reply.send(summary);
  });

  // ---------------------------------------------------------------------------
  // 6. CLUBS, MODES & RULES
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/clubs-rules", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const cfg = await adminStore.getConfig();
    return reply.send({
      clubs: cfg.clubs,
      playModes: cfg.playModes,
      xpRules: cfg.xpRules,
      liveCounts: hub.getClubLiveCounts(),
      updatedAt: cfg.updatedAt,
    });
  });

  app.put("/v1/admin/clubs-rules", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, LIVEOPS_ROLES);
    if (!claims) return;
    const parsed = ClubsRulesUpdateSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid clubs & rules payload.",
      });
    }
    const cfg = await adminStore.getConfig();
    cfg.clubs = parsed.data.clubs;
    cfg.playModes = parsed.data.playModes;
    cfg.xpRules = parsed.data.xpRules;
    for (const c of parsed.data.clubs) {
      cfg.matchmaking.clubBotDifficulty[c.id] = c.botDifficulty;
    }
    const saved = await adminStore.saveConfig(cfg);
    hub.updateMatchmakingRuntime({
      clubBotDifficulty: cfg.matchmaking.clubBotDifficulty,
    });
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "CLUBS_RULES_UPDATED",
      entityType: "clubs_rules",
      entityId: "global",
      reason: "Updated City Clubs, Play Modes & XP Rules",
    });
    return reply.send({
      ok: true,
      clubs: saved.clubs,
      playModes: saved.playModes,
      xpRules: saved.xpRules,
      updatedAt: saved.updatedAt,
    });
  });

  // ---------------------------------------------------------------------------
  // 7. ARMORY CATALOG
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/armory", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const items = await adminStore.getArmoryCatalogWithStats();
    return reply.send({ items });
  });

  app.put("/v1/admin/armory/:itemId", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, LIVEOPS_ROLES);
    if (!claims) return;
    const { itemId } = req.params as { itemId: string };
    const parsed = ArmoryUpdateSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid armory item settings.",
      });
    }
    const cfg = await adminStore.getConfig();
    if (!cfg.armoryOverrides[itemId]) {
      return reply.code(404).send({ statusCode: 404, code: "COSMETIC_NOT_FOUND", message: "Armory item not found." });
    }
    cfg.armoryOverrides[itemId] = parsed.data;
    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "ARMORY_ITEM_UPDATED",
      entityType: "armory",
      entityId: itemId,
      reason: "Updated armory item pricing/eligibility",
      meta: parsed.data,
    });
    const items = await adminStore.getArmoryCatalogWithStats();
    return reply.send({ ok: true, item: items.find((i) => i.id === itemId) });
  });

  // ---------------------------------------------------------------------------
  // 8. TRICK SHOTS MANAGER
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/trick-shots", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const levels = await adminStore.getTrickShotsWithAnalytics();
    return reply.send({ levels });
  });

  app.put("/v1/admin/trick-shots/:levelId", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, LIVEOPS_ROLES);
    if (!claims) return;
    const { levelId } = req.params as { levelId: string };
    const parsed = TrickShotUpdateSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid Trick Shot settings.",
      });
    }
    if (parsed.data.parShots > parsed.data.maxShots) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Par shots cannot be greater than max shots.",
      });
    }
    const cfg = await adminStore.getConfig();
    if (!cfg.trickShotOverrides[levelId]) {
      return reply.code(404).send({ statusCode: 404, code: "LEVEL_NOT_FOUND", message: "Level not found." });
    }
    cfg.trickShotOverrides[levelId] = parsed.data;
    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "TRICK_SHOT_UPDATED",
      entityType: "trick_shot",
      entityId: levelId,
      reason: `Updated Trick Shot Level #${levelId}`,
      meta: parsed.data,
    });
    const levels = await adminStore.getTrickShotsWithAnalytics();
    return reply.send({ ok: true, level: levels.find((l) => String(l.id) === levelId) });
  });

  // ---------------------------------------------------------------------------
  // 9. DAILY REWARDS & RETENTION
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/rewards", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const res = await adminStore.getRewardsWithAnalytics();
    return reply.send(res);
  });

  app.put("/v1/admin/rewards", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, LIVEOPS_ROLES);
    if (!claims) return;
    const parsed = RewardsUpdateSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid rewards configuration.",
      });
    }
    const totalWeight = parsed.data.luckyWheel.slices.reduce((sum, s) => sum + s.weight, 0);
    if (totalWeight !== 100) {
      return reply.code(400).send({
        statusCode: 400,
        code: "INVALID_WHEEL_WEIGHTS",
        message: `Lucky Wheel drop chances must add up to exactly 100% (currently ${totalWeight}%).`,
      });
    }
    const cfg = await adminStore.getConfig();
    cfg.rewards = parsed.data;
    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "REWARDS_CONFIG_UPDATED",
      entityType: "rewards",
      entityId: "global",
      reason: "Updated Lucky Wheel, Coin Bucket, Streak, Chests & Daily Quests",
    });
    return reply.send({ ok: true, config: cfg.rewards });
  });

  // ---------------------------------------------------------------------------
  // 10. ADS CONTROL & REWARDED SSV AUDIT LOG
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/ads", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const cfg = await adminStore.getConfig();
    return reply.send({ ads: cfg.ads, updatedAt: cfg.updatedAt });
  });

  app.put("/v1/admin/ads", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, LIVEOPS_ROLES);
    if (!claims) return;
    const parsed = AdsUpdateSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid ads configuration.",
      });
    }
    const cfg = await adminStore.getConfig();
    cfg.ads = parsed.data;
    const saved = await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "ADS_CONFIG_UPDATED",
      entityType: "ads_control",
      entityId: "carrom_clash_021",
      reason: "Updated Google AdMob & Meta Audience Network mediation settings",
      meta: {
        masterAndroidEnabled: parsed.data.masterAndroidEnabled,
        masterIosEnabled: parsed.data.masterIosEnabled,
        bannerRefreshSec: parsed.data.bannerRefreshSec,
        placementCount: parsed.data.placements.length,
      },
    });
    return reply.send({ ok: true, ads: saved.ads, updatedAt: saved.updatedAt });
  });

  app.get("/v1/admin/ads/ssv-grants", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const q = req.query as Record<string, string | undefined>;
    const res = await adminStore.listSsvGrants({
      q: q.q,
      rewardType: q.rewardType,
      status: q.status,
      page: Number(q.page) || 1,
      limit: Number(q.limit) || 25,
    });
    return reply.send(res);
  });

  // ---------------------------------------------------------------------------
  // 11. MODERATION, BANS, CHAT & VOICE CLIPS
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/moderation", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const cfg = await adminStore.getConfig();
    return reply.send({
      bans: cfg.moderation.bans,
      chatReports: cfg.moderation.chatReports,
      blockedWords: cfg.moderation.blockedWords,
      voiceClips: cfg.moderation.voiceClips,
      globalVoiceMute: cfg.moderation.globalVoiceMute,
    });
  });

  app.post("/v1/admin/moderation/bans", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, MOD_ROLES);
    if (!claims) return;
    const parsed = CreateBanSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid ban details.",
      });
    }
    const cfg = await adminStore.getConfig();
    const now = new Date();
    const expiresAt =
      parsed.data.durationHours > 0
        ? new Date(now.getTime() + parsed.data.durationHours * 3600 * 1000).toISOString()
        : null;

    let targetDisplayName: string | undefined;
    if (parsed.data.targetType === "USER" && /^[0-9a-f-]{36}$/i.test(parsed.data.targetValue)) {
      const detail = await adminStore.getPlayerDetail(parsed.data.targetValue);
      if (detail) {
        targetDisplayName = detail.player.displayName;
        await adminStore.updatePlayerStatus(
          parsed.data.targetValue,
          "SUSPENDED",
          parsed.data.reason,
          { id: claims.sub, email: claims.email, role: claims.role }
        );
        hub.disconnectUser(parsed.data.targetValue);
      }
    }

    const record: AdminBanRecord = {
      id: crypto.randomUUID(),
      targetType: parsed.data.targetType,
      targetValue: parsed.data.targetValue,
      targetDisplayName,
      reason: parsed.data.reason,
      expiresAt,
      status: "ACTIVE",
      createdBy: claims.email,
      createdAt: now.toISOString(),
    };
    cfg.moderation.bans.unshift(record);
    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "BAN_ISSUED",
      entityType: "ban",
      entityId: record.id,
      reason: parsed.data.reason,
      meta: { targetType: record.targetType, targetValue: record.targetValue, expiresAt },
    });
    return reply.code(201).send({ ok: true, ban: record });
  });

  app.post("/v1/admin/moderation/bans/:banId/revoke", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, MOD_ROLES);
    if (!claims) return;
    const { banId } = req.params as { banId: string };
    const parsed = RevokeBanSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Reason is required." });
    }
    const cfg = await adminStore.getConfig();
    const ban = cfg.moderation.bans.find((b) => b.id === banId);
    if (!ban) return reply.code(404).send({ statusCode: 404, code: "BAN_NOT_FOUND", message: "Ban record not found." });

    ban.status = "REVOKED";
    ban.revokedBy = claims.email;
    ban.revokedAt = new Date().toISOString();
    ban.revokeReason = parsed.data.reason;
    await adminStore.saveConfig(cfg);

    if (ban.targetType === "USER" && /^[0-9a-f-]{36}$/i.test(ban.targetValue)) {
      await adminStore
        .updatePlayerStatus(ban.targetValue, "ACTIVE", `Ban revoked: ${parsed.data.reason}`, {
          id: claims.sub,
          email: claims.email,
          role: claims.role,
        })
        .catch(() => undefined);
    }

    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "BAN_REVOKED",
      entityType: "ban",
      entityId: ban.id,
      reason: parsed.data.reason,
    });
    return reply.send({ ok: true, ban });
  });

  app.post("/v1/admin/moderation/chat-reports/:reportId/action", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, MOD_ROLES);
    if (!claims) return;
    const { reportId } = req.params as { reportId: string };
    const parsed = ChatReportActionSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Invalid moderation action." });
    }
    const cfg = await adminStore.getConfig();
    const report = cfg.moderation.chatReports.find((r) => r.id === reportId);
    if (!report) {
      return reply.code(404).send({ statusCode: 404, code: "REPORT_NOT_FOUND", message: "Chat report not found." });
    }
    report.status = "RESOLVED";
    report.resolutionAction = parsed.data.action;
    report.resolutionReason = parsed.data.reason;
    report.resolvedBy = claims.email;
    report.resolvedAt = new Date().toISOString();

    if (parsed.data.action === "BAN" && /^[0-9a-f-]{36}$/i.test(report.reportedUserId)) {
      await adminStore
        .updatePlayerStatus(report.reportedUserId, "SUSPENDED", parsed.data.reason, {
          id: claims.sub,
          email: claims.email,
          role: claims.role,
        })
        .catch(() => undefined);
      hub.disconnectUser(report.reportedUserId);
    }

    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: `CHAT_REPORT_${parsed.data.action}`,
      entityType: "chat_report",
      entityId: report.id,
      reason: parsed.data.reason,
      meta: { reportedUserId: report.reportedUserId },
    });
    return reply.send({ ok: true, report });
  });

  app.put("/v1/admin/moderation/blocked-words", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, MOD_ROLES);
    if (!claims) return;
    const parsed = BlockedWordsSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Invalid word list." });
    }
    const unique = [...new Set(parsed.data.words.map((w) => w.toLowerCase()))].sort();
    const cfg = await adminStore.getConfig();
    cfg.moderation.blockedWords = unique;
    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "BLOCKED_WORDS_UPDATED",
      entityType: "chat_filter",
      entityId: "blocked_words",
      reason: `Updated blocked words list (${unique.length} words)`,
    });
    return reply.send({ ok: true, blockedWords: unique });
  });

  app.post("/v1/admin/moderation/voice-clips", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, MOD_ROLES);
    if (!claims) return;
    const parsed = CreateVoiceClipSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid voice clip details.",
      });
    }
    if (parsed.data.audioDataUrl) {
      const check = verifyAudioDataUrlMagicBytes(parsed.data.audioDataUrl);
      if (!check.valid) {
        return reply.code(400).send({ statusCode: 400, code: "INVALID_AUDIO_FILE", message: check.reason });
      }
    }
    const cfg = await adminStore.getConfig();
    if (cfg.moderation.voiceClips.some((c) => c.clipId === parsed.data.clipId)) {
      return reply.code(409).send({ statusCode: 409, code: "CLIP_EXISTS", message: "A voice clip with this ID already exists." });
    }
    const clip: AdminVoiceClipRecord = {
      clipId: parsed.data.clipId,
      title: parsed.data.title,
      captionText: parsed.data.captionText,
      language: parsed.data.language,
      triggerType: parsed.data.triggerType,
      durationMs: parsed.data.durationMs,
      status: "PENDING_APPROVAL",
      audioDataUrl: parsed.data.audioDataUrl,
      updatedBy: claims.email,
      updatedAt: new Date().toISOString(),
    };
    cfg.moderation.voiceClips.unshift(clip);
    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "VOICE_CLIP_UPLOADED",
      entityType: "voice_clip",
      entityId: clip.clipId,
      reason: `Uploaded "${clip.title}"`,
    });
    return reply.code(201).send({ ok: true, clip });
  });

  app.post("/v1/admin/moderation/voice-clips/:clipId/status", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, MOD_ROLES);
    if (!claims) return;
    const { clipId } = req.params as { clipId: string };
    const parsed = VoiceClipStatusSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Reason is required." });
    }
    const cfg = await adminStore.getConfig();
    const clip = cfg.moderation.voiceClips.find((c) => c.clipId === clipId);
    if (!clip) {
      return reply.code(404).send({ statusCode: 404, code: "CLIP_NOT_FOUND", message: "Voice clip not found." });
    }
    clip.status = parsed.data.status;
    clip.updatedBy = claims.email;
    clip.updatedAt = new Date().toISOString();
    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: `VOICE_CLIP_${parsed.data.status}`,
      entityType: "voice_clip",
      entityId: clipId,
      reason: parsed.data.reason,
    });
    return reply.send({ ok: true, clip });
  });

  app.post("/v1/admin/moderation/voice-global-mute", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, MOD_ROLES);
    if (!claims) return;
    const body = (req.body ?? {}) as { muted?: boolean; reason?: string };
    const cfg = await adminStore.getConfig();
    cfg.moderation.globalVoiceMute = Boolean(body.muted);
    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: cfg.moderation.globalVoiceMute ? "GLOBAL_VOICE_MUTED" : "GLOBAL_VOICE_UNMUTED",
      entityType: "voice_clip",
      entityId: "global",
      reason: (body.reason || "Toggled global voice mute").slice(0, 180),
    });
    return reply.send({ ok: true, globalVoiceMute: cfg.moderation.globalVoiceMute });
  });

  // ---------------------------------------------------------------------------
  // 12. PUSH NOTIFICATIONS, APP CONTROL, TEAM & AUDIT LOGS
  // ---------------------------------------------------------------------------
  app.get("/v1/admin/system/push", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const [cfg, remoteCounts, remoteCampaigns] = await Promise.all([
      adminStore.getConfig(),
      pushDispatcher.fetchPushCenterDeviceCounts(),
      pushDispatcher.fetchPushCenterCampaigns(50),
    ]);
    const localAndroid = cfg.pushDevices.filter((d) => d.platform === "ANDROID").length;
    const localIos = cfg.pushDevices.filter((d) => d.platform === "IOS").length;
    const androidCount = remoteCounts ? remoteCounts.android + localAndroid : localAndroid;
    const iosCount = remoteCounts ? remoteCounts.ios + localIos : localIos;
    const totalDevices = remoteCounts ? remoteCounts.total + cfg.pushDevices.length : cfg.pushDevices.length;

    // Merge live Push Center delivery metrics with local campaign records (no duplicates)
    const remoteById = new Map(remoteCampaigns.map((c) => [c.id, c]));
    const seenRemoteIds = new Set<string>();
    const mergedLocal = cfg.pushCampaigns.map((c) => {
      if (c.remoteCampaignId && remoteById.has(c.remoteCampaignId)) {
        seenRemoteIds.add(c.remoteCampaignId);
        const remote = remoteById.get(c.remoteCampaignId)!;
        return {
          ...c,
          status: remote.status,
          targetedDevices: remote.targetedDevices ?? c.targetedDevices,
          deliveredCount: remote.deliveredCount ?? c.deliveredCount,
          failedCount: remote.failedCount ?? c.failedCount,
          sentAt: remote.sentAt ?? c.sentAt,
        };
      }
      return c;
    });
    const extraRemote = remoteCampaigns.filter((c) => !seenRemoteIds.has(c.id));
    const campaigns = [...mergedLocal, ...extraRemote]
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
      .slice(0, 100);

    return reply.send({
      campaigns,
      providerStatus: {
        ...pushDispatcher.getProviderStatus(),
        registeredDevices: {
          total: totalDevices,
          android: androidCount,
          ios: iosCount,
        },
      },
      serverContext: buildServerContext(),
    });
  });

  app.post("/v1/admin/system/push", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, LIVEOPS_ROLES);
    if (!claims) return;
    const parsed = PushCreateSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid notification campaign.",
      });
    }

    let scheduledIso: string | null = null;
    if (parsed.data.scheduledFor && parsed.data.scheduledFor.trim()) {
      const ts = Date.parse(parsed.data.scheduledFor);
      if (Number.isNaN(ts)) {
        return reply.code(400).send({
          statusCode: 400,
          code: "VALIDATION_ERROR",
          message: "Please choose a valid schedule date and time.",
        });
      }
      if (ts < Date.now() + 30_000) {
        return reply.code(400).send({
          statusCode: 400,
          code: "VALIDATION_ERROR",
          message: "Scheduled time must be at least 1 minute in the future.",
        });
      }
      scheduledIso = new Date(ts).toISOString();
    }

    const estimatedRecipients = await adminStore.estimatePushRecipients(
      parsed.data.audience,
      parsed.data.countryCode
    );
    const matchingDevices = await adminStore.filterEligiblePushDevices(
      parsed.data.audience,
      parsed.data.platform,
      parsed.data.countryCode
    );

    const cfg = await adminStore.getConfig();
    const campaign: AdminPushCampaignRecord = {
      id: crypto.randomUUID(),
      title: parsed.data.title,
      body: parsed.data.body,
      deepLink: parsed.data.deepLink,
      audience: parsed.data.audience,
      platform: parsed.data.platform,
      countryCode: parsed.data.countryCode.toUpperCase(),
      scheduledFor: scheduledIso,
      status: scheduledIso ? "SCHEDULED" : "DRY_RUN",
      deliveryMode: pushDispatcher.getProviderStatus().mode,
      estimatedRecipients,
      targetedDevices: matchingDevices.length,
      deliveredCount: 0,
      failedCount: 0,
      sentAt: null,
      errorSummary: null,
      createdBy: claims.email,
      createdAt: new Date().toISOString(),
    };
    cfg.pushCampaigns.unshift(campaign);
    if (cfg.pushCampaigns.length > 200) cfg.pushCampaigns.length = 200;
    await adminStore.saveConfig(cfg);

    let finalCampaign = campaign;
    if (!scheduledIso) {
      const dispatched = await executeCampaignDispatch(campaign.id);
      if (dispatched) finalCampaign = dispatched;
    }

    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: scheduledIso ? "PUSH_CAMPAIGN_SCHEDULED" : "PUSH_CAMPAIGN_SENT",
      entityType: "push_campaign",
      entityId: finalCampaign.id,
      reason: `Campaign "${finalCampaign.title}" (${finalCampaign.audience}) -> ${finalCampaign.status}`,
      meta: {
        estimatedRecipients,
        targetedDevices: finalCampaign.targetedDevices,
        deliveredCount: finalCampaign.deliveredCount,
        failedCount: finalCampaign.failedCount,
        status: finalCampaign.status,
        platform: finalCampaign.platform,
        countryCode: finalCampaign.countryCode,
        scheduledFor: scheduledIso,
      },
    });
    return reply.code(201).send({ ok: true, campaign: finalCampaign });
  });

  app.post("/v1/admin/system/push/:campaignId/cancel", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, LIVEOPS_ROLES);
    if (!claims) return;
    const { campaignId } = req.params as { campaignId: string };
    const cfg = await adminStore.getConfig();
    const campaign = cfg.pushCampaigns.find((c) => c.id === campaignId);
    if (!campaign) {
      return reply.code(404).send({ statusCode: 404, code: "CAMPAIGN_NOT_FOUND", message: "Campaign not found." });
    }
    if (campaign.status !== "SCHEDULED") {
      return reply.code(409).send({
        statusCode: 409,
        code: "CAMPAIGN_NOT_SCHEDULED",
        message: "Only scheduled campaigns can be cancelled.",
      });
    }
    campaign.status = "CANCELLED";
    campaign.errorSummary = `Cancelled by ${claims.email}`;
    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "PUSH_CAMPAIGN_CANCELLED",
      entityType: "push_campaign",
      entityId: campaign.id,
      reason: `Cancelled scheduled campaign "${campaign.title}"`,
    });
    return reply.send({ ok: true, campaign });
  });

  app.post("/v1/admin/system/push/:campaignId/send-now", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, LIVEOPS_ROLES);
    if (!claims) return;
    const { campaignId } = req.params as { campaignId: string };
    const cfg = await adminStore.getConfig();
    const campaign = cfg.pushCampaigns.find((c) => c.id === campaignId);
    if (!campaign) {
      return reply.code(404).send({ statusCode: 404, code: "CAMPAIGN_NOT_FOUND", message: "Campaign not found." });
    }
    if (campaign.status !== "SCHEDULED" && campaign.status !== "DRY_RUN" && campaign.status !== "FAILED") {
      return reply.code(409).send({
        statusCode: 409,
        code: "CAMPAIGN_ALREADY_SENT",
        message: "This campaign has already been delivered.",
      });
    }
    campaign.scheduledFor = null;
    await adminStore.saveConfig(cfg);
    const dispatched = await executeCampaignDispatch(campaign.id);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "PUSH_CAMPAIGN_DISPATCHED_NOW",
      entityType: "push_campaign",
      entityId: campaign.id,
      reason: `Dispatched "${campaign.title}" -> ${dispatched?.status ?? "UNKNOWN"}`,
    });
    return reply.send({ ok: true, campaign: dispatched ?? campaign });
  });

  app.get("/v1/admin/system/app-control", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const cfg = await adminStore.getConfig();
    return reply.send({
      appControl: cfg.appControl,
      updatedAt: cfg.updatedAt,
      serverContext: buildServerContext(),
    });
  });

  app.post("/v1/admin/system/maintenance", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, LIVEOPS_ROLES);
    if (!claims) return;
    const parsed = MaintenanceToggleSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid maintenance request.",
      });
    }
    const cfg = await adminStore.getConfig();
    cfg.appControl.maintenanceMode = parsed.data.enabled;
    if (parsed.data.message) {
      cfg.appControl.maintenanceMessage = parsed.data.message;
    }
    const saved = await adminStore.saveConfig(cfg);
    const effect = hub.notifyMaintenanceStateChanged(
      saved.appControl.maintenanceMode,
      saved.appControl.maintenanceMessage,
      {
        clearQueues: parsed.data.clearQueues,
        closeWaitingRooms: parsed.data.closeWaitingRooms,
      }
    );
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: saved.appControl.maintenanceMode ? "MAINTENANCE_ENABLED" : "MAINTENANCE_DISABLED",
      entityType: "app_control",
      entityId: "carrom_clash_021",
      reason: saved.appControl.maintenanceMode
        ? `Enabled maintenance: ${saved.appControl.maintenanceMessage}`
        : "Disabled maintenance mode",
      meta: { ...effect, maintenanceMode: saved.appControl.maintenanceMode },
    });
    return reply.send({
      ok: true,
      appControl: saved.appControl,
      updatedAt: saved.updatedAt,
      effect,
      serverContext: buildServerContext(),
    });
  });

  app.put("/v1/admin/system/app-control", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, LIVEOPS_ROLES);
    if (!claims) return;
    const parsed = AppControlUpdateSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid app control settings.",
      });
    }
    const cfg = await adminStore.getConfig();
    const prevMaintenance = cfg.appControl.maintenanceMode;
    const prevMsg = cfg.appControl.maintenanceMessage;
    cfg.appControl = parsed.data;
    const saved = await adminStore.saveConfig(cfg);
    let effect = { notifiedClients: 0, clearedQueues: 0, closedWaitingRooms: 0 };
    if (
      prevMaintenance !== saved.appControl.maintenanceMode ||
      (saved.appControl.maintenanceMode && prevMsg !== saved.appControl.maintenanceMessage)
    ) {
      effect = hub.notifyMaintenanceStateChanged(
        saved.appControl.maintenanceMode,
        saved.appControl.maintenanceMessage,
        { clearQueues: true, closeWaitingRooms: saved.appControl.maintenanceMode }
      );
    }
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "APP_CONTROL_UPDATED",
      entityType: "app_control",
      entityId: "carrom_clash_021",
      reason: saved.appControl.maintenanceMode
        ? `Saved app controls (Maintenance ON)`
        : "Updated maintenance / app version / event multiplier settings",
      meta: {
        maintenanceMode: parsed.data.maintenanceMode,
        minAndroidVersionCode: parsed.data.minAndroidVersionCode,
        minIosBuildNumber: parsed.data.minIosBuildNumber,
        eventCoinMultiplier: parsed.data.eventCoinMultiplier,
        ...effect,
      },
    });
    return reply.send({
      ok: true,
      appControl: saved.appControl,
      updatedAt: saved.updatedAt,
      effect,
      serverContext: buildServerContext(),
    });
  });

  app.get("/v1/admin/system/team", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, OWNER_ONLY);
    if (!claims) return;
    const cfg = await adminStore.getConfig();
    return reply.send({ members: cfg.adminTeam.map(toPublicAdmin) });
  });

  app.post("/v1/admin/system/team", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, OWNER_ONLY);
    if (!claims) return;
    const parsed = CreateTeamMemberSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid team member details.",
      });
    }
    const email = parsed.data.email.toLowerCase();
    const cfg = await adminStore.getConfig();
    if (cfg.adminTeam.some((m) => m.email.toLowerCase() === email)) {
      return reply.code(409).send({ statusCode: 409, code: "EMAIL_EXISTS", message: "An admin with this email already exists." });
    }
    const member: AdminTeamAccount = {
      id: crypto.randomUUID(),
      email,
      displayName: parsed.data.displayName,
      role: parsed.data.role,
      active: true,
      passwordHash: hashAdminPasswordScrypt(parsed.data.password),
      createdAt: new Date().toISOString(),
      lastLoginAt: null,
    };
    cfg.adminTeam.push(member);
    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "TEAM_MEMBER_ADDED",
      entityType: "admin_team",
      entityId: member.id,
      reason: `Added ${member.email} as ${member.role}`,
    });
    return reply.code(201).send({ ok: true, member: toPublicAdmin(member) });
  });

  app.patch("/v1/admin/system/team/:memberId", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, OWNER_ONLY);
    if (!claims) return;
    const { memberId } = req.params as { memberId: string };
    const parsed = UpdateTeamMemberSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Invalid team member update." });
    }
    const cfg = await adminStore.getConfig();
    const member = cfg.adminTeam.find((m) => m.id === memberId);
    if (!member) {
      return reply.code(404).send({ statusCode: 404, code: "MEMBER_NOT_FOUND", message: "Admin account not found." });
    }
    if (member.id === claims.sub && parsed.data.active === false) {
      return reply.code(409).send({
        statusCode: 409,
        code: "CANNOT_DISABLE_SELF",
        message: "You cannot disable your own active Owner account.",
      });
    }
    if (parsed.data.displayName) member.displayName = parsed.data.displayName;
    if (parsed.data.role) member.role = parsed.data.role;
    if (typeof parsed.data.active === "boolean") member.active = parsed.data.active;
    if (parsed.data.newPassword) member.passwordHash = hashAdminPasswordScrypt(parsed.data.newPassword);
    await adminStore.saveConfig(cfg);
    await adminStore.recordAudit({
      actor: { id: claims.sub, email: claims.email, role: claims.role },
      action: "TEAM_MEMBER_UPDATED",
      entityType: "admin_team",
      entityId: member.id,
      reason: `Updated ${member.email}`,
      meta: { role: member.role, active: member.active },
    });
    return reply.send({ ok: true, member: toPublicAdmin(member) });
  });

  app.get("/v1/admin/system/audit-logs", async (req, reply) => {
    const claims = await requireCarromAdmin(req, reply, adminTokens, ALL_ROLES);
    if (!claims) return;
    const q = req.query as Record<string, string | undefined>;
    const res = await adminStore.listAuditLogs({
      q: q.q,
      action: q.action,
      entityType: q.entityType,
      page: Number(q.page) || 1,
      limit: Number(q.limit) || 25,
    });
    return reply.send(res);
  });
}
