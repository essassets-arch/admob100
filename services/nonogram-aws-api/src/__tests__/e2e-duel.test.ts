import { afterAll, beforeAll, describe, expect, it } from "vitest";
import WebSocket from "ws";
import { buildApp, type BuiltServer } from "../app.js";
import { deduceLineForcedCells, type CellMark, type PublicPuzzlePayload } from "../engine/nonogramEngine.js";

/** Pure client-side zero-guess solver using ONLY server-sent clues (never peeks at server solution!). */
function solveFromCluesOnly(puzzle: PublicPuzzlePayload): number[][] {
  const n = puzzle.size;
  const board: CellMark[][] = Array.from({ length: n }, () => Array.from({ length: n }, () => 0 as CellMark));
  let changed = true;
  let guard = 0;
  while (changed && guard < n * n + 8) {
    changed = false;
    guard++;
    for (let r = 0; r < n; r++) {
      const res = deduceLineForcedCells(puzzle.rowClues[r], board[r]);
      for (let c = 0; c < n; c++) {
        if (board[r][c] === 0 && res.forced[c] !== 0) {
          board[r][c] = res.forced[c];
          changed = true;
        }
      }
    }
    for (let c = 0; c < n; c++) {
      const col = board.map((row) => row[c]);
      const res = deduceLineForcedCells(puzzle.colClues[c], col);
      for (let r = 0; r < n; r++) {
        if (board[r][c] === 0 && res.forced[r] !== 0) {
          board[r][c] = res.forced[r];
          changed = true;
        }
      }
    }
  }
  return board.map((row) => row.map((v) => (v === 1 ? 1 : 0)));
}

function waitForMessage<T extends { type: string }>(
  ws: WebSocket,
  expectedType: string,
  buffer: Array<Record<string, unknown>>,
): Promise<T> {
  const existingIdx = buffer.findIndex((m) => m.type === expectedType);
  if (existingIdx >= 0) {
    return Promise.resolve(buffer.splice(existingIdx, 1)[0] as T);
  }
  return new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error(`Timeout waiting for WS message ${expectedType}`)), 6000);
    const onMsg = (raw: WebSocket.RawData) => {
      const parsed = JSON.parse(raw.toString()) as Record<string, unknown>;
      if (parsed.type === expectedType) {
        clearTimeout(timer);
        ws.off("message", onMsg);
        resolve(parsed as T);
      } else {
        buffer.push(parsed);
      }
    };
    ws.on("message", onMsg);
  });
}

describe("InkClash AWS API — Auth, Security, Merit Economy, Daily UTC & Live 2-Player WebSocket Race E2E", () => {
  let srv: BuiltServer;
  let baseUrl: string;
  let wsBaseUrl: string;

  beforeAll(async () => {
    srv = await buildApp({
      NODE_ENV: "test",
      ALLOW_DEV_OAUTH_TOKENS: "true",
      JWT_SECRET: "test-inkclash-super-secure-secret-key-at-least-32-bytes",
    });
    const addr = await srv.app.listen({ port: 0, host: "127.0.0.1" });
    baseUrl = addr;
    wsBaseUrl = addr.replace("http://", "ws://");
  });

  afterAll(async () => {
    await srv.app.close();
  });

  it("exposes health, readiness, and LiveOps bootstrap config", async () => {
    const health = await fetch(`${baseUrl}/health`).then((r) => r.json());
    expect(health.status).toBe("ok");
    expect(health.duelCoordinator).toBe("memory");

    const ready = await fetch(`${baseUrl}/ready`).then((r) => r.json());
    expect(ready.status).toBe("ready");
    expect(ready.dependencies.duelCoordinator).toBe("memory");

    const boot = await fetch(`${baseUrl}/v1/liveops/bootstrap`).then((r) => r.json());
    expect(boot.brandName).toBe("InkClash");
    expect(boot.featureFlags.zeroBannerActiveGameplay).toBe(true);
    expect(boot.featureFlags.meritOnlyCharacters).toBe(true);
  });

  it("blocks unauthenticated requests, forged OAuth tokens, and mass-assignment fields", async () => {
    const unauth = await fetch(`${baseUrl}/v1/profile/me`);
    expect(unauth.status).toBe(401);

    const forged = await fetch(`${baseUrl}/v1/auth/google`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ idToken: "forged.jwt.signature" }),
    });
    expect(forged.status).toBe(401);

    // Mass assignment attempt rejected by strict Zod schema
    const massAssign = await fetch(`${baseUrl}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ displayName: "Hacker", role: "ADMIN", playerLevel: 999 }),
    });
    expect(massAssign.status).toBe(400);
  });

  it("supports Guest -> Google atomic merge, Refresh rotation, and Reuse Family Revocation", async () => {
    const guest = await fetch(`${baseUrl}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "device-merge-test-01", displayName: "KitsuneGuest", countryCode: "IN" }),
    }).then((r) => r.json());
    expect(guest.accessToken).toBeTruthy();

    // Atomic upgrade to Google preserves exact same userId!
    const merged = await fetch(`${baseUrl}/v1/auth/google`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${guest.accessToken}`,
      },
      body: JSON.stringify({ idToken: "dev-google:sub-emperor-001", displayName: "EmperorAarav" }),
    }).then((r) => r.json());
    expect(merged.userId).toBe(guest.userId);
    expect(merged.provider).toBe("google");

    // Rotate refresh token once -> succeeds
    const rotated = await fetch(`${baseUrl}/v1/auth/refresh`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ refreshToken: merged.refreshToken }),
    });
    expect(rotated.status).toBe(200);
    const rotatedJson = await rotated.json();

    // Replaying the already-used refresh token triggers reuse detection AND revokes the new token in the family!
    const replay = await fetch(`${baseUrl}/v1/auth/refresh`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ refreshToken: merged.refreshToken }),
    });
    expect(replay.status).toBe(401);

    const familyRevoked = await fetch(`${baseUrl}/v1/auth/refresh`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ refreshToken: rotatedJson.refreshToken }),
    });
    expect(familyRevoked.status).toBe(401);
  });

  it("enforces Level-Gated Character Unlocks (zero pay-to-win), UTC Daily Idempotency & Offline Saga Sync", async () => {
    const auth = await fetch(`${baseUrl}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "device-merit-02", displayName: "SkillPlayer", countryCode: "IN" }),
    }).then((r) => r.json());

    const headers = { "Content-Type": "application/json", Authorization: `Bearer ${auth.accessToken}` };

    // Even if user gets huge coins, Level 1 CANNOT unlock Level 100 Emperor Ryu!
    await srv.store.appendWalletEntry(auth.userId, "coins", 99999, "test_grant", "test-whale-grant");
    const blockedLv = await fetch(`${baseUrl}/v1/characters/unlock`, {
      method: "POST",
      headers,
      body: JSON.stringify({ characterId: "char_18_emperor_ryu" }),
    });
    expect(blockedLv.status).toBe(403);

    // Cannot equip a locked character
    const blockedEquip = await fetch(`${baseUrl}/v1/characters/equip`, {
      method: "POST",
      headers,
      body: JSON.stringify({ characterId: "char_18_emperor_ryu" }),
    });
    expect(blockedEquip.status).toBe(403);

    // Sync offline Saga levels -> levels player up to Lv 3+ cleanly!
    const syncRes = await fetch(`${baseUrl}/v1/saga/sync`, {
      method: "POST",
      headers,
      body: JSON.stringify({
        runs: [
          { levelNumber: 1, stars: 3, solveTimeMs: 14200, mistakes: 0 },
          { levelNumber: 2, stars: 3, solveTimeMs: 16100, mistakes: 0 },
          { levelNumber: 3, stars: 3, solveTimeMs: 18500, mistakes: 1 },
          { levelNumber: 4, stars: 3, solveTimeMs: 19200, mistakes: 0 },
          { levelNumber: 5, stars: 3, solveTimeMs: 22000, mistakes: 0 },
        ],
      }),
    }).then((r) => r.json());
    expect(syncRes.playerLevel).toBeGreaterThanOrEqual(3);

    // Now Level 3 Mochi Tanuki unlocks cleanly & can be equipped!
    const unlockOk = await fetch(`${baseUrl}/v1/characters/unlock`, {
      method: "POST",
      headers,
      body: JSON.stringify({ characterId: "char_02_mochi_tanuki" }),
    });
    expect(unlockOk.status).toBe(200);

    const equipOk = await fetch(`${baseUrl}/v1/characters/equip`, {
      method: "POST",
      headers,
      body: JSON.stringify({ characterId: "char_02_mochi_tanuki" }),
    });
    expect(equipOk.status).toBe(200);

    // Daily UTC Reward Claim: 1st succeeds, 2nd on same UTC day returns 409!
    const daily1 = await fetch(`${baseUrl}/v1/daily/claim`, {
      method: "POST",
      headers,
      body: JSON.stringify({ doubledViaRewardedAd: true }),
    });
    expect(daily1.status).toBe(200);
    const daily1Json = await daily1.json();
    expect(daily1Json.coinsAwarded).toBe(240);

    const daily2 = await fetch(`${baseUrl}/v1/daily/claim`, {
      method: "POST",
      headers,
      body: JSON.stringify({ doubledViaRewardedAd: false }),
    });
    expect(daily2.status).toBe(409);

    // DPDP/GDPR Data Export & Erasure
    const exp = await fetch(`${baseUrl}/v1/auth/export`, { headers });
    expect(exp.status).toBe(200);
    const del = await fetch(`${baseUrl}/v1/auth/account`, { method: "DELETE", headers });
    expect(del.status).toBe(200);
    const afterErase = await fetch(`${baseUrl}/v1/profile/me`, { headers });
    expect(afterErase.status).toBe(401);

    // Erased account token MUST also be rejected on WebSocket /v1/ws/duel immediately!
    const deadWsClose = await new Promise<number>((resolve) => {
      const deadWs = new WebSocket(`${wsBaseUrl}/v1/ws/duel?token=${encodeURIComponent(auth.accessToken)}`);
      deadWs.on("close", (code) => resolve(code));
    });
    expect(deadWsClose).toBe(4001);
  });

  it("runs a real 2-client WebSocket Room Code (INK-XXXX) First-to-Solve live PvP race & updates Global Leaderboards", async () => {
    const p1 = await fetch(`${baseUrl}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "pvp-player-a", displayName: "SpeedMasterA", countryCode: "IN" }),
    }).then((r) => r.json());

    const p2 = await fetch(`${baseUrl}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "pvp-player-b", displayName: "RivalNinjaB", countryCode: "JP" }),
    }).then((r) => r.json());

    const ws1 = new WebSocket(`${wsBaseUrl}/v1/ws/duel?token=${encodeURIComponent(p1.accessToken)}`);
    const ws2 = new WebSocket(`${wsBaseUrl}/v1/ws/duel?token=${encodeURIComponent(p2.accessToken)}`);
    const buf1: Array<Record<string, unknown>> = [];
    const buf2: Array<Record<string, unknown>> = [];

    await Promise.all([
      waitForMessage(ws1, "WS_READY", buf1),
      waitForMessage(ws2, "WS_READY", buf2),
    ]);

    // Player A creates private room code
    ws1.send(JSON.stringify({ type: "CREATE_ROOM", boardSize: 5 }));
    const created = await waitForMessage<{ type: string; roomId: string; roomCode: string }>(ws1, "ROOM_CREATED", buf1);
    expect(created.roomCode).toMatch(/^INK-[A-Z2-9]{4}$/);

    // Player B joins with the exact code!
    ws2.send(JSON.stringify({ type: "JOIN_ROOM", code: created.roomCode }));
    const [found1, found2] = await Promise.all([
      waitForMessage<{ type: string; roomId: string; opponentType: string; puzzle: PublicPuzzlePayload }>(ws1, "MATCH_FOUND", buf1),
      waitForMessage<{ type: string; roomId: string; opponentType: string; puzzle: PublicPuzzlePayload }>(ws2, "MATCH_FOUND", buf2),
    ]);

    expect(found1.roomId).toBe(found2.roomId);
    expect(found1.opponentType).toBe("live_human");
    // Anti-cheat check: server NEVER sends solution matrix to clients!
    expect("solution" in (found1.puzzle as unknown as Record<string, unknown>)).toBe(false);

    // Live Battle Emote Relay
    ws1.send(JSON.stringify({ type: "EMOTE", roomId: found1.roomId, emoteId: "FAST" }));
    const emoteMsg = await waitForMessage<{ type: string; emoteId: string; fromUserId: string }>(ws2, "RIVAL_EMOTE", buf2);
    expect(emoteMsg.emoteId).toBe("FAST");
    expect(emoteMsg.fromUserId).toBe(p1.userId);

    // Player A deduces the solution from clues ONLY and submits live moves!
    const deduced = solveFromCluesOnly(found1.puzzle);
    for (let r = 0; r < found1.puzzle.size; r++) {
      for (let c = 0; c < found1.puzzle.size; c++) {
        if (deduced[r][c] === 1) {
          ws1.send(JSON.stringify({ type: "CELL_MOVE", roomId: found1.roomId, row: r, col: c, isFill: true }));
        }
      }
    }

    // Player B receives real-time RIVAL_UPDATE and BOTH receive authoritative MATCH_RESULT
    const [rivalUpdate, res1, res2] = await Promise.all([
      waitForMessage<{ type: string; progressPct: number; miniGridBitmask: string }>(ws2, "RIVAL_UPDATE", buf2),
      waitForMessage<{ type: string; won: boolean; winnerUserId: string; eloDelta: number; bsi: { bsiScore: number } }>(ws1, "MATCH_RESULT", buf1),
      waitForMessage<{ type: string; won: boolean; winnerUserId: string; eloDelta: number }>(ws2, "MATCH_RESULT", buf2),
    ]);

    expect(rivalUpdate.progressPct).toBeGreaterThan(0);
    expect(rivalUpdate.miniGridBitmask.length).toBe(25);
    expect(res1.won).toBe(true);
    expect(res1.winnerUserId).toBe(p1.userId);
    expect(res1.eloDelta).toBeGreaterThan(0);
    expect(res1.bsi.bsiScore).toBeGreaterThanOrEqual(55);
    expect(res2.won).toBe(false);
    expect(res2.eloDelta).toBeLessThan(0);

    // Global Leaderboard API returns bounded sorted results including SpeedMasterA
    const lb = await fetch(`${baseUrl}/v1/leaderboards?tab=bsi&limit=20`).then((r) => r.json());
    expect(lb.items.length).toBeLessThanOrEqual(20);
    expect(lb.items.some((row: { userId: string }) => row.userId === p1.userId)).toBe(true);

    // Pagination boundary validation rejects limit > 50
    const badLimit = await fetch(`${baseUrl}/v1/leaderboards?tab=elo&limit=500`);
    expect(badLimit.status).toBe(400);

    // Transparent Verified Ghost Fallback check
    ws2.send(JSON.stringify({ type: "REQUEST_GHOST_FALLBACK", boardSize: 5 }));
    const ghostMatch = await waitForMessage<{ type: string; opponentType: string; opponentLabel: string }>(ws2, "MATCH_FOUND", buf2);
    expect(ghostMatch.opponentType).toBe("verified_ghost");
    expect(ghostMatch.opponentLabel).toContain("Verified Speed Ghost");

    ws1.close();
    ws2.close();
  });

  it("matches two players via ELO JOIN_QUEUE, returns boardSnapshot in MOVE_ACK, and resolves FORFEIT cleanly", async () => {
    const q1 = await fetch(`${baseUrl}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "queue-player-1", displayName: "QueueAlpha", countryCode: "IN" }),
    }).then((r) => r.json());
    const q2 = await fetch(`${baseUrl}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "queue-player-2", displayName: "QueueBeta", countryCode: "US" }),
    }).then((r) => r.json());

    const ws1 = new WebSocket(`${wsBaseUrl}/v1/ws/duel?token=${encodeURIComponent(q1.accessToken)}`);
    const ws2 = new WebSocket(`${wsBaseUrl}/v1/ws/duel?token=${encodeURIComponent(q2.accessToken)}`);
    const b1: Array<Record<string, unknown>> = [];
    const b2: Array<Record<string, unknown>> = [];
    await Promise.all([waitForMessage(ws1, "WS_READY", b1), waitForMessage(ws2, "WS_READY", b2)]);

    ws1.send(JSON.stringify({ type: "JOIN_QUEUE", boardSize: 5 }));
    await waitForMessage(ws1, "QUEUE_JOINED", b1);

    ws2.send(JSON.stringify({ type: "JOIN_QUEUE", boardSize: 5 }));
    const [m1, m2] = await Promise.all([
      waitForMessage<{ type: string; roomId: string; opponentType: string; puzzle: PublicPuzzlePayload }>(ws1, "MATCH_FOUND", b1),
      waitForMessage<{ type: string; roomId: string; opponentType: string; puzzle: PublicPuzzlePayload }>(ws2, "MATCH_FOUND", b2),
    ]);
    expect(m1.roomId).toBe(m2.roomId);
    expect(m1.opponentType).toBe("live_human");
    expect(m1.puzzle.rowCluesSerialized.length).toBe(5);

    ws1.send(JSON.stringify({ type: "CELL_MOVE", roomId: m1.roomId, row: 0, col: 0, isFill: true }));
    const ack = await waitForMessage<{ type: string; accepted: boolean; boardSnapshot: string }>(ws1, "MOVE_ACK", b1);
    expect(ack.accepted).toBe(true);
    expect(ack.boardSnapshot.length).toBe(25);

    ws2.send(JSON.stringify({ type: "FORFEIT", roomId: m2.roomId }));
    const [r1, r2] = await Promise.all([
      waitForMessage<{ type: string; won: boolean; winnerUserId: string; bsi: { bsiScore: number; speedBadge: string } }>(ws1, "MATCH_RESULT", b1),
      waitForMessage<{ type: string; won: boolean; winnerUserId: string; bsi: { bsiScore: number; speedBadge: string } }>(ws2, "MATCH_RESULT", b2),
    ]);
    expect(r1.won).toBe(true);
    expect(r1.winnerUserId).toBe(q1.userId);
    expect(r2.won).toBe(false);

    // Anti-exploit: forfeit before 100% solve must NEVER inflate Brain Speed Index on either profile!
    const p1Me = await fetch(`${baseUrl}/v1/profile/me`, {
      headers: { Authorization: `Bearer ${q1.accessToken}` },
    }).then((r) => r.json());
    const p2Me = await fetch(`${baseUrl}/v1/profile/me`, {
      headers: { Authorization: `Bearer ${q2.accessToken}` },
    }).then((r) => r.json());
    expect(p1Me.brainSpeedIndex).toBe(100);
    expect(p2Me.brainSpeedIndex).toBe(100);
    expect(p1Me.welcomeChestClaimed).toBe(false);

    // Authoritative idempotent Win Chests: welcome chest once, earned win chest once, unearned rejected!
    const welcome1 = await fetch(`${baseUrl}/v1/chests/claim`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${q1.accessToken}` },
      body: JSON.stringify({ chestType: "welcome" }),
    });
    expect(welcome1.status).toBe(200);
    const welcome1Body = await welcome1.json();
    expect(welcome1Body.coinsAwarded).toBe(120);

    const welcomeDup = await fetch(`${baseUrl}/v1/chests/claim`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${q1.accessToken}` },
      body: JSON.stringify({ chestType: "welcome" }),
    });
    expect(welcomeDup.status).toBe(409);

    const unearnedWin = await fetch(`${baseUrl}/v1/chests/claim`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${q2.accessToken}` },
      body: JSON.stringify({ chestType: "win", winNumber: 1 }),
    });
    expect(unearnedWin.status).toBe(403);

    const earnedWin = await fetch(`${baseUrl}/v1/chests/claim`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Authorization: `Bearer ${q1.accessToken}` },
      body: JSON.stringify({ chestType: "win", winNumber: 1 }),
    });
    expect(earnedWin.status).toBe(200);
    const earnedWinBody = await earnedWin.json();
    expect(earnedWinBody.rarity).toBe("bronze");
    expect(earnedWinBody.playerLevel).toBeGreaterThanOrEqual(2);

    ws1.close();
    ws2.close();
  });

  it("persists idempotent POST /v1/hints/consume across /v1/profile/me reloads and rejects 400 INSUFFICIENT_HINTS at 0", async () => {
    const auth = await fetch(`${baseUrl}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "hints-persist-01", displayName: "HintMaster", countryCode: "IN" }),
    }).then((r) => r.json());

    const headers = { "Content-Type": "application/json", Authorization: `Bearer ${auth.accessToken}` };

    // Starts with 3 starter hints
    const meStart = await fetch(`${baseUrl}/v1/profile/me`, { headers }).then((r) => r.json());
    expect(meStart.balances.hints).toBe(3);

    // Rejects mass-assignment / malformed body
    const badReq = await fetch(`${baseUrl}/v1/hints/consume`, {
      method: "POST",
      headers,
      body: JSON.stringify({ idempotencyKey: "k1234", amount: 99 }),
    });
    expect(badReq.status).toBe(400);

    // 1st consume succeeds (3 -> 2)
    const c1 = await fetch(`${baseUrl}/v1/hints/consume`, {
      method: "POST",
      headers,
      body: JSON.stringify({ idempotencyKey: "hint-run-001", matchId: "room-abc" }),
    });
    expect(c1.status).toBe(200);
    const c1Json = await c1.json();
    expect(c1Json.applied).toBe(true);
    expect(c1Json.hintsRemaining).toBe(2);

    // Retry with identical idempotencyKey returns 200 applied:false and does NOT double-deduct!
    const c1Retry = await fetch(`${baseUrl}/v1/hints/consume`, {
      method: "POST",
      headers,
      body: JSON.stringify({ idempotencyKey: "hint-run-001", matchId: "room-abc" }),
    });
    expect(c1Retry.status).toBe(200);
    const c1RetryJson = await c1Retry.json();
    expect(c1RetryJson.applied).toBe(false);
    expect(c1RetryJson.hintsRemaining).toBe(2);

    // Consume remaining 2 hints (2 -> 1 -> 0)
    const c2 = await fetch(`${baseUrl}/v1/hints/consume`, {
      method: "POST",
      headers,
      body: JSON.stringify({ idempotencyKey: "hint-run-002" }),
    }).then((r) => r.json());
    expect(c2.hintsRemaining).toBe(1);

    const c3 = await fetch(`${baseUrl}/v1/hints/consume`, {
      method: "POST",
      headers,
      body: JSON.stringify({ idempotencyKey: "hint-run-003" }),
    }).then((r) => r.json());
    expect(c3.hintsRemaining).toBe(0);

    // Retry of already-applied key still returns 200 idempotently even at 0 balance!
    const c3Retry = await fetch(`${baseUrl}/v1/hints/consume`, {
      method: "POST",
      headers,
      body: JSON.stringify({ idempotencyKey: "hint-run-003" }),
    });
    expect(c3Retry.status).toBe(200);
    expect((await c3Retry.json()).hintsRemaining).toBe(0);

    // New key at 0 balance is strictly rejected with 400 INSUFFICIENT_HINTS!
    const c4Empty = await fetch(`${baseUrl}/v1/hints/consume`, {
      method: "POST",
      headers,
      body: JSON.stringify({ idempotencyKey: "hint-run-004" }),
    });
    expect(c4Empty.status).toBe(400);
    const c4Json = await c4Empty.json();
    expect(c4Json.code).toBe("INSUFFICIENT_HINTS");

    // Reloading /v1/profile/me reflects exact persisted 0 hints!
    const meAfter = await fetch(`${baseUrl}/v1/profile/me`, { headers }).then((r) => r.json());
    expect(meAfter.balances.hints).toBe(0);
  });
});
