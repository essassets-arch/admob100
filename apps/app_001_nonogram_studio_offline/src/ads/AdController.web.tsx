import React from "react";
import { StyleSheet, Text, View } from "react-native";
import { BANNER_SAFETY_RULES, InterstitialCooldownGuard } from "@emperor/core-ads";
import type { ConsentResult } from "@emperor/core-consent";
import type { KyotoPalette } from "../theme";

export const interstitialGuard = new InterstitialCooldownGuard(150, 8);

export async function bootstrapConsentAndAds(): Promise<ConsentResult> {
  return {
    canRequestAds: true,
    requestNonPersonalizedAdsOnly: true,
    attStatus: "not_applicable",
    umpPrivacyOptionsRequired: false
  };
}

export async function tryShowPostWinInterstitial(): Promise<boolean> {
  return false;
}

export async function showRewardedHintAd(): Promise<"rewarded" | "dismissed" | "offline_fallback"> {
  return "offline_fallback";
}

export const SafeAdBanner: React.FC<{ palette: KyotoPalette }> = ({ palette }) => (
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
    <View style={styles.fallbackSlot}>
      <View style={[styles.adTag, { borderColor: palette.borderStrong }]}>
        <Text style={[styles.adTagText, { color: palette.inkMuted }]}>AD</Text>
      </View>
      <Text style={[styles.fallbackText, { color: palette.inkMuted }]}>
        AdMob Adaptive Banner Safe Zone (Test Mode on Native Android/iOS)
      </Text>
    </View>
  </View>
);

const styles = StyleSheet.create({
  bannerWrap: {
    width: "100%",
    minHeight: 54,
    borderTopWidth: 1,
    alignItems: "center",
    justifyContent: "center",
    paddingVertical: 4
  },
  fallbackSlot: {
    flexDirection: "row",
    alignItems: "center",
    gap: 8,
    paddingHorizontal: 14,
    paddingVertical: 8
  },
  adTag: {
    borderWidth: 1,
    borderRadius: 4,
    paddingHorizontal: 5,
    paddingVertical: 1
  },
  adTagText: {
    fontSize: 9,
    fontWeight: "700"
  },
  fallbackText: {
    fontSize: 11.5,
    fontWeight: "500"
  }
});
