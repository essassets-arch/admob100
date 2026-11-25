import { NonogramMatchRoomDO } from "./durable/NonogramMatchRoomDO";
import { NonogramMatchmakerDO } from "./durable/NonogramMatchmakerDO";
import { INK_MASTERS, TILE_SKINS } from "./lib/characters";
import { handleGuestAuth, handleUpdateProfile, loadFullProfile, requireAuth } from "./routes/auth";
import {
  handleDailyClaim,
  handleLeaderboard,
  handleOpenChest,
  handleSeasonClaim,
  handleStartChestUnlock,
  handleUnlockCharacter,
  handleUnlockSkin,
} from "./routes/progression";
import type { AppEnv, PlayerPublicProfile } from "./types";

export { NonogramMatchmakerDO, NonogramMatchRoomDO };

function corsHeaders(env: AppEnv): Record<string, string> {
  return {
    "Access-Control-Allow-Origin": env.ALLOWED_ORIGIN || "*",
    "Access-Control-Allow-Methods": "GET, POST, PATCH, DELETE, OPTIONS",
    "Access-Control-Allow-Headers": "Content-Type, Authorization",
  };
}

function withCors(response: Response, env: AppEnv): Response {
  if (response.status === 101) return response;
  const next = new Response(response.body, response);
  for (const [k, v] of Object.entries(corsHeaders(env))) next.headers.set(k, v);
  return next;
}

function toPublicProfile(auth: NonNullable<Awaited<ReturnType<typeof requireAuth>>>): PlayerPublicProfile {
  return {
    userId: auth.user.id,
    displayName: auth.user.display_name,
    characterId: auth.user.equipped_character_id,
    skinId: auth.user.equipped_skin_id,
    eloRating: auth.user.elo_rating,
    divisionIndex: auth.user.division_index,
    winStreak: auth.user.win_streak,
  };
}

export default {
  async fetch(request: Request, env: AppEnv): Promise<Response> {
    if (request.method === "OPTIONS") return new Response(null, { status: 204, headers: corsHeaders(env) });
    const url = new URL(request.url);
    const path = url.pathname;
    const method = request.method;

    try {
      if (method === "GET" && (path === "/v1/health" || path === "/")) {
        return withCors(
          Response.json({
            service: "emperor-nonogram-duel-api",
            appId: "001",
            status: "ok",
            totalCharacters: INK_MASTERS.length,
            totalSkins: TILE_SKINS.length,
            ghostFallbackMs: Number(env.GHOST_FALLBACK_MS ?? "5000"),
            timestamp: new Date().toISOString(),
          }),
          env,
        );
      }

      if (method === "GET" && path === "/v1/catalog/characters") {
        return withCors(Response.json({ characters: INK_MASTERS, skins: TILE_SKINS }), env);
      }

      if (method === "POST" && path === "/v1/auth/guest") {
        return withCors(await handleGuestAuth(request, env), env);
      }

      if (method === "GET" && path === "/v1/leaderboard") {
        const auth = await requireAuth(request, env);
        return withCors(await handleLeaderboard(env, auth), env);
      }

      const wsMatch = path.match(/^\/v1\/rooms\/([a-zA-Z0-9_-]+)\/ws$/);
      if (method === "GET" && wsMatch) {
        const roomStub = env.MATCH_ROOM_DO.get(env.MATCH_ROOM_DO.idFromName(wsMatch[1]));
        return roomStub.fetch(request);
      }

      const auth = await requireAuth(request, env);
      if (!auth) return withCors(Response.json({ error: "Unauthorized" }, { status: 401 }), env);

      if (method === "GET" && path === "/v1/profile") {
        return withCors(Response.json({ profile: await loadFullProfile(env, auth.user.id) }), env);
      }
      if (method === "PATCH" && path === "/v1/profile") {
        return withCors(await handleUpdateProfile(request, env, auth), env);
      }
      if (method === "POST" && path === "/v1/characters/unlock") {
        return withCors(await handleUnlockCharacter(request, env, auth), env);
      }
      if (method === "POST" && path === "/v1/skins/unlock") {
        return withCors(await handleUnlockSkin(request, env, auth), env);
      }
      if (method === "POST" && path === "/v1/daily/claim") {
        return withCors(await handleDailyClaim(request, env, auth), env);
      }
      if (method === "POST" && path === "/v1/season/claim") {
        return withCors(await handleSeasonClaim(env, auth), env);
      }

      const chestStart = path.match(/^\/v1\/chests\/([0-3])\/start$/);
      if (method === "POST" && chestStart) {
        return withCors(await handleStartChestUnlock(env, auth, Number(chestStart[1])), env);
      }
      const chestOpen = path.match(/^\/v1\/chests\/([0-3])\/open$/);
      if (method === "POST" && chestOpen) {
        return withCors(await handleOpenChest(request, env, auth, Number(chestOpen[1])), env);
      }

      const mmStub = env.MATCHMAKER_DO.get(env.MATCHMAKER_DO.idFromName("nonogram-global-queue-v1"));

      if (method === "POST" && path === "/v1/matchmaking/join") {
        const body = (await request.json().catch(() => ({}))) as { boardSize?: number };
        const boardSize: 5 | 10 = body.boardSize === 10 ? 10 : 5;
        return withCors(Response.json(await mmStub.joinQueue(toPublicProfile(auth), boardSize)), env);
      }
      if (method === "GET" && path === "/v1/matchmaking/poll") {
        const forceGhost = url.searchParams.get("forceGhost") === "1" && env.APP_ENV !== "production";
        return withCors(Response.json(await mmStub.pollQueue(auth.user.id, forceGhost)), env);
      }
      if (method === "POST" && path === "/v1/matchmaking/leave") {
        return withCors(Response.json(await mmStub.leaveQueue(auth.user.id)), env);
      }
      if (method === "POST" && path === "/v1/rooms/create") {
        const body = (await request.json().catch(() => ({}))) as { boardSize?: number };
        const boardSize: 5 | 10 = body.boardSize === 10 ? 10 : 5;
        return withCors(Response.json(await mmStub.createFriendRoom(toPublicProfile(auth), boardSize), { status: 201 }), env);
      }
      if (method === "POST" && path === "/v1/rooms/join") {
        const body = (await request.json().catch(() => ({}))) as { roomCode?: string };
        if (!body.roomCode) return withCors(Response.json({ error: "roomCode required" }, { status: 400 }), env);
        const res = await mmStub.joinFriendRoom(body.roomCode, toPublicProfile(auth));
        if ("error" in res) return withCors(Response.json({ error: res.error }, { status: res.status }), env);
        return withCors(Response.json(res), env);
      }

      return withCors(Response.json({ error: `Not found: ${method} ${path}` }, { status: 404 }), env);
    } catch (err) {
      return withCors(Response.json({ error: err instanceof Error ? err.message : "Server error" }, { status: 500 }), env);
    }
  },
} satisfies ExportedHandler<AppEnv>;
