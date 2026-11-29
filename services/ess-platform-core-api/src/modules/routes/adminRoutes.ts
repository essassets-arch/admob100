import crypto from "node:crypto";
import type { FastifyInstance, FastifyReply, FastifyRequest } from "fastify";
import { AdMobPolicySchema, AudioTriggerEnum, ExecutableGameBibleSchema } from "@emperor/ess-game-shared";
import { z } from "zod";
import type { PlatformEnv } from "../../config/env.js";
import type { PlatformCoreStore } from "../../store/platformStore.js";
import {
  adminCanAccessGame,
  extractTrustedClientIp,
  sha256Hex,
  verifyAudioMagicBytes,
  verifyPasswordScrypt,
  type AdminRole,
  type AdminTokenClaims,
  type DistributedRateLimiter,
  type PlatformTokenService,
} from "../security/securityFortress.js";

const AdminLoginSchema = z
  .object({
    email: z.string().email().max(160),
    password: z.string().min(6).max(128),
  })
  .strict();

const AudioUploadSchema = z
  .object({
    clipId: z.string().regex(/^[a-z0-9_-]{4,64}$/),
    gameId: z.string().min(2).max(64).nullable(),
    title: z.string().min(2).max(80),
    captionText: z.string().min(2).max(100),
    language: z.enum(["gu-IN", "hi-IN", "en-IN", "mr-IN", "pa-IN", "ta-IN", "te-IN", "bn-IN", "ja-JP"]),
    triggerType: AudioTriggerEnum,
    durationMs: z.number().int().min(200).max(5000),
    loudnessLufs: z.number().min(-24).max(-6).default(-14.0),
    unlockMethod: z.enum(["FREE_DEFAULT", "SHOP_COINS", "SEASON_PASS", "ACHIEVEMENT"]).default("SHOP_COINS"),
    priceCoins: z.number().int().min(0).max(500_000).default(1500),
    audioBase64: z.string().min(16).max(360_000),
  })
  .strict();

const AudioReviewSchema = z
  .object({
    decision: z.enum(["APPROVE", "REJECT"]),
    checklistOriginalLicensed: z.boolean(),
    checklistZeroHateSlurs: z.boolean(),
    checklistClearVolume: z.boolean(),
    reason: z.string().min(3).max(240),
  })
  .strict();

const LedgerAdjustSchema = z
  .object({
    gameId: z.string().min(2).max(64),
    userId: z.string().uuid(),
    currency: z.enum(["coins", "gems", "freezes", "hints"]),
    direction: z.enum(["CREDIT", "DEBIT"]),
    amountMinor: z.number().int().min(1).max(1_000_000),
    reason: z.string().min(5).max(180),
    idempotencyKey: z.string().min(6).max(96),
  })
  .strict();

const ModerateChatSchema = z
  .object({
    reportId: z.string().uuid(),
    action: z.enum(["MUTE_1H", "MUTE_24H", "SHADOW_MUTE", "DISMISS"]),
    reason: z.string().min(3).max(160),
  })
  .strict();

const GlobalBanSchema = z
  .object({
    targetType: z.enum(["USER", "DEVICE", "IP_HASH"]),
    targetValue: z.string().min(2).max(160),
    reason: z.string().min(4).max(240),
  })
  .strict();

const RevokeBanSchema = z
  .object({
    reason: z.string().min(3).max(240).default("Ban revoked by Risk & Safety review"),
  })
  .strict();

async function requireAdmin(
  req: FastifyRequest,
  reply: FastifyReply,
  tokens: PlatformTokenService,
  allowedRoles: AdminRole[],
  targetGameId?: string,
): Promise<AdminTokenClaims | null> {
  const auth = req.headers.authorization;
  if (!auth?.startsWith("Bearer ")) {
    reply.code(401).send({ statusCode: 401, code: "ADMIN_UNAUTHORIZED", message: "Admin Bearer token required." });
    return null;
  }
  try {
    const claims = await tokens.verifyAdminAccessToken(auth.slice(7).trim());
    if (!allowedRoles.includes(claims.role)) {
      reply.code(403).send({ statusCode: 403, code: "ADMIN_ROLE_FORBIDDEN", message: "Role cannot perform this action." });
      return null;
    }
    if (targetGameId && !adminCanAccessGame(claims, targetGameId)) {
      reply.code(403).send({ statusCode: 403, code: "ADMIN_GAME_SCOPE_FORBIDDEN", message: `Not authorized for game ${targetGameId}.` });
      return null;
    }
    return claims;
  } catch {
    reply.code(401).send({ statusCode: 401, code: "ADMIN_TOKEN_INVALID" });
    return null;
  }
}

export function registerAdminRoutes(
  app: FastifyInstance,
  env: PlatformEnv,
  store: PlatformCoreStore,
  tokens: PlatformTokenService,
  limiter: DistributedRateLimiter,
): void {
  app.post("/v1/admin/login", async (req, reply) => {
    const clientIp = extractTrustedClientIp(req, env.TRUST_PROXY_HOPS);
    const ipHash = sha256Hex(clientIp);
    const parsed = AdminLoginSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Valid email and password required." });
    }

    const emailKey = parsed.data.email.trim().toLowerCase();
    // Composite IP + email rate-limit penalty box (10 attempts / 5 mins)
    const rl = await limiter.consume(`admin:login:${ipHash}:${emailKey}`, 10, 300_000, true);
    if (!rl.allowed) {
      return reply.code(429).send({ statusCode: 429, code: "LOGIN_RATE_LIMITED", retryAfterSec: rl.retryAfterSec });
    }

    const acc = store.admins.get(emailKey);
    if (!acc || !acc.active || !verifyPasswordScrypt(parsed.data.password, acc.passwordHash)) {
      return reply.code(401).send({ statusCode: 401, code: "INVALID_CREDENTIALS", message: "Invalid email or password." });
    }

    const accessToken = await tokens.signAdminAccessToken({
      sub: acc.id,
      email: acc.email,
      role: acc.role,
      allowedGameIds: acc.allowedGameIds,
    });

    store.recordAdminAudit({
      actorId: acc.email,
      role: acc.role,
      gameId: null,
      action: "ADMIN_LOGIN",
      targetType: "admin_account",
      targetId: acc.id,
      beforeJson: null,
      afterJson: { role: acc.role },
      reason: "Interactive Super Admin sign-in",
      ipHash,
    });

    return reply.code(200).send({
      accessToken,
      expiresInSec: 3600,
      admin: { id: acc.id, email: acc.email, displayName: acc.displayName, role: acc.role, allowedGameIds: acc.allowedGameIds },
    });
  });

  app.get("/v1/admin/me", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS", "FINANCE", "RISK", "SUPPORT"]);
    if (!admin) return;
    return reply.code(200).send({ admin });
  });

  // Global All-100 Portfolio Overview (Command-Center 5 Clickable KPIs + Urgent Operator Queue)
  app.get("/v1/admin/portfolio/overview", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS", "FINANCE", "RISK", "SUPPORT"]);
    if (!admin) return;

    const visibleGames = Array.from(store.games.values()).filter((g) => adminCanAccessGame(admin, g.gameId));
    const totalCcu = visibleGames.reduce((s, g) => s + g.livePodTelemetry.ccu, 0);
    const activeTables = visibleGames.reduce((s, g) => s + g.livePodTelemetry.activeTables, 0);
    const pendingAudioCount = Array.from(store.audioVault.values()).filter((c) => c.status === "PENDING_APPROVAL").length;
    const openChatReports = Array.from(store.chatReports.values()).filter((r) => r.status === "OPEN").length;
    const activeGlobalBans = Array.from(store.globalBans.values()).filter((b) => b.active).length;
    const economyVolume24h = store.ledger.reduce((s, l) => s + l.amountMinor, 0);
    const unhealthyPods = visibleGames.filter((g) => g.isFlagshipUnity && !g.livePodTelemetry.healthy).length;

    return reply.code(200).send({
      kpis: {
        totalPortfolioApps: visibleGames.length,
        totalCcu,
        activeTables,
        economyVolume24h,
        pendingAudioCount,
        openChatReports,
        activeGlobalBans,
        unhealthyPods,
      },
      pinnedFlagships: visibleGames.filter((g) => g.isFlagshipUnity),
      urgentQueue: [
        ...(pendingAudioCount > 0
          ? [{ severity: "amber", label: `${pendingAudioCount} Audio/Meme clips awaiting approval`, route: "/audio-vault?status=PENDING_APPROVAL" }]
          : []),
        ...(openChatReports > 0
          ? [{ severity: "red", label: `${openChatReports} Open Chat Safety reports`, route: "/chat-moderation?status=OPEN" }]
          : []),
      ],
      recentAudit: store.auditLogs.slice(0, 8),
    });
  });

  // Live Tables & Isolated ECS Pod Telemetry (Real-time CCU + 1v1 / 2v2 / Private breakdown)
  app.get<{ Querystring: { gameId?: string } }>("/v1/admin/live-tables", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS", "RISK", "SUPPORT"]);
    if (!admin) return;

    const nowMs = Date.now();
    const filterGid = req.query.gameId;
    const pods = Array.from(store.games.values())
      .filter((g) => (g.isFlagshipUnity || g.podLocalUrl !== null) && adminCanAccessGame(admin, g.gameId))
      .filter((g) => !filterGid || g.gameId === filterGid)
      .map((g) => {
        const hbMs = g.livePodTelemetry.lastHeartbeatAt ? new Date(g.livePodTelemetry.lastHeartbeatAt).getTime() : null;
        const heartbeatAgeSec = hbMs !== null ? Math.max(0, Math.round((nowMs - hbMs) / 1000)) : null;
        return {
          gameId: g.gameId,
          registrySlot: g.registrySlot,
          displayName: g.displayName,
          genre: g.genre,
          status: g.status,
          podLocalUrl: g.podLocalUrl,
          webglLocalUrl: g.webglLocalUrl,
          worldTheme: g.worldTheme,
          ccu: g.livePodTelemetry.ccu,
          activeTables: g.livePodTelemetry.activeTables,
          mode1v1Tables: g.livePodTelemetry.modeBreakdown.oneVsOne,
          mode2v2Tables: g.livePodTelemetry.modeBreakdown.twoVsTwo,
          privateRooms: g.livePodTelemetry.modeBreakdown.privateRooms,
          healthy: g.livePodTelemetry.healthy,
          lastHeartbeatAt: g.livePodTelemetry.lastHeartbeatAt,
          heartbeatAgeSec,
        };
      });

    return reply.code(200).send({
      summary: {
        totalPods: pods.length,
        healthyPods: pods.filter((p) => p.healthy).length,
        totalCcu: pods.reduce((s, p) => s + p.ccu, 0),
        totalActiveTables: pods.reduce((s, p) => s + p.activeTables, 0),
        total1v1Tables: pods.reduce((s, p) => s + p.mode1v1Tables, 0),
        total2v2Tables: pods.reduce((s, p) => s + p.mode2v2Tables, 0),
      },
      pods,
    });
  });

  // Paginated, Searchable, Filterable All-100 Games Registry
  app.get<{ Querystring: { q?: string; engine?: string; status?: string; page?: string; limit?: string } }>(
    "/v1/admin/games",
    async (req, reply) => {
      const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS", "FINANCE", "RISK", "SUPPORT"]);
      if (!admin) return;

      const q = (req.query.q ?? "").trim().toLowerCase();
      const engine = (req.query.engine ?? "ALL").toLowerCase();
      const status = (req.query.status ?? "ALL").toUpperCase();
      const page = Math.max(1, Number(req.query.page ?? 1));
      const limit = Math.min(50, Math.max(1, Number(req.query.limit ?? 20)));

      const all = Array.from(store.games.values())
        .filter((g) => adminCanAccessGame(admin, g.gameId))
        .filter((g) => {
          if (engine !== "all" && g.engine.toLowerCase() !== engine) return false;
          if (status !== "ALL" && g.status !== status) return false;
          if (!q) return true;
          return (
            g.gameId.toLowerCase().includes(q) ||
            g.displayName.toLowerCase().includes(q) ||
            g.registrySlot.includes(q) ||
            g.genre.toLowerCase().includes(q)
          );
        })
        .sort((a, b) => Number(b.isFlagshipUnity) - Number(a.isFlagshipUnity) || a.registrySlot.localeCompare(b.registrySlot));

      const start = (page - 1) * limit;
      return reply.code(200).send({
        total: all.length,
        page,
        limit,
        items: all.slice(start, start + limit),
      });
    },
  );

  // Scoped Single-Game Executable Live Bible (GET + PUT Publish + Rollback)
  app.get<{ Params: { gameId: string } }>("/v1/admin/games/:gameId/bible", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS", "FINANCE", "RISK", "SUPPORT"], req.params.gameId);
    if (!admin) return;
    const game = store.games.get(req.params.gameId);
    if (!game) return reply.code(404).send({ statusCode: 404, code: "GAME_NOT_FOUND" });
    return reply.code(200).send({
      game,
      active: store.getActiveBible(game.gameId),
      history: (store.bibles.get(game.gameId) ?? []).slice().reverse(),
    });
  });

  app.put<{ Params: { gameId: string } }>("/v1/admin/games/:gameId/bible", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS"], req.params.gameId);
    if (!admin) return;
    if (!store.games.has(req.params.gameId)) return reply.code(404).send({ statusCode: 404, code: "GAME_NOT_FOUND" });

    const body = (req.body ?? {}) as { bible?: unknown; reason?: string };
    const parsed = ExecutableGameBibleSchema.safeParse(body.bible);
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "BIBLE_VALIDATION_ERROR", issues: parsed.error.issues });
    }

    const prev = store.getActiveBible(req.params.gameId);
    const next = store.publishNewBible(req.params.gameId, parsed.data, admin.email);
    const ipHash = sha256Hex(extractTrustedClientIp(req, env.TRUST_PROXY_HOPS));
    store.recordAdminAudit({
      actorId: admin.email,
      role: admin.role,
      gameId: req.params.gameId,
      action: "GAME_BIBLE_PUBLISHED",
      targetType: "game_bible",
      targetId: `${req.params.gameId}@v${next.version}`,
      beforeJson: prev ? { version: prev.version } : null,
      afterJson: { version: next.version, admobEnabled: next.bible.admob.enabled },
      reason: String(body.reason || "Live Game Bible updated via Super Admin").slice(0, 240),
      ipHash,
    });
    return reply.code(200).send({ published: true, active: next });
  });

  app.put<{ Params: { gameId: string } }>("/v1/admin/games/:gameId/admob", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS"], req.params.gameId);
    if (!admin) return;
    const prev = store.getActiveBible(req.params.gameId);
    if (!prev) return reply.code(404).send({ statusCode: 404, code: "GAME_NOT_FOUND" });

    const parsed = AdMobPolicySchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "ADMOB_POLICY_REJECTED",
        message: "Policy-safe AdMob constraints violated (e.g. bannerInGameplay must remain false).",
        issues: parsed.error.issues,
      });
    }

    const updatedBible = { ...structuredClone(prev.bible), admob: parsed.data };
    const next = store.publishNewBible(req.params.gameId, updatedBible, admin.email);
    store.recordAdminAudit({
      actorId: admin.email,
      role: admin.role,
      gameId: req.params.gameId,
      action: "ADMOB_POLICY_UPDATED",
      targetType: "admob_policy",
      targetId: req.params.gameId,
      beforeJson: prev.bible.admob,
      afterJson: next.bible.admob,
      reason: "Policy-Safe AdMob configuration updated",
      ipHash: sha256Hex(extractTrustedClientIp(req, env.TRUST_PROXY_HOPS)),
    });
    return reply.code(200).send({ updated: true, active: next });
  });

  app.post<{ Params: { gameId: string } }>("/v1/admin/games/:gameId/bible/rollback", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS"], req.params.gameId);
    if (!admin) return;
    const targetVersion = Number((req.body as { targetVersion?: number })?.targetVersion ?? 0);
    const rolled = store.rollbackBible(req.params.gameId, targetVersion, admin.email);
    if (!rolled) return reply.code(404).send({ statusCode: 404, code: "VERSION_NOT_FOUND" });
    store.recordAdminAudit({
      actorId: admin.email,
      role: admin.role,
      gameId: req.params.gameId,
      action: "GAME_BIBLE_ROLLBACK",
      targetType: "game_bible",
      targetId: `${req.params.gameId}@v${rolled.version}`,
      beforeJson: { targetVersion },
      afterJson: { newVersion: rolled.version },
      reason: `Rolled back to v${targetVersion}`,
      ipHash: sha256Hex(extractTrustedClientIp(req, env.TRUST_PROXY_HOPS)),
    });
    return reply.code(200).send({ rolledBack: true, active: rolled });
  });

  // Global Audio / Meme Approval Vault (Upload w/ Magic-Bytes -> Quarantine -> Checklist Review -> 1-Click Kill-Switch!)
  app.get<{ Querystring: { status?: string; gameId?: string } }>("/v1/admin/audio-vault", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS", "RISK", "SUPPORT"]);
    if (!admin) return;
    const st = (req.query.status ?? "ALL").toUpperCase();
    const gid = req.query.gameId;
    const items = Array.from(store.audioVault.values()).filter((c) => {
      if (st !== "ALL" && c.status !== st) return false;
      if (gid && c.gameId !== null && c.gameId !== gid) return false;
      return true;
    });
    return reply.code(200).send({ total: items.length, items });
  });

  app.post("/v1/admin/audio-vault/upload", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS"]);
    if (!admin) return;
    const parsed = AudioUploadSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", issues: parsed.error.issues });

    const buf = Buffer.from(parsed.data.audioBase64, "base64");
    const magic = verifyAudioMagicBytes(buf);
    if (!magic.valid || !magic.mime) {
      return reply.code(422).send({ statusCode: 422, code: magic.reason, message: "Uploaded audio failed magic-byte/size check." });
    }

    const now = new Date().toISOString();
    const clip = {
      clipId: parsed.data.clipId,
      gameId: parsed.data.gameId,
      title: parsed.data.title,
      captionText: parsed.data.captionText,
      language: parsed.data.language,
      triggerType: parsed.data.triggerType,
      audioUrl: `/v1/public/audio/${parsed.data.clipId}`,
      durationMs: parsed.data.durationMs,
      loudnessLufs: parsed.data.loudnessLufs,
      status: "PENDING_APPROVAL" as const, // ALWAYS quarantined until approved!
      approvedByAdminId: null,
      rejectionReason: null,
      unlockMethod: parsed.data.unlockMethod,
      priceCoins: parsed.data.priceCoins,
      createdAt: now,
      updatedAt: now,
    };
    store.audioVault.set(clip.clipId, clip);
    store.audioBinaries.set(clip.clipId, { buf, mime: magic.mime });
    store.recordAdminAudit({
      actorId: admin.email,
      role: admin.role,
      gameId: clip.gameId,
      action: "AUDIO_CLIP_UPLOADED_QUARANTINE",
      targetType: "audio_meme_clip",
      targetId: clip.clipId,
      beforeJson: null,
      afterJson: { title: clip.title, language: clip.language, mime: magic.mime, bytes: buf.length },
      reason: "Uploaded into PENDING_APPROVAL quarantine",
      ipHash: sha256Hex(extractTrustedClientIp(req, env.TRUST_PROXY_HOPS)),
    });
    return reply.code(201).send({ quarantined: true, mimeDetected: magic.mime, clip });
  });

  app.post<{ Params: { clipId: string } }>("/v1/admin/audio-vault/:clipId/review", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS", "RISK"]);
    if (!admin) return;
    const clip = store.audioVault.get(req.params.clipId);
    if (!clip) return reply.code(404).send({ statusCode: 404, code: "CLIP_NOT_FOUND" });

    const parsed = AudioReviewSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    if (
      parsed.data.decision === "APPROVE" &&
      (!parsed.data.checklistOriginalLicensed || !parsed.data.checklistZeroHateSlurs || !parsed.data.checklistClearVolume)
    ) {
      return reply.code(400).send({ statusCode: 400, code: "COMPLIANCE_CHECKLIST_INCOMPLETE", message: "All 3 legal/safety checks required before approving." });
    }

    const beforeStatus = clip.status;
    clip.status = parsed.data.decision === "APPROVE" ? "APPROVED" : "REJECTED";
    clip.approvedByAdminId = parsed.data.decision === "APPROVE" ? admin.email : null;
    clip.rejectionReason = parsed.data.decision === "REJECT" ? parsed.data.reason : null;
    clip.updatedAt = new Date().toISOString();

    store.recordAdminAudit({
      actorId: admin.email,
      role: admin.role,
      gameId: clip.gameId,
      action: parsed.data.decision === "APPROVE" ? "AUDIO_CLIP_APPROVED" : "AUDIO_CLIP_REJECTED",
      targetType: "audio_meme_clip",
      targetId: clip.clipId,
      beforeJson: { status: beforeStatus },
      afterJson: { status: clip.status },
      reason: parsed.data.reason,
      ipHash: sha256Hex(extractTrustedClientIp(req, env.TRUST_PROXY_HOPS)),
    });
    return reply.code(200).send({ clip });
  });

  app.post<{ Params: { clipId: string } }>("/v1/admin/audio-vault/:clipId/kill-switch", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS", "RISK"]);
    if (!admin) return;
    const clip = store.audioVault.get(req.params.clipId);
    if (!clip) return reply.code(404).send({ statusCode: 404, code: "CLIP_NOT_FOUND" });

    const before = clip.status;
    clip.status = "MUTED";
    clip.updatedAt = new Date().toISOString();
    const reason = String((req.body as { reason?: string })?.reason || "Emergency Global Mute Kill-Switch").slice(0, 240);
    store.recordAdminAudit({
      actorId: admin.email,
      role: admin.role,
      gameId: clip.gameId,
      action: "AUDIO_CLIP_EMERGENCY_MUTED",
      targetType: "audio_meme_clip",
      targetId: clip.clipId,
      beforeJson: { status: before },
      afterJson: { status: "MUTED" },
      reason,
      ipHash: sha256Hex(extractTrustedClientIp(req, env.TRUST_PROXY_HOPS)),
    });
    return reply.code(200).send({ mutedGlobally: true, clip });
  });

  // Players 360° & Immutable Double-Entry Ledger
  app.get<{ Querystring: { q?: string; gameId?: string } }>("/v1/admin/players", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS", "FINANCE", "RISK", "SUPPORT"]);
    if (!admin) return;
    const q = (req.query.q ?? "").trim().toLowerCase();
    const gid = req.query.gameId || "carrom_clash_021";
    const items = Array.from(store.players.values())
      .filter((p) => !q || p.displayName.toLowerCase().includes(q) || p.userId.includes(q))
      .slice(0, 50)
      .map((p) => ({
        ...p,
        coins: store.getWalletBalance(gid, p.userId, "coins"),
        gems: store.getWalletBalance(gid, p.userId, "gems"),
        profile: store.gameProfiles.get(`${gid}:${p.userId}`) ?? null,
      }));
    return reply.code(200).send({ total: items.length, items });
  });

  app.get<{ Params: { userId: string } }>("/v1/admin/players/:userId", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "LIVE_OPS", "FINANCE", "RISK", "SUPPORT"]);
    if (!admin) return;
    const p = store.players.get(req.params.userId);
    if (!p) return reply.code(404).send({ statusCode: 404, code: "PLAYER_NOT_FOUND" });
    const profiles = Array.from(store.gameProfiles.values()).filter((pr) => pr.userId === p.userId);
    const ledger = store.ledger.filter(
      (l) => l.creditAccount === `player:${p.userId}` || l.debitAccount === `player:${p.userId}`,
    );
    return reply.code(200).send({
      player: p,
      profiles,
      ledger: ledger.slice(0, 50),
      mute: store.userMutes.get(p.userId) ?? null,
    });
  });

  app.get<{ Querystring: { gameId?: string; limit?: string } }>("/v1/admin/ledger", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "FINANCE", "RISK"]);
    if (!admin) return;
    const limit = Math.min(50, Math.max(1, Number(req.query.limit ?? 30)));
    const gid = req.query.gameId;
    const rows = store.ledger.filter((l) => !gid || l.gameId === gid);
    return reply.code(200).send({ total: rows.length, items: rows.slice(0, limit) });
  });

  app.post("/v1/admin/ledger/adjust", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "FINANCE"]);
    if (!admin) return;
    const parsed = LedgerAdjustSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    const { gameId, userId, currency, direction, amountMinor, reason, idempotencyKey } = parsed.data;
    const tx = await store.transferDoubleEntry({
      gameId,
      debitAccount: direction === "CREDIT" ? `treasury:admin:${gameId}` : `player:${userId}`,
      creditAccount: direction === "CREDIT" ? `player:${userId}` : `treasury:admin:${gameId}`,
      currency,
      amountMinor,
      reason: `ADMIN_ADJ: ${reason}`,
      idempotencyKey,
      actorId: admin.email,
    });
    if (!tx.ok) return reply.code(409).send({ statusCode: 409, code: tx.code });

    store.recordAdminAudit({
      actorId: admin.email,
      role: admin.role,
      gameId,
      action: "WALLET_ADJUSTED",
      targetType: "wallet_account",
      targetId: userId,
      beforeJson: null,
      afterJson: tx.entry,
      reason,
      ipHash: sha256Hex(extractTrustedClientIp(req, env.TRUST_PROXY_HOPS)),
    });
    return reply.code(200).send({ adjusted: true, entry: tx.entry, newBalance: store.getWalletBalance(gameId, userId, currency) });
  });

  // Chat Moderation & Global Bans & Team RBAC & Immutable Audit Logs
  app.get("/v1/admin/chat/reports", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "RISK", "SUPPORT"]);
    if (!admin) return;
    const items = Array.from(store.chatReports.values());
    return reply.code(200).send({ total: items.length, openCount: items.filter((r) => r.status === "OPEN").length, items });
  });

  app.post("/v1/admin/chat/moderate", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "RISK", "SUPPORT"]);
    if (!admin) return;
    const parsed = ModerateChatSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    const rep = store.chatReports.get(parsed.data.reportId);
    if (!rep) return reply.code(404).send({ statusCode: 404, code: "REPORT_NOT_FOUND" });

    if (parsed.data.action === "DISMISS") {
      rep.status = "DISMISSED";
    } else {
      const hours = parsed.data.action === "MUTE_1H" ? 1 : 24;
      rep.status = parsed.data.action === "SHADOW_MUTE" ? "SHADOW_MUTED" : "MUTED";
      store.userMutes.set(rep.reportedUserId, {
        userId: rep.reportedUserId,
        untilAt: new Date(Date.now() + hours * 3600_000).toISOString(),
        shadowMuted: parsed.data.action === "SHADOW_MUTE",
        reason: parsed.data.reason,
      });
    }

    store.recordAdminAudit({
      actorId: admin.email,
      role: admin.role,
      gameId: rep.gameId,
      action: `CHAT_REPORT_${parsed.data.action}`,
      targetType: "chat_report",
      targetId: rep.id,
      beforeJson: null,
      afterJson: { status: rep.status, reportedUserId: rep.reportedUserId },
      reason: parsed.data.reason,
      ipHash: sha256Hex(extractTrustedClientIp(req, env.TRUST_PROXY_HOPS)),
    });
    return reply.code(200).send({ moderated: true, report: rep });
  });

  app.get<{ Querystring: { page?: string; limit?: string; activeOnly?: string } }>("/v1/admin/bans", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "RISK"]);
    if (!admin) return;
    const page = Math.max(1, Number(req.query.page ?? 1));
    const limit = Math.min(50, Math.max(1, Number(req.query.limit ?? 25)));
    const activeOnly = req.query.activeOnly === "true";
    const all = Array.from(store.globalBans.values())
      .filter((b) => !activeOnly || b.active)
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt));
    const start = (page - 1) * limit;
    return reply.code(200).send({ total: all.length, page, limit, items: all.slice(start, start + limit) });
  });

  app.post("/v1/admin/bans", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "RISK"]);
    if (!admin) return;
    const parsed = GlobalBanSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });
    const ban = {
      id: crypto.randomUUID(),
      ...parsed.data,
      bannedBy: admin.email,
      active: true,
      createdAt: new Date().toISOString(),
    };
    store.globalBans.set(ban.id, ban);
    if (ban.targetType === "USER" && store.players.has(ban.targetValue)) {
      store.players.get(ban.targetValue)!.status = "BANNED";
    }
    store.recordAdminAudit({
      actorId: admin.email,
      role: admin.role,
      gameId: null,
      action: "GLOBAL_BAN_CREATED",
      targetType: ban.targetType,
      targetId: ban.targetValue,
      beforeJson: null,
      afterJson: ban,
      reason: ban.reason,
      ipHash: sha256Hex(extractTrustedClientIp(req, env.TRUST_PROXY_HOPS)),
    });
    return reply.code(201).send({ ban });
  });

  app.post<{ Params: { banId: string } }>("/v1/admin/bans/:banId/revoke", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "RISK"]);
    if (!admin) return;
    const parsed = RevokeBanSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });
    const revoked = store.revokeGlobalBan(req.params.banId);
    if (!revoked) return reply.code(404).send({ statusCode: 404, code: "BAN_NOT_FOUND" });

    store.recordAdminAudit({
      actorId: admin.email,
      role: admin.role,
      gameId: null,
      action: "GLOBAL_BAN_REVOKED",
      targetType: revoked.targetType,
      targetId: revoked.targetValue,
      beforeJson: { active: true },
      afterJson: { active: false },
      reason: parsed.data.reason,
      ipHash: sha256Hex(extractTrustedClientIp(req, env.TRUST_PROXY_HOPS)),
    });
    return reply.code(200).send({ revoked: true, ban: revoked });
  });

  app.get("/v1/admin/team", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN"]);
    if (!admin) return;
    const items = Array.from(store.admins.values()).map((a) => ({
      id: a.id,
      email: a.email,
      displayName: a.displayName,
      role: a.role,
      allowedGameIds: a.allowedGameIds,
      active: a.active,
      createdAt: a.createdAt,
    }));
    return reply.code(200).send({ items });
  });

  app.get<{ Querystring: { limit?: string } }>("/v1/admin/audit-logs", async (req, reply) => {
    const admin = await requireAdmin(req, reply, tokens, ["SUPER_ADMIN", "RISK", "FINANCE"]);
    if (!admin) return;
    const limit = Math.min(100, Math.max(1, Number(req.query.limit ?? 40)));
    return reply.code(200).send({ total: store.auditLogs.length, items: store.auditLogs.slice(0, limit) });
  });
}
