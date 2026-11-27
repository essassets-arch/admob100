import type { FastifyInstance } from "fastify";
import type { AppEnv } from "../../config/env.js";
import type { ICarromStore } from "../../store/dataStore.js";
import type { AuthoritativeCarromHub } from "../carrom/carromGateway.js";

export function registerLiveOpsRoutes(
  app: FastifyInstance,
  env: AppEnv,
  store: ICarromStore,
  hub: AuthoritativeCarromHub
) {
  app.get("/health", async () => ({
    status: "ok",
    service: "carrom-clash-aws-api",
    version: "1.0.0",
    uptimeSec: Math.round(process.uptime()),
  }));

  app.get("/ready", async (_req, reply) => {
    const healthy = await store.isHealthy();
    if (!healthy) {
      return reply.code(503).send({ status: "degraded", storeHealthy: false });
    }
    return reply.send({
      status: "ready",
      storeHealthy: true,
      hub: hub.getStats(),
    });
  });

  app.get("/v1/liveops/config", async () => ({
    brandName: "Carrom Clash",
    environment: env.NODE_ENV,
    minBinaryVersion: env.MIN_BINARY_VERSION,
    liveopsSeason: env.LIVEOPS_SEASON,
    addressablesCatalogUrl: env.ADDRESSABLES_CDN_URL,
    featureFlags: {
      enableDiscPool: true,
      enableClassicQueen: true,
      enableFreestyle: true,
      enable2v2Teams: true,
      enablePrivateRooms: true,
      enableTrickShotSaga: true,
      zeroPayToWinEnforced: true,
      zeroGameplayBanners: true,
      botFallbackDelaySec: 5,
    },
  }));
}
