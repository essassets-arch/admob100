package com.emperorsmartsolutions.core;

import android.app.Activity;
import android.graphics.Color;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.util.DisplayMetrics;
import android.util.Log;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowInsets;
import android.widget.FrameLayout;

import androidx.annotation.NonNull;

import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdListener;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.AdSize;
import com.google.android.gms.ads.AdView;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.appopen.AppOpenAd;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;
import com.google.android.gms.ads.rewarded.ServerSideVerificationOptions;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;
import com.unity3d.player.UnityPlayer;

import java.util.concurrent.atomic.AtomicBoolean;

/**
 * Universal Policy-Safe Google Mobile Ads + UMP Consent + SSV + App Open Bridge for ALL ESS Unity 6 Games.
 * Shipped inside com.emperorsmartsolutions.core so independent game repos never duplicate native Java code.
 */
public final class EssAdMobBridge {
    private static final String TAG = "EssAdMobBridge";
    private static final AtomicBoolean INITIALIZED = new AtomicBoolean(false);
    private static final Handler MAIN_HANDLER = new Handler(Looper.getMainLooper());
    private static final long[] RETRY_BACKOFF_MS = new long[] { 15000L, 45000L };

    private static Activity sActivity;
    private static String sBannerUnitId = "";
    private static String sInterstitialUnitId = "";
    private static String sRewardedUnitId = "";
    private static String sAppOpenUnitId = "";
    private static String sCallbackTarget = "EssAdMobManager";

    private static FrameLayout sBannerContainer;
    private static AdView sBannerView;
    private static volatile boolean sBannerShouldBeVisible = false;
    private static volatile boolean sBannerLoaded = false;
    private static volatile int sBannerHeightPx = 0;

    private static volatile InterstitialAd sInterstitial;
    private static volatile RewardedAd sRewarded;
    private static volatile AppOpenAd sAppOpen;
    private static long sAppOpenLoadedAtMs = 0L;
    private static int sInterstitialRetryAttempt = 0;
    private static int sRewardedRetryAttempt = 0;
    private static int sBannerRetryAttempt = 0;
    private static int sAppOpenRetryAttempt = 0;
    private static ConsentInformation sConsentInfo;

    private EssAdMobBridge() {}

    public static void initialize(
            final Activity activity,
            final String callbackGameObject,
            final String bannerId,
            final String interstitialId,
            final String rewardedId
    ) {
        initializeWithAppOpen(activity, callbackGameObject, bannerId, interstitialId, rewardedId, "");
    }

    public static void initializeWithAppOpen(
            final Activity activity,
            final String callbackGameObject,
            final String bannerId,
            final String interstitialId,
            final String rewardedId,
            final String appOpenId
    ) {
        if (activity == null) return;
        sActivity = activity;
        sCallbackTarget = (callbackGameObject != null && !callbackGameObject.isEmpty()) ? callbackGameObject : "EssAdMobManager";
        sBannerUnitId = bannerId != null ? bannerId : "";
        sInterstitialUnitId = interstitialId != null ? interstitialId : "";
        sRewardedUnitId = rewardedId != null ? rewardedId : "";
        sAppOpenUnitId = appOpenId != null ? appOpenId : "";

        activity.runOnUiThread(() -> {
            try {
                ConsentRequestParameters params = new ConsentRequestParameters.Builder()
                        .setTagForUnderAgeOfConsent(false)
                        .build();
                sConsentInfo = UserMessagingPlatform.getConsentInformation(activity);
                sConsentInfo.requestConsentInfoUpdate(
                        activity,
                        params,
                        () -> UserMessagingPlatform.loadAndShowConsentFormIfRequired(
                                activity,
                                formError -> startMobileAdsIfAllowed(activity)
                        ),
                        requestError -> {
                            Log.w(TAG, "UMP consent update warning: " + requestError.getMessage());
                            startMobileAdsIfAllowed(activity);
                        }
                );
            } catch (Throwable t) {
                Log.w(TAG, "UMP init fallback: " + t.getMessage());
                startMobileAdsIfAllowed(activity);
            }
        });
    }

    private static boolean isActivityAlive(final Activity activity) {
        return activity != null && !activity.isFinishing() && !activity.isDestroyed();
    }

    private static void emitImpressionToUnity(final String format) {
        try {
            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeAdImpression", format);
        } catch (Throwable ignored) {}
    }

    private static void startMobileAdsIfAllowed(final Activity activity) {
        if (!isActivityAlive(activity)) return;
        if (INITIALIZED.compareAndSet(false, true)) {
            try {
                MobileAds.initialize(activity, status -> {
                    if (!isActivityAlive(activity)) return;
                    activity.runOnUiThread(() -> {
                        if (!isActivityAlive(activity)) return;
                        preloadBanner(activity);
                        preloadInterstitial(activity);
                        preloadRewarded(activity);
                        preloadAppOpen(activity);
                        try {
                            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeAdsReady", "1");
                        } catch (Throwable ignored) {}
                    });
                });
            } catch (Throwable t) {
                INITIALIZED.set(false);
                Log.w(TAG, "MobileAds.initialize warning: " + t.getMessage());
            }
        } else {
            activity.runOnUiThread(() -> {
                if (!isActivityAlive(activity)) return;
                preloadBanner(activity);
                preloadInterstitial(activity);
                preloadRewarded(activity);
                preloadAppOpen(activity);
            });
        }
    }

    private static void notifyBannerHeightToUnity() {
        try {
            int measured = sBannerHeightPx;
            if (sBannerView != null && sBannerView.getHeight() > 0) {
                measured = Math.max(measured, sBannerView.getHeight());
            }
            int reported = (sBannerShouldBeVisible && sBannerLoaded && measured > 0) ? measured : 0;
            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeBannerHeightPx", String.valueOf(reported));
        } catch (Throwable ignored) {}
    }

    private static void preloadBanner(final Activity activity) {
        if (!isActivityAlive(activity) || sBannerUnitId.isEmpty() || sBannerView != null) return;
        try {
            DisplayMetrics dm = activity.getResources().getDisplayMetrics();
            int adWidthDp = Math.max(320, (int) (dm.widthPixels / dm.density));
            AdSize adaptiveSize = AdSize.getCurrentOrientationAnchoredAdaptiveBannerAdSize(activity, adWidthDp);
            sBannerHeightPx = Math.max(adaptiveSize.getHeightInPixels(activity), (int) Math.ceil(54f * dm.density));

            sBannerView = new AdView(activity);
            sBannerView.setAdUnitId(sBannerUnitId);
            sBannerView.setAdSize(adaptiveSize);
            sBannerView.setAdListener(new AdListener() {
                @Override
                public void onAdLoaded() {
                    sBannerLoaded = true;
                    sBannerRetryAttempt = 0;
                    if (sBannerContainer != null) {
                        sBannerContainer.post(() -> {
                            if (sBannerView != null && sBannerView.getHeight() > 0) {
                                sBannerHeightPx = Math.max(sBannerHeightPx, sBannerView.getHeight());
                            }
                            notifyBannerHeightToUnity();
                        });
                    } else {
                        notifyBannerHeightToUnity();
                    }
                }

                @Override
                public void onAdImpression() {
                    emitImpressionToUnity("banner");
                }

                @Override
                public void onAdFailedToLoad(@NonNull LoadAdError error) {
                    sBannerLoaded = false;
                    Log.w(TAG, "Banner load failed: " + error.getMessage());
                    notifyBannerHeightToUnity();
                    if (sBannerRetryAttempt < RETRY_BACKOFF_MS.length && sBannerShouldBeVisible && isActivityAlive(sActivity)) {
                        long delay = RETRY_BACKOFF_MS[sBannerRetryAttempt++];
                        MAIN_HANDLER.postDelayed(() -> {
                            if (isActivityAlive(sActivity) && sBannerView != null && sBannerShouldBeVisible && !sBannerLoaded) {
                                try {
                                    sBannerView.loadAd(new AdRequest.Builder().build());
                                } catch (Throwable ignored) {}
                            }
                        }, delay);
                    }
                }
            });

            sBannerContainer = new FrameLayout(activity);
            sBannerContainer.setBackgroundColor(Color.parseColor("#081432"));
            sBannerContainer.setOnApplyWindowInsetsListener((v, insets) -> {
                int bottomInset;
                if (Build.VERSION.SDK_INT >= 30) {
                    bottomInset = insets.getInsets(WindowInsets.Type.navigationBars() | WindowInsets.Type.displayCutout()).bottom;
                } else {
                    bottomInset = insets.getSystemWindowInsetBottom();
                }
                if (v.getPaddingBottom() != bottomInset) {
                    v.setPadding(0, 0, 0, bottomInset);
                }
                v.post(EssAdMobBridge::notifyBannerHeightToUnity);
                return insets;
            });
            sBannerContainer.addOnLayoutChangeListener((v, l, t, r, b, ol, ot, or2, ob) -> {
                if (sBannerView != null && sBannerView.getHeight() > 0) {
                    sBannerHeightPx = Math.max(sBannerHeightPx, sBannerView.getHeight());
                }
                if (sBannerShouldBeVisible && sBannerLoaded) {
                    notifyBannerHeightToUnity();
                }
            });
            FrameLayout.LayoutParams lp = new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT,
                    ViewGroup.LayoutParams.WRAP_CONTENT,
                    Gravity.BOTTOM | Gravity.CENTER_HORIZONTAL
            );
            sBannerContainer.setVisibility(sBannerShouldBeVisible ? View.VISIBLE : View.GONE);
            sBannerContainer.addView(sBannerView, new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.WRAP_CONTENT,
                    ViewGroup.LayoutParams.WRAP_CONTENT,
                    Gravity.CENTER
            ));
            activity.addContentView(sBannerContainer, lp);
            sBannerContainer.requestApplyInsets();
            sBannerView.loadAd(new AdRequest.Builder().build());
        } catch (Throwable t) {
            Log.w(TAG, "Banner preload error: " + t.getMessage());
        }
    }

    public static void setBannerVisible(final boolean visible) {
        sBannerShouldBeVisible = visible;
        if (!isActivityAlive(sActivity)) return;
        sActivity.runOnUiThread(() -> {
            try {
                if (!isActivityAlive(sActivity)) return;
                if (sBannerContainer != null) {
                    sBannerContainer.setVisibility(visible ? View.VISIBLE : View.GONE);
                }
                if (sBannerView != null) {
                    if (visible) sBannerView.resume();
                    else sBannerView.pause();
                }
                if (sBannerContainer != null) {
                    sBannerContainer.post(EssAdMobBridge::notifyBannerHeightToUnity);
                } else {
                    notifyBannerHeightToUnity();
                }
            } catch (Throwable t) {
                Log.w(TAG, "setBannerVisible warning: " + t.getMessage());
            }
        });
    }

    private static void preloadInterstitial(final Activity activity) {
        if (!isActivityAlive(activity) || sInterstitialUnitId.isEmpty() || sInterstitial != null) return;
        try {
            InterstitialAd.load(
                    activity,
                    sInterstitialUnitId,
                    new AdRequest.Builder().build(),
                    new InterstitialAdLoadCallback() {
                        @Override
                        public void onAdLoaded(@NonNull InterstitialAd ad) {
                            sInterstitial = ad;
                            sInterstitialRetryAttempt = 0;
                        }

                        @Override
                        public void onAdFailedToLoad(@NonNull LoadAdError err) {
                            sInterstitial = null;
                            Log.w(TAG, "Interstitial load failed: " + err.getMessage());
                            if (sInterstitialRetryAttempt < RETRY_BACKOFF_MS.length && isActivityAlive(sActivity)) {
                                long delay = RETRY_BACKOFF_MS[sInterstitialRetryAttempt++];
                                MAIN_HANDLER.postDelayed(() -> {
                                    if (isActivityAlive(sActivity) && sInterstitial == null) {
                                        preloadInterstitial(sActivity);
                                    }
                                }, delay);
                            }
                        }
                    }
            );
        } catch (Throwable t) {
            Log.w(TAG, "Interstitial preload warning: " + t.getMessage());
        }
    }

    public static boolean isInterstitialReady() {
        return sInterstitial != null;
    }

    public static void showInterstitial() {
        if (!isActivityAlive(sActivity) || sInterstitial == null) {
            if (isActivityAlive(sActivity)) {
                sInterstitialRetryAttempt = 0;
                sActivity.runOnUiThread(() -> preloadInterstitial(sActivity));
            }
            return;
        }
        final InterstitialAd ad = sInterstitial;
        sInterstitial = null;
        sActivity.runOnUiThread(() -> {
            try {
                if (!isActivityAlive(sActivity)) return;
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override
                    public void onAdImpression() {
                        emitImpressionToUnity("interstitial");
                    }

                    @Override
                    public void onAdDismissedFullScreenContent() {
                        sInterstitialRetryAttempt = 0;
                        preloadInterstitial(sActivity);
                    }

                    @Override
                    public void onAdFailedToShowFullScreenContent(@NonNull AdError adError) {
                        preloadInterstitial(sActivity);
                    }
                });
                ad.show(sActivity);
            } catch (Throwable t) {
                Log.w(TAG, "showInterstitial warning: " + t.getMessage());
                preloadInterstitial(sActivity);
            }
        });
    }

    private static void preloadRewarded(final Activity activity) {
        if (!isActivityAlive(activity) || sRewardedUnitId.isEmpty() || sRewarded != null) return;
        try {
            RewardedAd.load(
                    activity,
                    sRewardedUnitId,
                    new AdRequest.Builder().build(),
                    new RewardedAdLoadCallback() {
                        @Override
                        public void onAdLoaded(@NonNull RewardedAd ad) {
                            sRewarded = ad;
                            sRewardedRetryAttempt = 0;
                        }

                        @Override
                        public void onAdFailedToLoad(@NonNull LoadAdError err) {
                            sRewarded = null;
                            Log.w(TAG, "Rewarded load failed: " + err.getMessage());
                            if (sRewardedRetryAttempt < RETRY_BACKOFF_MS.length && isActivityAlive(sActivity)) {
                                long delay = RETRY_BACKOFF_MS[sRewardedRetryAttempt++];
                                MAIN_HANDLER.postDelayed(() -> {
                                    if (isActivityAlive(sActivity) && sRewarded == null) {
                                        preloadRewarded(sActivity);
                                    }
                                }, delay);
                            }
                        }
                    }
            );
        } catch (Throwable t) {
            Log.w(TAG, "Rewarded preload warning: " + t.getMessage());
        }
    }

    public static boolean isRewardedReady() {
        return sRewarded != null;
    }

    public static void warmUpRewarded() {
        if (!isActivityAlive(sActivity) || sRewarded != null || sRewardedUnitId.isEmpty()) return;
        sRewardedRetryAttempt = 0;
        sActivity.runOnUiThread(() -> preloadRewarded(sActivity));
    }

    public static void showRewarded() {
        showRewardedWithSsv("", "");
    }

    public static void showRewardedWithSsv(final String userId, final String customData) {
        if (!isActivityAlive(sActivity) || sRewarded == null) {
            try {
                UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeRewardedResult", "0");
            } catch (Throwable ignored) {}
            if (isActivityAlive(sActivity)) {
                sRewardedRetryAttempt = 0;
                sActivity.runOnUiThread(() -> preloadRewarded(sActivity));
            }
            return;
        }
        final RewardedAd ad = sRewarded;
        sRewarded = null;
        final AtomicBoolean earned = new AtomicBoolean(false);
        sActivity.runOnUiThread(() -> {
            try {
                if (!isActivityAlive(sActivity)) {
                    UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeRewardedResult", "0");
                    return;
                }
                if ((userId != null && !userId.isEmpty()) || (customData != null && !customData.isEmpty())) {
                    ServerSideVerificationOptions.Builder ssvBuilder = new ServerSideVerificationOptions.Builder();
                    if (userId != null && !userId.isEmpty()) ssvBuilder.setUserId(userId);
                    if (customData != null && !customData.isEmpty()) ssvBuilder.setCustomData(customData);
                    ad.setServerSideVerificationOptions(ssvBuilder.build());
                }
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override
                    public void onAdImpression() {
                        emitImpressionToUnity("rewarded");
                    }

                    @Override
                    public void onAdDismissedFullScreenContent() {
                        try {
                            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeRewardedResult", earned.get() ? "1" : "0");
                        } catch (Throwable ignored) {}
                        sRewardedRetryAttempt = 0;
                        preloadRewarded(sActivity);
                    }

                    @Override
                    public void onAdFailedToShowFullScreenContent(@NonNull AdError adError) {
                        try {
                            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeRewardedResult", "0");
                        } catch (Throwable ignored) {}
                        preloadRewarded(sActivity);
                    }
                });
                ad.show(sActivity, rewardItem -> earned.set(true));
            } catch (Throwable t) {
                Log.w(TAG, "showRewarded warning: " + t.getMessage());
                try {
                    UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeRewardedResult", "0");
                } catch (Throwable ignored) {}
                preloadRewarded(sActivity);
            }
        });
    }

    private static void preloadAppOpen(final Activity activity) {
        if (!isActivityAlive(activity) || sAppOpenUnitId.isEmpty() || sAppOpen != null) return;
        try {
            AppOpenAd.load(
                    activity,
                    sAppOpenUnitId,
                    new AdRequest.Builder().build(),
                    new AppOpenAd.AppOpenAdLoadCallback() {
                        @Override
                        public void onAdLoaded(@NonNull AppOpenAd ad) {
                            sAppOpen = ad;
                            sAppOpenLoadedAtMs = System.currentTimeMillis();
                            sAppOpenRetryAttempt = 0;
                        }

                        @Override
                        public void onAdFailedToLoad(@NonNull LoadAdError err) {
                            sAppOpen = null;
                            Log.w(TAG, "AppOpen load failed: " + err.getMessage());
                            if (sAppOpenRetryAttempt < RETRY_BACKOFF_MS.length && isActivityAlive(sActivity)) {
                                long delay = RETRY_BACKOFF_MS[sAppOpenRetryAttempt++];
                                MAIN_HANDLER.postDelayed(() -> {
                                    if (isActivityAlive(sActivity) && sAppOpen == null) {
                                        preloadAppOpen(sActivity);
                                    }
                                }, delay);
                            }
                        }
                    }
            );
        } catch (Throwable t) {
            Log.w(TAG, "AppOpen preload warning: " + t.getMessage());
        }
    }

    public static boolean isAppOpenReady() {
        if (sAppOpen == null) return false;
        // AdMob App Open ads expire after 4 hours
        long ageMs = System.currentTimeMillis() - sAppOpenLoadedAtMs;
        if (ageMs >= 4L * 3600L * 1000L) {
            sAppOpen = null;
            return false;
        }
        return true;
    }

    public static void showAppOpen() {
        if (!isActivityAlive(sActivity) || !isAppOpenReady()) {
            if (isActivityAlive(sActivity)) {
                sAppOpenRetryAttempt = 0;
                sActivity.runOnUiThread(() -> preloadAppOpen(sActivity));
            }
            return;
        }
        final AppOpenAd ad = sAppOpen;
        sAppOpen = null;
        sActivity.runOnUiThread(() -> {
            try {
                if (!isActivityAlive(sActivity)) return;
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override
                    public void onAdImpression() {
                        emitImpressionToUnity("app_open");
                    }

                    @Override
                    public void onAdDismissedFullScreenContent() {
                        sAppOpenRetryAttempt = 0;
                        preloadAppOpen(sActivity);
                    }

                    @Override
                    public void onAdFailedToShowFullScreenContent(@NonNull AdError adError) {
                        preloadAppOpen(sActivity);
                    }
                });
                ad.show(sActivity);
            } catch (Throwable t) {
                Log.w(TAG, "showAppOpen warning: " + t.getMessage());
                preloadAppOpen(sActivity);
            }
        });
    }

    public static boolean isPrivacyOptionsRequired() {
        try {
            return sConsentInfo != null
                    && sConsentInfo.getPrivacyOptionsRequirementStatus()
                    == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
        } catch (Throwable t) {
            return false;
        }
    }

    public static void openPrivacyOptionsForm() {
        if (!isActivityAlive(sActivity)) return;
        sActivity.runOnUiThread(() -> {
            try {
                UserMessagingPlatform.showPrivacyOptionsForm(sActivity, formError -> {
                    if (formError != null) {
                        Log.w(TAG, "Privacy form warning: " + formError.getMessage());
                    }
                });
            } catch (Throwable t) {
                Log.w(TAG, "Privacy form error: " + t.getMessage());
            }
        });
    }
}
