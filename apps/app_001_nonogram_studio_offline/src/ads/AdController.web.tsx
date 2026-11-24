import React from "react";
import type { AdConfig } from "@emperor/core-ads";
import { createAppAdController } from "@emperor/core-ads-rn";
import type { KyotoPalette } from "../theme";

const AD_CONFIG: AdConfig = {
  env: "development",
  isDevRuntime: true,
  platform: "android",
  interstitialCooldownSec: 150,
  appOpenCooldownSec: 300,
  android: {
    bannerUnitId: "ca-app-pub-PLACEHOLDER/ANDROID_BANNER",
    interstitialUnitId: "ca-app-pub-PLACEHOLDER/ANDROID_INTERSTITIAL",
    rewardedUnitId: "ca-app-pub-PLACEHOLDER/ANDROID_REWARDED",
    appOpenUnitId: "ca-app-pub-PLACEHOLDER/ANDROID_APP_OPEN"
  },
  ios: {
    bannerUnitId: "ca-app-pub-PLACEHOLDER/IOS_BANNER",
    interstitialUnitId: "ca-app-pub-PLACEHOLDER/IOS_INTERSTITIAL",
    rewardedUnitId: "ca-app-pub-PLACEHOLDER/IOS_REWARDED",
    appOpenUnitId: "ca-app-pub-PLACEHOLDER/IOS_APP_OPEN"
  }
};

export const adController = createAppAdController(AD_CONFIG);
export const interstitialGuard = adController.interstitialGuard;
export const bootstrapConsentAndAds = adController.bootstrapConsentAndAds;
export const openPrivacyPreferences = adController.openPrivacyPreferences;
export const tryShowPostWinInterstitial = adController.tryShowPreloadedInterstitial;
export const showRewardedHintAd = adController.showRewardedAd;

export const SafeAdBanner: React.FC<{ palette: KyotoPalette }> = ({ palette }) => (
  <adController.SafeAdBanner
    palette={{
      border: palette.border,
      background: palette.adBg,
      mutedText: palette.inkMuted,
      dotColor: palette.success
    }}
    offlineLabel="100% Offline Studio · Zero-Guess Logic Engine"
  />
);
