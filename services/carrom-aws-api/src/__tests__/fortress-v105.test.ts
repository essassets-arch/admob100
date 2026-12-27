import crypto from "node:crypto";
import { afterAll, beforeAll, describe, expect, it } from "vitest";
import WebSocket from "ws";
import { buildCarromApp, type BuiltCarromServer } from "../app.js";
import {
  CarromMode,
  POCKETS,
  PieceKind,
  QueenState,
  ShotRejectReason,
  createStandardMatch,
  executeShot,
  getStrikerBaselinePosition,
} from "../engine/carromEngine.js";
import { computeSmartBotShot } from "../modules/carrom/carromBotBrain.js";
import { AdMobSsvVerifier } from "../modules/progression/admobSsvService.js";

interface WsClient {
  ws: WebSocket;
  queue: Array<Record<string, unknown>>;
  nextOfType(type: string, timeoutMs?: number): Promise<Record<string, unknown>>;
  send(msg: Record<string, unknown>): void;
  close(): void;
}

async function openWs(baseWsUrl: string, token: string): Promise<WsClient> {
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

describe("Carrom Clash v1.0.5 Fortress — Security, AdMob ECDSA SSV, Escrow, Timers & Rules", () => {
  const { publicKey, privateKey } = crypto.generateKeyPairSync("ec", {
    namedCurve: "prime256v1",
  });
  const pubPem = publicKey.export({ type: "spki", format: "pem" }).toString();
  const ssvVerifier = new AdMobSsvVerifier(async (keyId) => (keyId === 3335741209 ? pubPem : null));

  let server: BuiltCarromServer;
  let baseWs: string;

  beforeAll(async () => {
    server = await buildCarromApp(
      {
        NODE_ENV: "test",
        PORT: "4202",
        ALLOW_DEV_OAUTH_TOKENS: "true",
        ADMOB_SSV_ENFORCE: "false",
      },
      undefined,
      ssvVerifier
    );
    const addr = await server.app.listen({ port: 0, host: "127.0.0.1" });
    baseWs = addr.replace("http://", "ws://");
  });

  afterAll(async () => {
    await server.app.close();
  });

  it("blocks guest takeover after OAuth link, awards one-time +500 social bonus, and issues single-use OAuth tickets", async () => {
    const g1 = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "device-takeover-guard-01", displayName: "TakeoverTest", countryCode: "IN" },
      })
    ).json();
    expect(g1.player.coins).toBe(500);
    expect(g1.player.socialLinkBonusClaimed).toBe(false);

    // Link Google -> +500 one-time bonus -> coins = 1000
    const linked = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/oauth/link",
        headers: { authorization: `Bearer ${g1.accessToken}` },
        payload: { provider: "google", idToken: "dev:takeover01:user@example.com:VerifiedUser" },
      })
    ).json();
    expect(linked.player.coins).toBe(1000);
    expect(linked.player.socialLinkBonusClaimed).toBe(true);
    expect(linked.refreshToken).toBeTruthy();

    // Attacker trying POST /v1/auth/guest with leaked deviceKey MUST get 403 ACCOUNT_REQUIRES_OAUTH!
    const hijackAttempt = await server.app.inject({
      method: "POST",
      url: "/v1/auth/guest",
      payload: { deviceKey: "device-takeover-guard-01" },
    });
    expect(hijackAttempt.statusCode).toBe(403);
    expect(hijackAttempt.json().code).toBe("ACCOUNT_REQUIRES_OAUTH");

    // Issue 60s opaque OAuth launch ticket -> startUrl has NO JWT, single-use enforced
    const ticketRes = await server.app.inject({
      method: "POST",
      url: "/v1/auth/oauth/ticket",
      headers: { authorization: `Bearer ${linked.accessToken}` },
      payload: { provider: "google" },
    });
    expect(ticketRes.statusCode).toBe(200);
    const tk = ticketRes.json();
    expect(tk.ticket).toBeTruthy();
    expect(tk.startUrl).not.toContain(linked.accessToken);

    // First consumption fails 503 (no Google secret in test env) after consuming ticket; replay MUST be 401!
    const start1 = await server.app.inject({
      method: "GET",
      url: `/v1/auth/oauth/start/google?ticket=${encodeURIComponent(tk.ticket)}`,
    });
    expect(start1.statusCode).toBe(503);

    const startReplay = await server.app.inject({
      method: "GET",
      url: `/v1/auth/oauth/start/google?ticket=${encodeURIComponent(tk.ticket)}`,
    });
    expect(startReplay.statusCode).toBe(401);
  });

  it("verifies Google AdMob ECDSA SSV callbacks and enforces strict SSV when ADMOB_SSV_ENFORCE=true", async () => {
    const strictServer = await buildCarromApp(
      {
        NODE_ENV: "test",
        PORT: "4203",
        ALLOW_DEV_OAUTH_TOKENS: "true",
        ADMOB_SSV_ENFORCE: "true",
      },
      undefined,
      ssvVerifier
    );
    try {
      const auth = (
        await strictServer.app.inject({
          method: "POST",
          url: "/v1/auth/guest",
          payload: { deviceKey: "device-ssv-strict-01", displayName: "SsvPlayer", countryCode: "IN" },
        })
      ).json();
      const hdr = { authorization: `Bearer ${auth.accessToken}` };

      // Without SSV grant -> rewarded spin MUST be rejected 403 ADMOB_SSV_REQUIRED
      const blockedSpin = await strictServer.app.inject({
        method: "POST",
        url: "/v1/hooks/spin",
        headers: hdr,
        payload: { usedRewardedAd: true },
      });
      expect(blockedSpin.statusCode).toBe(403);
      expect(blockedSpin.json().code).toBe("ADMOB_SSV_REQUIRED");

      // Tampered SSV signature MUST return 403
      const baseQuery = `ad_network=5450213213286189855&ad_unit=ca-app-pub-9661048212416719/111&custom_data=lucky_spin&reward_amount=1&reward_item=Coins&timestamp=1796135137&transaction_id=tx-ssv-001&user_id=${auth.player.userId}`;
      const badSsv = await strictServer.app.inject({
        method: "GET",
        url: `/v1/admob/ssv-callback?${baseQuery}&signature=AAAA_INVALID_SIG&key_id=3335741209`,
      });
      expect(badSsv.statusCode).toBe(403);

      // Valid ECDSA-SHA256 signed SSV callback -> 200 recorded=true (replay -> recorded=false)
      const signer = crypto.createSign("SHA256");
      signer.update(Buffer.from(baseQuery, "utf8"));
      signer.end();
      const sigB64Url = signer.sign(privateKey).toString("base64url");

      const okSsv = await strictServer.app.inject({
        method: "GET",
        url: `/v1/admob/ssv-callback?${baseQuery}&signature=${sigB64Url}&key_id=3335741209`,
      });
      expect(okSsv.statusCode).toBe(200);
      expect(okSsv.json().recorded).toBe(true);

      const dupSsv = await strictServer.app.inject({
        method: "GET",
        url: `/v1/admob/ssv-callback?${baseQuery}&signature=${sigB64Url}&key_id=3335741209`,
      });
      expect(dupSsv.statusCode).toBe(200);
      expect(dupSsv.json().recorded).toBe(false);

      // Now rewarded spin succeeds and consumes the grant!
      const okSpin = await strictServer.app.inject({
        method: "POST",
        url: "/v1/hooks/spin",
        headers: hdr,
        payload: { usedRewardedAd: true },
      });
      expect(okSpin.statusCode).toBe(200);
      expect(okSpin.json().coinsAwarded).toBeGreaterThanOrEqual(75);
      expect(okSpin.json().rewardedSpinsRemaining).toBe(1);

      // Second rewarded spin without another SSV grant MUST fail again!
      const secondBlocked = await strictServer.app.inject({
        method: "POST",
        url: "/v1/hooks/spin",
        headers: hdr,
        payload: { usedRewardedAd: true },
      });
      expect(secondBlocked.statusCode).toBe(403);
    } finally {
      await strictServer.app.close();
    }
  });

  it("enforces server-authoritative Lucky Spin, Coin Bucket, Vault, Saga zero-farming & social/offline proxies", async () => {
    const auth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "device-hooks-v105", displayName: "HookTester", countryCode: "IN" },
      })
    ).json();
    const hdr = { authorization: `Bearer ${auth.accessToken}` };

    // 1. Lucky Wheel: 1 free + 2 rewarded, then 409
    const free1 = await server.app.inject({ method: "POST", url: "/v1/hooks/spin", headers: hdr, payload: { usedRewardedAd: false } });
    expect(free1.statusCode).toBe(200);
    expect(free1.json().freeSpinsRemaining).toBe(0);

    const free2 = await server.app.inject({ method: "POST", url: "/v1/hooks/spin", headers: hdr, payload: { usedRewardedAd: false } });
    expect(free2.statusCode).toBe(409);

    const ad1 = await server.app.inject({ method: "POST", url: "/v1/hooks/spin", headers: hdr, payload: { usedRewardedAd: true } });
    expect(ad1.statusCode).toBe(200);
    const ad2 = await server.app.inject({ method: "POST", url: "/v1/hooks/spin", headers: hdr, payload: { usedRewardedAd: true } });
    expect(ad2.statusCode).toBe(200);
    const ad3 = await server.app.inject({ method: "POST", url: "/v1/hooks/spin", headers: hdr, payload: { usedRewardedAd: true } });
    expect(ad3.statusCode).toBe(409);

    // 2. Coin Bucket: empty at t=0 -> 409; full after 3.5h -> 600 coins (1200 doubled)
    const emptyBucket = await server.app.inject({ method: "POST", url: "/v1/hooks/bucket/claim", headers: hdr, payload: { doubled: false } });
    expect(emptyBucket.statusCode).toBe(409);

    const futureClaim = await server.store.claimCoinBucket(
      auth.player.userId,
      true,
      new Date(Date.now() + 4 * 3600 * 1000)
    );
    expect(futureClaim.coinsAwarded).toBe(1200);

    // 3. Golden Key Vault (< 10 keys -> 409)
    const vaultRes = await server.app.inject({ method: "POST", url: "/v1/hooks/vault/open", headers: hdr });
    expect(vaultRes.statusCode).toBe(409);

    // 4. Trick-Shot Saga repeat-star exploit closed: 1st clear pays 60, 2nd clear with 3 stars pays 0!
    const s1 = await server.app.inject({
      method: "POST",
      url: "/v1/saga/complete",
      headers: hdr,
      payload: { levelId: 1, stars: 1, shotsUsed: 3 },
    });
    expect(s1.statusCode).toBe(200);
    expect(s1.json().coinsAwarded).toBe(60);

    const s2 = await server.app.inject({
      method: "POST",
      url: "/v1/saga/complete",
      headers: hdr,
      payload: { levelId: 1, stars: 3, shotsUsed: 1 },
    });
    expect(s2.statusCode).toBe(200);
    expect(s2.json().coinsAwarded).toBe(0);

    // 5. Social report & offline XP proxies return 202/200 cleanly
    const rep = await server.app.inject({
      method: "POST",
      url: "/v1/social/report",
      headers: hdr,
      payload: { reportedUserId: "rival-1", reason: "Abusive chat", transcript: [] },
    });
    expect(rep.statusCode).toBe(202);

    const off = await server.app.inject({
      method: "POST",
      url: "/v1/offline/sync-xp",
      headers: hdr,
      payload: { subMode: "vs_bot", matchesCompleted: 1 },
    });
    expect(off.statusCode).toBe(200);
    expect(off.json().onlineCoinsAwarded).toBe(0);
  });

  it("enforces club stakes escrow, real live counts, audio moderation, gift debit, server turn timeout & 30s disconnect rejoin", async () => {
    const p1 = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-fortress-p1", displayName: "EscrowP1", countryCode: "IN" },
      })
    ).json();
    const p2 = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-fortress-p2", displayName: "EscrowP2", countryCode: "IN" },
      })
    ).json();

    const c1 = await openWs(baseWs, p1.accessToken);
    const c2 = await openWs(baseWs, p2.accessToken);
    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME")]);

      // 1. Club Level Lock (Dubai requires LV 8) & Insufficient Coins (Kolkata requires 1500)
      c1.send({ type: "JOIN_QUEUE", clubId: "dubai", mode: "classic_queen", playerCount: 2, allowBotFallback: false });
      expect((await c1.nextOfType("ERROR")).code).toBe("CLUB_LEVEL_LOCKED");

      c1.send({ type: "JOIN_QUEUE", clubId: "kolkata", mode: "classic_queen", playerCount: 2, allowBotFallback: false });
      expect((await c1.nextOfType("ERROR")).code).toBe("INSUFFICIENT_COINS");

      // 2. Both join Mumbai Gymkhana (entry 100, prize 200) -> escrow deducts 100 each (500 -> 400)!
      c1.send({ type: "JOIN_QUEUE", clubId: "mumbai", mode: "classic_queen", playerCount: 2, allowBotFallback: false });
      await c1.nextOfType("QUEUE_JOINED");
      c2.send({ type: "JOIN_QUEUE", clubId: "mumbai", mode: "classic_queen", playerCount: 2, allowBotFallback: false });
      await c2.nextOfType("QUEUE_JOINED");

      const [m1] = await Promise.all([c1.nextOfType("MATCH_STARTED"), c2.nextOfType("MATCH_STARTED")]);
      expect(m1.clubId).toBe("mumbai");
      expect(m1.entryCoins).toBe(100);
      expect(m1.prizeCoins).toBe(200);

      const p1Snap = await server.store.getPlayer(p1.player.userId);
      expect(p1Snap?.coins).toBe(400);

      // 3. Real live counts endpoint reflects active Mumbai table!
      const countsRes = await server.app.inject({ method: "GET", url: "/v1/clubs/live-counts" });
      expect(countsRes.statusCode).toBe(200);
      const mumbaiLive = countsRes.json().clubs.find((x: { id: string }) => x.id === "mumbai");
      expect(mumbaiLive.activeTables).toBeGreaterThanOrEqual(1);
      expect(mumbaiLive.activePlayers).toBeGreaterThanOrEqual(2);

      // 4. AUDIO_MEME blocks unapproved clipId & UPI scams in caption; GIFT_THROW blocks unknown gift & debits coins
      c1.send({ type: "AUDIO_MEME", clipId: "fake_unapproved_clip", caption: "Hello" });
      expect((await c1.nextOfType("ERROR")).code).toBe("AUDIO_CLIP_NOT_APPROVED");

      c1.send({ type: "AUDIO_MEME", clipId: "meme_rani_to_pappa_ni", caption: "pay me at scam@okaxis" });
      expect((await c1.nextOfType("ERROR")).code).toBe("UPI_SCAM_BLOCKED");

      c1.send({ type: "GIFT_THROW", giftId: "gift_nonexistent", targetSeat: 1 });
      expect((await c1.nextOfType("ERROR")).code).toBe("UNKNOWN_GIFT");

      c1.send({ type: "GIFT_THROW", giftId: "gift_royal_crown", targetSeat: 1 });
      const giftRx = await c2.nextOfType("SOCIAL_GIFT_THROW");
      expect(giftRx.seat).toBe(0);
      expect(giftRx.fromSeat).toBe(0);
      expect(giftRx.coinCost).toBe(100);
      expect((await server.store.getPlayer(p1.player.userId))?.coins).toBe(300);

      // 5. Disconnect Grace + seamless auto-rejoin (ROOM_STATE_SYNC + OPPONENT_RECONNECTED)
      server.hub.setDisconnectGraceMsForTest(800);
      c2.close();
      const reconnecting = await c1.nextOfType("OPPONENT_RECONNECTING");
      expect(reconnecting.userId).toBe(p2.player.userId);

      const c2Rejoined = await openWs(baseWs, p2.accessToken);
      try {
        await c2Rejoined.nextOfType("WELCOME");
        const [syncMsg, reconnectedMsg] = await Promise.all([
          c2Rejoined.nextOfType("ROOM_STATE_SYNC"),
          c1.nextOfType("OPPONENT_RECONNECTED"),
        ]);
        expect(syncMsg.roomId).toBe(m1.roomId);
        expect(reconnectedMsg.userId).toBe(p2.player.userId);

        // 6. Server-side turn timer advances turn on timeout!
        server.hub.setTurnTimeoutMsForTest(150);
        // Trigger a clean turn start via REJOIN/shot or create a quick timeout check:
        const curSeat = (syncMsg.state as { activeSeat: number }).activeSeat;
        const activeC = curSeat === 0 ? c1 : c2Rejoined;
        activeC.send({
          type: "SUBMIT_SHOT",
          strikerSlideMicro: 0,
          aimDirXMicro: 0,
          aimDirYMicro: curSeat === 0 ? 990_000 : -990_000,
          powerMicro: 450_000,
        });
        await Promise.all([c1.nextOfType("SHOT_RESULT"), c2Rejoined.nextOfType("SHOT_RESULT")]);
        const timeoutEvt = await c1.nextOfType("TURN_TIMEOUT", 1500);
        expect(timeoutEvt.timeoutsCount).toBe(1);
      } finally {
        server.hub.setTurnTimeoutMsForTest(25_000);
        server.hub.setDisconnectGraceMsForTest(30_000);
        c2Rejoined.close();
      }
    } finally {
      c1.close();
      c2.close();
    }
  });

  it("fixes 2v2 bot break shot on Seats 1 & 3 and ClassicQueen illegal opponent-last-puck clear", () => {
    // 1. 2v2 Seat 1 & Seat 3 break shot hits center rack cleanly (>5 collisions)
    for (const seat of [1, 3]) {
      const st = createStandardMatch(CarromMode.ClassicQueen, 4);
      st.activeSeat = seat;
      const plan = computeSmartBotShot(st, 3);
      expect(plan.shotKind).toBe("break");
      const out = executeShot(st, {
        seat,
        strikerSlideMicro: plan.strikerSlideMicro,
        aimDirXMicro: plan.aimDirXMicro,
        aimDirYMicro: plan.aimDirYMicro,
        powerMicro: plan.powerMicro,
      });
      expect(out.accepted).toBe(true);
      expect(out.pieceCollisions).toBeGreaterThanOrEqual(5);
    }

    // 2. ClassicQueen fair last-coin guard: Team 0 sinks Team 1's LAST Black puck while Queen is OnBoard -> returns 1 Black & passes turn!
    const st = createStandardMatch(CarromMode.ClassicQueen, 2);
    st.activeSeat = 0; // Team 0 (White)
    st.queenState = QueenState.OnBoard;
    const sPos = getStrikerBaselinePosition(0, 2, 0n);
    const pocket = POCKETS[0]; // top-right pocket
    // Place the single remaining black puck squarely on the exact line from striker to pocket (90% of the way)
    const targetX = sPos.x + ((pocket.x - sPos.x) * 90n) / 100n;
    const targetY = sPos.y + ((pocket.y - sPos.y) * 90n) / 100n;
    let keptOneBlack = false;
    for (const p of st.pieces) {
      if (p.kind === PieceKind.Black) {
        if (!keptOneBlack) {
          p.x = targetX;
          p.y = targetY;
          p.pocketed = false;
          keptOneBlack = true;
        } else {
          p.pocketed = true;
        }
      } else if (p.kind === PieceKind.White) {
        p.x = -250_000n;
        p.y = -150_000n;
        p.pocketed = false;
      } else if (p.kind === PieceKind.Queen) {
        p.x = -200_000n;
        p.y = 200_000n;
        p.pocketed = false;
      }
    }
    const out = executeShot(st, {
      seat: 0,
      strikerSlideMicro: 0n,
      aimDirXMicro: pocket.x - sPos.x,
      aimDirYMicro: pocket.y - sPos.y,
      powerMicro: 750_000n,
    });
    expect(out.accepted).toBe(true);
    expect(out.penaltyPiecesReturned).toBe(1);
    expect(out.extraTurnAwarded).toBe(false);
    expect(st.isFinished).toBe(false);
    expect(st.pieces.filter((p) => p.kind === PieceKind.Black && !p.pocketed).length).toBe(1);
  });

  it("syncs authoritative turnDurationMs/turnRemainingMs and guarantees strict single-turn bot behavior after timeout", async () => {
    const auth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-bot-timeout-fortress", displayName: "BotTimerTester", countryCode: "IN" },
      })
    ).json();

    server.hub.setTurnTimeoutMsForTest(220);
    const client = await openWs(baseWs, auth.accessToken);
    try {
      client.send({ type: "JOIN_QUEUE", mode: "classic_queen", playerCount: 2, clubId: "mumbai", allowBotFallback: true });
      const started = await client.nextOfType("MATCH_STARTED", 3000);
      expect(started.turnDurationMs).toBe(220);
      expect(started.turnRemainingMs).toBeGreaterThanOrEqual(0);
      expect(started.turnRemainingMs).toBeLessThanOrEqual(250);

      // If bot broke first, wait for bot's shot to pass turn back to human; if human broke first, let human time out once.
      const mySeat = (started.seats as Array<{ seat: number; userId: string }>).find((s) => s.userId === auth.player.userId)!.seat;
      let activeSeat = (started.state as { activeSeat: number }).activeSeat;
      let safety = 0;
      while (activeSeat !== mySeat && safety < 6) {
        const res = await client.nextOfType("SHOT_RESULT", 2000);
        expect(res.turnDurationMs).toBe(220);
        activeSeat = (res.state as { activeSeat: number }).activeSeat;
        safety++;
      }

      if (activeSeat === mySeat) {
        const toEvt = await client.nextOfType("TURN_TIMEOUT", 1500);
        expect(toEvt.timedOutSeat).toBe(mySeat);
        expect(toEvt.nextSeat).toBe(1 - mySeat);
        expect(toEvt.turnDurationMs).toBe(220);

        // Bot must execute its turn cleanly without stalling and only keep turn if it legally earned extraTurnAwarded.
        const botRes = await client.nextOfType("SHOT_RESULT", 2000);
        expect(botRes.seat).toBe(1 - mySeat);
        expect(botRes.turnDurationMs).toBe(220);
        const botOutcome = botRes.outcome as { extraTurnAwarded: boolean };
        const botState = botRes.state as { isFinished: boolean; activeSeat: number };
        if (!botOutcome.extraTurnAwarded && !botState.isFinished) {
          expect(botState.activeSeat).toBe(mySeat);
        }
      }
    } finally {
      server.hub.setTurnTimeoutMsForTest(25_000);
      client.close();
    }
  });

  it("isolates AIM_PREVIEW flood from SUBMIT_SHOT bucket, echoes clientShotSeq, and attaches state on rejections", async () => {
    const u1 = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-aim-flood-p1", displayName: "AimFloodP1", countryCode: "IN" },
      })
    ).json();
    const u2 = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-aim-flood-p2", displayName: "AimFloodP2", countryCode: "IN" },
      })
    ).json();

    const c1 = await openWs(baseWs, u1.accessToken);
    const c2 = await openWs(baseWs, u2.accessToken);
    try {
      c1.send({ type: "JOIN_QUEUE", mode: "classic_queen", playerCount: 2, clubId: "mumbai", allowBotFallback: false });
      c2.send({ type: "JOIN_QUEUE", mode: "classic_queen", playerCount: 2, clubId: "mumbai", allowBotFallback: false });
      const [m1, m2] = await Promise.all([c1.nextOfType("MATCH_STARTED", 3000), c2.nextOfType("MATCH_STARTED", 3000)]);
      expect(m1.roomId).toBe(m2.roomId);
      // Intro countdown contract is always present (0ms in test env, 3000ms live)
      expect(m1.introCountdownMs).toBe(0);
      expect(m2.introCountdownMs).toBe(0);

      const activeSeat = (m1.state as { activeSeat: number }).activeSeat;
      const seats = m1.seats as Array<{ seat: number; userId: string }>;
      const activeUserId = seats.find((s) => s.seat === activeSeat)!.userId;
      const activeClient = activeUserId === u1.player.userId ? c1 : c2;
      const passiveClient = activeClient === c1 ? c2 : c1;
      const aimForwardY = activeSeat === 0 ? 990_000 : -990_000;

      // 1. Wrong-turn rejection MUST return inline authoritative state + turn timing + echoed clientShotSeq
      passiveClient.send({
        type: "SUBMIT_SHOT",
        strikerSlideMicro: 0,
        aimDirXMicro: 0,
        aimDirYMicro: -aimForwardY,
        powerMicro: 650_000,
        clientShotSeq: 11,
      });
      const notYourTurnErr = await passiveClient.nextOfType("ERROR", 2000);
      expect(notYourTurnErr.code).toBe("NOT_YOUR_TURN");
      expect(notYourTurnErr.clientShotSeq).toBe(11);
      expect(notYourTurnErr.turnDurationMs).toBeGreaterThan(0);
      expect(notYourTurnErr.turnRemainingMs).toBeGreaterThanOrEqual(0);
      expect((notYourTurnErr.state as { activeSeat: number }).activeSeat).toBe(activeSeat);

      // 2. Engine-rejected shot (zero aim vector) MUST return SHOT_REJECTED with inline state + timing + clientShotSeq
      activeClient.send({
        type: "SUBMIT_SHOT",
        strikerSlideMicro: 0,
        aimDirXMicro: 0,
        aimDirYMicro: 0,
        powerMicro: 500_000,
        clientShotSeq: 12,
      });
      const rejected = await activeClient.nextOfType("SHOT_REJECTED", 2000);
      expect(rejected.rejectReason).toBe(ShotRejectReason.ZeroAimVector);
      expect(rejected.clientShotSeq).toBe(12);
      expect(rejected.turnDurationMs).toBeGreaterThan(0);
      expect((rejected.state as { activeSeat: number }).activeSeat).toBe(activeSeat);

      // Wait >200ms past shot anti-spam window before firing valid shot
      await new Promise((r) => setTimeout(r, 230));

      // 3. Blast 80 rapid AIM_PREVIEW frames + PING (previously guaranteed WS_RATE_LIMITED at frame 45!)
      for (let i = 0; i < 80; i++) {
        activeClient.send({
          type: "AIM_PREVIEW",
          strikerSlideMicro: ((i % 10) - 5) * 40_000,
          aimDirXMicro: (i % 5) * 20_000,
          aimDirYMicro: aimForwardY,
          powerMicro: 700_000,
        });
      }
      activeClient.send({ type: "PING" });
      await activeClient.nextOfType("PONG", 2000);

      // 4. Immediately fire SUBMIT_SHOT with clientShotSeq: 7 -> MUST succeed with zero WS_RATE_LIMITED!
      activeClient.send({
        type: "SUBMIT_SHOT",
        strikerSlideMicro: 0,
        aimDirXMicro: 0,
        aimDirYMicro: aimForwardY,
        powerMicro: 880_000,
        clientShotSeq: 7,
      });

      const [res1, res2] = await Promise.all([
        activeClient.nextOfType("SHOT_RESULT", 3000),
        passiveClient.nextOfType("SHOT_RESULT", 3000),
      ]);
      expect(res1.clientShotSeq).toBe(7);
      expect(res2.clientShotSeq).toBe(7);
      expect(res1.seat).toBe(activeSeat);
      expect((res1.state as { shotCount: number }).shotCount).toBe(1);
      expect(res1.turnDurationMs).toBeGreaterThan(0);

      const rateLimitErrors = activeClient.queue.filter(
        (m) => m.type === "ERROR" && m.code === "WS_RATE_LIMITED"
      );
      expect(rateLimitErrors.length).toBe(0);
    } finally {
      c1.close();
      c2.close();
    }
  });

  it("verifies POST /v1/hooks/rewarded-bonus catalog, idempotency, daily caps, and strict AdMob SSV enforcement", async () => {
    const auth = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "device-rewarded-bonus-v1011", displayName: "BonusTester", countryCode: "IN" },
      })
    ).json();
    const hdr = { authorization: `Bearer ${auth.accessToken}` };
    expect(auth.player.coins).toBe(500);
    expect(auth.player.goldenKeys).toBe(0);

    // 1. coin_rescue (+300 coins, cap 3/day) + idempotent replay (no double-credit or cap burn)
    const r1 = await server.app.inject({
      method: "POST",
      url: "/v1/hooks/rewarded-bonus",
      headers: hdr,
      payload: { bonusType: "coin_rescue", idempotencyKey: "rescue-key-1" },
    });
    expect(r1.statusCode).toBe(200);
    expect(r1.json().coinsAwarded).toBe(300);
    expect(r1.json().keysAwarded).toBe(0);
    expect(r1.json().dailyRemaining).toBe(2);
    expect(r1.json().replay).toBe(false);
    expect(r1.json().player.coins).toBe(800);

    const r1Replay = await server.app.inject({
      method: "POST",
      url: "/v1/hooks/rewarded-bonus",
      headers: hdr,
      payload: { bonusType: "coin_rescue", idempotencyKey: "rescue-key-1" },
    });
    expect(r1Replay.statusCode).toBe(200);
    expect(r1Replay.json().replay).toBe(true);
    expect(r1Replay.json().dailyRemaining).toBe(2);
    expect(r1Replay.json().player.coins).toBe(800);

    // 2. Exhaust coin_rescue cap (calls 2 & 3 -> 200, call 4 -> 429 REWARDED_DAILY_CAP)
    const r2 = await server.app.inject({
      method: "POST",
      url: "/v1/hooks/rewarded-bonus",
      headers: hdr,
      payload: { bonusType: "coin_rescue", idempotencyKey: "rescue-key-2" },
    });
    expect(r2.statusCode).toBe(200);
    expect(r2.json().dailyRemaining).toBe(1);

    const r3 = await server.app.inject({
      method: "POST",
      url: "/v1/hooks/rewarded-bonus",
      headers: hdr,
      payload: { bonusType: "coin_rescue", idempotencyKey: "rescue-key-3" },
    });
    expect(r3.statusCode).toBe(200);
    expect(r3.json().dailyRemaining).toBe(0);
    expect(r3.json().player.coins).toBe(1400);

    const r4Blocked = await server.app.inject({
      method: "POST",
      url: "/v1/hooks/rewarded-bonus",
      headers: hdr,
      payload: { bonusType: "coin_rescue", idempotencyKey: "rescue-key-4" },
    });
    expect(r4Blocked.statusCode).toBe(429);
    expect(r4Blocked.json().code).toBe("REWARDED_DAILY_CAP");

    // 3. chest_boost (+250 coins + 1 goldenKey) & match_consolation (+150 coins)
    const chestRes = await server.app.inject({
      method: "POST",
      url: "/v1/hooks/rewarded-bonus",
      headers: hdr,
      payload: { bonusType: "chest_boost", idempotencyKey: "chest-key-1" },
    });
    expect(chestRes.statusCode).toBe(200);
    expect(chestRes.json().coinsAwarded).toBe(250);
    expect(chestRes.json().keysAwarded).toBe(1);
    expect(chestRes.json().player.coins).toBe(1650);
    expect(chestRes.json().player.goldenKeys).toBe(1);

    const consolRes = await server.app.inject({
      method: "POST",
      url: "/v1/hooks/rewarded-bonus",
      headers: hdr,
      payload: { bonusType: "match_consolation", idempotencyKey: "consol-key-1" },
    });
    expect(consolRes.statusCode).toBe(200);
    expect(consolRes.json().coinsAwarded).toBe(150);
    expect(consolRes.json().dailyRemaining).toBe(4);
    expect(consolRes.json().player.coins).toBe(1800);

    // 4. Strict ADMOB_SSV_ENFORCE=true blocks unverified claim, then accepts SSV-verified grant
    const strictServer = await buildCarromApp(
      {
        NODE_ENV: "test",
        PORT: "4204",
        ALLOW_DEV_OAUTH_TOKENS: "true",
        ADMOB_SSV_ENFORCE: "true",
      },
      undefined,
      ssvVerifier
    );
    try {
      const strictAuth = (
        await strictServer.app.inject({
          method: "POST",
          url: "/v1/auth/guest",
          payload: { deviceKey: "device-rewarded-ssv-v1011", displayName: "StrictBonus", countryCode: "IN" },
        })
      ).json();
      const sHdr = { authorization: `Bearer ${strictAuth.accessToken}` };

      const blocked = await strictServer.app.inject({
        method: "POST",
        url: "/v1/hooks/rewarded-bonus",
        headers: sHdr,
        payload: { bonusType: "coin_rescue", idempotencyKey: "strict-rescue-1" },
      });
      expect(blocked.statusCode).toBe(403);
      expect(blocked.json().code).toBe("ADMOB_SSV_REQUIRED");

      const baseQuery = `ad_network=5450213213286189855&ad_unit=ca-app-pub-9661048212416719/111&custom_data=coin_rescue&reward_amount=300&reward_item=Coins&timestamp=1796135138&transaction_id=tx-ssv-bonus-001&user_id=${strictAuth.player.userId}`;
      const signer = crypto.createSign("SHA256");
      signer.update(Buffer.from(baseQuery, "utf8"));
      signer.end();
      const sigB64Url = signer.sign(privateKey).toString("base64url");

      const ssvAck = await strictServer.app.inject({
        method: "GET",
        url: `/v1/admob/ssv-callback?${baseQuery}&signature=${sigB64Url}&key_id=3335741209`,
      });
      expect(ssvAck.statusCode).toBe(200);
      expect(ssvAck.json().recorded).toBe(true);

      // AdMob Console "Verify URL" dummy ping (no user_id, valid ECDSA signature) MUST return 200 without granting coins
      const probeQuery = "ad_network=5450213213286189855&ad_unit=1234567890&reward_amount=300&reward_item=Coins&timestamp=1796135139&transaction_id=tx-console-probe";
      const probeSigner = crypto.createSign("SHA256");
      probeSigner.update(Buffer.from(probeQuery, "utf8"));
      probeSigner.end();
      const probeSig = probeSigner.sign(privateKey).toString("base64url");
      const probeOk = await strictServer.app.inject({
        method: "GET",
        url: `/v1/admob/ssv-callback?${probeQuery}&signature=${probeSig}&key_id=3335741209`,
      });
      expect(probeOk.statusCode).toBe(200);
      expect(probeOk.json().recorded).toBe(false);
      expect(probeOk.json().verificationProbe).toBe(true);

      const probeForged = await strictServer.app.inject({
        method: "GET",
        url: `/v1/admob/ssv-callback?${probeQuery}&signature=FORGED_SIG&key_id=3335741209`,
      });
      expect(probeForged.statusCode).toBe(403);

      const allowed = await strictServer.app.inject({
        method: "POST",
        url: "/v1/hooks/rewarded-bonus",
        headers: sHdr,
        payload: { bonusType: "coin_rescue", idempotencyKey: "strict-rescue-1" },
      });
      expect(allowed.statusCode).toBe(200);
      expect(allowed.json().verifiedViaSsv).toBe(true);
      expect(allowed.json().player.coins).toBe(800);
    } finally {
      await strictServer.app.close();
    }
  });

  it("enforces Bug 3 club level/coin bounds with telemetry on JOIN_QUEUE and rejects broke REMATCH before broadcasting REMATCH_INVITE", async () => {
    const rematchServer = await buildCarromApp(
      {
        NODE_ENV: "test",
        PORT: "4205",
        ALLOW_DEV_OAUTH_TOKENS: "true",
        ADMOB_SSV_ENFORCE: "false",
      },
      undefined,
      ssvVerifier
    );
    const addr = await rematchServer.app.listen({ port: 0, host: "127.0.0.1" });
    const wsUrl = addr.replace("http://", "ws://");
    rematchServer.hub.setTurnTimeoutMsForTest(250);

    const p1 = (
      await rematchServer.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "bug3-rematch-p1", displayName: "JaipurP1", countryCode: "IN" },
      })
    ).json();
    const p2 = (
      await rematchServer.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "bug3-rematch-p2", displayName: "JaipurP2", countryCode: "IN" },
      })
    ).json();

    const c1 = await openWs(wsUrl, p1.accessToken);
    const c2 = await openWs(wsUrl, p2.accessToken);

    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME")]);

      // 1. JOIN_QUEUE with insufficient coins (500 < 1500 Kolkata) & locked level (Lv1 < Lv8 Dubai) return currentCoins/requiredCoins
      c1.send({ type: "JOIN_QUEUE", clubId: "kolkata", mode: "classic_queen", playerCount: 2, allowBotFallback: false });
      const errCoins = await c1.nextOfType("ERROR");
      expect(errCoins.code).toBe("INSUFFICIENT_COINS");
      expect(errCoins.clubId).toBe("kolkata");
      expect(errCoins.currentCoins).toBe(500);
      expect(errCoins.requiredCoins).toBe(1500);

      c1.send({ type: "JOIN_QUEUE", clubId: "dubai", mode: "classic_queen", playerCount: 2, allowBotFallback: false });
      const errLvl = await c1.nextOfType("ERROR");
      expect(errLvl.code).toBe("CLUB_LEVEL_LOCKED");
      expect(errLvl.clubId).toBe("dubai");
      expect(errLvl.currentLevel).toBe(1);
      expect(errLvl.requiredLevel).toBe(8);
      expect(errLvl.currentCoins).toBe(500);
      expect(errLvl.requiredCoins).toBe(50000);

      // 2. Both players join Jaipur (500 entryCoins each -> both go 500 -> 0 during match; loser finishes at 0, winner at 1000)
      c1.send({ type: "JOIN_QUEUE", clubId: "jaipur", mode: "classic_queen", playerCount: 2, allowBotFallback: false });
      c2.send({ type: "JOIN_QUEUE", clubId: "jaipur", mode: "classic_queen", playerCount: 2, allowBotFallback: false });

      const [m1, m2] = await Promise.all([
        c1.nextOfType("MATCH_STARTED", 4000),
        c2.nextOfType("MATCH_STARTED", 4000),
      ]);
      expect(m1.clubId).toBe("jaipur");
      expect(m1.entryCoins).toBe(500);
      expect(m2.entryCoins).toBe(500);

      // Play 2 quick horizontal baseline shots so shotCount >= 2 (disabling antiFarmSuppressed so Jaipur payout settles real 0 vs 1000 coins)
      const seats = m1.seats as Array<{ seat: number; team: number; userId: string }>;
      const seat0IsC1 = seats[0].userId === p1.player.userId;
      const seatToClient = (seat: number) => ((seat === 0) === seat0IsC1 ? c1 : c2);
      const firstSeat = m1.firstTurnSeat as number;
      seatToClient(firstSeat).send({
        type: "SUBMIT_SHOT",
        strikerSlideMicro: 0,
        aimDirXMicro: 1_000_000,
        aimDirYMicro: 0,
        powerMicro: 120_000,
        clientShotSeq: 1,
      });
      await Promise.all([c1.nextOfType("SHOT_RESULT", 3000), c2.nextOfType("SHOT_RESULT", 3000)]);

      const secondSeat = 1 - firstSeat;
      seatToClient(secondSeat).send({
        type: "SUBMIT_SHOT",
        strikerSlideMicro: 0,
        aimDirXMicro: 1_000_000,
        aimDirYMicro: 0,
        powerMicro: 120_000,
        clientShotSeq: 2,
      });
      await Promise.all([c1.nextOfType("SHOT_RESULT", 3000), c2.nextOfType("SHOT_RESULT", 3000)]);

      rematchServer.hub.setTurnTimeoutMsForTest(70);

      // Let 3 consecutive turn timeouts end the match legitimately (both clients stay in room!)
      const [over1, over2] = await Promise.all([
        c1.nextOfType("MATCH_FINISHED", 5000),
        c2.nextOfType("MATCH_FINISHED", 5000),
      ]);
      expect(over1.antiFarmSuppressed).toBe(false);
      const winnerTeam = over1.winnerTeam as number;
      expect(over2.winnerTeam).toBe(winnerTeam);

      const loserSeat = seats.find((s) => s.team !== winnerTeam)!;
      const loserClient = seatToClient(loserSeat.seat);
      const winnerClient = seatToClient(1 - loserSeat.seat);

      const winnerInvitesBefore = winnerClient.queue.filter((m) => m.type === "REMATCH_INVITE").length;

      // 3. Broke loser (0 coins) clicks REMATCH -> MUST get immediate INSUFFICIENT_COINS with zero REMATCH_INVITE leaked to winner!
      loserClient.send({ type: "REMATCH" });
      const rematchErr = await loserClient.nextOfType("ERROR", 2000);
      expect(rematchErr.code).toBe("INSUFFICIENT_COINS");
      expect(rematchErr.clubId).toBe("jaipur");
      expect(rematchErr.currentCoins).toBe(0);
      expect(rematchErr.requiredCoins).toBe(500);

      await new Promise((r) => setTimeout(r, 80));
      const winnerInvitesAfter = winnerClient.queue.filter((m) => m.type === "REMATCH_INVITE").length;
      expect(winnerInvitesAfter).toBe(winnerInvitesBefore);
    } finally {
      c1.close();
      c2.close();
      await rematchServer.app.close();
    }
  });

  it("includes clubId, currentLevel, requiredLevel, currentCoins, requiredCoins when async launchMatchedRoom debitMatchEntry fails", async () => {
    const debitFailServer = await buildCarromApp(
      {
        NODE_ENV: "test",
        PORT: "4206",
        ALLOW_DEV_OAUTH_TOKENS: "true",
        ADMOB_SSV_ENFORCE: "false",
      },
      undefined,
      ssvVerifier
    );
    const addr = await debitFailServer.app.listen({ port: 0, host: "127.0.0.1" });
    const wsUrl = addr.replace("http://", "ws://");

    const p1 = (
      await debitFailServer.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "bug3-async-debit-p1", displayName: "AsyncP1", countryCode: "IN" },
      })
    ).json();
    const p2 = (
      await debitFailServer.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "bug3-async-debit-p2", displayName: "AsyncP2", countryCode: "IN" },
      })
    ).json();

    // Start both players with 500 coins, queue for Jaipur (500 entry), then spend p2's coins before debit fires
    const c1 = await openWs(wsUrl, p1.accessToken);
    const c2 = await openWs(wsUrl, p2.accessToken);

    try {
      await Promise.all([c1.nextOfType("WELCOME"), c2.nextOfType("WELCOME")]);

      const origDebit = debitFailServer.store.debitMatchEntry.bind(debitFailServer.store);
      let tripped = false;
      debitFailServer.store.debitMatchEntry = async (userId, clubId, matchRef) => {
        if (!tripped && userId === p2.player.userId) {
          tripped = true;
          await debitFailServer.app.inject({
            method: "POST",
            url: "/v1/cosmetics/purchase",
            headers: { authorization: `Bearer ${p2.accessToken}` },
            payload: { itemId: "striker_jade_royal" },
          }).catch(() => undefined);
          // Also force snapshot coins < 500 cleanly via store if cosmetic wasn't affordable
          const p2Rec = await debitFailServer.store.getPlayer(userId);
          if (p2Rec && p2Rec.coins >= 500) {
            await origDebit(userId, "jaipur", `${matchRef}_race_drain`);
          }
        }
        return origDebit(userId, clubId, matchRef);
      };

      c1.send({ type: "JOIN_QUEUE", clubId: "jaipur", mode: "classic_queen", playerCount: 2, allowBotFallback: false });
      c2.send({ type: "JOIN_QUEUE", clubId: "jaipur", mode: "classic_queen", playerCount: 2, allowBotFallback: false });

      const [c1Err, c2Err] = await Promise.all([
        c1.nextOfType("ERROR", 4000),
        c2.nextOfType("ERROR", 4000),
      ]);
      expect(c1Err.code).toBe("MATCH_CANCELLED_REFUNDED");
      expect(c2Err.code).toBe("INSUFFICIENT_COINS");
      expect(c2Err.clubId).toBe("jaipur");
      expect(c2Err.currentLevel).toBe(1);
      expect(c2Err.requiredLevel).toBe(1);
      expect(c2Err.currentCoins).toBe(0);
      expect(c2Err.requiredCoins).toBe(500);
    } finally {
      c1.close();
      c2.close();
      await debitFailServer.app.close();
    }
  });

  it("recovers OAuth-linked account after refresh-token loss via unauthenticated POST /v1/auth/oauth/signin without relaxing ACCOUNT_REQUIRES_OAUTH", async () => {
    const g1 = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "device-deadlock-repro-01", displayName: "DeadlockUser", countryCode: "IN" },
      })
    ).json();

    // Link Gmail -> coins jump from 500 to 1000
    const linked = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/oauth/link",
        headers: { authorization: `Bearer ${g1.accessToken}` },
        payload: { provider: "google", idToken: "dev:gmail_recovery_99:player@gmail.com:RahulClub" },
      })
    ).json();
    expect(linked.player.userId).toBe(g1.player.userId);
    expect(linked.player.coins).toBe(1000);

    // Simulate expired/revoked refresh token + app relaunch hitting /v1/auth/guest
    await server.store.revokeAllRefreshTokens(linked.player.userId);
    const failedRefresh = await server.app.inject({
      method: "POST",
      url: "/v1/auth/refresh",
      payload: { refreshToken: linked.refreshToken },
    });
    expect(failedRefresh.statusCode).toBe(401);

    // Security invariant: /v1/auth/guest MUST stay 403 ACCOUNT_REQUIRES_OAUTH!
    const blockedGuest = await server.app.inject({
      method: "POST",
      url: "/v1/auth/guest",
      payload: { deviceKey: "device-deadlock-repro-01" },
    });
    expect(blockedGuest.statusCode).toBe(403);
    expect(blockedGuest.json().code).toBe("ACCOUNT_REQUIRES_OAUTH");

    // Unauthenticated OAuth sign-in recovers the exact cloud account without needing a guest JWT!
    const recoveredRes = await server.app.inject({
      method: "POST",
      url: "/v1/auth/oauth/signin",
      payload: {
        provider: "google",
        idToken: "dev:gmail_recovery_99:player@gmail.com:RahulClub",
        countryCode: "IN",
      },
    });
    expect(recoveredRes.statusCode).toBe(200);
    const recovered = recoveredRes.json();
    expect(recovered.player.userId).toBe(linked.player.userId);
    expect(recovered.player.coins).toBe(1000);
    expect(recovered.accessToken).toBeTruthy();
    expect(recovered.refreshToken).toBeTruthy();

    // New refresh token rotates cleanly & new access token connects to WebSocket!
    const rotatedRes = await server.app.inject({
      method: "POST",
      url: "/v1/auth/refresh",
      payload: { refreshToken: recovered.refreshToken },
    });
    expect(rotatedRes.statusCode).toBe(200);
    expect(rotatedRes.json().player.userId).toBe(linked.player.userId);

    const wsClient = await openWs(baseWs, recovered.accessToken);
    try {
      const welcome = await wsClient.nextOfType("WELCOME");
      expect(welcome.userId).toBe(linked.player.userId);
    } finally {
      wsClient.close();
    }

    // Brand-new OAuth user signing in directly without a prior guest account gets starter + social bonus cleanly
    const freshOAuthRes = await server.app.inject({
      method: "POST",
      url: "/v1/auth/oauth/signin",
      payload: {
        provider: "apple",
        idToken: "dev:fresh_apple_user_77:fresh@icloud.com:AnyaApple",
        countryCode: "US",
      },
    });
    expect(freshOAuthRes.statusCode).toBe(200);
    const freshOAuth = freshOAuthRes.json();
    expect(freshOAuth.player.coins).toBe(1000);
    expect(freshOAuth.player.socialLinkBonusClaimed).toBe(true);
    expect(freshOAuth.player.linkedProviders).toContain("apple");
  });

  it("supports unauthenticated browser OAuth PKCE tickets with PoP pollSecret and pre-registered PENDING state (zero early 404)", async () => {
    // Request launch ticket WITHOUT Bearer JWT (e.g. device blocked by ACCOUNT_REQUIRES_OAUTH)
    const ticketRes = await server.app.inject({
      method: "POST",
      url: "/v1/auth/oauth/ticket",
      payload: { provider: "google" },
    });
    expect(ticketRes.statusCode).toBe(200);
    const tk = ticketRes.json();
    expect(tk.mode).toBe("signin");
    expect(tk.ticket).toBeTruthy();
    expect(tk.sessionId).toBeTruthy();
    expect(tk.pollSecret).toBeTruthy();
    expect(tk.startUrl).not.toContain(tk.pollSecret);

    // Early focus poll BEFORE /start/:provider MUST return 200 PENDING (never 404!) when valid pollSecret is provided
    const earlyPoll = await server.app.inject({
      method: "POST",
      url: "/v1/auth/oauth/complete-session",
      payload: { sessionId: tk.sessionId, pollSecret: tk.pollSecret },
    });
    expect(earlyPoll.statusCode).toBe(200);
    expect(earlyPoll.json().status).toBe("PENDING");

    // Missing pollSecret & missing Bearer MUST be rejected 401
    const noAuthPoll = await server.app.inject({
      method: "POST",
      url: "/v1/auth/oauth/complete-session",
      payload: { sessionId: tk.sessionId },
    });
    expect(noAuthPoll.statusCode).toBe(401);

    // Wrong pollSecret MUST be rejected 401
    const badSecretPoll = await server.app.inject({
      method: "POST",
      url: "/v1/auth/oauth/complete-session",
      payload: { sessionId: tk.sessionId, pollSecret: "wrong_secret_value_0123456789abcdef" },
    });
    expect(badSecretPoll.statusCode).toBe(401);

    // Authenticated stranger without matching pollSecret MUST be rejected 404 (no cross-user leak!)
    const stranger = (
      await server.app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "device-stranger-poll-01", displayName: "Stranger" },
      })
    ).json();
    const strangerPoll = await server.app.inject({
      method: "POST",
      url: "/v1/auth/oauth/complete-session",
      headers: { authorization: `Bearer ${stranger.accessToken}` },
      payload: { sessionId: tk.sessionId },
    });
    expect(strangerPoll.statusCode).toBe(404);
  });
});
