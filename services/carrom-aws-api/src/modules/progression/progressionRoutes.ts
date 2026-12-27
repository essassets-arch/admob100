import crypto from "node:crypto";
import type { FastifyInstance } from "fastify";
import { z } from "zod";
import type { AppEnv } from "../../config/env.js";
import { TRICK_SHOT_CATALOG, getTrickShotById } from "../../engine/trickShotCatalog.js";
import { CLUB_STAKES } from "../../lib/clubStakes.js";
import { COSMETICS_CATALOG } from "../../lib/cosmeticsCatalog.js";
import { submitSocialReportToCore, syncOfflineXpToCore } from "../../lib/platformCoreSync.js";
import { LUCKY_WHEEL_SEGMENTS, type ICarromStore } from "../../store/dataStore.js";
import type { AdminLiveBroker } from "../admin/adminLiveBroker.js";
import type { CarromAdminStore } from "../admin/adminStore.js";
import { requireActivePlayer } from "../auth/authRoutes.js";
import type { TokenService } from "../auth/tokenService.js";
import type { AuthoritativeCarromHub } from "../carrom/carromGateway.js";
import { AdMobSsvVerifier } from "./admobSsvService.js";

const CosmeticIdSchema = z
  .object({
    cosmeticId: z.string().trim().min(3).max(64),
  })
  .strict();

const DailyClaimSchema = z
  .object({
    doubled: z.boolean().default(false),
  })
  .strict();

const ChestClaimSchema = z
  .object({
    chestId: z.string().trim().min(3).max(64),
    instantViaRewardedAd: z.boolean().default(false),
    idempotencyKey: z.string().trim().min(4).max(128).optional(),
  })
  .strict();

const SagaCompleteSchema = z
  .object({
    levelId: z.number().int().min(1).max(20),
    stars: z.number().int().min(1).max(3),
    shotsUsed: z.number().int().min(1).max(20),
  })
  .strict();

const SpinSchema = z
  .object({
    usedRewardedAd: z.boolean().default(false),
  })
  .strict();

const BucketClaimSchema = z
  .object({
    doubled: z.boolean().default(false),
  })
  .strict();

const MissionClaimSchema = z
  .object({
    missionId: z.string().trim().min(2).max(48),
  })
  .strict();

const MatchDoubleParamsSchema = z.object({
  matchId: z.string().trim().min(8).max(96),
});

const RewardedBonusSchema = z
  .object({
    bonusType: z.enum(["coin_rescue", "chest_boost", "match_consolation"]),
    idempotencyKey: z.string().trim().min(6).max(80),
  })
  .strict();

const SocialReportSchema = z
  .object({
    reportedUserId: z.string().trim().min(2).max(128),
    reason: z.string().trim().min(2).max(120),
    roomId: z.string().trim().max(64).optional(),
    transcript: z
      .array(
        z.object({
          senderId: z.string().trim().max(128),
          senderName: z.string().trim().max(64),
          body: z.string().trim().max(240),
          atUtc: z.string().trim().max(48).optional(),
        })
      )
      .max(20)
      .default([]),
  })
  .strict();

const OfflineSyncXpSchema = z
  .object({
    subMode: z.enum(["pass_and_play", "vs_bot"]).default("vs_bot"),
    matchesCompleted: z.number().int().min(1).max(20).default(1),
  })
  .strict();

const PushRegisterSchema = z
  .object({
    token: z.string().trim().min(16).max(512),
    platform: z.enum(["android", "ios", "ANDROID", "IOS"]).default("android"),
    countryCode: z.string().trim().min(2).max(2).optional(),
    appVersion: z.string().trim().max(32).optional(),
  })
  .strict();

export function registerProgressionRoutes(
  app: FastifyInstance,
  store: ICarromStore,
  tokens: TokenService,
  env: AppEnv,
  hub?: AuthoritativeCarromHub,
  customSsvVerifier?: AdMobSsvVerifier,
  adminStore?: CarromAdminStore,
  liveBroker?: AdminLiveBroker
) {
  const ssvVerifier = customSsvVerifier ?? new AdMobSsvVerifier();

  const enforceRewardedGate = async (
    userId: string,
    rewardType: string,
    dailyCap: number
  ): Promise<boolean> => {
    const check = await store.consumeAdMobRewardOrCap(
      userId,
      rewardType,
      env.ADMOB_SSV_ENFORCE,
      dailyCap
    );
    if (!check.ok) {
      throw Object.assign(new Error(check.message), {
        statusCode: check.code === "REWARDED_DAILY_CAP" ? 429 : 403,
        code: check.code,
      });
    }
    return check.verifiedViaSsv;
  };

  // Official Google AdMob Rewarded Server-Side Verification (SSV) webhook
  app.get("/v1/admob/ssv-callback", async (req, reply) => {
    const rawUrl = req.raw.url ?? "";
    const verification = await ssvVerifier.verifyCallbackUrl(rawUrl);
    if (!verification.ok) {
      return reply.code(403).send({
        statusCode: 403,
        code: verification.reason,
        message: "AdMob SSV signature verification failed.",
        requestId: req.id,
      });
    }
    if (verification.data.isVerificationProbe) {
      return reply.code(200).send({
        ok: true,
        recorded: false,
        verificationProbe: true,
        transactionId: verification.data.transactionId,
      });
    }
    const recorded = await store.recordAdMobSsvGrant({
      transactionId: verification.data.transactionId,
      userId: verification.data.userId,
      adUnit: verification.data.adUnit,
      rewardType: verification.data.rewardType,
      rewardAmount: verification.data.rewardAmount,
    });
    if (recorded) {
      liveBroker?.publish("player", { action: "ADMOB_SSV_GRANT", userId: verification.data.userId });
      liveBroker?.publish("config", { section: "ads_ssv" });
    }
    return reply.code(200).send({
      ok: true,
      recorded,
      transactionId: verification.data.transactionId,
    });
  });

  // Real-time club stakes catalog + live player counts from authoritative room hub
  app.get("/v1/clubs/live-counts", async (_req, reply) => {
    const liveCounts = hub ? hub.getClubLiveCounts() : {};
    const cfg = adminStore ? await adminStore.getConfig() : null;
    const clubsSource = cfg ? cfg.clubs.filter((c) => c.enabled) : CLUB_STAKES;
    reply.header("Cache-Control", "public, max-age=5");
    return reply.send({
      clubs: clubsSource.map((club) => ({
        ...club,
        activePlayers: liveCounts[club.id]?.players ?? 0,
        activeTables: liveCounts[club.id]?.tables ?? 0,
      })),
    });
  });

  app.get("/v1/catalog/cosmetics", async (_req, reply) => {
    const cfg = adminStore ? await adminStore.getConfig() : null;
    const items = COSMETICS_CATALOG.map((item) => {
      const ov = cfg?.armoryOverrides[item.id];
      return ov
        ? {
            ...item,
            coinCost: ov.coinCost,
            requiredLevel: ov.requiredLevel,
            rarity: ov.rarity,
            allow24hTrial: ov.allow24hTrial,
            featured: ov.featured,
            enabled: ov.enabled,
          }
        : item;
    }).filter((item) => !("enabled" in item) || item.enabled !== false);
    return reply.send({
      version: "1.0.5",
      zeroPayToWinGuarantee: true,
      items,
    });
  });

  app.get("/v1/saga/catalog", async (_req, reply) => {
    const cfg = adminStore ? await adminStore.getConfig() : null;
    const levels = TRICK_SHOT_CATALOG.map((t) => {
      const ov = cfg?.trickShotOverrides[String(t.id)];
      return {
        id: t.id,
        chapter: t.chapter,
        title: t.title,
        parShots: ov?.parShots ?? t.parShots,
        maxShots: ov?.maxShots ?? t.maxShots,
        coinReward: ov?.coinReward ?? t.coinReward,
        enabled: ov?.enabled ?? true,
        requireQueenCover: t.requireQueenCover,
        pieceCount: t.pieces.length,
      };
    }).filter((l) => l.enabled);
    return reply.send({
      totalLevels: levels.length,
      levels,
    });
  });

  app.post("/v1/armory/unlock", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = CosmeticIdSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid cosmeticId.",
        requestId: req.id,
      });
    }
    const updated = await store.unlockCosmetic(player.userId, parsed.data.cosmeticId);
    return reply.send({ player: updated });
  });

  app.post("/v1/armory/equip", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = CosmeticIdSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid cosmeticId.",
        requestId: req.id,
      });
    }
    const updated = await store.equipCosmetic(player.userId, parsed.data.cosmeticId);
    return reply.send({ player: updated });
  });

  app.post("/v1/armory/trial", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = CosmeticIdSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid cosmeticId.",
        requestId: req.id,
      });
    }
    await enforceRewardedGate(player.userId, "armory_trial", 10);
    const updated = await store.activateCosmeticTrial(player.userId, parsed.data.cosmeticId);
    return reply.send({ player: updated, trialHours: 24 });
  });

  app.post("/v1/daily/claim", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = DailyClaimSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid daily claim payload.",
        requestId: req.id,
      });
    }
    if (parsed.data.doubled) {
      await enforceRewardedGate(player.userId, "daily_2x", 2);
    }
    const res = await store.claimDailyReward(player.userId, parsed.data.doubled);
    return reply.send({
      coinsAwarded: res.coinsAwarded,
      freezesAwarded: res.freezesAwarded,
      streakDay: res.streakDay,
      freezeShieldUsed: res.freezeShieldUsed,
      player: res.snapshot,
    });
  });

  app.post("/v1/chests/claim", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = ChestClaimSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid chest claim.",
        requestId: req.id,
      });
    }
    if (parsed.data.instantViaRewardedAd) {
      await enforceRewardedGate(player.userId, "chest_instant", 8);
    }
    const res = await store.claimChest(
      player.userId,
      parsed.data.chestId,
      parsed.data.instantViaRewardedAd,
      parsed.data.idempotencyKey
    );
    return reply.send({
      coinsAwarded: res.coinsAwarded,
      xpAwarded: res.xpAwarded,
      rarity: res.rarity,
      player: res.snapshot,
    });
  });

  // Server-authoritative Daily Lucky Wheel (CSPRNG weighted + daily UTC caps)
  app.post("/v1/hooks/spin", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = SpinSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid spin request.",
        requestId: req.id,
      });
    }
    if (parsed.data.usedRewardedAd) {
      await enforceRewardedGate(player.userId, "lucky_spin", 4);
    }
    const res = await store.spinLuckyWheel(player.userId, parsed.data.usedRewardedAd);
    return reply.send({
      segments: LUCKY_WHEEL_SEGMENTS,
      segmentIndex: res.segmentIndex,
      segmentLabel: res.segmentLabel,
      coinsAwarded: res.coinsAwarded,
      keysAwarded: res.keysAwarded,
      usedRewardedAd: res.usedRewardedAd,
      freeSpinsRemaining: res.freeSpinsRemaining,
      rewardedSpinsRemaining: res.rewardedSpinsRemaining,
      player: res.snapshot,
    });
  });

  // Server-clock Timed Coin Bucket
  app.get("/v1/hooks/bucket", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    return reply.send({
      coinBucket: player.coinBucket,
      coins: player.coins,
    });
  });

  app.post("/v1/hooks/bucket/claim", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = BucketClaimSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid coin bucket claim.",
        requestId: req.id,
      });
    }
    if (parsed.data.doubled) {
      await enforceRewardedGate(player.userId, "coin_bucket_2x", 6);
    }
    const res = await store.claimCoinBucket(player.userId, parsed.data.doubled);
    return reply.send({
      coinsAwarded: res.coinsAwarded,
      doubled: res.doubled,
      player: res.snapshot,
    });
  });

  // Server-tracked 10-Key Golden Royal Vault
  app.post("/v1/hooks/vault/open", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const res = await store.openGoldenKeyVault(player.userId);
    return reply.send({
      coinsAwarded: res.coinsAwarded,
      xpAwarded: res.xpAwarded,
      player: res.snapshot,
    });
  });

  // Server-tracked Daily Missions (3 objectives/day UTC)
  app.get("/v1/missions/daily", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    return reply.send({
      missions: player.dailyMissions,
      goldenKeys: player.goldenKeys,
    });
  });

  app.post("/v1/missions/claim", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = MissionClaimSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid missionId.",
        requestId: req.id,
      });
    }
    const res = await store.claimDailyMission(player.userId, parsed.data.missionId);
    return reply.send({
      missionId: res.missionId,
      coinsAwarded: res.coinsAwarded,
      player: res.snapshot,
    });
  });

  // Server-authoritative 2X post-match rewarded ad bonus (once per won match, capped at +1,000 coins)
  app.post("/v1/matches/:matchId/double", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = MatchDoubleParamsSchema.safeParse(req.params);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid matchId.",
        requestId: req.id,
      });
    }
    await enforceRewardedGate(player.userId, "match_2x", 10);
    const res = await store.doubleMatchReward(player.userId, parsed.data.matchId);
    return reply.send({
      coinsAwarded: res.coinsAwarded,
      player: res.snapshot,
    });
  });

  // Server-authoritative opt-in rewarded ad bonuses (coin_rescue +300, chest_boost +250 & +1 key, match_consolation +150)
  app.post("/v1/hooks/rewarded-bonus", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = RewardedBonusSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid rewarded bonus payload.",
        requestId: req.id,
      });
    }
    const res = await store.claimRewardedBonus(
      player.userId,
      parsed.data.bonusType,
      parsed.data.idempotencyKey,
      env.ADMOB_SSV_ENFORCE
    );
    return reply.send({
      bonusType: res.bonusType,
      coinsAwarded: res.coinsAwarded,
      keysAwarded: res.keysAwarded,
      dailyRemaining: res.dailyRemaining,
      replay: res.replay,
      verifiedViaSsv: res.verifiedViaSsv,
      player: res.snapshot,
    });
  });

  // Authenticated abuse report proxy -> Platform Core internal API (resolves JWT mismatch!)
  app.post("/v1/social/report", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = SocialReportSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid report payload.",
        requestId: req.id,
      });
    }
    if (adminStore) {
      const cfg = await adminStore.getConfig();
      const reportedPlayer = await store.getPlayer(parsed.data.reportedUserId).catch(() => null);
      cfg.moderation.chatReports.unshift({
        id: crypto.randomUUID(),
        reporterUserId: player.userId,
        reportedUserId: parsed.data.reportedUserId,
        reportedDisplayName: reportedPlayer?.displayName,
        reason: parsed.data.reason,
        roomId: parsed.data.roomId,
        transcript: parsed.data.transcript,
        status: "OPEN",
        createdAt: new Date().toISOString(),
      });
      if (cfg.moderation.chatReports.length > 500) cfg.moderation.chatReports.length = 500;
      await adminStore.saveConfig(cfg);
      void liveBroker?.publishAttentionAndMaintenanceSnapshot();
    }
    const accepted = await submitSocialReportToCore(env, {
      gameId: "carrom_clash_021",
      reporterUserId: player.userId,
      reportedUserId: parsed.data.reportedUserId,
      reason: parsed.data.reason,
      transcript: parsed.data.transcript,
    });
    return reply.code(202).send({ ok: true, forwardedToModeration: accepted });
  });

  // Authenticated Offline Practice XP sync proxy -> Platform Core internal API (practice XP only, 0 online coins)
  app.post("/v1/offline/sync-xp", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = OfflineSyncXpSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid offline sync payload.",
        requestId: req.id,
      });
    }
    const synced = await syncOfflineXpToCore(env, {
      gameId: "carrom_clash_021",
      userId: player.userId,
      subMode: parsed.data.subMode,
      matchesCompleted: parsed.data.matchesCompleted,
    });
    return reply.send({ ok: true, synced, onlineCoinsAwarded: 0 });
  });

  app.post("/v1/saga/complete", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = SagaCompleteSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid saga completion.",
        requestId: req.id,
      });
    }
    const levelDef = getTrickShotById(parsed.data.levelId);
    if (!levelDef) {
      return reply.code(404).send({
        statusCode: 404,
        code: "LEVEL_NOT_FOUND",
        message: "Trick-Shot level not found.",
        requestId: req.id,
      });
    }
    const adminCfg = adminStore ? await adminStore.getConfig() : null;
    const ov = adminCfg?.trickShotOverrides[String(levelDef.id)];
    if (ov && !ov.enabled) {
      return reply.code(403).send({
        statusCode: 403,
        code: "LEVEL_DISABLED",
        message: "This Trick-Shot level is temporarily disabled.",
        requestId: req.id,
      });
    }
    const effectivePar = ov?.parShots ?? levelDef.parShots;
    const baseReward = ov?.coinReward ?? levelDef.coinReward;
    const eventMult = Math.max(1, Math.min(5, Number(adminCfg?.appControl.eventCoinMultiplier ?? 1) || 1));
    const effectiveReward = Math.round(baseReward * eventMult);
    // Validate stars cannot exceed actual par rules
    const maxAllowedStars =
      parsed.data.shotsUsed <= effectivePar
        ? 3
        : parsed.data.shotsUsed <= effectivePar + 1
          ? 2
          : 1;
    const clampedStars = Math.min(parsed.data.stars, maxAllowedStars);

    const res = await store.recordTrickShotCompletion(
      player.userId,
      levelDef.id,
      clampedStars,
      parsed.data.shotsUsed,
      effectiveReward
    );
    return reply.send({
      coinsAwarded: res.coinsAwarded,
      starsAwarded: clampedStars,
      player: res.snapshot,
    });
  });

  // Register player device push token so Push & System campaigns can deliver to Android/iOS phones
  app.post("/v1/push/register", async (req, reply) => {
    const player = await requireActivePlayer(req, store, tokens);
    const parsed = PushRegisterSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: parsed.error.issues[0]?.message ?? "Invalid push registration payload.",
        requestId: req.id,
      });
    }
    if (!adminStore) {
      return reply.code(200).send({ registered: false, totalDevices: 0 });
    }
    const cfg = await adminStore.getConfig();
    const normPlatform: "ANDROID" | "IOS" =
      parsed.data.platform.toUpperCase() === "IOS" ? "IOS" : "ANDROID";
    const normCountry = (parsed.data.countryCode || player.countryCode || "IN").toUpperCase().slice(0, 2);
    const nowIso = new Date().toISOString();
    const existingIdx = cfg.pushDevices.findIndex((d) => d.token === parsed.data.token);
    const record = {
      token: parsed.data.token,
      userId: player.userId,
      platform: normPlatform,
      countryCode: normCountry,
      appVersion: parsed.data.appVersion || "unknown",
      updatedAt: nowIso,
    };
    if (existingIdx >= 0) {
      cfg.pushDevices[existingIdx] = record;
    } else {
      cfg.pushDevices.unshift(record);
      if (cfg.pushDevices.length > 10_000) cfg.pushDevices.length = 10_000;
    }
    await adminStore.saveConfig(cfg);
    liveBroker?.publish("push", {
      action: "PUSH_DEVICE_REGISTERED",
      totalDevices: cfg.pushDevices.length,
    });
    return reply.code(200).send({ registered: true, totalDevices: cfg.pushDevices.length });
  });
}
