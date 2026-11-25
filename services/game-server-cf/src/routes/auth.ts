import { divisionForElo } from "../lib/elo";
import { extractBearerToken, generateSecureId, resolveJwtSecret, sha256Hex, signJwt, verifyJwt } from "../lib/jwt";
import type { AppEnv, UserRow, WalletRow, WinChestRow } from "../types";

export interface AuthContext {
  user: UserRow;
  wallet: WalletRow;
}

export async function requireAuth(request: Request, env: AppEnv): Promise<AuthContext | null> {
  const token = extractBearerToken(request);
  if (!token) return null;
  const payload = await verifyJwt(token, resolveJwtSecret(env));
  if (!payload) return null;

  const user = await env.DB.prepare("SELECT * FROM users WHERE id = ?").bind(payload.sub).first<UserRow>();
  if (!user) return null;
  const wallet = await env.DB.prepare("SELECT * FROM wallets WHERE user_id = ?").bind(user.id).first<WalletRow>();
  if (!wallet) return null;

  return { user, wallet };
}

export async function loadFullProfile(env: AppEnv, userId: string) {
  const [user, wallet, chests, cosmetics, solo, identities] = await Promise.all([
    env.DB.prepare("SELECT * FROM users WHERE id = ?").bind(userId).first<UserRow>(),
    env.DB.prepare("SELECT * FROM wallets WHERE user_id = ?").bind(userId).first<WalletRow>(),
    env.DB.prepare("SELECT * FROM win_chest_slots WHERE user_id = ? ORDER BY slot_index ASC").bind(userId).all<WinChestRow>(),
    env.DB.prepare("SELECT cosmetic_id, cosmetic_type, trial_expires_at, unlocked_at FROM user_cosmetics WHERE user_id = ?").bind(userId).all(),
    env.DB.prepare("SELECT highest_saga_level, infinite_best_score, completed_daily_dates_json FROM solo_progress WHERE user_id = ?").bind(userId).first<{
      highest_saga_level: number;
      infinite_best_score: number;
      completed_daily_dates_json: string;
    }>(),
    env.DB.prepare("SELECT provider, linked_at FROM auth_identities WHERE user_id = ?").bind(userId).all<{ provider: string; linked_at: string }>(),
  ]);

  if (!user || !wallet) return null;

  const nowMs = Date.now();
  const normalizedChests = (chests.results ?? []).map((c) => {
    let status = c.status;
    if (status === "unlocking" && c.unlock_ready_at && Date.parse(c.unlock_ready_at) <= nowMs) {
      status = "ready";
    }
    return { ...c, status };
  });

  const div = divisionForElo(user.elo_rating);

  return {
    user: {
      id: user.id,
      displayName: user.display_name,
      avatarId: user.avatar_id,
      frameId: user.frame_id,
      equippedSkinId: user.equipped_skin_id,
      eloRating: user.elo_rating,
      divisionIndex: div.index,
      divisionName: div.name,
      winStreak: user.win_streak,
      bestWinStreak: user.best_win_streak,
      xp: user.xp,
      totalWins: user.total_wins,
      totalMatches: user.total_matches,
    },
    wallet: {
      coins: wallet.coins,
      gems: wallet.gems,
      streakFreezes: wallet.streak_freezes,
      dailyCycleDay: wallet.daily_cycle_day,
      lastDailyClaimDate: wallet.last_daily_claim_date,
      dailyStreak: wallet.daily_streak,
      bestDailyStreak: wallet.best_daily_streak,
      seasonXp: wallet.season_xp,
      seasonTierClaimed: wallet.season_tier_claimed,
    },
    chests: normalizedChests,
    cosmetics: cosmetics.results ?? [],
    solo: {
      highestSagaLevel: solo?.highest_saga_level ?? 1,
      infiniteBestScore: solo?.infinite_best_score ?? 0,
      completedDailyDates: solo ? (JSON.parse(solo.completed_daily_dates_json || "[]") as string[]) : [],
    },
    linkedProviders: (identities.results ?? []).map((i) => i.provider),
  };
}

/**
 * POST /v1/auth/guest
 * Zero-friction silent launch authentication. Re-authenticates returning installSecret deterministically.
 */
export async function handleGuestAuth(request: Request, env: AppEnv): Promise<Response> {
  let body: { installId?: string; installSecret?: string; displayName?: string } = {};
  try {
    body = (await request.json()) as typeof body;
  } catch {
    body = {};
  }

  const installId = (body.installId ?? "").trim();
  const installSecret = (body.installSecret ?? "").trim();
  const nowIso = new Date().toISOString();
  const jwtSecret = resolveJwtSecret(env);

  if (installId.length >= 8 && installSecret.length >= 8) {
    const providerSub = `guest:${installId}`;
    const secretHash = await sha256Hex(installSecret);
    const existing = await env.DB.prepare(
      "SELECT user_id, secret_hash FROM auth_identities WHERE provider = 'guest' AND provider_sub = ?",
    )
      .bind(providerSub)
      .first<{ user_id: string; secret_hash: string }>();

    if (existing) {
      if (existing.secret_hash !== secretHash) {
        return Response.json({ error: "Invalid guest credentials for installId" }, { status: 401 });
      }
      await env.DB.prepare("UPDATE users SET last_seen_at = ? WHERE id = ?").bind(nowIso, existing.user_id).run();
      const profile = await loadFullProfile(env, existing.user_id);
      const token = await signJwt({ sub: existing.user_id, name: profile?.user.displayName ?? "Zen Player" }, jwtSecret);
      return Response.json({ token, isNewUser: false, profile });
    }
  }

  const userId = generateSecureId("usr");
  const effectiveInstallId = installId.length >= 8 ? installId : generateSecureId("inst");
  const effectiveSecret = installSecret.length >= 8 ? installSecret : crypto.randomUUID().replace(/-/g, "");
  const cleanName = sanitizeDisplayName(body.displayName) || `Zen_${userId.slice(-4).toUpperCase()}`;
  const secretHash = await sha256Hex(effectiveSecret);
  const starterChestId = generateSecureId("ch");

  await env.DB.batch([
    env.DB.prepare(
      `INSERT INTO users (id, display_name, avatar_id, frame_id, equipped_skin_id, elo_rating, division_index, created_at, last_seen_at)
       VALUES (?, ?, 'crown', 'studio', 'hinoki_alabaster', 1000, 1, ?, ?)`,
    ).bind(userId, cleanName, nowIso, nowIso),
    env.DB.prepare(
      `INSERT INTO auth_identities (id, user_id, provider, provider_sub, secret_hash, linked_at)
       VALUES (?, ?, 'guest', ?, ?, ?)`,
    ).bind(generateSecureId("aid"), userId, `guest:${effectiveInstallId}`, secretHash, nowIso),
    env.DB.prepare(
      `INSERT INTO wallets (user_id, coins, gems, streak_freezes, daily_cycle_day, last_daily_claim_date, daily_streak, best_daily_streak, season_xp, season_tier_claimed, updated_at)
       VALUES (?, 150, 0, 1, 1, '', 0, 0, 0, 0, ?)`,
    ).bind(userId, nowIso),
    env.DB.prepare(
      `INSERT INTO solo_progress (user_id, highest_saga_level, infinite_best_score, completed_daily_dates_json, updated_at)
       VALUES (?, 1, 0, '[]', ?)`,
    ).bind(userId, nowIso),
    env.DB.prepare(
      `INSERT INTO user_cosmetics (user_id, cosmetic_id, cosmetic_type, unlocked_at)
       VALUES (?, 'hinoki_alabaster', 'tile_skin', ?), (?, 'studio', 'avatar_ring', ?)`,
    ).bind(userId, nowIso, userId, nowIso),
    // Starter Silver Chest ready to open on Day 1 for immediate hook dopamine
    env.DB.prepare(
      `INSERT INTO win_chest_slots (id, user_id, slot_index, rarity, status, duration_sec, unlock_ready_at, coins_min, coins_max, created_at)
       VALUES (?, ?, 0, 'silver', 'ready', 3600, ?, 110, 165, ?)`,
    ).bind(starterChestId, userId, nowIso, nowIso),
  ]);

  const profile = await loadFullProfile(env, userId);
  const token = await signJwt({ sub: userId, name: cleanName }, jwtSecret);
  return Response.json(
    {
      token,
      isNewUser: true,
      installId: effectiveInstallId,
      installSecret: effectiveSecret,
      profile,
    },
    { status: 201 },
  );
}

/**
 * POST /v1/auth/link
 * Upgrades a silent Guest account to Google or Apple cross-device identity with zero progress loss.
 */
export async function handleLinkIdentity(request: Request, env: AppEnv, auth: AuthContext): Promise<Response> {
  const body = (await request.json().catch(() => ({}))) as {
    provider?: string;
    providerSub?: string;
    displayName?: string;
  };
  if (body.provider !== "google" && body.provider !== "apple") {
    return Response.json({ error: "provider must be 'google' or 'apple'" }, { status: 400 });
  }
  const sub = (body.providerSub ?? "").trim();
  if (sub.length < 4) {
    return Response.json({ error: "providerSub is required" }, { status: 400 });
  }

  const scopedSub = `${body.provider}:${sub}`;
  const conflict = await env.DB.prepare("SELECT user_id FROM auth_identities WHERE provider_sub = ?")
    .bind(scopedSub)
    .first<{ user_id: string }>();

  if (conflict && conflict.user_id !== auth.user.id) {
    return Response.json({ error: "Identity already linked to another player account" }, { status: 409 });
  }

  const nowIso = new Date().toISOString();
  if (!conflict) {
    await env.DB.prepare(
      `INSERT INTO auth_identities (id, user_id, provider, provider_sub, linked_at)
       VALUES (?, ?, ?, ?, ?)`,
    )
      .bind(generateSecureId("aid"), auth.user.id, body.provider, scopedSub, nowIso)
      .run();
  }

  const cleanName = sanitizeDisplayName(body.displayName);
  if (cleanName) {
    await env.DB.prepare("UPDATE users SET display_name = ?, last_seen_at = ? WHERE id = ?")
      .bind(cleanName, nowIso, auth.user.id)
      .run();
  }

  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({ linked: true, provider: body.provider, profile });
}

/**
 * PATCH /v1/profile
 * Updates display name, avatar icon, equipped skin or avatar frame ring.
 */
export async function handleUpdateProfile(request: Request, env: AppEnv, auth: AuthContext): Promise<Response> {
  const body = (await request.json().catch(() => ({}))) as {
    displayName?: string;
    avatarId?: string;
    frameId?: string;
    equippedSkinId?: string;
  };

  const displayName = sanitizeDisplayName(body.displayName) || auth.user.display_name;
  const avatarId = ["crown", "sparkle", "trophy", "swords"].includes(body.avatarId ?? "")
    ? body.avatarId!
    : auth.user.avatar_id;

  let frameId = auth.user.frame_id;
  if (body.frameId) {
    const owned = await env.DB.prepare(
      "SELECT cosmetic_id, trial_expires_at FROM user_cosmetics WHERE user_id = ? AND cosmetic_id = ? AND cosmetic_type = 'avatar_ring'",
    )
      .bind(auth.user.id, body.frameId)
      .first<{ cosmetic_id: string; trial_expires_at: string | null }>();
    if (owned && (!owned.trial_expires_at || Date.parse(owned.trial_expires_at) > Date.now())) {
      frameId = body.frameId;
    }
  }

  let equippedSkinId = auth.user.equipped_skin_id;
  if (body.equippedSkinId) {
    const owned = await env.DB.prepare(
      "SELECT cosmetic_id, trial_expires_at FROM user_cosmetics WHERE user_id = ? AND cosmetic_id = ? AND cosmetic_type = 'tile_skin'",
    )
      .bind(auth.user.id, body.equippedSkinId)
      .first<{ cosmetic_id: string; trial_expires_at: string | null }>();
    if (owned && (!owned.trial_expires_at || Date.parse(owned.trial_expires_at) > Date.now())) {
      equippedSkinId = body.equippedSkinId;
    }
  }

  await env.DB.prepare(
    "UPDATE users SET display_name = ?, avatar_id = ?, frame_id = ?, equipped_skin_id = ?, last_seen_at = ? WHERE id = ?",
  )
    .bind(displayName, avatarId, frameId, equippedSkinId, new Date().toISOString(), auth.user.id)
    .run();

  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({ profile });
}

function sanitizeDisplayName(raw?: string): string {
  if (!raw) return "";
  return raw
    .replace(/[^\p{L}\p{N}\s._-]/gu, "")
    .trim()
    .slice(0, 20);
}
