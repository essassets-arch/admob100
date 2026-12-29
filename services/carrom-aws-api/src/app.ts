import cors from "@fastify/cors";
import helmet from "@fastify/helmet";
import rateLimit from "@fastify/rate-limit";
import websocket from "@fastify/websocket";
import Fastify, { type FastifyInstance } from "fastify";
import { loadEnv, type AppEnv } from "./config/env.js";
import { fetchRemoteConfigFromCore, startPlatformHeartbeatLoop } from "./lib/platformCoreSync.js";
import { registerAuthRoutes } from "./modules/auth/authRoutes.js";
import { TokenService } from "./modules/auth/tokenService.js";
import { AuthoritativeCarromHub, registerCarromWsRoutes } from "./modules/carrom/carromGateway.js";
import { registerLeaderboardRoutes } from "./modules/leaderboard/leaderboardRoutes.js";
import { registerLiveOpsRoutes } from "./modules/liveops/liveopsRoutes.js";
import { registerCarromAdminRoutes } from "./modules/admin/adminRoutes.js";
import { AdminLiveBroker } from "./modules/admin/adminLiveBroker.js";
import { createCarromAdminStore } from "./modules/admin/adminStore.js";
import { CARROM_APP_ADS_TXT } from "./modules/appAdsTxt.js";
import type { AdMobSsvVerifier } from "./modules/progression/admobSsvService.js";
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
  customStore?: ICarromStore,
  customSsvVerifier?: AdMobSsvVerifier
): Promise<BuiltCarromServer> {
  const env = loadEnv(envOverrides);
  const store = customStore ?? createCarromStore(env.DATABASE_URL, env.REDIS_URL);
  const tokens = new TokenService(env);
  const hub = new AuthoritativeCarromHub(store, env.NODE_ENV === "test", env);
  const adminStore = createCarromAdminStore(store, env);
  hub.setAdminStore(adminStore);
  const liveBroker = new AdminLiveBroker(adminStore, hub);
  adminStore.setAuditListener((action, entityType, entityId) => {
    liveBroker.handleAuditEvent(action, entityType, entityId);
  });
  hub.setLiveEventSink((ev) => {
    if (ev.kind === "match") {
      liveBroker.publish("match", { matchId: ev.matchId ?? null });
    } else {
      liveBroker.scheduleTelemetryBroadcast();
    }
  });
  const stopHeartbeat = startPlatformHeartbeatLoop(env, "carrom_clash_021", () => hub.getTelemetryBreakdown());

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
                "req.query.token",
                "req.query.code",
                "req.body.idToken",
                "req.body.refreshToken",
                "req.body.pollSecret",
                "req.body.password",
                "req.body.newPassword",
                "res.body.accessToken",
                "res.body.refreshToken",
                "res.body.pollSecret",
              ],
              censor: "[REDACTED]",
            },
          },
    trustProxy: (_address: string, hop: number) => hop === 1,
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

  const redisForRateLimit = store.getRedisClient?.() ?? undefined;
  await app.register(rateLimit, {
    max: env.NODE_ENV === "test" ? 1000 : 120,
    timeWindow: "1 minute",
    ...(redisForRateLimit ? { redis: redisForRateLimit } : {}),
  });

  app.addHook("preClose", async () => {
    stopHeartbeat();
    await hub.drainAndClose();
  });

  await app.register(websocket, {
    options: { maxPayload: 16 * 1024 },
  });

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

    const customCode =
      typeof err === "object" &&
      err !== null &&
      "code" in err &&
      typeof (err as { code: unknown }).code === "string"
        ? (err as { code: string }).code
        : undefined;

    req.log?.error({ err, requestId: req.id }, "Unhandled error");
    reply.code(statusCode).send({
      statusCode,
      code: customCode ?? (statusCode >= 500 ? "INTERNAL_ERROR" : "REQUEST_ERROR"),
      message,
      requestId: req.id,
    });
  });

  app.get("/v1/config/version", async (_req, reply) => {
    const [coreCfg, adminCfg] = await Promise.all([
      fetchRemoteConfigFromCore(env, "carrom_clash_021"),
      adminStore.getConfig(),
    ]);
    const minSupportedVersionCode = Math.max(
      1,
      Number(
        adminCfg.appControl.minAndroidVersionCode ??
          coreCfg?.minSupportedVersionCode ??
          process.env.CARROM_MIN_VERSION_CODE ??
          "5"
      ) || 5
    );
    const minSupportedIosBuildNumber = Math.max(
      1,
      Number(adminCfg.appControl.minIosBuildNumber ?? process.env.CARROM_MIN_IOS_BUILD_NUMBER ?? "1") || 1
    );
    const latestVersionName =
      adminCfg.appControl.latestVersionName ||
      coreCfg?.latestVersionName ||
      process.env.CARROM_LATEST_VERSION_NAME ||
      "1.0.41";
    const playStoreUrl =
      adminCfg.appControl.playStoreUrl ||
      coreCfg?.playStoreUrl ||
      process.env.CARROM_PLAY_STORE_URL ||
      "https://play.google.com/store/apps/details?id=com.emperorsmartsolutions.carromclash";
    const appStoreUrl =
      adminCfg.appControl.appStoreUrl ||
      process.env.CARROM_APP_STORE_URL ||
      "https://apps.apple.com/app/id6843290784";
    const maintenanceMessage =
      adminCfg.appControl.maintenanceMessage ||
      "Carrom Clash servers are undergoing quick maintenance. Back in a few minutes.";
    const message =
      (adminCfg.appControl.maintenanceMode ? maintenanceMessage : "") ||
      coreCfg?.message ||
      process.env.CARROM_FORCE_UPDATE_MSG ||
      "A mandatory Carrom Clash update is live with critical online fixes. Please update to continue.";
    return reply
      .header("Cache-Control", "no-store")
      .code(200)
      .send({
        minSupportedVersionCode,
        minSupportedIosBuildNumber,
        latestVersionName,
        playStoreUrl,
        appStoreUrl,
        forceUpdate: adminCfg.appControl.forceUpdate,
        maintenanceMode: adminCfg.appControl.maintenanceMode,
        maintenanceMessage,
        lobbyAnnouncementBanner: adminCfg.appControl.lobbyAnnouncementBanner,
        eventCoinMultiplier: adminCfg.appControl.eventCoinMultiplier,
        message,
        bannerInGameplayEnabled: adminCfg.ads.bannerTopInGameplayEnabled,
        interstitialCooldownSec: adminCfg.ads.interstitialCooldownSec,
        masterAndroidEnabled: adminCfg.ads.masterAndroidEnabled,
        masterIosEnabled: adminCfg.ads.masterIosEnabled,
        adFreeFirstNGames: adminCfg.ads.adFreeFirstNGames,
        bannerRefreshSec: adminCfg.ads.bannerRefreshSec,
        appOpenCooldownHours: adminCfg.ads.appOpenCooldownHours,
        maxAdsPerSession: adminCfg.ads.maxAdsPerSession,
        metaMediationEnabled: adminCfg.ads.metaMediation.enabled,
        globalAudioKillSwitch: adminCfg.moderation.globalVoiceMute,
      });
  });

  app.get("/v1/ads/config", async (_req, reply) => {
    const adminCfg = await adminStore.getConfig();
    return reply
      .header("Cache-Control", "public, max-age=15")
      .code(200)
      .send({
        ads: adminCfg.ads,
        updatedAt: adminCfg.updatedAt,
      });
  });

  registerLiveOpsRoutes(app, env, store, hub, adminStore);
  registerAuthRoutes(app, store, tokens, env, hub, adminStore, liveBroker);
  registerProgressionRoutes(app, store, tokens, env, hub, customSsvVerifier, adminStore, liveBroker);
  registerLeaderboardRoutes(app, store);
  registerCarromWsRoutes(app, env, store, tokens, hub);
  registerCarromAdminRoutes(app, env, store, adminStore, hub, liveBroker);

  // Google AdMob & Unity Ads mandatory public compliance endpoints
  app.get("/app-ads.txt", async (_req, reply) => {
    reply
      .header("Content-Type", "text/plain; charset=utf-8")
      .header("Cache-Control", "public, max-age=3600")
      .send(CARROM_APP_ADS_TXT);
  });

  app.get("/privacy", async (_req, reply) => {
    reply
      .header("Content-Type", "text/html; charset=utf-8")
      .header("Cache-Control", "public, max-age=3600")
      .send(`<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Carrom Clash Privacy Policy — Emperor Smart Solutions</title><style>body{font-family:system-ui,-apple-system,sans-serif;max-width:760px;margin:40px auto;padding:0 20px;line-height:1.6;color:#0f172a;background:#f8fafc}h1,h2{color:#0b1633}code{background:#e2e8f0;padding:2px 6px;border-radius:4px}</style></head><body><h1>Carrom Clash — Privacy Policy</h1><p><strong>Operator:</strong> Emperor Smart Solutions (<code>emperorsmartsolutions.com</code>)<br><strong>Contact:</strong> emperorsmartsolutions@gmail.com<br><strong>Effective:</strong> 2026</p><h2>1. Data We Collect</h2><ul><li>Account &amp; optional OAuth sign-in identifiers (Google, Snapchat Login Kit / Bitmoji avatar URL, Facebook, Apple) and chosen display name.</li><li>Gameplay telemetry: match outcomes, trophies/ELO, virtual coin ledger, device hash for anti-cheat &amp; crash diagnostics.</li><li>Advertising identifiers managed by Google AdMob &amp; Google User Messaging Platform (UMP) consent choices.</li></ul><h2>2. No Real-Money Gambling</h2><p>Carrom Clash uses virtual in-game coins only. Coins hold zero real-world monetary value and cannot be withdrawn or exchanged for cash.</p><h2>3. Account Deletion &amp; Data Rights</h2><p>You may permanently erase your account and personal identifiers at any time inside the app (<strong>Settings &rarr; Delete Account</strong>) or at <a href="/account-deletion">/account-deletion</a>.</p></body></html>`);
  });

  app.get("/account-deletion", async (_req, reply) => {
    reply
      .header("Content-Type", "text/html; charset=utf-8")
      .header("Cache-Control", "public, max-age=3600")
      .send(`<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Account Deletion — Carrom Clash</title><style>body{font-family:system-ui,-apple-system,sans-serif;max-width:720px;margin:40px auto;padding:0 20px;line-height:1.6;color:#0f172a;background:#f8fafc}h1{color:#0b1633}.box{background:#fff;border:1px solid #cbd5e1;border-radius:12px;padding:20px}</style></head><body><h1>Carrom Clash — Account &amp; Data Deletion</h1><div class="box"><p><strong>Instant In-App Deletion:</strong> Open Carrom Clash &rarr; Settings &rarr; <em>Delete Account</em>. This immediately calls <code>DELETE /v1/auth/account</code>, revokes all active sessions, unlinks Google/Snapchat/Facebook identities, and permanently anonymizes your profile.</p><p><strong>Email Deletion Request:</strong> Email <strong>emperorsmartsolutions@gmail.com</strong> from your linked email address with subject <code>Delete Carrom Clash Account</code> and your in-game Display Name. Requests are completed within 7 days.</p></div></body></html>`);
  });

  app.addHook("onClose", async () => {
    stopHeartbeat();
    liveBroker.closeAll();
    await hub.drainAndClose();
    await store.close();
  });

  return { app, store, hub, env };
}
