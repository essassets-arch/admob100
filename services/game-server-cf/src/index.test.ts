import { env, exports } from "cloudflare:workers";
import { applyD1Migrations, evictDurableObject, runDurableObjectAlarm, runInDurableObject } from "cloudflare:test";
import { beforeAll, describe, expect, it } from "vitest";
import { BlockGridEngine, PIECE_LIBRARY } from "./engine/blockGrid";
import type { ServerWsMessage } from "./types";

interface TestEnvWithMigrations extends Env {
  TEST_MIGRATIONS: Array<{ name: string; queries: string[] }>;
}

const typedEnv = env as unknown as TestEnvWithMigrations;

async function apiFetch(path: string, init: RequestInit = {}): Promise<Response> {
  return exports.default.fetch(`http://local.test${path}`, init);
}

async function createGuest(displayName: string) {
  const res = await apiFetch("/v1/auth/guest", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ displayName }),
  });
  expect(res.status).toBe(201);
  return (await res.json()) as {
    token: string;
    isNewUser: boolean;
    installId: string;
    installSecret: string;
    profile: {
      user: { id: string; displayName: string; eloRating: number; winStreak: number; totalWins: number };
      wallet: { coins: number; streakFreezes: number; seasonXp: number; dailyStreak: number };
      chests: Array<{ slot_index: number; rarity: string; status: string }>;
      solo: { highestSagaLevel: number; infiniteBestScore: number };
      linkedProviders: string[];
    };
  };
}

function createWsCollector(ws: WebSocket) {
  const queue: ServerWsMessage[] = [];
  const waiters: Array<() => void> = [];

  ws.accept();
  ws.addEventListener("message", (evt) => {
    const msg = JSON.parse(String(evt.data)) as ServerWsMessage;
    queue.push(msg);
    const pending = waiters.splice(0, waiters.length);
    for (const wake of pending) wake();
  });

  async function waitFor<T extends ServerWsMessage["type"]>(
    type: T,
    timeoutMs = 5000,
  ): Promise<Extract<ServerWsMessage, { type: T }>> {
    const deadline = Date.now() + timeoutMs;
    while (true) {
      const idx = queue.findIndex((m) => m.type === type);
      if (idx >= 0) {
        return queue.splice(idx, 1)[0] as Extract<ServerWsMessage, { type: T }>;
      }
      const left = deadline - Date.now();
      if (left <= 0) {
        throw new Error(`Timed out waiting for WS message '${type}'. Received so far: ${JSON.stringify(queue.map((m) => m.type))}`);
      }
      await new Promise<void>((resolve) => {
        const timer = setTimeout(resolve, Math.min(left, 100));
        waiters.push(() => {
          clearTimeout(timer);
          resolve();
        });
      });
    }
  }

  return { queue, waitFor };
}

beforeAll(async () => {
  await applyD1Migrations(typedEnv.DB, typedEnv.TEST_MIGRATIONS);
});

describe("Block Grid Zen Cloudflare Edge API + D1 + Durable Objects", () => {
  it("handles health check, silent guest auth, re-auth, and Google cross-device account upgrade", async () => {
    const healthRes = await apiFetch("/v1/health");
    expect(healthRes.status).toBe(200);
    const health = (await healthRes.json()) as { status: string; matchDurationSec: number };
    expect(health.status).toBe("ok");
    expect(health.matchDurationSec).toBe(90);

    const g1 = await createGuest("Karan");
    expect(g1.isNewUser).toBe(true);
    expect(g1.profile.user.eloRating).toBe(1000);
    expect(g1.profile.chests).toHaveLength(1);
    expect(g1.profile.chests[0].rarity).toBe("silver");
    expect(g1.profile.chests[0].status).toBe("ready");

    // Re-authenticate deterministically with installId + installSecret
    const reauthRes = await apiFetch("/v1/auth/guest", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ installId: g1.installId, installSecret: g1.installSecret }),
    });
    expect(reauthRes.status).toBe(200);
    const reauth = (await reauthRes.json()) as { isNewUser: boolean; profile: { user: { id: string } } };
    expect(reauth.isNewUser).toBe(false);
    expect(reauth.profile.user.id).toBe(g1.profile.user.id);

    // Reject wrong guest secret
    const badRes = await apiFetch("/v1/auth/guest", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ installId: g1.installId, installSecret: "wrong-secret-value-123" }),
    });
    expect(badRes.status).toBe(401);

    // Upgrade Guest account to Google Sign-In with zero progress loss
    const linkRes = await apiFetch("/v1/auth/link", {
      method: "POST",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${g1.token}` },
      body: JSON.stringify({ provider: "google", providerSub: "goog_sub_karan_001", displayName: "Karan Pro" }),
    });
    expect(linkRes.status).toBe(200);
    const linked = (await linkRes.json()) as { linked: boolean; profile: { user: { displayName: string }; linkedProviders: string[] } };
    expect(linked.linked).toBe(true);
    expect(linked.profile.user.displayName).toBe("Karan Pro");
    expect(linked.profile.linkedProviders).toContain("google");
  });

  it("reconciles offline Solo Saga batch sync, opens Win Chest, claims Daily + Season + 3D Skin Trial", async () => {
    const guest = await createGuest("SoloRunner");
    const headers = { "Content-Type": "application/json", Authorization: `Bearer ${guest.token}` };

    // 1. Open Starter Silver Chest (slot 0, ready immediately)
    const chestRes = await apiFetch("/v1/chests/0/open", { method: "POST", headers, body: "{}" });
    expect(chestRes.status).toBe(200);
    const chestData = (await chestRes.json()) as { opened: boolean; coinsAwarded: number; profile: { chests: unknown[] } };
    expect(chestData.opened).toBe(true);
    expect(chestData.coinsAwarded).toBeGreaterThanOrEqual(110);
    expect(chestData.profile.chests).toHaveLength(0);

    // 2. Offline-to-online Solo Saga batch sync + idempotency check
    const syncBody = JSON.stringify({
      eventId: "solo_evt_1001",
      coinsEarned: 180,
      xpEarned: 240,
      highestSagaLevel: 12,
      infiniteBestScore: 4250,
      completedDailyDates: ["2026-11-24"],
    });
    const s1 = await apiFetch("/v1/sync/batch", { method: "POST", headers, body: syncBody });
    expect(s1.status).toBe(200);
    const s1Json = (await s1.json()) as { deduplicated: boolean; profile: { solo: { highestSagaLevel: number; infiniteBestScore: number } } };
    expect(s1Json.deduplicated).toBe(false);
    expect(s1Json.profile.solo.highestSagaLevel).toBe(12);
    expect(s1Json.profile.solo.infiniteBestScore).toBe(4250);

    const s2 = await apiFetch("/v1/sync/batch", { method: "POST", headers, body: syncBody });
    const s2Json = (await s2.json()) as { deduplicated: boolean };
    expect(s2Json.deduplicated).toBe(true);

    // 3. Daily Login Reward (Day 1 doubled -> 80 coins) + Day 3 skip using automatic Streak Freeze
    const d1Res = await apiFetch("/v1/daily/claim", {
      method: "POST",
      headers,
      body: JSON.stringify({ doubledByRewardedAd: true, todayIso: "2026-11-24" }),
    });
    expect(d1Res.status).toBe(200);
    const d1 = (await d1Res.json()) as { coinsAwarded: number; dailyStreak: number };
    expect(d1.coinsAwarded).toBe(80);
    expect(d1.dailyStreak).toBe(1);

    const d3Res = await apiFetch("/v1/daily/claim", {
      method: "POST",
      headers,
      body: JSON.stringify({ doubledByRewardedAd: false, todayIso: "2026-11-26" }),
    });
    expect(d3Res.status).toBe(200);
    const d3 = (await d3Res.json()) as { streakFreezeUsed: boolean; dailyStreak: number };
    expect(d3.streakFreezeUsed).toBe(true);
    expect(d3.dailyStreak).toBe(2);

    // 4. Claim Free Season Track Tier 1 (requires 120 season XP; player already has >350)
    const seasonRes = await apiFetch("/v1/season/claim", { method: "POST", headers });
    expect(seasonRes.status).toBe(200);
    const season = (await seasonRes.json()) as { claimed: boolean; tier: number };
    expect(season.claimed).toBe(true);
    expect(season.tier).toBe(1);

    // 5. Activate 24h Free Trial of Kyoto Jade 3D Tile Skin via Rewarded Ad
    const skinRes = await apiFetch("/v1/cosmetics/unlock", {
      method: "POST",
      headers,
      body: JSON.stringify({ cosmeticId: "kyoto_jade", trial24hRewardedAd: true, equip: true }),
    });
    expect(skinRes.status).toBe(200);
    const skin = (await skinRes.json()) as { unlocked: boolean; isTrial: boolean; profile: { user: { equippedSkinId: string } } };
    expect(skin.unlocked).toBe(true);
    expect(skin.isTrial).toBe(true);
    expect(skin.profile.user.equippedSkinId).toBe("kyoto_jade");
  });

  it("runs a full 2-player Live WebSocket 1v1 Duel with same seed, combo Stone Attack, ELO/Chest commit, and 1-Tap Rematch", async () => {
    const p1 = await createGuest("KaranLive");
    const p2 = await createGuest("KenjiLive");

    // 1. Both players join global ELO matchmaking queue
    const q1Res = await apiFetch("/v1/matchmaking/join", {
      method: "POST",
      headers: { Authorization: `Bearer ${p1.token}` },
    });
    const q1 = (await q1Res.json()) as { status: string };
    expect(q1.status).toBe("queued");

    const q2Res = await apiFetch("/v1/matchmaking/join", {
      method: "POST",
      headers: { Authorization: `Bearer ${p2.token}` },
    });
    const q2 = (await q2Res.json()) as { status: string; roomId: string; matchSeed: string; isGhost: boolean };
    expect(q2.status).toBe("matched");
    expect(q2.isGhost).toBe(false);

    const poll1Res = await apiFetch("/v1/matchmaking/poll", {
      headers: { Authorization: `Bearer ${p1.token}` },
    });
    const poll1 = (await poll1Res.json()) as { status: string; roomId: string; matchSeed: string };
    expect(poll1.status).toBe("matched");
    expect(poll1.roomId).toBe(q2.roomId);
    expect(poll1.matchSeed).toBe(q2.matchSeed);

    // 2. Both players connect over live WebSockets to the MatchRoomDO
    const wsRes1 = await apiFetch(`/v1/rooms/${q2.roomId}/ws?token=${encodeURIComponent(p1.token)}`, {
      headers: { Upgrade: "websocket" },
    });
    expect(wsRes1.status).toBe(101);
    const ws1 = wsRes1.webSocket!;
    const col1 = createWsCollector(ws1);

    const wsRes2 = await apiFetch(`/v1/rooms/${q2.roomId}/ws?token=${encodeURIComponent(p2.token)}`, {
      headers: { Upgrade: "websocket" },
    });
    expect(wsRes2.status).toBe(101);
    const ws2 = wsRes2.webSocket!;
    const col2 = createWsCollector(ws2);

    const start1 = await col1.waitFor("MATCH_START");
    const start2 = await col2.waitFor("MATCH_START");
    expect(start1.matchSeed).toBe(start2.matchSeed);
    expect(start1.trayPieces).toEqual(start2.trayPieces); // 100% Same-Seed Guarantee!

    // 3. Player 1 places Piece 0 at (0, 0) -> receives MOVE_ACK & Player 2 receives live OPPONENT_STATE
    ws1.send(JSON.stringify({ type: "MOVE", trayIndex: 0, pieceSlot: 0, row: 0, col: 0 }));
    const ack1 = await col1.waitFor("MOVE_ACK");
    expect(ack1.accepted).toBe(true);
    expect(ack1.score).toBeGreaterThan(0);

    const oppStateForP2 = await col2.waitFor("OPPONENT_STATE");
    expect(oppStateForP2.score).toBe(ack1.score);
    expect(oppStateForP2.miniGridHex).toHaveLength(21);

    // 4. Seed P1's board inside MatchRoomDO to trigger a guaranteed 2-unit combo -> Cracked Stone Attack hits P2!
    const roomStub = typedEnv.MATCH_ROOM_DO.get(typedEnv.MATCH_ROOM_DO.idFromName(q2.roomId));
    await runInDurableObject(roomStub, async (_inst, state) => {
      const p1Row = state.storage.sql.exec<{ v: string }>("SELECT v FROM room_kv WHERE k = 'p1'").one();
      const p1Rec = JSON.parse(p1Row.v) as {
        gridCells: number[];
        trayIndex: number;
        trayPieces: (number | null)[];
      };
      const eng = new BlockGridEngine(9);
      const dot = PIECE_LIBRARY[0];
      // Fill top-left 3x3 except (0,2) and fill row 0 cols 3..8
      for (let r = 0; r < 3; r++) {
        for (let c = 0; c < 3; c++) {
          if (!(r === 0 && c === 2)) eng.placePiece(dot, r, c);
        }
      }
      for (let c = 3; c < 9; c++) eng.placePiece(dot, 0, c);
      p1Rec.gridCells = eng.exportCells();
      p1Rec.trayIndex = 7;
      p1Rec.trayPieces = [0, 1, 2]; // slot 0 = single dot
      state.storage.sql.exec("UPDATE room_kv SET v = ? WHERE k = 'p1'", JSON.stringify(p1Rec));
    });

    ws1.send(JSON.stringify({ type: "MOVE", trayIndex: 7, pieceSlot: 0, row: 0, col: 2 }));
    const comboAck = await col1.waitFor("MOVE_ACK");
    expect(comboAck.accepted).toBe(true);
    expect(comboAck.attackStonesSent).toBe(1);

    const stoneHit = await col2.waitFor("ATTACK_CRACKED_STONE");
    expect(stoneHit.count).toBe(1);
    expect(stoneHit.cells).toHaveLength(1);
    expect(stoneHit.grid.filter((v) => v === 2).length).toBeGreaterThanOrEqual(1);

    // 5. Quick Emote routing
    ws1.send(JSON.stringify({ type: "EMOTE", emote: "fire" }));
    const emoteMsg = await col2.waitFor("EMOTE");
    expect(emoteMsg.emote).toBe("fire");

    // 6. Finish match -> verify MATCH_END, D1 ELO delta, Win Chest drop, and Ghost Replay capture
    ws1.send(JSON.stringify({ type: "FINISH_NOW" }));
    const end1 = await col1.waitFor("MATCH_END");
    const end2 = await col2.waitFor("MATCH_END");
    expect(end1.winnerId).toBe(p1.profile.user.id);
    expect(end1.eloDelta).toBeGreaterThan(0);
    expect(end1.newWinStreak).toBe(1);
    expect(end1.chestDrop).not.toBeNull();
    expect(end2.eloDelta).toBeLessThan(0);

    // Verify D1 persistence + Leaderboard rank update
    const lbRes = await apiFetch("/v1/leaderboard", { headers: { Authorization: `Bearer ${p1.token}` } });
    const lb = (await lbRes.json()) as { entries: Array<{ userId: string; eloRating: number }> };
    const p1Entry = lb.entries.find((e) => e.userId === p1.profile.user.id);
    expect(p1Entry?.eloRating).toBe(end1.newElo);

    // 7. 1-Tap Rematch negotiation on the exact same WebSockets!
    ws1.send(JSON.stringify({ type: "REQUEST_REMATCH" }));
    const rmStatus = await col2.waitFor("REMATCH_STATUS");
    expect(rmStatus.requestedByUserIds).toContain(p1.profile.user.id);

    ws2.send(JSON.stringify({ type: "REQUEST_REMATCH" }));
    const rmStart1 = await col1.waitFor("REMATCH_STARTED");
    const rmStart2 = await col2.waitFor("REMATCH_STARTED");
    expect(rmStart1.matchSeed).toBe(rmStart2.matchSeed);
    expect(rmStart1.matchSeed).not.toBe(start1.matchSeed);

    // 8. Verify SQLite durability across Durable Object eviction
    await evictDurableObject(roomStub, { webSockets: "hibernate" });
    await runInDurableObject(roomStub, async (_inst, state) => {
      const saved = state.storage.sql.exec<{ v: string }>("SELECT v FROM room_kv WHERE k = 'room'").one();
      const parsed = JSON.parse(saved.v) as { matchNumber: number; matchSeed: string };
      expect(parsed.matchNumber).toBe(2);
      expect(parsed.matchSeed).toBe(rmStart1.matchSeed);
    });

    ws1.close();
    ws2.close();
  });

  it("supports 6-character Private Friend Rooms and automatic 5s Ghost Replay fallback", async () => {
    // Part A: Private Friend Room
    const host = await createGuest("FriendHost");
    const guest = await createGuest("FriendGuest");

    const createRes = await apiFetch("/v1/rooms/create", {
      method: "POST",
      headers: { Authorization: `Bearer ${host.token}` },
    });
    expect(createRes.status).toBe(201);
    const created = (await createRes.json()) as { roomCode: string; roomId: string; matchSeed: string; status: string };
    expect(created.roomCode).toMatch(/^[A-Z2-9]{3}-[A-Z2-9]{3}$/);
    expect(created.status).toBe("waiting");

    const joinRes = await apiFetch("/v1/rooms/join", {
      method: "POST",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${guest.token}` },
      body: JSON.stringify({ roomCode: created.roomCode.replace("-", "") }), // works with or without dash!
    });
    expect(joinRes.status).toBe(200);
    const joined = (await joinRes.json()) as { roomId: string; matchSeed: string; status: string };
    expect(joined.roomId).toBe(created.roomId);
    expect(joined.matchSeed).toBe(created.matchSeed);
    expect(joined.status).toBe("matched");

    // Part B: 5-Second Automatic Ghost Replay Fallback (zero dead lobbies!)
    const soloOnline = await createGuest("MidnightPlayer");
    await apiFetch("/v1/matchmaking/join", {
      method: "POST",
      headers: { Authorization: `Bearer ${soloOnline.token}` },
    });

    const ghostPollRes = await apiFetch("/v1/matchmaking/poll?forceGhost=1", {
      headers: { Authorization: `Bearer ${soloOnline.token}` },
    });
    const ghostMatch = (await ghostPollRes.json()) as {
      status: string;
      roomId: string;
      isGhost: boolean;
      opponent: { displayName: string; isGhost: boolean };
    };
    expect(ghostMatch.status).toBe("matched");
    expect(ghostMatch.isGhost).toBe(true);
    expect(ghostMatch.opponent.isGhost).toBe(true);

    // Connect single human to Ghost room -> MATCH_START fires immediately!
    const wsRes = await apiFetch(`/v1/rooms/${ghostMatch.roomId}/ws?token=${encodeURIComponent(soloOnline.token)}`, {
      headers: { Upgrade: "websocket" },
    });
    expect(wsRes.status).toBe(101);
    const ws = wsRes.webSocket!;
    const col = createWsCollector(ws);

    const startMsg = await col.waitFor("MATCH_START");
    expect(startMsg.opponent.isGhost).toBe(true);

    // Trigger DO Alarm cleanly to verify Ghost Replay alarm handler runs without throwing
    const ghostRoomStub = typedEnv.MATCH_ROOM_DO.get(typedEnv.MATCH_ROOM_DO.idFromName(ghostMatch.roomId));
    const ran = await runDurableObjectAlarm(ghostRoomStub);
    expect(ran).toBe(true);

    ws.close();
  });
});
