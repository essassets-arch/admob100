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
        marginTop: BANNER_SAFETY_RULES.minVerticalMarginPx,
        borderTopColor: palette.border,
        backgroundColor: palette.adBg
      }
    ]}
  >
    <View style={styles.slot}>
      <View style={[styles.dot, { backgroundColor: palette.success }]} />
      <Text numberOfLines={1} style={[styles.text, { color: palette.inkMuted }]}>
        100% Offline Cinema Engine · Zero Ads During Playback
      </Text>
    </View>
  </View>
);

const styles = StyleSheet.create({
  bannerWrap: {
    width: "100%",
    minHeight: 40,
    borderTopWidth: 1,
    alignItems: "center",
    justifyContent: "center",
    paddingVertical: 6
  },
  slot: { flexDirection: "row", alignItems: "center", gap: 8, paddingHorizontal: 14 },
  dot: { width: 7, height: 7, borderRadius: 99 },
  text: { fontFamily: STUDIO_FONTS.mono, fontSize: 10.5, letterSpacing: 0.4 }
});
