import type { FastifyInstance } from "fastify";
import type { IInkClashStore } from "../../store/dataStore.js";
import type { AuthoritativeDuelHub } from "../duel/duelGateway.js";
import type { LiveOpsConfigService } from "./liveopsStore.js";

export function registerLiveOpsRoutes(
  app: FastifyInstance,
  store: IInkClashStore,
  hub: AuthoritativeDuelHub,
  liveOps: LiveOpsConfigService,
): void {
  app.get("/health", async (_req, reply) => {
    return reply.code(200).send({
      status: "ok",
      service: "inkclash-nonogram-aws-api",
      version: "3.0.0",
      storeBackend: store.backendType,
      duelCoordinator: hub.coordinatorMode,
      timestampUtc: new Date().toISOString(),
    });
  });

  app.get("/ready", async (_req, reply) => {
    const deps = await store.checkHealth();
    const statusCode = deps.store === "ok" ? 200 : 503;
    return reply.code(statusCode).send({
      status: deps.store === "ok" ? "ready" : "degraded",
      dependencies: { ...deps, duelCoordinator: hub.coordinatorMode },
      timestampUtc: new Date().toISOString(),
    });
  });

  app.get("/v1/liveops/bootstrap", async (_req, reply) => {
    const cfg = liveOps.getConfig();
    return reply.code(200).send({
      brandName: "InkClash",
      appTitle: "InkClash: Live Logic Duel",
      minBinaryVersion: cfg.minBinaryVersion,
      liveopsSeason: cfg.liveopsSeason,
      addressablesCatalogUrl: cfg.addressablesCatalogUrl,
      globalPlayersOnline: hub.getOnlineCount(),
      admobPolicy: cfg.admob,
      offlineCoinVault: cfg.offlineCoinVault,
      chatPolicy: cfg.chat,
      publishedChapters: cfg.publishedChapters,
      featureFlags: {
        zeroBannerActiveGameplay: true,
        meritOnlyCharacters: true,
        verifiedGhostFallbackAfterSec: 4,
        friendRoomCodesEnabled: true,
        socialProviders: ["google", "apple", "facebook", "snapchat"],
        customBrandPushSound: {
          ios: "brand_notify.caf",
          androidChannel: "emperor_duel_alerts",
          androidRaw: "brand_notify",
        },
      },
    });
  });
}
