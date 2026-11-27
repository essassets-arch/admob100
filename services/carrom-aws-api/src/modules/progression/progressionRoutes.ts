import type { FastifyInstance } from "fastify";
import { z } from "zod";
import { TRICK_SHOT_CATALOG, getTrickShotById } from "../../engine/trickShotCatalog.js";
import { COSMETICS_CATALOG } from "../../lib/cosmeticsCatalog.js";
import type { ICarromStore } from "../../store/dataStore.js";
import { requireActivePlayer } from "../auth/authRoutes.js";
import type { TokenService } from "../auth/tokenService.js";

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

export function registerProgressionRoutes(
  app: FastifyInstance,
  store: ICarromStore,
  tokens: TokenService
) {
  app.get("/v1/catalog/cosmetics", async (_req, reply) => {
    return reply.send({
      version: "1.0.0",
      zeroPayToWinGuarantee: true,
      items: COSMETICS_CATALOG,
    });
  });

  app.get("/v1/saga/catalog", async (_req, reply) => {
    return reply.send({
      totalLevels: TRICK_SHOT_CATALOG.length,
      levels: TRICK_SHOT_CATALOG.map((t) => ({
        id: t.id,
        chapter: t.chapter,
        title: t.title,
        parShots: t.parShots,
        maxShots: t.maxShots,
        coinReward: t.coinReward,
        requireQueenCover: t.requireQueenCover,
        pieceCount: t.pieces.length,
      })),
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
    // Validate stars cannot exceed actual par rules
    const maxAllowedStars =
      parsed.data.shotsUsed <= levelDef.parShots
        ? 3
        : parsed.data.shotsUsed <= levelDef.parShots + 1
          ? 2
          : 1;
    const clampedStars = Math.min(parsed.data.stars, maxAllowedStars);

    const res = await store.recordTrickShotCompletion(
      player.userId,
      levelDef.id,
      clampedStars,
      parsed.data.shotsUsed,
      levelDef.coinReward
    );
    return reply.send({
      coinsAwarded: res.coinsAwarded,
      starsAwarded: clampedStars,
      player: res.snapshot,
    });
  });
}
