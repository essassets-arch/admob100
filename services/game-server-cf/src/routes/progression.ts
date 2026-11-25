import { COSMETIC_CATALOG, DAILY_CALENDAR, divisionForElo, getSeasonTierReward } from "../lib/elo";
import type { AppEnv, WinChestRow } from "../types";
import { loadFullProfile, type AuthContext } from "./auth";

/**
 * POST /v1/sync/batch
 * Offline-to-online Solo Saga reconciliation with idempotent eventId & strict anti-tamper caps.
 */
export async function handleSoloSyncBatch(request: Request, env: AppEnv, auth: AuthContext): Promise<Response> {
  const body = (await request.json().catch(() => ({}))) as {
    eventId?: string;
    coinsEarned?: number;
    xpEarned?: number;
    seasonXpEarned?: number;
    highestSagaLevel?: number;
    infiniteBestScore?: number;
    completedDailyDates?: string[];
  };

  const eventId = (body.eventId ?? "").trim();
  const solo = await env.DB.prepare("SELECT * FROM solo_progress WHERE user_id = ?")
    .bind(auth.user.id)
    .first<{
      highest_saga_level: number;
      infinite_best_score: number;
      completed_daily_dates_json: string;
      last_sync_event_id: string;
    }>();

  if (eventId && solo?.last_sync_event_id === eventId) {
    const profile = await loadFullProfile(env, auth.user.id);
    return Response.json({ synced: true, deduplicated: true, profile });
  }

  // Server-enforced single-batch anti-tamper caps
  const safeCoins = Math.max(0, Math.min(2500, Math.floor(body.coinsEarned ?? 0)));
  const safeXp = Math.max(0, Math.min(3000, Math.floor(body.xpEarned ?? 0)));
  const safeSeasonXp = Math.max(0, Math.min(2000, Math.floor(body.seasonXpEarned ?? safeXp)));
  const nextSaga = Math.max(solo?.highest_saga_level ?? 1, Math.min(500, Math.floor(body.highestSagaLevel ?? 1)));
  const nextBest = Math.max(solo?.infinite_best_score ?? 0, Math.min(500000, Math.floor(body.infiniteBestScore ?? 0)));

  const existingDates = new Set<string>(JSON.parse(solo?.completed_daily_dates_json || "[]") as string[]);
  if (Array.isArray(body.completedDailyDates)) {
    for (const d of body.completedDailyDates) {
      if (/^\d{4}-\d{2}-\d{2}$/.test(d)) existingDates.add(d);
    }
  }
  const mergedDates = Array.from(existingDates).sort().slice(-90);
  const nowIso = new Date().toISOString();

  await env.DB.batch([
    env.DB.prepare("UPDATE users SET xp = xp + ?, last_seen_at = ? WHERE id = ?").bind(safeXp, nowIso, auth.user.id),
    env.DB.prepare("UPDATE wallets SET coins = coins + ?, season_xp = season_xp + ?, updated_at = ? WHERE user_id = ?").bind(
      safeCoins,
      safeSeasonXp,
      nowIso,
      auth.user.id,
    ),
    env.DB.prepare(
      `UPDATE solo_progress
       SET highest_saga_level = ?, infinite_best_score = ?, completed_daily_dates_json = ?, last_sync_event_id = ?, updated_at = ?
       WHERE user_id = ?`,
    ).bind(nextSaga, nextBest, JSON.stringify(mergedDates), eventId, nowIso, auth.user.id),
  ]);

  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({
    synced: true,
    deduplicated: false,
    credited: { coins: safeCoins, xp: safeXp, seasonXp: safeSeasonXp },
    profile,
  });
}

/**
 * POST /v1/chests/:slot/start
 * Starts the countdown timer on a locked Win Chest (only 1 chest unlocks by timer at a time).
 */
export async function handleStartChestUnlock(env: AppEnv, auth: AuthContext, slotIndex: number): Promise<Response> {
  if (slotIndex < 0 || slotIndex > 3) {
    return Response.json({ error: "slotIndex must be 0..3" }, { status: 400 });
  }
  const chest = await env.DB.prepare("SELECT * FROM win_chest_slots WHERE user_id = ? AND slot_index = ?")
    .bind(auth.user.id, slotIndex)
    .first<WinChestRow>();
  if (!chest) return Response.json({ error: "No chest in slot" }, { status: 404 });
  if (chest.status !== "locked") {
    return Response.json({ chest, alreadyUnlocking: true });
  }

  const activeOther = await env.DB.prepare(
    "SELECT slot_index FROM win_chest_slots WHERE user_id = ? AND status = 'unlocking'",
  )
    .bind(auth.user.id)
    .first<{ slot_index: number }>();
  if (activeOther) {
    return Response.json(
      { error: `Slot ${activeOther.slot_index} is already unlocking. Wait or instant-open via Rewarded Ad.` },
      { status: 409 },
    );
  }

  const readyAt = new Date(Date.now() + chest.duration_sec * 1000).toISOString();
  await env.DB.prepare(
    "UPDATE win_chest_slots SET status = 'unlocking', unlock_ready_at = ? WHERE id = ?",
  )
    .bind(readyAt, chest.id)
    .run();

  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({ started: true, slotIndex, unlockReadyAt: readyAt, profile });
}

/**
 * POST /v1/chests/:slot/open
 * Opens a Ready Win Chest OR instant-unlocks a locked/unlocking chest when `instantRewardedAd: true`.
 */
export async function handleOpenChest(
  request: Request,
  env: AppEnv,
  auth: AuthContext,
  slotIndex: number,
): Promise<Response> {
  if (slotIndex < 0 || slotIndex > 3) {
    return Response.json({ error: "slotIndex must be 0..3" }, { status: 400 });
  }
  const body = (await request.json().catch(() => ({}))) as { instantRewardedAd?: boolean };

  const chest = await env.DB.prepare("SELECT * FROM win_chest_slots WHERE user_id = ? AND slot_index = ?")
    .bind(auth.user.id, slotIndex)
    .first<WinChestRow>();
  if (!chest) return Response.json({ error: "No chest in slot" }, { status: 404 });

  const nowMs = Date.now();
  const isTimerReady =
    chest.status === "ready" ||
    (chest.status === "unlocking" && chest.unlock_ready_at !== null && Date.parse(chest.unlock_ready_at) <= nowMs);

  if (!isTimerReady && !body.instantRewardedAd) {
    return Response.json(
      { error: "Chest is still locked. Wait for timer or pass instantRewardedAd: true." },
      { status: 409 },
    );
  }

  const rngBytes = new Uint32Array(1);
  crypto.getRandomValues(rngBytes);
  const span = Math.max(1, chest.coins_max - chest.coins_min + 1);
  const coinsAwarded = chest.coins_min + (rngBytes[0] % span);
  const xpAwarded = chest.rarity === "emperor" ? 280 : chest.rarity === "gold" ? 150 : chest.rarity === "silver" ? 85 : 40;
  const freezeBonus = chest.rarity === "emperor" ? 1 : 0;
  const nowIso = new Date().toISOString();

  await env.DB.batch([
    env.DB.prepare("DELETE FROM win_chest_slots WHERE id = ?").bind(chest.id),
    env.DB.prepare(
      "UPDATE wallets SET coins = coins + ?, streak_freezes = streak_freezes + ?, season_xp = season_xp + ?, updated_at = ? WHERE user_id = ?",
    ).bind(coinsAwarded, freezeBonus, xpAwarded, nowIso, auth.user.id),
    env.DB.prepare("UPDATE users SET xp = xp + ?, last_seen_at = ? WHERE id = ?").bind(xpAwarded, nowIso, auth.user.id),
  ]);

  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({
    opened: true,
    rarity: chest.rarity,
    coinsAwarded,
    xpAwarded,
    streakFreezesAwarded: freezeBonus,
    usedRewardedAd: Boolean(body.instantRewardedAd && !isTimerReady),
    profile,
  });
}

/**
 * POST /v1/daily/claim
 * 7-day escalating Daily Login Reward with automatic Streak Freeze protection and opt-in 2x Rewarded Ad.
 */
export async function handleDailyClaim(request: Request, env: AppEnv, auth: AuthContext): Promise<Response> {
  const body = (await request.json().catch(() => ({}))) as { doubledByRewardedAd?: boolean; todayIso?: string };
  const todayIso =
    body.todayIso && /^\d{4}-\d{2}-\d{2}$/.test(body.todayIso) && env.APP_ENV !== "production"
      ? body.todayIso
      : new Date().toISOString().slice(0, 10);

  if (auth.wallet.last_daily_claim_date === todayIso) {
    return Response.json({ claimed: false, reason: "Already claimed today" }, { status: 409 });
  }

  let nextStreak = 1;
  let freezeUsed = false;
  let claimedDay = Math.max(1, Math.min(7, auth.wallet.daily_cycle_day));
  let freezesLeft = auth.wallet.streak_freezes;

  if (auth.wallet.last_daily_claim_date) {
    const prevMs = Date.parse(`${auth.wallet.last_daily_claim_date}T00:00:00Z`);
    const curMs = Date.parse(`${todayIso}T00:00:00Z`);
    const gapDays = Math.round((curMs - prevMs) / 86_400_000);
    if (gapDays === 1) {
      nextStreak = auth.wallet.daily_streak + 1;
    } else if (gapDays === 2 && freezesLeft > 0) {
      freezesLeft -= 1;
      freezeUsed = true;
      nextStreak = auth.wallet.daily_streak + 1;
    } else if (gapDays > 1) {
      nextStreak = 1;
      claimedDay = 1;
    }
  }

  const tier = DAILY_CALENDAR[(claimedDay - 1) % 7];
  const mult = body.doubledByRewardedAd ? 2 : 1;
  const coinsAwarded = tier.coins * mult;
  const xpAwarded = tier.xp * mult;
  const nextCycleDay = claimedDay >= 7 ? 1 : claimedDay + 1;
  const bestStreak = Math.max(auth.wallet.best_daily_streak, nextStreak);
  const nowIso = new Date().toISOString();

  await env.DB.batch([
    env.DB.prepare(
      `UPDATE wallets
       SET coins = coins + ?, streak_freezes = ?, daily_cycle_day = ?, last_daily_claim_date = ?,
           daily_streak = ?, best_daily_streak = ?, season_xp = season_xp + ?, updated_at = ?
       WHERE user_id = ?`,
    ).bind(
      coinsAwarded,
      freezesLeft + tier.streakFreezes,
      nextCycleDay,
      todayIso,
      nextStreak,
      bestStreak,
      xpAwarded,
      nowIso,
      auth.user.id,
    ),
    env.DB.prepare("UPDATE users SET xp = xp + ?, last_seen_at = ? WHERE id = ?").bind(xpAwarded, nowIso, auth.user.id),
  ]);

  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({
    claimed: true,
    claimedDay,
    coinsAwarded,
    xpAwarded,
    streakFreezeUsed: freezeUsed,
    dailyStreak: nextStreak,
    profile,
  });
}

/**
 * POST /v1/season/claim
 * Claims the next earned milestone on the 100% Free 30-Day Season Track.
 */
export async function handleSeasonClaim(env: AppEnv, auth: AuthContext): Promise<Response> {
  const nextTier = auth.wallet.season_tier_claimed + 1;
  if (nextTier > 30) {
    return Response.json({ error: "All 30 Season Track tiers already claimed" }, { status: 409 });
  }
  const reward = getSeasonTierReward(nextTier);
  if (auth.wallet.season_xp < reward.requiredXp) {
    return Response.json(
      { error: `Need ${reward.requiredXp} season XP for Tier ${nextTier} (current: ${auth.wallet.season_xp})` },
      { status: 409 },
    );
  }

  const nowIso = new Date().toISOString();
  const stmts: D1PreparedStatement[] = [
    env.DB.prepare(
      `UPDATE wallets
       SET coins = coins + ?, streak_freezes = streak_freezes + ?, season_tier_claimed = ?, updated_at = ?
       WHERE user_id = ?`,
    ).bind(reward.coins, reward.streakFreezes, nextTier, nowIso, auth.user.id),
  ];

  if (reward.cosmeticId) {
    stmts.push(
      env.DB.prepare(
        `INSERT OR REPLACE INTO user_cosmetics (user_id, cosmetic_id, cosmetic_type, trial_expires_at, unlocked_at)
         VALUES (?, ?, 'tile_skin', NULL, ?)`,
      ).bind(auth.user.id, reward.cosmeticId, nowIso),
    );
  }

  await env.DB.batch(stmts);
  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({ claimed: true, tier: nextTier, reward, profile });
}

/**
 * POST /v1/cosmetics/unlock
 * Unlocks a 3D Tile Skin or Avatar Ring with Coins OR activates a free 24-hour Rewarded Ad trial.
 */
export async function handleCosmeticUnlock(request: Request, env: AppEnv, auth: AuthContext): Promise<Response> {
  const body = (await request.json().catch(() => ({}))) as {
    cosmeticId?: string;
    trial24hRewardedAd?: boolean;
    equip?: boolean;
  };

  const item = COSMETIC_CATALOG.find((c) => c.id === body.cosmeticId);
  if (!item) return Response.json({ error: "Unknown cosmeticId" }, { status: 404 });

  const nowIso = new Date().toISOString();
  const existing = await env.DB.prepare(
    "SELECT trial_expires_at FROM user_cosmetics WHERE user_id = ? AND cosmetic_id = ?",
  )
    .bind(auth.user.id, item.id)
    .first<{ trial_expires_at: string | null }>();

  const stmts: D1PreparedStatement[] = [];

  if (!existing || existing.trial_expires_at !== null) {
    if (body.trial24hRewardedAd) {
      const expiresAt = new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString();
      stmts.push(
        env.DB.prepare(
          `INSERT OR REPLACE INTO user_cosmetics (user_id, cosmetic_id, cosmetic_type, trial_expires_at, unlocked_at)
           VALUES (?, ?, ?, ?, ?)`,
        ).bind(auth.user.id, item.id, item.type, expiresAt, nowIso),
      );
    } else {
      if (auth.wallet.coins < item.costCoins) {
        return Response.json(
          { error: `Need ${item.costCoins} coins (current: ${auth.wallet.coins})` },
          { status: 409 },
        );
      }
      stmts.push(
        env.DB.prepare("UPDATE wallets SET coins = coins - ?, updated_at = ? WHERE user_id = ?").bind(
          item.costCoins,
          nowIso,
          auth.user.id,
        ),
        env.DB.prepare(
          `INSERT OR REPLACE INTO user_cosmetics (user_id, cosmetic_id, cosmetic_type, trial_expires_at, unlocked_at)
           VALUES (?, ?, ?, NULL, ?)`,
        ).bind(auth.user.id, item.id, item.type, nowIso),
      );
    }
  }

  if (body.equip !== false) {
    if (item.type === "tile_skin") {
      stmts.push(env.DB.prepare("UPDATE users SET equipped_skin_id = ? WHERE id = ?").bind(item.id, auth.user.id));
    } else {
      stmts.push(env.DB.prepare("UPDATE users SET frame_id = ? WHERE id = ?").bind(item.id, auth.user.id));
    }
  }

  if (stmts.length > 0) await env.DB.batch(stmts);
  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({ unlocked: true, item, isTrial: Boolean(body.trial24hRewardedAd), profile });
}

/**
 * GET /v1/leaderboard
 * Global ELO Leaderboard + caller's Arena Division & Promotion Zone status.
 */
export async function handleLeaderboard(env: AppEnv, auth: AuthContext | null): Promise<Response> {
  const top = await env.DB.prepare(
    `SELECT id, display_name, avatar_id, frame_id, equipped_skin_id, elo_rating, win_streak, total_wins
     FROM users
     ORDER BY elo_rating DESC, total_wins DESC
     LIMIT 50`,
  ).all<{
    id: string;
    display_name: string;
    avatar_id: string;
    frame_id: string;
    equipped_skin_id: string;
    elo_rating: number;
    win_streak: number;
    total_wins: number;
  }>();

  const entries = (top.results ?? []).map((row, idx) => {
    const div = divisionForElo(row.elo_rating);
    const rank = idx + 1;
    return {
      rank,
      userId: row.id,
      displayName: row.display_name,
      avatarId: row.avatar_id,
      frameId: row.frame_id,
      skinId: row.equipped_skin_id,
      eloRating: row.elo_rating,
      divisionIndex: div.index,
      divisionName: div.name,
      winStreak: row.win_streak,
      totalWins: row.total_wins,
      zone: rank <= 10 ? "promote" : "safe",
      isSelf: auth ? row.id === auth.user.id : false,
    };
  });

  let selfRank: number | null = null;
  if (auth) {
    const ahead = await env.DB.prepare(
      "SELECT COUNT(*) AS cnt FROM users WHERE elo_rating > ? OR (elo_rating = ? AND total_wins > ?)",
    )
      .bind(auth.user.elo_rating, auth.user.elo_rating, auth.user.total_wins)
      .first<{ cnt: number }>();
    selfRank = (ahead?.cnt ?? 0) + 1;
  }

  return Response.json({
    entries,
    selfRank,
    selfDivision: auth ? divisionForElo(auth.user.elo_rating) : null,
  });
}
