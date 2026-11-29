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

  app.addHook("onClose", async () => {
    stopHeartbeat();
    await hub.drainAndClose();
    await store.close();
  });

  return { app, store, hub, env };
}
