import cors from "@fastify/cors";
import helmet from "@fastify/helmet";
import rateLimit from "@fastify/rate-limit";
import websocket from "@fastify/websocket";
import Fastify, { type FastifyInstance } from "fastify";
import { loadEnv, type AppEnv } from "./config/env.js";
import { startPlatformHeartbeatLoop } from "./lib/platformCoreSync.js";
import { registerAdminRoutes } from "./modules/admin/adminRoutes.js";
import { registerAuthRoutes } from "./modules/auth/authRoutes.js";
import { TokenService } from "./modules/auth/tokenService.js";
import { registerChatRoutes, SocialChatService } from "./modules/chat/chatRoutes.js";
import { createDuelCoordinator, type IDuelCoordinator } from "./modules/duel/duelCoordinator.js";
import { AuthoritativeDuelHub, registerDuelRoutes } from "./modules/duel/duelGateway.js";
import { registerLeaderboardRoutes } from "./modules/leaderboard/leaderboardRoutes.js";
import { registerLiveOpsRoutes } from "./modules/liveops/liveopsRoutes.js";
import { LiveOpsConfigService } from "./modules/liveops/liveopsStore.js";
import { registerProgressionRoutes } from "./modules/progression/progressionRoutes.js";
import type { IInkClashStore } from "./store/dataStore.js";
import { createInkClashStore } from "./store/prismaStore.js";

export interface BuiltServer {
  app: FastifyInstance;
  store: IInkClashStore;
  hub: AuthoritativeDuelHub;
  env: AppEnv;
}

export async function buildApp(
  envOverrides?: Partial<Record<string, string>>,
  customStore?: IInkClashStore,
  customCoordinator?: IDuelCoordinator,
): Promise<BuiltServer> {
  const env = loadEnv(envOverrides);
  const store = customStore ?? createInkClashStore(env.DATABASE_URL, env.REDIS_URL);
  const tokens = new TokenService(env);
  const liveOps = new LiveOpsConfigService({
    minBinaryVersion: env.MIN_BINARY_VERSION,
    liveopsSeason: env.LIVEOPS_SEASON,
    addressablesCatalogUrl: env.ADDRESSABLES_CDN_URL,
  });
  const chat = new SocialChatService();
  const coordinator = customCoordinator ?? createDuelCoordinator(env.REDIS_URL);
  const hub = new AuthoritativeDuelHub(store, env.NODE_ENV === "test", coordinator, env);
  await hub.ready();
  const stopHeartbeat = startPlatformHeartbeatLoop(env, "inkclash_001", () => hub.getTelemetryBreakdown());

  const app = Fastify({
    logger:
      env.NODE_ENV === "test"
        ? false
        : {
            level: "info",
            redact: {
              paths: [
                "req.headers.authorization",
                "req.headers.cookie",
                "req.body.idToken",
                "req.body.refreshToken",
                "res.body.accessToken",
                "res.body.refreshToken",
              ],
              censor: "[REDACTED]",
            },
          },
    trustProxy: true,
    bodyLimit: 256 * 1024,
  });

  await app.register(helmet, {
    contentSecurityPolicy: false,
    crossOriginResourcePolicy: { policy: "cross-origin" },
  });

  const allowedOrigins = env.CORS_ALLOWED_ORIGINS.split(",")
    .map((o) => o.trim())
    .filter(Boolean);

  await app.register(cors, {
    origin: (origin, cb) => {
      if (!origin || allowedOrigins.includes(origin) || env.NODE_ENV !== "production") {
        cb(null, true);
        return;
      }
      cb(new Error("CORS origin not allowed"), false);
    },
    credentials: true,
  });

  await app.register(rateLimit, {
    max: env.NODE_ENV === "test" ? 1000 : 120,
    timeWindow: "1 minute",
  });

  // Register graceful WebSocket drain BEFORE @fastify/websocket so SERVER_DRAINING + 1001 reaches clients first
  app.addHook("preClose", async () => {
    stopHeartbeat();
    await hub.drainAndClose();
  });

  await app.register(websocket, {
    options: { maxPayload: 16 * 1024 },
  });

  // Allow mobile clients (Unity/iOS/Android) to send `Content-Type: application/json` with empty body on DELETE/POST
  app.removeContentTypeParser("application/json");
  app.addContentTypeParser("application/json", { parseAs: "string" }, (_req, body, done) => {
    const raw = typeof body === "string" ? body.trim() : "";
    if (!raw) {
      done(null, {});
      return;
    }
    try {
      done(null, JSON.parse(raw));
    } catch (err) {
      done(err as Error, undefined);
    }
  });

  // Centralized error handler — zero stack traces leaked in production (ESS Manual 03 & 06)
  app.setErrorHandler((err: unknown, req, reply) => {
    const statusCode =
      typeof err === "object" && err !== null && "statusCode" in err && typeof (err as { statusCode: unknown }).statusCode === "number"
        ? (err as { statusCode: number }).statusCode
        : 500;
    const message =
      statusCode >= 500 && env.NODE_ENV === "production"
        ? "An unexpected internal error occurred."
        : err instanceof Error
          ? err.message
          : "Request failed.";

    req.log?.error({ err, requestId: req.id }, "Unhandled error");
    reply.code(statusCode).send({
      statusCode,
      code: statusCode >= 500 ? "INTERNAL_ERROR" : "REQUEST_ERROR",
      message,
      requestId: req.id,
    });
  });

  registerLiveOpsRoutes(app, store, hub, liveOps);
  registerAuthRoutes(app, store, tokens);
  registerProgressionRoutes(app, store, tokens, liveOps);
  registerLeaderboardRoutes(app, store);
  registerDuelRoutes(app, env, store, tokens, hub);
  registerChatRoutes(app, store, tokens, hub, liveOps, chat);
  registerAdminRoutes(app, env, store, tokens, hub, liveOps, chat);

  // Google Play Store & AdMob mandatory public compliance endpoints
  app.get("/app-ads.txt", async (_req, reply) => {
    reply
      .header("Content-Type", "text/plain; charset=utf-8")
      .header("Cache-Control", "public, max-age=3600")
      .send("google.com, pub-9661048212416719, DIRECT, f08c47fec0942fa0\n");
  });

  app.get("/privacy", async (_req, reply) => {
    reply
      .header("Content-Type", "text/html; charset=utf-8")
      .header("Cache-Control", "public, max-age=3600")
      .send(`<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>InkClash: Nonogram Duel Privacy Policy — Emperor Smart Solutions</title><style>body{font-family:system-ui,-apple-system,sans-serif;max-width:760px;margin:40px auto;padding:0 20px;line-height:1.6;color:#161b26;background:#f5efe2}h1,h2{color:#1e40af}code{background:#e8ddc9;padding:2px 6px;border-radius:4px}</style></head><body><h1>InkClash: Nonogram Duel — Privacy Policy</h1><p><strong>Operator:</strong> Emperor Smart Solutions (<code>emperorsmartsolutions.com</code>)<br><strong>Contact:</strong> emperorsmartsolutions@gmail.com<br><strong>Effective:</strong> 2026</p><h2>1. Data We Collect</h2><ul><li>Account &amp; optional sign-in identifiers (guest device identifier, optional Google/Facebook/Snapchat account link) and chosen display name.</li><li>Gameplay data: puzzle saga progress, duel ELO/Brain Speed Index, virtual coin balance, character unlocks, and moderated chat reports.</li></ul><h2>2. Virtual Currencies Only</h2><p>InkClash uses virtual in-game coins and hints only. They have zero real-world monetary value and cannot be exchanged for cash.</p><h2>3. Account Deletion &amp; Data Rights</h2><p>You can permanently delete your account and personal data at any time inside the app (<strong>Profile &rarr; Delete Account &amp; Data</strong>) or via <a href="/account-deletion">/account-deletion</a>.</p></body></html>`);
  });

  app.get("/account-deletion", async (_req, reply) => {
    reply
      .header("Content-Type", "text/html; charset=utf-8")
      .header("Cache-Control", "public, max-age=3600")
      .send(`<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Account Deletion — InkClash: Nonogram Duel</title><style>body{font-family:system-ui,-apple-system,sans-serif;max-width:720px;margin:40px auto;padding:0 20px;line-height:1.6;color:#161b26;background:#f5efe2}h1{color:#1e40af}.box{background:#fff;border:1px solid #d5c8b0;border-radius:12px;padding:20px}</style></head><body><h1>InkClash: Nonogram Duel — Account &amp; Data Deletion</h1><div class="box"><p><strong>Instant In-App Deletion:</strong> Open InkClash &rarr; Profile &rarr; tap <em>Delete Account &amp; Data</em> twice to confirm. This immediately calls <code>DELETE /v1/auth/account</code>, revokes active sessions, unlinks social identities, and permanently erases your profile and local save.</p><p><strong>Email Deletion Request:</strong> Email <strong>emperorsmartsolutions@gmail.com</strong> with subject <code>Delete InkClash Account</code> and your in-game Display Name. Requests are completed within 7 days.</p></div></body></html>`);
  });

  app.get("/r/:code", async (req, reply) => {
    const rawCode = String((req.params as { code?: string }).code ?? "").toUpperCase().replace(/[^A-Z0-9-]/g, "").slice(0, 12);
    const safeCode = rawCode || "INK-ROOM";
    reply
      .header("Content-Type", "text/html; charset=utf-8")
      .send(`<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Join InkClash Room ${safeCode}</title><style>body{font-family:system-ui,-apple-system,sans-serif;max-width:520px;margin:48px auto;padding:0 20px;text-align:center;color:#161b26;background:#f5efe2}.btn{display:inline-block;margin-top:20px;padding:14px 28px;background:#1e40af;color:#fff;text-decoration:none;border-radius:12px;font-weight:700}</style></head><body><h1>InkClash Live Duel Invite</h1><p>Room Code: <strong>${safeCode}</strong></p><a class="btn" href="inkclash://room/${safeCode}">Open in InkClash App</a><p style="margin-top:24px;font-size:14px"><a href="https://play.google.com/store/apps/details?id=com.emperorsmartsolutions.nonogramduelstudio">Get InkClash on Google Play</a></p></body></html>`);
  });

  app.addHook("onClose", async () => {
    stopHeartbeat();
    await hub.drainAndClose();
    await store.close();
  });

  return { app, store, hub, env };
}
