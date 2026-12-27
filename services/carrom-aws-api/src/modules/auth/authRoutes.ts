import crypto from "node:crypto";
import type { FastifyInstance, FastifyRequest } from "fastify";
import { z } from "zod";
import type { AppEnv } from "../../config/env.js";
import {
  checkGlobalBanWithCore,
  eraseUserInCore,
  syncPlayerToCore,
} from "../../lib/platformCoreSync.js";
import type { ICarromStore, PlayerSnapshot } from "../../store/dataStore.js";
import { extractTrustedClientIp } from "../admin/adminSecurity.js";
import type { AdminLiveBroker } from "../admin/adminLiveBroker.js";
import type { CarromAdminStore } from "../admin/adminStore.js";
import type { AuthoritativeCarromHub } from "../carrom/carromGateway.js";
import { registerOAuthBrokerRoutes } from "./oauthBrokerRoutes.js";
import { sha256Hex, type TokenService } from "./tokenService.js";

const GuestAuthSchema = z
  .object({
    deviceKey: z.string().trim().min(6).max(128),
    displayName: z.string().trim().min(2).max(32).optional(),
    countryCode: z.string().trim().length(2).optional(),
    deviceInfo: z.string().trim().max(120).optional(),
  })
  .strict();

const RefreshSchema = z
  .object({
    refreshToken: z.string().trim().min(16).max(256),
  })
  .strict();

const LinkOAuthSchema = z
  .object({
    provider: z.enum(["google", "apple", "facebook", "snapchat"]),
    idToken: z.string().trim().min(6).max(4096),
  })
  .strict();

const SignInOAuthSchema = z
  .object({
    provider: z.enum(["google", "apple", "facebook", "snapchat"]),
    idToken: z.string().trim().min(6).max(4096),
    countryCode: z.string().trim().length(2).optional(),
    deviceInfo: z.string().trim().max(120).optional(),
  })
  .strict();

export async function tryResolveActivePlayer(
  req: FastifyRequest,
  store: ICarromStore,
  tokens: TokenService
): Promise<PlayerSnapshot | null> {
  const auth = req.headers.authorization;
  if (!auth || !auth.startsWith("Bearer ")) return null;
  const claims = await tokens.verifyAccessToken(auth.slice(7).trim());
  if (!claims) return null;
  const player = await store.getPlayer(claims.sub);
  if (!player || player.status !== "ACTIVE") return null;
  return player;
}

export async function requireActivePlayer(
  req: FastifyRequest,
  store: ICarromStore,
  tokens: TokenService
): Promise<PlayerSnapshot> {
  const auth = req.headers.authorization;
  if (!auth || !auth.startsWith("Bearer ")) {
    throw Object.assign(new Error("Missing Bearer token."), { statusCode: 401 });
  }
  const claims = await tokens.verifyAccessToken(auth.slice(7).trim());
  if (!claims) {
    throw Object.assign(new Error("Invalid or expired access token."), { statusCode: 401 });
  }
  const player = await store.getPlayer(claims.sub);
  if (!player || player.status !== "ACTIVE") {
    throw Object.assign(new Error("Account is inactive or erased."), { statusCode: 401 });
  }
  return player;
}

export function registerAuthRoutes(
  app: FastifyInstance,
  store: ICarromStore,
  tokens: TokenService,
  env?: AppEnv,
  hub?: AuthoritativeCarromHub,
  adminStore?: CarromAdminStore,
  liveBroker?: AdminLiveBroker
) {
  if (env) {
    registerOAuthBrokerRoutes(app, store, tokens, env);
  }
  app.post("/v1/auth/guest", async (req, reply) => {
    const parsed = GuestAuthSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid request.",
        requestId: req.id,
      });
    }

    const clientIp = extractTrustedClientIp(req, env?.TRUST_PROXY_HOPS ?? 1);
    const ipHash = sha256Hex(clientIp);
    if (adminStore) {
      const preBan = await adminStore.checkActiveAdminBan({ deviceKey: parsed.data.deviceKey, ipHash });
      if (preBan.banned) {
        return reply.code(403).send({
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
          message: preBan.reason || "This device is suspended.",
          requestId: req.id,
        });
      }
    }

    const player = await store.createOrLoadGuest(
      parsed.data.deviceKey,
      parsed.data.displayName,
      parsed.data.countryCode
    );
    if (adminStore) {
      const userBan = await adminStore.checkActiveAdminBan({ userId: player.userId });
      if (userBan.banned) {
        return reply.code(403).send({
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
          message: userBan.reason || "This account is suspended.",
          requestId: req.id,
        });
      }
    }
    if (adminStore) {
      const clientIp = extractTrustedClientIp(req, env?.TRUST_PROXY_HOPS ?? 1);
      const ipHash = sha256Hex(clientIp);
      const adminBan = await adminStore.checkActiveAdminBan({ userId: player.userId, ipHash });
      if (adminBan.banned) {
        await store.revokeAllRefreshTokens(player.userId);
        return reply.code(403).send({
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
          message: adminBan.reason || "This account is suspended.",
          requestId: req.id,
        });
      }
    }
    if (env) {
      const banCheck = await checkGlobalBanWithCore(env, player.userId);
      if (banCheck.banned) {
        return reply.code(403).send({
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
          message: banCheck.reason || "This account is suspended.",
          requestId: req.id,
        });
      }
    }
    const accessToken = await tokens.signAccessToken({
      sub: player.userId,
      role: player.role,
      provider: player.provider,
    });
    const refresh = tokens.generateRefreshToken();
    await store.saveRefreshToken({
      userId: player.userId,
      familyId: crypto.randomUUID(),
      tokenHash: refresh.hash,
      deviceInfo: parsed.data.deviceInfo,
      expiresAt: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000),
    });

    if (env) {
      void syncPlayerToCore(env, {
        gameId: "carrom_clash_021",
        userId: player.userId,
        deviceKey: parsed.data.deviceKey,
        provider: player.provider,
        displayName: player.displayName,
        countryCode: player.countryCode,
        eloRating: player.eloRating,
        coins: player.coins,
      });
    }

    reply.header("Cache-Control", "private, no-store");
    return reply.send({
      accessToken,
      refreshToken: refresh.raw,
      expiresInSec: 900,
      player,
    });
  });

  app.post("/v1/auth/refresh", async (req, reply) => {
    const parsed = RefreshSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid refresh token.",
        requestId: req.id,
      });
    }

    const oldHash = sha256Hex(parsed.data.refreshToken);
    const nextRefresh = tokens.generateRefreshToken();
    const rotated = await store.rotateRefreshToken(
      oldHash,
      nextRefresh.hash,
      new Date(Date.now() + 30 * 24 * 60 * 60 * 1000)
    );
    if (!rotated) {
      return reply.code(401).send({
        statusCode: 401,
        code: "REFRESH_REVOKED",
        message: "Refresh token invalid, expired, or reused.",
        requestId: req.id,
      });
    }

    const player = await store.getPlayer(rotated.userId);
    if (!player) {
      return reply.code(401).send({
        statusCode: 401,
        code: "ACCOUNT_INACTIVE",
        message: "Account unavailable.",
        requestId: req.id,
      });
    }
    if (adminStore) {
      const clientIp = extractTrustedClientIp(req, env?.TRUST_PROXY_HOPS ?? 1);
      const ipHash = sha256Hex(clientIp);
      const adminBan = await adminStore.checkActiveAdminBan({ userId: player.userId, ipHash });
      if (adminBan.banned) {
        await store.revokeAllRefreshTokens(player.userId);
        return reply.code(403).send({
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
          message: adminBan.reason || "This account is suspended.",
          requestId: req.id,
        });
      }
    }
    if (env) {
      const banCheck = await checkGlobalBanWithCore(env, player.userId);
      if (banCheck.banned) {
        await store.revokeAllRefreshTokens(player.userId);
        return reply.code(403).send({
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
          message: banCheck.reason || "This account is suspended.",
          requestId: req.id,
        });
      }
    }

    const accessToken = await tokens.signAccessToken({
      sub: player.userId,
      role: player.role,
      provider: player.provider,
    });

    reply.header("Cache-Control", "private, no-store");
    return reply.send({
      accessToken,
      refreshToken: nextRefresh.raw,
      expiresInSec: 900,
      player,
    });
  });

  app.post("/v1/auth/oauth/link", async (req, reply) => {
    const current = await requireActivePlayer(req, store, tokens);
    const parsed = LinkOAuthSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid OAuth payload.",
        requestId: req.id,
      });
    }

    const verified = await tokens.verifyOAuthToken(parsed.data.provider, parsed.data.idToken, false);
    const merged = await store.linkOAuthIdentity(
      current.userId,
      verified.provider,
      verified.subject,
      verified.emailMasked,
      verified.displayName,
      verified.avatarUrl,
      verified.avatarProvider
    );
    const accessToken = await tokens.signAccessToken({
      sub: merged.userId,
      role: merged.role,
      provider: merged.provider,
    });
    const refresh = tokens.generateRefreshToken();
    await store.saveRefreshToken({
      userId: merged.userId,
      familyId: crypto.randomUUID(),
      tokenHash: refresh.hash,
      deviceInfo: "oauth_link",
      expiresAt: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000),
    });

    if (env) {
      void syncPlayerToCore(env, {
        gameId: "carrom_clash_021",
        userId: merged.userId,
        provider: merged.provider,
        displayName: merged.displayName,
        countryCode: merged.countryCode,
        eloRating: merged.eloRating,
        coins: merged.coins,
      });
    }

    reply.header("Cache-Control", "private, no-store");
    return reply.send({
      accessToken,
      refreshToken: refresh.raw,
      expiresInSec: 900,
      player: merged,
    });
  });

  // Unauthenticated OAuth sign-in / recovery endpoint: allows OAuth-linked devices whose refresh
  // token expired/revoked (403 ACCOUNT_REQUIRES_OAUTH on /v1/auth/guest) to sign back in directly
  // using a cryptographically verified Google/Apple/Facebook/Snapchat token without needing a guest JWT first.
  app.post("/v1/auth/oauth/signin", async (req, reply) => {
    const parsed = SignInOAuthSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid OAuth sign-in payload.",
        requestId: req.id,
      });
    }

    const verified = await tokens.verifyOAuthToken(parsed.data.provider, parsed.data.idToken, false);
    const player = await store.signInWithOAuthIdentity(
      verified.provider,
      verified.subject,
      verified.emailMasked,
      verified.displayName,
      verified.avatarUrl,
      verified.avatarProvider,
      parsed.data.countryCode
    );
    if (adminStore) {
      const clientIp = extractTrustedClientIp(req, env?.TRUST_PROXY_HOPS ?? 1);
      const ipHash = sha256Hex(clientIp);
      const adminBan = await adminStore.checkActiveAdminBan({ userId: player.userId, ipHash });
      if (adminBan.banned) {
        await store.revokeAllRefreshTokens(player.userId);
        return reply.code(403).send({
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
          message: adminBan.reason || "This account is suspended.",
          requestId: req.id,
        });
      }
    }
    if (env) {
      const banCheck = await checkGlobalBanWithCore(env, player.userId);
      if (banCheck.banned) {
        await store.revokeAllRefreshTokens(player.userId);
        return reply.code(403).send({
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
          message: banCheck.reason || "This account is suspended.",
          requestId: req.id,
        });
      }
    }

    const accessToken = await tokens.signAccessToken({
      sub: player.userId,
      role: player.role,
      provider: player.provider,
    });
    const refresh = tokens.generateRefreshToken();
    await store.saveRefreshToken({
      userId: player.userId,
      familyId: crypto.randomUUID(),
      tokenHash: refresh.hash,
      deviceInfo: parsed.data.deviceInfo ?? `oauth_signin_${verified.provider}`,
      expiresAt: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000),
    });

    if (env) {
      void syncPlayerToCore(env, {
        gameId: "carrom_clash_021",
        userId: player.userId,
        provider: player.provider,
        displayName: player.displayName,
        countryCode: player.countryCode,
        eloRating: player.eloRating,
        coins: player.coins,
      });
    }
    liveBroker?.publish("player", { action: "PLAYER_SIGNED_IN", userId: player.userId });

    reply.header("Cache-Control", "private, no-store");
    return reply.send({
      accessToken,
      refreshToken: refresh.raw,
      expiresInSec: 900,
      player,
    });
  });

  app.get("/v1/auth/me", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    reply.header("Cache-Control", "private, no-store");
    return reply.send({ player });
  });

  app.get("/v1/auth/export", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const data = await store.exportUserData(player.userId);
    reply.header("Cache-Control", "private, no-store");
    return reply.send(data);
  });

  app.delete("/v1/auth/account", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    await store.eraseUserAccount(player.userId);
    hub?.disconnectUser(player.userId);
    liveBroker?.publish("player", { action: "PLAYER_ERASED", userId: player.userId });
    if (env) {
      void eraseUserInCore(env, player.userId);
    }
    reply.header("Cache-Control", "private, no-store");
    return reply.send({ erased: true, userId: player.userId });
  });
}
