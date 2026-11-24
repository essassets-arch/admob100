import React, { useEffect, useState } from "react";
import { Platform, StyleSheet, Text, View } from "react-native";
import {
  BANNER_SAFETY_RULES,
  InterstitialCooldownGuard,
  resolveSafeAdUnitId,
  type AdConfig
} from "@emperor/core-ads";
import {
  initializeAdConsent,
  openPrivacyOptions,
  type ConsentNativeBridge,
  type ConsentResult
} from "@emperor/core-consent";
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

/**
 * Shared Preloaded, Listener-Leak-Free AdMob Controller for all Expo apps.
 *
 * Fixes:
 * 1. Preloads Interstitial & Rewarded ads ahead of time — NEVER pops a delayed interstitial
 *    after timeout when the user is already back inside gameplay.
 * 2. Strict listener cleanup (`settled` flag + unsubscribe all listeners on close/error/timeout).
 * 3. Strict Google UMP -> getUserChoices().selectPersonalisedAds -> iOS ATT -> initialize().
 * 4. First-class GDPR/CCPA `openPrivacyPreferences()` hook for Settings screens.
 */
export function createAppAdController(config: AdConfig): AppAdController {
  const interstitialGuard = new InterstitialCooldownGuard(config.interstitialCooldownSec, 8);
  let cachedConsent: ConsentResult | null = null;
  let sdkInitialized = false;

  // Preloaded interstitial cache
  let preloadedInterstitial: ReturnType<typeof InterstitialAd.createForAdRequest> | null = null;
  let interstitialReady = false;
  let interstitialLoading = false;

  // Preloaded rewarded cache
  let preloadedRewarded: ReturnType<typeof RewardedAd.createForAdRequest> | null = null;
  let rewardedReady = false;
  let rewardedLoading = false;

  async function readUmpChoices() {
    let personalizedAllowed = false;
    try {
      const choices = await AdsConsent.getUserChoices();
      personalizedAllowed = Boolean(choices?.selectPersonalisedAds);
    } catch {
      personalizedAllowed = false;
    }
    return personalizedAllowed;
  }

  const consentBridge: ConsentNativeBridge = {
    platform: Platform.OS === "ios" ? "ios" : "android",
    gatherUmpConsent: async () => {
      const info = await AdsConsent.gatherConsent();
      const personalizedAllowed = info?.canRequestAds ? await readUmpChoices() : false;
      return {
        canRequestAds: Boolean(info?.canRequestAds),
        personalizedAllowed,
        privacyOptionsRequired: info?.privacyOptionsRequirementStatus === "REQUIRED"
      };
    },
    requestIosAttPermission: async () => {
      if (Platform.OS !== "ios") return "not_applicable";
      const { status } = await TrackingTransparency.requestTrackingPermissionsAsync();
      return status === "granted" ? "granted" : "denied";
    },
    showPrivacyOptionsForm: async () => {
      const info = await AdsConsent.showPrivacyOptionsForm();
      const personalizedAllowed = info?.canRequestAds ? await readUmpChoices() : false;
      return {
        canRequestAds: Boolean(info?.canRequestAds),
        personalizedAllowed,
        privacyOptionsRequired: info?.privacyOptionsRequirementStatus === "REQUIRED"
      };
    }
  };

  function preloadInterstitial() {
    if (!sdkInitialized || interstitialReady || interstitialLoading) return;
    try {
      interstitialLoading = true;
      const { unitId } = resolveSafeAdUnitId(config, "interstitialUnitId");
      const ad = InterstitialAd.createForAdRequest(unitId, {
        requestNonPersonalizedAdsOnly: cachedConsent?.requestNonPersonalizedAdsOnly ?? true
      });
      const unsubLoad = ad.addAdEventListener(AdEventType.LOADED, () => {
        interstitialReady = true;
        interstitialLoading = false;
        unsubLoad();
        unsubErr();
      });
      const unsubErr = ad.addAdEventListener(AdEventType.ERROR, () => {
        interstitialReady = false;
        interstitialLoading = false;
        preloadedInterstitial = null;
        unsubLoad();
        unsubErr();
      });
      preloadedInterstitial = ad;
      ad.load();
    } catch {
      interstitialLoading = false;
      interstitialReady = false;
      preloadedInterstitial = null;
    }
  }

  function preloadRewarded() {
    if (!sdkInitialized || rewardedReady || rewardedLoading) return;
    try {
      rewardedLoading = true;
      const { unitId } = resolveSafeAdUnitId(config, "rewardedUnitId");
      const ad = RewardedAd.createForAdRequest(unitId, {
        requestNonPersonalizedAdsOnly: cachedConsent?.requestNonPersonalizedAdsOnly ?? true
      });
      const unsubLoad = ad.addAdEventListener(RewardedAdEventType.LOADED, () => {
        rewardedReady = true;
        rewardedLoading = false;
        unsubLoad();
        unsubErr();
      });
      const unsubErr = ad.addAdEventListener(AdEventType.ERROR, () => {
        rewardedReady = false;
        rewardedLoading = false;
        preloadedRewarded = null;
        unsubLoad();
        unsubErr();
      });
      preloadedRewarded = ad;
      ad.load();
    } catch {
      rewardedLoading = false;
      rewardedReady = false;
      preloadedRewarded = null;
    }
  }

  async function bootstrapConsentAndAds(): Promise<ConsentResult> {
    if (cachedConsent) return cachedConsent;
    cachedConsent = await initializeAdConsent(consentBridge);
    if (cachedConsent.canRequestAds && !sdkInitialized) {
      try {
        await mobileAds().initialize();
        sdkInitialized = true;
        preloadInterstitial();
        preloadRewarded();
      } catch {
        // Safe offline startup
      }
    }
    return cachedConsent;
  }

  async function openPrivacyPreferences(): Promise<ConsentResult> {
    const current = cachedConsent ?? (await bootstrapConsentAndAds());
    try {
      cachedConsent = await openPrivacyOptions(consentBridge, current.attStatus);
      // Drop preloaded ads so future requests honor updated personalized/NPA flag
      preloadedInterstitial = null;
      interstitialReady = false;
      preloadedRewarded = null;
      rewardedReady = false;
      if (cachedConsent.canRequestAds) {
        preloadInterstitial();
        preloadRewarded();
      }
      return cachedConsent;
    } catch {
      return current;
    }
  }

  async function tryShowPreloadedInterstitial(): Promise<boolean> {
    if (!interstitialGuard.canShow()) return false;
    if (!interstitialReady || !preloadedInterstitial) {
      // Kick off background preload for next natural break; NEVER pop mid-gameplay!
      preloadInterstitial();
      return false;
    }

    const ad = preloadedInterstitial;
    preloadedInterstitial = null;
    interstitialReady = false;

    return new Promise<boolean>((resolve) => {
      let settled = false;
      let uClosed: (() => void) | null = null;
      let uErr: (() => void) | null = null;

      const finish = (shown: boolean) => {
        if (settled) return;
        settled = true;
        uClosed?.();
        uErr?.();
        preloadInterstitial();
        resolve(shown);
      };

      try {
        uClosed = ad.addAdEventListener(AdEventType.CLOSED, () => finish(true));
        uErr = ad.addAdEventListener(AdEventType.ERROR, () => finish(false));
        interstitialGuard.markShown();
        ad.show();
      } catch {
        finish(false);
      }
    });
  }

  async function showRewardedAd(): Promise<RewardedOutcome> {
    if (!sdkInitialized) {
      await bootstrapConsentAndAds();
    }

    const showLoadedInstance = (ad: ReturnType<typeof RewardedAd.createForAdRequest>) =>
      new Promise<RewardedOutcome>((resolve) => {
        let earned = false;
        let settled = false;
        let uEarned: (() => void) | null = null;
        let uClosed: (() => void) | null = null;
        let uErr: (() => void) | null = null;

        const finish = (outcome: RewardedOutcome) => {
          if (settled) return;
          settled = true;
          uEarned?.();
          uClosed?.();
          uErr?.();
          preloadRewarded();
          resolve(outcome);
        };

        try {
          uEarned = ad.addAdEventListener(RewardedAdEventType.EARNED_REWARD, () => {
            earned = true;
          });
          uClosed = ad.addAdEventListener(AdEventType.CLOSED, () => {
            finish(earned ? "rewarded" : "dismissed");
          });
          uErr = ad.addAdEventListener(AdEventType.ERROR, () => finish("offline_fallback"));
          ad.show();
        } catch {
          finish("offline_fallback");
        }
      });

    if (rewardedReady && preloadedRewarded) {
      const ad = preloadedRewarded;
      preloadedRewarded = null;
      rewardedReady = false;
      return showLoadedInstance(ad);
    }

    // On-demand load with strict timeout & guaranteed listener cleanup (zero delayed popups)
    const { unitId } = resolveSafeAdUnitId(config, "rewardedUnitId");
    return new Promise<RewardedOutcome>((resolve) => {
      let earned = false;
      let settled = false;
      let uLoad: (() => void) | null = null;
      let uEarned: (() => void) | null = null;
      let uClosed: (() => void) | null = null;
      let uErr: (() => void) | null = null;
      let timer: ReturnType<typeof setTimeout> | null = null;

      const finish = (outcome: RewardedOutcome) => {
        if (settled) return;
        settled = true;
        if (timer) clearTimeout(timer);
        uLoad?.();
        uEarned?.();
        uClosed?.();
        uErr?.();
        preloadRewarded();
        resolve(outcome);
      };

      try {
        const ad = RewardedAd.createForAdRequest(unitId, {
          requestNonPersonalizedAdsOnly: cachedConsent?.requestNonPersonalizedAdsOnly ?? true
        });
        uLoad = ad.addAdEventListener(RewardedAdEventType.LOADED, () => {
          if (settled) return;
          if (timer) clearTimeout(timer);
          ad.show();
        });
        uEarned = ad.addAdEventListener(RewardedAdEventType.EARNED_REWARD, () => {
          earned = true;
        });
        uClosed = ad.addAdEventListener(AdEventType.CLOSED, () => {
          finish(earned ? "rewarded" : "dismissed");
        });
        uErr = ad.addAdEventListener(AdEventType.ERROR, () => finish("offline_fallback"));
        timer = setTimeout(() => finish("offline_fallback"), 4500);
        ad.load();
      } catch {
        finish("offline_fallback");
      }
    });
  }

  const SafeAdBanner: React.FC<{ palette: BannerPalette; offlineLabel?: string }> = ({
    palette,
    offlineLabel = "100% Offline Studio · Zero Cloud"
  }) => {
    const [ready, setReady] = useState(false);
    const [failed, setFailed] = useState(false);
    const { unitId } = resolveSafeAdUnitId(config, "bannerUnitId");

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
            backgroundColor: palette.background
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
            <Text numberOfLines={1} style={[styles.offlineText, { color: palette.mutedText }]}>
              {offlineLabel}
            </Text>
          </View>
        )}
      </View>
    );
  };

  return {
    interstitialGuard,
    bootstrapConsentAndAds,
    getCachedConsent: () => cachedConsent,
    openPrivacyPreferences,
    tryShowPreloadedInterstitial,
    showRewardedAd,
    SafeAdBanner
  };
}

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
    paddingVertical: 10,
    paddingHorizontal: 14
  },
  offlineText: {
    fontSize: 11,
    fontWeight: "600"
  }
});
