import { describe, expect, it } from "vitest";
import {
  GOOGLE_TEST_UNITS,
  InterstitialCooldownGuard,
  resolveSafeAdUnitId,
  runRewardedUnlock,
  type AdConfig
} from "./index.js";

const prodConfig: AdConfig = {
  env: "production",
  isDevRuntime: false,
  platform: "android",
  interstitialCooldownSec: 150,
  appOpenCooldownSec: 300,
  android: {
    bannerUnitId: "ca-app-pub-1234567890123456/1111111111",
    interstitialUnitId: "ca-app-pub-1234567890123456/2222222222",
    rewardedUnitId: "ca-app-pub-1234567890123456/3333333333",
    appOpenUnitId: "ca-app-pub-1234567890123456/4444444444"
  },
  ios: {
    bannerUnitId: "ca-app-pub-PLACEHOLDER/IOS_BANNER",
    interstitialUnitId: "ca-app-pub-PLACEHOLDER/IOS_INTERSTITIAL",
    rewardedUnitId: "ca-app-pub-PLACEHOLDER/IOS_REWARDED",
    appOpenUnitId: "ca-app-pub-PLACEHOLDER/IOS_APP_OPEN"
  }
};

describe("@emperor/core-ads", () => {
  it("always enforces Google test units in dev runtime even if prod IDs exist", () => {
    const res = resolveSafeAdUnitId({ ...prodConfig, isDevRuntime: true }, "bannerUnitId");
    expect(res.isTestMode).toBe(true);
    expect(res.unitId).toBe(GOOGLE_TEST_UNITS.android.bannerUnitId);
  });

  it("falls back to test unit when placeholder ID is left in production", () => {
    const res = resolveSafeAdUnitId({ ...prodConfig, platform: "ios" }, "bannerUnitId");
    expect(res.isTestMode).toBe(true);
    expect(res.unitId).toBe(GOOGLE_TEST_UNITS.ios.bannerUnitId);
  });

  it("returns real production unit ID only in clean production builds", () => {
    const res = resolveSafeAdUnitId(prodConfig, "rewardedUnitId");
    expect(res.isTestMode).toBe(false);
    expect(res.unitId).toBe("ca-app-pub-1234567890123456/3333333333");
  });

  it("enforces minimum 90s interstitial cooldown floor", () => {
    const guard = new InterstitialCooldownGuard(30, 5); // 30s clamped to 90s
    expect(guard.canShow(1000)).toBe(true);
    guard.markShown(1000);
    expect(guard.canShow(50_000)).toBe(false);
    expect(guard.canShow(91_000)).toBe(true);
  });

  it("grants reward only when user finishes rewarded ad", async () => {
    let unlocked = false;
    const out = await runRewardedUnlock(
      {
        isLoaded: () => true,
        load: async () => {},
        show: async () => ({ rewarded: true, amount: 1 })
      },
      () => {
        unlocked = true;
      }
    );
    expect(out.status).toBe("rewarded");
    expect(unlocked).toBe(true);
  });
});
