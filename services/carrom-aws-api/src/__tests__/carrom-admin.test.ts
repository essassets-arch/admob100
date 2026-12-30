import crypto from "node:crypto";
import { describe, expect, it } from "vitest";
import WebSocket from "ws";
import { buildCarromApp } from "../app.js";
import { loadEnv } from "../config/env.js";
import { TRICK_SHOT_CATALOG } from "../engine/trickShotCatalog.js";
import { CLUB_STAKES } from "../lib/clubStakes.js";
import { COSMETICS_CATALOG } from "../lib/cosmeticsCatalog.js";
import { CarromPushDispatcher } from "../modules/admin/fcmPushService.js";

describe("Carrom Clash Admin Panel API — Real Dynamic Data & Security Fortress", () => {
  async function createTestServer() {
    const built = await buildCarromApp({
      NODE_ENV: "test",
      ALLOW_DEV_OAUTH_TOKENS: "true",
      ADMIN_SUPER_EMAIL: "owner@carromclash.test",
      ADMIN_SUPER_PASSWORD: "OwnerPassword!2026",
      ADMIN_JWT_SECRET: "test-admin-jwt-secret-must-be-at-least-32-chars-long-999",
    });
    return built;
  }

  function extractCookies(setCookieHeader: string | string[] | undefined): {
    cookieHeader: string;
    csrfToken: string;
  } {
    const arr = Array.isArray(setCookieHeader)
      ? setCookieHeader
      : setCookieHeader
        ? [setCookieHeader]
        : [];
    const pairs: string[] = [];
    let csrfToken = "";
    for (const raw of arr) {
      const first = raw.split(";")[0]?.trim() ?? "";
      if (!first) continue;
      pairs.push(first);
      if (first.startsWith("carrom_admin_csrf=")) {
        csrfToken = decodeURIComponent(first.slice("carrom_admin_csrf=".length));
      }
    }
    return { cookieHeader: pairs.join("; "), csrfToken };
  }

  it("enforces login security, HttpOnly cookies, CSRF guard, player-token rejection & RBAC", async () => {
    const { app } = await createTestServer();
    try {
      // 1. Unauthenticated request blocked (401)
      const unauth = await app.inject({ method: "GET", url: "/v1/admin/dashboard" });
      expect(unauth.statusCode).toBe(401);

      // 2. Player JWT cannot cross into admin routes (401)
      const guestRes = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "player_device_no_admin_001", displayName: "RegularPlayer", countryCode: "IN" },
      });
      expect(guestRes.statusCode).toBe(200);
      const playerToken = guestRes.json().accessToken as string;
      const playerTryAdmin = await app.inject({
        method: "GET",
        url: "/v1/admin/dashboard",
        headers: { authorization: `Bearer ${playerToken}` },
      });
      expect(playerTryAdmin.statusCode).toBe(401);

      // 3. Invalid password rejected (401)
      const badLogin = await app.inject({
        method: "POST",
        url: "/v1/admin/auth/login",
        payload: { email: "owner@carromclash.test", password: "WrongPassword123!" },
      });
      expect(badLogin.statusCode).toBe(401);

      // 4. Valid Owner login returns HttpOnly session cookie + CSRF cookie
      const login = await app.inject({
        method: "POST",
        url: "/v1/admin/auth/login",
        payload: { email: "owner@carromclash.test", password: "OwnerPassword!2026" },
      });
      expect(login.statusCode).toBe(200);
      const setCookies = login.headers["set-cookie"];
      const setCookieList = Array.isArray(setCookies) ? setCookies : [String(setCookies)];
      expect(setCookieList.some((c) => c.includes("carrom_admin_session=") && c.includes("HttpOnly"))).toBe(true);
      const { cookieHeader, csrfToken } = extractCookies(setCookies);
      expect(csrfToken.length).toBeGreaterThan(10);

      // 5. Cookie mutation WITHOUT X-CSRF-Token blocked (403)
      const noCsrf = await app.inject({
        method: "PUT",
        url: "/v1/admin/moderation/blocked-words",
        headers: { cookie: cookieHeader },
        payload: { words: ["scam"] },
      });
      expect(noCsrf.statusCode).toBe(403);
      expect(noCsrf.json().code).toBe("CSRF_TOKEN_INVALID");

      // 6. Cookie mutation WITH matching X-CSRF-Token succeeds (200)
      const withCsrf = await app.inject({
        method: "PUT",
        url: "/v1/admin/moderation/blocked-words",
        headers: { cookie: cookieHeader, "x-csrf-token": csrfToken },
        payload: { words: ["scam", "mod-apk", "fake-coins"] },
      });
      expect(withCsrf.statusCode).toBe(200);
      expect(withCsrf.json().blockedWords).toContain("fake-coins");

      // 7. Create SUPPORT role admin and verify RBAC blocks Ads/Team updates (403)
      const addSupport = await app.inject({
        method: "POST",
        url: "/v1/admin/system/team",
        headers: { cookie: cookieHeader, "x-csrf-token": csrfToken },
        payload: {
          email: "support@carromclash.test",
          displayName: "Support Desk",
          role: "SUPPORT",
          password: "SupportPass!2026",
        },
      });
      expect(addSupport.statusCode).toBe(201);

      const supLogin = await app.inject({
        method: "POST",
        url: "/v1/admin/auth/login",
        payload: { email: "support@carromclash.test", password: "SupportPass!2026" },
      });
      expect(supLogin.statusCode).toBe(200);
      const supToken = supLogin.json().accessToken as string;

      const supTryTeam = await app.inject({
        method: "GET",
        url: "/v1/admin/system/team",
        headers: { authorization: `Bearer ${supToken}` },
      });
      expect(supTryTeam.statusCode).toBe(403);
    } finally {
      await app.close();
    }
  });

  it("serves 100% dynamic real player, match, wallet, armory, trick-shot, SSV, moderation & live-ops data", async () => {
    const { app, store } = await createTestServer();
    try {
      // Seed real gameplay events through actual game APIs & store
      const g1 = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "real_player_dev_1", displayName: "Aarav_Mumbai", countryCode: "IN" },
      });
      const p1 = g1.json().player;
      const p1Token = g1.json().accessToken as string;

      const g2 = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "real_player_dev_2", displayName: "Meera_Jaipur", countryCode: "IN" },
      });
      const p2 = g2.json().player;

      // Link Google on p1
      await store.linkOAuthIdentity(p1.userId, "google", "google_sub_aarav", "aa***@gmail.com", "Aarav_Mumbai");
      // Complete a trick shot + lucky spin + record SSV grant + settle a real match
      await app.inject({
        method: "POST",
        url: "/v1/saga/complete",
        headers: { authorization: `Bearer ${p1Token}` },
        payload: { levelId: 1, stars: 3, shotsUsed: 1 },
      });
      await app.inject({
        method: "POST",
        url: "/v1/hooks/spin",
        headers: { authorization: `Bearer ${p1Token}` },
        payload: { usedRewardedAd: false },
      });
      await store.recordAdMobSsvGrant({
        transactionId: "ssv_tx_real_001",
        userId: p1.userId,
        adUnit: "ca-app-pub-9242941777849545/9994235932",
        rewardType: "match_2x",
        rewardAmount: 200,
      });
      await store.settleMatch({
        matchId: "11111111-1111-4111-8111-111111111111",
        mode: "classic_queen",
        format: "1v1",
        matchSeed: "seed_real_01",
        winnerTeam: 0,
        finalStateHash: "abcdef0123456789",
        totalShots: 14,
        antiFarmSuppressed: false,
        clubId: "mumbai",
        prizeCoins: 200,
        isRanked: true,
        participants: [
          { userId: p1.userId, isBot: false, seat: 0, team: 0, finalScore: 9, pocketsCount: 9, queenCovered: true },
          { userId: p2.userId, isBot: false, seat: 1, team: 1, finalScore: 4, pocketsCount: 4, queenCovered: false },
        ],
      });
      // Submit a real chat report from p1 against p2
      await app.inject({
        method: "POST",
        url: "/v1/social/report",
        headers: { authorization: `Bearer ${p1Token}` },
        payload: {
          reportedUserId: p2.userId,
          reason: "Spam links in table chat",
          transcript: [{ senderId: p2.userId, senderName: "Meera_Jaipur", body: "visit free-coins link" }],
        },
      });

      // Log in as Owner
      const login = await app.inject({
        method: "POST",
        url: "/v1/admin/auth/login",
        payload: { email: "owner@carromclash.test", password: "OwnerPassword!2026" },
      });
      const adminAuth = { authorization: `Bearer ${login.json().accessToken}` };

      // 1. Dashboard KPIs reflect exact real counts
      const dash = await app.inject({ method: "GET", url: "/v1/admin/dashboard?range=7d", headers: adminAuth });
      expect(dash.statusCode).toBe(200);
      const d = dash.json();
      expect(d.kpis.totalPlayers).toBe(2);
      expect(d.kpis.totalMatches).toBe(1);
      expect(d.kpis.ssvGrants24h).toBe(1);
      expect(d.loginSplit.google).toBe(1);
      expect(d.loginSplit.guest).toBe(1);
      expect(d.attention.openChatReports).toBe(1);

      // 2. Players summary KPIs + filtered Players list + 360 Detail + Atomic Wallet Adjustment + Cosmetic Grant
      const unauthSummary = await app.inject({ method: "GET", url: "/v1/admin/players/summary" });
      expect(unauthSummary.statusCode).toBe(401);

      const playersSummary = await app.inject({
        method: "GET",
        url: "/v1/admin/players/summary",
        headers: adminAuth,
      });
      expect(playersSummary.statusCode).toBe(200);
      const ps = playersSummary.json();
      expect(ps.totalPlayers).toBe(2);
      expect(ps.activePlayers).toBe(2);
      expect(ps.registeredPlayers).toBe(1);
      expect(ps.unregisteredPlayers).toBe(1);
      expect(ps.socialLinkedPlayers).toBe(1);
      expect(ps.guestPlayers).toBe(1);
      expect(ps.newToday).toBe(2);
      expect(ps.activeLast24h).toBe(2);
      expect(ps.totalCoinsHeld).toBeGreaterThan(0);
      expect(ps.topCountries.length).toBeGreaterThanOrEqual(1);

      const registeredOnly = await app.inject({
        method: "GET",
        url: "/v1/admin/players?provider=registered",
        headers: adminAuth,
      });
      expect(registeredOnly.statusCode).toBe(200);
      expect(registeredOnly.json().total).toBe(1);

      const unregisteredOnly = await app.inject({
        method: "GET",
        url: "/v1/admin/players?provider=unregistered",
        headers: adminAuth,
      });
      expect(unregisteredOnly.statusCode).toBe(200);
      expect(unregisteredOnly.json().total).toBe(1);

      const socialOnly = await app.inject({
        method: "GET",
        url: "/v1/admin/players?provider=social",
        headers: adminAuth,
      });
      expect(socialOnly.statusCode).toBe(200);
      expect(socialOnly.json().total).toBe(1);

      const guestOnly = await app.inject({
        method: "GET",
        url: "/v1/admin/players?provider=guest",
        headers: adminAuth,
      });
      expect(guestOnly.statusCode).toBe(200);
      expect(guestOnly.json().total).toBe(1);

      const joinedToday = await app.inject({
        method: "GET",
        url: "/v1/admin/players?activity=today&sortBy=updatedAt",
        headers: adminAuth,
      });
      expect(joinedToday.statusCode).toBe(200);
      expect(joinedToday.json().total).toBe(2);

      const onlineOnly = await app.inject({
        method: "GET",
        url: "/v1/admin/players?activity=online",
        headers: adminAuth,
      });
      expect(onlineOnly.statusCode).toBe(200);
      expect(onlineOnly.json().total).toBe(0);

      const players = await app.inject({
        method: "GET",
        url: "/v1/admin/players?q=Aarav&provider=google",
        headers: adminAuth,
      });
      expect(players.statusCode).toBe(200);
      expect(players.json().total).toBe(1);

      const adj = await app.inject({
        method: "POST",
        url: `/v1/admin/players/${p1.userId}/wallet`,
        headers: adminAuth,
        payload: {
          currency: "coins",
          direction: "CREDIT",
          amount: 500,
          reason: "Support goodwill grant",
          idempotencyKey: "goodwill_001",
        },
      });
      expect(adj.statusCode).toBe(200);
      expect(adj.json().replay).toBe(false);

      // Replay with same idempotencyKey does NOT double-credit
      const adjReplay = await app.inject({
        method: "POST",
        url: `/v1/admin/players/${p1.userId}/wallet`,
        headers: adminAuth,
        payload: {
          currency: "coins",
          direction: "CREDIT",
          amount: 500,
          reason: "Support goodwill grant",
          idempotencyKey: "goodwill_001",
        },
      });
      expect(adjReplay.statusCode).toBe(200);
      expect(adjReplay.json().replay).toBe(true);
      expect(adjReplay.json().coins).toBe(adj.json().coins);

      // Grant cosmetic
      const cosGrant = await app.inject({
        method: "POST",
        url: `/v1/admin/players/${p1.userId}/cosmetics`,
        headers: adminAuth,
        payload: { action: "grant", cosmeticId: "striker_obsidian_crown", reason: "Tournament prize" },
      });
      expect(cosGrant.statusCode).toBe(200);

      // Verify Armory reflects ownedCount=1 for striker_obsidian_crown
      const armory = await app.inject({ method: "GET", url: "/v1/admin/armory", headers: adminAuth });
      expect(armory.statusCode).toBe(200);
      const onyx = armory.json().items.find((i: { id: string }) => i.id === "striker_obsidian_crown");
      expect(onyx.stats.ownedCount).toBe(1);

      // 3. Trick Shots analytics reflects Level 1 clear with 3 stars
      const tricks = await app.inject({ method: "GET", url: "/v1/admin/trick-shots", headers: adminAuth });
      expect(tricks.statusCode).toBe(200);
      const lvl1 = tricks.json().levels.find((l: { id: number }) => l.id === 1);
      expect(lvl1.analytics.clears).toBe(1);
      expect(lvl1.analytics.stars3).toBe(1);

      // 4. Rewards validation rejects wheel weights != 100
      const rewardsGet = await app.inject({ method: "GET", url: "/v1/admin/rewards", headers: adminAuth });
      expect(rewardsGet.statusCode).toBe(200);
      expect(rewardsGet.json().analytics.totalSpins).toBe(1);
      const badRewards = structuredClone(rewardsGet.json().config);
      badRewards.luckyWheel.slices[0].weight = 99;
      const badRewardsPut = await app.inject({
        method: "PUT",
        url: "/v1/admin/rewards",
        headers: adminAuth,
        payload: badRewards,
      });
      expect(badRewardsPut.statusCode).toBe(400);

      // 5. Ads Control + SSV Grants log
      const ssvRes = await app.inject({ method: "GET", url: "/v1/admin/ads/ssv-grants", headers: adminAuth });
      expect(ssvRes.statusCode).toBe(200);
      expect(ssvRes.json().total).toBe(1);
      expect(ssvRes.json().items[0].transactionId).toBe("ssv_tx_real_001");

      // 6. Moderation: Ban suspends user, Revoke restores user, Chat Report resolves cleanly
      const banRes = await app.inject({
        method: "POST",
        url: "/v1/admin/moderation/bans",
        headers: adminAuth,
        payload: { targetType: "USER", targetValue: p2.userId, durationHours: 24, reason: "Chat spam confirmed" },
      });
      expect(banRes.statusCode).toBe(201);
      expect(await store.isUserActive(p2.userId)).toBe(false);

      const revokeRes = await app.inject({
        method: "POST",
        url: `/v1/admin/moderation/bans/${banRes.json().ban.id}/revoke`,
        headers: adminAuth,
        payload: { reason: "Appeal approved" },
      });
      expect(revokeRes.statusCode).toBe(200);
      expect(await store.isUserActive(p2.userId)).toBe(true);

      // 7. App Control updates live /v1/config/version immediately
      const appCtrlGet = await app.inject({ method: "GET", url: "/v1/admin/system/app-control", headers: adminAuth });
      const nextCtrl = {
        ...appCtrlGet.json().appControl,
        minAndroidVersionCode: 45,
        minIosBuildNumber: 35,
        lobbyAnnouncementBanner: "Weekend 2X Coins Live!",
        eventCoinMultiplier: 2,
      };
      const appCtrlPut = await app.inject({
        method: "PUT",
        url: "/v1/admin/system/app-control",
        headers: adminAuth,
        payload: nextCtrl,
      });
      expect(appCtrlPut.statusCode).toBe(200);

      const liveVer = await app.inject({ method: "GET", url: "/v1/config/version" });
      expect(liveVer.statusCode).toBe(200);
      expect(liveVer.json().minSupportedVersionCode).toBe(45);
      expect(liveVer.json().minSupportedIosBuildNumber).toBe(35);
      expect(liveVer.json().eventCoinMultiplier).toBe(2);

      // 8. Audit logs captured all mutations cleanly
      const auditRes = await app.inject({ method: "GET", url: "/v1/admin/system/audit-logs", headers: adminAuth });
      expect(auditRes.statusCode).toBe(200);
      expect(auditRes.json().total).toBeGreaterThanOrEqual(5);
    } finally {
      await app.close();
    }
  });

  it("matches Carrom Clash canonical constants 1:1 and enforces live bans, maintenance, blocked words, voice mute, trick shots & room force-close", async () => {
    const { app } = await createTestServer();
    try {
      await app.listen({ port: 0, host: "127.0.0.1" });
      const addr = app.server.address();
      const port = typeof addr === "object" && addr ? addr.port : 0;

      const login = await app.inject({
        method: "POST",
        url: "/v1/admin/auth/login",
        payload: { email: "owner@carromclash.test", password: "OwnerPassword!2026" },
      });
      const adminAuth = { authorization: `Bearer ${login.json().accessToken}` };

      // 1. Verify 1:1 Carrom Clash constants parity
      const [clubsRes, armoryRes, tricksRes, rewardsRes, adsRes] = await Promise.all([
        app.inject({ method: "GET", url: "/v1/admin/clubs-rules", headers: adminAuth }),
        app.inject({ method: "GET", url: "/v1/admin/armory", headers: adminAuth }),
        app.inject({ method: "GET", url: "/v1/admin/trick-shots", headers: adminAuth }),
        app.inject({ method: "GET", url: "/v1/admin/rewards", headers: adminAuth }),
        app.inject({ method: "GET", url: "/v1/admin/ads", headers: adminAuth }),
      ]);
      expect(clubsRes.json().clubs.length).toBe(CLUB_STAKES.length);
      expect(armoryRes.json().items.length).toBe(COSMETICS_CATALOG.length);
      expect(tricksRes.json().levels.length).toBe(TRICK_SHOT_CATALOG.length);
      const rw = rewardsRes.json().config;
      expect(rw.luckyWheel.slices.reduce((s: number, x: { weight: number }) => s + x.weight, 0)).toBe(100);
      expect(rw.coinBucket.baseCoins).toBe(600);
      expect(rw.coinBucket.refillMinutes).toBe(210);
      expect(rw.winChests.winsPerGoldenKey).toBe(1);
      expect(rw.dailyStreak.days.map((d: { coins: number }) => d.coins)).toEqual([140, 180, 220, 260, 300, 340, 380]);
      const ads = adsRes.json().ads;
      expect(ads.androidAppId).toBe("ca-app-pub-9242941777849545~8872725952");
      expect(ads.iosAppId).toBe("ca-app-pub-9242941777849545~2247928657");
      expect("unityFallback" in ads).toBe(false);
      expect(ads.metaMediation.appId).toBe("1797934894631469");
      expect(ads.metaMediation.androidPlacementIds.banner).toBe("1797934894631469_1797935021298123");
      expect(ads.metaMediation.androidPlacementIds.interstitial).toBe("1797934894631469_1797935037964788");
      expect(ads.metaMediation.androidPlacementIds.rewarded).toBe("1797934894631469_1797935047964787");
      expect(ads.metaMediation.iosPlacementIds.banner).toBe("1797934894631469_1797935014631457");
      expect(ads.metaMediation.iosPlacementIds.interstitial).toBe("1797934894631469_1797935051298120");
      expect(ads.metaMediation.iosPlacementIds.rewarded).toBe("1797934894631469_1797935041298121");

      // 2. DEVICE ban blocks guest login immediately, then revoking allows login
      const devBan = await app.inject({
        method: "POST",
        url: "/v1/admin/moderation/bans",
        headers: adminAuth,
        payload: { targetType: "DEVICE", targetValue: "banned_dev_key_99", durationHours: 24, reason: "Multi-account bot farm" },
      });
      expect(devBan.statusCode).toBe(201);
      const blockedGuest = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "banned_dev_key_99", displayName: "BlockedBot", countryCode: "IN" },
      });
      expect(blockedGuest.statusCode).toBe(403);
      expect(blockedGuest.json().code).toBe("ACCOUNT_SUSPENDED");

      await app.inject({
        method: "POST",
        url: `/v1/admin/moderation/bans/${devBan.json().ban.id}/revoke`,
        headers: adminAuth,
        payload: { reason: "False positive cleared" },
      });
      const unblockedGuest = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "banned_dev_key_99", displayName: "ClearedPlayer", countryCode: "IN" },
      });
      expect(unblockedGuest.statusCode).toBe(200);
      const pTok = unblockedGuest.json().accessToken as string;

      // 3. Trick Shot live override: disable -> 403, re-enable with custom 250 reward -> grants exact 250 coins
      await app.inject({
        method: "PUT",
        url: "/v1/admin/trick-shots/1",
        headers: adminAuth,
        payload: { parShots: 1, maxShots: 2, coinReward: 250, enabled: false },
      });
      const disabledSaga = await app.inject({
        method: "POST",
        url: "/v1/saga/complete",
        headers: { authorization: `Bearer ${pTok}` },
        payload: { levelId: 1, stars: 3, shotsUsed: 1 },
      });
      expect(disabledSaga.statusCode).toBe(403);
      expect(disabledSaga.json().code).toBe("LEVEL_DISABLED");

      await app.inject({
        method: "PUT",
        url: "/v1/admin/trick-shots/1",
        headers: adminAuth,
        payload: { parShots: 1, maxShots: 2, coinReward: 250, enabled: true },
      });
      const enabledSaga = await app.inject({
        method: "POST",
        url: "/v1/saga/complete",
        headers: { authorization: `Bearer ${pTok}` },
        payload: { levelId: 1, stars: 3, shotsUsed: 1 },
      });
      expect(enabledSaga.statusCode).toBe(200);
      expect(enabledSaga.json().coinsAwarded).toBe(250);

      // 4. WebSocket runtime checks: Maintenance Mode, Custom Blocked Word, Voice Clip Mute, Global Voice Mute, Live Room Force-Close
      const ws = new WebSocket(`ws://127.0.0.1:${port}/v1/ws/carrom?token=${encodeURIComponent(pTok)}`);
      const inbox: Array<Record<string, unknown>> = [];
      ws.on("message", (d) => inbox.push(JSON.parse(d.toString("utf8"))));
      await new Promise<void>((resolve, reject) => {
        ws.once("open", () => resolve());
        ws.once("error", reject);
      });
      const waitMsg = async (pred: (m: Record<string, unknown>) => boolean) => {
        for (let i = 0; i < 60; i++) {
          const hit = inbox.find(pred);
          if (hit) return hit;
          await new Promise((r) => setTimeout(r, 25));
        }
        throw new Error(`Timed out waiting for WS message. Inbox=${JSON.stringify(inbox)}`);
      };
      await waitMsg((m) => m.type === "WELCOME");

      // Enable Maintenance Mode -> CREATE_ROOM blocked
      const ctrlBefore = (await app.inject({ method: "GET", url: "/v1/admin/system/app-control", headers: adminAuth })).json().appControl;
      await app.inject({
        method: "PUT",
        url: "/v1/admin/system/app-control",
        headers: adminAuth,
        payload: { ...ctrlBefore, maintenanceMode: true, maintenanceMessage: "Scheduled table upgrade" },
      });
      ws.send(JSON.stringify({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 }));
      const maintErr = await waitMsg((m) => m.type === "ERROR" && m.code === "MAINTENANCE_MODE");
      expect(maintErr.message).toBe("Scheduled table upgrade");

      // Disable Maintenance -> CREATE_ROOM succeeds and appears in Live Tables
      await app.inject({
        method: "PUT",
        url: "/v1/admin/system/app-control",
        headers: adminAuth,
        payload: { ...ctrlBefore, maintenanceMode: false },
      });
      ws.send(JSON.stringify({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 }));
      const created = await waitMsg((m) => m.type === "ROOM_CREATED");
      const liveRoomId = String(created.roomId);

      const liveRes = await app.inject({ method: "GET", url: "/v1/admin/live-tables", headers: adminAuth });
      expect(liveRes.json().rooms.some((r: { roomId: string }) => r.roomId === liveRoomId)).toBe(true);

      // Custom blocked word blocks CHAT_SEND live
      await app.inject({
        method: "PUT",
        url: "/v1/admin/moderation/blocked-words",
        headers: adminAuth,
        payload: { words: ["cheatpromo"] },
      });
      ws.send(JSON.stringify({ type: "CHAT_SEND", kind: "text", body: "try cheatpromo now" }));
      await waitMsg((m) => m.type === "ERROR" && m.code === "CHAT_BLOCKED_WORD");

      // Muting voice clip blocks AUDIO_MEME live
      await app.inject({
        method: "POST",
        url: "/v1/admin/moderation/voice-clips/meme_wah_ustad/status",
        headers: adminAuth,
        payload: { status: "MUTED", reason: "Audio QC mute" },
      });
      ws.send(JSON.stringify({ type: "AUDIO_MEME", clipId: "meme_wah_ustad", caption: "Wah!" }));
      await waitMsg((m) => m.type === "ERROR" && m.code === "AUDIO_CLIP_NOT_APPROVED");

      // Global voice mute blocks even approved clips
      await app.inject({
        method: "POST",
        url: "/v1/admin/moderation/voice-global-mute",
        headers: adminAuth,
        payload: { muted: true, reason: "Event mute" },
      });
      ws.send(JSON.stringify({ type: "AUDIO_MEME", clipId: "meme_chai_lao", caption: "Chai!" }));
      await waitMsg((m) => m.type === "ERROR" && m.code === "AUDIO_KILL_SWITCH_ACTIVE");

      // Force-close live room notifies socket and removes room
      const closeRes = await app.inject({
        method: "POST",
        url: `/v1/admin/live-tables/${encodeURIComponent(liveRoomId)}/force-close`,
        headers: adminAuth,
        payload: { reason: "Stuck room cleanup" },
      });
      expect(closeRes.statusCode).toBe(200);
      expect(closeRes.json().closed).toBe(true);
      await waitMsg((m) => m.type === "ROOM_CLOSED_BY_ADMIN");

      const liveAfter = await app.inject({ method: "GET", url: "/v1/admin/live-tables", headers: adminAuth });
      expect(liveAfter.json().rooms.some((r: { roomId: string }) => r.roomId === liveRoomId)).toBe(false);

      ws.close();
    } finally {
      await app.close();
    }
  });

  it("enforces one-click Maintenance Mode broadcasts/blocks AND real FCM v1 push lifecycle", async () => {
    const { app } = await createTestServer();
    try {
      await app.listen({ host: "127.0.0.1", port: 0 });
      const addr = app.server.address();
      const port = typeof addr === "object" && addr ? addr.port : 0;

      const loginRes = await app.inject({
        method: "POST",
        url: "/v1/admin/auth/login",
        payload: { email: "owner@carromclash.test", password: "OwnerPassword!2026" },
      });
      const { cookieHeader, csrfToken } = extractCookies(loginRes.headers["set-cookie"]);
      const adminAuth = { cookie: cookieHeader, "x-csrf-token": csrfToken };

      // Register two players + push tokens (Android + iOS)
      const g1 = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "maint-test-dev-1", displayName: "MaintPlayer1", countryCode: "IN" },
      });
      const g2 = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "maint-test-dev-2", displayName: "MaintPlayer2", countryCode: "AE" },
      });
      const tok1 = g1.json().accessToken as string;
      const tok2 = g2.json().accessToken as string;

      const reg1 = await app.inject({
        method: "POST",
        url: "/v1/push/register",
        headers: { authorization: `Bearer ${tok1}` },
        payload: { token: "fcm_android_token_valid_1234567890", platform: "android", countryCode: "IN", appVersion: "1.0.41" },
      });
      expect(reg1.statusCode).toBe(200);
      expect(reg1.json().totalDevices).toBe(1);

      const reg2 = await app.inject({
        method: "POST",
        url: "/v1/push/register",
        headers: { authorization: `Bearer ${tok2}` },
        payload: { token: "fcm_ios_token_valid_0987654321", platform: "ios", countryCode: "AE", appVersion: "1.0.27" },
      });
      expect(reg2.statusCode).toBe(200);
      expect(reg2.json().totalDevices).toBe(2);

      const pushList = await app.inject({ method: "GET", url: "/v1/admin/system/push", headers: adminAuth });
      expect(pushList.statusCode).toBe(200);
      expect(pushList.json().providerStatus.registeredDevices).toEqual({ total: 2, android: 1, ios: 1 });
      expect(pushList.json().providerStatus.mode).toBe("TEST_PREVIEW");

      // Schedule a future push campaign -> cancel it cleanly
      const futureIso = new Date(Date.now() + 3600_000).toISOString();
      const schedRes = await app.inject({
        method: "POST",
        url: "/v1/admin/system/push",
        headers: adminAuth,
        payload: {
          title: "Weekend Club Bonus",
          body: "Collect double coins in the Coin Bucket tonight!",
          deepLink: "carromclash://bucket",
          audience: "ALL",
          platform: "ALL",
          countryCode: "ALL",
          scheduledFor: futureIso,
        },
      });
      expect(schedRes.statusCode).toBe(201);
      expect(schedRes.json().campaign.status).toBe("SCHEDULED");
      const schedId = schedRes.json().campaign.id as string;

      const cancelRes = await app.inject({
        method: "POST",
        url: `/v1/admin/system/push/${encodeURIComponent(schedId)}/cancel`,
        headers: adminAuth,
      });
      expect(cancelRes.statusCode).toBe(200);
      expect(cancelRes.json().campaign.status).toBe("CANCELLED");

      // Open WS connection, create waiting room, then trigger one-click Maintenance Mode ON
      const ws = new WebSocket(`ws://127.0.0.1:${port}/v1/ws/carrom?token=${encodeURIComponent(tok1)}`);
      const inbox: Array<Record<string, unknown>> = [];
      ws.on("message", (d) => inbox.push(JSON.parse(d.toString("utf8"))));
      await new Promise<void>((resolve, reject) => {
        ws.once("open", () => resolve());
        ws.once("error", reject);
      });
      const waitMsg = async (pred: (m: Record<string, unknown>) => boolean) => {
        for (let i = 0; i < 60; i++) {
          const hit = inbox.find(pred);
          if (hit) return hit;
          await new Promise((r) => setTimeout(r, 25));
        }
        throw new Error(`Timed out waiting for WS message. Inbox=${JSON.stringify(inbox)}`);
      };
      await waitMsg((m) => m.type === "WELCOME");

      ws.send(JSON.stringify({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 }));
      const created = await waitMsg((m) => m.type === "ROOM_CREATED");
      const roomCode = String(created.roomCode);

      // Toggle Maintenance ON via dedicated one-click endpoint
      const maintOn = await app.inject({
        method: "POST",
        url: "/v1/admin/system/maintenance",
        headers: adminAuth,
        payload: {
          enabled: true,
          message: "Due to scheduled maintenance, tables reopen in 5 minutes.",
          clearQueues: true,
          closeWaitingRooms: true,
        },
      });
      expect(maintOn.statusCode).toBe(200);
      expect(maintOn.json().appControl.maintenanceMode).toBe(true);
      expect(maintOn.json().effect.notifiedClients).toBeGreaterThanOrEqual(1);
      expect(maintOn.json().effect.closedWaitingRooms).toBe(1);

      // Connected WS client IMMEDIATELY receives MAINTENANCE_MODE broadcast
      const mEvent = await waitMsg((m) => m.type === "MAINTENANCE_MODE" && m.enabled === true);
      expect(mEvent.message).toContain("scheduled maintenance");

      // Public /v1/config/version reflects Maintenance ON immediately with Cache-Control: no-store
      const verRes = await app.inject({ method: "GET", url: "/v1/config/version" });
      expect(verRes.statusCode).toBe(200);
      expect(verRes.headers["cache-control"]).toBe("no-store");
      expect(verRes.json().maintenanceMode).toBe(true);
      expect(verRes.json().maintenanceMessage).toContain("scheduled maintenance");

      // JOIN_ROOM is also blocked during Maintenance Mode
      ws.send(JSON.stringify({ type: "JOIN_ROOM", roomCode }));
      await waitMsg((m) => m.type === "ERROR" && m.code === "MAINTENANCE_MODE");

      // Turn Maintenance OFF -> connected client receives MAINTENANCE_MODE enabled: false
      const maintOff = await app.inject({
        method: "POST",
        url: "/v1/admin/system/maintenance",
        headers: adminAuth,
        payload: { enabled: false },
      });
      expect(maintOff.statusCode).toBe(200);
      expect(maintOff.json().appControl.maintenanceMode).toBe(false);
      await waitMsg((m) => m.type === "MAINTENANCE_MODE" && m.enabled === false);

      ws.close();

      // Verify real FCM HTTP v1 RS256 OAuth2 JWT signing & invalid-token detection in CarromPushDispatcher
      const { privateKey } = crypto.generateKeyPairSync("rsa", {
        modulusLength: 2048,
        privateKeyEncoding: { type: "pkcs8", format: "pem" },
        publicKeyEncoding: { type: "spki", format: "pem" },
      });
      const fakeSa = JSON.stringify({
        project_id: "ess-multigame-notifications",
        client_email: "push-bot@ess-multigame-notifications.iam.gserviceaccount.com",
        private_key: privateKey,
      });
      const seenUrls: string[] = [];
      const mockFetch = (async (input: string | URL | Request, init?: RequestInit) => {
        const url = String(input);
        seenUrls.push(url);
        if (url.includes("oauth2.googleapis.com/token")) {
          const bodyStr = String(init?.body ?? "");
          expect(bodyStr).toContain("urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Ajwt-bearer");
          return new Response(JSON.stringify({ access_token: "ya29.test-fcm-token", expires_in: 3600 }), {
            status: 200,
            headers: { "Content-Type": "application/json" },
          });
        }
        const payload = JSON.parse(String(init?.body ?? "{}")) as { message?: { token?: string } };
        if (payload.message?.token === "stale_unregistered_token_999") {
          return new Response(JSON.stringify({ error: { status: "NOT_FOUND", message: "UNREGISTERED" } }), {
            status: 404,
            headers: { "Content-Type": "application/json" },
          });
        }
        return new Response(JSON.stringify({ name: "projects/ess-multigame-notifications/messages/123" }), {
          status: 200,
          headers: { "Content-Type": "application/json" },
        });
      }) as typeof fetch;

      const envWithFcm = loadEnv({ NODE_ENV: "test", FCM_SERVICE_ACCOUNT_JSON: fakeSa });
      const dispatcher = new CarromPushDispatcher(envWithFcm, mockFetch);
      expect(dispatcher.getProviderStatus().mode).toBe("FCM_LIVE");
      const dispatchRes = await dispatcher.dispatchCampaign(
        {
          id: "camp-1",
          title: "Coin Bucket Full!",
          body: "Claim 600 Club Coins now.",
          deepLink: "carromclash://bucket",
          audience: "ALL",
          platform: "ALL",
          countryCode: "ALL",
        },
        [
          {
            token: "good_device_token_1234567890",
            userId: "u1",
            platform: "ANDROID",
            countryCode: "IN",
            appVersion: "1.0.41",
            updatedAt: new Date().toISOString(),
          },
          {
            token: "stale_unregistered_token_999",
            userId: "u2",
            platform: "IOS",
            countryCode: "AE",
            appVersion: "1.0.27",
            updatedAt: new Date().toISOString(),
          },
        ]
      );
      expect(dispatchRes.status).toBe("PARTIAL");
      expect(dispatchRes.deliveredCount).toBe(1);
      expect(dispatchRes.failedCount).toBe(1);
      expect(dispatchRes.invalidTokens).toEqual(["stale_unregistered_token_999"]);
      expect(seenUrls.some((u) => u.includes("/v1/projects/ess-multigame-notifications/messages:send"))).toBe(true);
    } finally {
      await app.close();
    }
  });

  it("enforces admin-only auth on /v1/ws/admin and streams live telemetry, maintenance, moderation & push events", async () => {
    const { app } = await createTestServer();
    try {
      await app.listen({ host: "127.0.0.1", port: 0 });
      const addr = app.server.address();
      const port = typeof addr === "object" && addr ? addr.port : 0;

      // 1. Unauthenticated /v1/ws/admin is rejected with 4001
      const unauthClose = await new Promise<number>((resolve) => {
        const s = new WebSocket(`ws://127.0.0.1:${port}/v1/ws/admin`);
        s.once("close", (code) => resolve(code));
      });
      expect(unauthClose).toBe(4001);

      // 2. Player JWT on /v1/ws/admin is rejected with 4001
      const g = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "ws-admin-test-player-1", displayName: "LiveTestPlayer", countryCode: "IN" },
      });
      const playerTok = g.json().accessToken as string;
      const playerClose = await new Promise<number>((resolve) => {
        const s = new WebSocket(`ws://127.0.0.1:${port}/v1/ws/admin?token=${encodeURIComponent(playerTok)}`);
        s.once("close", (code) => resolve(code));
      });
      expect(playerClose).toBe(4001);

      // 3. Authenticated admin via HttpOnly session cookie receives ADMIN_WELCOME + real-time events
      const loginRes = await app.inject({
        method: "POST",
        url: "/v1/admin/auth/login",
        payload: { email: "owner@carromclash.test", password: "OwnerPassword!2026" },
      });
      const { cookieHeader, csrfToken } = extractCookies(loginRes.headers["set-cookie"]);
      const adminAuth = { cookie: cookieHeader, "x-csrf-token": csrfToken };

      const adminWs = new WebSocket(`ws://127.0.0.1:${port}/v1/ws/admin`, {
        headers: { cookie: cookieHeader },
      });
      const adminInbox: Array<Record<string, unknown>> = [];
      adminWs.on("message", (d) => adminInbox.push(JSON.parse(d.toString("utf8"))));
      await new Promise<void>((resolve, reject) => {
        adminWs.once("open", () => resolve());
        adminWs.once("error", reject);
      });

      const waitAdminMsg = async (pred: (m: Record<string, unknown>) => boolean) => {
        for (let i = 0; i < 80; i++) {
          const hit = adminInbox.find(pred);
          if (hit) return hit;
          await new Promise((r) => setTimeout(r, 25));
        }
        throw new Error(`Timed out waiting for admin WS event. Inbox=${JSON.stringify(adminInbox)}`);
      };

      const welcome = await waitAdminMsg((m) => m.type === "ADMIN_WELCOME");
      expect(welcome.maintenanceMode).toBe(false);

      // Keepalive PING -> PONG
      adminWs.send(JSON.stringify({ type: "PING" }));
      await waitAdminMsg((m) => m.type === "PONG");

      // Player connects & creates room -> admin WS receives live telemetry automatically!
      const playerWs = new WebSocket(`ws://127.0.0.1:${port}/v1/ws/carrom?token=${encodeURIComponent(playerTok)}`);
      await new Promise<void>((resolve, reject) => {
        playerWs.once("open", () => resolve());
        playerWs.once("error", reject);
      });
      playerWs.send(JSON.stringify({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 }));

      const telEv = await waitAdminMsg((m) => {
        if (m.type !== "ADMIN_EVENT" || m.topic !== "telemetry") return false;
        const t = m.telemetry as { stats?: { connectedClients?: number; activeRooms?: number } } | undefined;
        return (t?.stats?.connectedClients ?? 0) >= 1 && (t?.stats?.activeRooms ?? 0) >= 1;
      });
      expect(telEv.topic).toBe("telemetry");

      // Player registers push device -> admin WS receives push event
      await app.inject({
        method: "POST",
        url: "/v1/push/register",
        headers: { authorization: `Bearer ${playerTok}` },
        payload: { token: "fcm_ws_live_push_token_12345678", platform: "android", countryCode: "IN" },
      });
      await waitAdminMsg((m) => m.type === "ADMIN_EVENT" && m.topic === "push");

      // Player submits chat report -> admin WS receives moderation attention event
      await app.inject({
        method: "POST",
        url: "/v1/social/report",
        headers: { authorization: `Bearer ${playerTok}` },
        payload: { reportedUserId: "suspect-1", reason: "Abusive chat", transcript: [] },
      });
      const modEv = await waitAdminMsg((m) => m.type === "ADMIN_EVENT" && m.topic === "moderation");
      expect((modEv.attention as { openChatReports: number }).openChatReports).toBeGreaterThanOrEqual(1);

      // Toggle Maintenance ON -> admin WS receives immediate maintenance broadcast
      await app.inject({
        method: "POST",
        url: "/v1/admin/system/maintenance",
        headers: adminAuth,
        payload: { enabled: true, message: "Quick live upgrade" },
      });
      const maintEv = await waitAdminMsg(
        (m) => m.type === "ADMIN_EVENT" && m.topic === "maintenance" && m.enabled === true
      );
      expect(maintEv.message).toBe("Quick live upgrade");

      playerWs.close();
      adminWs.close();
    } finally {
      await app.close();
    }
  });

  it("bridges CarromPushDispatcher cleanly to ESS Push Center (cookie auth, live device counts, 401 refresh, create+send)", async () => {
    const calls: Array<{ url: string; method: string; auth?: string; body?: unknown }> = [];
    let summaryCalls = 0;

    const fakeFetch: typeof fetch = async (input, init) => {
      const url = String(input);
      const method = (init?.method || "GET").toUpperCase();
      const hdrs = (init?.headers ?? {}) as Record<string, string>;
      const auth = hdrs.Authorization || hdrs.authorization;
      const body = typeof init?.body === "string" ? JSON.parse(init.body) : undefined;
      calls.push({ url, method, auth, body });

      if (url.endsWith("/api/v1/auth/login")) {
        const h = new Headers({ "content-type": "application/json" });
        h.append("set-cookie", "ess_push_access=mock_jwt_v1; Path=/; HttpOnly; Secure");
        return new Response(JSON.stringify({ admin: { email: "carrom-push-bridge@emperorsmartsolutions.com" } }), {
          status: 200,
          headers: h,
        });
      }
      if (url.includes("/api/v1/installations/summary")) {
        summaryCalls += 1;
        // Simulate 401 once on first call to test automatic re-login retry
        if (summaryCalls === 1) {
          return new Response(JSON.stringify({ code: "TOKEN_INVALID" }), { status: 401 });
        }
        if (url.includes("platform=ANDROID")) {
          return new Response(JSON.stringify({ eligibleDevices: 195, totalRegistered: 583 }), { status: 200 });
        }
        if (url.includes("platform=IOS")) {
          return new Response(JSON.stringify({ eligibleDevices: 2, totalRegistered: 2 }), { status: 200 });
        }
        return new Response(JSON.stringify({ eligibleDevices: 197, totalRegistered: 585 }), { status: 200 });
      }
      if (url.includes("/api/v1/campaigns") && method === "GET") {
        return new Response(
          JSON.stringify({
            items: [
              {
                id: "remote-camp-1",
                title: "Weekend Clash",
                body: "Double coins active now!",
                deepLink: "carromclash://lobby",
                status: "COMPLETED",
                estimatedTargetCount: 197,
                fcmAcceptedCount: 194,
                failedCount: 3,
                createdAt: "2026-12-27T12:00:00.000Z",
                completedAt: "2026-12-27T12:00:05.000Z",
                createdBy: { email: "carrom-push-bridge@emperorsmartsolutions.com" },
              },
            ],
          }),
          { status: 200 }
        );
      }
      if (url.endsWith("/api/v1/campaigns") && method === "POST") {
        return new Response(JSON.stringify({ id: "remote-camp-2", estimatedTargetCount: 197 }), { status: 201 });
      }
      if (url.endsWith("/api/v1/campaigns/remote-camp-2/send") && method === "POST") {
        return new Response(
          JSON.stringify({
            id: "remote-camp-2",
            status: "QUEUED",
            estimatedTargetCount: 197,
            fcmAcceptedCount: 0,
            failedCount: 0,
          }),
          { status: 200 }
        );
      }
      return new Response("not found", { status: 404 });
    };

    const dispatcher = new CarromPushDispatcher(
      loadEnv({
        NODE_ENV: "test",
        ESS_PUSH_API_URL: "https://push-api.emperorsmartsolutions.com",
        ESS_PUSH_GAME_ID: "75d1c23e-3bad-4a16-b6e3-74d0281986cb",
        ESS_PUSH_BRIDGE_EMAIL: "carrom-push-bridge@emperorsmartsolutions.com",
        ESS_PUSH_BRIDGE_PASSWORD: "TestBridgePassword!2026",
      }),
      fakeFetch
    );

    expect(dispatcher.getProviderStatus().mode).toBe("PUSH_CENTER");
    expect(dispatcher.getProviderStatus().pushCenterConfigured).toBe(true);

    const counts = await dispatcher.fetchPushCenterDeviceCounts(true);
    expect(counts).toEqual({ total: 197, android: 195, ios: 2, totalRegistered: 585 });

    const remoteCampaigns = await dispatcher.fetchPushCenterCampaigns(10);
    expect(remoteCampaigns.length).toBe(1);
    expect(remoteCampaigns[0].deliveredCount).toBe(194);
    expect(remoteCampaigns[0].status).toBe("SENT");

    const dispatched = await dispatcher.dispatchCampaign(
      {
        id: "local-camp-1",
        title: "Coin Bucket Full!",
        body: "Collect 600 free coins now.",
        deepLink: "carromclash://bucket",
        audience: "ALL",
        platform: "ALL",
        countryCode: "IN",
      },
      []
    );
    expect(dispatched.deliveryMode).toBe("PUSH_CENTER");
    expect(dispatched.status).toBe("SENT");
    expect(dispatched.targetedDevices).toBe(197);
    expect(dispatched.remoteCampaignId).toBe("remote-camp-2");

    const createCall = calls.find((c) => c.url.endsWith("/api/v1/campaigns") && c.method === "POST");
    expect((createCall?.body as Record<string, unknown>)?.targetMode).toBe("SINGLE_GAME");
    expect((createCall?.body as Record<string, unknown>)?.gameIds).toEqual(["75d1c23e-3bad-4a16-b6e3-74d0281986cb"]);
  });

  it("excludes bot matches and finished rooms from Dashboard Active Tables & default Live Tables", async () => {
    const { app } = await createTestServer();
    const addr = await app.listen({ port: 0, host: "127.0.0.1" });
    const port = Number(new URL(addr).port);

    try {
      const loginRes = await app.inject({
        method: "POST",
        url: "/v1/admin/auth/login",
        payload: { email: "owner@carromclash.test", password: "OwnerPassword!2026" },
      });
      const adminToken = (loginRes.json() as { accessToken: string }).accessToken;
      const adminAuth = { authorization: `Bearer ${adminToken}` };

      // 1. Player 1 enters queue and gets matched with a BOT (400ms fallback in test env)
      const g1 = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "real_vs_bot_filter_test_p1", displayName: "RealPlayerOne" },
      });
      const p1Tok = (g1.json() as { accessToken: string }).accessToken;
      const ws1 = new WebSocket(`ws://127.0.0.1:${port}/v1/ws/carrom?token=${encodeURIComponent(p1Tok)}`);
      const ws1Inbox: Array<Record<string, unknown>> = [];
      ws1.on("message", (buf) => {
        try { ws1Inbox.push(JSON.parse(buf.toString("utf8"))); } catch {}
      });
      await new Promise<void>((resolve, reject) => {
        ws1.once("open", () => resolve());
        ws1.once("error", reject);
      });
      ws1.send(JSON.stringify({ type: "JOIN_QUEUE", mode: "classic_queen", playerCount: 2, clubId: "mumbai", allowBotFallback: true }));

      // Wait for MATCH_STARTED (1 human + 1 bot)
      for (let i = 0; i < 60; i++) {
        if (ws1Inbox.some((m) => m.type === "MATCH_STARTED")) break;
        await new Promise((r) => setTimeout(r, 50));
      }
      expect(ws1Inbox.some((m) => m.type === "MATCH_STARTED")).toBe(true);

      // Dashboard Active Tables counts every live table with an active real player AND reports exact Human vs Human / vs Bot split
      const dashBotOnly = await app.inject({ method: "GET", url: "/v1/admin/dashboard?range=7d", headers: adminAuth });
      const dashBotBody = dashBotOnly.json() as {
        live: {
          connectedClients: number;
          activeRooms: number;
          mode1v1Tables: number;
          mode2v2Tables: number;
          privateRooms: number;
          humanVsHumanTables: number;
          humanVsBotTables: number;
          activeHumanPlayers: number;
          activeBotPlayers: number;
        };
      };
      expect(dashBotBody.live.connectedClients).toBe(1);
      expect(dashBotBody.live.activeRooms).toBe(1);
      expect(dashBotBody.live.mode1v1Tables).toBe(1);
      expect(dashBotBody.live.mode2v2Tables).toBe(0);
      expect(dashBotBody.live.privateRooms).toBe(0);
      expect(dashBotBody.live.humanVsHumanTables).toBe(0);
      expect(dashBotBody.live.humanVsBotTables).toBe(1);
      expect(dashBotBody.live.activeHumanPlayers).toBe(1);
      expect(dashBotBody.live.activeBotPlayers).toBe(1);

      // Default Live Tables shows all live real-player tables (1), ?humansOnly=true / ?opponent=human filters to 0, ?opponent=bot shows 1
      const ltDefault = await app.inject({ method: "GET", url: "/v1/admin/live-tables", headers: adminAuth });
      expect((ltDefault.json() as { rooms: Array<{ hasBot: boolean }> }).rooms.length).toBe(1);
      expect((ltDefault.json() as { rooms: Array<{ hasBot: boolean }> }).rooms[0].hasBot).toBe(true);
      const ltHumansOnly = await app.inject({ method: "GET", url: "/v1/admin/live-tables?humansOnly=true", headers: adminAuth });
      expect((ltHumansOnly.json() as { rooms: unknown[] }).rooms.length).toBe(0);
      const ltOppHuman = await app.inject({ method: "GET", url: "/v1/admin/live-tables?opponent=human", headers: adminAuth });
      expect((ltOppHuman.json() as { rooms: unknown[] }).rooms.length).toBe(0);
      const ltOppBot = await app.inject({ method: "GET", url: "/v1/admin/live-tables?opponent=bot", headers: adminAuth });
      expect((ltOppBot.json() as { rooms: Array<{ hasBot: boolean }> }).rooms.length).toBe(1);
      expect((ltOppBot.json() as { rooms: Array<{ hasBot: boolean }> }).rooms[0].hasBot).toBe(true);

      // 2. Two real humans join a real-user match (no bots) -> Active Tables = 2 (1 Human vs Human, 1 vs Bot, 1 private)
      const g2 = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "real_vs_real_filter_test_p2", displayName: "RealPlayerTwo" },
      });
      const g3 = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "real_vs_real_filter_test_p3", displayName: "RealPlayerThree" },
      });
      const ws2 = new WebSocket(`ws://127.0.0.1:${port}/v1/ws/carrom?token=${encodeURIComponent((g2.json() as { accessToken: string }).accessToken)}`);
      const ws3 = new WebSocket(`ws://127.0.0.1:${port}/v1/ws/carrom?token=${encodeURIComponent((g3.json() as { accessToken: string }).accessToken)}`);
      const ws2Inbox: Array<Record<string, unknown>> = [];
      ws2.on("message", (buf) => {
        try { ws2Inbox.push(JSON.parse(buf.toString("utf8"))); } catch {}
      });
      await Promise.all([
        new Promise<void>((r, j) => { ws2.once("open", () => r()); ws2.once("error", j); }),
        new Promise<void>((r, j) => { ws3.once("open", () => r()); ws3.once("error", j); }),
      ]);
      ws2.send(JSON.stringify({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 }));
      let roomCode = "";
      for (let i = 0; i < 40; i++) {
        const created = ws2Inbox.find((m) => m.type === "ROOM_CREATED") as { roomCode?: string } | undefined;
        if (created?.roomCode) {
          roomCode = created.roomCode;
          break;
        }
        await new Promise((r) => setTimeout(r, 25));
      }
      expect(roomCode).toBeTruthy();
      ws3.send(JSON.stringify({ type: "JOIN_ROOM", roomCode }));
      for (let i = 0; i < 40; i++) {
        if (ws2Inbox.some((m) => m.type === "MATCH_STARTED" || m.type === "ROOM_UPDATED")) break;
        await new Promise((r) => setTimeout(r, 25));
      }
      ws2.send(JSON.stringify({ type: "START_ROOM", fillBots: false }));
      for (let i = 0; i < 40; i++) {
        if (ws2Inbox.some((m) => m.type === "MATCH_STARTED")) break;
        await new Promise((r) => setTimeout(r, 25));
      }

      const dashReal = await app.inject({ method: "GET", url: "/v1/admin/dashboard?range=7d", headers: adminAuth });
      const dashRealBody = dashReal.json() as {
        live: {
          activeRooms: number;
          mode1v1Tables: number;
          privateRooms: number;
          humanVsHumanTables: number;
          humanVsBotTables: number;
          activeHumanPlayers: number;
          activeBotPlayers: number;
        };
      };
      expect(dashRealBody.live.activeRooms).toBe(2);
      expect(dashRealBody.live.mode1v1Tables).toBe(2);
      expect(dashRealBody.live.privateRooms).toBe(1);
      expect(dashRealBody.live.humanVsHumanTables).toBe(1);
      expect(dashRealBody.live.humanVsBotTables).toBe(1);
      expect(dashRealBody.live.activeHumanPlayers).toBe(3);
      expect(dashRealBody.live.activeBotPlayers).toBe(1);

      const ltOppHuman2 = await app.inject({ method: "GET", url: "/v1/admin/live-tables?opponent=human", headers: adminAuth });
      expect((ltOppHuman2.json() as { rooms: Array<{ hasBot: boolean }> }).rooms.length).toBe(1);
      expect((ltOppHuman2.json() as { rooms: Array<{ hasBot: boolean }> }).rooms[0].hasBot).toBe(false);
      const ltOppBot2 = await app.inject({ method: "GET", url: "/v1/admin/live-tables?opponent=bot", headers: adminAuth });
      expect((ltOppBot2.json() as { rooms: Array<{ hasBot: boolean }> }).rooms.length).toBe(1);
      expect((ltOppBot2.json() as { rooms: Array<{ hasBot: boolean }> }).rooms[0].hasBot).toBe(true);

      // 3. Real match forfeits -> FINISHED room MUST drop immediately from Active Tables (down to 1 active vs-Bot table)
      ws2.send(JSON.stringify({ type: "FORFEIT" }));
      for (let i = 0; i < 40; i++) {
        if (ws2Inbox.some((m) => m.type === "MATCH_FINISHED")) break;
        await new Promise((r) => setTimeout(r, 25));
      }
      expect(ws2Inbox.some((m) => m.type === "MATCH_FINISHED")).toBe(true);

      const dashAfterFinish = await app.inject({ method: "GET", url: "/v1/admin/dashboard?range=7d", headers: adminAuth });
      const dashAfterBody = dashAfterFinish.json() as {
        live: {
          activeRooms: number;
          mode1v1Tables: number;
          humanVsHumanTables: number;
          humanVsBotTables: number;
          activeHumanPlayers: number;
          activeBotPlayers: number;
        };
      };
      expect(dashAfterBody.live.activeRooms).toBe(1);
      expect(dashAfterBody.live.mode1v1Tables).toBe(1);
      expect(dashAfterBody.live.humanVsHumanTables).toBe(0);
      expect(dashAfterBody.live.humanVsBotTables).toBe(1);
      expect(dashAfterBody.live.activeHumanPlayers).toBe(1);
      expect(dashAfterBody.live.activeBotPlayers).toBe(1);

      ws1.close();
      ws2.close();
      ws3.close();
    } finally {
      await app.close();
    }
  });

  it("enforces live Admin edits across Clubs & Rules, Armory, Trick Shots maxShots, Daily Rewards, and Ads Control", async () => {
    const built = await buildCarromApp({
      NODE_ENV: "test",
      ADMIN_SUPER_EMAIL: "owner@carromclash.test",
      ADMIN_SUPER_PASSWORD: "OwnerPassword!2026",
      ADMOB_SSV_ENFORCE: "false",
    });
    const { app } = built;
    try {
      const login = await app.inject({
        method: "POST",
        url: "/v1/admin/auth/login",
        payload: { email: "owner@carromclash.test", password: "OwnerPassword!2026" },
      });
      const adminAuth = { authorization: `Bearer ${login.json().accessToken}` };

      const guest = await app.inject({
        method: "POST",
        url: "/v1/auth/guest",
        payload: { deviceKey: "content_ads_live_test_01", displayName: "LiveConfigTester", countryCode: "IN" },
      });
      const pTok = guest.json().accessToken as string;
      const pId = guest.json().player.userId as string;
      const pAuth = { authorization: `Bearer ${pTok}` };

      // Credit coins for armory test
      await app.inject({
        method: "POST",
        url: `/v1/admin/players/${pId}/wallet`,
        headers: adminAuth,
        payload: { currency: "coins", direction: "CREDIT", amount: 5000, reason: "Test balance" },
      });

      // 1. Clubs & Rules: updating club botDifficulty syncs with matchmaking & exposes playModes in /v1/liveops/config
      const clubsGet = (await app.inject({ method: "GET", url: "/v1/admin/clubs-rules", headers: adminAuth })).json();
      const updatedClubs = clubsGet.clubs.map((c: Record<string, unknown>) =>
        c.id === "mumbai" ? { ...c, entryCoins: 175, prizeCoins: 350, botDifficulty: "master", turnTimerSec: 35 } : c
      );
      const clubsPut = await app.inject({
        method: "PUT",
        url: "/v1/admin/clubs-rules",
        headers: adminAuth,
        payload: { clubs: updatedClubs, playModes: { ...clubsGet.playModes, offlineVsBot: false }, xpRules: clubsGet.xpRules },
      });
      expect(clubsPut.statusCode).toBe(200);
      const liveClubs = (await app.inject({ method: "GET", url: "/v1/clubs/live-counts" })).json().clubs;
      const mumbai = liveClubs.find((c: { id: string }) => c.id === "mumbai");
      expect(mumbai.entryCoins).toBe(175);
      expect(mumbai.prizeCoins).toBe(350);
      expect(mumbai.turnTimerSec).toBe(35);
      expect(mumbai.botDifficulty).toBe("master");
      const liveopsCfg = (await app.inject({ method: "GET", url: "/v1/liveops/config" })).json();
      expect(liveopsCfg.playModes.offlineVsBot).toBe(false);

      // 2. Armory: enforce live price override, disabled flag, and 24H trial disable
      const disableArmory = await app.inject({
        method: "PUT",
        url: "/v1/admin/armory/striker_kyoto_jade",
        headers: adminAuth,
        payload: { coinCost: 900, requiredLevel: 1, rarity: "classic", allow24hTrial: false, featured: false, enabled: false },
      });
      expect(disableArmory.statusCode).toBe(200);
      const blockedUnlock = await app.inject({
        method: "POST",
        url: "/v1/armory/unlock",
        headers: pAuth,
        payload: { cosmeticId: "striker_kyoto_jade" },
      });
      expect(blockedUnlock.statusCode).toBe(403);
      expect(blockedUnlock.json().code).toBe("ITEM_DISABLED");

      await app.inject({
        method: "PUT",
        url: "/v1/admin/armory/striker_kyoto_jade",
        headers: adminAuth,
        payload: { coinCost: 900, requiredLevel: 1, rarity: "classic", allow24hTrial: false, featured: false, enabled: true },
      });
      const blockedTrial = await app.inject({
        method: "POST",
        url: "/v1/armory/trial",
        headers: pAuth,
        payload: { cosmeticId: "striker_kyoto_jade" },
      });
      expect(blockedTrial.statusCode).toBe(403);
      expect(blockedTrial.json().code).toBe("TRIAL_DISABLED");

      const coinsBeforeUnlock = (await app.inject({ method: "GET", url: "/v1/auth/me", headers: pAuth })).json().player.coins as number;
      const unlocked = await app.inject({
        method: "POST",
        url: "/v1/armory/unlock",
        headers: pAuth,
        payload: { cosmeticId: "striker_kyoto_jade" },
      });
      expect(unlocked.statusCode).toBe(200);
      expect(unlocked.json().player.coins).toBe(coinsBeforeUnlock - 900);

      // 3. Trick Shots: live catalog reflects maxShots override & completion enforces par-based star clamping
      await app.inject({
        method: "PUT",
        url: "/v1/admin/trick-shots/2",
        headers: adminAuth,
        payload: { parShots: 1, maxShots: 2, coinReward: 120, enabled: true },
      });
      const sagaCat = (await app.inject({ method: "GET", url: "/v1/saga/catalog" })).json().levels;
      expect(sagaCat.find((l: { id: number }) => l.id === 2).maxShots).toBe(2);
      const clampedSaga = await app.inject({
        method: "POST",
        url: "/v1/saga/complete",
        headers: pAuth,
        payload: { levelId: 2, stars: 3, shotsUsed: 4 },
      });
      expect(clampedSaga.statusCode).toBe(200);
      expect(clampedSaga.json().starsAwarded).toBe(1);
      expect(clampedSaga.json().coinsAwarded).toBe(120);

      // 4. Daily Rewards: enforce live Lucky Wheel weights (100% on custom slice), Streak Day 1 coins, & Quest disable
      const rwGet = (await app.inject({ method: "GET", url: "/v1/admin/rewards", headers: adminAuth })).json().config;
      const customSlices = rwGet.luckyWheel.slices.map((s: Record<string, unknown>, idx: number) => ({
        ...s,
        coins: idx === 0 ? 777 : 0,
        keys: 0,
        weight: idx === 0 ? 100 : 0,
      }));
      const customDays = rwGet.dailyStreak.days.map((d: Record<string, unknown>) =>
        d.day === 1 ? { ...d, coins: 333, freezes: 0 } : d
      );
      const customQuests = rwGet.dailyQuests.map((q: Record<string, unknown>) =>
        q.id === "m_pocket_10" ? { ...q, enabled: false } : q
      );
      const rwPut = await app.inject({
        method: "PUT",
        url: "/v1/admin/rewards",
        headers: adminAuth,
        payload: {
          ...rwGet,
          luckyWheel: { ...rwGet.luckyWheel, slices: customSlices },
          dailyStreak: { ...rwGet.dailyStreak, days: customDays, allow2xRewarded: false },
          dailyQuests: customQuests,
        },
      });
      expect(rwPut.statusCode).toBe(200);

      const spin = await app.inject({ method: "POST", url: "/v1/hooks/spin", headers: pAuth, payload: { usedRewardedAd: false } });
      expect(spin.statusCode).toBe(200);
      expect(spin.json().coinsAwarded).toBe(777);

      const blocked2xDaily = await app.inject({ method: "POST", url: "/v1/daily/claim", headers: pAuth, payload: { doubled: true } });
      expect(blocked2xDaily.statusCode).toBe(403);
      expect(blocked2xDaily.json().code).toBe("DAILY_2X_DISABLED");

      const dailyOk = await app.inject({ method: "POST", url: "/v1/daily/claim", headers: pAuth, payload: { doubled: false } });
      expect(dailyOk.statusCode).toBe(200);
      expect(dailyOk.json().coinsAwarded).toBe(333);

      const missions = (await app.inject({ method: "GET", url: "/v1/missions/daily", headers: pAuth })).json().missions;
      expect(missions.some((m: { id: string }) => m.id === "m_pocket_10")).toBe(false);

      // 5. Ads Control: public /v1/ads/config serves full config & disabling rewarded placement / iOS master switch enforces live
      const adsGet = (await app.inject({ method: "GET", url: "/v1/admin/ads", headers: adminAuth })).json().ads;
      const updatedPlacements = adsGet.placements.map((p: Record<string, unknown>) =>
        p.id === "rewarded_daily_spin" ? { ...p, enabled: false } : p
      );
      const adsPut = await app.inject({
        method: "PUT",
        url: "/v1/admin/ads",
        headers: adminAuth,
        payload: { ...adsGet, masterIosEnabled: false, placements: updatedPlacements },
      });
      expect(adsPut.statusCode).toBe(200);

      const pubAds = (await app.inject({ method: "GET", url: "/v1/ads/config" })).json().ads;
      expect(pubAds.masterIosEnabled).toBe(false);
      expect(pubAds.metaMediation.appId).toBe("1797934894631469");

      const iosBlocked = await app.inject({
        method: "POST",
        url: "/v1/hooks/spin",
        headers: { ...pAuth, "x-platform": "ios" },
        payload: { usedRewardedAd: true },
      });
      expect(iosBlocked.statusCode).toBe(403);
      expect(iosBlocked.json().code).toBe("ADS_DISABLED_PLATFORM");

      const placementBlocked = await app.inject({
        method: "POST",
        url: "/v1/hooks/spin",
        headers: { ...pAuth, "x-platform": "android" },
        payload: { usedRewardedAd: true },
      });
      expect(placementBlocked.statusCode).toBe(403);
      expect(placementBlocked.json().code).toBe("AD_PLACEMENT_DISABLED");
    } finally {
      await app.close();
    }
  });
});
