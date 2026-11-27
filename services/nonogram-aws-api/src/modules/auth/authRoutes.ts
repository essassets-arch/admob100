import crypto from "node:crypto";
import type { FastifyInstance, FastifyReply, FastifyRequest } from "fastify";
import { z } from "zod";
import type { IInkClashStore } from "../../store/dataStore.js";
import {
  generateOpaqueRefreshToken,
  sha256Hex,
  type AccessTokenClaims,
  type AuthProviderName,
  type SocialOAuthProvider,
  type TokenService,
} from "./tokenService.js";

const GuestAuthSchema = z
  .object({
    deviceId: z.string().min(6).max(128).optional(),
    displayName: z.string().min(2).max(40).optional(),
    countryCode: z.string().length(2).optional(),
  })
  .strict();

const OAuthSchema = z
  .object({
    idToken: z.string().min(8).max(4096),
    displayName: z.string().min(2).max(40).optional(),
    countryCode: z.string().length(2).optional(),
  })
  .strict();

const RefreshSchema = z
  .object({
    refreshToken: z.string().min(16).max(256),
  })
  .strict();

export async function extractBearerClaims(
  req: FastifyRequest,
  tokens: TokenService,
): Promise<AccessTokenClaims | null> {
  const auth = req.headers.authorization;
  if (!auth || !auth.startsWith("Bearer ")) return null;
  const raw = auth.slice(7).trim();
  if (!raw) return null;
  try {
    return await tokens.verifyAccessToken(raw);
  } catch {
    return null;
  }
}

export async function requireAuth(
  req: FastifyRequest,
  reply: FastifyReply,
  tokens: TokenService,
  store?: IInkClashStore,
): Promise<AccessTokenClaims | null> {
  const claims = await extractBearerClaims(req, tokens);
  if (!claims) {
    reply.code(401).send({
      statusCode: 401,
      code: "UNAUTHORIZED",
      message: "Valid Bearer access token is required.",
      requestId: req.id,
    });
    return null;
  }
  if (store) {
    const activeUser = await store.getUser(claims.sub);
    if (!activeUser) {
      reply.code(401).send({
        statusCode: 401,
        code: "ACCOUNT_INACTIVE",
        message: "Account is deleted or inactive.",
        requestId: req.id,
      });
      return null;
    }
  }
  return claims;
}

export function registerAuthRoutes(app: FastifyInstance, store: IInkClashStore, tokens: TokenService): void {
  const issueSession = async (
    userId: string,
    role: "PLAYER" | "MODERATOR" | "ADMIN",
    provider: AuthProviderName,
    familyId: string = crypto.randomUUID(),
  ) => {
    const accessToken = await tokens.signAccessToken({ sub: userId, role, provider });
    const rawRefresh = generateOpaqueRefreshToken();
    await store.storeRefreshToken({
      id: crypto.randomUUID(),
      userId,
      familyId,
      tokenHash: sha256Hex(rawRefresh),
      expiresAt: Date.now() + 30 * 24 * 60 * 60 * 1000,
    });
    return { accessToken, refreshToken: rawRefresh, expiresInSec: 900 };
  };

  app.post("/v1/auth/guest", async (req, reply) => {
    const parsed = GuestAuthSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid guest auth payload.",
        requestId: req.id,
      });
    }

    const subject = parsed.data.deviceId ?? `guest_${crypto.randomUUID()}`;
    const existing = await store.findIdentity("guest", subject);
    let user = existing ? await store.getUser(existing.userId) : undefined;
    if (!user) {
      user = await store.createUser(parsed.data.displayName ?? "Master Player", parsed.data.countryCode ?? "IN");
      await store.linkIdentity({ userId: user.id, provider: "guest", providerSubject: subject });
      await store.recordAudit(user.id, "GUEST_CREATED", "user", user.id);
    }

    const ids = await store.getUserIdentities(user.id);
    const activeProvider = ids.find((i) => i.provider !== "guest")?.provider ?? "guest";
    const session = await issueSession(user.id, user.role, activeProvider);
    return reply.code(200).send({
      ...session,
      userId: user.id,
      provider: activeProvider,
      displayName: user.displayName,
    });
  });

  const handleOAuth = (provider: SocialOAuthProvider) => async (req: FastifyRequest, reply: FastifyReply) => {
    const parsed = OAuthSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: `Invalid ${provider} authentication payload.`,
        requestId: req.id,
      });
    }

    let verified;
    try {
      verified = await tokens.verifyOAuthIdToken(provider, parsed.data.idToken);
    } catch {
      return reply.code(401).send({
        statusCode: 401,
        code: "INVALID_OAUTH_TOKEN",
        message: `Unable to verify ${provider} ID token signature or claims.`,
        requestId: req.id,
      });
    }

    // Optional atomic Guest-to-Google/Apple upgrade if caller presents valid Guest Bearer token
    const currentClaims = await extractBearerClaims(req, tokens);
    const existingOAuth = await store.findIdentity(provider, verified.subject);
    let user = existingOAuth ? await store.getUser(existingOAuth.userId) : undefined;

    if (!user && currentClaims) {
      const guestUser = await store.getUser(currentClaims.sub);
      if (guestUser) {
        user = guestUser;
        if (parsed.data.displayName) {
          await store.updateDisplayName(user.id, parsed.data.displayName);
          user.displayName = parsed.data.displayName;
        }
        await store.linkIdentity({
          userId: user.id,
          provider,
          providerSubject: verified.subject,
          emailMasked: verified.emailMasked,
        });
        await store.recordAudit(user.id, "GUEST_MERGED_OAUTH", "user", user.id, { provider });
      }
    }

    if (!user) {
      user = await store.createUser(
        parsed.data.displayName ?? verified.suggestedName ?? "InkClash Pro",
        parsed.data.countryCode ?? "IN",
      );
      await store.linkIdentity({
        userId: user.id,
        provider,
        providerSubject: verified.subject,
        emailMasked: verified.emailMasked,
      });
      await store.recordAudit(user.id, "OAUTH_SIGNUP", "user", user.id, { provider });
    }

    const session = await issueSession(user.id, user.role, provider);
    return reply.code(200).send({
      ...session,
      userId: user.id,
      provider,
      displayName: user.displayName,
    });
  };

  app.post("/v1/auth/google", handleOAuth("google"));
  app.post("/v1/auth/apple", handleOAuth("apple"));
  app.post("/v1/auth/facebook", handleOAuth("facebook"));
  app.post("/v1/auth/snapchat", handleOAuth("snapchat"));

  app.post("/v1/auth/refresh", async (req, reply) => {
    const parsed = RefreshSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Refresh token is required.",
        requestId: req.id,
      });
    }

    const hash = sha256Hex(parsed.data.refreshToken);
    const rec = await store.findRefreshToken(hash);
    if (!rec || rec.expiresAt <= Date.now()) {
      return reply.code(401).send({
        statusCode: 401,
        code: "INVALID_REFRESH_TOKEN",
        message: "Refresh token is invalid or expired.",
        requestId: req.id,
      });
    }

    // Reuse Detection (ESS Manual 03): presenting an already-used or revoked refresh token revokes entire family!
    if (rec.usedAt || rec.revokedAt) {
      await store.revokeRefreshFamily(rec.familyId);
      await store.recordAudit(rec.userId, "REFRESH_REUSE_DETECTED_FAMILY_REVOKED", "refresh_family", rec.familyId);
      return reply.code(401).send({
        statusCode: 401,
        code: "REFRESH_TOKEN_REUSE_DETECTED",
        message: "Session compromised — all tokens in this device family have been revoked.",
        requestId: req.id,
      });
    }

    await store.markRefreshTokenUsed(hash);
    const user = await store.getUser(rec.userId);
    if (!user || user.status !== "ACTIVE") {
      return reply.code(401).send({
        statusCode: 401,
        code: "ACCOUNT_INACTIVE",
        message: "Account is no longer active.",
        requestId: req.id,
      });
    }

    const ids = await store.getUserIdentities(user.id);
    const provider = ids.find((i) => i.provider !== "guest")?.provider ?? "guest";
    const nextSession = await issueSession(user.id, user.role, provider, rec.familyId);
    return reply.code(200).send({
      ...nextSession,
      userId: user.id,
      provider,
      displayName: user.displayName,
    });
  });

  app.post("/v1/auth/logout", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;
    await store.revokeAllUserRefreshTokens(claims.sub);
    await store.recordAudit(claims.sub, "LOGOUT_ALL_DEVICES", "user", claims.sub);
    return reply.code(200).send({ loggedOut: true });
  });

  app.get("/v1/auth/export", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;
    const exported = await store.exportUserData(claims.sub);
    if (!exported) {
      return reply.code(404).send({ statusCode: 404, code: "NOT_FOUND", message: "Profile not found.", requestId: req.id });
    }
    return reply.code(200).send(exported);
  });

  app.delete("/v1/auth/account", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;
    await store.eraseUserAccount(claims.sub);
    return reply.code(200).send({ erased: true });
  });
}
