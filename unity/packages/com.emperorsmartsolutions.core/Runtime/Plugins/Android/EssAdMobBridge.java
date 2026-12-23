package com.emperorsmartsolutions.core;

import android.app.Activity;
import android.app.Application;
import android.content.Context;
import android.content.SharedPreferences;
import android.graphics.Color;
import android.os.Build;
import android.os.Bundle;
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

import java.lang.reflect.Constructor;
import java.lang.reflect.Field;
import java.lang.reflect.Method;
import java.lang.reflect.Proxy;
import java.util.concurrent.atomic.AtomicBoolean;

/**
 * Universal Policy-Safe Google Mobile Ads + UMP Consent + SSV + App Open Bridge for ALL ESS Unity 6 Games.
 * Shipped inside com.emperorsmartsolutions.core so independent game repos never duplicate native Java code.
 */
public final class EssAdMobBridge {
    private static final String TAG = "EssAdMobBridge";
    private static final AtomicBoolean INITIALIZED = new AtomicBoolean(false);
    private static final AtomicBoolean LIFECYCLE_REGISTERED = new AtomicBoolean(false);
    private static final Handler MAIN_HANDLER = new Handler(Looper.getMainLooper());
    private static final long[] RETRY_BACKOFF_MS = new long[] { 15000L, 45000L };
    private static final long RETRY_COOLDOWN_RESET_MS = 45000L;
    private static final long UNITY_INIT_RETRY_COOLDOWN_MS = 15000L;

    private static Activity sActivity;
    private static String sTrackedActivityClassName = "";
    private static int sActivityEpoch = 0;

    private static String sBannerUnitId = "";
    private static String sInterstitialUnitId = "";
    private static String sRewardedUnitId = "";
    private static String sAppOpenUnitId = "";
    private static String sCallbackTarget = "EssAdMobManager";

    private static FrameLayout sBannerContainer;
    private static AdView sBannerView;
    private static volatile boolean sBannerShouldBeVisible = false;
    private static volatile boolean sBannerAtTop = false;
    private static volatile boolean sBannerLoaded = false;
    private static volatile boolean sAdMobBannerFailed = false;
    private static volatile boolean sBannerLoading = false;
    private static volatile boolean sBannerRetryScheduled = false;
    private static volatile int sBannerHeightPx = 0;
    private static volatile int sBannerTopInsetPx = 0;
    private static volatile int sBannerBottomInsetPx = 0;
    private static volatile int sLastReportedBannerPx = -1;

    private static volatile InterstitialAd sInterstitial;
    private static volatile RewardedAd sRewarded;
    private static volatile AppOpenAd sAppOpen;
    private static long sAppOpenLoadedAtMs = 0L;
    private static int sInterstitialRetryAttempt = 0;
    private static int sRewardedRetryAttempt = 0;
    private static int sBannerRetryAttempt = 0;
    private static int sAppOpenRetryAttempt = 0;
    private static long sLastBannerAttemptMs = 0L;
    private static long sLastInterstitialAttemptMs = 0L;
    private static long sLastRewardedAttemptMs = 0L;
    private static long sLastAppOpenAttemptMs = 0L;
    private static ConsentInformation sConsentInfo;

    // Direct Unity Ads SDK Fallback Waterfall State (Reflection-isolated for sibling games without unity-ads AAR)
    private static String sUnityGameId = "";
    private static String sUnityBannerPlacement = "";
    private static String sUnityInterstitialPlacement = "";
    private static String sUnityRewardedPlacement = "";
    private static boolean sUnityTestMode = false;
    private static final AtomicBoolean UNITY_INIT_STARTED = new AtomicBoolean(false);
    private static volatile boolean sUnityInitialized = false;
    private static long sLastUnityInitAttemptMs = 0L;
    private static volatile boolean sUnityInterstitialReady = false;
    private static volatile boolean sUnityInterstitialLoading = false;
    private static volatile boolean sUnityRewardedReady = false;
    private static volatile boolean sUnityRewardedLoading = false;
    private static int sUnityInterstitialRetryAttempt = 0;
    private static int sUnityRewardedRetryAttempt = 0;
    private static int sUnityBannerRetryAttempt = 0;
    private static long sLastUnityInterstitialAttemptMs = 0L;
    private static long sLastUnityRewardedAttemptMs = 0L;
    private static long sLastUnityBannerAttemptMs = 0L;
    private static FrameLayout sUnityBannerContainer;
    private static View sUnityBannerView;
    private static volatile boolean sUnityBannerLoaded = false;
    private static volatile boolean sUnityBannerLoading = false;
    private static volatile int sUnityBannerHeightPx = 0;
    private static volatile int sUnityTopInsetPx = 0;
    private static volatile int sUnityBottomInsetPx = 0;
    private static volatile boolean sRewardedInFlight = false;
    private static final AtomicBoolean REWARDED_CALLBACK_SENT = new AtomicBoolean(true);

    private EssAdMobBridge() {}

    public static void configureUnityAdsFallback(
            final String gameId,
            final String bannerPlacement,
            final String interstitialPlacement,
            final String rewardedPlacement,
            final boolean testMode
    ) {
        sUnityGameId = gameId != null ? gameId.trim() : "";
        sUnityBannerPlacement = bannerPlacement != null ? bannerPlacement.trim() : "";
        sUnityInterstitialPlacement = interstitialPlacement != null ? interstitialPlacement.trim() : "";
        sUnityRewardedPlacement = rewardedPlacement != null ? rewardedPlacement.trim() : "";
        sUnityTestMode = testMode;
        if (isActivityAlive(sActivity) && INITIALIZED.get() && !sUnityGameId.isEmpty()) {
            sActivity.runOnUiThread(() -> startUnityAdsIfConfigured(sActivity));
        }
    }

    public static void updateUnitIds(
            final String bannerId,
            final String interstitialId,
            final String rewardedId,
            final String appOpenId
    ) {
        final String nextBanner = bannerId != null ? bannerId : "";
        final String nextInter = interstitialId != null ? interstitialId : "";
        final String nextReward = rewardedId != null ? rewardedId : "";
        final String nextAppOpen = appOpenId != null ? appOpenId : "";

        if (!isActivityAlive(sActivity)) {
            sBannerUnitId = nextBanner;
            sInterstitialUnitId = nextInter;
            sRewardedUnitId = nextReward;
            sAppOpenUnitId = nextAppOpen;
            return;
        }

        sActivity.runOnUiThread(() -> {
            if (!isActivityAlive(sActivity)) return;
            boolean bannerChanged = !nextBanner.equals(sBannerUnitId);
            boolean interChanged = !nextInter.equals(sInterstitialUnitId);
            boolean rewardChanged = !nextReward.equals(sRewardedUnitId);
            boolean appOpenChanged = !nextAppOpen.equals(sAppOpenUnitId);

            sBannerUnitId = nextBanner;
            sInterstitialUnitId = nextInter;
            sRewardedUnitId = nextReward;
            sAppOpenUnitId = nextAppOpen;

            if (!INITIALIZED.get()) return;

            if (bannerChanged) {
                destroyAdMobBannerLocked();
                sBannerRetryAttempt = 0;
                sAdMobBannerFailed = false;
                preloadBanner(sActivity);
            }
            if (interChanged) {
                sInterstitial = null;
                sInterstitialRetryAttempt = 0;
                preloadInterstitial(sActivity);
            }
            if (rewardChanged) {
                sRewarded = null;
                sRewardedRetryAttempt = 0;
                preloadRewarded(sActivity);
            }
            if (appOpenChanged) {
                sAppOpen = null;
                sAppOpenRetryAttempt = 0;
                preloadAppOpen(sActivity);
            }
        });
    }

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
        sTrackedActivityClassName = activity.getClass().getName();
        sCallbackTarget = (callbackGameObject != null && !callbackGameObject.isEmpty()) ? callbackGameObject : "EssAdMobManager";
        sBannerUnitId = bannerId != null ? bannerId : "";
        sInterstitialUnitId = interstitialId != null ? interstitialId : "";
        sRewardedUnitId = rewardedId != null ? rewardedId : "";
        sAppOpenUnitId = appOpenId != null ? appOpenId : "";

        registerActivityLifecycleCallbacksIfNeeded(activity);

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

    private static void registerActivityLifecycleCallbacksIfNeeded(final Activity activity) {
        if (activity == null || !LIFECYCLE_REGISTERED.compareAndSet(false, true)) return;
        try {
            Application app = activity.getApplication();
            if (app == null) {
                LIFECYCLE_REGISTERED.set(false);
                return;
            }
            app.registerActivityLifecycleCallbacks(new Application.ActivityLifecycleCallbacks() {
                @Override
                public void onActivityCreated(@NonNull Activity a, Bundle savedInstanceState) {
                    if (isTrackedUnityActivity(a)) {
                        sActivity = a;
                        sActivityEpoch++;
                    }
                }

                @Override
                public void onActivityStarted(@NonNull Activity a) {}

                @Override
                public void onActivityResumed(@NonNull Activity a) {
                    if (!isTrackedUnityActivity(a)) return;
                    sActivity = a;
                    MAIN_HANDLER.post(() -> {
                        if (!isActivityAlive(sActivity)) return;
                        syncBannerContainersOnUiThread();
                        notifyBannerHeightToUnity();
                        if (sBannerShouldBeVisible && !sBannerLoaded && !sUnityBannerLoaded) {
                            setBannerVisible(true);
                        }
                    });
                }

                @Override
                public void onActivityPaused(@NonNull Activity a) {
                    if (!isTrackedUnityActivity(a)) return;
                    MAIN_HANDLER.post(() -> {
                        if (sBannerView != null) {
                            try { sBannerView.pause(); } catch (Throwable ignored) {}
                        }
                    });
                }

                @Override
                public void onActivityStopped(@NonNull Activity a) {}

                @Override
                public void onActivitySaveInstanceState(@NonNull Activity a, @NonNull Bundle outState) {}

                @Override
                public void onActivityDestroyed(@NonNull Activity a) {
                    if (!isTrackedUnityActivity(a)) return;
                    if (sActivity == a) {
                        sActivityEpoch++;
                        MAIN_HANDLER.removeCallbacksAndMessages(null);
                        destroyAdMobBannerLocked();
                        destroyUnityBannerContainerLocked();
                        sLastReportedBannerPx = -1;
                        sActivity = null;
                        if (sRewardedInFlight && REWARDED_CALLBACK_SENT.compareAndSet(false, true)) {
                            sRewardedInFlight = false;
                            try {
                                UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeRewardedResult", "0");
                            } catch (Throwable ignored) {}
                        }
                    }
                }
            });
        } catch (Throwable t) {
            LIFECYCLE_REGISTERED.set(false);
            Log.w(TAG, "Lifecycle callback registration skipped: " + t.getMessage());
        }
    }

    private static boolean isTrackedUnityActivity(final Activity a) {
        return a != null && !sTrackedActivityClassName.isEmpty()
                && sTrackedActivityClassName.equals(a.getClass().getName());
    }

    private static boolean isActivityAlive(final Activity activity) {
        return activity != null && !activity.isFinishing() && !activity.isDestroyed();
    }

    private static void emitImpressionToUnity(final String format) {
        try {
            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeAdImpression", format);
        } catch (Throwable t) {
            Log.w(TAG, "emitImpressionToUnity failed: " + t.getMessage());
        }
    }

    private static void emitDiagnosticToUnity(final String detail) {
        if (detail == null || detail.isEmpty()) return;
        try {
            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeAdDiagnostic", detail);
        } catch (Throwable ignored) {}
    }

    private static void emitInterstitialClosed() {
        try {
            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeInterstitialClosed", "1");
        } catch (Throwable t) {
            Log.w(TAG, "emitInterstitialClosed failed: " + t.getMessage());
        }
    }

    private static void emitOnNativeAdsReady() {
        try {
            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeAdsReady", "1");
        } catch (Throwable t) {
            Log.w(TAG, "OnNativeAdsReady failed: " + t.getMessage());
        }
    }

    private static void destroyAdMobBannerLocked() {
        if (sBannerView != null) {
            try { sBannerView.destroy(); } catch (Throwable ignored) {}
            sBannerView = null;
        }
        if (sBannerContainer != null) {
            try {
                ViewGroup parent = (ViewGroup) sBannerContainer.getParent();
                if (parent != null) parent.removeView(sBannerContainer);
                sBannerContainer.removeAllViews();
            } catch (Throwable ignored) {}
            sBannerContainer = null;
        }
        sBannerLoaded = false;
        sBannerLoading = false;
        sBannerRetryScheduled = false;
        sBannerHeightPx = 0;
        sBannerBottomInsetPx = 0;
    }

    private static void destroyUnityBannerContainerLocked() {
        destroyUnityBannerViewOnly();
        if (sUnityBannerContainer != null) {
            try {
                ViewGroup parent = (ViewGroup) sUnityBannerContainer.getParent();
                if (parent != null) parent.removeView(sUnityBannerContainer);
                sUnityBannerContainer.removeAllViews();
            } catch (Throwable ignored) {}
            sUnityBannerContainer = null;
        }
        sUnityBannerHeightPx = 0;
        sUnityBottomInsetPx = 0;
    }

    private static void startMobileAdsIfAllowed(final Activity activity) {
        if (!isActivityAlive(activity)) return;
        startUnityAdsIfConfigured(activity);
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
                        emitOnNativeAdsReady();
                    });
                });
            } catch (Throwable t) {
                INITIALIZED.set(false);
                Log.w(TAG, "MobileAds.initialize warning: " + t.getMessage());
                emitOnNativeAdsReady();
            }
        } else {
            activity.runOnUiThread(() -> {
                if (!isActivityAlive(activity)) return;
                if (sBannerContainer != null && sBannerContainer.getContext() != activity) {
                    destroyAdMobBannerLocked();
                }
                if (sUnityBannerContainer != null && sUnityBannerContainer.getContext() != activity) {
                    destroyUnityBannerContainerLocked();
                }
                preloadBanner(activity);
                preloadInterstitial(activity);
                preloadRewarded(activity);
                preloadAppOpen(activity);
                emitOnNativeAdsReady();
            });
        }
    }

    private static void notifyBannerHeightToUnity() {
        try {
            int reported = 0;
            if (sBannerShouldBeVisible) {
                if (sBannerLoaded) {
                    int contentPx = sBannerHeightPx;
                    if (sBannerView != null && sBannerView.getHeight() > 0) {
                        contentPx = Math.max(contentPx, sBannerView.getHeight());
                    }
                    reported = sBannerAtTop ? contentPx : (contentPx + Math.max(0, sBannerBottomInsetPx));
                } else if (sUnityBannerLoaded) {
                    int contentPx = sUnityBannerHeightPx;
                    if (sUnityBannerView != null && sUnityBannerView.getHeight() > 0) {
                        contentPx = Math.max(contentPx, sUnityBannerView.getHeight());
                    }
                    reported = sBannerAtTop ? contentPx : (contentPx + Math.max(0, sUnityBottomInsetPx));
                }
            }
            int clamped = Math.max(0, reported);
            if (clamped == sLastReportedBannerPx) return;
            sLastReportedBannerPx = clamped;
            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeBannerHeightPx", String.valueOf(clamped));
        } catch (Throwable t) {
            Log.w(TAG, "notifyBannerHeightToUnity failed: " + t.getMessage());
        }
    }

    private static void applyBannerContainerPosition(FrameLayout container, int topInsetPx, int bottomInsetPx) {
        if (container == null) return;
        ViewGroup.LayoutParams rawLp = container.getLayoutParams();
        if (rawLp instanceof FrameLayout.LayoutParams) {
            FrameLayout.LayoutParams flp = (FrameLayout.LayoutParams) rawLp;
            int desiredGravity = (sBannerAtTop ? Gravity.TOP : Gravity.BOTTOM) | Gravity.CENTER_HORIZONTAL;
            if (flp.gravity != desiredGravity) {
                flp.gravity = desiredGravity;
                container.setLayoutParams(flp);
            }
        }
        int pt = sBannerAtTop ? Math.max(0, topInsetPx) : 0;
        int pb = sBannerAtTop ? 0 : Math.max(0, bottomInsetPx);
        if (container.getPaddingTop() != pt || container.getPaddingBottom() != pb) {
            container.setPadding(0, pt, 0, pb);
        }
    }

    public static void setBannerAtTop(final boolean top) {
        sBannerAtTop = top;
        if (!isActivityAlive(sActivity)) return;
        sActivity.runOnUiThread(() -> {
            if (!isActivityAlive(sActivity)) return;
            applyBannerContainerPosition(sBannerContainer, sBannerTopInsetPx, sBannerBottomInsetPx);
            applyBannerContainerPosition(sUnityBannerContainer, sUnityTopInsetPx, sUnityBottomInsetPx);
            sLastReportedBannerPx = -1;
            notifyBannerHeightToUnity();
        });
    }

    private static void scheduleVisibleBannerRetryLocked(final int epoch, final long delayMs) {
        if (sBannerRetryScheduled || !sBannerShouldBeVisible || sBannerLoaded) return;
        sBannerRetryScheduled = true;
        long clampedDelay = Math.max(1500L, delayMs);
        MAIN_HANDLER.postDelayed(() -> {
            sBannerRetryScheduled = false;
            if (epoch != sActivityEpoch || !isActivityAlive(sActivity) || !sBannerShouldBeVisible || sBannerLoaded) {
                return;
            }
            if (sBannerView == null && INITIALIZED.get()) {
                preloadBanner(sActivity);
                return;
            }
            if (sBannerView != null && !sBannerLoading) {
                try {
                    sBannerLoading = true;
                    sLastBannerAttemptMs = System.currentTimeMillis();
                    sBannerView.loadAd(new AdRequest.Builder().build());
                } catch (Throwable ignored) {
                    sBannerLoading = false;
                }
            }
            if (!sUnityBannerLoaded && !sUnityBannerLoading) {
                preloadUnityBannerIfEligible(sActivity);
            }
        }, clampedDelay);
    }

    private static void syncBannerContainersOnUiThread() {
        boolean showAdMob = sBannerShouldBeVisible && sBannerLoaded && sBannerContainer != null;
        boolean showUnity = sBannerShouldBeVisible && !sBannerLoaded && sUnityBannerLoaded && sUnityBannerContainer != null;
        if (sBannerContainer != null) {
            int targetVis = showAdMob ? View.VISIBLE : View.GONE;
            boolean becameVisible = showAdMob && sBannerContainer.getVisibility() != View.VISIBLE;
            if (sBannerContainer.getVisibility() != targetVis) {
                sBannerContainer.setVisibility(targetVis);
            }
            if (showAdMob) {
                try {
                    if (Build.VERSION.SDK_INT >= 21) sBannerContainer.setElevation(64f);
                    sBannerContainer.bringToFront();
                    if (becameVisible) {
                        sBannerContainer.requestLayout();
                        sBannerContainer.invalidate();
                    }
                } catch (Throwable ignored) {}
            }
        }
        if (sBannerView != null) {
            try {
                if (showAdMob) sBannerView.resume();
                else sBannerView.pause();
            } catch (Throwable ignored) {}
        }
        if (sUnityBannerContainer != null) {
            int targetVis = showUnity ? View.VISIBLE : View.GONE;
            boolean becameVisible = showUnity && sUnityBannerContainer.getVisibility() != View.VISIBLE;
            if (sUnityBannerContainer.getVisibility() != targetVis) {
                sUnityBannerContainer.setVisibility(targetVis);
            }
            if (showUnity) {
                try {
                    if (Build.VERSION.SDK_INT >= 21) sUnityBannerContainer.setElevation(64f);
                    sUnityBannerContainer.bringToFront();
                    if (becameVisible) {
                        sUnityBannerContainer.requestLayout();
                        sUnityBannerContainer.invalidate();
                    }
                } catch (Throwable ignored) {}
            }
        }
    }

    private static void preloadBanner(final Activity activity) {
        if (!isActivityAlive(activity) || sBannerView != null) return;
        if (sBannerUnitId.isEmpty()) {
            preloadUnityBannerIfEligible(activity);
            return;
        }
        try {
            final int epoch = sActivityEpoch;
            DisplayMetrics dm = activity.getResources().getDisplayMetrics();
            int adWidthDp = Math.max(320, (int) (dm.widthPixels / dm.density));
            AdSize adaptiveSize = AdSize.getCurrentOrientationAnchoredAdaptiveBannerAdSize(activity, adWidthDp);
            sBannerHeightPx = Math.max(adaptiveSize.getHeightInPixels(activity), (int) Math.ceil(54f * dm.density));
            sBannerLoading = true;
            sLastBannerAttemptMs = System.currentTimeMillis();

            sBannerView = new AdView(activity);
            sBannerView.setAdUnitId(sBannerUnitId);
            sBannerView.setAdSize(adaptiveSize);
            sBannerView.setAdListener(new AdListener() {
                @Override
                public void onAdLoaded() {
                    if (epoch != sActivityEpoch) return;
                    sBannerLoading = false;
                    sBannerLoaded = true;
                    sAdMobBannerFailed = false;
                    sBannerRetryAttempt = 0;
                    destroyUnityBannerViewOnly();
                    syncBannerContainersOnUiThread();
                    if (sBannerContainer != null) {
                        sBannerContainer.post(() -> {
                            if (epoch != sActivityEpoch) return;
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
                    if (epoch != sActivityEpoch) return;
                    sBannerLoading = false;
                    sBannerLoaded = false;
                    sAdMobBannerFailed = true;
                    Log.w(TAG, "Banner load failed: " + error.getMessage() + " — activating Unity Ads banner fallback");
                    emitDiagnosticToUnity("gma_banner_load_fail:" + error.getCode() + ":" + error.getMessage());
                    syncBannerContainersOnUiThread();
                    notifyBannerHeightToUnity();
                    preloadUnityBannerIfEligible(sActivity);
                    if (sBannerRetryAttempt < RETRY_BACKOFF_MS.length && sBannerShouldBeVisible && isActivityAlive(sActivity)) {
                        long delay = RETRY_BACKOFF_MS[sBannerRetryAttempt++];
                        scheduleVisibleBannerRetryLocked(epoch, delay);
                    }
                }
            });

            sBannerContainer = new FrameLayout(activity);
            sBannerContainer.setBackgroundColor(Color.parseColor("#081432"));
            sBannerContainer.setOnApplyWindowInsetsListener((v, insets) -> {
                int topInset;
                int bottomInset;
                if (Build.VERSION.SDK_INT >= 30) {
                    topInset = insets.getInsets(WindowInsets.Type.statusBars() | WindowInsets.Type.displayCutout()).top;
                    bottomInset = insets.getInsets(WindowInsets.Type.navigationBars() | WindowInsets.Type.displayCutout()).bottom;
                } else {
                    topInset = insets.getSystemWindowInsetTop();
                    bottomInset = insets.getSystemWindowInsetBottom();
                }
                sBannerTopInsetPx = Math.max(0, topInset);
                sBannerBottomInsetPx = Math.max(0, bottomInset);
                int pt = sBannerAtTop ? sBannerTopInsetPx : 0;
                int pb = sBannerAtTop ? 0 : sBannerBottomInsetPx;
                if (v.getPaddingTop() != pt || v.getPaddingBottom() != pb) {
                    v.setPadding(0, pt, 0, pb);
                    if (sBannerShouldBeVisible && sBannerLoaded) {
                        v.post(EssAdMobBridge::notifyBannerHeightToUnity);
                    }
                }
                return insets;
            });
            sBannerContainer.addOnLayoutChangeListener((v, l, t, r, b, ol, ot, or2, ob) -> {
                int newH = b - t;
                int oldH = ob - ot;
                if (newH == oldH) return;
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
                    (sBannerAtTop ? Gravity.TOP : Gravity.BOTTOM) | Gravity.CENTER_HORIZONTAL
            );
            // Always start GONE until onAdLoaded completes so an empty #081432 dock never shows prematurely
            sBannerContainer.setVisibility(View.GONE);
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
                if (visible) {
                    maybeRetryUnityAdsInit(sActivity);
                    final int epoch = sActivityEpoch;
                    long now = System.currentTimeMillis();
                    if (sBannerLoading && sLastBannerAttemptMs > 0L && (now - sLastBannerAttemptMs) >= 15000L) {
                        sBannerLoading = false;
                    }
                    if (!sBannerLoaded) {
                        if (sBannerView == null && INITIALIZED.get()) {
                            preloadBanner(sActivity);
                        } else if (sBannerView != null && !sBannerLoading) {
                            if (sBannerRetryAttempt >= RETRY_BACKOFF_MS.length && (now - sLastBannerAttemptMs) >= RETRY_COOLDOWN_RESET_MS) {
                                sBannerRetryAttempt = 0;
                            }
                            long elapsed = now - sLastBannerAttemptMs;
                            if (sAdMobBannerFailed) {
                                if (elapsed >= 12000L) {
                                    sBannerLoading = true;
                                    sBannerRetryAttempt = Math.min(sBannerRetryAttempt + 1, RETRY_BACKOFF_MS.length);
                                    sLastBannerAttemptMs = now;
                                    try { sBannerView.loadAd(new AdRequest.Builder().build()); } catch (Throwable ignored) { sBannerLoading = false; }
                                } else {
                                    scheduleVisibleBannerRetryLocked(epoch, 12500L - elapsed);
                                }
                            } else if (elapsed >= 20000L) {
                                sBannerLoading = true;
                                sLastBannerAttemptMs = now;
                                try { sBannerView.loadAd(new AdRequest.Builder().build()); } catch (Throwable ignored) { sBannerLoading = false; }
                            }
                        }
                        if (sUnityBannerRetryAttempt >= RETRY_BACKOFF_MS.length && (now - sLastUnityBannerAttemptMs) >= RETRY_COOLDOWN_RESET_MS) {
                            sUnityBannerRetryAttempt = 0;
                        }
                        if (sBannerUnitId.isEmpty() || sAdMobBannerFailed || sBannerRetryAttempt > 0 || (sLastBannerAttemptMs > 0L && (now - sLastBannerAttemptMs) >= 6000L)) {
                            preloadUnityBannerIfEligible(sActivity);
                        } else if (!sUnityBannerLoaded && !sUnityBannerLoading) {
                            MAIN_HANDLER.postDelayed(() -> {
                                if (epoch == sActivityEpoch && isActivityAlive(sActivity) && sBannerShouldBeVisible && !sBannerLoaded && !sUnityBannerLoaded) {
                                    preloadUnityBannerIfEligible(sActivity);
                                }
                            }, 6000L);
                        }
                    }
                }
                syncBannerContainersOnUiThread();
                if (sBannerLoaded && sBannerContainer != null) {
                    sBannerContainer.post(EssAdMobBridge::notifyBannerHeightToUnity);
                } else if (sUnityBannerLoaded && sUnityBannerContainer != null) {
                    sUnityBannerContainer.post(EssAdMobBridge::notifyBannerHeightToUnity);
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
            final int epoch = sActivityEpoch;
            sLastInterstitialAttemptMs = System.currentTimeMillis();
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
                            if (epoch == sActivityEpoch && sInterstitialRetryAttempt < RETRY_BACKOFF_MS.length && isActivityAlive(sActivity)) {
                                long delay = RETRY_BACKOFF_MS[sInterstitialRetryAttempt++];
                                MAIN_HANDLER.postDelayed(() -> {
                                    if (epoch == sActivityEpoch && isActivityAlive(sActivity) && sInterstitial == null) {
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
        return sInterstitial != null || sUnityInterstitialReady;
    }

    public static void warmUpInterstitial() {
        if (!isActivityAlive(sActivity)) return;
        sActivity.runOnUiThread(() -> {
            if (!isActivityAlive(sActivity)) return;
            maybeRetryUnityAdsInit(sActivity);
            long now = System.currentTimeMillis();
            if (sInterstitial == null && !sInterstitialUnitId.isEmpty() && (now - sLastInterstitialAttemptMs) >= 12000L) {
                if ((now - sLastInterstitialAttemptMs) >= RETRY_COOLDOWN_RESET_MS) {
                    sInterstitialRetryAttempt = 0;
                }
                preloadInterstitial(sActivity);
            }
            if (!sUnityInterstitialReady && !sUnityInterstitialLoading && (now - sLastUnityInterstitialAttemptMs) >= 12000L) {
                if ((now - sLastUnityInterstitialAttemptMs) >= RETRY_COOLDOWN_RESET_MS) {
                    sUnityInterstitialRetryAttempt = 0;
                }
                preloadUnityInterstitial(sActivity);
            }
        });
    }

    public static void showInterstitial() {
        if (!isActivityAlive(sActivity)) {
            emitInterstitialClosed();
            return;
        }
        if (sInterstitial == null) {
            if (!showUnityInterstitialFallback()) {
                emitInterstitialClosed();
            }
            sActivity.runOnUiThread(() -> {
                if (!isActivityAlive(sActivity)) return;
                maybeRetryUnityAdsInit(sActivity);
                sInterstitialRetryAttempt = 0;
                preloadInterstitial(sActivity);
            });
            return;
        }
        final InterstitialAd ad = sInterstitial;
        sInterstitial = null;
        sActivity.runOnUiThread(() -> {
            try {
                if (!isActivityAlive(sActivity)) {
                    emitInterstitialClosed();
                    return;
                }
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override
                    public void onAdImpression() {
                        emitImpressionToUnity("interstitial");
                    }

                    @Override
                    public void onAdDismissedFullScreenContent() {
                        sInterstitialRetryAttempt = 0;
                        emitInterstitialClosed();
                        preloadInterstitial(sActivity);
                    }

                    @Override
                    public void onAdFailedToShowFullScreenContent(@NonNull AdError adError) {
                        Log.w(TAG, "AdMob interstitial show failed (" + adError.getMessage() + ") — trying Unity Ads fallback");
                        preloadInterstitial(sActivity);
                        if (!showUnityInterstitialFallback()) {
                            emitInterstitialClosed();
                        }
                    }
                });
                ad.show(sActivity);
            } catch (Throwable t) {
                Log.w(TAG, "showInterstitial warning: " + t.getMessage());
                preloadInterstitial(sActivity);
                if (!showUnityInterstitialFallback()) {
                    emitInterstitialClosed();
                }
            }
        });
    }

    private static void preloadRewarded(final Activity activity) {
        if (!isActivityAlive(activity) || sRewardedUnitId.isEmpty() || sRewarded != null) return;
        try {
            final int epoch = sActivityEpoch;
            sLastRewardedAttemptMs = System.currentTimeMillis();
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
                            if (epoch == sActivityEpoch && sRewardedRetryAttempt < RETRY_BACKOFF_MS.length && isActivityAlive(sActivity)) {
                                long delay = RETRY_BACKOFF_MS[sRewardedRetryAttempt++];
                                MAIN_HANDLER.postDelayed(() -> {
                                    if (epoch == sActivityEpoch && isActivityAlive(sActivity) && sRewarded == null) {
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
        return !sRewardedInFlight && (sRewarded != null || sUnityRewardedReady);
    }

    public static void warmUpRewarded() {
        if (!isActivityAlive(sActivity)) return;
        sActivity.runOnUiThread(() -> {
            if (!isActivityAlive(sActivity)) return;
            maybeRetryUnityAdsInit(sActivity);
            long now = System.currentTimeMillis();
            if (sRewarded == null && !sRewardedUnitId.isEmpty() && (now - sLastRewardedAttemptMs) >= 12000L) {
                if ((now - sLastRewardedAttemptMs) >= RETRY_COOLDOWN_RESET_MS) {
                    sRewardedRetryAttempt = 0;
                }
                preloadRewarded(sActivity);
            }
            if (!sUnityRewardedReady && !sUnityRewardedLoading && (now - sLastUnityRewardedAttemptMs) >= 12000L) {
                if ((now - sLastUnityRewardedAttemptMs) >= RETRY_COOLDOWN_RESET_MS) {
                    sUnityRewardedRetryAttempt = 0;
                }
                preloadUnityRewarded(sActivity);
            }
        });
    }

    public static void showRewarded() {
        showRewardedWithSsv("", "");
    }

    private static void emitRewardedResultOnce(final boolean earned) {
        if (!REWARDED_CALLBACK_SENT.compareAndSet(false, true)) return;
        sRewardedInFlight = false;
        try {
            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeRewardedResult", earned ? "1" : "0");
        } catch (Throwable t) {
            Log.w(TAG, "emitRewardedResultOnce failed: " + t.getMessage());
        }
    }

    public static void showRewardedWithSsv(final String userId, final String customData) {
        if (sRewardedInFlight) {
            Log.w(TAG, "Ignoring duplicate showRewardedWithSsv while rewarded flow is already active.");
            return;
        }
        sRewardedInFlight = true;
        REWARDED_CALLBACK_SENT.set(false);
        if (!isActivityAlive(sActivity)) {
            emitRewardedResultOnce(false);
            return;
        }
        if (sRewarded == null) {
            if (!showUnityRewardedFallback(userId, customData)) {
                emitRewardedResultOnce(false);
            }
            sActivity.runOnUiThread(() -> {
                if (!isActivityAlive(sActivity)) return;
                maybeRetryUnityAdsInit(sActivity);
                sRewardedRetryAttempt = 0;
                preloadRewarded(sActivity);
            });
            return;
        }
        final RewardedAd ad = sRewarded;
        sRewarded = null;
        final AtomicBoolean earned = new AtomicBoolean(false);
        sActivity.runOnUiThread(() -> {
            try {
                if (!isActivityAlive(sActivity)) {
                    emitRewardedResultOnce(false);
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
                        emitRewardedResultOnce(earned.get());
                        sRewardedRetryAttempt = 0;
                        preloadRewarded(sActivity);
                    }

                    @Override
                    public void onAdFailedToShowFullScreenContent(@NonNull AdError adError) {
                        Log.w(TAG, "AdMob rewarded show failed (" + adError.getMessage() + ") — trying Unity Ads fallback");
                        preloadRewarded(sActivity);
                        if (!showUnityRewardedFallback(userId, customData)) {
                            emitRewardedResultOnce(false);
                        }
                    }
                });
                ad.show(sActivity, rewardItem -> earned.set(true));
            } catch (Throwable t) {
                Log.w(TAG, "showRewarded warning: " + t.getMessage());
                preloadRewarded(sActivity);
                if (!showUnityRewardedFallback(userId, customData)) {
                    emitRewardedResultOnce(false);
                }
            }
        });
    }

    private static void preloadAppOpen(final Activity activity) {
        if (!isActivityAlive(activity) || sAppOpenUnitId.isEmpty() || sAppOpen != null) return;
        try {
            final int epoch = sActivityEpoch;
            sLastAppOpenAttemptMs = System.currentTimeMillis();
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
                            if (epoch == sActivityEpoch && sAppOpenRetryAttempt < RETRY_BACKOFF_MS.length && isActivityAlive(sActivity)) {
                                long delay = RETRY_BACKOFF_MS[sAppOpenRetryAttempt++];
                                MAIN_HANDLER.postDelayed(() -> {
                                    if (epoch == sActivityEpoch && isActivityAlive(sActivity) && sAppOpen == null) {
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
        long ageMs = System.currentTimeMillis() - sAppOpenLoadedAtMs;
        if (ageMs >= 4L * 3600L * 1000L) {
            sAppOpen = null;
            return false;
        }
        return true;
    }

    public static void warmUpAppOpen() {
        if (!isActivityAlive(sActivity)) return;
        sActivity.runOnUiThread(() -> {
            if (!isActivityAlive(sActivity) || sAppOpenUnitId.isEmpty() || isAppOpenReady()) return;
            long now = System.currentTimeMillis();
            if ((now - sLastAppOpenAttemptMs) >= RETRY_COOLDOWN_RESET_MS) {
                sAppOpenRetryAttempt = 0;
            }
            if ((now - sLastAppOpenAttemptMs) >= 12000L) {
                preloadAppOpen(sActivity);
            }
        });
    }

    public static void showAppOpen() {
        if (sRewardedInFlight) return;
        if (!isActivityAlive(sActivity) || !isAppOpenReady()) {
            warmUpAppOpen();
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
        if (!isActivityAlive(sActivity)) {
            emitPrivacyFormClosed();
            return;
        }
        sActivity.runOnUiThread(() -> {
            try {
                if (!isActivityAlive(sActivity)) {
                    emitPrivacyFormClosed();
                    return;
                }
                UserMessagingPlatform.showPrivacyOptionsForm(sActivity, formError -> {
                    if (formError != null) {
                        Log.w(TAG, "Privacy form warning: " + formError.getMessage());
                    }
                    syncUnityAdsPrivacy(sActivity);
                    emitPrivacyFormClosed();
                });
            } catch (Throwable t) {
                Log.w(TAG, "Privacy form error: " + t.getMessage());
                emitPrivacyFormClosed();
            }
        });
    }

    private static void emitPrivacyFormClosed() {
        try {
            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativePrivacyOptionsClosed", "1");
        } catch (Throwable ignored) {}
    }

    // ==================== DIRECT UNITY ADS SDK FALLBACK WATERFALL ====================

    private static boolean isUnityAdsSdkPresent() {
        try {
            Class.forName("com.unity3d.ads.UnityAds");
            return true;
        } catch (Throwable t) {
            return false;
        }
    }

    private static boolean resolveTcfPrivacyConsent(final Activity activity) {
        try {
            SharedPreferences prefs = activity.getSharedPreferences(activity.getPackageName() + "_preferences", Context.MODE_PRIVATE);
            int gdprApplies = 0;
            try {
                gdprApplies = prefs.getInt("IABTCF_gdprApplies", 0);
            } catch (ClassCastException cce) {
                String raw = prefs.getString("IABTCF_gdprApplies", "0");
                gdprApplies = "1".equals(raw) ? 1 : 0;
            }
            if (gdprApplies != 1) return true;
            String purposes = prefs.getString("IABTCF_PurposeConsents", "");
            return purposes != null && !purposes.isEmpty() && purposes.charAt(0) == '1';
        } catch (Throwable t) {
            return true;
        }
    }

    private static void syncUnityMediationTestMode() {
        try {
            Class<?> adapterCls = Class.forName("com.google.ads.mediation.unity.UnityMediationAdapter");
            adapterCls.getMethod("setTestMode", boolean.class).invoke(null, sUnityTestMode);
        } catch (Throwable ignored) {}
    }

    private static void syncUnityAdsPrivacy(final Activity activity) {
        if (!isActivityAlive(activity) || !isUnityAdsSdkPresent()) return;
        syncUnityMediationTestMode();
        boolean consentGranted = resolveTcfPrivacyConsent(activity);
        try {
            Class<?> unityAdsCls = Class.forName("com.unity3d.ads.UnityAds");
            unityAdsCls.getMethod("setUserConsent", Boolean.class).invoke(null, Boolean.valueOf(consentGranted));
            unityAdsCls.getMethod("setNonBehavioral", Boolean.class).invoke(null, Boolean.valueOf(!consentGranted));
        } catch (Throwable ignored) {}
        try {
            Class<?> metaCls = Class.forName("com.unity3d.ads.metadata.MetaData");
            Object meta = metaCls.getConstructor(Context.class).newInstance(activity.getApplicationContext());
            Method setM = metaCls.getMethod("set", String.class, Object.class);
            Method commitM = metaCls.getMethod("commit");
            setM.invoke(meta, "gdpr.consent", Boolean.valueOf(consentGranted));
            setM.invoke(meta, "privacy.consent", Boolean.valueOf(consentGranted));
            commitM.invoke(meta);
        } catch (Throwable ignored) {}
    }

    private static void maybeRetryUnityAdsInit(final Activity activity) {
        if (!isActivityAlive(activity) || sUnityInitialized || UNITY_INIT_STARTED.get() || sUnityGameId.isEmpty()) return;
        long now = System.currentTimeMillis();
        if ((now - sLastUnityInitAttemptMs) >= UNITY_INIT_RETRY_COOLDOWN_MS) {
            startUnityAdsIfConfigured(activity);
        }
    }

    private static Object createCallbackProxy(final Class<?> iface, final ProxyCallbackHandler handler) {
        return Proxy.newProxyInstance(
                iface.getClassLoader(),
                new Class<?>[] { iface },
                (proxy, method, args) -> {
                    String name = method.getName();
                    if ("equals".equals(name)) return proxy == (args != null && args.length > 0 ? args[0] : null);
                    if ("hashCode".equals(name)) return System.identityHashCode(proxy);
                    if ("toString".equals(name)) return iface.getSimpleName() + "@" + Integer.toHexString(System.identityHashCode(proxy));
                    handler.onInvoke(name, args);
                    return null;
                }
        );
    }

    private interface ProxyCallbackHandler {
        void onInvoke(String methodName, Object[] args);
    }

    private static void startUnityAdsIfConfigured(final Activity activity) {
        if (!isActivityAlive(activity) || sUnityGameId.isEmpty() || !isUnityAdsSdkPresent()) return;
        try {
            Class<?> unityAdsCls = Class.forName("com.unity3d.ads.UnityAds");
            boolean supported = Boolean.TRUE.equals(unityAdsCls.getMethod("isSupported").invoke(null));
            if (!supported) return;

            syncUnityAdsPrivacy(activity);

            boolean alreadyInit = Boolean.TRUE.equals(unityAdsCls.getMethod("isInitialized").invoke(null));
            if (alreadyInit) {
                sUnityInitialized = true;
                preloadUnityInterstitial(activity);
                preloadUnityRewarded(activity);
                if (!sBannerLoaded && (sBannerUnitId.isEmpty() || sAdMobBannerFailed || sBannerRetryAttempt > 0)) {
                    preloadUnityBannerIfEligible(activity);
                }
                return;
            }
            if (!UNITY_INIT_STARTED.compareAndSet(false, true)) return;
            sLastUnityInitAttemptMs = System.currentTimeMillis();

            Class<?> initListenerCls = Class.forName("com.unity3d.ads.IUnityAdsInitializationListener");
            Object initListener = createCallbackProxy(initListenerCls, (name, args) -> {
                if ("onInitializationComplete".equals(name)) {
                    MAIN_HANDLER.post(() -> {
                        sUnityInitialized = true;
                        if (isActivityAlive(sActivity)) {
                            preloadUnityInterstitial(sActivity);
                            preloadUnityRewarded(sActivity);
                            if (!sBannerLoaded && (sBannerUnitId.isEmpty() || sAdMobBannerFailed || sBannerRetryAttempt > 0)) {
                                preloadUnityBannerIfEligible(sActivity);
                            }
                        }
                    });
                } else if ("onInitializationFailed".equals(name)) {
                    String msg = (args != null && args.length >= 2) ? String.valueOf(args[1]) : "unknown";
                    MAIN_HANDLER.post(() -> {
                        UNITY_INIT_STARTED.set(false);
                        Log.w(TAG, "Unity Ads init failed: " + msg);
                    });
                }
            });

            Method initMethod = unityAdsCls.getMethod("initialize", Context.class, String.class, boolean.class, initListenerCls);
            initMethod.invoke(null, activity.getApplicationContext(), sUnityGameId, sUnityTestMode, initListener);
        } catch (Throwable t) {
            UNITY_INIT_STARTED.set(false);
            Log.w(TAG, "Unity Ads init warning: " + t.getMessage());
        }
    }

    private static void preloadUnityInterstitial(final Activity activity) {
        if (!isActivityAlive(activity) || !sUnityInitialized || sUnityInterstitialPlacement.isEmpty()) return;
        if (sUnityInterstitialReady || sUnityInterstitialLoading) return;
        try {
            final int epoch = sActivityEpoch;
            sUnityInterstitialLoading = true;
            sLastUnityInterstitialAttemptMs = System.currentTimeMillis();
            Class<?> unityAdsCls = Class.forName("com.unity3d.ads.UnityAds");
            Class<?> loadListenerCls = Class.forName("com.unity3d.ads.IUnityAdsLoadListener");
            Object listener = createCallbackProxy(loadListenerCls, (name, args) -> MAIN_HANDLER.post(() -> {
                sUnityInterstitialLoading = false;
                if ("onUnityAdsAdLoaded".equals(name)) {
                    sUnityInterstitialReady = true;
                    sUnityInterstitialRetryAttempt = 0;
                } else if ("onUnityAdsFailedToLoad".equals(name)) {
                    sUnityInterstitialReady = false;
                    String msg = (args != null && args.length >= 3) ? String.valueOf(args[2]) : "load_failed";
                    Log.w(TAG, "Unity Interstitial load failed: " + msg);
                    if (epoch == sActivityEpoch && sUnityInterstitialRetryAttempt < RETRY_BACKOFF_MS.length && isActivityAlive(sActivity)) {
                        long delay = RETRY_BACKOFF_MS[sUnityInterstitialRetryAttempt++];
                        MAIN_HANDLER.postDelayed(() -> {
                            if (epoch == sActivityEpoch && isActivityAlive(sActivity) && !sUnityInterstitialReady) {
                                preloadUnityInterstitial(sActivity);
                            }
                        }, delay);
                    }
                }
            }));
            unityAdsCls.getMethod("load", String.class, loadListenerCls).invoke(null, sUnityInterstitialPlacement, listener);
        } catch (Throwable t) {
            sUnityInterstitialLoading = false;
            Log.w(TAG, "Unity Interstitial preload warning: " + t.getMessage());
        }
    }

    private static void preloadUnityRewarded(final Activity activity) {
        if (!isActivityAlive(activity) || !sUnityInitialized || sUnityRewardedPlacement.isEmpty()) return;
        if (sUnityRewardedReady || sUnityRewardedLoading) return;
        try {
            final int epoch = sActivityEpoch;
            sUnityRewardedLoading = true;
            sLastUnityRewardedAttemptMs = System.currentTimeMillis();
            Class<?> unityAdsCls = Class.forName("com.unity3d.ads.UnityAds");
            Class<?> loadListenerCls = Class.forName("com.unity3d.ads.IUnityAdsLoadListener");
            Object listener = createCallbackProxy(loadListenerCls, (name, args) -> MAIN_HANDLER.post(() -> {
                sUnityRewardedLoading = false;
                if ("onUnityAdsAdLoaded".equals(name)) {
                    sUnityRewardedReady = true;
                    sUnityRewardedRetryAttempt = 0;
                } else if ("onUnityAdsFailedToLoad".equals(name)) {
                    sUnityRewardedReady = false;
                    String msg = (args != null && args.length >= 3) ? String.valueOf(args[2]) : "load_failed";
                    Log.w(TAG, "Unity Rewarded load failed: " + msg);
                    if (epoch == sActivityEpoch && sUnityRewardedRetryAttempt < RETRY_BACKOFF_MS.length && isActivityAlive(sActivity)) {
                        long delay = RETRY_BACKOFF_MS[sUnityRewardedRetryAttempt++];
                        MAIN_HANDLER.postDelayed(() -> {
                            if (epoch == sActivityEpoch && isActivityAlive(sActivity) && !sUnityRewardedReady) {
                                preloadUnityRewarded(sActivity);
                            }
                        }, delay);
                    }
                }
            }));
            unityAdsCls.getMethod("load", String.class, loadListenerCls).invoke(null, sUnityRewardedPlacement, listener);
        } catch (Throwable t) {
            sUnityRewardedLoading = false;
            Log.w(TAG, "Unity Rewarded preload warning: " + t.getMessage());
        }
    }

    private static boolean showUnityInterstitialFallback() {
        if (!isActivityAlive(sActivity) || !sUnityInitialized || sUnityInterstitialPlacement.isEmpty() || !sUnityInterstitialReady) {
            if (isActivityAlive(sActivity)) {
                sActivity.runOnUiThread(() -> {
                    maybeRetryUnityAdsInit(sActivity);
                    sUnityInterstitialRetryAttempt = 0;
                    preloadUnityInterstitial(sActivity);
                });
            }
            return false;
        }
        sUnityInterstitialReady = false;
        sActivity.runOnUiThread(() -> {
            try {
                if (!isActivityAlive(sActivity)) {
                    emitInterstitialClosed();
                    return;
                }
                Class<?> unityAdsCls = Class.forName("com.unity3d.ads.UnityAds");
                Class<?> showListenerCls = Class.forName("com.unity3d.ads.IUnityAdsShowListener");
                Object showListener = createCallbackProxy(showListenerCls, (name, args) -> {
                    if ("onUnityAdsShowStart".equals(name)) {
                        MAIN_HANDLER.post(() -> emitImpressionToUnity("unity_ads:interstitial"));
                    } else if ("onUnityAdsShowComplete".equals(name) || "onUnityAdsShowFailure".equals(name)) {
                        MAIN_HANDLER.post(() -> {
                            sUnityInterstitialRetryAttempt = 0;
                            emitInterstitialClosed();
                            preloadUnityInterstitial(sActivity);
                        });
                    }
                });
                unityAdsCls.getMethod("show", Activity.class, String.class, showListenerCls)
                        .invoke(null, sActivity, sUnityInterstitialPlacement, showListener);
            } catch (Throwable t) {
                Log.w(TAG, "Unity Interstitial fallback show warning: " + t.getMessage());
                emitInterstitialClosed();
                preloadUnityInterstitial(sActivity);
            }
        });
        return true;
    }

    private static boolean showUnityRewardedFallback(final String userId, final String customData) {
        if (!isActivityAlive(sActivity) || !sUnityInitialized || sUnityRewardedPlacement.isEmpty() || !sUnityRewardedReady) {
            if (isActivityAlive(sActivity)) {
                sActivity.runOnUiThread(() -> {
                    maybeRetryUnityAdsInit(sActivity);
                    sUnityRewardedRetryAttempt = 0;
                    preloadUnityRewarded(sActivity);
                });
            }
            return false;
        }
        sUnityRewardedReady = false;
        sActivity.runOnUiThread(() -> {
            try {
                if (!isActivityAlive(sActivity)) {
                    emitRewardedResultOnce(false);
                    return;
                }
                Class<?> unityAdsCls = Class.forName("com.unity3d.ads.UnityAds");
                if (userId != null && !userId.isEmpty()) {
                    try {
                        unityAdsCls.getMethod("setUserIdentifier", String.class).invoke(null, userId);
                    } catch (Throwable ignored) {}
                }
                Class<?> showListenerCls = Class.forName("com.unity3d.ads.IUnityAdsShowListener");
                Object showListener = createCallbackProxy(showListenerCls, (name, args) -> {
                    if ("onUnityAdsShowStart".equals(name)) {
                        MAIN_HANDLER.post(() -> emitImpressionToUnity("unity_ads:rewarded"));
                    } else if ("onUnityAdsShowComplete".equals(name)) {
                        final boolean completed = args != null && args.length >= 2 && args[1] != null
                                && "COMPLETED".equals(args[1].toString());
                        MAIN_HANDLER.post(() -> {
                            emitRewardedResultOnce(completed);
                            sUnityRewardedRetryAttempt = 0;
                            preloadUnityRewarded(sActivity);
                        });
                    } else if ("onUnityAdsShowFailure".equals(name)) {
                        final String msg = (args != null && args.length >= 3) ? String.valueOf(args[2]) : "show_failed";
                        MAIN_HANDLER.post(() -> {
                            Log.w(TAG, "Unity Rewarded fallback show failed: " + msg);
                            emitRewardedResultOnce(false);
                            preloadUnityRewarded(sActivity);
                        });
                    }
                });
                unityAdsCls.getMethod("show", Activity.class, String.class, showListenerCls)
                        .invoke(null, sActivity, sUnityRewardedPlacement, showListener);
            } catch (Throwable t) {
                Log.w(TAG, "Unity Rewarded fallback show warning: " + t.getMessage());
                emitRewardedResultOnce(false);
                preloadUnityRewarded(sActivity);
            }
        });
        return true;
    }

    private static void destroyUnityBannerViewOnly() {
        if (sUnityBannerView != null) {
            try {
                sUnityBannerView.getClass().getMethod("destroy").invoke(sUnityBannerView);
            } catch (Throwable ignored) {}
            if (sUnityBannerContainer != null) {
                try {
                    sUnityBannerContainer.removeView(sUnityBannerView);
                } catch (Throwable ignored) {}
            }
            sUnityBannerView = null;
        }
        sUnityBannerLoaded = false;
        sUnityBannerLoading = false;
    }

    private static void preloadUnityBannerIfEligible(final Activity activity) {
        if (!isActivityAlive(activity) || !sUnityInitialized || sUnityBannerPlacement.isEmpty()) return;
        if (sBannerLoaded || sUnityBannerLoaded || sUnityBannerLoading || sUnityBannerView != null) return;
        try {
            final int epoch = sActivityEpoch;
            sUnityBannerLoading = true;
            sLastUnityBannerAttemptMs = System.currentTimeMillis();
            Class<?> bannerCls = Class.forName("com.unity3d.services.banners.BannerView");
            Class<?> sizeCls = Class.forName("com.unity3d.services.banners.UnityBannerSize");
            Class<?> listenerCls = Class.forName("com.unity3d.services.banners.BannerView$IListener");

            DisplayMetrics dm = activity.getResources().getDisplayMetrics();
            Object bannerSize;
            try {
                bannerSize = sizeCls.getMethod("getDynamicSize", Context.class).invoke(null, activity);
            } catch (Throwable ignored) {
                bannerSize = null;
            }
            if (bannerSize == null) {
                bannerSize = sizeCls.getConstructor(int.class, int.class).newInstance(320, 50);
            }
            int hDp = 50;
            try {
                Object hObj = sizeCls.getMethod("getHeight").invoke(bannerSize);
                if (hObj instanceof Integer) hDp = Math.max(50, (Integer) hObj);
            } catch (Throwable ignored) {}
            sUnityBannerHeightPx = Math.max((int) Math.ceil(hDp * dm.density), (int) Math.ceil(54f * dm.density));

            Constructor<?> ctor;
            try {
                ctor = bannerCls.getConstructor(Activity.class, String.class, sizeCls);
            } catch (NoSuchMethodException nsme) {
                ctor = bannerCls.getConstructor(Context.class, String.class, sizeCls);
            }
            View bannerView = (View) ctor.newInstance(activity, sUnityBannerPlacement, bannerSize);

            Object listener = createCallbackProxy(listenerCls, (name, args) -> {
                if ("onBannerLoaded".equals(name)) {
                    MAIN_HANDLER.post(() -> {
                        if (epoch != sActivityEpoch) return;
                        sUnityBannerLoading = false;
                        sUnityBannerLoaded = !sBannerLoaded;
                        sUnityBannerRetryAttempt = 0;
                        if (sBannerLoaded) {
                            destroyUnityBannerViewOnly();
                            return;
                        }
                        syncBannerContainersOnUiThread();
                        if (sUnityBannerContainer != null) {
                            sUnityBannerContainer.post(() -> {
                                if (epoch != sActivityEpoch) return;
                                if (sUnityBannerView != null && sUnityBannerView.getHeight() > 0) {
                                    sUnityBannerHeightPx = Math.max(sUnityBannerHeightPx, sUnityBannerView.getHeight());
                                }
                                notifyBannerHeightToUnity();
                            });
                        } else {
                            notifyBannerHeightToUnity();
                        }
                    });
                } else if ("onBannerShown".equals(name)) {
                    MAIN_HANDLER.post(() -> emitImpressionToUnity("unity_ads:banner"));
                } else if ("onBannerFailedToLoad".equals(name)) {
                    String errMsg = "banner_failed";
                    if (args != null && args.length >= 2 && args[1] != null) {
                        try {
                            Field f = args[1].getClass().getField("errorMessage");
                            errMsg = String.valueOf(f.get(args[1]));
                        } catch (Throwable ignored) {}
                    }
                    final String finalErr = errMsg;
                    MAIN_HANDLER.post(() -> {
                        Log.w(TAG, "Unity Banner load failed: " + finalErr);
                        emitDiagnosticToUnity("unity_banner_load_fail:" + finalErr);
                        destroyUnityBannerViewOnly();
                        syncBannerContainersOnUiThread();
                        notifyBannerHeightToUnity();
                        if (epoch == sActivityEpoch && !sBannerLoaded && sBannerShouldBeVisible
                                && sUnityBannerRetryAttempt < RETRY_BACKOFF_MS.length && isActivityAlive(sActivity)) {
                            long delay = RETRY_BACKOFF_MS[sUnityBannerRetryAttempt++];
                            MAIN_HANDLER.postDelayed(() -> {
                                if (epoch == sActivityEpoch && isActivityAlive(sActivity) && !sBannerLoaded && sBannerShouldBeVisible && !sUnityBannerLoaded) {
                                    preloadUnityBannerIfEligible(sActivity);
                                }
                            }, delay);
                        }
                    });
                }
            });

            bannerCls.getMethod("setListener", listenerCls).invoke(bannerView, listener);

            if (sUnityBannerContainer == null) {
                sUnityBannerContainer = new FrameLayout(activity);
                sUnityBannerContainer.setBackgroundColor(Color.parseColor("#081432"));
                sUnityBannerContainer.setOnApplyWindowInsetsListener((v, insets) -> {
                    int topInset;
                    int bottomInset;
                    if (Build.VERSION.SDK_INT >= 30) {
                        topInset = insets.getInsets(WindowInsets.Type.statusBars() | WindowInsets.Type.displayCutout()).top;
                        bottomInset = insets.getInsets(WindowInsets.Type.navigationBars() | WindowInsets.Type.displayCutout()).bottom;
                    } else {
                        topInset = insets.getSystemWindowInsetTop();
                        bottomInset = insets.getSystemWindowInsetBottom();
                    }
                    sUnityTopInsetPx = Math.max(0, topInset);
                    sUnityBottomInsetPx = Math.max(0, bottomInset);
                    int pt = sBannerAtTop ? sUnityTopInsetPx : 0;
                    int pb = sBannerAtTop ? 0 : sUnityBottomInsetPx;
                    if (v.getPaddingTop() != pt || v.getPaddingBottom() != pb) {
                        v.setPadding(0, pt, 0, pb);
                        if (sBannerShouldBeVisible && !sBannerLoaded && sUnityBannerLoaded) {
                            v.post(EssAdMobBridge::notifyBannerHeightToUnity);
                        }
                    }
                    return insets;
                });
                sUnityBannerContainer.addOnLayoutChangeListener((v, l, t, r, b, ol, ot, or2, ob) -> {
                    int newH = b - t;
                    int oldH = ob - ot;
                    if (newH == oldH) return;
                    if (sUnityBannerView != null && sUnityBannerView.getHeight() > 0) {
                        sUnityBannerHeightPx = Math.max(sUnityBannerHeightPx, sUnityBannerView.getHeight());
                    }
                    if (sBannerShouldBeVisible && !sBannerLoaded && sUnityBannerLoaded) {
                        notifyBannerHeightToUnity();
                    }
                });
                FrameLayout.LayoutParams lp = new FrameLayout.LayoutParams(
                        ViewGroup.LayoutParams.MATCH_PARENT,
                        ViewGroup.LayoutParams.WRAP_CONTENT,
                        (sBannerAtTop ? Gravity.TOP : Gravity.BOTTOM) | Gravity.CENTER_HORIZONTAL
                );
                sUnityBannerContainer.setVisibility(View.GONE);
                activity.addContentView(sUnityBannerContainer, lp);
                sUnityBannerContainer.requestApplyInsets();
            } else {
                sUnityBannerContainer.removeAllViews();
            }

            sUnityBannerView = bannerView;
            sUnityBannerContainer.addView(bannerView, new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.WRAP_CONTENT,
                    ViewGroup.LayoutParams.WRAP_CONTENT,
                    Gravity.CENTER
            ));
            bannerCls.getMethod("load").invoke(bannerView);
        } catch (Throwable t) {
            sUnityBannerLoading = false;
            Log.w(TAG, "Unity Banner preload warning: " + t.getMessage());
        }
    }
}
