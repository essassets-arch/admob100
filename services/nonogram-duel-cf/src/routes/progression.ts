import { INK_MASTER_MAP, TILE_SKINS, pickChestBonusCharacter } from "../lib/characters";
import { DAILY_CALENDAR, divisionForElo, getSeasonTierReward } from "../lib/elo";
import type { AppEnv, WinChestRow } from "../types";
import { loadFullProfile, type AuthContext } from "./auth";

export async function handleUnlockCharacter(request: Request, env: AppEnv, auth: AuthContext): Promise<Response> {
  const body = (await request.json().catch(() => ({}))) as { characterId?: string; equip?: boolean };
  const char = body.characterId ? INK_MASTER_MAP.get(body.characterId) : undefined;
  if (!char) return Response.json({ error: "Unknown characterId" }, { status: 404 });

  const existing = await env.DB.prepare("SELECT character_id FROM user_characters WHERE user_id = ? AND character_id = ?")
    .bind(auth.user.id, char.id)
    .first<{ character_id: string }>();

  const nowIso = new Date().toISOString();
  const stmts: D1PreparedStatement[] = [];
  if (!existing) {
    if (auth.wallet.coins < char.coinCost) {
      return Response.json({ error: `Need ${char.coinCost} coins (current: ${auth.wallet.coins})` }, { status: 409 });
    }
    stmts.push(
      env.DB.prepare("UPDATE wallets SET coins = coins - ?, updated_at = ? WHERE user_id = ?").bind(char.coinCost, nowIso, auth.user.id),
      env.DB.prepare("INSERT INTO user_characters (user_id, character_id, unlocked_via, unlocked_at) VALUES (?, ?, 'coins', ?)").bind(
        auth.user.id,
        char.id,
        nowIso,
      ),
    );
  }
  if (body.equip !== false) {
    stmts.push(env.DB.prepare("UPDATE users SET equipped_character_id = ?, last_seen_at = ? WHERE id = ?").bind(char.id, nowIso, auth.user.id));
  }
  if (stmts.length > 0) await env.DB.batch(stmts);
  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({ unlocked: true, character: char, profile });
}

export async function handleUnlockSkin(request: Request, env: AppEnv, auth: AuthContext): Promise<Response> {
  const body = (await request.json().catch(() => ({}))) as { skinId?: string; trial24hRewardedAd?: boolean; equip?: boolean };
  const skin = TILE_SKINS.find((s) => s.id === body.skinId);
  if (!skin) return Response.json({ error: "Unknown skinId" }, { status: 404 });

  const nowIso = new Date().toISOString();
  const stmts: D1PreparedStatement[] = [];
  if (body.trial24hRewardedAd) {
    const exp = new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString();
    stmts.push(
      env.DB.prepare("INSERT OR REPLACE INTO user_skins (user_id, skin_id, trial_expires_at, unlocked_at) VALUES (?, ?, ?, ?)").bind(
        auth.user.id,
        skin.id,
        exp,
        nowIso,
      ),
    );
  } else {
    if (auth.wallet.coins < skin.coinCost) {
      return Response.json({ error: `Need ${skin.coinCost} coins` }, { status: 409 });
    }
    stmts.push(
      env.DB.prepare("UPDATE wallets SET coins = coins - ?, updated_at = ? WHERE user_id = ?").bind(skin.coinCost, nowIso, auth.user.id),
      env.DB.prepare("INSERT OR REPLACE INTO user_skins (user_id, skin_id, trial_expires_at, unlocked_at) VALUES (?, ?, NULL, ?)").bind(
        auth.user.id,
        skin.id,
        nowIso,
      ),
    );
  }
  if (body.equip !== false) {
    stmts.push(env.DB.prepare("UPDATE users SET equipped_skin_id = ? WHERE id = ?").bind(skin.id, auth.user.id));
  }
  await env.DB.batch(stmts);
  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({ unlocked: true, skin, profile });
}

export async function handleStartChestUnlock(env: AppEnv, auth: AuthContext, slotIndex: number): Promise<Response> {
  const chest = await env.DB.prepare("SELECT * FROM win_chest_slots WHERE user_id = ? AND slot_index = ?")
    .bind(auth.user.id, slotIndex)
    .first<WinChestRow>();
  if (!chest) return Response.json({ error: "No chest in slot" }, { status: 404 });
  if (chest.status !== "locked") return Response.json({ chest, alreadyUnlocking: true });

  const readyAt = new Date(Date.now() + chest.duration_sec * 1000).toISOString();
  await env.DB.prepare("UPDATE win_chest_slots SET status = 'unlocking', unlock_ready_at = ? WHERE id = ?").bind(readyAt, chest.id).run();
  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({ started: true, slotIndex, unlockReadyAt: readyAt, profile });
}

export async function handleOpenChest(request: Request, env: AppEnv, auth: AuthContext, slotIndex: number): Promise<Response> {
  const body = (await request.json().catch(() => ({}))) as { instantRewardedAd?: boolean };
  const chest = await env.DB.prepare("SELECT * FROM win_chest_slots WHERE user_id = ? AND slot_index = ?")
    .bind(auth.user.id, slotIndex)
    .first<WinChestRow>();
  if (!chest) return Response.json({ error: "No chest in slot" }, { status: 404 });

  const isReady = chest.status === "ready" || (chest.status === "unlocking" && chest.unlock_ready_at !== null && Date.parse(chest.unlock_ready_at) <= Date.now());
  if (!isReady && !body.instantRewardedAd) {
    return Response.json({ error: "Chest still locked" }, { status: 409 });
  }

  const rng = new Uint32Array(1);
  crypto.getRandomValues(rng);
  const coinsAwarded = chest.coins_min + (rng[0] % Math.max(1, chest.coins_max - chest.coins_min + 1));
  const xpAwarded = chest.rarity === "emperor" ? 280 : chest.rarity === "gold" ? 150 : chest.rarity === "silver" ? 85 : 40;
  const nowIso = new Date().toISOString();

  // Roll bonus Ink Master character unlock from Win Chests!
  const ownedRows = await env.DB.prepare("SELECT character_id FROM user_characters WHERE user_id = ?")
    .bind(auth.user.id)
    .all<{ character_id: string }>();
  const ownedSet = new Set((ownedRows.results ?? []).map((r) => r.character_id));
  const bonusCharacter = pickChestBonusCharacter(ownedSet, chest.rarity);

  const stmts: D1PreparedStatement[] = [
    env.DB.prepare("DELETE FROM win_chest_slots WHERE id = ?").bind(chest.id),
    env.DB.prepare("UPDATE wallets SET coins = coins + ?, season_xp = season_xp + ?, updated_at = ? WHERE user_id = ?").bind(
      coinsAwarded,
      xpAwarded,
      nowIso,
      auth.user.id,
    ),
    env.DB.prepare("UPDATE users SET xp = xp + ?, last_seen_at = ? WHERE id = ?").bind(xpAwarded, nowIso, auth.user.id),
  ];
  if (bonusCharacter) {
    stmts.push(
      env.DB.prepare("INSERT OR IGNORE INTO user_characters (user_id, character_id, unlocked_via, unlocked_at) VALUES (?, ?, 'chest', ?)").bind(
        auth.user.id,
        bonusCharacter.id,
        nowIso,
      ),
    );
  }
  await env.DB.batch(stmts);

  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({
    opened: true,
    rarity: chest.rarity,
    coinsAwarded,
    xpAwarded,
    unlockedCharacter: bonusCharacter,
    profile,
  });
}

export async function handleDailyClaim(request: Request, env: AppEnv, auth: AuthContext): Promise<Response> {
  const body = (await request.json().catch(() => ({}))) as { doubledByRewardedAd?: boolean; todayIso?: string };
  const todayIso =
    body.todayIso && /^\d{4}-\d{2}-\d{2}$/.test(body.todayIso) && env.APP_ENV !== "production"
      ? body.todayIso
      : new Date().toISOString().slice(0, 10);

  if (auth.wallet.last_daily_claim_date === todayIso) {
    return Response.json({ claimed: false, reason: "Already claimed today" }, { status: 409 });
  }

  const day = Math.max(1, Math.min(7, auth.wallet.daily_cycle_day));
  const tier = DAILY_CALENDAR[(day - 1) % 7];
  const mult = body.doubledByRewardedAd ? 2 : 1;
  const coinsAwarded = tier.coins * mult;
  const xpAwarded = tier.xp * mult;
  const nextStreak = auth.wallet.daily_streak + 1;
  const nowIso = new Date().toISOString();

  await env.DB.batch([
    env.DB.prepare(
      `UPDATE wallets SET coins = coins + ?, streak_freezes = streak_freezes + ?, daily_cycle_day = ?, last_daily_claim_date = ?, daily_streak = ?, best_daily_streak = MAX(best_daily_streak, ?), season_xp = season_xp + ?, updated_at = ? WHERE user_id = ?`,
    ).bind(coinsAwarded, tier.streakFreezes, day >= 7 ? 1 : day + 1, todayIso, nextStreak, nextStreak, xpAwarded, nowIso, auth.user.id),
    env.DB.prepare("UPDATE users SET xp = xp + ?, last_seen_at = ? WHERE id = ?").bind(xpAwarded, nowIso, auth.user.id),
  ]);

  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({ claimed: true, claimedDay: day, coinsAwarded, xpAwarded, dailyStreak: nextStreak, profile });
}

export async function handleSeasonClaim(env: AppEnv, auth: AuthContext): Promise<Response> {
  const nextTier = auth.wallet.season_tier_claimed + 1;
  if (nextTier > 30) return Response.json({ error: "All 30 tiers claimed" }, { status: 409 });
  const reward = getSeasonTierReward(nextTier);
  if (auth.wallet.season_xp < reward.requiredXp) {
    return Response.json({ error: `Need ${reward.requiredXp} season XP` }, { status: 409 });
  }

  const nowIso = new Date().toISOString();
  const stmts: D1PreparedStatement[] = [
    env.DB.prepare("UPDATE wallets SET coins = coins + ?, streak_freezes = streak_freezes + ?, season_tier_claimed = ?, updated_at = ? WHERE user_id = ?").bind(
      reward.coins,
      reward.streakFreezes,
      nextTier,
      nowIso,
      auth.user.id,
    ),
  ];
  if (reward.characterId) {
    stmts.push(
      env.DB.prepare("INSERT OR IGNORE INTO user_characters (user_id, character_id, unlocked_via, unlocked_at) VALUES (?, ?, 'season', ?)").bind(
        auth.user.id,
        reward.characterId,
        nowIso,
      ),
    );
  }
  if (reward.skinId) {
    stmts.push(
      env.DB.prepare("INSERT OR REPLACE INTO user_skins (user_id, skin_id, trial_expires_at, unlocked_at) VALUES (?, ?, NULL, ?)").bind(
        auth.user.id,
        reward.skinId,
        nowIso,
      ),
    );
  }
  await env.DB.batch(stmts);
  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({ claimed: true, tier: nextTier, reward, profile });
}

export async function handleLeaderboard(env: AppEnv, auth: AuthContext | null): Promise<Response> {
  const top = await env.DB.prepare(
    "SELECT id, display_name, equipped_character_id, equipped_skin_id, elo_rating, win_streak, total_wins FROM users ORDER BY elo_rating DESC, total_wins DESC LIMIT 50",
  ).all<{
    id: string;
    display_name: string;
    equipped_character_id: string;
    equipped_skin_id: string;
    elo_rating: number;
    win_streak: number;
    total_wins: number;
  }>();

  const entries = (top.results ?? []).map((row, i) => ({
    rank: i + 1,
    userId: row.id,
    displayName: row.display_name,
    characterId: row.equipped_character_id,
    skinId: row.equipped_skin_id,
    eloRating: row.elo_rating,
    divisionName: divisionForElo(row.elo_rating).name,
    winStreak: row.win_streak,
    totalWins: row.total_wins,
    isSelf: auth ? row.id === auth.user.id : false,
  }));

  return Response.json({ entries });
}
