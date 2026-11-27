import { afterAll, beforeAll, describe, expect, it } from "vitest";
import { buildApp, type BuiltServer } from "../app.js";
import { computeOfflineVaultReward } from "../lib/charactersCatalog.js";
import { moderateChatMessage } from "../modules/chat/chatModeration.js";

describe("InkClash v3 360 Platform — FB/Snap OAuth, Offline Coin Vault, Safe Chat & Admin RBAC", () => {
  let srv: BuiltServer;

  beforeAll(async () => {
    srv = await buildApp({
      NODE_ENV: "test",
      ALLOW_DEV_OAUTH_TOKENS: "true",
      ADMIN_BOOTSTRAP_EMAIL: "founder@inkclash.app",
      ADMIN_BOOTSTRAP_KEY: "test-founder-admin-key-2026",
    });
  });

  afterAll(async () => {
    await srv.app.close();
  });

  it("1. Supports Facebook Limited Login & Snapchat OAuth 2.0 cross-device AWS account sync", async () => {
    const guest = await srv.app.inject({
      method: "POST",
      url: "/v1/auth/guest",
      payload: { deviceId: "dev-v3-social-001", displayName: "SocialHero", countryCode: "IN" },
    });
    expect(guest.statusCode).toBe(200);
    const guestBody = guest.json();

    // Upgrade Guest -> Snapchat OAuth 2.0 (preserving exact userId!)
    const snap = await srv.app.inject({
      method: "POST",
      url: "/v1/auth/snapchat",
      headers: { authorization: `Bearer ${guestBody.accessToken}` },
      payload: { idToken: "dev-snapchat:snap-user-9911", displayName: "SnapMaster" },
    });
    expect(snap.statusCode).toBe(200);
    expect(snap.json().provider).toBe("snapchat");
    expect(snap.json().userId).toBe(guestBody.userId);

    // Separate user signs in with Facebook OIDC
    const fb = await srv.app.inject({
      method: "POST",
      url: "/v1/auth/facebook",
      payload: { idToken: "dev-facebook:fb-oidc-7722", displayName: "MetaChallenger" },
    });
    expect(fb.statusCode).toBe(200);
    expect(fb.json().provider).toBe("facebook");
  });

  it("2. Computes zero-time-limit Offline Decaying Golden Coin Vault accurately (500 -> 400 -> 300 -> 200 -> 100 floor)", async () => {
    // Kitsune Hiro has +15s grace -> 195s is still Tier 1 (500c, 3 stars)
    const fast = computeOfflineVaultReward(160_000, 1, 0, undefined, "char_01_kitsune_hiro");
    expect(fast.coins).toBe(500);
    expect(fast.stars).toBe(3);

    // 4 min (240s) -> Tier 2 (400c, 2 stars)
    const min4 = computeOfflineVaultReward(240_000, 1, 0, undefined, "char_01_kitsune_hiro");
    expect(min4.coins).toBe(400);
    expect(min4.stars).toBe(2);

    // 5 min (305s) -> Tier 3 (300c)
    const min5 = computeOfflineVaultReward(305_000, 1, 0, undefined, "char_01_kitsune_hiro");
    expect(min5.coins).toBe(300);

    // 18 minutes -> never 0, permanent 100-coin floor!
    const relaxed = computeOfflineVaultReward(1_080_000, 1, 2, undefined, "char_01_kitsune_hiro");
    expect(relaxed.coins).toBe(100);
    expect(relaxed.stars).toBe(1);

    // Sync Stage 1 via REST and verify exact 500 coins credited!
    const guest = await srv.app.inject({
      method: "POST",
      url: "/v1/auth/guest",
      payload: { deviceId: "dev-v3-saga-vault-01", displayName: "VaultTester" },
    });
    const token = guest.json().accessToken;
    const syncRes = await srv.app.inject({
      method: "POST",
      url: "/v1/saga/sync",
      headers: { authorization: `Bearer ${token}` },
      payload: { runs: [{ levelNumber: 1, stars: 3, solveTimeMs: 120_000, mistakes: 0 }] },
    });
    expect(syncRes.statusCode).toBe(200);
    expect(syncRes.json().coinsAwarded).toBe(500);
  });

  it("3. Enforces Apple/Google UGC Safe Chat (profanity/PII scrub, Under-13 quick-only, report & admin mute)", async () => {
    const scrubbed = moderateChatMessage("hey email me at test@foo.com or shit link https://evil.io");
    expect(scrubbed.allowed).toBe(true);
    expect(scrubbed.sanitizedText).not.toContain("test@foo.com");
    expect(scrubbed.sanitizedText).not.toContain("evil.io");
    expect(scrubbed.sanitizedText).toContain("***");

    const blocked = moderateChatMessage("kys right now", true);
    expect(blocked.allowed).toBe(false);

    const p1 = (await srv.app.inject({ method: "POST", url: "/v1/auth/guest", payload: { deviceId: "dev-chat-p1" } })).json();
    const p2 = (await srv.app.inject({ method: "POST", url: "/v1/auth/guest", payload: { deviceId: "dev-chat-p2" } })).json();

    // Under-13 safe chat blocks free text!
    const u13Blocked = await srv.app.inject({
      method: "POST",
      url: "/v1/chat/messages",
      headers: { authorization: `Bearer ${p1.accessToken}` },
      payload: { channel: "global", kind: "text", text: "Hello world!", isUnder13SafeChat: true },
    });
    expect(u13Blocked.statusCode).toBe(403);

    // Normal player posts message -> p2 reports it
    const posted = await srv.app.inject({
      method: "POST",
      url: "/v1/chat/messages",
      headers: { authorization: `Bearer ${p1.accessToken}` },
      payload: { channel: "global", kind: "text", text: "Who wants to duel 5x5?" },
    });
    expect(posted.statusCode).toBe(201);
    const msgId = posted.json().message.id;

    // Room invite with non-existent code rejected (409)
    const fakeInvite = await srv.app.inject({
      method: "POST",
      url: "/v1/chat/messages",
      headers: { authorization: `Bearer ${p2.accessToken}` },
      payload: { channel: "global", kind: "room_invite", roomCode: "INK-ZZZZ" },
    });
    expect(fakeInvite.statusCode).toBe(409);

    const report = await srv.app.inject({
      method: "POST",
      url: "/v1/chat/report",
      headers: { authorization: `Bearer ${p2.accessToken}` },
      payload: { messageId: msgId, reason: "Spamming chat" },
    });
    expect(report.statusCode).toBe(201);
    const reportId = report.json().reportId;

    // Admin logs in, mutes p1, and verifies p1 gets 403 USER_MUTED
    const adminLogin = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/login",
      payload: { email: "founder@inkclash.app", adminKey: "test-founder-admin-key-2026" },
    });
    expect(adminLogin.statusCode).toBe(200);
    const adminToken = adminLogin.json().accessToken;

    const modRes = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/chat/moderate",
      headers: { authorization: `Bearer ${adminToken}` },
      payload: { reportId, action: "mute_1h", deleteMessage: true },
    });
    expect(modRes.statusCode).toBe(200);

    const afterMute = await srv.app.inject({
      method: "POST",
      url: "/v1/chat/messages",
      headers: { authorization: `Bearer ${p1.accessToken}` },
      payload: { channel: "global", kind: "quick", text: "Hello again" },
    });
    expect(afterMute.statusCode).toBe(403);
    expect(afterMute.json().code).toBe("USER_MUTED");
  });

  it("4. Protects Admin Panel RBAC (401 for players) & pushes AdMob Honeymoon live to /v1/liveops/bootstrap", async () => {
    const player = (await srv.app.inject({ method: "POST", url: "/v1/auth/guest", payload: { deviceId: "dev-rbac-nonadmin" } })).json();
    const denied = await srv.app.inject({
      method: "PUT",
      url: "/v1/admin/config",
      headers: { authorization: `Bearer ${player.accessToken}` },
      payload: { admob: { adFreeFirstNGames: 0 } },
    });
    expect(denied.statusCode).toBe(401);

    const adminLogin = await srv.app.inject({
      method: "POST",
      url: "/v1/admin/login",
      payload: { email: "founder@inkclash.app", adminKey: "test-founder-admin-key-2026" },
    });
    const adminToken = adminLogin.json().accessToken;

    // Founder sets New-User Ad Honeymoon to 5 games & Tier-1 Coins to 600 live!
    const upd = await srv.app.inject({
      method: "PUT",
      url: "/v1/admin/config",
      headers: { authorization: `Bearer ${adminToken}` },
      payload: {
        admob: { adFreeFirstNGames: 5, interstitialCooldownSec: 180 },
        offlineCoinVault: { tier1Coins: 600, floorCoins: 120 },
      },
    });
    expect(upd.statusCode).toBe(200);
    expect(upd.json().admob.adFreeFirstNGames).toBe(5);
    expect(upd.json().admob.bannerInGameplay).toBe(false);

    // Verify Unity client immediately receives updated policy via /v1/liveops/bootstrap!
    const boot = await srv.app.inject({ method: "GET", url: "/v1/liveops/bootstrap" });
    expect(boot.statusCode).toBe(200);
    expect(boot.json().admobPolicy.adFreeFirstNGames).toBe(5);
    expect(boot.json().offlineCoinVault.tier1Coins).toBe(600);
  });
});
