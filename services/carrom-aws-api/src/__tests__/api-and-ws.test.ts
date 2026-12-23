import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { afterAll, beforeAll, describe, expect, it, vi } from "vitest";
import WebSocket from "ws";
import { buildCarromApp, type BuiltCarromServer } from "../app.js";
import { loadEnv } from "../config/env.js";
import { CarromMode, createStandardMatch } from "../engine/carromEngine.js";
import { COSMETICS_CATALOG } from "../lib/cosmeticsCatalog.js";
import { computeSmartBotShotAsync } from "../modules/carrom/carromBotBrain.js";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../../../..");

interface WsTestClient {
  ws: WebSocket;
  queue: Array<Record<string, unknown>>;
  nextOfType(type: string, timeoutMs?: number): Promise<Record<string, unknown>>;
  send(msg: Record<string, unknown>): void;
  close(): void;
} 

async function openWs(baseWsUrl: string, token: string): Promise<WsTestClient> {
  return new Promise((resolve, reject) => {
    const ws = new WebSocket(`${baseWsUrl}/v1/ws/carrom?token=${encodeURIComponent(token)}`);
    const queue: Array<Record<string, unknown>> = [];
    const waiters: Array<{
      type: string;
      resolve: (m: Record<string, unknown>) => void;
      reject: (e: Error) => void;
      timer: NodeJS.Timeout;
    }> = [];

    ws.on("message", (raw) => {
      const msg = JSON.parse(raw.toString("utf-8")) as Record<string, unknown>;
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
        queue,
        send(m) {
          ws.send(JSON.stringify(m));
        },
        nextOfType(type: string, timeoutMs = 4000) {
          const idx = queue.findIndex((m) => m.type === type);
          if (idx >= 0) {
            const [m] = queue.splice(idx, 1);
            return Promise.resolve(m);
          }
          return new Promise((res, rej) => {
            const timer = setTimeout(() => {
              const wi = waiters.findIndex((x) => x.resolve === res);
              if (wi >= 0) waiters.splice(wi, 1);
              rej(new Error(`Timed out waiting for WS event ${type}`));
            }, timeoutMs);
            waiters.push({ type, resolve: res, reject: rej, timer });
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

describe("Carrom Clash AWS API — Security, Progression & Live 1v1/2v2 WebSocket E2E", () => {
  let server: BuiltCarromServer;
  let baseHttp: string;
  let baseWs: string;

  beforeAll(async () => {
    server = await buildCarromApp({
      NODE_ENV: "test",
      PORT: "4201",
      ALLOW_DEV_OAUTH_TOKENS: "true",
    });
    const addr = await server.app.listen({ port: 0, host: "127.0.0.1" });
    baseHttp = addr;
    baseWs = addr.replace("http://", "ws://");
  });

  afterAll(async () => {
    await server.app.close();
  });

  it("enforces fail-fast production security guards (blocks default JWT secret & dev OAuth tokens)", () => {
    expect(() =>
      loadEnv({
        NODE_ENV: "production",
        JWT_SECRET: "dev-only-carrom-clash-jwt-secret-must-be-32-chars-minimum-021",
      })
    ).toThrow(/Production JWT_SECRET/);

    expect(() =>
      loadEnv({
        NODE_ENV: "production",
        JWT_SECRET: "prod-99f3a81e7b2d4c6f9180a4b2c5d8e1f0-carrom-secret",
        ALLOW_DEV_OAUTH_TOKENS: "true",
      })
    ).toThrow(/ALLOW_DEV_OAUTH_TOKENS/);
  });

  it("verifies 1:1 Cosmetics Catalog parity with Unity Resources JSON and zero pay-to-win guarantee", () => {
    const unityJsonPath = path.join(
      repoRoot,
      "unity",
      "games",
      "game_021_carrom_clash",
      "Assets",
      "Resources",
      "carrom_cosmetics.json"
    );
    const unityCatalog = JSON.parse(fs.readFileSync(unityJsonPath, "utf-8"));
    expect(unityCatalog.zeroPayToWinGuarantee).toBe(true);
    expect(unityCatalog.items).toEqual(COSMETICS_CATALOG);
    for (const item of COSMETICS_CATALOG) {
      expect(item.cosmeticOnly).toBe(true);
    }
  });

  it("handles Guest Auth, Refresh Token Rotation, Reuse Family Revocation, OAuth Link, and DPDP Erasure (401 + WS 4001)", async () => {
    const guestRes = await server.app.inject({
      method: "POST",
      url: "/v1/auth/guest",
      payload: { deviceKey: "device-carrom-auth-01", displayName: "Aarav_Test", countryCode: "IN" },
    });
    expect(guestRes.statusCode).toBe(200);
    const guest = guestRes.json();
    expect(guest.player.coins).toBe(500);
    expect(guest.player.winChests.length).toBe(1);

    // Rotate refresh token once -> succeeds
    const ref1 = await server.app.inject({
      method: "POST",
      url: "/v1/auth/refresh",
      payload: { refreshToken: guest.refreshToken },
    });
    expect(ref1.statusCode).toBe(200);
    const rotated = ref1.json();
    expect(rotated.refreshToken).not.toBe(guest.refreshToken);

    // Replaying the OLD refresh token revokes the entire token family!
    const replay = await server.app.inject({
      method: "POST",
      url: "/v1/auth/refresh",
      payload: { refreshToken: guest.refreshToken },
    });
    expect(replay.statusCode).toBe(401);

    // Even the newly rotated token is now revoked because family was compromised
    const refAfterReuse = await server.app.inject({
      method: "POST",
      url: "/v1/auth/refresh",
      payload: { refreshToken: rotated.refreshToken },
    });
    expect(refAfterReuse.statusCode).toBe(401);

    // Link dev Google OAuth preserving userId
    const linkRes = await server.app.inject({
      method: "POST",
      url: "/v1/auth/oauth/link",
      headers: { authorization: `Bearer ${rotated.accessToken}` },
      payload: { provider: "google", idToken: "dev:gsub001:aarav@example.com:Aarav_Pro" },
    });
    expect(linkRes.statusCode).toBe(200);
    const linked = linkRes.json();
    expect(linked.player.userId).toBe(guest.player.userId);
    expect(linked.player.provider).toBe("google");
    expect(linked.player.emailMasked).toBe("aa***@example.com");

    // Export DPDP user data
    const exportRes = await server.app.inject({
      method: "GET",
      url: "/v1/auth/export",
      headers: { authorization: `Bearer ${linked.accessToken}` },
    });
    expect(exportRes.statusCode).toBe(200);
    expect(exportRes.json().profile.userId).toBe(guest.player.userId);

    // Erase account -> immediately blocks HTTP (401) and WebSocket (4001)
    const delRes = await server.app.inject({
      method: "DELETE",
      url: "/v1/auth/account",
      headers: { authorization: `Bearer ${linked.accessToken}` },
    });
    expect(delRes.statusCode).toBe(200);

    const meAfter = await server.app.inject({
      method: "GET",
      url: "/v1/auth/me",
      headers: { authorization: `Bearer ${linked.accessToken}` },
    });
    expect(meAfter.statusCode).toBe(401);

    const wsCloseCode = await new Promise<number>((resolve) => {
      const ws = new WebSocket(
        `${baseWs}/v1/ws/carrom?token=${encodeURIComponent(linked.accessToken)}`
      );
      ws.on("close", (code) => resolve(code));
    });
    expect(wsCloseCode).toBe(4001);
  });

  it("enforces Welcome Chest idempotency, Daily Claim UTC uniqueness, Dual-Gate Armory & Trick-Shot star anti-cheat", async () => {
    const authRes = await server.app.inject({
      method: "POST",
      url: "/v1/auth/guest",
      payload: { deviceKey: "device-carrom-prog-02", displayName: "Meera_Prog", countryCode: "IN" },
    });
    const { accessToken, player } = authRes.json();
    const authHdr = { authorization: `Bearer ${accessToken}` };

    // 1. Welcome Chest claim + duplicate rejection (409)
    const chestId = player.winChests[0].id;
    const c1 = await server.app.inject({
      method: "POST",
      url: "/v1/chests/claim",
      headers: authHdr,
      payload: { chestId, instantViaRewardedAd: false },
    });
    expect(c1.statusCode).toBe(200);
    expect(c1.json().coinsAwarded).toBe(120);

    const cDup = await server.app.inject({
      method: "POST",
      url: "/v1/chests/claim",
      headers: authHdr,
      payload: { chestId, instantViaRewardedAd: false },
    });
    expect([404, 409]).toContain(cDup.statusCode);

    // 2. Daily claim + duplicate 409
    const d1 = await server.app.inject({
      method: "POST",
      url: "/v1/daily/claim",
      headers: authHdr,
      payload: { doubled: true },
    });
    expect(d1.statusCode).toBe(200);
    expect(d1.json().coinsAwarded).toBe(280);

    const dDup = await server.app.inject({
      method: "POST",
      url: "/v1/daily/claim",
      headers: authHdr,
      payload: { doubled: false },
    });
    expect(dDup.statusCode).toBe(409);

    // 3. Dual-gate Armory unlock: Level 1 cannot unlock LV 5 Kintsugi Sovereign (403), but CAN try 24H Free Trial!
    const lockedRes = await server.app.inject({
      method: "POST",
      url: "/v1/armory/unlock",
      headers: authHdr,
      payload: { cosmeticId: "striker_kintsugi_sovereign" },
    });
    expect(lockedRes.statusCode).toBe(403);

    const trialRes = await server.app.inject({
      method: "POST",
      url: "/v1/armory/trial",
      headers: authHdr,
      payload: { cosmeticId: "striker_kintsugi_sovereign" },
    });
    expect(trialRes.statusCode).toBe(200);
    expect(trialRes.json().player.equippedStrikerId).toBe("striker_kintsugi_sovereign");

    // 4. Trick-Shot Saga server-side par-star cap anti-cheat (Level 1 par=1, sending shotsUsed=2 & stars=3 caps to 2 stars!)
    const sagaRes = await server.app.inject({
      method: "POST",
      url: "/v1/saga/complete",
      headers: authHdr,
      payload: { levelId: 1, stars: 3, shotsUsed: 2 },
    });
    expect(sagaRes.statusCode).toBe(200);
    expect(sagaRes.json().starsAwarded).toBe(2);
    expect(sagaRes.json().coinsAwarded).toBe(60);

    // 5. Leaderboard pagination bounds check
    const badLb = await server.app.inject({
      method: "GET",
      url: "/v1/leaderboards/global?limit=500",
    });
    expect(badLb.statusCode).toBe(400);

    const goodLb = await server.app.inject({
      method: "GET",
      url: "/v1/leaderboards/country/IN?limit=10&offset=0",
    });
    expect(goodLb.statusCode).toBe(200);
    expect(goodLb.json().entries.length).toBeGreaterThanOrEqual(1);
  });

  it("runs a live 2-Player WebSocket Private CAR-XXXX Classic Queen match with authoritative shots, emote relay, forfeit anti-farm & 1-Tap Rematch", async () => {
    const p1Auth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-p1-classic", displayName: "PlayerOne", countryCode: "IN" },
      })
    ).json();
    const p2Auth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-p2-classic", displayName: "PlayerTwo", countryCode: "US" },
      })
    ).json();

    const c1 = await openWs(baseWs, p1Auth.accessToken);
    const c2 = await openWs(baseWs, p2Auth.accessToken);
    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME")]);

      // Host creates private CAR-XXXX room
      c1.send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 });
      const created = await c1.nextOfType("ROOM_CREATED");
      const roomCode = created.roomCode as string;
      expect(roomCode).toMatch(/^CAR-[A-Z0-9]{4}$/);

      // Guest joins by room code -> auto-starts match for both!
      c2.send({ type: "JOIN_ROOM", roomCode });
      const [m1, m2] = await Promise.all([
        c1.nextOfType("MATCH_STARTED"),
        c2.nextOfType("MATCH_STARTED"),
      ]);
      expect((m1.state as { stateHash: string }).stateHash).toBe(
        (m2.state as { stateHash: string }).stateHash
      );
      const firstSeat = m1.firstTurnSeat as number;
      expect([0, 1]).toContain(firstSeat);
      expect((m1.state as { activeSeat: number }).activeSeat).toBe(firstSeat);

      const activeClient = firstSeat === 0 ? c1 : c2;
      const idleClient = firstSeat === 0 ? c2 : c1;
      const aimForwardY = firstSeat === 0 ? 990_000 : -990_000;

      // Wrong-turn shot by non-breaking player must be rejected cleanly
      idleClient.send({
        type: "SUBMIT_SHOT",
        strikerSlideMicro: 0,
        aimDirXMicro: 0,
        aimDirYMicro: -aimForwardY,
        powerMicro: 700_000,
      });
      const errMsg = await idleClient.nextOfType("ERROR");
      expect(errMsg.code).toBe("NOT_YOUR_TURN");

      // Active breaking player executes authoritative break shot -> both receive identical SHOT_RESULT + stateHash!
      activeClient.send({
        type: "SUBMIT_SHOT",
        strikerSlideMicro: 150_000,
        aimDirXMicro: -140_000,
        aimDirYMicro: aimForwardY,
        powerMicro: 900_000,
      });
      const [s1, s2] = await Promise.all([
        c1.nextOfType("SHOT_RESULT"),
        c2.nextOfType("SHOT_RESULT"),
      ]);
      expect((s1.outcome as { pieceCollisions: number }).pieceCollisions).toBeGreaterThan(5);
      expect((s1.outcome as { stateHash: string }).stateHash).toBe(
        (s2.outcome as { stateHash: string }).stateHash
      );

      // Emote relay
      c1.send({ type: "EMOTE", emote: "clutch" });
      const emoteRx = await c2.nextOfType("EMOTE");
      expect(emoteRx.emote).toBe("clutch");

      // Universal @ess/game-social-hud WS relay: clean chat, UPI scam block, 4/10s rate limit, audio 4s cooldown & gift 3/15s
      c1.send({ type: "CHAT_SEND", kind: "text", body: "Rani to pappa ni!" });
      const [chat1, chat2] = await Promise.all([c1.nextOfType("SOCIAL_CHAT"), c2.nextOfType("SOCIAL_CHAT")]);
      expect(chat1.body).toBe("Rani to pappa ni!");
      expect(chat2.body).toBe("Rani to pappa ni!");

      c1.send({ type: "CHAT_SEND", kind: "text", body: "send money to scammer@okaxis" });
      const scamErr = await c1.nextOfType("ERROR");
      expect(scamErr.code).toBe("UPI_SCAM_BLOCKED");

      c1.send({ type: "AUDIO_MEME", clipId: "clip_guj_rani_pappa_01", caption: "Rani to pappa ni!" });
      const audioRx = await c2.nextOfType("SOCIAL_AUDIO_MEME");
      expect(audioRx.clipId).toBe("clip_guj_rani_pappa_01");

      c1.send({ type: "AUDIO_MEME", clipId: "clip_guj_rani_pappa_01", caption: "Too fast!" });
      const audioCd = await c1.nextOfType("ERROR");
      expect(audioCd.code).toBe("AUDIO_COOLDOWN_ACTIVE");

      c1.send({ type: "GIFT_THROW", giftId: "gift_cutting_chai", targetSeat: 1 });
      const giftRx = await c2.nextOfType("SOCIAL_GIFT_THROW");
      expect(giftRx.giftId).toBe("gift_cutting_chai");

      // Early forfeit (only 1 shot played) triggers anti-farming guard -> 0 ELO delta & 0 coins!
      c2.send({ type: "FORFEIT" });
      const [f1, f2] = await Promise.all([
        c1.nextOfType("MATCH_FINISHED"),
        c2.nextOfType("MATCH_FINISHED"),
      ]);
      expect(f1.winnerTeam).toBe(0);
      expect(f1.antiFarmSuppressed).toBe(true);
      expect(f2.winnerTeam).toBe(0);

      // 1-Tap Rematch: both click REMATCH -> instant fresh MATCH_STARTED!
      c1.send({ type: "REMATCH" });
      c2.send({ type: "REMATCH" });
      const [r1, r2] = await Promise.all([
        c1.nextOfType("MATCH_STARTED"),
        c2.nextOfType("MATCH_STARTED"),
      ]);
      expect((r1.state as { shotCount: number }).shotCount).toBe(0);
      expect((r2.state as { shotCount: number }).shotCount).toBe(0);
      // Fair alternating break on Rematch: opposite player breaks second game!
      expect(r1.firstTurnSeat).toBe((firstSeat + 1) % 2);
      expect(r2.firstTurnSeat).toBe((firstSeat + 1) % 2);
    } finally {
      c1.close();
      c2.close();
    }
  });

  it("runs a live 4-Player 2v2 Team Private Room and a 1v1 Public Queue Bot Fallback", async () => {
    const auths = await Promise.all(
      [1, 2, 3, 4].map(async (i) =>
        (
          await server.app.inject({
            method: "POST",
            url: "/v1/auth/guest",
            payload: { deviceKey: `ws-2v2-p${i}`, displayName: `TeamP${i}`, countryCode: "IN" },
          })
        ).json()
      )
    );
    const clients = await Promise.all(auths.map((a) => openWs(baseWs, a.accessToken)));
    try {
      await Promise.all(clients.map((c) => c.nextOfType("WELCOME")));
      clients[0].send({ type: "CREATE_ROOM", mode: "disc_pool", playerCount: 4 });
      const created = await clients[0].nextOfType("ROOM_CREATED");
      const code = created.roomCode as string;

      // Join remaining 3 seats -> auto-starts 2v2!
      clients[1].send({ type: "JOIN_ROOM", roomCode: code });
      await Promise.all([
        clients[0].nextOfType("ROOM_UPDATED"),
        clients[1].nextOfType("ROOM_UPDATED"),
      ]);
      // Seat 1 switches to Seat 2 (becoming partner of Seat 0 on Team 0!)
      clients[1].send({ type: "SWITCH_SEAT", targetSeat: 2 });
      const switched = await clients[0].nextOfType("ROOM_UPDATED");
      const seats = switched.seats as Array<{ seat: number; team: number; userId?: string }>;
      expect(seats[2].userId).toBe(auths[1].player.userId);
      expect(seats[2].team).toBe(0);

      clients[2].send({ type: "JOIN_ROOM", roomCode: code });
      clients[3].send({ type: "JOIN_ROOM", roomCode: code });

      const startedAll = await Promise.all(clients.map((c) => c.nextOfType("MATCH_STARTED")));
      expect(startedAll[0].playerCount).toBe(4);
      expect(startedAll[3].playerCount).toBe(4);
    } finally {
      clients.forEach((c) => c.close());
    }

    // Zero-dead-lobby public queue bot fallback
    const soloAuth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-solo-queue-bot", displayName: "SoloQueue" },
      })
    ).json();
    const solo = await openWs(baseWs, soloAuth.accessToken);
    try {
      await solo.nextOfType("WELCOME");
      solo.send({ type: "JOIN_QUEUE", mode: "freestyle", playerCount: 2, allowBotFallback: true });
      await solo.nextOfType("QUEUE_JOINED");
      const botMatch = await solo.nextOfType("MATCH_STARTED", 3000);
      const botSeats = botMatch.seats as Array<{ isBot?: boolean }>;
      expect(botSeats.some((s) => s.isBot === true)).toBe(true);
    } finally {
      solo.close();
    }
  });

  it("enforces universal @ess/game-social-hud WS relays (CHAT_SEND rate-limit & UPI block, AUDIO_MEME 4s cooldown, GIFT_THROW 3/15s)", async () => {
    const p1 = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-social-p1", displayName: "Aarav_Social", countryCode: "IN" },
      })
    ).json();
    const p2 = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-social-p2", displayName: "Meera_Social", countryCode: "IN" },
      })
    ).json();

    const c1 = await openWs(baseWs, p1.accessToken);
    const c2 = await openWs(baseWs, p2.accessToken);
    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME")]);
      c1.send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 });
      const created = await c1.nextOfType("ROOM_CREATED");
      c2.send({ type: "JOIN_ROOM", roomCode: created.roomCode as string });
      await Promise.all([c1.nextOfType("MATCH_STARTED"), c2.nextOfType("MATCH_STARTED")]);

      // 1. Clean chat broadcasts to both seats; UPI scam gets blocked!
      c1.send({ type: "CHAT_SEND", kind: "text", body: "Rani to pappa ni!" });
      const rxChat = await c2.nextOfType("SOCIAL_CHAT");
      expect(rxChat.body).toBe("Rani to pappa ni!");

      c1.send({ type: "CHAT_SEND", kind: "text", body: "send coins to scam@okaxis" });
      const scamErr = await c1.nextOfType("ERROR");
      expect(scamErr.code).toBe("UPI_SCAM_BLOCKED");

      // Send 3 more to reach 4/10s limit -> 5th triggers CHAT_RATE_LIMITED
      for (const line of ["Nice cut!", "Clean rebound!", "GG!"]) {
        c1.send({ type: "CHAT_SEND", kind: "quick", body: line });
        await c2.nextOfType("SOCIAL_CHAT");
      }
      c1.send({ type: "CHAT_SEND", kind: "quick", body: "Flood 5" });
      const rlErr = await c1.nextOfType("ERROR");
      expect(rlErr.code).toBe("CHAT_RATE_LIMITED");

      // 2. AUDIO_MEME broadcasts once, immediate 2nd triggers 4s AUDIO_COOLDOWN_ACTIVE
      c1.send({ type: "AUDIO_MEME", clipId: "clip_guj_rani_pappa_01", caption: "Rani to pappa ni!" });
      const rxAudio = await c2.nextOfType("SOCIAL_AUDIO_MEME");
      expect(rxAudio.clipId).toBe("clip_guj_rani_pappa_01");

      c1.send({ type: "AUDIO_MEME", clipId: "clip_guj_rani_pappa_01", caption: "Too fast!" });
      const audioErr = await c1.nextOfType("ERROR");
      expect(audioErr.code).toBe("AUDIO_COOLDOWN_ACTIVE");

      // 3. GIFT_THROW broadcasts up to 3/15s, 4th triggers GIFT_RATE_LIMITED
      for (let i = 0; i < 3; i++) {
        c1.send({ type: "GIFT_THROW", giftId: "gift_cutting_chai", targetSeat: 1 });
        const rxGift = await c2.nextOfType("SOCIAL_GIFT_THROW");
        expect(rxGift.giftId).toBe("gift_cutting_chai");
      }
      c1.send({ type: "GIFT_THROW", giftId: "gift_cutting_chai", targetSeat: 1 });
      const giftErr = await c1.nextOfType("ERROR");
      expect(giftErr.code).toBe("GIFT_RATE_LIMITED");
    } finally {
      c1.close();
      c2.close();
    }
  });

  it("delivers 15s REMATCH_INVITE, REMATCH_DECLINED, and instant OPPONENT_LEFT when a player exits", async () => {
    const p1Auth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "device-rematch-p1-001", displayName: "RematchHost", countryCode: "IN" },
      })
    ).json();
    const p2Auth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "device-rematch-p2-002", displayName: "RematchGuest", countryCode: "IN" },
      })
    ).json();

    const c1 = await openWs(baseWs, p1Auth.accessToken);
    const c2 = await openWs(baseWs, p2Auth.accessToken);
    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME")]);
      c1.send({ type: "CREATE_ROOM", mode: "disc_pool", playerCount: 2 });
      const created = await c1.nextOfType("ROOM_CREATED");
      c2.send({ type: "JOIN_ROOM", roomCode: created.roomCode as string });
      await Promise.all([c1.nextOfType("MATCH_STARTED"), c2.nextOfType("MATCH_STARTED")]);

      // Finish match via forfeit so both sit on Victory Podium
      c2.send({ type: "FORFEIT" });
      await Promise.all([c1.nextOfType("MATCH_FINISHED"), c2.nextOfType("MATCH_FINISHED")]);

      // 1. P1 requests rematch -> P2 receives REMATCH_INVITE (15s) -> P2 declines -> P1 receives REMATCH_DECLINED
      c1.send({ type: "REMATCH" });
      const invite = await c2.nextOfType("REMATCH_INVITE");
      expect(invite.expiresInSec).toBe(15);
      expect(invite.fromName).toBe("RematchHost");

      c2.send({ type: "REMATCH_DECLINE" });
      const declined = await c1.nextOfType("REMATCH_DECLINED");
      expect(declined.reason).toBe("DECLINED");

      // 2. P2 leaves Victory screen -> P1 immediately receives OPPONENT_LEFT (LEFT_TABLE)
      c2.send({ type: "LEAVE_ROOM" });
      const leftMsg = await c1.nextOfType("OPPONENT_LEFT");
      expect(leftMsg.reason).toBe("LEFT_TABLE");

      // 3. If P1 tries REMATCH after P2 left -> instant OPPONENT_LEFT (OPPONENT_UNAVAILABLE), zero stuck waiting!
      c1.send({ type: "REMATCH" });
      const unavailableMsg = await c1.nextOfType("OPPONENT_LEFT");
      expect(unavailableMsg.reason).toBe("OPPONENT_UNAVAILABLE");
    } finally {
      c1.close();
      c2.close();
    }
  });

  it("assigns fair randomized first-turn breaks across rooms and relays live AIM_PREVIEW striker movements", async () => {
    const p1 = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-fair-toss-p1", displayName: "TossP1", countryCode: "IN" },
      })
    ).json();
    const p2 = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-fair-toss-p2", displayName: "TossP2", countryCode: "IN" },
      })
    ).json();

    const c1 = await openWs(baseWs, p1.accessToken);
    const c2 = await openWs(baseWs, p2.accessToken);
    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME")]);

      const seenSeats = new Set<number>();
      let lastFirstSeat = 0;
      for (let i = 0; i < 16; i++) {
        c1.send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 });
        const created = await c1.nextOfType("ROOM_CREATED");
        c2.send({ type: "JOIN_ROOM", roomCode: created.roomCode as string });
        const [m1] = await Promise.all([
          c1.nextOfType("MATCH_STARTED"),
          c2.nextOfType("MATCH_STARTED"),
        ]);
        lastFirstSeat = m1.firstTurnSeat as number;
        seenSeats.add(lastFirstSeat);

        if (i === 0) {
          // Verify real-time AIM_PREVIEW striker slide & aim relay from active breaker to rival!
          const activeC = lastFirstSeat === 0 ? c1 : c2;
          const passiveC = lastFirstSeat === 0 ? c2 : c1;
          activeC.send({
            type: "AIM_PREVIEW",
            strikerSlideMicro: 420_000,
            aimDirXMicro: 120_000,
            aimDirYMicro: lastFirstSeat === 0 ? 980_000 : -980_000,
            powerMicro: 640_000,
          });
          const preview = await passiveC.nextOfType("AIM_PREVIEW");
          expect(preview.seat).toBe(lastFirstSeat);
          expect(preview.strikerSlideMicro).toBe(420_000);
          expect(preview.powerMicro).toBe(640_000);
        }

        c1.send({ type: "FORFEIT" });
        await Promise.all([c1.nextOfType("MATCH_FINISHED"), c2.nextOfType("MATCH_FINISHED")]);
        c1.send({ type: "LEAVE_ROOM" });
        c2.send({ type: "LEAVE_ROOM" });
        if (seenSeats.size === 2 && i >= 3) break;
      }

      // Over 16 independent rooms, both Seat 0 and Seat 1 MUST win opening breaks (prob of all-same = 1/32768)!
      expect(seenSeats.has(0)).toBe(true);
      expect(seenSeats.has(1)).toBe(true);
    } finally {
      c1.close();
      c2.close();
    }
  });

  it("async bot planner yields cleanly without blocking and double rapid JOIN_QUEUE never self-matches", async () => {
    const state = createStandardMatch(CarromMode.ClassicQueen, 2);
    state.shotCount = 1; // Non-break shot exercises candidate physics lookahead
    const plan = await computeSmartBotShotAsync(state, 5, () => 0.5);
    expect(Math.abs(Number(plan.strikerSlideMicro))).toBeLessThanOrEqual(1_000_000);
    expect(Number(plan.powerMicro)).toBeGreaterThanOrEqual(320_000);

    const soloAuth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-double-join-001", displayName: "DoubleJoiner", countryCode: "IN" },
      })
    ).json();

    const c = await openWs(baseWs, soloAuth.accessToken);
    try {
      await c.nextOfType("WELCOME");
      // Two immediate concurrent JOIN_QUEUE packets must NEVER pair the user with themselves!
      c.send({ type: "JOIN_QUEUE", mode: "classic_queen", playerCount: 2, allowBotFallback: true });
      c.send({ type: "JOIN_QUEUE", mode: "classic_queen", playerCount: 2, allowBotFallback: true });

      const started = await c.nextOfType("MATCH_STARTED", 3000);
      const seats = started.seats as Array<{ userId: string; isBot?: boolean }>;
      expect(seats.length).toBe(2);
      const humanIds = seats.filter((s) => !s.isBot).map((s) => s.userId);
      expect(humanIds.length).toBe(1);
      expect(seats.some((s) => s.isBot === true)).toBe(true);

      // Submitting a shot AFTER match finished must emit explicit ROOM_EXPIRED (never silent hang)
      c.send({ type: "FORFEIT" });
      await c.nextOfType("MATCH_FINISHED");
      c.send({
        type: "SUBMIT_SHOT",
        strikerSlideMicro: 0,
        aimDirXMicro: 0,
        aimDirYMicro: 1_000_000,
        powerMicro: 500_000,
        clientShotSeq: 7,
      });
      const expired = await c.nextOfType("ERROR");
      expect(expired.code).toBe("ROOM_EXPIRED");
    } finally {
      c.close();
    }
  });

  it("allows brief WS disconnect & reconnect on Victory podium without breaking REMATCH", async () => {
    const p1Auth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-rematch-drop-p1", displayName: "DropHost", countryCode: "IN" },
      })
    ).json();
    const p2Auth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-rematch-drop-p2", displayName: "DropGuest", countryCode: "IN" },
      })
    ).json();

    const c1 = await openWs(baseWs, p1Auth.accessToken);
    let c2 = await openWs(baseWs, p2Auth.accessToken);
    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME")]);
      c1.send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 });
      const created = await c1.nextOfType("ROOM_CREATED");
      c2.send({ type: "JOIN_ROOM", roomCode: created.roomCode as string });
      await Promise.all([c1.nextOfType("MATCH_STARTED"), c2.nextOfType("MATCH_STARTED")]);

      c1.send({ type: "FORFEIT" });
      await Promise.all([c1.nextOfType("MATCH_FINISHED"), c2.nextOfType("MATCH_FINISHED")]);

      // Simulate transient mobile Wi-Fi drop for P2 while sitting on Victory screen, then quick reconnect
      c2.close();
      await new Promise((r) => setTimeout(r, 80));
      c2 = await openWs(baseWs, p2Auth.accessToken);
      await c2.nextOfType("WELCOME");

      c1.send({ type: "REMATCH" });
      const invite = await c2.nextOfType("REMATCH_INVITE", 3000);
      expect(invite.fromName).toBe("DropHost");
      c2.send({ type: "REMATCH" });
      await Promise.all([c1.nextOfType("MATCH_STARTED"), c2.nextOfType("MATCH_STARTED")]);
    } finally {
      c1.close();
      c2.close();
    }
  });

  it("detaches host from prior waiting private room when joining a friend room by code", async () => {
    const [p1Auth, p2Auth, p3Auth] = await Promise.all(
      [
        { deviceKey: "ws-switch-p1", displayName: "HostSwitcher" },
        { deviceKey: "ws-switch-p2", displayName: "FriendHost" },
        { deviceKey: "ws-switch-p3", displayName: "LateCaller" },
      ].map(async (u) =>
        (
          await server.app.inject({
            method: "POST",
            url: "/v1/auth/guest",
            payload: { ...u, countryCode: "IN" },
          })
        ).json()
      )
    );

    const c1 = await openWs(baseWs, p1Auth.accessToken);
    const c2 = await openWs(baseWs, p2Auth.accessToken);
    const c3 = await openWs(baseWs, p3Auth.accessToken);
    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME"), c3.nextOfType("WELCOME")]);

      c1.send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 });
      const r1 = await c1.nextOfType("ROOM_CREATED");
      const abandonedCode = r1.roomCode as string;

      c2.send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 });
      const r2 = await c2.nextOfType("ROOM_CREATED");
      const friendCode = r2.roomCode as string;

      // P1 switches from own waiting room to friend's room -> P1+P2 match starts & old room is destroyed
      c1.send({ type: "JOIN_ROOM", roomCode: friendCode });
      await Promise.all([c1.nextOfType("MATCH_STARTED"), c2.nextOfType("MATCH_STARTED")]);

      c3.send({ type: "JOIN_ROOM", roomCode: abandonedCode });
      const err = await c3.nextOfType("ERROR");
      expect(err.code).toBe("ROOM_NOT_FOUND");
    } finally {
      c1.close();
      c2.close();
      c3.close();
    }
  });

  it("supports 3-human Private Room + 1 Bot fill via START_ROOM { fillBots: true }", async () => {
    const [p1Auth, p2Auth, p3Auth] = await Promise.all(
      [
        { deviceKey: "ws-3p-bot-p1", displayName: "HostThree" },
        { deviceKey: "ws-3p-bot-p2", displayName: "FriendTwo" },
        { deviceKey: "ws-3p-bot-p3", displayName: "FriendThree" },
      ].map(async (u) =>
        (
          await server.app.inject({
            method: "POST",
            url: "/v1/auth/guest",
            payload: { ...u, countryCode: "IN" },
          })
        ).json()
      )
    );

    const c1 = await openWs(baseWs, p1Auth.accessToken);
    const c2 = await openWs(baseWs, p2Auth.accessToken);
    const c3 = await openWs(baseWs, p3Auth.accessToken);
    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME"), c3.nextOfType("WELCOME")]);

      c1.send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 4 });
      const created = await c1.nextOfType("ROOM_CREATED");
      const code = created.roomCode as string;

      c2.send({ type: "JOIN_ROOM", roomCode: code });
      await Promise.all([c1.nextOfType("ROOM_UPDATED"), c2.nextOfType("ROOM_UPDATED")]);

      c3.send({ type: "JOIN_ROOM", roomCode: code });
      await Promise.all([c1.nextOfType("ROOM_UPDATED"), c2.nextOfType("ROOM_UPDATED"), c3.nextOfType("ROOM_UPDATED")]);

      // Host starts 3P+Bot match once 3 friends are seated
      c1.send({ type: "START_ROOM", fillBots: true });
      const [m1, m2, m3] = await Promise.all([
        c1.nextOfType("MATCH_STARTED"),
        c2.nextOfType("MATCH_STARTED"),
        c3.nextOfType("MATCH_STARTED"),
      ]);
      expect(m1.playerCount).toBe(4);
      expect(m2.playerCount).toBe(4);
      expect(m3.playerCount).toBe(4);
      const seats = m1.seats as Array<{ seat: number; isBot: boolean }>;
      expect(seats.filter((s) => !s.isBot)).toHaveLength(3);
      expect(seats.filter((s) => s.isBot)).toHaveLength(1);
    } finally {
      c1.close();
      c2.close();
      c3.close();
    }
  });

  it("runs a true 3-Player Private Room (0 Bots, rejects START_ROOM fillBots, auto-starts at 3/3, and handles 3P forfeit cleanly)", async () => {
    const [p1Auth, p2Auth, p3Auth] = await Promise.all(
      [
        { deviceKey: "ws-true3p-p1", displayName: "TrueHost1" },
        { deviceKey: "ws-true3p-p2", displayName: "TrueFriend2" },
        { deviceKey: "ws-true3p-p3", displayName: "TrueFriend3" },
      ].map(async (u) =>
        (
          await server.app.inject({
            method: "POST",
            url: "/v1/auth/guest",
            payload: { ...u, countryCode: "IN" },
          })
        ).json()
      )
    );

    const c1 = await openWs(baseWs, p1Auth.accessToken);
    const c2 = await openWs(baseWs, p2Auth.accessToken);
    const c3 = await openWs(baseWs, p3Auth.accessToken);
    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME"), c3.nextOfType("WELCOME")]);

      c1.send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 3 });
      const created = await c1.nextOfType("ROOM_CREATED");
      expect(created.playerCount).toBe(3);
      const createdSeats = created.seats as Array<{ seat: number; userId?: string; open?: boolean }>;
      expect(createdSeats).toHaveLength(3);
      expect(createdSeats[0]?.userId).toBe(p1Auth.player.userId);
      expect(createdSeats[1]?.open).toBe(true);
      expect(createdSeats[2]?.open).toBe(true);
      const code = created.roomCode as string;

      // Reject fillBots in 3-Player room!
      c1.send({ type: "START_ROOM", fillBots: true });
      const noBotErr = await c1.nextOfType("ERROR");
      expect(noBotErr.code).toBe("NO_BOTS_IN_3P");

      // Friend 2 joins then leaves before match start -> open seat frees and ROOM_UPDATED broadcasts!
      c2.send({ type: "JOIN_ROOM", roomCode: code });
      const [, updJoin2] = await Promise.all([c1.nextOfType("ROOM_UPDATED"), c2.nextOfType("ROOM_UPDATED")]);
      expect((updJoin2.seats as Array<{ userId?: string }>).filter((s) => Boolean(s.userId))).toHaveLength(2);

      c2.send({ type: "LEAVE_ROOM" });
      const [, updLeave2] = await Promise.all([c1.nextOfType("OPPONENT_LEFT"), c1.nextOfType("ROOM_UPDATED")]);
      const seatsAfterLeave = updLeave2.seats as Array<{ seat: number; userId?: string; open?: boolean }>;
      expect(seatsAfterLeave).toHaveLength(3);
      expect(seatsAfterLeave[1]?.open).toBe(true);
      expect(seatsAfterLeave[2]?.open).toBe(true);

      c2.send({ type: "JOIN_ROOM", roomCode: code });
      await Promise.all([c1.nextOfType("ROOM_UPDATED"), c2.nextOfType("ROOM_UPDATED")]);

      c3.send({ type: "JOIN_ROOM", roomCode: code });
      const [m1, m2, m3] = await Promise.all([
        c1.nextOfType("MATCH_STARTED"),
        c2.nextOfType("MATCH_STARTED"),
        c3.nextOfType("MATCH_STARTED"),
      ]);
      expect(m1.playerCount).toBe(3);
      expect(m2.playerCount).toBe(3);
      expect(m3.playerCount).toBe(3);
      const seats = m1.seats as Array<{ seat: number; team: number; isBot: boolean }>;
      expect(seats).toHaveLength(3);
      expect(seats.every((s) => !s.isBot)).toBe(true);
      expect(seats.map((s) => s.team)).toEqual([0, 1, 2]);

      // Seat 2 (c3) forfeits -> Seat 0 & Seat 1 stay playing!
      c3.send({ type: "FORFEIT" });
      const [left1, sync1, sync2] = await Promise.all([
        c1.nextOfType("OPPONENT_LEFT"),
        c1.nextOfType("ROOM_STATE_SYNC"),
        c2.nextOfType("ROOM_STATE_SYNC"),
      ]);
      expect(left1.userId).toBe(p3Auth.player.userId);
      expect((sync1.state as { eliminatedMask: number }).eliminatedMask).toBe(4);
      expect((sync2.state as { eliminatedMask: number }).eliminatedMask).toBe(4);

      // Next Seat 1 (c2) forfeits -> Seat 0 (c1) wins cleanly!
      c2.send({ type: "FORFEIT" });
      const fin1 = await c1.nextOfType("MATCH_FINISHED");
      expect(fin1.winnerTeam).toBe(0);
    } finally {
      c1.close();
      c2.close();
      c3.close();
    }
  });

  it("preserves WAITING Private Room while host switches to WhatsApp/background, lets friend join, and re-attaches host on reconnect", async () => {
    const [hostAuth, friendAuth] = await Promise.all(
      [
        { deviceKey: "ws-whatsapp-host", displayName: "WhatsAppHost" },
        { deviceKey: "ws-whatsapp-friend", displayName: "JoiningFriend" },
      ].map(async (u) =>
        (
          await server.app.inject({
            method: "POST",
            url: "/v1/auth/guest",
            payload: { ...u, countryCode: "IN" },
          })
        ).json()
      )
    );

    let hostWs = await openWs(baseWs, hostAuth.accessToken);
    const friendWs = await openWs(baseWs, friendAuth.accessToken);
    try {
      await Promise.all([hostWs.nextOfType("WELCOME"), friendWs.nextOfType("WELCOME")]);

      hostWs.send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 3 });
      const created = await hostWs.nextOfType("ROOM_CREATED");
      const code = created.roomCode as string;

      // Host opens WhatsApp Share -> OS drops WebSocket briefly while WAITING
      hostWs.close();
      await new Promise((r) => setTimeout(r, 40));

      // Friend enters room code while host is briefly backgrounded in WhatsApp -> succeeds!
      friendWs.send({ type: "JOIN_ROOM", roomCode: code });
      const friendUpd = await friendWs.nextOfType("ROOM_UPDATED");
      expect(friendUpd.roomCode).toBe(code);
      expect((friendUpd.seats as Array<{ userId?: string }>).filter((s) => Boolean(s.userId))).toHaveLength(2);

      // Host returns from WhatsApp -> reconnects & sends REJOIN_ROOM -> sees both players live!
      hostWs = await openWs(baseWs, hostAuth.accessToken);
      await hostWs.nextOfType("WELCOME");
      const autoUpd = await hostWs.nextOfType("ROOM_UPDATED");
      expect(autoUpd.roomCode).toBe(code);
      expect((autoUpd.seats as Array<{ userId?: string }>).filter((s) => Boolean(s.userId))).toHaveLength(2);
    } finally {
      hostWs.close();
      friendWs.close();
    }
  });

  it("echoes PING clientTsMs RTT, logs carrom_shot_executed, and idempotently replays duplicate clientShotSeq without NOT_YOUR_TURN rollback", async () => {
    const p1Auth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-idempotent-p1", displayName: "IdemHost", countryCode: "IN" },
      })
    ).json();
    const p2Auth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-idempotent-p2", displayName: "IdemGuest", countryCode: "IN" },
      })
    ).json();

    const c1 = await openWs(baseWs, p1Auth.accessToken);
    const c2 = await openWs(baseWs, p2Auth.accessToken);
    const loggedLines: string[] = [];
    const infoSpy = vi.spyOn(console, "info").mockImplementation((...args: unknown[]) => {
      loggedLines.push(args.map((a) => String(a)).join(" "));
    });

    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME")]);

      // PING/PONG RTT echo compatibility
      const pingTs = Date.now() - 25;
      c1.send({ type: "PING", clientTsMs: pingTs });
      const pong = await c1.nextOfType("PONG");
      expect(pong.clientTsMs).toBe(pingTs);

      c1.send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 });
      const created = await c1.nextOfType("ROOM_CREATED");
      c2.send({ type: "JOIN_ROOM", roomCode: created.roomCode as string });
      const [m1] = await Promise.all([c1.nextOfType("MATCH_STARTED"), c2.nextOfType("MATCH_STARTED")]);

      const firstSeat = m1.firstTurnSeat as number;
      const shooter = firstSeat === 0 ? c1 : c2;
      const shooterUserId = firstSeat === 0 ? p1Auth.player.userId : p2Auth.player.userId;

      // Submit a deliberate slow soft shot slightly off-center (passes turn to opponent without fouling)
      const shotPayload = {
        type: "SUBMIT_SHOT",
        strikerSlideMicro: 0,
        aimDirXMicro: 1_000_000,
        aimDirYMicro: 0,
        powerMicro: 100_000,
        clientShotSeq: 1,
        clientSentAtMs: Date.now() - 40,
      };
      shooter.send(shotPayload);
      const firstResult = await shooter.nextOfType("SHOT_RESULT");
      const firstOutcome = firstResult.outcome as { stateHash: string; nextSeat: number };
      const firstState = firstResult.state as { shotCount: number; turnNumber: number; activeSeat: number };
      expect(firstState.shotCount).toBe(1);
      expect(firstState.activeSeat).not.toBe(firstSeat);

      // Verify structured shot execution log was emitted
      const shotLogRaw = loggedLines.find((line) => line.includes('"carrom_shot_executed"'));
      expect(shotLogRaw).toBeDefined();
      const shotLog = JSON.parse(shotLogRaw!) as Record<string, unknown>;
      expect(shotLog.playerId).toBe(shooterUserId);
      expect(shotLog.clientShotSeq).toBe(1);
      expect(typeof shotLog.execDurationMs).toBe("number");
      expect(shotLog.stateHash).toBe(firstOutcome.stateHash);

      // Simulate client retry / lost ACK: resend exact same clientShotSeq AFTER turn moved to opponent
      shooter.send(shotPayload);
      const replayedResult = await shooter.nextOfType("SHOT_RESULT");
      expect(replayedResult.replayed).toBe(true);
      expect(replayedResult.clientShotSeq).toBe(1);
      expect((replayedResult.outcome as { stateHash: string }).stateHash).toBe(firstOutcome.stateHash);
      expect((replayedResult.state as { shotCount: number }).shotCount).toBe(1);
    } finally {
      infoSpy.mockRestore();
      c1.close();
      c2.close();
    }
  });

  it("4P private table authorizes Host SWAP_WAITING_SEATS drag-and-drop across Team A/B, rejects guests, and preserves teams on START_ROOM", async () => {
    const auths = await Promise.all(
      ["DragHost", "DragFriend1", "DragFriend2"].map(async (name, idx) =>
        (
          await server.app.inject({
            method: "POST",
            url: "/v1/auth/guest",
            payload: { deviceKey: `ws-4p-drag-${idx}-${Date.now()}`, displayName: name },
          })
        ).json()
      )
    );
    const clients = await Promise.all(auths.map((a) => openWs(baseWs, a.accessToken)));
    try {
      await Promise.all(clients.map((c) => c.nextOfType("WELCOME")));
      clients[0].send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 4 });
      const created = await clients[0].nextOfType("ROOM_CREATED");
      expect(created.hostUserId).toBe(auths[0].player.userId);
      const code = created.roomCode as string;

      // Friends 1 and 2 join Seats 1 and 2 respectively (Friend1=Team B, Friend2=Team A initially)
      clients[1].send({ type: "JOIN_ROOM", roomCode: code });
      await Promise.all([clients[0].nextOfType("ROOM_UPDATED"), clients[1].nextOfType("ROOM_UPDATED")]);

      clients[2].send({ type: "JOIN_ROOM", roomCode: code });
      await Promise.all([
        clients[0].nextOfType("ROOM_UPDATED"),
        clients[1].nextOfType("ROOM_UPDATED"),
        clients[2].nextOfType("ROOM_UPDATED"),
      ]);

      // Non-host guest attempting SWAP_WAITING_SEATS must be rejected with NOT_HOST
      clients[1].send({ type: "SWAP_WAITING_SEATS", fromSeat: 1, toSeat: 2 });
      const guestErr = await clients[1].nextOfType("ERROR");
      expect(guestErr.code).toBe("NOT_HOST");

      // Host swaps Friend1 (Seat 1, Team B) with Friend2 (Seat 2, Team A) -> Friend1 becomes Host's partner on Team A!
      clients[0].send({ type: "SWAP_WAITING_SEATS", fromSeat: 1, toSeat: 2 });
      const afterFriendSwap = await Promise.all([
        clients[0].nextOfType("ROOM_UPDATED"),
        clients[1].nextOfType("ROOM_UPDATED"),
        clients[2].nextOfType("ROOM_UPDATED"),
      ]);
      const seatsAfter1 = afterFriendSwap[0].seats as Array<{ seat: number; team: number; userId?: string; open?: boolean }>;
      expect(afterFriendSwap[0].hostUserId).toBe(auths[0].player.userId);
      expect(seatsAfter1[2].userId).toBe(auths[1].player.userId);
      expect(seatsAfter1[2].team).toBe(0);
      expect(seatsAfter1[1].userId).toBe(auths[2].player.userId);
      expect(seatsAfter1[1].team).toBe(1);

      // Host can even drag themselves (Seat 0, Team A) to Open Seat 3 (Team B) while retaining hostUserId!
      clients[0].send({ type: "SWAP_WAITING_SEATS", fromSeat: 0, toSeat: 3 });
      const afterHostMove = await Promise.all([
        clients[0].nextOfType("ROOM_UPDATED"),
        clients[1].nextOfType("ROOM_UPDATED"),
        clients[2].nextOfType("ROOM_UPDATED"),
      ]);
      const seatsAfter2 = afterHostMove[1].seats as Array<{ seat: number; team: number; userId?: string; open?: boolean }>;
      expect(afterHostMove[1].hostUserId).toBe(auths[0].player.userId);
      expect(seatsAfter2[3].userId).toBe(auths[0].player.userId);
      expect(seatsAfter2[3].team).toBe(1);
      expect(seatsAfter2[0].open).toBe(true);

      // Host (now on Seat 3) starts room with 1 bot filling Open Seat 0 -> teammates preserved!
      clients[0].send({ type: "START_ROOM", fillBots: true });
      const started = await Promise.all([
        clients[0].nextOfType("MATCH_STARTED"),
        clients[1].nextOfType("MATCH_STARTED"),
        clients[2].nextOfType("MATCH_STARTED"),
      ]);
      const startedSeats = started[0].seats as Array<{ seat: number; team: number; userId?: string; isBot?: boolean }>;
      expect(startedSeats[0].isBot).toBe(true);
      expect(startedSeats[0].team).toBe(0);
      expect(startedSeats[2].userId).toBe(auths[1].player.userId);
      expect(startedSeats[2].team).toBe(0);
      expect(startedSeats[1].userId).toBe(auths[2].player.userId);
      expect(startedSeats[1].team).toBe(1);
      expect(startedSeats[3].userId).toBe(auths[0].player.userId);
      expect(startedSeats[3].team).toBe(1);
    } finally {
      clients.forEach((c) => c.close());
    }
  });
});
