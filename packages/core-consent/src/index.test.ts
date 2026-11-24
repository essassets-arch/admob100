import { describe, expect, it } from "vitest";
import { initializeAdConsent, openPrivacyOptions } from "./index.js";

describe("@emperor/core-consent", () => {
  it("runs Google UMP strictly BEFORE Apple iOS ATT", async () => {
    const order: string[] = [];
    const res = await initializeAdConsent({
      platform: "ios",
      gatherUmpConsent: async () => {
        order.push("ump");
        return {
          canRequestAds: true,
          personalizedAllowed: true,
          privacyOptionsRequired: true
        };
      },
      requestIosAttPermission: async () => {
        order.push("att");
        return "granted";
      }
    });

    expect(order).toEqual(["ump", "att"]);
    expect(res.canRequestAds).toBe(true);
    expect(res.requestNonPersonalizedAdsOnly).toBe(false);
    expect(res.umpPrivacyOptionsRequired).toBe(true);
  });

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

  it("forces non-personalized ads on Android when UMP selectPersonalisedAds is false", async () => {
    const res = await initializeAdConsent({
      platform: "android",
      requestIosAttPermission: async () => "not_applicable",
      gatherUmpConsent: async () => ({
        canRequestAds: true,
        personalizedAllowed: false,
        privacyOptionsRequired: true
      })
    });
    expect(res.canRequestAds).toBe(true);
    expect(res.requestNonPersonalizedAdsOnly).toBe(true);
    expect(res.umpPrivacyOptionsRequired).toBe(true);
  });

  it("re-evaluates consent when user updates preferences via Privacy Options button", async () => {
    const updated = await openPrivacyOptions(
      {
        platform: "android",
        requestIosAttPermission: async () => "not_applicable",
        gatherUmpConsent: async () => ({
          canRequestAds: true,
          personalizedAllowed: true,
          privacyOptionsRequired: true
        }),
        showPrivacyOptionsForm: async () => ({
          canRequestAds: true,
          personalizedAllowed: false,
          privacyOptionsRequired: true
        })
      },
      "not_applicable"
    );

    expect(updated.canRequestAds).toBe(true);
    expect(updated.requestNonPersonalizedAdsOnly).toBe(true);
  });
});
