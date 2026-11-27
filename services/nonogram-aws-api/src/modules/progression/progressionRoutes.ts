import type { FastifyInstance } from "fastify";
import { z } from "zod";
import { INK_MASTERS_CATALOG } from "../../lib/charactersCatalog.js";
import type { IInkClashStore } from "../../store/dataStore.js";
import { requireAuth } from "../auth/authRoutes.js";
import type { TokenService } from "../auth/tokenService.js";
import type { LiveOpsConfigService } from "../liveops/liveopsStore.js";

const DailyClaimSchema = z
  .object({
    doubledViaRewardedAd: z.boolean().default(false),
  })
  .strict();

const CharacterActionSchema = z
  .object({
    characterId: z.string().min(4).max(64),
  })
  .strict();

const ChestClaimSchema = z
  .object({
    chestType: z.enum(["welcome", "win"]),
    winNumber: z.number().int().min(1).max(100_000).optional(),
  })
  .strict();

const ConsumeHintSchema = z
  .object({
    idempotencyKey: z.string().trim().min(4).max(110),
    matchId: z.string().trim().min(1).max(96).optional(),
  })
  .strict();

const SagaSyncSchema = z
  .object({
    runs: z
      .array(
        z
          .object({
            levelNumber: z.number().int().min(1).max(1050),
            stars: z.number().int().min(1).max(3),
            solveTimeMs: z.number().int().min(1500).max(3_600_000),
            mistakes: z.number().int().min(0).max(500),
          })
          .strict(),
      )
      .min(1)
      .max(25),
  })
  .strict();

export function registerProgressionRoutes(
  app: FastifyInstance,
  store: IInkClashStore,
  tokens: TokenService,
  liveOps?: LiveOpsConfigService,
): void {
  app.get("/v1/profile/me", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;
    const user = await store.getUser(claims.sub);
    if (!user) {
      return reply.code(404).send({ statusCode: 404, code: "USER_NOT_FOUND", message: "Player not found.", requestId: req.id });
    }
    const todayUtc = new Date().toISOString().slice(0, 10);
    const [coins, hints, freezes, unlockedCharacters, dailyStatus, sagaNodes, welcomeChestClaimed] = await Promise.all([
      store.getBalance(user.id, "coins"),
      store.getBalance(user.id, "hints"),
      store.getBalance(user.id, "freezes"),
      store.getUnlockedCharacters(user.id),
      store.getDailyStatus(user.id, todayUtc),
      store.getSagaNodes(user.id),
      store.hasClaimedWelcomeChest(user.id),
    ]);
    return reply.code(200).send({
      userId: user.id,
      displayName: user.displayName,
      countryCode: user.countryCode,
      playerLevel: user.playerLevel,
      playerXp: user.playerXp,
      eloRating: user.eloRating,
      brainSpeedIndex: user.brainSpeedIndex,
      winStreak: user.winStreak,
      totalWins: user.totalWins,
      equippedCharId: user.equippedCharId,
      welcomeChestClaimed,
      balances: { coins, hints, freezes },
      unlockedCharacters,
      dailyStatus,
      sagaNodes,
    });
  });

  app.get("/v1/characters/catalog", async (_req, reply) => {
    return reply.code(200).send({
      brandName: "InkClash",
      meritOnly: true,
      totalCharacters: INK_MASTERS_CATALOG.length,
      characters: INK_MASTERS_CATALOG,
    });
  });

  app.post("/v1/daily/claim", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;

    const parsed = DailyClaimSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid daily claim payload.",
        requestId: req.id,
      });
    }

    const utcDate = new Date().toISOString().slice(0, 10);
    const res = await store.claimDailyReward(claims.sub, utcDate, parsed.data.doubledViaRewardedAd);
    if (!res.ok) {
      return reply.code(res.status).send({
        statusCode: res.status,
        code: res.code,
        message: res.message,
        requestId: req.id,
      });
    }
    return reply.code(200).send({
      utcDate,
      ...res,
      coinsBalance: await store.getBalance(claims.sub, "coins"),
      hintsBalance: await store.getBalance(claims.sub, "hints"),
    });
  });

  app.post("/v1/chests/claim", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;

    const parsed = ChestClaimSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid chest claim payload.",
        requestId: req.id,
      });
    }

    const res = await store.claimWinChest(claims.sub, parsed.data.chestType, parsed.data.winNumber);
    if (!res.ok) {
      return reply.code(res.status).send({
        statusCode: res.status,
        code: res.code,
        message: res.message,
        requestId: req.id,
      });
    }
    return reply.code(200).send(res);
  });

  app.post("/v1/hints/consume", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;

    const parsed = ConsumeHintSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid hint consumption payload (idempotencyKey 4..110 chars required).",
        requestId: req.id,
      });
    }

    const res = await store.consumeHint(claims.sub, parsed.data.idempotencyKey, parsed.data.matchId);
    if (!res.ok) {
      return reply.code(res.status).send({
        statusCode: res.status,
        code: res.code,
        message: res.message,
        requestId: req.id,
      });
    }
    return reply.code(200).send(res);
  });

  app.post("/v1/characters/unlock", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;

    const parsed = CharacterActionSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid character unlock payload.",
        requestId: req.id,
      });
    }

    const res = await store.unlockCharacterWithMerit(claims.sub, parsed.data.characterId);
    if (!res.ok) {
      return reply.code(res.status).send({
        statusCode: res.status,
        code: res.code,
        message: res.message,
        requestId: req.id,
      });
    }
    return reply.code(200).send({
      unlocked: true,
      characterId: parsed.data.characterId,
      coinsRemaining: res.coinsRemaining,
    });
  });

  app.post("/v1/characters/equip", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;

    const parsed = CharacterActionSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid character equip payload.",
        requestId: req.id,
      });
    }

    const res = await store.equipCharacter(claims.sub, parsed.data.characterId);
    if (!res.ok) {
      return reply.code(res.status).send({
        statusCode: res.status,
        code: res.code,
        message: res.message,
        requestId: req.id,
      });
    }
    return reply.code(200).send({ equipped: true, characterId: parsed.data.characterId });
  });

  app.post("/v1/saga/sync", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;

    const parsed = SagaSyncSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid Saga sync payload (check level 1..1050, stars 1..3, realistic solveTimeMs >= 1500).",
        requestId: req.id,
      });
    }

    try {
      const decayCfg = liveOps?.getConfig().offlineCoinVault;
      const synced = await store.syncSagaRuns(claims.sub, parsed.data.runs, decayCfg);
      return reply.code(200).send({
        ...synced,
        coinsBalance: await store.getBalance(claims.sub, "coins"),
      });
    } catch (err) {
      if (err instanceof Error && err.message === "USER_NOT_FOUND") {
        return reply.code(404).send({
          statusCode: 404,
          code: "USER_NOT_FOUND",
          message: "Player not found.",
          requestId: req.id,
        });
      }
      throw err;
    }
  });
}
