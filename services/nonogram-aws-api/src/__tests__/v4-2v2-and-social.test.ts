import { afterAll, beforeAll, describe, expect, it } from "vitest";
import WebSocket from "ws";
import { buildApp, type BuiltServer } from "../app.js";

interface WsMsg {
  type: string;
  [key: string]: unknown;
}

function connectWs(baseUrl: string, token: string): Promise<{
  ws: WebSocket;
  send: (msg: object) => void;
  nextOfType: (type: string, timeoutMs?: number) => Promise<WsMsg>;
  close: () => void;
}> {
  return new Promise((resolve, reject) => {
    const ws = new WebSocket(`${baseUrl.replace("http://", "ws://")}/v1/ws/duel?token=${encodeURIComponent(token)}`);
    const queue: WsMsg[] = [];
    const waiters: Array<{ type: string; resolve: (m: WsMsg) => void; reject: (e: Error) => void; timer: ReturnType<typeof setTimeout> }> = [];

    ws.on("message", (raw) => {
      const msg = JSON.parse(raw.toString()) as WsMsg;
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
        send: (m) => ws.send(JSON.stringify(m)),
        nextOfType: (type, timeoutMs = 4000) => {
          const qi = queue.findIndex((m) => m.type === type);
          if (qi >= 0) return Promise.resolve(queue.splice(qi, 1)[0]);
          return new Promise((res, rej) => {
            const timer = setTimeout(() => {
              const wi = waiters.findIndex((x) => x.resolve === res);
              if (wi >= 0) waiters.splice(wi, 1);
              rej(new Error(`Timed out waiting for ${type}`));
            }, timeoutMs);
            waiters.push({ type, resolve: res, reject: rej, timer });
          });
        },
        close: () => ws.close(),
      });
    });

    ws.on("error", reject);
  });
}

describe("InkClash Nonogram v4 — 4-Player 2v2 Team Logic Relay, Universal @ess/game-social-hud WS & Legacy Admin Deprecation", () => {
  let srv: BuiltServer;
  let baseUrl = "";

  beforeAll(async () => {
    srv = await buildApp({ NODE_ENV: "test" });
    baseUrl = await srv.app.listen({ port: 0, host: "127.0.0.1" });
  });

  afterAll(async () => {
    await srv.app.close();
  });

  it("runs a live 4-Player 2v2 Team Logic Relay room with TEAM_UPDATE broadcasts and team settlement", async () => {
    const guests = await Promise.all(
      [1, 2, 3, 4].map(async (i) =>
        (
          await srv.app.inject({
            method: "POST",
            url: "/v1/auth/guest",
            payload: { deviceId: `nono-2v2-dev-${i}`, displayName: `KyotoTeam${i}`, countryCode: "IN" },
          })
        ).json(),
      ),
    );
    const sockets = await Promise.all(guests.map((g) => connectWs(baseUrl, g.accessToken)));
    try {
      await Promise.all(sockets.map((s) => s.nextOfType("WS_READY")));

      // Host creates a 4-player 2v2 private room
      sockets[0].send({ type: "CREATE_ROOM", boardSize: 5, playerCount: 4 });
      const created = await sockets[0].nextOfType("ROOM_CREATED");
      expect(created.playerCount).toBe(4);
      const roomCode = created.roomCode as string;
      const roomId = created.roomId as string;

      // Players 2 & 3 join -> ROOM_WAITING emitted; Player 4 joins -> MATCH_FOUND emitted to all 4!
      sockets[1].send({ type: "JOIN_ROOM", code: roomCode });
      const w2 = await sockets[0].nextOfType("ROOM_WAITING");
      expect(w2.players).toBe(2);

      sockets[2].send({ type: "JOIN_ROOM", code: roomCode });
      const w3 = await sockets[0].nextOfType("ROOM_WAITING");
      expect(w3.players).toBe(3);

      sockets[3].send({ type: "JOIN_ROOM", code: roomCode });
      const foundAll = await Promise.all(sockets.map((s) => s.nextOfType("MATCH_FOUND")));
      expect(foundAll[0].playerCount).toBe(4);
      expect(foundAll[0].team).toBe(0);
      expect(foundAll[1].team).toBe(1);
      expect(foundAll[2].team).toBe(0);
      expect(foundAll[3].team).toBe(1);

      // Seat 0 makes a move -> broadcasts TEAM_UPDATE to all 4 players!
      sockets[0].send({ type: "CELL_MOVE", roomId, row: 0, col: 0, isFill: true });
      const teamUpd = await sockets[2].nextOfType("TEAM_UPDATE");
      expect(teamUpd.actorTeam).toBe(0);
      expect(typeof teamUpd.team0ProgressPct).toBe("number");

      // Seat 1 (Team 1) forfeits -> Team 0 (Seats 0 and 2) BOTH win!
      sockets[1].send({ type: "FORFEIT", roomId });
      const results = await Promise.all(sockets.map((s) => s.nextOfType("MATCH_RESULT")));
      expect(results[0].won).toBe(true);
      expect(results[2].won).toBe(true);
      expect(results[1].won).toBe(false);
      expect(results[3].won).toBe(false);
      expect(results[0].winnerTeam).toBe(0);
    } finally {
      sockets.forEach((s) => s.close());
    }
  });

  it("enforces universal @ess/game-social-hud WS relays (CHAT_SEND, UPI block, AUDIO_MEME cooldown, GIFT_THROW limit) & marks legacy /v1/admin deprecated", async () => {
    const p1 = (
      await srv.app.inject({ method: "POST", url: "/v1/auth/guest", payload: { deviceId: "nono-soc-1", displayName: "Kaito" } })
    ).json();
    const p2 = (
      await srv.app.inject({ method: "POST", url: "/v1/auth/guest", payload: { deviceId: "nono-soc-2", displayName: "Hana" } })
    ).json();

    const s1 = await connectWs(baseUrl, p1.accessToken);
    const s2 = await connectWs(baseUrl, p2.accessToken);
    try {
      await Promise.all([s1.nextOfType("WS_READY"), s2.nextOfType("WS_READY")]);
      s1.send({ type: "CREATE_ROOM", boardSize: 5, playerCount: 2 });
      const created = await s1.nextOfType("ROOM_CREATED");
      const roomId = created.roomId as string;
      s2.send({ type: "JOIN_ROOM", code: created.roomCode as string });
      await Promise.all([s1.nextOfType("MATCH_FOUND"), s2.nextOfType("MATCH_FOUND")]);

      // Clean chat broadcast + UPI block + 4/10s rate limit
      s1.send({ type: "CHAT_SEND", roomId, kind: "text", body: "Sharp logic!" });
      const chatRx = await s2.nextOfType("SOCIAL_CHAT");
      expect(chatRx.body).toBe("Sharp logic!");

      s1.send({ type: "CHAT_SEND", roomId, kind: "text", body: "pay me at fraud@oksbi" });
      const scamErr = await s1.nextOfType("ERROR");
      expect(scamErr.code).toBe("UPI_SCAM_BLOCKED");

      for (const msg of ["Cross-clear!", "Fast solve!", "GG!"]) {
        s1.send({ type: "CHAT_SEND", roomId, kind: "quick", body: msg });
        await s2.nextOfType("SOCIAL_CHAT");
      }
      s1.send({ type: "CHAT_SEND", roomId, kind: "quick", body: "Rate limit 5th" });
      expect((await s1.nextOfType("ERROR")).code).toBe("CHAT_RATE_LIMITED");

      // Audio meme 4s cooldown
      s1.send({ type: "AUDIO_MEME", roomId, clipId: "clip_en_cross_clear_03", caption: "Pure logic cross-clear!" });
      expect((await s2.nextOfType("SOCIAL_AUDIO_MEME")).clipId).toBe("clip_en_cross_clear_03");
      s1.send({ type: "AUDIO_MEME", roomId, clipId: "clip_en_cross_clear_03", caption: "Too fast" });
      expect((await s1.nextOfType("ERROR")).code).toBe("AUDIO_COOLDOWN_ACTIVE");

      // Gift throw 3/15s limit
      for (let i = 0; i < 3; i++) {
        s1.send({ type: "GIFT_THROW", roomId, giftId: "gift_matcha" });
        expect((await s2.nextOfType("SOCIAL_GIFT_THROW")).giftId).toBe("gift_matcha");
      }
      s1.send({ type: "GIFT_THROW", roomId, giftId: "gift_matcha" });
      expect((await s1.nextOfType("ERROR")).code).toBe("GIFT_RATE_LIMITED");
    } finally {
      s1.close();
      s2.close();
    }

    // Legacy /v1/admin/* carries Deprecation header pointing to unified Master Super Admin :3300
    const dep = await srv.app.inject({ method: "GET", url: "/v1/admin/overview" });
    expect(dep.headers["deprecation"]).toBe("true");
    expect(dep.headers["x-ess-superseded-by"]).toBe("http://127.0.0.1:3300");

    // Play Store & AdMob mandatory compliance routes
    const appAds = await srv.app.inject({ method: "GET", url: "/app-ads.txt" });
    expect(appAds.statusCode).toBe(200);
    expect(appAds.body).toContain("pub-9661048212416719");

    const privacy = await srv.app.inject({ method: "GET", url: "/privacy" });
    expect(privacy.statusCode).toBe(200);
    expect(privacy.body).toContain("InkClash");

    const del = await srv.app.inject({ method: "GET", url: "/account-deletion" });
    expect(del.statusCode).toBe(200);
    expect(del.body).toContain("DELETE /v1/auth/account");

    const roomPage = await srv.app.inject({ method: "GET", url: "/r/INK-7K9P" });
    expect(roomPage.statusCode).toBe(200);
    expect(roomPage.body).toContain("inkclash://room/INK-7K9P");
  });
});
