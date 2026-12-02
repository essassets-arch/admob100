import cors from "@fastify/cors";
import helmet from "@fastify/helmet";
import Fastify, { type FastifyInstance } from "fastify";
import { loadPlatformEnv, type PlatformEnv } from "./config/env.js";
import { registerAdminRoutes } from "./modules/routes/adminRoutes.js";
import { registerAnalyticsRoutes } from "./modules/routes/analyticsRoutes.js";
import { registerHooksAndSocialRoutes } from "./modules/routes/hooksAndSocialRoutes.js";
import { registerMonetizationAndPushRoutes } from "./modules/routes/monetizationAndPushRoutes.js";
import { registerPublicAndAuthRoutes } from "./modules/routes/publicAndAuthRoutes.js";
import { DistributedRateLimiter, PlatformTokenService } from "./modules/security/securityFortress.js";
import type { PlatformCoreStore } from "./store/platformStore.js";
import { createPlatformCoreStore } from "./store/prismaPlatformStore.js";

export interface BuiltPlatformCore {
  app: FastifyInstance;
  env: PlatformEnv;
  store: PlatformCoreStore;
  tokens: PlatformTokenService;
  limiter: DistributedRateLimiter;
}

export async function buildPlatformCoreApp(
  envOverrides?: Partial<Record<string, string>>,
  customStore?: PlatformCoreStore,
): Promise<BuiltPlatformCore> {
  const env = loadPlatformEnv(envOverrides);
  const store = customStore ?? createPlatformCoreStore(env);
  await store.initializeFromDb();
  const tokens = new PlatformTokenService(env);
  const limiter = new DistributedRateLimiter(env.REDIS_URL);

  const app = Fastify({
    logger:
      env.NODE_ENV === "test"
        ? false
        : {
            level: "info",
            redact: {
              paths: ["req.headers.authorization", "req.headers.cookie", "req.body.password", "res.body.accessToken"],
              censor: "[REDACTED]",
            },
          },
    trustProxy: env.TRUST_PROXY_HOPS > 0,
    bodyLimit: 512 * 1024,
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
    reply.code(statusCode).send({ statusCode, code: statusCode >= 500 ? "INTERNAL_ERROR" : "REQUEST_ERROR", message, requestId: req.id });
  });

  registerPublicAndAuthRoutes(app, env, store, tokens, limiter);
  registerHooksAndSocialRoutes(app, store, tokens, limiter);
  registerAdminRoutes(app, env, store, tokens, limiter);
  registerAnalyticsRoutes(app, env, tokens, limiter);
  registerMonetizationAndPushRoutes(app, env, store, tokens, limiter);

  app.addHook("onClose", async () => {
    await limiter.close();
    await store.close();
  });

  return { app, env, store, tokens, limiter };
}
