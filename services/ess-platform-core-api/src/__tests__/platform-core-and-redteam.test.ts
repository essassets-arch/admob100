import { afterAll, beforeAll, describe, expect, it } from "vitest";
import { buildPlatformCoreApp, type BuiltPlatformCore } from "../app.js";
import { PrismaPlatformCoreStore, type IPrismaPlatformClient, type IPrismaTxClient } from "../store/prismaPlatformStore.js";

describe("ESS Platform Core API — 100-Game Super Admin, Live Bible, Daily Hooks & 12-Vector Security Fortress Red-Team Suite", () => {
  let srv: BuiltPlatformCore;
  let superToken = "";
  let liveOpsToken = "";
  let financeToken = "";
  let playerToken = "";
  let playerRefresh = "";
  let playerId = "";

  beforeAll(async () => {
    srv = await buildPlatformCoreApp({ NODE_ENV: "test", TRUST_PROXY_HOPS: "1" });

    const rSuper = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/login",
      payload: { email: srv.env.ADMIN_SUPER_EMAIL, password: srv.env.ADMIN_SUPER_PASSWORD },
    });
    expect(rSuper.statusCode).toBe(200);
    superToken = rSuper.json().accessToken;

    const rLive = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/login",
      payload: { email: "liveops@emperorsmartsolutions.com", password: "LiveOps#2026!" },
    });
    expect(rLive.statusCode).toBe(200);
    liveOpsToken = rLive.json().accessToken;

    const rFin = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/login",
      payload: { email: "finance@emperorsmartsolutions.com", password: "Treasury#2026!" },
    });
    expect(rFin.statusCode).toBe(200);
    financeToken = rFin.json().accessToken;

    const rPlayer = await srv.app.inject({
      method: "POST",
      url: "/v1/auth/guest",
      payload: { deviceKey: "redteam-dev-001", displayName: "Aarav_Test", countryCode: "IN", gameId: "carrom_clash_021" },
    });
    expect(rPlayer.statusCode).toBe(200);
    playerToken = rPlayer.json().accessToken;
    playerRefresh = rPlayer.json().refreshToken;
    playerId = rPlayer.json().player.userId;
  });

  afterAll(async () => {
    await srv.app.close();
  });

  it("Vector 1 & 2 (RBAC + BFLA + IDOR/Scope Isolation): loads 100+ games and blocks unauthorized roles & unassigned games", async () => {
    const rGames = await srv.app.inject({
      method: "GET",
      url: "/v1/admin/games?limit=50",
      headers: { authorization: `Bearer ${superToken}` },
    });
    expect(rGames.statusCode).toBe(200);
    expect(rGames.json().total).toBeGreaterThanOrEqual(100);

    // LiveOps CAN read Carrom Bible, but MUST receive 403 on an unassigned app (IDOR / game-scope isolation)
    const okCarrom = await srv.app.inject({
      method: "GET",
      url: "/v1/admin/games/carrom_clash_021/bible",
      headers: { authorization: `Bearer ${liveOpsToken}` },
    });
    expect(okCarrom.statusCode).toBe(200);

    const forbiddenOther = await srv.app.inject({
      method: "GET",
      url: "/v1/admin/games/block_grid_011/bible",
      headers: { authorization: `Bearer ${liveOpsToken}` },
    });
    expect(forbiddenOther.statusCode).toBe(403);
    expect(forbiddenOther.json().code).toBe("ADMIN_GAME_SCOPE_FORBIDDEN");

    // BFLA: FINANCE role CANNOT create global bans or view SUPER_ADMIN team list; PLAYER token rejected (401)
    const finBan = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/bans",
      headers: { authorization: `Bearer ${financeToken}` },
      payload: { targetType: "USER", targetValue: playerId, reason: "Unauthorized escalation test" },
    });
    expect(finBan.statusCode).toBe(403);
    expect(finBan.json().code).toBe("ADMIN_ROLE_FORBIDDEN");

    const playerAdminTry = await srv.app.inject({
      method: "GET",
      url: "/v1/admin/team",
      headers: { authorization: `Bearer ${playerToken}` },
    });
    expect(playerAdminTry.statusCode).toBe(401);
  });

  it("Vector 3 (Policy-Safe AdMob Lock + Rollback): rejects bannerInGameplay=true and supports Live Bible version rollback", async () => {
    const boot1 = await srv.app.inject({ method: "GET", url: "/v1/public/games/carrom_clash_021/bootstrap" });
    expect(boot1.statusCode).toBe(200);
    const initialVer = boot1.json().bibleVersion;
    const admob = boot1.json().liveBible.admob;

    const badAd = await srv.app.inject({
      method: "PUT",
      url: "/v1/admin/games/carrom_clash_021/admob",
      headers: { authorization: `Bearer ${superToken}` },
      payload: { ...admob, bannerInGameplay: true },
    });
    expect(badAd.statusCode).toBe(400);
    expect(badAd.json().code).toBe("ADMOB_POLICY_REJECTED");

    const goodAd = await srv.app.inject({
      method: "PUT",
      url: "/v1/admin/games/carrom_clash_021/admob",
      headers: { authorization: `Bearer ${superToken}` },
      payload: { ...admob, interstitialCooldownSec: 180 },
    });
    expect(goodAd.statusCode).toBe(200);

    const boot2 = await srv.app.inject({ method: "GET", url: "/v1/public/games/carrom_clash_021/bootstrap" });
    expect(boot2.json().liveBible.admob.interstitialCooldownSec).toBe(180);

    const rb = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/games/carrom_clash_021/bible/rollback",
      headers: { authorization: `Bearer ${superToken}` },
      payload: { targetVersion: initialVer },
    });
    expect(rb.statusCode).toBe(200);
    const boot3 = await srv.app.inject({ method: "GET", url: "/v1/public/games/carrom_clash_021/bootstrap" });
    expect(boot3.json().liveBible.admob.interstitialCooldownSec).toBe(admob.interstitialCooldownSec);
  });

  it("Vector 4 & 5 (Audio Magic-Byte Rejection + Binary Quarantine + 1-Click Emergency Kill-Switch)", async () => {
    const badUpload = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/audio-vault/upload",
      headers: { authorization: `Bearer ${superToken}` },
      payload: {
        clipId: "clip_bad_exe_99",
        gameId: "carrom_clash_021",
        title: "Fake EXE",
        captionText: "Fake",
        language: "hi-IN",
        triggerType: "MANUAL_SOUNDBOARD",
        durationMs: 1200,
        audioBase64: Buffer.from("MZ_NOT_A_WAV_FILE_PAYLOAD").toString("base64"),
      },
    });
    expect(badUpload.statusCode).toBe(422);
    expect(badUpload.json().code).toBe("INVALID_AUDIO_MAGIC_BYTES");

    const validWav = Buffer.concat([Buffer.from("RIFF"), Buffer.alloc(4), Buffer.from("WAVEfmt "), Buffer.alloc(32)]);
    const goodUpload = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/audio-vault/upload",
      headers: { authorization: `Bearer ${superToken}` },
      payload: {
        clipId: "clip_guj_test_09",
        gameId: "carrom_clash_021",
        title: "Waah Bhai Waah!",
        captionText: "Waah bhai waah!",
        language: "gu-IN",
        triggerType: "ON_QUEEN_COVER",
        durationMs: 1400,
        audioBase64: validWav.toString("base64"),
      },
    });
    expect(goodUpload.statusCode).toBe(201);
    expect(goodUpload.json().clip.status).toBe("PENDING_APPROVAL");
    expect(goodUpload.json().clip.audioUrl).toBe("/v1/public/audio/clip_guj_test_09");

    // Quarantined clip MUST return 403 publicly, but 200 for authorized Admin preview!
    const pubQuarantine = await srv.app.inject({ method: "GET", url: "/v1/public/audio/clip_guj_test_09" });
    expect(pubQuarantine.statusCode).toBe(403);
    const adminPreview = await srv.app.inject({
      method: "GET",
      url: "/v1/public/audio/clip_guj_test_09",
      headers: { authorization: `Bearer ${superToken}` },
    });
    expect(adminPreview.statusCode).toBe(200);
    expect(adminPreview.headers["x-content-type-options"]).toBe("nosniff");

    // Approve -> publicly streamable (200) and visible in /bootstrap
    const approved = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/audio-vault/clip_guj_test_09/review",
      headers: { authorization: `Bearer ${superToken}` },
      payload: {
        decision: "APPROVE",
        checklistOriginalLicensed: true,
        checklistZeroHateSlurs: true,
        checklistClearVolume: true,
        reason: "Studio recorded original Gujarati line",
      },
    });
    expect(approved.statusCode).toBe(200);
    const pubApproved = await srv.app.inject({ method: "GET", url: "/v1/public/audio/clip_guj_test_09" });
    expect(pubApproved.statusCode).toBe(200);
    expect(pubApproved.headers["content-type"]).toContain("audio/wav");

    // 1-Click Global Emergency Mute Kill-Switch removes it from /bootstrap AND blocks /v1/public/audio immediately!
    const kill = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/audio-vault/clip_guj_test_09/kill-switch",
      headers: { authorization: `Bearer ${superToken}` },
      payload: { reason: "Emergency review" },
    });
    expect(kill.statusCode).toBe(200);
    const bootKilled = await srv.app.inject({ method: "GET", url: "/v1/public/games/carrom_clash_021/bootstrap" });
    expect(bootKilled.json().approvedAudioPack.some((c: { clipId: string }) => c.clipId === "clip_guj_test_09")).toBe(false);
    const pubKilled = await srv.app.inject({ method: "GET", url: "/v1/public/audio/clip_guj_test_09" });
    expect(pubKilled.statusCode).toBe(403);
  });

  it("Vector 6 & 7 (Daily Hooks, Offline XP Cap Split & Concurrent Double-Spend Race Lock)", async () => {
    const s1 = await srv.app.inject({
      method: "POST",
      url: "/v1/games/carrom_clash_021/hooks/spinner/spin",
      headers: { authorization: `Bearer ${playerToken}` },
      payload: { useRewardedAd: false, idempotencyKey: "spin-req-1" },
    });
    expect(s1.statusCode).toBe(200);

    const s2Blocked = await srv.app.inject({
      method: "POST",
      url: "/v1/games/carrom_clash_021/hooks/spinner/spin",
      headers: { authorization: `Bearer ${playerToken}` },
      payload: { useRewardedAd: false, idempotencyKey: "spin-req-2" },
    });
    expect(s2Blocked.statusCode).toBe(409);

    const b1 = await srv.app.inject({
      method: "POST",
      url: "/v1/games/carrom_clash_021/hooks/bucket/collect",
      headers: { authorization: `Bearer ${playerToken}` },
      payload: { boostedByRewardedAd: true, idempotencyKey: "bucket-req-1" },
    });
    expect(b1.statusCode).toBe(200);
    expect(b1.json().coinsAwarded).toBeGreaterThanOrEqual(2000);

    const b2 = await srv.app.inject({
      method: "POST",
      url: "/v1/games/carrom_clash_021/hooks/bucket/collect",
      headers: { authorization: `Bearer ${playerToken}` },
      payload: { boostedByRewardedAd: false, idempotencyKey: "bucket-req-2" },
    });
    expect(b2.statusCode).toBe(409);

    const off1 = await srv.app.inject({
      method: "POST",
      url: "/v1/games/carrom_clash_021/offline/sync-xp",
      headers: { authorization: `Bearer ${playerToken}` },
      payload: { subMode: "pass_and_play_2v2", matchesCompleted: 5 },
    });
    expect(off1.statusCode).toBe(200);
    expect(off1.json().coinsAwarded).toBe(0);
    expect(off1.json().trophiesDelta).toBe(0);
    expect(off1.json().xpAwarded).toBe(100);

    const off2 = await srv.app.inject({
      method: "POST",
      url: "/v1/games/carrom_clash_021/offline/sync-xp",
      headers: { authorization: `Bearer ${playerToken}` },
      payload: { subMode: "pass_and_play_1v1", matchesCompleted: 3 },
    });
    expect(off2.json().xpAwarded).toBe(0);

    const bal = srv.store.getWalletBalance("carrom_clash_021", playerId, "coins");
    const [t1, t2] = await Promise.all([
      srv.store.transferDoubleEntry({
        gameId: "carrom_clash_021",
        debitAccount: `player:${playerId}`,
        creditAccount: "sink:test",
        currency: "coins",
        amountMinor: Math.floor(bal * 0.8),
        reason: "RACE_TEST_1",
        idempotencyKey: "race-1",
        actorId: playerId,
      }),
      srv.store.transferDoubleEntry({
        gameId: "carrom_clash_021",
        debitAccount: `player:${playerId}`,
        creditAccount: "sink:test",
        currency: "coins",
        amountMinor: Math.floor(bal * 0.8),
        reason: "RACE_TEST_2",
        idempotencyKey: "race-2",
        actorId: playerId,
      }),
    ]);
    expect([t1.ok, t2.ok].filter(Boolean)).toHaveLength(1);
    expect(srv.store.getWalletBalance("carrom_clash_021", playerId, "coins")).toBeGreaterThanOrEqual(0);
  });

  it("Vector 8, 9 & 10 (Mass Assignment, SQLi/XSS Neutralization & Refresh Token Reuse Revocation)", async () => {
    // Strict Zod DTO rejects mass-assignment fields like `role: "SUPER_ADMIN"` or `coins: 999999`
    const massAssign = await srv.app.inject({
      method: "POST",
      url: "/v1/auth/guest",
      payload: {
        deviceKey: "mass-assign-dev",
        displayName: "Attacker",
        role: "SUPER_ADMIN",
        coins: 999999,
      },
    });
    expect(massAssign.statusCode).toBe(400);

    // SQLi / XSS payload in games search safely returns 0 matches without crashing or executing
    const sqli = await srv.app.inject({
      method: "GET",
      url: "/v1/admin/games?q=" + encodeURIComponent("' OR 1=1; DROP TABLE users;-- <script>alert(1)</script>"),
      headers: { authorization: `Bearer ${superToken}` },
    });
    expect(sqli.statusCode).toBe(200);
    expect(sqli.json().total).toBe(0);

    // Refresh token rotation & family-wide reuse revocation
    const r1 = await srv.app.inject({
      method: "POST",
      url: "/v1/auth/refresh",
      payload: { refreshToken: playerRefresh },
    });
    expect(r1.statusCode).toBe(200);
    const secondRefresh = r1.json().refreshToken;

    const replay = await srv.app.inject({
      method: "POST",
      url: "/v1/auth/refresh",
      payload: { refreshToken: playerRefresh },
    });
    expect(replay.statusCode).toBe(401);
    expect(replay.json().code).toBe("REFRESH_REUSE_FAMILY_REVOKED");

    const child = await srv.app.inject({
      method: "POST",
      url: "/v1/auth/refresh",
      payload: { refreshToken: secondRefresh },
    });
    expect(child.statusCode).toBe(401);

    // Multi-lang chat blocks UPI scams
    const badChat = await srv.app.inject({
      method: "POST",
      url: "/v1/games/carrom_clash_021/social/chat",
      headers: { authorization: `Bearer ${playerToken}` },
      payload: { channel: "room:CAR-1234", kind: "text", body: "send 500 to hacker@okaxis" },
    });
    expect(badChat.statusCode).toBe(422);
  });

  it("Vector 11 & 12 (Brute-Force 429 + XFF Spoof Resistance + Live Tables Telemetry + Global Ban Check & Revoke)", async () => {
    // Brute-force login with rotating LEFTMOST spoofed X-Forwarded-For MUST still hit 429 because TRUST_PROXY_HOPS=1 trusts only rightmost edge IP!
    const targetEmail = "bruteforce@emperorsmartsolutions.com";
    let saw429 = false;
    for (let i = 0; i < 12; i++) {
      const attempt = await srv.app.inject({
        method: "POST",
        url: "/v1/admin/login",
        headers: { "x-forwarded-for": `198.51.100.${i + 1}, 203.0.113.55` },
        payload: { email: targetEmail, password: "WrongPassword123!" },
      });
      if (attempt.statusCode === 429) {
        saw429 = true;
        break;
      }
    }
    expect(saw429).toBe(true);

    // Pod heartbeat updates /v1/admin/live-tables
    const hb = await srv.app.inject({
      method: "POST",
      url: "/v1/internal/pods/heartbeat",
      headers: { "x-ess-internal-key": srv.env.ESS_INTERNAL_SERVICE_KEY },
      payload: {
        gameId: "inkclash_001",
        ccu: 512,
        activeTables: 94,
        mode1v1Tables: 62,
        mode2v2Tables: 22,
        privateRooms: 10,
      },
    });
    expect(hb.statusCode).toBe(200);

    const liveTables = await srv.app.inject({
      method: "GET",
      url: "/v1/admin/live-tables",
      headers: { authorization: `Bearer ${superToken}` },
    });
    expect(liveTables.statusCode).toBe(200);
    const nonoPod = liveTables.json().pods.find((p: { gameId: string }) => p.gameId === "inkclash_001");
    expect(nonoPod.ccu).toBe(512);
    expect(nonoPod.mode2v2Tables).toBe(22);

    // Global Ban -> Pod internal check returns banned=true -> Admin revokes ban -> returns banned=false
    const banCreate = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/bans",
      headers: { authorization: `Bearer ${superToken}` },
      payload: { targetType: "USER", targetValue: playerId, reason: "Red-team speedhack test" },
    });
    expect(banCreate.statusCode).toBe(201);
    const banId = banCreate.json().ban.id;

    const checkBanned = await srv.app.inject({
      method: "GET",
      url: `/v1/internal/bans/check?userId=${playerId}`,
      headers: { "x-ess-internal-key": srv.env.ESS_INTERNAL_SERVICE_KEY },
    });
    expect(checkBanned.statusCode).toBe(200);
    expect(checkBanned.json().banned).toBe(true);

    const revoke = await srv.app.inject({
      method: "POST",
      url: `/v1/admin/bans/${banId}/revoke`,
      headers: { authorization: `Bearer ${superToken}` },
      payload: { reason: "False positive cleared" },
    });
    expect(revoke.statusCode).toBe(200);
    expect(revoke.json().revoked).toBe(true);

    const checkAfterRevoke = await srv.app.inject({
      method: "GET",
      url: `/v1/internal/bans/check?userId=${playerId}`,
      headers: { "x-ess-internal-key": srv.env.ESS_INTERNAL_SERVICE_KEY },
    });
    expect(checkAfterRevoke.json().banned).toBe(false);
  });

  it("verifies PrismaPlatformCoreStore executes ACID $transaction with ordered SELECT ... FOR UPDATE row locks", async () => {
    const executedSql: string[] = [];
    const lockOrder: string[] = [];
    const balances = new Map<string, bigint>([
      ["carrom_clash_021:22222222-2222-4222-8222-222222222222:coins", 1000n],
      ["carrom_clash_021:11111111-1111-4111-8111-111111111111:coins", 200n],
    ]);

    const mockPrisma: IPrismaPlatformClient = {
      async $transaction<T>(fn: (tx: IPrismaTxClient) => Promise<T>): Promise<T> {
        const tx: IPrismaTxClient = {
          async $queryRawUnsafe<R>(query: string, ...values: unknown[]): Promise<R> {
            executedSql.push(query);
            if (query.includes("FROM double_entry_ledger")) return [] as unknown as R;
            if (query.includes("FOR UPDATE")) {
              const uid = String(values[1]);
              lockOrder.push(uid);
              const bal = balances.get(`${values[0]}:${uid}:${values[2]}`) ?? 0n;
              return [{ balance_minor: bal, frozen: false }] as unknown as R;
            }
            return [] as unknown as R;
          },
          async $executeRawUnsafe(query: string, ...values: unknown[]): Promise<number> {
            executedSql.push(query);
            if (query.includes("UPDATE wallet_accounts")) {
              balances.set(`${values[1]}:${values[2]}:${values[3]}`, BigInt(String(values[0])));
            }
            return 1;
          },
        };
        return fn(tx);
      },
      async $executeRawUnsafe(): Promise<number> {
        return 1;
      },
      async $disconnect(): Promise<void> {
        return;
      },
    };

    const prismaStore = new PrismaPlatformCoreStore(srv.env, mockPrisma);
    expect(prismaStore.storageMode).toBe("prisma");

    // Transfer from player 222... to player 111... MUST lock 111... BEFORE 222... (deadlock-free ascending order!)
    const txRes = await prismaStore.transferDoubleEntry({
      gameId: "carrom_clash_021",
      debitAccount: "player:22222222-2222-4222-8222-222222222222",
      creditAccount: "player:11111111-1111-4111-8111-111111111111",
      currency: "coins",
      amountMinor: 350,
      reason: "PRISMA_ACID_LOCK_TEST",
      idempotencyKey: "prisma-acid-001",
      actorId: "system",
    });

    expect(txRes.ok).toBe(true);
    expect(lockOrder).toEqual([
      "11111111-1111-4111-8111-111111111111",
      "22222222-2222-4222-8222-222222222222",
    ]);
    expect(executedSql.some((s) => s.includes("FOR UPDATE"))).toBe(true);
    expect(balances.get("carrom_clash_021:22222222-2222-4222-8222-222222222222:coins")).toBe(650n);
    expect(balances.get("carrom_clash_021:11111111-1111-4111-8111-111111111111:coins")).toBe(550n);
    await prismaStore.close();
  });

  it("registers external Hub-and-Spoke game flipora_022 with live per-placement AdMob matrix & pod heartbeat", async () => {
    const boot1 = await srv.app.inject({ method: "GET", url: "/v1/public/games/flipora_022/bootstrap" });
    expect(boot1.statusCode).toBe(200);
    const b1 = boot1.json();
    expect(b1.gameId).toBe("flipora_022");
    expect(b1.podProdUrl).toBe("https://flipora.emperorsmartsolutions.com");
    expect(b1.remoteConfig.minSupportedVersionCode).toBe(1);
    expect(b1.admob.bannerInGameplay).toBe(false);
    expect(Array.isArray(b1.admob.placements)).toBe(true);
    expect(b1.admob.placements.length).toBeGreaterThanOrEqual(6);

    // Toggle rewarded_double_coins OFF & app_open_resume ON via live AdMob policy update
    const nextAdmob = structuredClone(b1.admob);
    for (const pl of nextAdmob.placements) {
      if (pl.id === "rewarded_double_coins") pl.enabled = false;
      if (pl.id === "app_open_resume") pl.enabled = true;
    }

    const putRes = await srv.app.inject({
      method: "PUT",
      url: "/v1/admin/games/flipora_022/admob",
      headers: { authorization: `Bearer ${superToken}` },
      payload: nextAdmob,
    });
    expect(putRes.statusCode).toBe(200);

    const boot2 = await srv.app.inject({ method: "GET", url: "/v1/public/games/flipora_022/bootstrap" });
    expect(boot2.statusCode).toBe(200);
    const b2 = boot2.json();
    const dbl = b2.admob.placements.find((p: { id: string }) => p.id === "rewarded_double_coins");
    const appOpen = b2.admob.placements.find((p: { id: string }) => p.id === "app_open_resume");
    expect(dbl.enabled).toBe(false);
    expect(appOpen.enabled).toBe(true);

    // Reject illegal bannerInGameplay=true even when placements exist
    const badRes = await srv.app.inject({
      method: "PUT",
      url: "/v1/admin/games/flipora_022/admob",
      headers: { authorization: `Bearer ${superToken}` },
      payload: { ...nextAdmob, bannerInGameplay: true },
    });
    expect(badRes.statusCode).toBe(400);

    // Flipora Pod heartbeat updates /v1/admin/live-tables
    const hb = await srv.app.inject({
      method: "POST",
      url: "/v1/internal/pods/heartbeat",
      headers: { "x-ess-internal-key": srv.env.ESS_INTERNAL_SERVICE_KEY },
      payload: {
        gameId: "flipora_022",
        ccu: 88,
        activeTables: 22,
        mode1v1Tables: 12,
        mode2v2Tables: 8,
        privateRooms: 2,
      },
    });
    expect(hb.statusCode).toBe(200);
  });
});
