import { describe, expect, it } from "vitest";
import { buildPlatformCoreApp } from "../app.js";

describe("ESS Command OS v2 — Revenue/MRR, FCM Push Studio, Remote Config & Release Gates", () => {
  it("verifies recurring subscriptions idempotently, dispatches segmented FCM push, updates remote config, and logs release gates", async () => {
    const built = await buildPlatformCoreApp({ NODE_ENV: "test" });
    try {
      const loginRes = await built.app.inject({
        method: "POST",
        url: "/v1/admin/login",
        payload: {
          email: built.env.ADMIN_SUPER_EMAIL,
          password: built.env.ADMIN_SUPER_PASSWORD,
        },
      });
      expect(loginRes.statusCode).toBe(200);
      const token = loginRes.json().accessToken as string;
      const auth = { authorization: `Bearer ${token}` };

      // 1. Verify recurring subscription receipt + block duplicate replay
      const sub1 = await built.app.inject({
        method: "POST",
        url: "/v1/billing/verify-receipt",
        payload: {
          gameId: "carrom_clash_021",
          userId: "294aaa4b-1419-45b0-8a75-b46201696cb2",
          displayName: "Panjabi Parvindar",
          planId: "vip_monthly",
          platform: "google_play",
          purchaseToken: "gp_token_vip_0001_unique",
        },
      });
      expect(sub1.statusCode).toBe(201);
      expect(sub1.json().verified).toBe(true);

      const subDup = await built.app.inject({
        method: "POST",
        url: "/v1/billing/verify-receipt",
        payload: {
          gameId: "carrom_clash_021",
          userId: "294aaa4b-1419-45b0-8a75-b46201696cb2",
          displayName: "Panjabi Parvindar",
          planId: "vip_monthly",
          platform: "google_play",
          purchaseToken: "gp_token_vip_0001_unique",
        },
      });
      expect(subDup.statusCode).toBe(409);

      const revRes = await built.app.inject({
        method: "GET",
        url: "/v1/admin/revenue/overview?gameId=carrom_clash_021",
        headers: auth,
      });
      expect(revRes.statusCode).toBe(200);
      expect(revRes.json().mrrUsd).toBe(4.99);
      expect(revRes.json().activeSubscribers).toBe(1);

      // 2. Register FCM device token + create segmented push campaign
      const regRes = await built.app.inject({
        method: "POST",
        url: "/v1/push/register",
        payload: {
          gameId: "carrom_clash_021",
          userId: "294aaa4b-1419-45b0-8a75-b46201696cb2",
          platform: "android",
          countryCode: "IN",
          fcmToken: "fcm_token_sample_carrom_clash_device_123456",
        },
      });
      expect(regRes.statusCode).toBe(200);

      const pushRes = await built.app.inject({
        method: "POST",
        url: "/v1/admin/push/campaigns",
        headers: auth,
        payload: {
          gameId: "carrom_clash_021",
          title: "Coin Bucket Full!",
          body: "Collect 420 free coins and strike the Mumbai Gymkhana table now.",
          deepLink: "carromclash://bucket",
          segment: "ALL",
          countryCode: "IN",
        },
      });
      expect(pushRes.statusCode).toBe(201);
      expect(pushRes.json().campaign.audienceCount).toBe(1);

      // 3. Zero-Upload Remote Config update & public read
      const cfgPut = await built.app.inject({
        method: "PUT",
        url: "/v1/admin/remote-config/carrom_clash_021",
        headers: auth,
        payload: {
          maintenanceMode: false,
          minSupportedVersionCode: 4,
          bannerInGameplayEnabled: true,
          botFallbackDelayMs: 4500,
          eventCoinMultiplier: 2,
          announcementBanner: "Weekend 2X Mumbai Pot Live!",
        },
      });
      expect(cfgPut.statusCode).toBe(200);
      expect(cfgPut.json().config.eventCoinMultiplier).toBe(2);

      // 4. Release gate listing + Retention endpoint
      const gateRes = await built.app.inject({
        method: "GET",
        url: "/v1/admin/release-gates?gameId=carrom_clash_021",
        headers: auth,
      });
      expect(gateRes.statusCode).toBe(200);
      expect(gateRes.json().items[0].status).toBe("PASSED");

      const retRes = await built.app.inject({
        method: "GET",
        url: "/v1/admin/analytics/retention?gameId=carrom_clash_021",
        headers: auth,
      });
      expect(retRes.statusCode).toBe(200);
      expect(retRes.json().kpis.registeredPushDevices).toBe(1);
    } finally {
      await built.app.close();
    }
  });
});
