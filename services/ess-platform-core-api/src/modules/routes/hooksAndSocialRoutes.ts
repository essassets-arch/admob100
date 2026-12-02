import crypto from "node:crypto";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import type { FastifyInstance, FastifyReply, FastifyRequest } from "fastify";
import { moderateMultiLangChat } from "@emperor/ess-game-shared";
import { CARROM_SOCIAL_PRESETS, NONOGRAM_SOCIAL_PRESETS } from "@ess/game-social-hud";
import { z } from "zod";
import type { PlatformCoreStore } from "../../store/platformStore.js";
import type { DistributedRateLimiter, PlatformTokenService, PlayerTokenClaims } from "../security/securityFortress.js";

const SpinRequestSchema = z
  .object({
    useRewardedAd: z.boolean().default(false),
    idempotencyKey: z.string().min(6).max(96),
  })
  .strict();

const BucketCollectSchema = z
  .object({
    boostedByRewardedAd: z.boolean().default(false),
    idempotencyKey: z.string().min(6).max(96),
  })
  .strict();

const OpenChestSchema = z
  .object({
    instantViaRewardedAd: z.boolean().default(false),
    idempotencyKey: z.string().min(6).max(96),
  })
  .strict();

const OfflineSyncXpSchema = z
  .object({
    subMode: z.enum(["pass_and_play_1v1", "pass_and_play_2v2", "vs_bot"]),
    matchesCompleted: z.number().int().min(1).max(5).default(1),
  })
  .strict();

const ChatPostSchema = z
  .object({
    channel: z.string().min(2).max(64).default("lobby"),
    kind: z.enum(["text", "quick", "reaction", "audio"]),
    body: z.string().min(1).max(140),
  })
  .strict();

const GiftThrowSchema = z
  .object({
    targetUserId: z.string().min(2).max(96),
    giftId: z.string().min(2).max(64),
    idempotencyKey: z.string().min(6).max(96),
  })
  .strict();

const ChatReportSchema = z
  .object({
    reportedUserId: z.string().min(2).max(96),
    reason: z.string().min(2).max(120),
    transcript: z
      .array(
        z.object({
          senderName: z.string().max(40),
          body: z.string().max(160),
          createdAt: z.string().max(48),
        }),
      )
      .max(15)
      .default([]),
  })
  .strict();

const PodHeartbeatSchema = z
  .object({
    gameId: z.string().min(2).max(64),
    ccu: z.number().int().min(0).max(5_000_000),
    activeTables: z.number().int().min(0).max(1_000_000),
    mode1v1Tables: z.number().int().min(0).max(1_000_000).optional(),
    mode2v2Tables: z.number().int().min(0).max(1_000_000).optional(),
    privateRooms: z.number().int().min(0).max(1_000_000).optional(),
  })
  .strict();

const PodSettleSchema = z
  .object({
    gameId: z.string().min(2).max(64),
    matchId: z.string().min(4).max(96),
    winnerUserIds: z.array(z.string().uuid()).min(1).max(2),
    loserUserIds: z.array(z.string().uuid()).max(2),
    coinRewardPerWinner: z.number().int().min(0).max(100_000),
    is2v2: z.boolean().default(false),
  })
  .strict();

async function requirePlayer(
  req: FastifyRequest,
  reply: FastifyReply,
  tokens: PlatformTokenService,
  store: PlatformCoreStore,
): Promise<PlayerTokenClaims | null> {
  const auth = req.headers.authorization;
  if (!auth?.startsWith("Bearer ")) {
    reply.code(401).send({ statusCode: 401, code: "UNAUTHORIZED", message: "Player Bearer token required." });
    return null;
  }
  try {
    const claims = await tokens.verifyPlayerAccessToken(auth.slice(7).trim());
    const player = store.players.get(claims.sub);
    if (!player || player.status !== "ACTIVE") {
      reply.code(401).send({ statusCode: 401, code: "ACCOUNT_INACTIVE" });
      return null;
    }
    return claims;
  } catch {
    reply.code(401).send({ statusCode: 401, code: "TOKEN_INVALID" });
    return null;
  }
}

export function registerHooksAndSocialRoutes(
  app: FastifyInstance,
  store: PlatformCoreStore,
  tokens: PlatformTokenService,
  limiter: DistributedRateLimiter,
): void {
  // 1. Server-Authoritative Daily Lucky Spinner (CSPRNG weighted slice -> double-entry ledger!)
  app.post<{ Params: { gameId: string } }>("/v1/games/:gameId/hooks/spinner/spin", async (req, reply) => {
    const player = await requirePlayer(req, reply, tokens, store);
    if (!player) return;
    const gameId = req.params.gameId;
    const bibleEntry = store.getActiveBible(gameId);
    if (!bibleEntry) return reply.code(404).send({ statusCode: 404, code: "GAME_NOT_FOUND" });

    const parsed = SpinRequestSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    store.ensureGameProfile(gameId, player.sub);
    const utcDate = new Date().toISOString().slice(0, 10);
    const spinnerCfg = bibleEntry.bible.dailyHooks.spinner;
    const maxSpins = spinnerCfg.freePerDay + spinnerCfg.maxRewardedSpinsPerDay;
    const usedToday = store.getSpinCountToday(gameId, player.sub, utcDate);

    if (usedToday >= spinnerCfg.freePerDay && !parsed.data.useRewardedAd) {
      return reply.code(409).send({ statusCode: 409, code: "FREE_SPIN_EXHAUSTED_USE_REWARDED" });
    }
    if (usedToday >= maxSpins) {
      return reply.code(409).send({ statusCode: 409, code: "DAILY_SPINS_LIMIT_REACHED" });
    }

    // Server-side CSPRNG weighted selection (NEVER client RNG!)
    const totalWeight = spinnerCfg.slices.reduce((sum, s) => sum + s.weight, 0);
    const roll = crypto.randomInt(0, totalWeight);
    let acc = 0;
    let winningSliceIndex = 0;
    for (let i = 0; i < spinnerCfg.slices.length; i++) {
      acc += spinnerCfg.slices[i].weight;
      if (roll < acc) {
        winningSliceIndex = i;
        break;
      }
    }
    const slice = spinnerCfg.slices[winningSliceIndex];
    const spinNum = store.incrementSpinCountToday(gameId, player.sub, utcDate);

    if (slice.rewardType === "coins" || slice.rewardType === "gems" || slice.rewardType === "freezes" || slice.rewardType === "hints") {
      await store.transferDoubleEntry({
        gameId,
        debitAccount: `treasury:${gameId}`,
        creditAccount: `player:${player.sub}`,
        currency: slice.rewardType,
        amountMinor: slice.amount,
        reason: `DAILY_SPINNER_${slice.id.toUpperCase()}`,
        idempotencyKey: `spin:${utcDate}:${player.sub}:${parsed.data.idempotencyKey}`,
        actorId: player.sub,
      });
    } else if (slice.rewardType === "golden_keys") {
      const prof = store.ensureGameProfile(gameId, player.sub);
      prof.goldenKeys += slice.amount;
    }

    return reply.code(200).send({
      winningSliceIndex,
      slice,
      spinsUsedToday: spinNum,
      spinsRemainingToday: Math.max(0, maxSpins - spinNum),
      wallets: {
        coins: store.getWalletBalance(gameId, player.sub, "coins"),
        gems: store.getWalletBalance(gameId, player.sub, "gems"),
      },
    });
  });

  // 2. Server-Timestamped Timed Coin Bucket (3-4h continuous fill + optional 2x Rewarded Boost)
  app.get<{ Params: { gameId: string } }>("/v1/games/:gameId/hooks/bucket/status", async (req, reply) => {
    const player = await requirePlayer(req, reply, tokens, store);
    if (!player) return;
    if (!store.games.has(req.params.gameId)) return reply.code(404).send({ statusCode: 404, code: "GAME_NOT_FOUND" });
    return reply.code(200).send(store.getBucketStatus(req.params.gameId, player.sub));
  });

  app.post<{ Params: { gameId: string } }>("/v1/games/:gameId/hooks/bucket/collect", async (req, reply) => {
    const player = await requirePlayer(req, reply, tokens, store);
    if (!player) return;
    const gameId = req.params.gameId;
    if (!store.games.has(gameId)) return reply.code(404).send({ statusCode: 404, code: "GAME_NOT_FOUND" });

    const parsed = BucketCollectSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    const status = store.getBucketStatus(gameId, player.sub);
    if (!status.readyToCollect || status.availableCoins <= 0) {
      return reply.code(409).send({ statusCode: 409, code: "BUCKET_NOT_READY_YET", status });
    }

    const mult = parsed.data.boostedByRewardedAd ? status.rewardedMultiplier : 1;
    const payout = status.availableCoins * mult;
    const tx = await store.transferDoubleEntry({
      gameId,
      debitAccount: `treasury:${gameId}`,
      creditAccount: `player:${player.sub}`,
      currency: "coins",
      amountMinor: payout,
      reason: parsed.data.boostedByRewardedAd ? "COIN_BUCKET_2X_REWARDED" : "COIN_BUCKET_COLLECT",
      idempotencyKey: `bucket:${player.sub}:${parsed.data.idempotencyKey}`,
      actorId: player.sub,
    });
    if (!tx.ok) return reply.code(409).send({ statusCode: 409, code: tx.code });
    if (!tx.replay) store.markBucketCollected(gameId, player.sub);

    return reply.code(200).send({
      coinsAwarded: payout,
      boosted: parsed.data.boostedByRewardedAd,
      newCoinsBalance: store.getWalletBalance(gameId, player.sub, "coins"),
      nextStatus: store.getBucketStatus(gameId, player.sub),
    });
  });

  // 3. 4-Slot Win Chests + Golden Keys
  app.get<{ Params: { gameId: string } }>("/v1/games/:gameId/hooks/chests", async (req, reply) => {
    const player = await requirePlayer(req, reply, tokens, store);
    if (!player) return;
    const prof = store.ensureGameProfile(req.params.gameId, player.sub);
    const chests = store.winChests.get(`${req.params.gameId}:${player.sub}`) ?? [];
    return reply.code(200).send({
      goldenKeys: prof.goldenKeys,
      winsPerGoldenKey: store.getActiveBible(req.params.gameId)?.bible.dailyHooks.winChests.winsPerGoldenKey ?? 3,
      slots: chests.filter((c) => !c.openedAt),
    });
  });

  app.post<{ Params: { gameId: string; slot: string } }>("/v1/games/:gameId/hooks/chests/:slot/open", async (req, reply) => {
    const player = await requirePlayer(req, reply, tokens, store);
    if (!player) return;
    const parsed = OpenChestSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    const slotIdx = Number(req.params.slot);
    const key = `${req.params.gameId}:${player.sub}`;
    const list = store.winChests.get(key) ?? [];
    const chest = list.find((c) => c.slotIndex === slotIdx && !c.openedAt);
    if (!chest) return reply.code(404).send({ statusCode: 404, code: "CHEST_SLOT_EMPTY" });

    const timerDone = new Date(chest.unlocksAt).getTime() <= Date.now();
    if (!timerDone && !parsed.data.instantViaRewardedAd) {
      return reply.code(409).send({ statusCode: 409, code: "CHEST_STILL_LOCKED" });
    }

    const coinsAwarded = chest.rarity === "royal" ? 450 : chest.rarity === "gold" ? 260 : chest.rarity === "silver" ? 150 : 90;
    const gemsAwarded = chest.rarity === "royal" ? 8 : chest.rarity === "gold" ? 3 : 0;
    chest.openedAt = new Date().toISOString();

    await store.transferDoubleEntry({
      gameId: req.params.gameId,
      debitAccount: `treasury:${req.params.gameId}`,
      creditAccount: `player:${player.sub}`,
      currency: "coins",
      amountMinor: coinsAwarded,
      reason: `WIN_CHEST_${chest.rarity.toUpperCase()}`,
      idempotencyKey: `chest:${chest.id}:${parsed.data.idempotencyKey}`,
      actorId: player.sub,
    });
    if (gemsAwarded > 0) {
      await store.transferDoubleEntry({
        gameId: req.params.gameId,
        debitAccount: `treasury:${req.params.gameId}`,
        creditAccount: `player:${player.sub}`,
        currency: "gems",
        amountMinor: gemsAwarded,
        reason: `WIN_CHEST_GEMS_${chest.rarity.toUpperCase()}`,
        idempotencyKey: `chest_gems:${chest.id}:${parsed.data.idempotencyKey}`,
        actorId: player.sub,
      });
    }

    return reply.code(200).send({
      opened: true,
      rarity: chest.rarity,
      coinsAwarded,
      gemsAwarded,
      newCoinsBalance: store.getWalletBalance(req.params.gameId, player.sub, "coins"),
    });
  });

  // 4. Offline vs. Online Anti-Cheat Economy Split (Offline grants daily-capped Practice XP ONLY — zero Coins/Trophies!)
  app.post<{ Params: { gameId: string } }>("/v1/games/:gameId/offline/sync-xp", async (req, reply) => {
    const player = await requirePlayer(req, reply, tokens, store);
    if (!player) return;
    const bibleEntry = store.getActiveBible(req.params.gameId);
    if (!bibleEntry) return reply.code(404).send({ statusCode: 404, code: "GAME_NOT_FOUND" });

    const parsed = OfflineSyncXpSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    const prof = store.ensureGameProfile(req.params.gameId, player.sub);
    const utcDate = new Date().toISOString().slice(0, 10);
    if (prof.offlineXpUtcDate !== utcDate) {
      prof.offlineXpUtcDate = utcDate;
      prof.offlinePassXpUsed = 0;
      prof.offlineBotXpUsed = 0;
    }

    const awards = bibleEntry.bible.progression.xpAwards;
    const isBot = parsed.data.subMode === "vs_bot";
    const perMatch = isBot ? awards.offlineVsBot : awards.offlinePassPlay;
    const dailyCap = isBot ? awards.offlineVsBotDailyXpCap : awards.offlinePassPlayDailyXpCap;
    const alreadyUsed = isBot ? prof.offlineBotXpUsed : prof.offlinePassXpUsed;
    const remainingCap = Math.max(0, dailyCap - alreadyUsed);
    const grantedXp = Math.min(remainingCap, perMatch * parsed.data.matchesCompleted);

    if (isBot) prof.offlineBotXpUsed += grantedXp;
    else prof.offlinePassXpUsed += grantedXp;

    const lv = store.awardXpAndLevel(req.params.gameId, player.sub, grantedXp);
    return reply.code(200).send({
      subMode: parsed.data.subMode,
      xpAwarded: grantedXp,
      coinsAwarded: 0, // Offline NEVER mints authoritative Online Coins!
      trophiesDelta: 0, // Offline NEVER mints Ranked Trophies!
      dailyCapRemaining: Math.max(0, dailyCap - (isBot ? prof.offlineBotXpUsed : prof.offlinePassXpUsed)),
      level: lv.level,
      totalXp: lv.xp,
    });
  });

  // 5. Universal @ess/game-social-hud Endpoints (Chat, Throwable Gifts, 15-Msg Report Snapshot)
  app.post<{ Params: { gameId: string } }>("/v1/games/:gameId/social/chat", async (req, reply) => {
    const player = await requirePlayer(req, reply, tokens, store);
    if (!player) return;
    const rl = await limiter.consume(`chat:${req.params.gameId}:${player.sub}`, 4, 10_000, true);
    if (!rl.allowed) return reply.code(429).send({ statusCode: 429, code: "CHAT_RATE_LIMITED" });

    const parsed = ChatPostSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    const pRec = store.players.get(player.sub)!;
    if (pRec.isUnder13SafeChat && parsed.data.kind === "text") {
      return reply.code(403).send({ statusCode: 403, code: "SAFE_CHAT_QUICK_ONLY" });
    }

    const mute = store.userMutes.get(player.sub);
    if (mute && new Date(mute.untilAt).getTime() > Date.now() && !mute.shadowMuted) {
      return reply.code(403).send({ statusCode: 403, code: "USER_MUTED", untilAt: mute.untilAt });
    }

    const mod = moderateMultiLangChat(parsed.data.body, true);
    if (!mod.allowed) {
      return reply.code(422).send({ statusCode: 422, code: mod.flaggedReasons[0] ?? "CHAT_MODERATION_BLOCKED" });
    }

    const msg = {
      id: crypto.randomUUID(),
      gameId: req.params.gameId,
      channel: parsed.data.channel,
      userId: player.sub,
      displayName: pRec.displayName,
      kind: parsed.data.kind,
      body: mod.sanitizedText,
      deleted: Boolean(mute?.shadowMuted),
      createdAt: new Date().toISOString(),
    };
    store.chatMessages.unshift(msg);
    if (store.chatMessages.length > 2000) store.chatMessages.pop();

    return reply.code(201).send({ accepted: true, message: msg, shadowMuted: Boolean(mute?.shadowMuted) });
  });

  app.post<{ Params: { gameId: string } }>("/v1/games/:gameId/social/gift", async (req, reply) => {
    const player = await requirePlayer(req, reply, tokens, store);
    if (!player) return;
    const rl = await limiter.consume(`gift:${req.params.gameId}:${player.sub}`, 3, 15_000, true);
    if (!rl.allowed) return reply.code(429).send({ statusCode: 429, code: "GIFT_RATE_LIMITED" });

    const parsed = GiftThrowSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    const catalog = req.params.gameId.includes("nonogram") || req.params.gameId.includes("inkclash")
      ? NONOGRAM_SOCIAL_PRESETS.gifts
      : CARROM_SOCIAL_PRESETS.gifts;
    const gift = catalog.find((g) => g.id === parsed.data.giftId);
    if (!gift) return reply.code(404).send({ statusCode: 404, code: "GIFT_NOT_FOUND" });

    const tx = await store.transferDoubleEntry({
      gameId: req.params.gameId,
      debitAccount: `player:${player.sub}`,
      creditAccount: `sink:gifts:${req.params.gameId}`,
      currency: "coins",
      amountMinor: gift.coinCost,
      reason: `SOCIAL_GIFT_${gift.id.toUpperCase()}`,
      idempotencyKey: `gift:${player.sub}:${parsed.data.idempotencyKey}`,
      actorId: player.sub,
    });
    if (!tx.ok) return reply.code(409).send({ statusCode: 409, code: tx.code });

    return reply.code(200).send({
      sent: true,
      gift,
      targetUserId: parsed.data.targetUserId,
      remainingCoins: store.getWalletBalance(req.params.gameId, player.sub, "coins"),
    });
  });

  app.post<{ Params: { gameId: string } }>("/v1/games/:gameId/social/report", async (req, reply) => {
    const player = await requirePlayer(req, reply, tokens, store);
    if (!player) return;
    const parsed = ChatReportSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    const rep = store.recordChatReport({
      id: crypto.randomUUID(),
      gameId: req.params.gameId,
      reportedUserId: parsed.data.reportedUserId,
      reporterUserId: player.sub,
      reason: parsed.data.reason,
      transcript: parsed.data.transcript,
      status: "OPEN" as const,
      createdAt: new Date().toISOString(),
    });
    return reply.code(201).send({ reported: true, reportId: rep.id });
  });

  // 6. Signed Internal Pod Sync (Heartbeat + Ban Check + Atomic Match Settlement)
  app.get<{ Querystring: { userId?: string; deviceKey?: string; ipHash?: string } }>(
    "/v1/internal/bans/check",
    async (req, reply) => {
      if (!tokens.verifyInternalPodKey(String(req.headers["x-ess-internal-key"] ?? ""))) {
        return reply.code(403).send({ statusCode: 403, code: "INTERNAL_KEY_INVALID" });
      }
      const ban = store.getActiveBan(req.query.userId ?? "", req.query.deviceKey ?? "", req.query.ipHash ?? "");
      return reply.code(200).send({
        banned: ban !== null,
        banId: ban?.id ?? null,
        reason: ban?.reason ?? null,
      });
    },
  );

  app.post("/v1/internal/pods/heartbeat", async (req, reply) => {
    if (!tokens.verifyInternalPodKey(String(req.headers["x-ess-internal-key"] ?? ""))) {
      return reply.code(403).send({ statusCode: 403, code: "INTERNAL_KEY_INVALID" });
    }
    const parsed = PodHeartbeatSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });
    const g = store.games.get(parsed.data.gameId);
    if (!g) return reply.code(404).send({ statusCode: 404, code: "GAME_NOT_FOUND" });
    g.livePodTelemetry = {
      ccu: parsed.data.ccu,
      activeTables: parsed.data.activeTables,
      modeBreakdown: {
        oneVsOne: parsed.data.mode1v1Tables ?? g.livePodTelemetry.modeBreakdown.oneVsOne,
        twoVsTwo: parsed.data.mode2v2Tables ?? g.livePodTelemetry.modeBreakdown.twoVsTwo,
        privateRooms: parsed.data.privateRooms ?? g.livePodTelemetry.modeBreakdown.privateRooms,
      },
      lastHeartbeatAt: new Date().toISOString(),
      healthy: true,
    };
    return reply.code(200).send({ ok: true });
  });

  const settledMatches = new Set<string>();

  app.post("/v1/internal/pods/settle", async (req, reply) => {
    if (!tokens.verifyInternalPodKey(String(req.headers["x-ess-internal-key"] ?? ""))) {
      return reply.code(403).send({ statusCode: 403, code: "INTERNAL_KEY_INVALID" });
    }
    const parsed = PodSettleSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    // Strict idempotency across wins/trophies/goldenKeys/winChests (prevents duplicate settlement inflation!)
    const matchKey = `${parsed.data.gameId}:${parsed.data.matchId}`;
    if (settledMatches.has(matchKey)) {
      return reply.code(200).send({ settled: true, replay: true, matchId: parsed.data.matchId });
    }
    settledMatches.add(matchKey);
    if (settledMatches.size > 10_000) {
      const oldest = settledMatches.values().next().value;
      if (oldest) settledMatches.delete(oldest);
    }

    const bible = store.getActiveBible(parsed.data.gameId)?.bible;
    const xpWin = parsed.data.is2v2 ? (bible?.progression.xpAwards.online2v2Win ?? 120) : (bible?.progression.xpAwards.online1v1Win ?? 100);
    const xpLoss = bible?.progression.xpAwards.onlineLoss ?? 35;
    const winsPerKey = bible?.dailyHooks.winChests.winsPerGoldenKey ?? 3;

    for (const uid of parsed.data.winnerUserIds) {
      const prof = store.ensureGameProfile(parsed.data.gameId, uid);
      prof.onlineWins += 1;
      prof.winStreak += 1;
      prof.trophies += 25;
      if (prof.onlineWins % winsPerKey === 0) prof.goldenKeys += 1;
      store.awardXpAndLevel(parsed.data.gameId, uid, xpWin);
      if (parsed.data.coinRewardPerWinner > 0) {
        await store.transferDoubleEntry({
          gameId: parsed.data.gameId,
          debitAccount: `escrow:${parsed.data.gameId}:${parsed.data.matchId}`,
          creditAccount: `player:${uid}`,
          currency: "coins",
          amountMinor: parsed.data.coinRewardPerWinner,
          reason: parsed.data.is2v2 ? "ONLINE_2V2_WIN" : "ONLINE_1V1_WIN",
          idempotencyKey: `settle:${parsed.data.matchId}:${uid}`,
          actorId: "pod_settlement",
        });
      }
      // Drop into 4-slot win chest dock if slot available
      const cKey = `${parsed.data.gameId}:${uid}`;
      const slots = store.winChests.get(cKey) ?? [];
      const activeSlots = slots.filter((s) => !s.openedAt);
      if (activeSlots.length < 4) {
        const usedIndices = new Set(activeSlots.map((s) => s.slotIndex));
        const freeIdx = [0, 1, 2, 3].find((i) => !usedIndices.has(i)) ?? 0;
        const rarities: Array<"bronze" | "silver" | "gold" | "royal"> = ["bronze", "silver", "gold", "royal"];
        const rarity = rarities[prof.onlineWins % 4];
        const delayMs = rarity === "royal" ? 21600_000 : rarity === "gold" ? 10800_000 : rarity === "silver" ? 3600_000 : 900_000;
        slots.push({
          id: crypto.randomUUID(),
          gameId: parsed.data.gameId,
          userId: uid,
          slotIndex: freeIdx,
          rarity,
          unlocksAt: new Date(Date.now() + delayMs).toISOString(),
          openedAt: null,
        });
        store.winChests.set(cKey, slots);
      }
    }

    for (const uid of parsed.data.loserUserIds) {
      const prof = store.ensureGameProfile(parsed.data.gameId, uid);
      prof.winStreak = 0;
      prof.trophies = Math.max(400, prof.trophies - 15);
      store.awardXpAndLevel(parsed.data.gameId, uid, xpLoss);
    }

    return reply.code(200).send({ settled: true, matchId: parsed.data.matchId });
  });

  const PodPlayerSyncSchema = z
    .object({
      gameId: z.string().min(2).max(64),
      userId: z.string().uuid(),
      deviceKey: z.string().max(128).optional(),
      provider: z.string().min(2).max(32),
      displayName: z.string().min(1).max(64),
      countryCode: z.string().length(2).default("IN"),
      eloRating: z.number().int().min(0).max(10000).optional(),
      coins: z.number().int().min(0).max(1_000_000_000).optional(),
    })
    .strict();

  app.post("/v1/internal/pods/player-sync", async (req, reply) => {
    if (!tokens.verifyInternalPodKey(String(req.headers["x-ess-internal-key"] ?? ""))) {
      return reply.code(403).send({ statusCode: 403, code: "INTERNAL_KEY_INVALID" });
    }
    const parsed = PodPlayerSyncSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    const d = parsed.data;
    const existing = store.players.get(d.userId);
    store.players.set(d.userId, {
      userId: d.userId,
      status: existing?.status ?? "ACTIVE",
      deviceKey: d.deviceKey ?? existing?.deviceKey ?? `pod:${d.userId.slice(0, 12)}`,
      provider: d.provider,
      displayName: d.displayName,
      countryCode: d.countryCode,
      isUnder13SafeChat: existing?.isUnder13SafeChat ?? false,
      createdAt: existing?.createdAt ?? new Date().toISOString(),
    });
    const prof = store.ensureGameProfile(d.gameId, d.userId);
    if (typeof d.eloRating === "number") prof.trophies = d.eloRating;

    return reply.code(200).send({ synced: true, userId: d.userId });
  });

  // Internal social report proxy from game pods (carrom_clash_021 -> Super Admin Moderation Queue)
  const InternalSocialReportSchema = z
    .object({
      gameId: z.string().min(2).max(64),
      reporterUserId: z.string().min(2).max(128),
      reportedUserId: z.string().min(2).max(128),
      reason: z.string().min(2).max(120),
      transcript: z
        .array(
          z.object({
            senderId: z.string().max(128).optional(),
            senderName: z.string().max(64),
            body: z.string().max(240),
            atUtc: z.string().max(48).optional(),
            createdAt: z.string().max(48).optional(),
          }),
        )
        .max(20)
        .default([]),
    })
    .strict();

  app.post("/v1/internal/social/report", async (req, reply) => {
    if (!tokens.verifyInternalPodKey(String(req.headers["x-ess-internal-key"] ?? ""))) {
      return reply.code(403).send({ statusCode: 403, code: "INTERNAL_KEY_INVALID" });
    }
    const parsed = InternalSocialReportSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });
    const rep = store.recordChatReport({
      id: crypto.randomUUID(),
      gameId: parsed.data.gameId,
      reportedUserId: parsed.data.reportedUserId,
      reporterUserId: parsed.data.reporterUserId,
      reason: parsed.data.reason,
      transcript: parsed.data.transcript.map((t) => ({
        senderName: t.senderName,
        body: t.body,
        createdAt: t.createdAt ?? t.atUtc ?? new Date().toISOString(),
      })),
      status: "OPEN",
      createdAt: new Date().toISOString(),
    });
    return reply.code(201).send({ reported: true, reportId: rep.id });
  });

  // Internal offline practice XP sync (strict daily caps, 0 online coins)
  const InternalOfflineXpSchema = z
    .object({
      gameId: z.string().min(2).max(64),
      userId: z.string().uuid(),
      subMode: z.enum(["pass_and_play", "vs_bot"]).default("vs_bot"),
      matchesCompleted: z.number().int().min(1).max(20).default(1),
    })
    .strict();

  app.post("/v1/internal/offline/sync-xp", async (req, reply) => {
    if (!tokens.verifyInternalPodKey(String(req.headers["x-ess-internal-key"] ?? ""))) {
      return reply.code(403).send({ statusCode: 403, code: "INTERNAL_KEY_INVALID" });
    }
    const parsed = InternalOfflineXpSchema.safeParse(req.body ?? {});
    if (!parsed.success) return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });

    const prof = store.ensureGameProfile(parsed.data.gameId, parsed.data.userId);
    const bible = store.getActiveBible(parsed.data.gameId)?.bible;
    const today = new Date().toISOString().slice(0, 10);
    if (prof.offlineXpUtcDate !== today) {
      prof.offlineXpUtcDate = today;
      prof.offlinePassXpUsed = 0;
      prof.offlineBotXpUsed = 0;
    }

    const perMatch =
      parsed.data.subMode === "pass_and_play"
        ? (bible?.progression.xpAwards.offlinePassPlay ?? 20)
        : (bible?.progression.xpAwards.offlineVsBot ?? 15);
    const cap =
      parsed.data.subMode === "pass_and_play"
        ? (bible?.progression.xpAwards.offlinePassPlayDailyXpCap ?? 100)
        : (bible?.progression.xpAwards.offlineVsBotDailyXpCap ?? 75);
    const used = parsed.data.subMode === "pass_and_play" ? prof.offlinePassXpUsed : prof.offlineBotXpUsed;
    const xpAwarded = Math.max(0, Math.min(cap - used, perMatch * parsed.data.matchesCompleted));

    if (xpAwarded > 0) {
      if (parsed.data.subMode === "pass_and_play") prof.offlinePassXpUsed += xpAwarded;
      else prof.offlineBotXpUsed += xpAwarded;
      store.awardXpAndLevel(parsed.data.gameId, parsed.data.userId, xpAwarded);
    }

    return reply.code(200).send({
      ok: true,
      xpAwarded,
      onlineCoinsAwarded: 0,
      level: prof.level,
      xp: prof.xp,
    });
  });

  // Internal DPDP user erasure cascade from game pods
  app.delete<{ Params: { userId: string } }>("/v1/internal/users/:userId", async (req, reply) => {
    if (!tokens.verifyInternalPodKey(String(req.headers["x-ess-internal-key"] ?? ""))) {
      return reply.code(403).send({ statusCode: 403, code: "INTERNAL_KEY_INVALID" });
    }
    const erased = store.eraseUser(req.params.userId);
    return reply.code(200).send({ erased, userId: req.params.userId });
  });

  // =========================================================================
  // ADMIN-ONLY STUDIO VOICE PACK CDN (Zero User Uploads!)
  // =========================================================================
  const audioVaultDir = process.env.ESS_AUDIO_DIR || path.join(os.tmpdir(), "ess_audio_vault");
  const AdminAudioUploadSchema = z
    .object({
      clipId: z.string().regex(/^[a-z0-9_-]{3,48}$/),
      gameId: z.string().min(2).max(64).default("carrom_clash_021"),
      title: z.string().min(2).max(80),
      caption: z.string().min(2).max(100),
      format: z.enum(["mp3", "ogg"]).default("mp3"),
      base64Audio: z.string().min(16).max(520_000),
    })
    .strict();

  const adminAudioCatalog = new Map<
    string,
    { clipId: string; gameId: string; title: string; caption: string; format: "mp3" | "ogg"; cdnPath: string; uploadedAt: string }
  >();

  function hasValidAudioMagicBytes(buf: Buffer, format: "mp3" | "ogg"): boolean {
    if (buf.length < 4) return false;
    if (format === "ogg") {
      return buf[0] === 0x4f && buf[1] === 0x67 && buf[2] === 0x67 && buf[3] === 0x53; // "OggS"
    }
    const isId3 = buf[0] === 0x49 && buf[1] === 0x44 && buf[2] === 0x33; // "ID3"
    const isMp3Frame = buf[0] === 0xff && (buf[1] & 0xe0) === 0xe0;
    return isId3 || isMp3Frame;
  }

  app.post("/v1/admin/audio/upload", async (req, reply) => {
    const auth = String(req.headers.authorization ?? "");
    const rawToken = auth.startsWith("Bearer ") ? auth.slice(7).trim() : "";
    let claims: { role?: string } | null = null;
    if (rawToken) {
      try {
        claims = await tokens.verifyAdminAccessToken(rawToken);
      } catch {
        claims = null;
      }
    }
    if (!claims || (claims.role !== "SUPER_ADMIN" && claims.role !== "LIVE_OPS")) {
      return reply.code(403).send({ statusCode: 403, code: "ADMIN_AUDIO_FORBIDDEN" });
    }
    const parsed = AdminAudioUploadSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR" });
    }
    const d = parsed.data;
    const rawBuf = Buffer.from(d.base64Audio, "base64");
    if (rawBuf.length > 350_000 || !hasValidAudioMagicBytes(rawBuf, d.format)) {
      return reply.code(400).send({ statusCode: 400, code: "INVALID_AUDIO_FILE" });
    }
    fs.mkdirSync(audioVaultDir, { recursive: true });
    const filename = `${d.clipId}.${d.format}`;
    fs.writeFileSync(path.join(audioVaultDir, filename), rawBuf);
    const entry = {
      clipId: d.clipId,
      gameId: d.gameId,
      title: d.title,
      caption: d.caption,
      format: d.format,
      cdnPath: `/v1/audio/files/${filename}`,
      uploadedAt: new Date().toISOString(),
    };
    adminAudioCatalog.set(d.clipId, entry);
    return reply.code(201).send({ uploaded: true, clip: entry });
  });

  app.get<{ Params: { filename: string } }>("/v1/audio/files/:filename", async (req, reply) => {
    const fn = req.params.filename;
    if (!/^[a-z0-9_-]{3,48}\.(mp3|ogg)$/.test(fn)) {
      return reply.code(400).send({ statusCode: 400, code: "INVALID_FILENAME" });
    }
    const fullPath = path.join(audioVaultDir, fn);
    if (!fs.existsSync(fullPath)) {
      return reply.code(404).send({ statusCode: 404, code: "AUDIO_NOT_FOUND" });
    }
    const mime = fn.endsWith(".ogg") ? "audio/ogg" : "audio/mpeg";
    return reply
      .header("Content-Type", mime)
      .header("Cache-Control", "public, max-age=86400, immutable")
      .send(fs.readFileSync(fullPath));
  });

  app.get<{ Params: { gameId: string } }>("/v1/games/:gameId/audio/pack", async (req, reply) => {
    const clips = [...adminAudioCatalog.values()].filter((c) => c.gameId === req.params.gameId);
    return reply.code(200).send({
      gameId: req.params.gameId,
      managedBy: "ADMIN_STUDIO_ONLY",
      clips,
    });
  });
}
