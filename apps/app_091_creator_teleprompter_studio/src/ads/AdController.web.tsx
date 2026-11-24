import React from "react";
import { StyleSheet, Text, View } from "react-native";
import { BANNER_SAFETY_RULES, InterstitialCooldownGuard } from "@emperor/core-ads";
import type { ConsentResult } from "@emperor/core-consent";
import { STUDIO_FONTS, type MonitorPalette } from "../theme";

export const interstitialGuard = new InterstitialCooldownGuard(180, 6);

export async function bootstrapConsentAndAds(): Promise<ConsentResult> {
  return {
    canRequestAds: true,
    requestNonPersonalizedAdsOnly: true,
    attStatus: "not_applicable",
    umpPrivacyOptionsRequired: false
  };
}

export async function tryShowPostTakeInterstitial(): Promise<boolean> {
  return false;
}

export async function showRewardedCameraUnlockAd(): Promise<"rewarded" | "dismissed" | "offline_fallback"> {
  return "offline_fallback";
}

export const SafeAdBanner: React.FC<{ palette: MonitorPalette }> = ({ palette }) => (
  <View
    style={[
      styles.bannerWrap,
      {
        marginTop: BANNER_SAFETY_RULES.minVerticalMarginPx - 12,
        backgroundColor: palette.adBg
      }
    ]}
  >
    <Text numberOfLines={1} style={[styles.text, { color: palette.inkMuted }]}>
      Offline Studio · Zero Watermark · Zero Ads While Filming
    </Text>
  </View>
);

const styles = StyleSheet.create({
  bannerWrap: {
    width: "100%",
    paddingVertical: 6,
    alignItems: "center",
    justifyContent: "center"
  },
  text: {
    fontFamily: STUDIO_FONTS.sansMedium,
    fontSize: 11,
    opacity: 0.75
  }
});
