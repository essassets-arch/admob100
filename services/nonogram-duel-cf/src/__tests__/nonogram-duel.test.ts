import { applyD1Migrations, env, SELF } from "cloudflare:test";
import { beforeAll, describe, expect, it } from "vitest";
import { generateDeterministicDuelPuzzle, isZeroGuessSolvable } from "../engine/nonogramDuel";
import { INK_MASTERS } from "../lib/characters";
import type { ServerWsMessage } from "../types";

async function jsonReq<T = any>(path: string, opts: { method?: string; token?: string; body?: unknown } = {}): Promise<{ status: number; data: T }> {
  const headers: Record<string, string> = {};
  if (opts.token) headers.Authorization = `Bearer ${opts.token}`;
  if (opts.body !== undefined) headers["Content-Type"] = "application/json";
  const res = await SELF.fetch(`https://nonogram-duel.local${path}`, {
    method: opts.method ?? "GET",
    headers,
    body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined,
  });
  return { status: res.status, data: (await res.json()) as T };
}

async function openWs(roomId: string, token: string): Promise<{ ws: WebSocket; msgs: ServerWsMessage[]; waitFor: (type: string) => Promise<any> }> {
  const res = await SELF.fetch(`https://nonogram-duel.local/v1/rooms/${roomId}/ws?token=${encodeURIComponent(token)}`, {
    headers: { Upgrade: "websocket" },
  });
  expect(res.status).toBe(101);
  const ws = res.webSocket!;
  ws.accept();
  const msgs: ServerWsMessage[] = [];
  const waiters: Array<{ type: string; resolve: (m: any) => void }> = [];
  ws.addEventListener("message", (ev) => {
    const parsed = JSON.parse(String(ev.data)) as ServerWsMessage;
    msgs.push(parsed);
    for (let i = waiters.length - 1; i >= 0; i--) {
      if (waiters[i].type === parsed.type) {
        const w = waiters.splice(i, 1)[0];
        w.resolve(parsed);
      }
    }
  });
  return {
    ws,
    msgs,
    waitFor: (type: string) => {
      const existing = msgs.find((m) => m.type === type);
      if (existing) return Promise.resolve(existing);
      return new Promise((resolve, reject) => {
        const timer = setTimeout(() => reject(new Error(`Timed out waiting for WS ${type}`)), 4000);
        waiters.push({
          type,
          resolve: (m) => {
            clearTimeout(timer);
            resolve(m);
          },
        });
      });
    },
  };
}

describe("#001 Nonogram Duel Studio — Live 1v1 Multiplayer & 20-Character Backend", () => {
  beforeAll(async () => {
    await applyD1Migrations(env.DB, (env as any).TEST_MIGRATIONS);
  });

  it("verifies deterministic Zero-Guess Nonogram generation for 5x5 & 10x10 seeds", () => {
    const p5a = generateDeterministicDuelPuzzle("seed-alpha-01", 5);
    const p5b = generateDeterministicDuelPuzzle("seed-alpha-01", 5);
    expect(p5a.solution).toEqual(p5b.solution);
    expect(isZeroGuessSolvable(p5a.rowClues, p5a.colClues)).toBe(true);

    const p10 = generateDeterministicDuelPuzzle("seed-ranked-10", 10);
    expect(p10.boardSize).toBe(10);
    expect(isZeroGuessSolvable(p10.rowClues, p10.colClues)).toBe(true);
    expect(INK_MASTERS.length).toBe(20);
  });

  it("authenticates guests, unlocks an Ink Master character & opens starter Silver Chest with bonus character drop", async () => {
    const health = await jsonReq("/v1/health");
    expect(health.status).toBe(200);
    expect(health.data.totalCharacters).toBe(20);

    const guest = await jsonReq("/v1/auth/guest", { method: "POST", body: { displayName: "Karan Hiro" } });
    expect(guest.status).toBe(201);
    const token = guest.data.token as string;
    expect(guest.data.profile.user.equippedCharacterId).toBe("char_01_kitsune_hiro");

    // Unlock Mochi Tanuki (180 coins from starter 300 coins)
    const unlock = await jsonReq("/v1/characters/unlock", {
      method: "POST",
      token,
      body: { characterId: "char_02_mochi_tanuki", equip: true },
    });
    expect(unlock.status).toBe(200);
    expect(unlock.data.profile.user.equippedCharacterId).toBe("char_02_mochi_tanuki");

    // Open starter ready Silver Chest in Slot 0
    const open = await jsonReq("/v1/chests/0/open", { method: "POST", token, body: {} });
    expect(open.status).toBe(200);
    expect(open.data.opened).toBe(true);
    expect(open.data.coinsAwarded).toBeGreaterThanOrEqual(120);
    expect(open.data.unlockedCharacter).toBeTruthy();
  });

  it("matches two live players with counter-scrolling reel sequences, runs real-time Nonogram WebSocket duel, triggers Cross-Clear Ink Splash, settles ELO & runs 1-Tap Rematch", async () => {
    const g1 = await jsonReq("/v1/auth/guest", { method: "POST", body: { displayName: "Fox Player", characterId: "char_01_kitsune_hiro" } });
    const g2 = await jsonReq("/v1/auth/guest", { method: "POST", body: { displayName: "Dragon Rival", characterId: "char_18_emperor_ryu" } });

    const q1 = await jsonReq("/v1/matchmaking/join", { method: "POST", token: g1.data.token, body: { boardSize: 5 } });
    expect(q1.data.status).toBe("queued");

    const q2 = await jsonReq("/v1/matchmaking/join", { method: "POST", token: g2.data.token, body: { boardSize: 5 } });
    expect(q2.data.status).toBe("matched");
    expect(q2.data.leftReelSequence).toHaveLength(8);
    expect(q2.data.rightReelSequence).toHaveLength(8);
    expect(q2.data.rightReelSequence[7]).toBe("char_01_kitsune_hiro");

    const roomId = q2.data.roomId as string;
    const seed = q2.data.matchSeed as string;
    const solution = generateDeterministicDuelPuzzle(seed, 5).solution;

    const s1 = await openWs(roomId, g1.data.token);
    const s2 = await openWs(roomId, g2.data.token);

    const start1 = await s1.waitFor("MATCH_START");
    const start2 = await s2.waitFor("MATCH_START");
    expect(start1.matchSeed).toBe(start2.matchSeed);

    // Player 1 completes every ink cell -> triggers Cross-Clear Ink Splash + 100% instant Victory!
    for (let r = 0; r < 5; r++) {
      for (let c = 0; c < 5; c++) {
        if (solution[r][c] === 1) {
          s1.ws.send(JSON.stringify({ type: "CELL_ACTION", row: r, col: c, action: "fill" }));
        }
      }
    }

    const end1 = await s1.waitFor("MATCH_END");
    const end2 = await s2.waitFor("MATCH_END");
    expect(end1.winnerId).toBe(g1.data.profile.user.id);
    expect(end1.myProgressPct).toBe(100);
    expect(end1.eloDelta).toBeGreaterThan(0);
    expect(end1.chestDrop).toBeTruthy();
    expect(end2.eloDelta).toBeLessThan(0);

    // 1-Tap Rematch on the exact same WebSocket
    s1.ws.send(JSON.stringify({ type: "REQUEST_REMATCH" }));
    s2.ws.send(JSON.stringify({ type: "REQUEST_REMATCH" }));
    const rematch1 = await s1.waitFor("REMATCH_STARTED");
    expect(rematch1.matchSeed).not.toBe(seed);

    s1.ws.close();
    s2.ws.close();
  });

  it("supports instant 5s Ghost Replay fallback & 6-char NONO-XXX Private Friend Rooms", async () => {
    const solo = await jsonReq("/v1/auth/guest", { method: "POST", body: { displayName: "Ghost Hunter" } });
    await jsonReq("/v1/matchmaking/join", { method: "POST", token: solo.data.token, body: { boardSize: 5 } });
    const ghostMatch = await jsonReq("/v1/matchmaking/poll?forceGhost=1", { token: solo.data.token });
    expect(ghostMatch.data.status).toBe("matched");
    expect(ghostMatch.data.isGhost).toBe(true);
    expect(ghostMatch.data.rightReelSequence).toHaveLength(8);

    // Private Friend Room
    const host = await jsonReq("/v1/auth/guest", { method: "POST", body: { displayName: "Host Master" } });
    const guest = await jsonReq("/v1/auth/guest", { method: "POST", body: { displayName: "Friend Guest" } });
    const created = await jsonReq("/v1/rooms/create", { method: "POST", token: host.data.token, body: { boardSize: 5 } });
    expect(created.status).toBe(201);
    expect(created.data.roomCode).toMatch(/^NONO-[A-Z0-9]{3}$/);

    const joined = await jsonReq("/v1/rooms/join", { method: "POST", token: guest.data.token, body: { roomCode: created.data.roomCode } });
    expect(joined.status).toBe(200);
    expect(joined.data.status).toBe("matched");
    expect(joined.data.roomId).toBe(created.data.roomId);
  });
});
