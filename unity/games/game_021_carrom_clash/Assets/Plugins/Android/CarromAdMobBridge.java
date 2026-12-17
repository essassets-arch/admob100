package com.emperorsmartsolutions.carromclash;

import android.app.Activity;

import com.emperorsmartsolutions.core.EssAdMobBridge;

/**
 * Compatibility forwarding shim that delegates every call to the universal
 * {@link EssAdMobBridge} so zero stale duplicate AdMob state or missing methods exist.
 */
public final class CarromAdMobBridge {
    private CarromAdMobBridge() {}

    public static void configureUnityAdsFallback(
            final String gameId,
            final String bannerPlacement,
            final String interstitialPlacement,
            final String rewardedPlacement,
            final boolean testMode
    ) {
        EssAdMobBridge.configureUnityAdsFallback(gameId, bannerPlacement, interstitialPlacement, rewardedPlacement, testMode);
    }

    public static void initialize(
            final Activity activity,
            final String callbackGameObject,
            final String bannerId,
            final String interstitialId,
            final String rewardedId
    ) {
        EssAdMobBridge.initialize(activity, callbackGameObject, bannerId, interstitialId, rewardedId);
    }

    public static void initializeWithAppOpen(
            final Activity activity,
            final String callbackGameObject,
            final String bannerId,
            final String interstitialId,
            final String rewardedId,
            final String appOpenId
    ) {
        EssAdMobBridge.initializeWithAppOpen(activity, callbackGameObject, bannerId, interstitialId, rewardedId, appOpenId);
    }

    public static void updateUnitIds(
            final String bannerId,
            final String interstitialId,
            final String rewardedId,
            final String appOpenId
    ) {
        EssAdMobBridge.updateUnitIds(bannerId, interstitialId, rewardedId, appOpenId);
    }

    public static void setBannerVisible(final boolean visible) {
        EssAdMobBridge.setBannerVisible(visible);
    }

    public static boolean isInterstitialReady() {
        return EssAdMobBridge.isInterstitialReady();
    }

    public static void warmUpInterstitial() {
        EssAdMobBridge.warmUpInterstitial();
    }

    public static void showInterstitial() {
        EssAdMobBridge.showInterstitial();
    }

    public static boolean isRewardedReady() {
        return EssAdMobBridge.isRewardedReady();
    }

    public static void warmUpRewarded() {
        EssAdMobBridge.warmUpRewarded();
    }

    public static void showRewarded() {
        EssAdMobBridge.showRewarded();
    }

    public static void showRewardedWithSsv(final String userId, final String customData) {
        EssAdMobBridge.showRewardedWithSsv(userId, customData);
    }

    public static boolean isAppOpenReady() {
        return EssAdMobBridge.isAppOpenReady();
    }

    public static void warmUpAppOpen() {
        EssAdMobBridge.warmUpAppOpen();
    }

    public static void showAppOpen() {
        EssAdMobBridge.showAppOpen();
    }

    public static boolean isPrivacyOptionsRequired() {
        return EssAdMobBridge.isPrivacyOptionsRequired();
    }

    public static void openPrivacyOptionsForm() {
        EssAdMobBridge.openPrivacyOptionsForm();
    }
}
