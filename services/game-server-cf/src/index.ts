import { MatchmakerDO } from "./durable/MatchmakerDO";
import { MatchRoomDO } from "./durable/MatchRoomDO";
import { handleGuestAuth, handleLinkIdentity, handleUpdateProfile, loadFullProfile, requireAuth } from "./routes/auth";
import {
  handleCosmeticUnlock,
  handleDailyClaim,
  handleLeaderboard,
  handleOpenChest,
  handleSeasonClaim,
  handleSoloSyncBatch,
  handleStartChestUnlock,
} from "./routes/progression";
import type { AppEnv, PlayerPublicProfile } from "./types";

export { MatchmakerDO, MatchRoomDO };

function corsHeaders(env: AppEnv): Record<string, string> {
  return {
    "Access-Control-Allow-Origin": env.ALLOWED_ORIGIN || "*",
    "Access-Control-Allow-Methods": "GET, POST, PATCH, DELETE, OPTIONS",
    "Access-Control-Allow-Headers": "Content-Type, Authorization",
  };
}

function withCors(response: Response, env: AppEnv): Response {
  if (response.status === 101) return response; // WebSocket upgrade response
  const next = new Response(response.body, response);
  for (const [k, v] of Object.entries(corsHeaders(env))) {
    next.headers.set(k, v);
  }
  return next;
}

function toPublicProfile(auth: NonNullable<Awaited<ReturnType<typeof requireAuth>>>): PlayerPublicProfile {
  return {
    userId: auth.user.id,
    displayName: auth.user.display_name,
    avatarId: auth.user.avatar_id,
    frameId: auth.user.frame_id,
    skinId: auth.user.equipped_skin_id,
    eloRating: auth.user.elo_rating,
    divisionIndex: auth.user.division_index,
    winStreak: auth.user.win_streak,
  };
}

export default {
  async fetch(request: Request, env: AppEnv): Promise<Response> {
    if (request.method === "OPTIONS") {
      return new Response(null, { status: 204, headers: corsHeaders(env) });
    }

    const url = new URL(request.url);
    const path = url.pathname;
    const method = request.method;

    try {
      // 1. Health & service discovery
      if (method === "GET" && (path === "/v1/health" || path === "/")) {
        return withCors(
          Response.json({
            service: "emperor-block-grid-zen-api",
            status: "ok",
            env: env.APP_ENV ?? "development",
            matchDurationSec: Number(env.MATCH_DURATION_SEC ?? "90"),
            ghostFallbackMs: Number(env.GHOST_FALLBACK_MS ?? "5000"),
            timestamp: new Date().toISOString(),
          }),
          env,
        );
      }

      // 2. Public Auth & Leaderboard
      if (method === "POST" && path === "/v1/auth/guest") {
        return withCors(await handleGuestAuth(request, env), env);
      }

      if (method === "GET" && path === "/v1/leaderboard") {
        const auth = await requireAuth(request, env);
        return withCors(await handleLeaderboard(env, auth), env);
      }

      // 3. Live 1v1 WebSocket Room Upgrade: GET /v1/rooms/:roomId/ws?token=<jwt>
      const wsMatch = path.match(/^\/v1\/rooms\/([a-zA-Z0-9_-]+)\/ws$/);
      if (method === "GET" && wsMatch) {
        const roomId = wsMatch[1];
        const roomStub = env.MATCH_ROOM_DO.get(env.MATCH_ROOM_DO.idFromName(roomId));
        return roomStub.fetch(request);
      }

      // 4. Authenticated Routes
      const auth = await requireAuth(request, env);
      if (!auth) {
        return withCors(Response.json({ error: "Unauthorized — valid Bearer JWT required" }, { status: 401 }), env);
      }

      if (method === "GET" && path === "/v1/profile") {
        const profile = await loadFullProfile(env, auth.user.id);
        return withCors(Response.json({ profile }), env);
      }
      if (method === "PATCH" && path === "/v1/profile") {
        return withCors(await handleUpdateProfile(request, env, auth), env);
      }
      if (method === "POST" && path === "/v1/auth/link") {
        return withCors(await handleLinkIdentity(request, env, auth), env);
      }

      // Offline Solo -> Cloud Sync
      if (method === "POST" && path === "/v1/sync/batch") {
        return withCors(await handleSoloSyncBatch(request, env, auth), env);
      }

      // Win Chest Slots
      const chestStart = path.match(/^\/v1\/chests\/([0-3])\/start$/);
      if (method === "POST" && chestStart) {
        return withCors(await handleStartChestUnlock(env, auth, Number(chestStart[1])), env);
      }
      const chestOpen = path.match(/^\/v1\/chests\/([0-3])\/open$/);
      if (method === "POST" && chestOpen) {
        return withCors(await handleOpenChest(request, env, auth, Number(chestOpen[1])), env);
      }

      // Daily Rewards, 30-Day Free Season Track & 3D Cosmetics
      if (method === "POST" && path === "/v1/daily/claim") {
        return withCors(await handleDailyClaim(request, env, auth), env);
      }
      if (method === "POST" && path === "/v1/season/claim") {
        return withCors(await handleSeasonClaim(env, auth), env);
      }
      if (method === "POST" && path === "/v1/cosmetics/unlock") {
        return withCors(await handleCosmeticUnlock(request, env, auth), env);
      }

      // Matchmaking & 6-Char Friend Rooms
      const mmStub = env.MATCHMAKER_DO.get(env.MATCHMAKER_DO.idFromName("global-queue-v1"));

      if (method === "POST" && path === "/v1/matchmaking/join") {
        const res = await mmStub.joinQueue(toPublicProfile(auth));
        return withCors(Response.json(res), env);
      }
      if (method === "GET" && path === "/v1/matchmaking/poll") {
        const forceGhost = url.searchParams.get("forceGhost") === "1" && env.APP_ENV !== "production";
        const res = await mmStub.pollQueue(auth.user.id, forceGhost);
        return withCors(Response.json(res), env);
      }
      if (method === "POST" && path === "/v1/matchmaking/leave") {
        const res = await mmStub.leaveQueue(auth.user.id);
        return withCors(Response.json(res), env);
      }
      if (method === "POST" && path === "/v1/rooms/create") {
        const res = await mmStub.createFriendRoom(toPublicProfile(auth));
        return withCors(Response.json(res, { status: 201 }), env);
      }
      if (method === "POST" && path === "/v1/rooms/join") {
        const body = (await request.json().catch(() => ({}))) as { roomCode?: string };
        if (!body.roomCode) {
          return withCors(Response.json({ error: "roomCode is required" }, { status: 400 }), env);
        }
        const res = await mmStub.joinFriendRoom(body.roomCode, toPublicProfile(auth));
        if ("error" in res) {
          return withCors(Response.json({ error: res.error }, { status: res.status }), env);
        }
        return withCors(Response.json(res), env);
      }

      return withCors(Response.json({ error: `Route not found: ${method} ${path}` }, { status: 404 }), env);
    } catch (err) {
      const message = err instanceof Error ? err.message : "Internal server error";
      console.error(JSON.stringify({ level: "error", path, method, message }));
      return withCors(Response.json({ error: message }, { status: 500 }), env);
    }
  },
} satisfies ExportedHandler<AppEnv>;
