import React, { useEffect, useState } from "react";
import { Platform, StyleSheet, Text, View } from "react-native";
import {
  BANNER_SAFETY_RULES,
  InterstitialCooldownGuard,
  resolveSafeAdUnitId,
  type AdConfig
} from "@emperor/core-ads";
import { initializeAdConsent, type ConsentResult } from "@emperor/core-consent";
import mobileAds, {
  AdEventType,
  AdsConsent,
  BannerAd,
  BannerAdSize,
  InterstitialAd,
  RewardedAd,
  RewardedAdEventType
} from "react-native-google-mobile-ads";
import * as TrackingTransparency from "expo-tracking-transparency";
import type { KyotoPalette } from "../theme";

const AD_CONFIG: AdConfig = {
  env: process.env.APP_ENV === "production" ? "production" : "development",
  isDevRuntime: typeof __DEV__ !== "undefined" ? __DEV__ : true,
  platform: Platform.OS === "ios" ? "ios" : "android",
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

export const interstitialGuard = new InterstitialCooldownGuard(150, 8);
let cachedConsent: ConsentResult | null = null;

export async function bootstrapConsentAndAds(): Promise<ConsentResult> {
  if (cachedConsent) return cachedConsent;
  cachedConsent = await initializeAdConsent({
    platform: Platform.OS === "ios" ? "ios" : "android",
    requestIosAttPermission: async () => {
      if (Platform.OS !== "ios") return "not_applicable";
      const { status } = await TrackingTransparency.requestTrackingPermissionsAsync();
      return status === "granted" ? "granted" : "denied";
    },
    gatherUmpConsent: async () => {
      const info = await AdsConsent.gatherConsent();
      return {
        canRequestAds: Boolean(info?.canRequestAds),
        personalizedAllowed: Boolean(info?.canRequestAds),
        privacyOptionsRequired: info?.privacyOptionsRequirementStatus === "REQUIRED"
      };
    }
  });

  if (cachedConsent.canRequestAds) {
    try {
      await mobileAds().initialize();
    } catch {
      // Safe offline startup
    }
  }
  return cachedConsent;
}

export async function tryShowPostWinInterstitial(): Promise<boolean> {
  if (!interstitialGuard.canShow()) return false;
  const { unitId } = resolveSafeAdUnitId(AD_CONFIG, "interstitialUnitId");
  return new Promise<boolean>((resolve) => {
    try {
      const ad = InterstitialAd.createForAdRequest(unitId, {
        requestNonPersonalizedAdsOnly: cachedConsent?.requestNonPersonalizedAdsOnly ?? true
      });
      const unsubLoaded = ad.addAdEventListener(AdEventType.LOADED, () => {
        interstitialGuard.markShown();
        ad.show();
        unsubLoaded();
        resolve(true);
      });
      const unsubErr = ad.addAdEventListener(AdEventType.ERROR, () => {
        unsubErr();
        resolve(false);
      });
      ad.load();
      setTimeout(() => resolve(false), 3500);
    } catch {
      resolve(false);
    }
  });
}

export async function showRewardedHintAd(): Promise<"rewarded" | "dismissed" | "offline_fallback"> {
  const { unitId } = resolveSafeAdUnitId(AD_CONFIG, "rewardedUnitId");
  return new Promise((resolve) => {
    let earned = false;
    try {
      const ad = RewardedAd.createForAdRequest(unitId, {
        requestNonPersonalizedAdsOnly: cachedConsent?.requestNonPersonalizedAdsOnly ?? true
      });
      const u1 = ad.addAdEventListener(RewardedAdEventType.LOADED, () => {
        ad.show();
      });
      const u2 = ad.addAdEventListener(RewardedAdEventType.EARNED_REWARD, () => {
        earned = true;
      });
      const u3 = ad.addAdEventListener(AdEventType.CLOSED, () => {
        u1();
        u2();
        u3();
        resolve(earned ? "rewarded" : "dismissed");
      });
      const u4 = ad.addAdEventListener(AdEventType.ERROR, () => {
        u1();
        u2();
        u3();
        u4();
        resolve("offline_fallback");
      });
      ad.load();
      setTimeout(() => resolve("offline_fallback"), 5000);
    } catch {
      resolve("offline_fallback");
    }
  });
}

export const SafeAdBanner: React.FC<{ palette: KyotoPalette }> = ({ palette }) => {
  const [ready, setReady] = useState(false);
  const [failed, setFailed] = useState(false);
  const { unitId } = resolveSafeAdUnitId(AD_CONFIG, "bannerUnitId");

  useEffect(() => {
    let mounted = true;
    bootstrapConsentAndAds().then((c) => {
      if (mounted && c.canRequestAds) setReady(true);
    });
    return () => {
      mounted = false;
    };
  }, []);

  return (
    <View
      style={[
        styles.bannerWrap,
        {
          marginTop: BANNER_SAFETY_RULES.minVerticalMarginPx,
          borderTopColor: palette.border,
          backgroundColor: palette.adBg
        }
      ]}
    >
      {ready && !failed ? (
        <BannerAd
          unitId={unitId}
          size={BannerAdSize.ANCHORED_ADAPTIVE_BANNER}
          requestOptions={{
            requestNonPersonalizedAdsOnly: cachedConsent?.requestNonPersonalizedAdsOnly ?? true
          }}
          onAdFailedToLoad={() => setFailed(true)}
        />
      ) : (
        <View style={styles.offlineStrip}>
          <Text style={[styles.offlineText, { color: palette.inkMuted }]}>
            100% Offline Studio · Zero-Guess Engine
          </Text>
        </View>
      )}
    </View>
  );
};

const styles = StyleSheet.create({
  bannerWrap: {
    width: "100%",
    minHeight: 54,
    borderTopWidth: 1,
    alignItems: "center",
    justifyContent: "center",
    paddingVertical: 4
  },
  offlineStrip: {
    paddingVertical: 10
  },
  offlineText: {
    fontSize: 11,
    fontWeight: "600"
  }
});
