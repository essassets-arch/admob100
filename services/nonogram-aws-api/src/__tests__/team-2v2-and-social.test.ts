import { afterAll, beforeAll, describe, expect, it } from "vitest";
import WebSocket from "ws";
import { buildApp, type BuiltServer } from "../app.js";

interface WsHarness {
  ws: WebSocket;
  send(payload: Record<string, unknown>): void;
  nextOfType(type: string, timeoutMs?: number): Promise<Record<string, unknown>>;
  close(): void;
}

function connectWs(baseWs: string, token: string): Promise<WsHarness> {
  return new Promise((resolve, reject) => {
    const ws = new WebSocket(`${baseWs}/v1/ws/duel?token=${encodeURIComponent(token)}`);
    const queue: Array<Record<string, unknown>> = [];
    const waiters: Array<{ type: string; resolve: (m: Record<string, unknown>) => void; timer: NodeJS.Timeout }> = [];

    ws.on("message", (raw) => {
      const msg = JSON.parse(raw.toString()) as Record<string, unknown>;
      const idx = waiters.findIndex((w) => w.type === msg.type);
      if (idx >= 0) {
        const [w] = waiters.splice(idx, 1);
        clearTimeout(w.timer);
        w.resolve(msg);
      } else {
        queue.push(msg);
      }
    });

    ws.on("open", () => {
      resolve({
        ws,
        send(p) {
          ws.send(JSON.stringify(p));
        },
        nextOfType(type, timeoutMs = 4000) {
          const i = queue.findIndex((m) => m.type === type);
          if (i >= 0) {
            const [m] = queue.splice(i, 1);
            return Promise.resolve(m);
          }
          return new Promise((res, rej) => {
            const timer = setTimeout(() => rej(new Error(`Timeout waiting for WS ${type}`)), timeoutMs);
            waiters.push({ type, resolve: res, timer });
          });
        },
        close() {
          try {
            ws.close();
          } catch {
            // ignore
          }
        },
      });
    });

    ws.on("error", reject);
  });
}

describe("InkClash Nonogram Pod — True 4-Player 2v2 Team Logic Relay & Universal @ess/game-social-hud WS", () => {
  let srv: BuiltServer;
  let baseWs = "";

  beforeAll(async () => {
    srv = await buildApp({ NODE_ENV: "test", ALLOW_DEV_OAUTH_TOKENS: "true" });
    const addr = await srv.app.listen({ port: 0, host: "127.0.0.1" });
    baseWs = addr.replace("http://", "ws://");
  });

  afterAll(async () => {
    await srv.app.close();
  });

  it("runs a live 4-player 2v2 Team Logic Relay room with TEAM_UPDATE, Social HUD WS relays & team victory settlement", async () => {
    const players = await Promise.all(
      [0, 1, 2, 3].map(async (i) =>
        (
          await srv.app.inject({
            method: "POST",
            url: "/v1/auth/guest",
            payload: { deviceId: `dev-2v2-relay-${i}`, displayName: `Sensei_${i}`, countryCode: "IN" },
          })
        ).json(),
      ),
    );
    const sockets = await Promise.all(players.map((p) => connectWs(baseWs, p.accessToken)));

    try {
      await Promise.all(sockets.map((s) => s.nextOfType("WS_READY")));

      // Host creates 4-player 2v2 room
      sockets[0].send({ type: "CREATE_ROOM", boardSize: 5, playerCount: 4 });
      const created = await sockets[0].nextOfType("ROOM_CREATED");
      expect(created.playerCount).toBe(4);
      const roomCode = created.roomCode as string;
      const roomId = created.roomId as string;

      // Remaining 3 players join -> launches 2v2 Team Logic Relay!
      sockets[1].send({ type: "JOIN_ROOM", code: roomCode });
      await sockets[0].nextOfType("ROOM_WAITING");
      sockets[2].send({ type: "JOIN_ROOM", code: roomCode });
      await sockets[0].nextOfType("ROOM_WAITING");
      sockets[3].send({ type: "JOIN_ROOM", code: roomCode });

      const started = await Promise.all(sockets.map((s) => s.nextOfType("MATCH_FOUND")));
      expect(started[0].playerCount).toBe(4);
      expect(started[0].team).toBe(0);
      expect(started[1].team).toBe(1);
      expect(started[2].team).toBe(0);
      expect(started[3].team).toBe(1);

      // Social HUD WS in-match relays: Chat (with UPI block & rate limit), Audio Meme (4s cooldown), Gift Throw (3/15s)
      sockets[0].send({ type: "CHAT_SEND", roomId, kind: "text", body: "Team Indigo cross-clear!" });
      const chatRx = await sockets[2].nextOfType("SOCIAL_CHAT");
      expect(chatRx.body).toBe("Team Indigo cross-clear!");

      sockets[0].send({ type: "CHAT_SEND", roomId, kind: "text", body: "pay me at fraud@oksbi" });
      const scamErr = await sockets[0].nextOfType("ERROR");
      expect(scamErr.code).toBe("UPI_SCAM_BLOCKED");

      sockets[0].send({ type: "AUDIO_MEME", roomId, clipId: "clip_en_cross_clear_03", caption: "Pure logic!" });
      const audioRx = await sockets[1].nextOfType("SOCIAL_AUDIO_MEME");
      expect(audioRx.clipId).toBe("clip_en_cross_clear_03");

      sockets[0].send({ type: "AUDIO_MEME", roomId, clipId: "clip_en_cross_clear_03", caption: "Cooldown check" });
      const audioCd = await sockets[0].nextOfType("ERROR");
      expect(audioCd.code).toBe("AUDIO_COOLDOWN_ACTIVE");

      sockets[0].send({ type: "GIFT_THROW", roomId, giftId: "gift_matcha" });
      const giftRx = await sockets[2].nextOfType("SOCIAL_GIFT_THROW");
      expect(giftRx.giftId).toBe("gift_matcha");

      // Inspect authoritative solution on hub so Team 0 (seats 0 & 2) solve their boards cleanly
      const activeRoom = srv.hub.getRoomByCode(roomCode)!;
      const sol = activeRoom.puzzle.solution;
      for (let r = 0; r < 5; r++) {
        for (let c = 0; c < 5; c++) {
          if (sol[r][c] === 1) {
            sockets[0].send({ type: "CELL_MOVE", roomId, row: r, col: c, isFill: true });
          }
        }
      }
      const teamUpd = await sockets[1].nextOfType("TEAM_UPDATE");
      expect(teamUpd.actorTeam).toBe(0);
      expect(Number(teamUpd.team0ProgressPct)).toBeGreaterThan(0);

      for (let r = 0; r < 5; r++) {
        for (let c = 0; c < 5; c++) {
          if (sol[r][c] === 1) {
            sockets[2].send({ type: "CELL_MOVE", roomId, row: r, col: c, isFill: true });
          }
        }
      }

      // Both Team 0 teammates finish -> Team 0 wins! Both Team 0 players receive won=true & Team 1 receives won=false!
      const results = await Promise.all(sockets.map((s) => s.nextOfType("MATCH_RESULT")));
      expect(results[0].won).toBe(true);
      expect(results[2].won).toBe(true);
      expect(results[1].won).toBe(false);
      expect(results[3].won).toBe(false);
      expect(results[0].winnerTeam).toBe(0);
      expect(results[0].xpAwarded).toBe(120);
    } finally {
      sockets.forEach((s) => s.close());
    }
  });
});
