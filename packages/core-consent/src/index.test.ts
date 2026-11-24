import { describe, expect, it } from "vitest";
import { initializeAdConsent } from "./index.js";

describe("@emperor/core-consent", () => {
  it("forces non-personalized ads on iOS if ATT is denied", async () => {
    const res = await initializeAdConsent({
      platform: "ios",
      requestIosAttPermission: async () => "denied",
      gatherUmpConsent: async () => ({
        canRequestAds: true,
        personalizedAllowed: true,
        privacyOptionsRequired: false
      })
    });
    expect(res.canRequestAds).toBe(true);
    expect(res.requestNonPersonalizedAdsOnly).toBe(true);
    expect(res.attStatus).toBe("denied");
  });

  it("allows personalized ads on Android when UMP grants consent", async () => {
    const res = await initializeAdConsent({
      platform: "android",
      requestIosAttPermission: async () => "not_applicable",
      gatherUmpConsent: async () => ({
        canRequestAds: true,
        personalizedAllowed: true,
        privacyOptionsRequired: true
      })
    });
    expect(res.canRequestAds).toBe(true);
    expect(res.requestNonPersonalizedAdsOnly).toBe(false);
    expect(res.umpPrivacyOptionsRequired).toBe(true);
  });
});
