import { afterAll, beforeAll, describe, expect, it } from "vitest";
import { buildPlatformCoreApp, type BuiltPlatformCore } from "../app.js";

describe("ESS Platform Core API — 100-Game Super Admin, Live Bible, Daily Hooks & Security Fortress Red-Team Suite", () => {
  let srv: BuiltPlatformCore;
  let superToken = "";
  let liveOpsToken = "";
  let playerToken = "";
  let playerRefresh = "";
  let playerId = "";

  beforeAll(async () => {
    srv = await buildPlatformCoreApp({ NODE_ENV: "test" });

    // 1. Founder Super Admin Login
    const rSuper = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/login",
      payload: { email: srv.env.ADMIN_SUPER_EMAIL, password: srv.env.ADMIN_SUPER_PASSWORD },
    });
    expect(rSuper.statusCode).toBe(200);
    superToken = rSuper.json().accessToken;

    // 2. Scoped LiveOps Login (ONLY allowed carrom_clash_021 & inkclash_001)
    const rLive = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/login",
      payload: { email: "liveops@emperorsmartsolutions.com", password: "LiveOps#2026!" },
    });
    expect(rLive.statusCode).toBe(200);
    liveOpsToken = rLive.json().accessToken;

    // 3. Player Guest Auth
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

  it("loads All 100+ portfolio apps + Unity flagships and enforces scoped RBAC cross-game isolation", async () => {
    const rGames = await srv.app.inject({
      method: "GET",
      url: "/v1/admin/games?limit=50",
      headers: { authorization: `Bearer ${superToken}` },
    });
    expect(rGames.statusCode).toBe(200);
    expect(rGames.json().total).toBeGreaterThanOrEqual(100);

    // LiveOps CAN read Carrom Bible, but MUST receive 403 on an unassigned app (BFLA / horizontal scope check!)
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
  });

  it("enforces Policy-Safe AdMob lock (rejects bannerInGameplay=true) and propagates Live Bible updates to /bootstrap", async () => {
    const boot1 = await srv.app.inject({ method: "GET", url: "/v1/public/games/carrom_clash_021/bootstrap" });
    expect(boot1.statusCode).toBe(200);
    const admob = boot1.json().liveBible.admob;

    // Attempt to turn ON active gameplay banner -> MUST BE REJECTED (400)!
    const badAd = await srv.app.inject({
      method: "PUT",
      url: "/v1/admin/games/carrom_clash_021/admob",
      headers: { authorization: `Bearer ${superToken}` },
      payload: { ...admob, bannerInGameplay: true },
    });
    expect(badAd.statusCode).toBe(400);
    expect(badAd.json().code).toBe("ADMOB_POLICY_REJECTED");

    // Valid AdMob cooldown update propagates live to /bootstrap
    const goodAd = await srv.app.inject({
      method: "PUT",
      url: "/v1/admin/games/carrom_clash_021/admob",
      headers: { authorization: `Bearer ${superToken}` },
      payload: { ...admob, interstitialCooldownSec: 180 },
    });
    expect(goodAd.statusCode).toBe(200);

    const boot2 = await srv.app.inject({ method: "GET", url: "/v1/public/games/carrom_clash_021/bootstrap" });
    expect(boot2.json().liveBible.admob.interstitialCooldownSec).toBe(180);
  });

  it("enforces Global Audio/Meme Vault magic-byte check, PENDING_APPROVAL quarantine, checklist approval & 1-click emergency kill-switch", async () => {
    // 1. Disguised non-audio payload MUST fail magic-byte verification (422)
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

    // 2. Valid WAV header enters PENDING_APPROVAL and is NEVER leaked to public /bootstrap!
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

    const bootBefore = await srv.app.inject({ method: "GET", url: "/v1/public/games/carrom_clash_021/bootstrap" });
    expect(bootBefore.json().approvedAudioPack.some((c: { clipId: string }) => c.clipId === "clip_guj_test_09")).toBe(false);

    // 3. Approve with complete 3-point checklist -> appears on /bootstrap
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
    const bootAfter = await srv.app.inject({ method: "GET", url: "/v1/public/games/carrom_clash_021/bootstrap" });
    expect(bootAfter.json().approvedAudioPack.some((c: { clipId: string }) => c.clipId === "clip_guj_test_09")).toBe(true);

    // 4. 1-Click Global Emergency Mute Kill-Switch removes it instantly!
    const kill = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/audio-vault/clip_guj_test_09/kill-switch",
      headers: { authorization: `Bearer ${superToken}` },
      payload: { reason: "Emergency review" },
    });
    expect(kill.statusCode).toBe(200);
    const bootKilled = await srv.app.inject({ method: "GET", url: "/v1/public/games/carrom_clash_021/bootstrap" });
    expect(bootKilled.json().approvedAudioPack.some((c: { clipId: string }) => c.clipId === "clip_guj_test_09")).toBe(false);
  });

  it("enforces Server-Weighted Spinner caps, Coin Bucket server clock, Offline XP Anti-Cheat Split & Double-Spend Race Lock", async () => {
    // Spinner: 1 free + 2 rewarded = 3 max/day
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

    // Coin Bucket: collect once (2x boosted), immediate second collect MUST fail 409 (server clock!)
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

    // Offline Pass & Play XP cap: 0 coins, 0 trophies, capped strictly at 100 XP/day!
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

    // Double-Spend Race Check: drain wallet concurrently with 2 parallel debits > balance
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

  it("enforces Refresh Token Family Reuse Revocation & Multi-Language Chat UPI Blocking", async () => {
    const r1 = await srv.app.inject({
      method: "POST",
      url: "/v1/auth/refresh",
      payload: { refreshToken: playerRefresh },
    });
    expect(r1.statusCode).toBe(200);
    const secondRefresh = r1.json().refreshToken;

    // Replay old refresh token -> triggers family-wide revocation!
    const replay = await srv.app.inject({
      method: "POST",
      url: "/v1/auth/refresh",
      payload: { refreshToken: playerRefresh },
    });
    expect(replay.statusCode).toBe(401);
    expect(replay.json().code).toBe("REFRESH_REUSE_FAMILY_REVOKED");

    // Even the child token in the compromised family is now revoked!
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
});
