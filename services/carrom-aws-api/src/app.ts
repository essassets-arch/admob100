import cors from "@fastify/cors";
import helmet from "@fastify/helmet";
import rateLimit from "@fastify/rate-limit";
import websocket from "@fastify/websocket";
import Fastify, { type FastifyInstance } from "fastify";
import { loadEnv, type AppEnv } from "./config/env.js";
import { registerAuthRoutes } from "./modules/auth/authRoutes.js";
import { TokenService } from "./modules/auth/tokenService.js";
import { AuthoritativeCarromHub, registerCarromWsRoutes } from "./modules/carrom/carromGateway.js";
import { registerLeaderboardRoutes } from "./modules/leaderboard/leaderboardRoutes.js";
import { registerLiveOpsRoutes } from "./modules/liveops/liveopsRoutes.js";
import { registerProgressionRoutes } from "./modules/progression/progressionRoutes.js";
import type { ICarromStore } from "./store/dataStore.js";
import { createCarromStore } from "./store/prismaStore.js";

export interface BuiltCarromServer {
  app: FastifyInstance;
  store: ICarromStore;
  hub: AuthoritativeCarromHub;
  env: AppEnv;
}

export async function buildCarromApp(
  envOverrides?: Partial<Record<string, string>>,
  customStore?: ICarromStore
): Promise<BuiltCarromServer> {
  const env = loadEnv(envOverrides);
  const store = customStore ?? createCarromStore(env.DATABASE_URL, env.REDIS_URL);
  const tokens = new TokenService(env);
  const hub = new AuthoritativeCarromHub(store, env.NODE_ENV === "test");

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

  app.addHook("preClose", async () => {
    await hub.drainAndClose();
  });

  await app.register(websocket, {
    options: { maxPayload: 16 * 1024 },
  });

  // Accept empty JSON bodies from Unity/mobile DELETE & POST requests cleanly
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

  // Centralized error handler — zero stack traces leaked in production
  app.setErrorHandler((err: unknown, req, reply) => {
    const statusCode =
      typeof err === "object" &&
      err !== null &&
      "statusCode" in err &&
      typeof (err as { statusCode: unknown }).statusCode === "number"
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

  registerLiveOpsRoutes(app, env, store, hub);
  registerAuthRoutes(app, store, tokens);
  registerProgressionRoutes(app, store, tokens);
  registerLeaderboardRoutes(app, store);
  registerCarromWsRoutes(app, store, tokens, hub);

  app.addHook("onClose", async () => {
    await hub.drainAndClose();
    await store.close();
  });

  return { app, store, hub, env };
}
