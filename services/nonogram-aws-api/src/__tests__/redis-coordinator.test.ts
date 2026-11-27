import { afterAll, beforeAll, describe, expect, it } from "vitest";
import WebSocket from "ws";
import { buildApp, type BuiltServer } from "../app.js";
import { deduceLineForcedCells, type CellMark, type PublicPuzzlePayload } from "../engine/nonogramEngine.js";
import {
  allowedEloDiffForWait,
  RedisDuelCoordinator,
  type IRedisCommandClient,
  type IRedisSubClient,
  type SharedRoomRecord,
} from "../modules/duel/duelCoordinator.js";
import { InkClashStore } from "../store/dataStore.js";

/**
 * Faithful in-process Redis/Valkey broker simulating a shared ElastiCache instance
 * connected to TWO independent ECS Fargate API tasks (Node 1 & Node 2).
 * Executes the exact Redis command & atomic Lua semantics used by `RedisDuelCoordinator`.
 */
class SimulatedValkeyBroker {
  private readonly kv = new Map<string, string>();
  private readonly zsets = new Map<string, Map<string, number>>();
  private readonly hashes = new Map<string, Map<string, string>>();
  private readonly subscribers = new Map<string, Set<(channel: string, msg: string) => void>>();

  createClientPair(): { pub: IRedisCommandClient; sub: IRedisSubClient } {
    const subListeners: Array<(channel: string, msg: string) => void> = [];
    const subChannels = new Set<string>();

    const sub: IRedisSubClient = {
      subscribe: async (channel: string) => {
        subChannels.add(channel);
        let set = this.subscribers.get(channel);
        if (!set) {
          set = new Set();
          this.subscribers.set(channel, set);
        }
        for (const fn of subListeners) set.add(fn);
        return set.size;
      },
      unsubscribe: async (channel: string) => {
        subChannels.delete(channel);
        const set = this.subscribers.get(channel);
        if (set) {
          for (const fn of subListeners) set.delete(fn);
        }
        return 0;
      },
      on: (_event, listener) => {
        subListeners.push(listener);
        for (const ch of subChannels) {
          let set = this.subscribers.get(ch);
          if (!set) {
            set = new Set();
            this.subscribers.set(ch, set);
          }
          set.add(listener);
        }
      },
      quit: async () => {
        for (const ch of subChannels) {
          const set = this.subscribers.get(ch);
          if (set) {
            for (const fn of subListeners) set.delete(fn);
          }
        }
        subChannels.clear();
        return "OK";
      },
    };

    const pub: IRedisCommandClient = {
      get: async (key: string) => this.kv.get(key) ?? null,
      set: async (key: string, value: string, ...args: Array<string | number>) => {
        const hasNx = args.some((a) => String(a).toUpperCase() === "NX");
        if (hasNx && this.kv.has(key)) return null;
        this.kv.set(key, value);
        return "OK";
      },
      del: async (...keys: string[]) => {
        let count = 0;
        for (const k of keys) {
          if (this.kv.delete(k)) count++;
        }
        return count;
      },
      zrem: async (key: string, ...members: string[]) => {
        const z = this.zsets.get(key);
        if (!z) return 0;
        let n = 0;
        for (const m of members) if (z.delete(m)) n++;
        return n;
      },
      hdel: async (key: string, ...fields: string[]) => {
        const h = this.hashes.get(key);
        if (!h) return 0;
        let n = 0;
        for (const f of fields) if (h.delete(f)) n++;
        return n;
      },
      publish: async (channel: string, message: string) => {
        const set = this.subscribers.get(channel);
        if (!set) return 0;
        // Deliver asynchronously like real Redis TCP Pub/Sub
        const listeners = [...set];
        queueMicrotask(() => {
          for (const fn of listeners) fn(channel, message);
        });
        return listeners.length;
      },
      eval: async (script: string, numkeys: number, ...args: Array<string | number>) => {
        // Dispatch exact atomic Lua behavior matching RedisDuelCoordinator scripts
        if (script.includes("ZRANGEBYSCORE")) {
          const zkey = String(args[0]);
          const hkey = String(args[1]);
          const userId = String(args[2]);
          const elo = Number(args[3]);
          const nowMs = Number(args[4]);
          const entryJson = String(args[5]);
          const maxStaleMs = Number(args[6]);

          let z = this.zsets.get(zkey);
          if (!z) {
            z = new Map();
            this.zsets.set(zkey, z);
          }
          let h = this.hashes.get(hkey);
          if (!h) {
            h = new Map();
            this.hashes.set(hkey, h);
          }

          z.delete(userId);
          h.delete(userId);

          let bestId: string | null = null;
          let bestRaw: string | null = null;
          let bestDiff = 999999;

          for (const [candId, candScore] of [...z.entries()]) {
            if (candScore < elo - 1200 || candScore > elo + 1200) continue;
            if (candId === userId) continue;
            const raw = h.get(candId);
            if (!raw) {
              z.delete(candId);
              continue;
            }
            const cand = JSON.parse(raw) as { joinedAt: number; elo: number };
            if (nowMs - cand.joinedAt > maxStaleMs) {
              z.delete(candId);
              h.delete(candId);
              continue;
            }
            const waitSec = Math.max(0, (nowMs - cand.joinedAt) / 1000);
            const allowed = allowedEloDiffForWait(waitSec);
            const diff = Math.abs(cand.elo - elo);
            if (diff <= allowed && diff < bestDiff) {
              bestDiff = diff;
              bestId = candId;
              bestRaw = raw;
            }
          }

          if (bestId !== null && bestRaw !== null) {
            z.delete(bestId);
            h.delete(bestId);
            return bestRaw;
          }

          z.set(userId, elo);
          h.set(userId, entryJson);
          return null;
        }

        if (script.includes("OK:JOINED:")) {
          const codeKey = String(args[0]);
          const roomPrefix = String(args[1]);
          const guestJson = String(args[2]);
          const guestUserId = String(args[3]);
          const startedAtMs = Number(args[4]);

          const roomId = this.kv.get(codeKey);
          if (!roomId) return "ERR:ROOM_NOT_FOUND";
          const roomKey = `${roomPrefix}${roomId}`;
          const roomRaw = this.kv.get(roomKey);
          if (!roomRaw) return "ERR:ROOM_NOT_FOUND";

          const room = JSON.parse(roomRaw) as SharedRoomRecord;
          if (room.host.userId === guestUserId || room.guest?.userId === guestUserId) {
            return `OK:ALREADY:${roomRaw}`;
          }
          if (room.status !== "WAITING" || room.guest) {
            return "ERR:ROOM_FULL";
          }
          room.guest = JSON.parse(guestJson);
          room.status = "LIVE";
          room.startedAtMs = startedAtMs;
          const updated = JSON.stringify(room);
          this.kv.set(roomKey, updated);
          return `OK:JOINED:${updated}`;
        }

        if (script.includes("room.boardSize = boardSize")) {
          const roomKey = String(args[0]);
          const hostUserId = String(args[1]);
          const boardSize = Number(args[2]);
          const puzzleSeed = String(args[3]);
          const roomRaw = this.kv.get(roomKey);
          if (!roomRaw) return 0;
          const room = JSON.parse(roomRaw) as SharedRoomRecord;
          if (room.status !== "WAITING" || room.host.userId !== hostUserId) return 0;
          room.boardSize = boardSize;
          room.puzzleSeed = puzzleSeed;
          this.kv.set(roomKey, JSON.stringify(room));
          return 1;
        }

        if (script.includes("room.winnerUserId")) {
          const roomKey = String(args[0]);
          const winnerUserId = String(args[1]);
          const finishedAtMs = Number(args[2]);
          const roomRaw = this.kv.get(roomKey);
          if (!roomRaw) return 0;
          const room = JSON.parse(roomRaw) as SharedRoomRecord;
          if (room.status === "FINISHED" || room.winnerUserId) return 0;
          room.status = "FINISHED";
          room.winnerUserId = winnerUserId;
          room.finishedAtMs = finishedAtMs;
          this.kv.set(roomKey, JSON.stringify(room));
          return 1;
        }

        throw new Error(`Unexpected Lua script in test broker (numkeys=${numkeys})`);
      },
      quit: async () => "OK",
    };

    return { pub, sub };
  }
}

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

describe("Multi-Node AWS ECS Scale-Out (2-Task RedisDuelCoordinator Pub/Sub + ZSET Matchmaking)", () => {
  const broker = new SimulatedValkeyBroker();
  const sharedStore = new InkClashStore();
  let task1: BuiltServer;
  let task2: BuiltServer;
  let baseUrl1: string;
  let baseUrl2: string;
  let wsUrl1: string;
  let wsUrl2: string;

  beforeAll(async () => {
    const env = {
      NODE_ENV: "test",
      ALLOW_DEV_OAUTH_TOKENS: "true",
      JWT_SECRET: "multi-node-inkclash-shared-jwt-secret-minimum-32-chars",
    };

    const coord1 = new RedisDuelCoordinator(broker.createClientPair(), { nodeId: "ecs-task-1" });
    const coord2 = new RedisDuelCoordinator(broker.createClientPair(), { nodeId: "ecs-task-2" });

    task1 = await buildApp(env, sharedStore, coord1);
    task2 = await buildApp(env, sharedStore, coord2);

    baseUrl1 = await task1.app.listen({ port: 0, host: "127.0.0.1" });
    baseUrl2 = await task2.app.listen({ port: 0, host: "127.0.0.1" });
    wsUrl1 = baseUrl1.replace("http://", "ws://");
    wsUrl2 = baseUrl2.replace("http://", "ws://");
  });

  afterAll(async () => {
    await task1.app.close();
    await task2.app.close();
  });

  it("synchronizes cross-task INK-XXXX friend room creation, join, moves, emotes, 3rd-player rejection & ELO/BSI payouts across Task 1 and Task 2", async () => {
    expect(task1.hub.coordinatorMode).toBe("redis");
    expect(task2.hub.coordinatorMode).toBe("redis");

    const p1 = await fetch(`${baseUrl1}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "multinode-room-a", displayName: "Task1Host", countryCode: "IN" }),
    }).then((r) => r.json());
    const p2 = await fetch(`${baseUrl2}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "multinode-room-b", displayName: "Task2Guest", countryCode: "JP" }),
    }).then((r) => r.json());
    const p3 = await fetch(`${baseUrl2}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "multinode-room-c", displayName: "Task2Intruder", countryCode: "US" }),
    }).then((r) => r.json());

    const ws1 = new WebSocket(`${wsUrl1}/v1/ws/duel?token=${encodeURIComponent(p1.accessToken)}`);
    const ws2 = new WebSocket(`${wsUrl2}/v1/ws/duel?token=${encodeURIComponent(p2.accessToken)}`);
    const ws3 = new WebSocket(`${wsUrl2}/v1/ws/duel?token=${encodeURIComponent(p3.accessToken)}`);
    const b1: Array<Record<string, unknown>> = [];
    const b2: Array<Record<string, unknown>> = [];
    const b3: Array<Record<string, unknown>> = [];

    await Promise.all([
      waitForMessage(ws1, "WS_READY", b1),
      waitForMessage(ws2, "WS_READY", b2),
      waitForMessage(ws3, "WS_READY", b3),
    ]);

    // Task 1 creates private room INK-XXXX
    ws1.send(JSON.stringify({ type: "CREATE_ROOM", boardSize: 5 }));
    const created = await waitForMessage<{ type: string; roomId: string; roomCode: string }>(ws1, "ROOM_CREATED", b1);
    expect(created.roomCode).toMatch(/^INK-[A-Z2-9]{4}$/);

    // Task 2 REST lookup discovers room created on Task 1!
    const roomLookup = await fetch(`${baseUrl2}/v1/rooms/${created.roomCode}`, {
      headers: { Authorization: `Bearer ${p2.accessToken}` },
    });
    expect(roomLookup.status).toBe(200);
    const roomSummary = await roomLookup.json();
    expect(roomSummary.roomId).toBe(created.roomId);

    // Task 2 joins room created on Task 1 -> BOTH nodes receive identical puzzle clues & zero solution!
    ws2.send(JSON.stringify({ type: "JOIN_ROOM", code: created.roomCode }));
    const [m1, m2] = await Promise.all([
      waitForMessage<{ type: string; roomId: string; puzzle: PublicPuzzlePayload }>(ws1, "MATCH_FOUND", b1),
      waitForMessage<{ type: string; roomId: string; puzzle: PublicPuzzlePayload }>(ws2, "MATCH_FOUND", b2),
    ]);
    expect(m1.roomId).toBe(created.roomId);
    expect(m2.roomId).toBe(created.roomId);
    expect(m1.puzzle.rowCluesSerialized).toEqual(m2.puzzle.rowCluesSerialized);
    expect(m1.puzzle.colCluesSerialized).toEqual(m2.puzzle.colCluesSerialized);
    expect("solution" in (m1.puzzle as unknown as Record<string, unknown>)).toBe(false);
    expect("solution" in (m2.puzzle as unknown as Record<string, unknown>)).toBe(false);

    // 3rd player attempting to join live room on Task 2 is atomically rejected with ROOM_FULL
    ws3.send(JSON.stringify({ type: "JOIN_ROOM", code: created.roomCode }));
    const err3 = await waitForMessage<{ type: string; code: string }>(ws3, "ERROR", b3);
    expect(err3.code).toBe("ROOM_FULL");

    // Cross-node emote relay: Task 1 -> Redis Pub/Sub -> Task 2
    ws1.send(JSON.stringify({ type: "EMOTE", roomId: m1.roomId, emoteId: "SPLASH" }));
    const emoteOnTask2 = await waitForMessage<{ type: string; emoteId: string; fromUserId: string }>(ws2, "RIVAL_EMOTE", b2);
    expect(emoteOnTask2.emoteId).toBe("SPLASH");
    expect(emoteOnTask2.fromUserId).toBe(p1.userId);

    // Player on Task 1 solves board completely -> Task 2 receives live RIVAL_UPDATE AND both receive MATCH_RESULT!
    const deduced = solveFromCluesOnly(m1.puzzle);
    for (let r = 0; r < m1.puzzle.size; r++) {
      for (let c = 0; c < m1.puzzle.size; c++) {
        if (deduced[r][c] === 1) {
          ws1.send(JSON.stringify({ type: "CELL_MOVE", roomId: m1.roomId, row: r, col: c, isFill: true }));
        }
      }
    }

    const [updOnTask2, res1, res2] = await Promise.all([
      waitForMessage<{ type: string; progressPct: number; miniGridBitmask: string }>(ws2, "RIVAL_UPDATE", b2),
      waitForMessage<{ type: string; won: boolean; winnerUserId: string; eloDelta: number; bsi: { bsiScore: number } }>(ws1, "MATCH_RESULT", b1),
      waitForMessage<{ type: string; won: boolean; winnerUserId: string; eloDelta: number }>(ws2, "MATCH_RESULT", b2),
    ]);

    expect(updOnTask2.progressPct).toBeGreaterThan(0);
    expect(updOnTask2.miniGridBitmask.length).toBe(25);
    expect(res1.won).toBe(true);
    expect(res1.winnerUserId).toBe(p1.userId);
    expect(res1.eloDelta).toBeGreaterThan(0);
    expect(res1.bsi.bsiScore).toBeGreaterThanOrEqual(55);
    expect(res2.won).toBe(false);
    expect(res2.winnerUserId).toBe(p1.userId);
    expect(res2.eloDelta).toBeLessThan(0);

    // Both players' ELO changes persisted accurately in shared store
    const me1 = await fetch(`${baseUrl1}/v1/profile/me`, { headers: { Authorization: `Bearer ${p1.accessToken}` } }).then((r) => r.json());
    const me2 = await fetch(`${baseUrl2}/v1/profile/me`, { headers: { Authorization: `Bearer ${p2.accessToken}` } }).then((r) => r.json());
    expect(me1.eloRating).toBeGreaterThan(1200);
    expect(me2.eloRating).toBeLessThan(1200);
    expect(me1.totalWins).toBe(1);

    ws1.close();
    ws2.close();
    ws3.close();
  });

  it("matches players across Task 1 and Task 2 via distributed Redis ZSET + atomic Lua ELO queue and relays disconnects", async () => {
    const q1 = await fetch(`${baseUrl1}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "multinode-q-1", displayName: "QueueNode1", countryCode: "IN" }),
    }).then((r) => r.json());
    const q2 = await fetch(`${baseUrl2}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "multinode-q-2", displayName: "QueueNode2", countryCode: "US" }),
    }).then((r) => r.json());

    const ws1 = new WebSocket(`${wsUrl1}/v1/ws/duel?token=${encodeURIComponent(q1.accessToken)}`);
    const ws2 = new WebSocket(`${wsUrl2}/v1/ws/duel?token=${encodeURIComponent(q2.accessToken)}`);
    const b1: Array<Record<string, unknown>> = [];
    const b2: Array<Record<string, unknown>> = [];
    await Promise.all([waitForMessage(ws1, "WS_READY", b1), waitForMessage(ws2, "WS_READY", b2)]);

    // Player 1 joins Ranked queue on Task 1
    ws1.send(JSON.stringify({ type: "JOIN_QUEUE", boardSize: 5 }));
    await waitForMessage(ws1, "QUEUE_JOINED", b1);

    // Player 2 joins Ranked queue on Task 2 -> atomically popped & matched across nodes!
    ws2.send(JSON.stringify({ type: "JOIN_QUEUE", boardSize: 5 }));
    const [m1, m2] = await Promise.all([
      waitForMessage<{ type: string; roomId: string; opponentType: string }>(ws1, "MATCH_FOUND", b1),
      waitForMessage<{ type: string; roomId: string; opponentType: string }>(ws2, "MATCH_FOUND", b2),
    ]);
    expect(m1.roomId).toBe(m2.roomId);
    expect(m1.opponentType).toBe("live_human");

    // Disconnecting Player 1 on Task 1 publishes RIVAL_DISCONNECTED to Player 2 on Task 2
    ws1.close();
    const disc = await waitForMessage<{ type: string; roomId: string; rivalUserId: string }>(ws2, "RIVAL_DISCONNECTED", b2);
    expect(disc.roomId).toBe(m1.roomId);
    expect(disc.rivalUserId).toBe(q1.userId);

    ws2.close();
  });

  it("drains active WebSocket clients cleanly with SERVER_DRAINING during SIGTERM graceful shutdown", async () => {
    const drainCoord = new RedisDuelCoordinator(broker.createClientPair(), { nodeId: "ecs-drain-node" });
    const drainSrv = await buildApp(
      {
        NODE_ENV: "test",
        JWT_SECRET: "drain-test-inkclash-jwt-secret-at-least-32-chars-001",
      },
      new InkClashStore(),
      drainCoord,
    );
    const addr = await drainSrv.app.listen({ port: 0, host: "127.0.0.1" });
    const g = await fetch(`${addr}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "drain-device-01", displayName: "DrainTester", countryCode: "IN" }),
    }).then((r) => r.json());

    const ws = new WebSocket(`${addr.replace("http://", "ws://")}/v1/ws/duel?token=${encodeURIComponent(g.accessToken)}`);
    const buf: Array<Record<string, unknown>> = [];
    await waitForMessage(ws, "WS_READY", buf);

    const drainPromise = waitForMessage<{ type: string; message: string }>(ws, "SERVER_DRAINING", buf);
    const closePromise = new Promise<number>((resolve) => ws.on("close", (code) => resolve(code)));

    await drainSrv.app.close();
    const drainEvt = await drainPromise;
    const closeCode = await closePromise;
    expect(drainEvt.type).toBe("SERVER_DRAINING");
    expect(closeCode).toBe(1001);
  });

  it("propagates UPDATE_ROOM_BOARD (5x5 -> 10x10) and CANCEL_ROOM atomically across Task 1 and Task 2", async () => {
    const h1 = await fetch(`${baseUrl1}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "multinode-upd-host", displayName: "BoardHost", countryCode: "IN" }),
    }).then((r) => r.json());
    const g2 = await fetch(`${baseUrl2}/v1/auth/guest`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ deviceId: "multinode-upd-guest", displayName: "BoardGuest", countryCode: "US" }),
    }).then((r) => r.json());

    const ws1 = new WebSocket(`${wsUrl1}/v1/ws/duel?token=${encodeURIComponent(h1.accessToken)}`);
    const ws2 = new WebSocket(`${wsUrl2}/v1/ws/duel?token=${encodeURIComponent(g2.accessToken)}`);
    const b1: Array<Record<string, unknown>> = [];
    const b2: Array<Record<string, unknown>> = [];
    await Promise.all([waitForMessage(ws1, "WS_READY", b1), waitForMessage(ws2, "WS_READY", b2)]);

    // 1. Host creates 5x5 on Task 1, switches to 10x10, Guest joins on Task 2 -> BOTH get identical 10x10 clues!
    ws1.send(JSON.stringify({ type: "CREATE_ROOM", boardSize: 5 }));
    const created1 = await waitForMessage<{ type: string; roomId: string; roomCode: string }>(ws1, "ROOM_CREATED", b1);

    ws1.send(JSON.stringify({ type: "UPDATE_ROOM_BOARD", roomId: created1.roomId, boardSize: 10 }));
    const updated1 = await waitForMessage<{ type: string; boardSize: number }>(ws1, "ROOM_UPDATED", b1);
    expect(updated1.boardSize).toBe(10);

    ws2.send(JSON.stringify({ type: "JOIN_ROOM", code: created1.roomCode }));
    const [m1, m2] = await Promise.all([
      waitForMessage<{ type: string; puzzle: PublicPuzzlePayload }>(ws1, "MATCH_FOUND", b1),
      waitForMessage<{ type: string; puzzle: PublicPuzzlePayload }>(ws2, "MATCH_FOUND", b2),
    ]);
    expect(m1.puzzle.size).toBe(10);
    expect(m2.puzzle.size).toBe(10);
    expect(m1.puzzle.rowCluesSerialized).toEqual(m2.puzzle.rowCluesSerialized);
    expect(m1.puzzle.colCluesSerialized).toEqual(m2.puzzle.colCluesSerialized);

    // 2. Host creates another room on Task 1 and cancels it -> Guest joining on Task 2 MUST get ROOM_NOT_FOUND!
    ws1.send(JSON.stringify({ type: "CREATE_ROOM", boardSize: 5 }));
    const created2 = await waitForMessage<{ type: string; roomId: string; roomCode: string }>(ws1, "ROOM_CREATED", b1);

    ws1.send(JSON.stringify({ type: "CANCEL_ROOM", roomId: created2.roomId }));
    await waitForMessage<{ type: string; roomId: string }>(ws1, "ROOM_CANCELLED", b1);

    ws2.send(JSON.stringify({ type: "JOIN_ROOM", code: created2.roomCode }));
    const notFound = await waitForMessage<{ type: string; code: string }>(ws2, "ERROR", b2);
    expect(notFound.code).toBe("ROOM_NOT_FOUND");

    ws1.close();
    ws2.close();
  });
});
