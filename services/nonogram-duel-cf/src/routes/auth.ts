import { INK_MASTER_MAP, TILE_SKINS } from "../lib/characters";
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
  const [user, wallet, chests, chars, skins, solo] = await Promise.all([
    env.DB.prepare("SELECT * FROM users WHERE id = ?").bind(userId).first<UserRow>(),
    env.DB.prepare("SELECT * FROM wallets WHERE user_id = ?").bind(userId).first<WalletRow>(),
    env.DB.prepare("SELECT * FROM win_chest_slots WHERE user_id = ? ORDER BY slot_index ASC").bind(userId).all<WinChestRow>(),
    env.DB.prepare("SELECT character_id, unlocked_via, unlocked_at FROM user_characters WHERE user_id = ?").bind(userId).all<{
      character_id: string;
      unlocked_via: string;
      unlocked_at: string;
    }>(),
    env.DB.prepare("SELECT skin_id, trial_expires_at, unlocked_at FROM user_skins WHERE user_id = ?").bind(userId).all(),
    env.DB.prepare("SELECT highest_saga_level, completed_daily_dates_json FROM solo_progress WHERE user_id = ?").bind(userId).first<{
      highest_saga_level: number;
      completed_daily_dates_json: string;
    }>(),
  ]);
  if (!user || !wallet) return null;

  const nowMs = Date.now();
  const normalizedChests = (chests.results ?? []).map((c) => {
    const status = c.status === "unlocking" && c.unlock_ready_at && Date.parse(c.unlock_ready_at) <= nowMs ? "ready" : c.status;
    return { ...c, status };
  });
  const div = divisionForElo(user.elo_rating);

  return {
    user: {
      id: user.id,
      displayName: user.display_name,
      equippedCharacterId: user.equipped_character_id,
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
      streakFreezes: wallet.streak_freezes,
      dailyCycleDay: wallet.daily_cycle_day,
      lastDailyClaimDate: wallet.last_daily_claim_date,
      dailyStreak: wallet.daily_streak,
      bestDailyStreak: wallet.best_daily_streak,
      seasonXp: wallet.season_xp,
      seasonTierClaimed: wallet.season_tier_claimed,
    },
    chests: normalizedChests,
    unlockedCharacterIds: (chars.results ?? []).map((c) => c.character_id),
    skins: skins.results ?? [],
    solo: {
      highestSagaLevel: solo?.highest_saga_level ?? 1,
      completedDailyDates: solo ? (JSON.parse(solo.completed_daily_dates_json || "[]") as string[]) : [],
    },
  };
}

export async function handleGuestAuth(request: Request, env: AppEnv): Promise<Response> {
  const body = (await request.json().catch(() => ({}))) as {
    installId?: string;
    installSecret?: string;
    displayName?: string;
    characterId?: string;
  };
  const installId = (body.installId ?? "").trim();
  const installSecret = (body.installSecret ?? "").trim();
  const nowIso = new Date().toISOString();
  const jwtSecret = resolveJwtSecret(env);

  if (installId.length >= 8 && installSecret.length >= 8) {
    const existing = await env.DB.prepare("SELECT user_id, secret_hash FROM auth_identities WHERE provider = 'guest' AND provider_sub = ?")
      .bind(`guest:${installId}`)
      .first<{ user_id: string; secret_hash: string }>();
    if (existing) {
      if (existing.secret_hash !== (await sha256Hex(installSecret))) {
        return Response.json({ error: "Invalid guest credentials" }, { status: 401 });
      }
      await env.DB.prepare("UPDATE users SET last_seen_at = ? WHERE id = ?").bind(nowIso, existing.user_id).run();
      const profile = await loadFullProfile(env, existing.user_id);
      const token = await signJwt({ sub: existing.user_id, name: profile?.user.displayName ?? "Ink Master" }, jwtSecret);
      return Response.json({ token, isNewUser: false, profile });
    }
  }

  const userId = generateSecureId("nusr");
  const effectiveInstallId = installId.length >= 8 ? installId : generateSecureId("ninst");
  const effectiveSecret = installSecret.length >= 8 ? installSecret : crypto.randomUUID().replace(/-/g, "");
  const cleanName = (body.displayName ?? "").replace(/[^\p{L}\p{N}\s._-]/gu, "").trim().slice(0, 20) || `Ink_${userId.slice(-4).toUpperCase()}`;
  const startChar = body.characterId && INK_MASTER_MAP.has(body.characterId) ? body.characterId : "char_01_kitsune_hiro";
  const secretHash = await sha256Hex(effectiveSecret);

  const starterChars = new Set(["char_01_kitsune_hiro", startChar]);
  const stmts: D1PreparedStatement[] = [
    env.DB.prepare(
      `INSERT INTO users (id, display_name, equipped_character_id, equipped_skin_id, elo_rating, division_index, created_at, last_seen_at)
       VALUES (?, ?, ?, 'tile_cobalt_ceramic', 1000, 1, ?, ?)`,
    ).bind(userId, cleanName, startChar, nowIso, nowIso),
    env.DB.prepare(
      "INSERT INTO auth_identities (id, user_id, provider, provider_sub, secret_hash, linked_at) VALUES (?, ?, 'guest', ?, ?, ?)",
    ).bind(generateSecureId("naid"), userId, `guest:${effectiveInstallId}`, secretHash, nowIso),
    env.DB.prepare(
      "INSERT INTO wallets (user_id, coins, streak_freezes, daily_cycle_day, last_daily_claim_date, daily_streak, best_daily_streak, season_xp, season_tier_claimed, updated_at) VALUES (?, 300, 1, 1, '', 0, 0, 0, 0, ?)",
    ).bind(userId, nowIso),
    env.DB.prepare("INSERT INTO solo_progress (user_id, highest_saga_level, completed_daily_dates_json, updated_at) VALUES (?, 1, '[]', ?)").bind(
      userId,
      nowIso,
    ),
    env.DB.prepare("INSERT INTO user_skins (user_id, skin_id, unlocked_at) VALUES (?, 'tile_cobalt_ceramic', ?)").bind(userId, nowIso),
    env.DB.prepare(
      "INSERT INTO win_chest_slots (id, user_id, slot_index, rarity, status, duration_sec, unlock_ready_at, coins_min, coins_max, created_at) VALUES (?, ?, 0, 'silver', 'ready', 3600, ?, 120, 180, ?)",
    ).bind(generateSecureId("nch"), userId, nowIso, nowIso),
  ];

  for (const cid of starterChars) {
    stmts.push(
      env.DB.prepare("INSERT INTO user_characters (user_id, character_id, unlocked_via, unlocked_at) VALUES (?, ?, 'starter', ?)").bind(
        userId,
        cid,
        nowIso,
      ),
    );
  }
  await env.DB.batch(stmts);

  const profile = await loadFullProfile(env, userId);
  const token = await signJwt({ sub: userId, name: cleanName }, jwtSecret);
  return Response.json({ token, isNewUser: true, installId: effectiveInstallId, installSecret: effectiveSecret, profile }, { status: 201 });
}

export async function handleUpdateProfile(request: Request, env: AppEnv, auth: AuthContext): Promise<Response> {
  const body = (await request.json().catch(() => ({}))) as {
    displayName?: string;
    equippedCharacterId?: string;
    equippedSkinId?: string;
  };
  const displayName = (body.displayName ?? "").replace(/[^\p{L}\p{N}\s._-]/gu, "").trim().slice(0, 20) || auth.user.display_name;

  let charId = auth.user.equipped_character_id;
  if (body.equippedCharacterId && INK_MASTER_MAP.has(body.equippedCharacterId)) {
    const owned = await env.DB.prepare("SELECT character_id FROM user_characters WHERE user_id = ? AND character_id = ?")
      .bind(auth.user.id, body.equippedCharacterId)
      .first<{ character_id: string }>();
    if (owned) charId = owned.character_id;
  }

  let skinId = auth.user.equipped_skin_id;
  if (body.equippedSkinId && TILE_SKINS.some((s) => s.id === body.equippedSkinId)) {
    const owned = await env.DB.prepare("SELECT skin_id FROM user_skins WHERE user_id = ? AND skin_id = ?")
      .bind(auth.user.id, body.equippedSkinId)
      .first<{ skin_id: string }>();
    if (owned) skinId = owned.skin_id;
  }

  await env.DB.prepare("UPDATE users SET display_name = ?, equipped_character_id = ?, equipped_skin_id = ?, last_seen_at = ? WHERE id = ?")
    .bind(displayName, charId, skinId, new Date().toISOString(), auth.user.id)
    .run();

  const profile = await loadFullProfile(env, auth.user.id);
  return Response.json({ profile });
}
