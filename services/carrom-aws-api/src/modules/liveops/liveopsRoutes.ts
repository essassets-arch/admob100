import type { FastifyInstance } from "fastify";
import type { AppEnv } from "../../config/env.js";
import type { ICarromStore } from "../../store/dataStore.js";
import type { CarromAdminStore } from "../admin/adminStore.js";
import type { AuthoritativeCarromHub } from "../carrom/carromGateway.js";

export function registerLiveOpsRoutes(
  app: FastifyInstance,
  env: AppEnv,
  store: ICarromStore,
  hub: AuthoritativeCarromHub,
  adminStore?: CarromAdminStore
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

  app.get("/v1/liveops/config", async () => {
    const cfg = adminStore ? await adminStore.getConfig() : null;
    return {
      brandName: "Carrom Clash",
      environment: env.NODE_ENV,
      minBinaryVersion: cfg?.appControl.latestVersionName ?? env.MIN_BINARY_VERSION,
      liveopsSeason: env.LIVEOPS_SEASON,
      addressablesCatalogUrl: env.ADDRESSABLES_CDN_URL,
      maintenanceMode: cfg?.appControl.maintenanceMode ?? false,
      maintenanceMessage: cfg?.appControl.maintenanceMessage ?? "",
      lobbyAnnouncementBanner: cfg?.appControl.lobbyAnnouncementBanner ?? "",
      eventCoinMultiplier: cfg?.appControl.eventCoinMultiplier ?? 1,
      playModes: cfg?.playModes ?? {
        online1v1: true,
        online2v2: true,
        onlinePrivateRoom: true,
        offlineVsBot: true,
        offlinePassAndPlay: true,
        trickShots: true,
      },
      featureFlags: {
        enableDiscPool: true,
        enableClassicQueen: true,
        enableFreestyle: true,
        enable2v2Teams: cfg?.playModes.online2v2 ?? true,
        enablePrivateRooms: cfg?.playModes.onlinePrivateRoom ?? true,
        enableOfflineVsBot: cfg?.playModes.offlineVsBot ?? true,
        enableOfflinePassAndPlay: cfg?.playModes.offlinePassAndPlay ?? true,
        enableTrickShotSaga: cfg?.playModes.trickShots ?? true,
        zeroPayToWinEnforced: true,
        zeroGameplayBanners: !(cfg?.ads.bannerTopInGameplayEnabled ?? false),
        botFallbackDelaySec: Math.round((cfg?.matchmaking.botFallbackDelayMs ?? 5000) / 1000),
      },
    };
  });
}
