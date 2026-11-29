import { describe, it, expect } from "vitest";
import { buildPlatformCoreApp } from "../app.js";

describe("ESS Platform Core — Downloads, Traffic Over Time & Interaction Analytics", () => {
  it("ingests batched telemetry, deduplicates installs per device, and aggregates timeseries + paginated interactions", async () => {
    const core = await buildPlatformCoreApp({
      NODE_ENV: "test",
      ALLOW_DEV_OAUTH_TOKENS: "true",
    });
    try {
      const login = await core.app.inject({
        method: "POST",
        url: "/v1/admin/login",
        payload: { email: core.env.ADMIN_SUPER_EMAIL, password: core.env.ADMIN_SUPER_PASSWORD },
      });
      expect(login.statusCode).toBe(200);
      const { accessToken } = login.json();

      // Ingest 2 duplicate APP_INSTALL events for same device + rich interactions
      const ingest = await core.app.inject({
        method: "POST",
        url: "/v1/telemetry/events",
        payload: {
          events: [
            { gameId: "carrom_clash_021", eventType: "APP_INSTALL", deviceKey: "dev-same-01", platform: "android", countryCode: "IN" },
            { gameId: "carrom_clash_021", eventType: "APP_INSTALL", deviceKey: "dev-same-01", platform: "android", countryCode: "IN" },
            { gameId: "carrom_clash_021", eventType: "SESSION_START", deviceKey: "dev-same-01", platform: "android", countryCode: "IN" },
            { gameId: "carrom_clash_021", eventType: "SOCIAL_LOGIN", deviceKey: "dev-same-01", platform: "android", metadata: { provider: "snapchat" } },
            { gameId: "carrom_clash_021", eventType: "MATCH_START", deviceKey: "dev-same-01", platform: "android", metadata: { botSeats: 1 } },
            { gameId: "carrom_clash_021", eventType: "POWDER_USED", deviceKey: "dev-same-01", platform: "android" },
            { gameId: "carrom_clash_021", eventType: "POWER_SHOT_USED", deviceKey: "dev-same-01", platform: "android" },
            { gameId: "carrom_clash_021", eventType: "AUDIO_MEME_PLAY", deviceKey: "dev-same-01", platform: "android", metadata: { clipId: "meme_rani_to_pappa_ni" } },
            { gameId: "carrom_clash_021", eventType: "AD_IMPRESSION", deviceKey: "dev-same-01", platform: "android", metadata: { format: "banner" } },
            { gameId: "carrom_clash_021", eventType: "AD_REWARDED_COMPLETE", deviceKey: "dev-same-01", platform: "android", metadata: { placement: "extra_spin" } },
          ],
        },
      });
      expect(ingest.statusCode).toBe(200);

      // Unauthenticated admin analytics call must be 401
      const unauth = await core.app.inject({ method: "GET", url: "/v1/admin/analytics/timeseries?gameId=carrom_clash_021&range=24h" });
      expect(unauth.statusCode).toBe(401);

      const ts = await core.app.inject({
        method: "GET",
        url: "/v1/admin/analytics/timeseries?gameId=carrom_clash_021&range=24h",
        headers: { authorization: `Bearer ${accessToken}` },
      });
      expect(ts.statusCode).toBe(200);
      const body = ts.json();
      expect(body.summary.totalDownloads).toBe(1); // Deduplicated!
      expect(body.summary.activeSessions).toBe(1);
      expect(body.summary.botFallbackMatches).toBe(1);
      expect(body.summary.powderUses).toBe(1);
      expect(body.summary.powerShotUses).toBe(1);
      expect(body.summary.adImpressions).toBe(2);
      expect(body.summary.rewardedCompletions).toBe(1);
      expect(body.socialProviders.snapchat).toBe(1);
      expect(body.topAudioMemes[0]).toEqual({ clipId: "meme_rani_to_pappa_ni", count: 1 });

      const inter = await core.app.inject({
        method: "GET",
        url: "/v1/admin/analytics/interactions?gameId=carrom_clash_021&page=1&limit=5",
        headers: { authorization: `Bearer ${accessToken}` },
      });
      expect(inter.statusCode).toBe(200);
      expect(inter.json().items.length).toBe(5);
      expect(inter.json().total).toBe(9); // 10 sent minus 1 duplicate install

      const adsTxt = await core.app.inject({ method: "GET", url: "/app-ads.txt" });
      expect(adsTxt.statusCode).toBe(200);
      expect(adsTxt.body).toContain("pub-9661048212416719");
    } finally {
      await core.app.close();
    }
  });
});
