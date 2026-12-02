import type { FastifyInstance } from "fastify";
import { z } from "zod";
import type { PlatformEnv } from "../../config/env.js";
import type { PlatformCoreStore } from "../../store/platformStore.js";
import {
  extractTrustedClientIp,
  sha256Hex,
  type DistributedRateLimiter,
  type PlatformTokenService,
} from "../security/securityFortress.js";

const GuestAuthSchema = z
  .object({
    deviceKey: z.string().min(4).max(120),
    displayName: z.string().min(2).max(32).default("Striker"),
    countryCode: z.string().length(2).default("IN"),
    isUnder13SafeChat: z.boolean().default(false),
    gameId: z.string().min(2).max(64).default("carrom_clash_021"),
  })
  .strict();

const RefreshSchema = z
  .object({
    refreshToken: z.string().min(16).max(256),
  })
  .strict();

export function registerPublicAndAuthRoutes(
  app: FastifyInstance,
  env: PlatformEnv,
  store: PlatformCoreStore,
  tokens: PlatformTokenService,
  limiter: DistributedRateLimiter,
): void {
  app.get("/health", async (_req, reply) => {
    return reply.code(200).send({
      status: "ok",
      service: "ess-platform-core-api",
      version: "2.1.0",
      storageMode: store.storageMode,
      registeredGames: store.games.size,
      timestampUtc: new Date().toISOString(),
    });
  });

  app.get("/ready", async (_req, reply) => {
    return reply.code(200).send({
      status: "ready",
      storageMode: store.storageMode,
      registeredGames: store.games.size,
      timestampUtc: new Date().toISOString(),
    });
  });

  // CloudFront-cached Executable Live Game Bible & Approved Audio Pack bootstrap
  app.get<{ Params: { gameId: string } }>("/v1/public/games/:gameId/bootstrap", async (req, reply) => {
    const game = store.games.get(req.params.gameId);
    if (!game) {
      return reply.code(404).send({ statusCode: 404, code: "GAME_NOT_FOUND", message: "Unknown gameId.", requestId: req.id });
    }
    const bibleEntry = store.getActiveBible(game.gameId);
    const approvedAudio = Array.from(store.audioVault.values())
      .filter((c) => c.status === "APPROVED" && (c.gameId === null || c.gameId === game.gameId))
      .map((c) => ({
        clipId: c.clipId,
        title: c.title,
        captionText: c.captionText,
        language: c.language,
        triggerType: c.triggerType,
        audioUrl: c.audioUrl,
        durationMs: c.durationMs,
        unlockMethod: c.unlockMethod,
        priceCoins: c.priceCoins,
      }));

    const remoteCfg = store.getOrInitRemoteConfig(game.gameId);
    reply.header("Cache-Control", "public, max-age=15, stale-while-revalidate=60");
    return reply.code(200).send({
      gameId: game.gameId,
      displayName: game.displayName,
      status: game.status,
      worldTheme: game.worldTheme,
      capabilities: game.capabilities,
      podUrl: game.podLocalUrl,
      podProdUrl: game.podProdUrl,
      bibleVersion: bibleEntry?.version ?? 1,
      admob: bibleEntry?.bible.admob ?? null,
      remoteConfig: remoteCfg,
      liveBible: bibleEntry?.bible ?? null,
      approvedAudioPack: approvedAudio,
    });
  });

  /**
   * Public & Admin-Preview Approved Audio Vault binary streaming endpoint.
   * Immediately blocks PENDING_APPROVAL, REJECTED, and 1-Click MUTED clips with 403 for public traffic,
   * while allowing verified Super Admin / LiveOps / Risk tokens to audit quarantined clips before approving.
   */
  app.get<{ Params: { clipId: string }; Querystring: { adminToken?: string } }>(
    "/v1/public/audio/:clipId",
    async (req, reply) => {
      const clip = store.audioVault.get(req.params.clipId);
      if (!clip) {
        return reply.code(404).send({ statusCode: 404, code: "CLIP_NOT_FOUND" });
      }

      let isAdminPreview = false;
      if (clip.status !== "APPROVED") {
        const authHdr = req.headers.authorization;
        const candidateToken = authHdr?.startsWith("Bearer ")
          ? authHdr.slice(7).trim()
          : (req.query.adminToken ?? "").trim();
        if (candidateToken) {
          try {
            await tokens.verifyAdminAccessToken(candidateToken);
            isAdminPreview = true;
          } catch {
            isAdminPreview = false;
          }
        }
        if (!isAdminPreview) {
          return reply.code(403).send({
            statusCode: 403,
            code: "AUDIO_CLIP_NOT_APPROVED",
            message: `Audio clip is currently ${clip.status} and blocked from playback.`,
          });
        }
      }

      const blob = store.audioBinaries.get(clip.clipId);
      if (!blob) {
        return reply.code(404).send({ statusCode: 404, code: "AUDIO_BINARY_MISSING" });
      }

      reply.header("Content-Type", blob.mime);
      reply.header("X-Content-Type-Options", "nosniff");
      reply.header("Cache-Control", isAdminPreview ? "no-store" : "public, max-age=30");
      return reply.code(200).send(blob.buf);
    },
  );

  app.post("/v1/auth/guest", async (req, reply) => {
    const clientIp = extractTrustedClientIp(req, env.TRUST_PROXY_HOPS);
    const ipHash = sha256Hex(clientIp);
    const rl = await limiter.consume(`auth:guest:${ipHash}`, 30, 60_000, true);
    if (!rl.allowed) {
      return reply.code(429).send({ statusCode: 429, code: "RATE_LIMITED", retryAfterSec: rl.retryAfterSec });
    }

    const parsed = GuestAuthSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Invalid guest payload." });
    }

    const player = store.getOrCreateGuestPlayer(
      parsed.data.deviceKey,
      parsed.data.displayName,
      parsed.data.countryCode,
      parsed.data.isUnder13SafeChat,
    );
    if (player.status === "BANNED" || player.status === "DELETED" || store.isTargetBanned(player.userId, player.deviceKey, ipHash)) {
      return reply.code(403).send({ statusCode: 403, code: "ACCOUNT_BANNED", message: "Access denied by global safety policy." });
    }

    const prof = store.ensureGameProfile(parsed.data.gameId, player.userId);
    const accessToken = await tokens.signPlayerAccessToken({
      sub: player.userId,
      role: "PLAYER",
      displayName: player.displayName,
    });
    const refreshToken = store.issueRefreshToken(player.userId);

    return reply.code(200).send({
      accessToken,
      refreshToken,
      expiresInSec: 900,
      player: {
        userId: player.userId,
        displayName: player.displayName,
        countryCode: player.countryCode,
        isUnder13SafeChat: player.isUnder13SafeChat,
        gameProfile: prof,
        wallets: {
          coins: store.getWalletBalance(parsed.data.gameId, player.userId, "coins"),
          gems: store.getWalletBalance(parsed.data.gameId, player.userId, "gems"),
          freezes: store.getWalletBalance(parsed.data.gameId, player.userId, "freezes"),
          hints: store.getWalletBalance(parsed.data.gameId, player.userId, "hints"),
        },
      },
    });
  });

  app.post("/v1/auth/refresh", async (req, reply) => {
    const parsed = RefreshSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "refreshToken required." });
    }
    const rot = store.rotateRefreshToken(parsed.data.refreshToken);
    if (!rot.ok) {
      return reply.code(401).send({ statusCode: 401, code: rot.code, message: "Refresh token invalid or revoked." });
    }
    const player = store.players.get(rot.userId);
    if (!player || player.status !== "ACTIVE") {
      return reply.code(401).send({ statusCode: 401, code: "ACCOUNT_INACTIVE", message: "Account is no longer active." });
    }
    const accessToken = await tokens.signPlayerAccessToken({
      sub: player.userId,
      role: "PLAYER",
      displayName: player.displayName,
    });
    return reply.code(200).send({ accessToken, refreshToken: rot.nextRefreshToken, expiresInSec: 900 });
  });

  // DPDP Data Export & Account Erasure
  app.get("/v1/auth/export", async (req, reply) => {
    const auth = req.headers.authorization;
    if (!auth?.startsWith("Bearer ")) return reply.code(401).send({ statusCode: 401, code: "UNAUTHORIZED" });
    try {
      const claims = await tokens.verifyPlayerAccessToken(auth.slice(7).trim());
      const player = store.players.get(claims.sub);
      if (!player) return reply.code(404).send({ statusCode: 404, code: "NOT_FOUND" });
      return reply.code(200).send({
        exportedAtUtc: new Date().toISOString(),
        player: { userId: player.userId, displayName: player.displayName, countryCode: player.countryCode, status: player.status },
        ledgerCount: store.ledger.filter((l) => l.creditAccount === `player:${player.userId}` || l.debitAccount === `player:${player.userId}`).length,
      });
    } catch {
      return reply.code(401).send({ statusCode: 401, code: "UNAUTHORIZED" });
    }
  });
}
