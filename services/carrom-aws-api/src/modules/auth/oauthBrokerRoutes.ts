import crypto from "node:crypto";
import type { FastifyInstance } from "fastify";
import { z } from "zod";
import type { AppEnv } from "../../config/env.js";
import { checkGlobalBanWithCore, syncPlayerToCore } from "../../lib/platformCoreSync.js";
import type { ICarromStore, PlayerSnapshot } from "../../store/dataStore.js";
import { tryResolveActivePlayer } from "./authRoutes.js";
import { sha256Hex, type SocialOAuthProvider, type TokenService } from "./tokenService.js";

interface PendingOAuthSession {
  sessionId: string;
  state?: string;
  mode: "link" | "signin";
  userId: string | null;
  pollSecretHash?: string;
  provider: "google" | "snapchat" | "facebook";
  codeVerifier?: string;
  createdAtMs: number;
  expiresAtMs: number;
  status: "PENDING" | "COMPLETED" | "FAILED";
  errorMessage?: string;
  completedResult?: {
    accessToken: string;
    refreshToken: string;
    expiresInSec: number;
    player: PlayerSnapshot;
  };
}

interface OAuthLaunchTicket {
  mode: "link" | "signin";
  userId: string | null;
  sessionId: string;
  provider: "google" | "snapchat" | "facebook";
  expiresAtMs: number;
}

const MAX_PENDING_SESSIONS = 5000;
const SESSION_TTL_MS = 10 * 60 * 1000;
const TICKET_TTL_SEC = 60;
const sessionsByState = new Map<string, PendingOAuthSession>();
const sessionsById = new Map<string, PendingOAuthSession>();
const ticketsFallback = new Map<string, OAuthLaunchTicket>();

function pruneExpiredSessions(now = Date.now()): void {
  for (const [id, sess] of sessionsById) {
    if (sess.expiresAtMs <= now) {
      sessionsById.delete(id);
      if (sess.state) sessionsByState.delete(sess.state);
    }
  }
  for (const [tk, rec] of ticketsFallback) {
    if (rec.expiresAtMs <= now) ticketsFallback.delete(tk);
  }
  while (sessionsById.size > MAX_PENDING_SESSIONS) {
    const oldestKey = sessionsById.keys().next().value;
    if (!oldestKey) break;
    const old = sessionsById.get(oldestKey);
    sessionsById.delete(oldestKey);
    if (old?.state) sessionsByState.delete(old.state);
  }
}

function timingSafeHexEqual(a: string, b: string): boolean {
  if (a.length !== b.length || a.length === 0) return false;
  try {
    return crypto.timingSafeEqual(Buffer.from(a, "hex"), Buffer.from(b, "hex"));
  } catch {
    return false;
  }
}

function escapeHtml(raw: string): string {
  return raw
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#39;");
}

function buildReturnHtml(opts: {
  ok: boolean;
  title: string;
  subtitle: string;
  sessionId?: string;
  provider: string;
}): string {
  const deepQuery = new URLSearchParams({
    status: opts.ok ? "ok" : "error",
    provider: opts.provider,
    ...(opts.sessionId ? { sessionId: opts.sessionId } : {}),
  }).toString();
  const customUri = `carromclash://oauth?${deepQuery}`;
  const androidIntentUri = `intent://oauth?${deepQuery}#Intent;scheme=carromclash;package=com.emperorsmartsolutions.carromclash;end`;
  const accent = opts.ok ? "#22c55e" : "#f59e0b";

  return `<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width,initial-scale=1" />
  <title>${escapeHtml(opts.title)} — Carrom Clash</title>
  <style>
    body { margin:0; min-height:100vh; display:flex; align-items:center; justify-content:center; background:#07132c; color:#f8fafc; font-family:system-ui,-apple-system,sans-serif; padding:24px; box-sizing:border-box; }
    .card { max-width:420px; width:100%; background:#0f2147; border:1px solid rgba(251,191,36,0.35); border-radius:20px; padding:28px 24px; text-align:center; box-shadow:0 20px 50px rgba(0,0,0,0.45); }
    .badge { display:inline-block; padding:6px 14px; border-radius:999px; font-size:12px; font-weight:700; letter-spacing:0.08em; text-transform:uppercase; background:rgba(255,255,255,0.08); color:${accent}; margin-bottom:14px; }
    h1 { margin:0 0 10px; font-size:22px; }
    p { margin:0 0 22px; font-size:15px; line-height:1.5; color:#cbd5e1; }
    .btn { display:block; width:100%; box-sizing:border-box; padding:15px 18px; border-radius:14px; background:${accent}; color:#061024; font-weight:800; font-size:16px; text-decoration:none; margin-bottom:10px; }
    .sub { font-size:12px; color:#94a3b8; }
  </style>
</head>
<body>
  <div class="card">
    <div class="badge">${opts.ok ? "Connected" : "Notice"}</div>
    <h1>${escapeHtml(opts.title)}</h1>
    <p>${escapeHtml(opts.subtitle)}</p>
    <a class="btn" id="openBtn" href="${escapeHtml(androidIntentUri)}">Return to Carrom Clash</a>
    <div class="sub">If the app doesn't open automatically, tap the button above or switch back to Carrom Clash.</div>
  </div>
  <script>
    setTimeout(function () { window.location.href = ${JSON.stringify(customUri)}; }, 180);
  </script>
</body>
</html>`;
}

const StartParamsSchema = z.object({
  provider: z.enum(["google", "snapchat", "facebook"]),
});

const TicketBodySchema = z
  .object({
    provider: z.enum(["google", "snapchat", "facebook"]),
  })
  .strict();

const StartQuerySchema = z.union([
  z.object({
    ticket: z.string().regex(/^[A-Za-z0-9_-]{20,96}$/),
  }),
  z.object({
    sessionId: z.string().regex(/^[A-Za-z0-9_-]{16,64}$/),
    token: z.string().min(16).max(2048),
  }),
]);

const CompleteSessionSchema = z
  .object({
    sessionId: z.string().regex(/^[A-Za-z0-9_-]{16,64}$/),
    pollSecret: z.string().regex(/^[A-Za-z0-9_-]{24,128}$/).optional(),
  })
  .strict();

export function registerOAuthBrokerRoutes(
  app: FastifyInstance,
  store: ICarromStore,
  tokens: TokenService,
  env: AppEnv
) {
  const resolveGoogleWebClientId = (): string => {
    if (env.GOOGLE_OAUTH_CLIENT_ID.trim()) return env.GOOGLE_OAUTH_CLIENT_ID.trim();
    const first = env.GOOGLE_CLIENT_IDS.split(",")
      .map((s) => s.trim())
      .find(Boolean);
    return first ?? "";
  };

  const publicBase = env.PUBLIC_API_BASE_URL.replace(/\/+$/, "");

  const saveLaunchTicket = async (ticket: string, payload: OAuthLaunchTicket): Promise<void> => {
    const redis = store.getRedisClient?.();
    if (redis) {
      try {
        if (redis.status === "wait") await redis.connect();
        await redis.set(`carrom:oauth:ticket:${ticket}`, JSON.stringify(payload), "EX", TICKET_TTL_SEC);
        return;
      } catch {
        // Fallback cleanly to memory map
      }
    }
    ticketsFallback.set(ticket, payload);
  };

  const consumeLaunchTicket = async (ticket: string): Promise<OAuthLaunchTicket | null> => {
    const redis = store.getRedisClient?.();
    if (redis) {
      try {
        if (redis.status === "wait") await redis.connect();
        const key = `carrom:oauth:ticket:${ticket}`;
        const raw = await redis.getdel(key).catch(async () => {
          const val = await redis.get(key);
          if (val) await redis.del(key);
          return val;
        });
        if (!raw) return null;
        const parsed = JSON.parse(raw) as OAuthLaunchTicket;
        if (parsed.expiresAtMs <= Date.now()) return null;
        return parsed;
      } catch {
        // Fall through
      }
    }
    const rec = ticketsFallback.get(ticket);
    ticketsFallback.delete(ticket);
    if (!rec || rec.expiresAtMs <= Date.now()) return null;
    return rec;
  };

  // Public runtime OAuth client discovery (allows Android Credential Manager & OAuth buttons to activate without app rebuild!)
  app.get("/v1/auth/oauth/config", async (_req, reply) => {
    const googleWebClientId = resolveGoogleWebClientId();
    reply.header("Cache-Control", "public, max-age=60");
    return reply.send({
      googleWebClientId,
      googleConfigured: Boolean(googleWebClientId),
      snapchatConfigured: Boolean(env.SNAPCHAT_CLIENT_ID.trim()),
      facebookConfigured: Boolean(env.FACEBOOK_APP_ID.trim() && env.FACEBOOK_APP_SECRET.trim()),
    });
  });

  // Issue a 60-second single-use opaque OAuth launch ticket + server-generated sessionId + PoP pollSecret
  // Supports BOTH authenticated linking (Bearer present) and unauthenticated OAuth sign-in/recovery (no Bearer needed!).
  app.post("/v1/auth/oauth/ticket", async (req, reply) => {
    const current = await tryResolveActivePlayer(req, store, tokens);
    const parsed = TicketBodySchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid OAuth provider.",
        requestId: req.id,
      });
    }

    pruneExpiredSessions();
    const now = Date.now();
    const mode: "link" | "signin" = current ? "link" : "signin";
    const ticket = crypto.randomBytes(24).toString("base64url");
    const sessionId = crypto.randomBytes(18).toString("base64url");
    const pollSecret = crypto.randomBytes(32).toString("base64url");
    const pollSecretHash = sha256Hex(pollSecret);

    // Pre-register the PENDING session immediately so early app-focus polls return PENDING (never 404!).
    sessionsById.set(sessionId, {
      sessionId,
      mode,
      userId: current?.userId ?? null,
      pollSecretHash,
      provider: parsed.data.provider,
      createdAtMs: now,
      expiresAtMs: now + SESSION_TTL_MS,
      status: "PENDING",
    });

    await saveLaunchTicket(ticket, {
      mode,
      userId: current?.userId ?? null,
      sessionId,
      provider: parsed.data.provider,
      expiresAtMs: now + TICKET_TTL_SEC * 1000,
    });

    reply.header("Cache-Control", "private, no-store");
    return reply.send({
      ticket,
      sessionId,
      pollSecret,
      mode,
      provider: parsed.data.provider,
      startUrl: `${publicBase}/v1/auth/oauth/start/${parsed.data.provider}?ticket=${encodeURIComponent(ticket)}`,
      expiresInSec: TICKET_TTL_SEC,
    });
  });

  // Start real OAuth 2.0 Authorization Code + PKCE flow in system browser / Custom Tab
  app.get("/v1/auth/oauth/start/:provider", async (req, reply) => {
    const pParsed = StartParamsSchema.safeParse(req.params);
    const qParsed = StartQuerySchema.safeParse(req.query);
    if (!pParsed.success || !qParsed.success) {
      reply.type("text/html; charset=utf-8");
      return reply.code(400).send(
        buildReturnHtml({
          ok: false,
          title: "Invalid Sign-In Request",
          subtitle: "Please return to Carrom Clash and tap the sign-in button again.",
          provider: "oauth",
        })
      );
    }

    const { provider } = pParsed.data;
    let mode: "link" | "signin" = "link";
    let userId: string | null = null;
    let sessionId = "";

    if ("ticket" in qParsed.data) {
      const consumed = await consumeLaunchTicket(qParsed.data.ticket);
      if (!consumed || consumed.provider !== provider) {
        reply.type("text/html; charset=utf-8");
        return reply.code(401).send(
          buildReturnHtml({
            ok: false,
            title: "Sign-In Link Expired",
            subtitle: "Please return to Carrom Clash and tap Sign In again.",
            provider,
          })
        );
      }
      mode = consumed.mode ?? (consumed.userId ? "link" : "signin");
      userId = consumed.userId ?? null;
      sessionId = consumed.sessionId;
    } else {
      // Legacy fallback for pre-v1.0.5 clients; prevent cross-user sessionId hijacking
      const claims = await tokens.verifyAccessToken(qParsed.data.token);
      if (!claims) {
        reply.type("text/html; charset=utf-8");
        return reply.code(401).send(
          buildReturnHtml({
            ok: false,
            title: "Session Expired",
            subtitle: "Please reopen Carrom Clash and try connecting your account again.",
            sessionId: qParsed.data.sessionId,
            provider,
          })
        );
      }
      const existingSess = sessionsById.get(qParsed.data.sessionId);
      if (existingSess && existingSess.userId !== claims.sub) {
        reply.type("text/html; charset=utf-8");
        return reply.code(409).send(
          buildReturnHtml({
            ok: false,
            title: "Invalid Session",
            subtitle: "Please reopen Carrom Clash and start a new sign-in session.",
            provider,
          })
        );
      }
      mode = "link";
      userId = claims.sub;
      sessionId = qParsed.data.sessionId;
    }

    pruneExpiredSessions();
    const codeVerifier = crypto.randomBytes(32).toString("base64url");
    const codeChallenge = crypto.createHash("sha256").update(codeVerifier).digest("base64url");
    const state = crypto.randomBytes(24).toString("base64url");
    const redirectUri = `${publicBase}/v1/auth/oauth/callback/${provider}`;

    let authorizeUrl = "";
    if (provider === "snapchat") {
      const clientId = env.SNAPCHAT_CLIENT_ID.trim();
      if (!clientId) {
        reply.type("text/html; charset=utf-8");
        return reply.code(503).send(
          buildReturnHtml({
            ok: false,
            title: "Snapchat Login Setup Pending",
            subtitle: "Snapchat Login Kit Client ID is not configured on the server yet.",
            sessionId,
            provider,
          })
        );
      }
      const u = new URL("https://accounts.snapchat.com/accounts/oauth2/authorize");
      u.searchParams.set("client_id", clientId);
      u.searchParams.set("redirect_uri", redirectUri);
      u.searchParams.set("response_type", "code");
      u.searchParams.set(
        "scope",
        "https://auth.snapchat.com/oauth2/api/user.display_name https://auth.snapchat.com/oauth2/api/user.bitmoji.avatar"
      );
      u.searchParams.set("state", state);
      u.searchParams.set("code_challenge", codeChallenge);
      u.searchParams.set("code_challenge_method", "S256");
      authorizeUrl = u.toString();
    } else if (provider === "google") {
      const clientId = resolveGoogleWebClientId();
      if (!clientId || !env.GOOGLE_OAUTH_CLIENT_SECRET.trim()) {
        reply.type("text/html; charset=utf-8");
        return reply.code(503).send(
          buildReturnHtml({
            ok: false,
            title: "Google Login Setup Pending",
            subtitle: "Google OAuth Client credentials are not configured on the server yet.",
            sessionId,
            provider,
          })
        );
      }
      const u = new URL("https://accounts.google.com/o/oauth2/v2/auth");
      u.searchParams.set("client_id", clientId);
      u.searchParams.set("redirect_uri", redirectUri);
      u.searchParams.set("response_type", "code");
      u.searchParams.set("scope", "openid email profile");
      u.searchParams.set("prompt", "select_account");
      u.searchParams.set("state", state);
      u.searchParams.set("code_challenge", codeChallenge);
      u.searchParams.set("code_challenge_method", "S256");
      authorizeUrl = u.toString();
    } else {
      const appId = env.FACEBOOK_APP_ID.trim();
      if (!appId || !env.FACEBOOK_APP_SECRET.trim()) {
        reply.type("text/html; charset=utf-8");
        return reply.code(503).send(
          buildReturnHtml({
            ok: false,
            title: "Facebook Login Setup Pending",
            subtitle: "Facebook OAuth App credentials are not configured on the server yet.",
            sessionId,
            provider,
          })
        );
      }
      const u = new URL("https://www.facebook.com/v20.0/dialog/oauth");
      u.searchParams.set("client_id", appId);
      u.searchParams.set("redirect_uri", redirectUri);
      u.searchParams.set("response_type", "code");
      u.searchParams.set("scope", "public_profile,email");
      u.searchParams.set("state", state);
      u.searchParams.set("code_challenge", codeChallenge);
      u.searchParams.set("code_challenge_method", "S256");
      authorizeUrl = u.toString();
    }

    const now = Date.now();
    const preRegistered = sessionsById.get(sessionId);
    const record: PendingOAuthSession = {
      sessionId,
      state,
      mode: preRegistered?.mode ?? mode,
      userId: preRegistered?.userId ?? userId,
      pollSecretHash: preRegistered?.pollSecretHash,
      provider,
      codeVerifier,
      createdAtMs: preRegistered?.createdAtMs ?? now,
      expiresAtMs: now + SESSION_TTL_MS,
      status: "PENDING",
    };
    sessionsById.set(sessionId, record);
    sessionsByState.set(state, record);

    reply.header("Cache-Control", "private, no-store");
    return reply.redirect(authorizeUrl);
  });

  // OAuth 2.0 Callback: exchanges code + PKCE verifier -> fetches profile/Bitmoji -> links player!
  app.get("/v1/auth/oauth/callback/:provider", async (req, reply) => {
    pruneExpiredSessions();
    const pParsed = StartParamsSchema.safeParse(req.params);
    const q = (req.query ?? {}) as Record<string, string | undefined>;
    const provider = pParsed.success ? pParsed.data.provider : "google";
    const state = typeof q.state === "string" ? q.state : "";
    const code = typeof q.code === "string" ? q.code : "";
    const errParam = typeof q.error === "string" ? q.error : "";

    const sess = state ? sessionsByState.get(state) : undefined;
    if (!sess || sess.provider !== provider || sess.status !== "PENDING") {
      reply.type("text/html; charset=utf-8");
      return reply.code(400).send(
        buildReturnHtml({
          ok: false,
          title: "Sign-In Session Expired",
          subtitle: "This login link has already been used or expired. Please try again from Carrom Clash.",
          provider,
        })
      );
    }
    sessionsByState.delete(state);

    if (errParam || !code) {
      sess.status = "FAILED";
      sess.errorMessage = errParam || "Authorization cancelled.";
      reply.type("text/html; charset=utf-8");
      return reply.send(
        buildReturnHtml({
          ok: false,
          title: "Sign-In Cancelled",
          subtitle: "No changes were made to your Carrom Clash profile.",
          sessionId: sess.sessionId,
          provider,
        })
      );
    }

    const redirectUri = `${publicBase}/v1/auth/oauth/callback/${provider}`;
    try {
      let tokenForVerify = "";

      if (!sess.codeVerifier) {
        throw new Error("Missing PKCE verifier for OAuth session.");
      }

      if (provider === "snapchat") {
        const body = new URLSearchParams({
          grant_type: "authorization_code",
          client_id: env.SNAPCHAT_CLIENT_ID.trim(),
          code,
          redirect_uri: redirectUri,
          code_verifier: sess.codeVerifier,
        });
        const headers: Record<string, string> = {
          "Content-Type": "application/x-www-form-urlencoded",
        };
        if (env.SNAPCHAT_CLIENT_SECRET.trim()) {
          const basic = Buffer.from(
            `${env.SNAPCHAT_CLIENT_ID.trim()}:${env.SNAPCHAT_CLIENT_SECRET.trim()}`
          ).toString("base64");
          headers.Authorization = `Basic ${basic}`;
        }
        const tokRes = await fetch("https://accounts.snapchat.com/accounts/oauth2/token", {
          method: "POST",
          headers,
          body: body.toString(),
          signal: AbortSignal.timeout(7000),
        });
        if (!tokRes.ok) {
          throw new Error("Snapchat token exchange rejected.");
        }
        const tokJson = (await tokRes.json()) as { access_token?: string };
        if (!tokJson.access_token) throw new Error("Missing Snapchat access_token.");
        tokenForVerify = tokJson.access_token;
      } else if (provider === "google") {
        const clientId = resolveGoogleWebClientId();
        const body = new URLSearchParams({
          grant_type: "authorization_code",
          client_id: clientId,
          client_secret: env.GOOGLE_OAUTH_CLIENT_SECRET.trim(),
          code,
          redirect_uri: redirectUri,
          code_verifier: sess.codeVerifier,
        });
        const tokRes = await fetch("https://oauth2.googleapis.com/token", {
          method: "POST",
          headers: { "Content-Type": "application/x-www-form-urlencoded" },
          body: body.toString(),
          signal: AbortSignal.timeout(7000),
        });
        if (!tokRes.ok) {
          throw new Error("Google token exchange rejected.");
        }
        const tokJson = (await tokRes.json()) as { id_token?: string };
        if (!tokJson.id_token) throw new Error("Missing Google id_token.");
        tokenForVerify = tokJson.id_token;
      } else {
        const u = new URL("https://graph.facebook.com/v20.0/oauth/access_token");
        u.searchParams.set("client_id", env.FACEBOOK_APP_ID.trim());
        u.searchParams.set("client_secret", env.FACEBOOK_APP_SECRET.trim());
        u.searchParams.set("redirect_uri", redirectUri);
        u.searchParams.set("code", code);
        u.searchParams.set("code_verifier", sess.codeVerifier);
        const tokRes = await fetch(u.toString(), { signal: AbortSignal.timeout(7000) });
        if (!tokRes.ok) {
          throw new Error("Facebook token exchange rejected.");
        }
        const tokJson = (await tokRes.json()) as { access_token?: string };
        if (!tokJson.access_token) throw new Error("Missing Facebook access_token.");
        tokenForVerify = tokJson.access_token;
      }

      const verified = await tokens.verifyOAuthToken(provider as SocialOAuthProvider, tokenForVerify, true);
      const merged =
        sess.mode === "link" && sess.userId
          ? await store.linkOAuthIdentity(
              sess.userId,
              verified.provider,
              verified.subject,
              verified.emailMasked,
              verified.displayName,
              verified.avatarUrl,
              verified.avatarProvider
            )
          : await store.signInWithOAuthIdentity(
              verified.provider,
              verified.subject,
              verified.emailMasked,
              verified.displayName,
              verified.avatarUrl,
              verified.avatarProvider
            );

      const banCheck = await checkGlobalBanWithCore(env, merged.userId);
      if (banCheck.banned) {
        await store.revokeAllRefreshTokens(merged.userId);
        throw Object.assign(new Error(banCheck.reason || "This account is suspended."), {
          statusCode: 403,
          code: "ACCOUNT_SUSPENDED",
        });
      }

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
        deviceInfo: `oauth_broker_${provider}`,
        expiresAt: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000),
      });

      void syncPlayerToCore(env, {
        gameId: "carrom_clash_021",
        userId: merged.userId,
        provider: merged.provider,
        displayName: merged.displayName,
        countryCode: merged.countryCode,
        eloRating: merged.eloRating,
        coins: merged.coins,
      });

      sess.status = "COMPLETED";
      sess.expiresAtMs = Date.now() + 5 * 60 * 1000;
      sess.completedResult = {
        accessToken,
        refreshToken: refresh.raw,
        expiresInSec: 900,
        player: merged,
      };

      reply.header("Cache-Control", "private, no-store");
      reply.type("text/html; charset=utf-8");
      return reply.send(
        buildReturnHtml({
          ok: true,
          title: `${provider.charAt(0).toUpperCase() + provider.slice(1)} Connected!`,
          subtitle: `Welcome, ${merged.displayName}! Your cloud profile and avatar are synced.`,
          sessionId: sess.sessionId,
          provider,
        })
      );
    } catch (err) {
      sess.status = "FAILED";
      sess.errorMessage = err instanceof Error ? err.message : "OAuth verification failed.";
      reply.header("Cache-Control", "private, no-store");
      reply.type("text/html; charset=utf-8");
      return reply.code(400).send(
        buildReturnHtml({
          ok: false,
          title: "Could Not Complete Sign-In",
          subtitle: sess.errorMessage,
          sessionId: sess.sessionId,
          provider,
        })
      );
    }
  });

  // One-time poll/complete endpoint invoked when Unity resumes or receives carromclash://oauth.
  // Authorized via EITHER valid Bearer JWT matching sess.userId (link mode / legacy clients)
  // OR constant-time PoP pollSecret returned exclusively to the app instance that requested the ticket.
  app.post("/v1/auth/oauth/complete-session", async (req, reply) => {
    const parsed = CompleteSessionSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid OAuth session ID.",
        requestId: req.id,
      });
    }

    const current = await tryResolveActivePlayer(req, store, tokens);
    if (!current && !parsed.data.pollSecret) {
      return reply.code(401).send({
        statusCode: 401,
        code: "UNAUTHORIZED",
        message: "Missing Bearer token or OAuth poll secret.",
        requestId: req.id,
      });
    }

    pruneExpiredSessions();
    const sess = sessionsById.get(parsed.data.sessionId);
    if (!sess) {
      return reply.code(404).send({
        statusCode: 404,
        code: "OAUTH_SESSION_NOT_FOUND",
        message: "OAuth session not found or expired.",
        requestId: req.id,
      });
    }

    const bearerMatches = Boolean(current && sess.userId && sess.userId === current.userId);
    const secretMatches = Boolean(
      parsed.data.pollSecret &&
        sess.pollSecretHash &&
        timingSafeHexEqual(sha256Hex(parsed.data.pollSecret), sess.pollSecretHash)
    );
    if (!bearerMatches && !secretMatches) {
      if (!current) {
        return reply.code(401).send({
          statusCode: 401,
          code: "INVALID_POLL_SECRET",
          message: "Invalid OAuth session secret.",
          requestId: req.id,
        });
      }
      return reply.code(404).send({
        statusCode: 404,
        code: "OAUTH_SESSION_NOT_FOUND",
        message: "OAuth session not found or expired.",
        requestId: req.id,
      });
    }

    if (sess.status === "PENDING") {
      reply.header("Cache-Control", "private, no-store");
      return reply.send({ status: "PENDING", provider: sess.provider });
    }

    // Consume one-time session
    sessionsById.delete(sess.sessionId);
    if (sess.status === "FAILED" || !sess.completedResult) {
      reply.header("Cache-Control", "private, no-store");
      return reply.send({
        status: "FAILED",
        provider: sess.provider,
        message: sess.errorMessage ?? "Sign-in was not completed.",
      });
    }

    reply.header("Cache-Control", "private, no-store");
    return reply.send({
      status: "COMPLETED",
      provider: sess.provider,
      accessToken: sess.completedResult.accessToken,
      refreshToken: sess.completedResult.refreshToken,
      expiresInSec: sess.completedResult.expiresInSec,
      player: sess.completedResult.player,
    });
  });
}
