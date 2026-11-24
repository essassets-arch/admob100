import React from "react";
import { StyleSheet, Text, View } from "react-native";
import { InterstitialCooldownGuard, type AdConfig } from "@emperor/core-ads";
import type { ConsentResult } from "@emperor/core-consent";

export type RewardedOutcome = "rewarded" | "dismissed" | "offline_fallback";

export interface BannerPalette {
  border: string;
  background: string;
  mutedText: string;
  dotColor?: string;
}

export interface AppAdController {
  interstitialGuard: InterstitialCooldownGuard;
  bootstrapConsentAndAds(): Promise<ConsentResult>;
  getCachedConsent(): ConsentResult | null;
  openPrivacyPreferences(): Promise<ConsentResult>;
  tryShowPreloadedInterstitial(): Promise<boolean>;
  showRewardedAd(): Promise<RewardedOutcome>;
  SafeAdBanner: React.FC<{ palette: BannerPalette; offlineLabel?: string }>;
}

const WEB_CONSENT: ConsentResult = {
  canRequestAds: true,
  requestNonPersonalizedAdsOnly: true,
  attStatus: "not_applicable",
  umpPrivacyOptionsRequired: true
};

export function createAppAdController(config: AdConfig): AppAdController {
  const interstitialGuard = new InterstitialCooldownGuard(config.interstitialCooldownSec, 8);

  const SafeAdBanner: React.FC<{ palette: BannerPalette; offlineLabel?: string }> = ({
    palette,
    offlineLabel = "100% Offline Studio · Zero Cloud"
  }) => (
    <View
      style={[
        styles.bannerWrap,
        {
          borderTopColor: palette.border,
          backgroundColor: palette.background
        }
      ]}
    >
      <View style={styles.row}>
        <View style={[styles.dot, { backgroundColor: palette.dotColor ?? "#10B981" }]} />
        <Text numberOfLines={1} style={[styles.text, { color: palette.mutedText }]}>
          {offlineLabel}
        </Text>
      </View>
    </View>
  );

  return {
    interstitialGuard,
    bootstrapConsentAndAds: async () => WEB_CONSENT,
    getCachedConsent: () => WEB_CONSENT,
    openPrivacyPreferences: async () => WEB_CONSENT,
    tryShowPreloadedInterstitial: async () => false,
    showRewardedAd: async () => "offline_fallback",
    SafeAdBanner
  };
}

const styles = StyleSheet.create({
  bannerWrap: {
    width: "100%",
    minHeight: 34,
    borderTopWidth: 1,
    alignItems: "center",
    justifyContent: "center",
    paddingVertical: 5
  },
  row: {
    flexDirection: "row",
    alignItems: "center",
    gap: 7,
    paddingHorizontal: 14
  },
  dot: {
    width: 6,
    height: 6,
    borderRadius: 99
  },
  text: {
    fontSize: 10.5,
    fontWeight: "600",
    letterSpacing: 0.3
  }
});
