import crypto from "node:crypto";
import type { FastifyInstance, FastifyReply, FastifyRequest } from "fastify";
import { z } from "zod";
import type { AppEnv } from "../../config/env.js";
import { INK_MASTERS_CATALOG } from "../../lib/charactersCatalog.js";
import type { IInkClashStore } from "../../store/dataStore.js";
import type { AdminTokenClaims, TokenService } from "../auth/tokenService.js";
import type { SocialChatService } from "../chat/chatRoutes.js";
import type { AuthoritativeDuelHub } from "../duel/duelGateway.js";
import type { LiveOpsConfigService } from "../liveops/liveopsStore.js";

const AdminLoginSchema = z
  .object({
    email: z.string().email().max(160),
    adminKey: z.string().min(8).max(256),
  })
  .strict();

const UpdateConfigSchema = z
  .object({
    liveopsSeason: z.string().min(3).max(96).optional(),
    minBinaryVersion: z.string().regex(/^\d+\.\d+\.\d+$/).optional(),
    admob: z
      .object({
        adFreeFirstNGames: z.number().int().min(0).max(20).optional(),
        adFreeFirstHours: z.number().int().min(0).max(168).optional(),
        interstitialCooldownSec: z.number().int().min(90).max(600).optional(),
        maxInterstitialsPerSession: z.number().int().min(0).max(12).optional(),
        rewardedCoinMultiplier: z.number().min(1).max(4).optional(),
      })
      .strict()
      .optional(),
    offlineCoinVault: z
      .object({
        tier1MaxSec: z.number().int().min(30).max(600).optional(),
        tier1Coins: z.number().int().min(100).max(5000).optional(),
        tier2MaxSec: z.number().int().min(60).max(900).optional(),
        tier2Coins: z.number().int().min(80).max(4000).optional(),
        tier3MaxSec: z.number().int().min(90).max(1200).optional(),
        tier3Coins: z.number().int().min(60).max(3000).optional(),
        tier4MaxSec: z.number().int().min(120).max(1800).optional(),
        tier4Coins: z.number().int().min(40).max(2000).optional(),
        floorCoins: z.number().int().min(20).max(1000).optional(),
      })
      .strict()
      .optional(),
    chat: z
      .object({
        enabled: z.boolean().optional(),
        rateLimitMs: z.number().int().min(500).max(15000).optional(),
        profanityFilterStrict: z.boolean().optional(),
      })
      .strict()
      .optional(),
  })
  .strict();

const ModerateReportSchema = z
  .object({
    reportId: z.string().uuid(),
    action: z.enum(["mute_1h", "mute_24h", "perm_mute", "dismiss"]),
    deleteMessage: z.boolean().default(true),
  })
  .strict();

const PublishChapterSchema = z
  .object({
    id: z.string().regex(/^[a-z0-9_-]{3,40}$/),
    name: z.string().min(3).max(64),
    themeColorHex: z.string().regex(/^#[0-9A-Fa-f]{6}$/),
    startStage: z.number().int().min(1).max(5000),
    stageCount: z.number().int().min(5).max(100),
  })
  .strict();

function safeTimingEqual(a: string, b: string): boolean {
  const bufA = Buffer.from(a, "utf8");
  const bufB = Buffer.from(b, "utf8");
  if (bufA.length !== bufB.length) return false;
  return crypto.timingSafeEqual(bufA, bufB);
}

async function requireAdminRole(
  req: FastifyRequest,
  reply: FastifyReply,
  tokens: TokenService,
  allowedRoles: Array<AdminTokenClaims["adminRole"]>,
): Promise<AdminTokenClaims | null> {
  const auth = req.headers.authorization;
  if (!auth?.startsWith("Bearer ")) {
    reply.code(401).send({ statusCode: 401, code: "ADMIN_UNAUTHORIZED", message: "Admin Bearer token required.", requestId: req.id });
    return null;
  }
  try {
    const claims = await tokens.verifyAdminAccessToken(auth.slice(7).trim());
    if (!allowedRoles.includes(claims.adminRole)) {
      reply.code(403).send({ statusCode: 403, code: "ADMIN_FORBIDDEN", message: "Insufficient admin role for this action.", requestId: req.id });
      return null;
    }
    return claims;
  } catch {
    reply.code(401).send({ statusCode: 401, code: "ADMIN_TOKEN_INVALID", message: "Invalid or expired admin token.", requestId: req.id });
    return null;
  }
}

export function registerAdminRoutes(
  app: FastifyInstance,
  env: AppEnv,
  store: IInkClashStore,
  tokens: TokenService,
  hub: AuthoritativeDuelHub,
  liveOps: LiveOpsConfigService,
  chat: SocialChatService,
): void {
  // Legacy standalone admin routes are deprecated in favor of ONE AWS Master Super Admin (apps/ess-super-admin :3300 + ess-platform-core-api :4250)
  app.addHook("onSend", async (req, reply, payload) => {
    if (req.url.startsWith("/v1/admin")) {
      reply.header("Deprecation", "true");
      reply.header("X-ESS-Superseded-By", "http://127.0.0.1:3300");
    }
    return payload;
  });
  // Legacy standalone admin routes are deprecated in favor of ONE AWS Master Super Admin (apps/ess-super-admin :3300 + ess-platform-core-api :4250)
  app.addHook("onSend", async (req, reply, payload) => {
    if (req.url.startsWith("/v1/admin")) {
      reply.header("Deprecation", "true");
      reply.header("X-ESS-Superseded-By", "http://127.0.0.1:3300");
    }
    return payload;
  });
  app.post("/v1/admin/login", async (req, reply) => {
    const parsed = AdminLoginSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Valid email and adminKey required.", requestId: req.id });
    }
    const emailOk = parsed.data.email.trim().toLowerCase() === env.ADMIN_BOOTSTRAP_EMAIL.trim().toLowerCase();
    const keyOk = safeTimingEqual(parsed.data.adminKey, env.ADMIN_BOOTSTRAP_KEY);
    if (!emailOk || !keyOk) {
      return reply.code(401).send({ statusCode: 401, code: "INVALID_ADMIN_CREDENTIALS", message: "Invalid founder/admin credentials.", requestId: req.id });
    }
    const accessToken = await tokens.signAdminAccessToken({
      sub: "admin-founder-001",
      email: env.ADMIN_BOOTSTRAP_EMAIL,
      adminRole: "SUPER_ADMIN",
    });
    await store.recordAudit(undefined, "ADMIN_LOGIN", "admin", env.ADMIN_BOOTSTRAP_EMAIL);
    return reply.code(200).send({
      accessToken,
      expiresInSec: 3600,
      admin: { email: env.ADMIN_BOOTSTRAP_EMAIL, role: "SUPER_ADMIN" },
    });
  });

  app.get("/v1/admin/overview", async (req, reply) => {
    const admin = await requireAdminRole(req, reply, tokens, ["SUPER_ADMIN", "LIVEOPS_EDITOR", "CHAT_MODERATOR"]);
    if (!admin) return;
    const [health, topElo, topBsi] = await Promise.all([
      store.checkHealth(),
      store.getLeaderboard("elo", undefined, 5, 0),
      store.getLeaderboard("bsi", undefined, 5, 0),
    ]);
    return reply.code(200).send({
      brandName: "InkClash",
      serverHealth: health,
      liveMetrics: {
        globalPlayersOnline: hub.getOnlineCount(),
        activeDuelRooms: hub.getActiveRoomCount(),
        registeredPlayersTotal: topElo.total,
        openChatReports: chat.getOpenReportCount(),
      },
      currentConfig: liveOps.getConfig(),
      topEloPlayers: topElo.items,
      topBsiPlayers: topBsi.items,
    });
  });

  app.get("/v1/admin/config", async (req, reply) => {
    const admin = await requireAdminRole(req, reply, tokens, ["SUPER_ADMIN", "LIVEOPS_EDITOR", "CHAT_MODERATOR"]);
    if (!admin) return;
    return reply.code(200).send(liveOps.getConfig());
  });

  app.put("/v1/admin/config", async (req, reply) => {
    const admin = await requireAdminRole(req, reply, tokens, ["SUPER_ADMIN", "LIVEOPS_EDITOR"]);
    if (!admin) return;
    const parsed = UpdateConfigSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Invalid LiveOps / AdMob config patch.", requestId: req.id });
    }
    const updated = liveOps.updateConfig(parsed.data, admin.email);
    await store.recordAudit(undefined, "ADMIN_CONFIG_UPDATED", "liveops_config", "prod", {
      actor: admin.email,
      adFreeFirstNGames: updated.admob.adFreeFirstNGames,
      tier1Coins: updated.offlineCoinVault.tier1Coins,
      chatEnabled: updated.chat.enabled,
    });
    return reply.code(200).send(updated);
  });

  app.get("/v1/admin/characters", async (req, reply) => {
    const admin = await requireAdminRole(req, reply, tokens, ["SUPER_ADMIN", "LIVEOPS_EDITOR", "CHAT_MODERATOR"]);
    if (!admin) return;
    return reply.code(200).send({
      total: INK_MASTERS_CATALOG.length,
      meritOnly: true,
      characters: INK_MASTERS_CATALOG,
    });
  });

  app.post("/v1/admin/stages/publish", async (req, reply) => {
    const admin = await requireAdminRole(req, reply, tokens, ["SUPER_ADMIN", "LIVEOPS_EDITOR"]);
    if (!admin) return;
    const parsed = PublishChapterSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Invalid OTA chapter definition.", requestId: req.id });
    }
    const chapter = liveOps.publishChapter(parsed.data, admin.email);
    await store.recordAudit(undefined, "ADMIN_CHAPTER_PUBLISHED", "ota_chapter", chapter.id, {
      actor: admin.email,
      name: chapter.name,
      stageCount: chapter.stageCount,
    });
    return reply.code(201).send({ published: true, chapter });
  });

  app.get("/v1/admin/chat/reports", async (req, reply) => {
    const admin = await requireAdminRole(req, reply, tokens, ["SUPER_ADMIN", "CHAT_MODERATOR"]);
    if (!admin) return;
    return reply.code(200).send({
      chatEnabled: liveOps.getConfig().chat.enabled,
      openCount: chat.getOpenReportCount(),
      reports: chat.listReports(),
    });
  });

  app.post("/v1/admin/chat/moderate", async (req, reply) => {
    const admin = await requireAdminRole(req, reply, tokens, ["SUPER_ADMIN", "CHAT_MODERATOR"]);
    if (!admin) return;
    const parsed = ModerateReportSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Invalid moderation action.", requestId: req.id });
    }
    const res = chat.moderateReport(parsed.data.reportId, parsed.data.action, parsed.data.deleteMessage);
    if (!res) {
      return reply.code(404).send({ statusCode: 404, code: "REPORT_NOT_FOUND", message: "Chat report not found.", requestId: req.id });
    }
    await store.recordAudit(undefined, "ADMIN_CHAT_MODERATED", "chat_report", res.id, {
      actor: admin.email,
      action: parsed.data.action,
      reportedUserId: res.reportedUserId,
    });
    return reply.code(200).send({ moderated: true, report: res });
  });
}
