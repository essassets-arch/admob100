import crypto from "node:crypto";
import type { FastifyInstance, FastifyReply, FastifyRequest } from "fastify";
import { z } from "zod";
import type { PlatformEnv } from "../../config/env.js";
import {
  adminCanAccessGame,
  extractTrustedClientIp,
  sha256Hex,
  type AdminRole,
  type AdminTokenClaims,
  type DistributedRateLimiter,
  type PlatformTokenService,
} from "../security/securityFortress.js";

export const ANALYTICS_EVENT_TYPES = [
  "APP_INSTALL",
  "SESSION_START",
  "MATCH_START",
  "MATCH_END",
  "AD_IMPRESSION",
  "AD_REWARDED_COMPLETE",
  "SOCIAL_LOGIN",
  "SOCIAL_AUTH_SUCCESS",
  "CHAT_INTERACTION",
  "AUDIO_MEME_PLAY",
  "POWDER_USED",
  "POWER_SHOT_USED",
  "PRO_SIGHT_USED",
] as const;

export type AnalyticsEventType = (typeof ANALYTICS_EVENT_TYPES)[number];

export interface StoredAnalyticsEvent {
  id: string;
  gameId: string;
  eventType: AnalyticsEventType;
  userId?: string;
  deviceHash?: string;
  platform: "android" | "ios" | "webgl" | "server";
  countryCode: string;
  metadata: Record<string, string | number | boolean>;
  createdAtMs: number;
}

const SingleEventSchema = z
  .object({
    gameId: z.string().trim().min(2).max(64),
    eventType: z.enum(ANALYTICS_EVENT_TYPES),
    userId: z.string().trim().max(64).optional(),
    deviceKey: z.string().trim().max(128).optional(),
    platform: z.enum(["android", "ios", "webgl", "server"]).default("android"),
    countryCode: z.string().trim().length(2).default("IN"),
    metadata: z.record(z.union([z.string().max(120), z.number(), z.boolean()])).optional().default({}),
  })
  .strict();

const TelemetryBatchSchema = z
  .object({
    events: z.array(SingleEventSchema).min(1).max(25),
  })
  .strict();

const TimeSeriesQuerySchema = z.object({
  gameId: z.string().trim().max(64).optional(),
  range: z.enum(["24h", "7d", "30d"]).default("24h"),
});

const InteractionsQuerySchema = z.object({
  gameId: z.string().trim().max(64).optional(),
  eventType: z.string().trim().max(40).optional(),
  page: z.coerce.number().int().min(1).max(200).default(1),
  limit: z.coerce.number().int().min(1).max(50).default(20),
});

const MAX_BUFFER_EVENTS = 15_000;

async function requireAnalyticsAdmin(
  req: FastifyRequest,
  reply: FastifyReply,
  tokens: PlatformTokenService,
  allowedRoles: AdminRole[],
  targetGameId?: string,
): Promise<AdminTokenClaims | null> {
  const auth = req.headers.authorization;
  if (!auth?.startsWith("Bearer ")) {
    reply.code(401).send({ statusCode: 401, code: "ADMIN_UNAUTHORIZED", message: "Admin Bearer token required." });
    return null;
  }
  try {
    const claims = await tokens.verifyAdminAccessToken(auth.slice(7).trim());
    if (!allowedRoles.includes(claims.role)) {
      reply.code(403).send({ statusCode: 403, code: "ADMIN_ROLE_FORBIDDEN" });
      return null;
    }
    if (targetGameId && !adminCanAccessGame(claims, targetGameId)) {
      reply.code(403).send({ statusCode: 403, code: "ADMIN_GAME_SCOPE_FORBIDDEN" });
      return null;
    }
    return claims;
  } catch {
    reply.code(401).send({ statusCode: 401, code: "ADMIN_TOKEN_INVALID" });
    return null;
  }
}

export function registerAnalyticsRoutes(
  app: FastifyInstance,
  env: PlatformEnv,
  tokens: PlatformTokenService,
  limiter: DistributedRateLimiter,
) {
  const events: StoredAnalyticsEvent[] = [];
  const seenInstallKeys = new Set<string>();

  function pushEvent(ev: StoredAnalyticsEvent) {
    if (ev.eventType === "APP_INSTALL" && ev.deviceHash) {
      const dedupeKey = `${ev.gameId}:${ev.deviceHash}`;
      if (seenInstallKeys.has(dedupeKey)) return;
      seenInstallKeys.add(dedupeKey);
    }
    events.push(ev);
    if (events.length > MAX_BUFFER_EVENTS) {
      events.splice(0, events.length - MAX_BUFFER_EVENTS);
    }
  }

  // Public Google AdMob + Play Store compliance routes on api.emperorsmartsolutions.com too
  app.get("/app-ads.txt", async (_req, reply) => {
    reply
      .header("Content-Type", "text/plain; charset=utf-8")
      .header("Cache-Control", "public, max-age=3600")
      .send("google.com, pub-9242941777849545, DIRECT, f08c47fec0942fa0\ngoogle.com, pub-9661048212416719, DIRECT, f08c47fec0942fa0\n");
  });

  // Batched telemetry ingestion (rate-limited, bounded payload, device-hashed for privacy)
  app.post("/v1/telemetry/events", async (req, reply) => {
    const ip = extractTrustedClientIp(req, env.TRUST_PROXY_HOPS);
    const rate = await limiter.consume(`telemetry:${ip}`, 90, 60_000);
    if (!rate.allowed) {
      return reply.code(429).send({
        statusCode: 429,
        code: "RATE_LIMITED",
        message: "Telemetry rate limit exceeded.",
        retryAfterSec: rate.retryAfterSec,
      });
    }

    const parsed = TelemetryBatchSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid telemetry batch.",
      });
    }

    const now = Date.now();
    let accepted = 0;
    for (const item of parsed.data.events) {
      const normalizedType: AnalyticsEventType =
        item.eventType === "SOCIAL_AUTH_SUCCESS" ? "SOCIAL_LOGIN" : item.eventType;
      const deviceHash = item.deviceKey ? sha256Hex(item.deviceKey).slice(0, 24) : undefined;
      pushEvent({
        id: crypto.randomUUID(),
        gameId: item.gameId,
        eventType: normalizedType,
        userId: item.userId,
        deviceHash,
        platform: item.platform,
        countryCode: item.countryCode.toUpperCase(),
        metadata: item.metadata ?? {},
        createdAtMs: now,
      });
      accepted++;
    }

    reply.header("Cache-Control", "private, no-store");
    return reply.send({ ok: true, accepted, bufferedTotal: events.length });
  });

  // Server-aggregated Downloads, Traffic Over Time, Bot Split, AdMob Funnel & Social Providers
  app.get("/v1/admin/analytics/timeseries", async (req, reply) => {
    const parsed = TimeSeriesQuerySchema.safeParse(req.query);
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });
    }
    const { gameId, range } = parsed.data;
    const admin = await requireAnalyticsAdmin(
      req,
      reply,
      tokens,
      ["SUPER_ADMIN", "LIVE_OPS", "FINANCE", "RISK", "SUPPORT"],
      gameId || undefined,
    );
    if (!admin) return;

    const now = Date.now();
    const bucketCount = range === "24h" ? 24 : range === "7d" ? 7 : 30;
    const bucketMs = range === "24h" ? 60 * 60 * 1000 : 24 * 60 * 60 * 1000;
    const windowStart = now - bucketCount * bucketMs;

    const buckets = Array.from({ length: bucketCount }, (_, i) => {
      const ts = windowStart + (i + 1) * bucketMs;
      const d = new Date(ts);
      const label =
        range === "24h"
          ? `${String(d.getUTCHours()).padStart(2, "0")}:00`
          : `${d.getUTCMonth() + 1}/${d.getUTCDate()}`;
      return {
        bucketLabel: label,
        downloads: 0,
        trafficSessions: 0,
        matches: 0,
        humanMatches: 0,
        botFallbackMatches: 0,
        adImpressions: 0,
        rewardedCompletions: 0,
        interactions: 0,
      };
    });

    const summary = {
      totalDownloads: 0,
      activeSessions: 0,
      uniqueDevices: 0,
      totalMatches: 0,
      humanMatches: 0,
      botFallbackMatches: 0,
      adImpressions: 0,
      bannerImpressions: 0,
      interstitialImpressions: 0,
      rewardedCompletions: 0,
      powderUses: 0,
      powerShotUses: 0,
      proSightUses: 0,
      chatAndAudioInteractions: 0,
    };

    const socialProviders: Record<string, number> = {
      google: 0,
      snapchat: 0,
      facebook: 0,
      apple: 0,
      guest: 0,
    };
    const audioMemeCounts = new Map<string, number>();
    const uniqueDevices = new Set<string>();

    for (const ev of events) {
      if (gameId && ev.gameId !== gameId) continue;
      if (ev.createdAtMs < windowStart || ev.createdAtMs > now + 1000) continue;

      const idx = Math.min(bucketCount - 1, Math.max(0, Math.floor((ev.createdAtMs - windowStart) / bucketMs)));
      const b = buckets[idx];
      if (ev.deviceHash) uniqueDevices.add(ev.deviceHash);

      switch (ev.eventType) {
        case "APP_INSTALL":
          summary.totalDownloads++;
          b.downloads++;
          break;
        case "SESSION_START":
          summary.activeSessions++;
          b.trafficSessions++;
          break;
        case "MATCH_START": {
          summary.totalMatches++;
          b.matches++;
          const botSeats = Number(ev.metadata.botSeats ?? 0);
          if (botSeats > 0) {
            summary.botFallbackMatches++;
            b.botFallbackMatches++;
          } else {
            summary.humanMatches++;
            b.humanMatches++;
          }
          break;
        }
        case "AD_IMPRESSION": {
          summary.adImpressions++;
          b.adImpressions++;
          const format = String(ev.metadata.format ?? "").toLowerCase();
          if (format === "banner") summary.bannerImpressions++;
          else if (format === "interstitial") summary.interstitialImpressions++;
          break;
        }
        case "AD_REWARDED_COMPLETE":
          summary.adImpressions++;
          summary.rewardedCompletions++;
          b.adImpressions++;
          b.rewardedCompletions++;
          break;
        case "SOCIAL_LOGIN": {
          const prov = String(ev.metadata.provider ?? "guest").toLowerCase();
          socialProviders[prov] = (socialProviders[prov] ?? 0) + 1;
          b.interactions++;
          break;
        }
        case "CHAT_INTERACTION":
          summary.chatAndAudioInteractions++;
          b.interactions++;
          break;
        case "AUDIO_MEME_PLAY": {
          summary.chatAndAudioInteractions++;
          b.interactions++;
          const cid = String(ev.metadata.clipId ?? "unknown");
          audioMemeCounts.set(cid, (audioMemeCounts.get(cid) ?? 0) + 1);
          break;
        }
        case "POWDER_USED":
          summary.powderUses++;
          b.interactions++;
          break;
        case "POWER_SHOT_USED":
          summary.powerShotUses++;
          b.interactions++;
          break;
        case "PRO_SIGHT_USED":
          summary.proSightUses++;
          b.interactions++;
          break;
        case "MATCH_END":
          b.interactions++;
          break;
      }
    }

    summary.uniqueDevices = uniqueDevices.size;
    const topAudioMemes = [...audioMemeCounts.entries()]
      .sort((a, b) => b[1] - a[1])
      .slice(0, 8)
      .map(([clipId, count]) => ({ clipId, count }));

    reply.header("Cache-Control", "private, no-store");
    return reply.send({
      gameId: gameId || "ALL_100",
      range,
      generatedAt: new Date(now).toISOString(),
      summary,
      socialProviders,
      topAudioMemes,
      series: buckets,
    });
  });

  // Paginated Live Player Interaction Stream
  app.get("/v1/admin/analytics/interactions", async (req, reply) => {
    const parsed = InteractionsQuerySchema.safeParse(req.query);
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });
    }
    const { gameId, eventType, page, limit } = parsed.data;
    const admin = await requireAnalyticsAdmin(
      req,
      reply,
      tokens,
      ["SUPER_ADMIN", "LIVE_OPS", "FINANCE", "RISK", "SUPPORT"],
      gameId || undefined,
    );
    if (!admin) return;

    const filtered: StoredAnalyticsEvent[] = [];
    for (let i = events.length - 1; i >= 0; i--) {
      const ev = events[i];
      if (gameId && ev.gameId !== gameId) continue;
      if (eventType && ev.eventType !== eventType) continue;
      filtered.push(ev);
    }

    const total = filtered.length;
    const start = (page - 1) * limit;
    const items = filtered.slice(start, start + limit).map((e) => ({
      id: e.id,
      gameId: e.gameId,
      eventType: e.eventType,
      userId: e.userId ?? null,
      platform: e.platform,
      countryCode: e.countryCode,
      metadata: e.metadata,
      createdAt: new Date(e.createdAtMs).toISOString(),
    }));

    reply.header("Cache-Control", "private, no-store");
    return reply.send({
      page,
      limit,
      total,
      totalPages: Math.max(1, Math.ceil(total / limit)),
      items,
    });
  });
}
