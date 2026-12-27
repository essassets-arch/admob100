package com.emperorsmartsolutions.core;

import android.app.Activity;
import android.app.Application;
import android.content.Context;
import android.content.SharedPreferences;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.text.TextUtils;
import android.util.DisplayMetrics;
import android.util.Log;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowInsets;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;

import androidx.annotation.NonNull;

import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdListener;
import com.google.android.gms.ads.AdLoader;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.AdSize;
import com.google.android.gms.ads.AdView;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.VideoOptions;
import com.google.android.gms.ads.appopen.AppOpenAd;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.google.android.gms.ads.nativead.MediaView;
import com.google.android.gms.ads.nativead.NativeAd;
import com.google.android.gms.ads.nativead.NativeAdOptions;
import com.google.android.gms.ads.nativead.NativeAdView;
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
    private static final long NATIVE_AD_TTL_MS = 55L * 60L * 1000L;

    private static Activity sActivity;
    private static String sTrackedActivityClassName = "";
    private static int sActivityEpoch = 0;

    private static String sBannerUnitId = "";
    private static String sInterstitialUnitId = "";
    private static String sRewardedUnitId = "";
    private static String sAppOpenUnitId = "";
    private static String sNativeUnitId = "";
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
    private static volatile NativeAd sPreloadedNativeAd;
    private static volatile NativeAd sDisplayedNativeAd;
    private static volatile boolean sInterstitialLoading = false;
    private static volatile boolean sInterstitialInFlight = false;
    private static volatile boolean sRewardedLoading = false;
    private static volatile boolean sAppOpenLoading = false;
    private static volatile boolean sNativeAdLoading = false;
    private static volatile boolean sNativeAdOverlayVisible = false;
    private static volatile boolean sNativeCloseUnlocked = false;
    private static FrameLayout sNativeOverlayRoot;
    private static TextView sNativeCloseBtn;
    private static ScrollView sNativeAdScrollContainer;
    private static NativeAdView sNativeAdView;
    private static Runnable sNativeCountdownRunnable;
    private static int sNativeOverlaySessionSeq = 0;
    private static long sAppOpenLoadedAtMs = 0L;
    private static long sNativeAdLoadedAtMs = 0L;
    private static int sInterstitialRetryAttempt = 0;
    private static int sRewardedRetryAttempt = 0;
    private static int sBannerRetryAttempt = 0;
    private static int sAppOpenRetryAttempt = 0;
    private static int sNativeAdRetryAttempt = 0;
    private static long sLastBannerAttemptMs = 0L;
    private static long sLastInterstitialAttemptMs = 0L;
    private static long sLastRewardedAttemptMs = 0L;
    private static long sLastAppOpenAttemptMs = 0L;
    private static long sLastNativeAdAttemptMs = 0L;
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
                        if (sNativeAdOverlayVisible && sNativeOverlayRoot != null) {
                            try {
                                sNativeOverlayRoot.bringToFront();
                                sNativeOverlayRoot.requestFocus();
                            } catch (Throwable ignored) {}
                        } else {
                            if (sBannerShouldBeVisible && !sBannerLoaded && !sUnityBannerLoaded) {
                                setBannerVisible(true);
                            }
                            if (INITIALIZED.get() && sPreloadedNativeAd == null && !sNativeUnitId.isEmpty()) {
                                preloadNativeAd(sActivity);
                            }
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
                        boolean hadNativeOverlay = sNativeAdOverlayVisible;
                        boolean hadInterstitial = sInterstitialInFlight;
                        sInterstitialInFlight = false;
                        destroyAllNativeAdsLocked();
                        destroyAdMobBannerLocked();
                        destroyUnityBannerContainerLocked();
                        sLastReportedBannerPx = -1;
                        sActivity = null;
                        if (hadNativeOverlay) {
                            emitNativeAdOverlayClosed("activity_destroyed");
                        }
                        if (hadInterstitial) {
                            emitInterstitialClosed(false);
                        }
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

    private static void emitInterstitialClosed(final boolean shown) {
        sInterstitialInFlight = false;
        try {
            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeInterstitialClosed", shown ? "1" : "0");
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
        sBannerTopInsetPx = 0;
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
        sUnityTopInsetPx = 0;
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
                        preloadNativeAd(activity);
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
                preloadNativeAd(activity);
                emitOnNativeAdsReady();
            });
        }
    }

    private static void notifyBannerHeightToUnity() {
        try {
            int reported = 0;
            if (sBannerShouldBeVisible && !sNativeAdOverlayVisible) {
                int maxCompactPx = Integer.MAX_VALUE;
                if (isActivityAlive(sActivity)) {
                    DisplayMetrics dm = sActivity.getResources().getDisplayMetrics();
                    maxCompactPx = Math.max(50, (int) Math.ceil(54f * dm.density));
                }
                if (sBannerLoaded) {
                    int contentPx = sBannerHeightPx;
                    if (sBannerView != null && sBannerView.getHeight() > 0) {
                        contentPx = Math.max(contentPx, sBannerView.getHeight());
                    }
                    reported = Math.min(contentPx, maxCompactPx);
                } else if (sUnityBannerLoaded) {
                    int contentPx = sUnityBannerHeightPx;
                    if (sUnityBannerView != null && sUnityBannerView.getHeight() > 0) {
                        contentPx = Math.max(contentPx, sUnityBannerView.getHeight());
                    }
                    reported = Math.min(contentPx, maxCompactPx);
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
        boolean layoutChanged = false;
        ViewGroup.LayoutParams rawLp = container.getLayoutParams();
        if (rawLp instanceof FrameLayout.LayoutParams) {
            FrameLayout.LayoutParams flp = (FrameLayout.LayoutParams) rawLp;
            int desiredGravity = (sBannerAtTop ? Gravity.TOP : Gravity.BOTTOM) | Gravity.CENTER_HORIZONTAL;
            if (flp.gravity != desiredGravity) {
                flp.gravity = desiredGravity;
                container.setLayoutParams(flp);
                layoutChanged = true;
            }
        }
        int pt = sBannerAtTop ? Math.max(0, topInsetPx) : 0;
        int pb = sBannerAtTop ? 0 : Math.max(0, bottomInsetPx);
        if (container.getPaddingTop() != pt || container.getPaddingBottom() != pb) {
            container.setPadding(0, pt, 0, pb);
            layoutChanged = true;
        }
        if (layoutChanged) {
            container.requestApplyInsets();
            container.requestLayout();
            container.invalidate();
        }
    }

    public static void setBannerAtTop(final boolean top) {
        sBannerAtTop = top;
        if (!isActivityAlive(sActivity)) return;
        sActivity.runOnUiThread(() -> {
            if (!isActivityAlive(sActivity)) return;
            applyBannerContainerPosition(sBannerContainer, sBannerTopInsetPx, sBannerBottomInsetPx);
            applyBannerContainerPosition(sUnityBannerContainer, sUnityTopInsetPx, sUnityBottomInsetPx);
            syncBannerContainersOnUiThread();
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
        boolean showAdMob = !sNativeAdOverlayVisible && sBannerShouldBeVisible && sBannerLoaded && sBannerContainer != null;
        boolean showUnity = !sNativeAdOverlayVisible && sBannerShouldBeVisible && !sBannerLoaded && sUnityBannerLoaded && sUnityBannerContainer != null;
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
            // Strictly compact 320x50dp standard banner (matches iOS GADAdSizeBanner & Unity 320x50 fallback)
            AdSize bannerSize = AdSize.BANNER;
            final int bannerWidthPx = Math.max(bannerSize.getWidthInPixels(activity), (int) Math.ceil(320f * dm.density));
            final int fixedHeightPx = Math.max(bannerSize.getHeightInPixels(activity), (int) Math.ceil(50f * dm.density));
            final int maxCompactHeightPx = (int) Math.ceil(54f * dm.density);
            sBannerHeightPx = fixedHeightPx;
            sBannerLoading = true;
            sLastBannerAttemptMs = System.currentTimeMillis();

            sBannerView = new AdView(activity);
            sBannerView.setAdUnitId(sBannerUnitId);
            sBannerView.setAdSize(bannerSize);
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
                                sBannerHeightPx = Math.min(Math.max(fixedHeightPx, sBannerView.getHeight()), maxCompactHeightPx);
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
                    sBannerHeightPx = Math.min(Math.max(fixedHeightPx, sBannerView.getHeight()), maxCompactHeightPx);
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
                    bannerWidthPx,
                    fixedHeightPx,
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

    public static String getDiagnosticSummaryJson() {
        return "{\"adsStarted\":" + INITIALIZED.get()
                + ",\"hasUnitySdk\":" + isUnityAdsSdkPresent()
                + ",\"unityInit\":" + sUnityInitialized
                + ",\"bannerAtTop\":" + sBannerAtTop
                + ",\"bannerShouldShow\":" + sBannerShouldBeVisible
                + ",\"gmaBanner\":" + sBannerLoaded
                + ",\"unityBanner\":" + sUnityBannerLoaded
                + ",\"gmaInter\":" + (sInterstitial != null)
                + ",\"unityInter\":" + sUnityInterstitialReady
                + ",\"gmaRew\":" + (sRewarded != null)
                + ",\"unityRew\":" + sUnityRewardedReady
                + ",\"gmaAppOpen\":" + isAppOpenReady()
                + ",\"gmaNative\":" + (sPreloadedNativeAd != null)
                + ",\"nativeLoading\":" + sNativeAdLoading
                + ",\"nativeOverlay\":" + sNativeAdOverlayVisible
                + "}";
    }

    private static void preloadInterstitial(final Activity activity) {
        if (!isActivityAlive(activity) || sInterstitialUnitId.isEmpty() || sInterstitial != null) return;
        long now = System.currentTimeMillis();
        if (sInterstitialLoading && (now - sLastInterstitialAttemptMs) < 20000L) return;
        try {
            final int epoch = sActivityEpoch;
            sInterstitialLoading = true;
            sLastInterstitialAttemptMs = now;
            InterstitialAd.load(
                    activity,
                    sInterstitialUnitId,
                    new AdRequest.Builder().build(),
                    new InterstitialAdLoadCallback() {
                        @Override
                        public void onAdLoaded(@NonNull InterstitialAd ad) {
                            sInterstitialLoading = false;
                            sInterstitial = ad;
                            sInterstitialRetryAttempt = 0;
                        }

                        @Override
                        public void onAdFailedToLoad(@NonNull LoadAdError err) {
                            sInterstitialLoading = false;
                            sInterstitial = null;
                            Log.w(TAG, "Interstitial load failed: " + err.getMessage());
                            emitDiagnosticToUnity("gma_interstitial_load_fail:" + err.getCode() + ":" + err.getMessage());
                            if (isActivityAlive(sActivity)) {
                                preloadUnityInterstitial(sActivity);
                            }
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
            sInterstitialLoading = false;
            Log.w(TAG, "Interstitial preload warning: " + t.getMessage());
        }
    }

    public static boolean isInterstitialReady() {
        return sInterstitial != null || sUnityInterstitialReady;
    }

    public static boolean isAdMobInterstitialReady() {
        return sInterstitial != null;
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
        showInterstitialWithFallbackOption(true);
    }

    public static void showInterstitialWithFallbackOption(final boolean allowUnityFallback) {
        if (sInterstitialInFlight) {
            Log.w(TAG, "Ignoring duplicate showInterstitialWithFallbackOption while interstitial is already active.");
            return;
        }
        if (!isActivityAlive(sActivity) || sNativeAdOverlayVisible || sRewardedInFlight) {
            emitInterstitialClosed(false);
            return;
        }
        sInterstitialInFlight = true;
        if (sInterstitial == null) {
            if (!allowUnityFallback || !showUnityInterstitialFallback()) {
                emitInterstitialClosed(false);
            }
            sActivity.runOnUiThread(() -> {
                if (!isActivityAlive(sActivity)) return;
                if (allowUnityFallback) maybeRetryUnityAdsInit(sActivity);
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
                    emitInterstitialClosed(false);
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
                        emitInterstitialClosed(true);
                        preloadInterstitial(sActivity);
                    }

                    @Override
                    public void onAdFailedToShowFullScreenContent(@NonNull AdError adError) {
                        Log.w(TAG, "AdMob interstitial show failed (" + adError.getMessage() + ")");
                        preloadInterstitial(sActivity);
                        if (!allowUnityFallback || !showUnityInterstitialFallback()) {
                            emitInterstitialClosed(false);
                        }
                    }
                });
                ad.show(sActivity);
            } catch (Throwable t) {
                Log.w(TAG, "showInterstitial warning: " + t.getMessage());
                preloadInterstitial(sActivity);
                if (!allowUnityFallback || !showUnityInterstitialFallback()) {
                    emitInterstitialClosed(false);
                }
            }
        });
    }

    private static void preloadRewarded(final Activity activity) {
        if (!isActivityAlive(activity) || sRewardedUnitId.isEmpty() || sRewarded != null) return;
        long now = System.currentTimeMillis();
        if (sRewardedLoading && (now - sLastRewardedAttemptMs) < 20000L) return;
        try {
            final int epoch = sActivityEpoch;
            sRewardedLoading = true;
            sLastRewardedAttemptMs = now;
            RewardedAd.load(
                    activity,
                    sRewardedUnitId,
                    new AdRequest.Builder().build(),
                    new RewardedAdLoadCallback() {
                        @Override
                        public void onAdLoaded(@NonNull RewardedAd ad) {
                            sRewardedLoading = false;
                            sRewarded = ad;
                            sRewardedRetryAttempt = 0;
                        }

                        @Override
                        public void onAdFailedToLoad(@NonNull LoadAdError err) {
                            sRewardedLoading = false;
                            sRewarded = null;
                            Log.w(TAG, "Rewarded load failed: " + err.getMessage());
                            emitDiagnosticToUnity("gma_rewarded_load_fail:" + err.getCode() + ":" + err.getMessage());
                            if (isActivityAlive(sActivity)) {
                                preloadUnityRewarded(sActivity);
                            }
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
            sRewardedLoading = false;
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
        if (!isActivityAlive(sActivity) || sNativeAdOverlayVisible || sInterstitialInFlight) {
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
        long now = System.currentTimeMillis();
        if (sAppOpenLoading && (now - sLastAppOpenAttemptMs) < 20000L) return;
        try {
            final int epoch = sActivityEpoch;
            sAppOpenLoading = true;
            sLastAppOpenAttemptMs = now;
            AppOpenAd.load(
                    activity,
                    sAppOpenUnitId,
                    new AdRequest.Builder().build(),
                    new AppOpenAd.AppOpenAdLoadCallback() {
                        @Override
                        public void onAdLoaded(@NonNull AppOpenAd ad) {
                            sAppOpenLoading = false;
                            sAppOpen = ad;
                            sAppOpenLoadedAtMs = System.currentTimeMillis();
                            sAppOpenRetryAttempt = 0;
                        }

                        @Override
                        public void onAdFailedToLoad(@NonNull LoadAdError err) {
                            sAppOpenLoading = false;
                            sAppOpen = null;
                            Log.w(TAG, "AppOpen load failed: " + err.getMessage());
                            emitDiagnosticToUnity("gma_app_open_load_fail:" + err.getCode() + ":" + err.getMessage());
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
            sAppOpenLoading = false;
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
        if (sRewardedInFlight || sInterstitialInFlight || sNativeAdOverlayVisible) return;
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

    // ==================== GOOGLE ADMOB NATIVE ADVANCED FULL-SCREEN OVERLAY ====================

    public static void configureNativeAdUnitId(final String nativeUnitId) {
        final String nextNative = nativeUnitId != null ? nativeUnitId.trim() : "";
        if (!isActivityAlive(sActivity)) {
            sNativeUnitId = nextNative;
            return;
        }
        sActivity.runOnUiThread(() -> {
            if (!isActivityAlive(sActivity)) return;
            boolean changed = !nextNative.equals(sNativeUnitId);
            sNativeUnitId = nextNative;
            if (!INITIALIZED.get()) return;
            if (changed) {
                destroyPreloadedNativeAdLocked();
                sNativeAdLoading = false;
                sNativeAdRetryAttempt = 0;
                sLastNativeAdAttemptMs = 0L;
            }
            if (!sNativeUnitId.isEmpty() && sPreloadedNativeAd == null) {
                preloadNativeAd(sActivity);
            }
        });
    }

    public static boolean isNativeAdReady() {
        if (sPreloadedNativeAd == null) return false;
        if (sNativeAdLoadedAtMs > 0L && (System.currentTimeMillis() - sNativeAdLoadedAtMs) >= NATIVE_AD_TTL_MS) {
            if (isActivityAlive(sActivity)) {
                sActivity.runOnUiThread(() -> {
                    if (sPreloadedNativeAd != null && sNativeAdLoadedAtMs > 0L
                            && (System.currentTimeMillis() - sNativeAdLoadedAtMs) >= NATIVE_AD_TTL_MS) {
                        destroyPreloadedNativeAdLocked();
                        if (isActivityAlive(sActivity)) preloadNativeAd(sActivity);
                    }
                });
            }
            return false;
        }
        return true;
    }

    public static boolean isNativeAdOverlayVisible() {
        return sNativeAdOverlayVisible;
    }

    public static boolean isNativeAdLoading() {
        long now = System.currentTimeMillis();
        return sNativeAdLoading && (now - sLastNativeAdAttemptMs) < 20000L;
    }

    public static void warmUpNativeAd() {
        if (!isActivityAlive(sActivity) || !INITIALIZED.get() || sNativeUnitId.isEmpty()) return;
        sActivity.runOnUiThread(() -> {
            if (!isActivityAlive(sActivity)) return;
            if (sPreloadedNativeAd != null) {
                if (sNativeAdLoadedAtMs > 0L && (System.currentTimeMillis() - sNativeAdLoadedAtMs) >= NATIVE_AD_TTL_MS) {
                    destroyPreloadedNativeAdLocked();
                } else {
                    return;
                }
            }
            long now = System.currentTimeMillis();
            if ((now - sLastNativeAdAttemptMs) >= 15000L) {
                sNativeAdRetryAttempt = 0;
            }
            if (sNativeAdLoading && (now - sLastNativeAdAttemptMs) < 20000L) return;
            preloadNativeAd(sActivity);
        });
    }

    public static boolean showNativeAdOverlay(final int countdownSec) {
        if (!isActivityAlive(sActivity) || !INITIALIZED.get() || sNativeUnitId.isEmpty()) {
            return false;
        }
        if (sRewardedInFlight || sInterstitialInFlight) {
            return false;
        }
        if (sNativeAdOverlayVisible) {
            return true;
        }
        // Only open the full-screen Native Ad overlay when a fresh, non-expired NativeAd is ready (never show an empty or expired ad screen).
        if (!isNativeAdReady()) {
            warmUpNativeAd();
            return false;
        }
        final int safeCountdown = Math.max(1, Math.min(5, countdownSec));
        sNativeAdOverlayVisible = true;
        sNativeCloseUnlocked = false;
        sActivity.runOnUiThread(() -> {
            if (!isActivityAlive(sActivity) || sPreloadedNativeAd == null) {
                sNativeAdOverlayVisible = false;
                sNativeCloseUnlocked = false;
                emitNativeAdOverlayClosed("no_fill");
                return;
            }
            presentNativeAdOverlayOnUiThread(sActivity, safeCountdown);
        });
        return true;
    }

    public static void dismissNativeAdOverlay() {
        if (!isActivityAlive(sActivity)) {
            sNativeAdOverlayVisible = false;
            return;
        }
        sActivity.runOnUiThread(() -> dismissNativeAdOverlayInternal("api_dismissed", false));
    }

    private static void emitNativeAdOverlayClosed(final String reason) {
        try {
            UnityPlayer.UnitySendMessage(sCallbackTarget, "OnNativeAdOverlayClosed", reason != null ? reason : "closed");
        } catch (Throwable t) {
            Log.w(TAG, "emitNativeAdOverlayClosed failed: " + t.getMessage());
        }
    }

    private static void destroyPreloadedNativeAdLocked() {
        if (sPreloadedNativeAd != null) {
            try { sPreloadedNativeAd.destroy(); } catch (Throwable ignored) {}
            sPreloadedNativeAd = null;
        }
        sNativeAdLoadedAtMs = 0L;
    }

    private static void destroyDisplayedNativeAdLocked() {
        if (sNativeAdView != null) {
            try { sNativeAdView.destroy(); } catch (Throwable ignored) {}
            sNativeAdView = null;
        }
        if (sDisplayedNativeAd != null) {
            try { sDisplayedNativeAd.destroy(); } catch (Throwable ignored) {}
            sDisplayedNativeAd = null;
        }
    }

    private static void destroyAllNativeAdsLocked() {
        if (sNativeCountdownRunnable != null) {
            MAIN_HANDLER.removeCallbacks(sNativeCountdownRunnable);
            sNativeCountdownRunnable = null;
        }
        sNativeOverlaySessionSeq++;
        destroyDisplayedNativeAdLocked();
        destroyPreloadedNativeAdLocked();
        if (sNativeOverlayRoot != null) {
            try {
                ViewGroup parent = (ViewGroup) sNativeOverlayRoot.getParent();
                if (parent != null) parent.removeView(sNativeOverlayRoot);
                sNativeOverlayRoot.removeAllViews();
            } catch (Throwable ignored) {}
            sNativeOverlayRoot = null;
        }
        sNativeCloseBtn = null;
        sNativeAdScrollContainer = null;
        sNativeAdOverlayVisible = false;
        sNativeCloseUnlocked = false;
        sNativeAdLoading = false;
    }

    private static void preloadNativeAd(final Activity activity) {
        if (!isActivityAlive(activity) || sNativeUnitId.isEmpty() || sPreloadedNativeAd != null) return;
        long now = System.currentTimeMillis();
        if (sNativeAdLoading && (now - sLastNativeAdAttemptMs) < 20000L) return;
        try {
            final int epoch = sActivityEpoch;
            final String requestedUnitId = sNativeUnitId;
            sNativeAdLoading = true;
            sLastNativeAdAttemptMs = now;

            NativeAdOptions adOptions = new NativeAdOptions.Builder()
                    .setAdChoicesPlacement(NativeAdOptions.ADCHOICES_TOP_LEFT)
                    .setMediaAspectRatio(NativeAdOptions.NATIVE_MEDIA_ASPECT_RATIO_ANY)
                    .setVideoOptions(new VideoOptions.Builder().setStartMuted(true).build())
                    .build();

            AdLoader loader = new AdLoader.Builder(activity, requestedUnitId)
                    .forNativeAd(nativeAd -> MAIN_HANDLER.post(() -> {
                        if (epoch != sActivityEpoch || !isActivityAlive(sActivity) || !requestedUnitId.equals(sNativeUnitId)) {
                            try { nativeAd.destroy(); } catch (Throwable ignored) {}
                            return;
                        }
                        sNativeAdLoading = false;
                        sNativeAdRetryAttempt = 0;
                        destroyPreloadedNativeAdLocked();
                        sPreloadedNativeAd = nativeAd;
                        sNativeAdLoadedAtMs = System.currentTimeMillis();
                    }))
                    .withAdListener(new AdListener() {
                        @Override
                        public void onAdFailedToLoad(@NonNull LoadAdError loadAdError) {
                            MAIN_HANDLER.post(() -> {
                                sNativeAdLoading = false;
                                Log.w(TAG, "Native Advanced load failed: " + loadAdError.getMessage());
                                emitDiagnosticToUnity("gma_native_load_fail:" + loadAdError.getCode() + ":" + loadAdError.getMessage());
                                if (epoch == sActivityEpoch && sNativeAdRetryAttempt < RETRY_BACKOFF_MS.length && isActivityAlive(sActivity)) {
                                    long delay = RETRY_BACKOFF_MS[sNativeAdRetryAttempt++];
                                    MAIN_HANDLER.postDelayed(() -> {
                                        if (epoch == sActivityEpoch && isActivityAlive(sActivity) && sPreloadedNativeAd == null) {
                                            preloadNativeAd(sActivity);
                                        }
                                    }, delay);
                                }
                            });
                        }

                        @Override
                        public void onAdImpression() {
                            emitImpressionToUnity("native_advanced");
                        }
                    })
                    .withNativeAdOptions(adOptions)
                    .build();

            loader.loadAd(new AdRequest.Builder().build());
        } catch (Throwable t) {
            sNativeAdLoading = false;
            Log.w(TAG, "Native Advanced preload warning: " + t.getMessage());
            emitDiagnosticToUnity("gma_native_preload_err:" + t.getMessage());
        }
    }

    private static int dp(final Activity activity, final int dpVal) {
        float density = activity.getResources().getDisplayMetrics().density;
        return Math.round(dpVal * density);
    }

    private static GradientDrawable makeRoundedBg(int fillColor, int strokeColor, int strokePx, float radiusPx) {
        GradientDrawable d = new GradientDrawable();
        d.setShape(GradientDrawable.RECTANGLE);
        d.setColor(fillColor);
        d.setCornerRadius(radiusPx);
        if (strokePx > 0) {
            d.setStroke(strokePx, strokeColor);
        }
        return d;
    }

    private static void presentNativeAdOverlayOnUiThread(final Activity activity, final int countdownSec) {
        if (sNativeCountdownRunnable != null) {
            MAIN_HANDLER.removeCallbacks(sNativeCountdownRunnable);
            sNativeCountdownRunnable = null;
        }
        destroyDisplayedNativeAdLocked();
        if (sNativeOverlayRoot != null) {
            try {
                ViewGroup p = (ViewGroup) sNativeOverlayRoot.getParent();
                if (p != null) p.removeView(sNativeOverlayRoot);
                sNativeOverlayRoot.removeAllViews();
            } catch (Throwable ignored) {}
            sNativeOverlayRoot = null;
        }

        final NativeAd ad = sPreloadedNativeAd;
        if (ad == null) {
            sNativeAdOverlayVisible = false;
            sNativeCloseUnlocked = false;
            emitNativeAdOverlayClosed("no_fill");
            return;
        }
        sPreloadedNativeAd = null;
        sNativeAdLoadedAtMs = 0L;
        sDisplayedNativeAd = ad;
        sNativeCloseUnlocked = false;

        final int sessionSeq = ++sNativeOverlaySessionSeq;

        // Hide banners underneath while full-screen native overlay is active (AdMob anti-overlap hygiene)
        if (sBannerContainer != null) sBannerContainer.setVisibility(View.GONE);
        if (sUnityBannerContainer != null) sUnityBannerContainer.setVisibility(View.GONE);

        FrameLayout overlay = new FrameLayout(activity);
        overlay.setBackgroundColor(Color.parseColor("#F507122B"));
        overlay.setClickable(true);
        overlay.setFocusable(true);
        overlay.setFocusableInTouchMode(true);
        if (Build.VERSION.SDK_INT >= 21) overlay.setElevation(96f);
        overlay.setOnKeyListener((v, keyCode, event) -> {
            if (keyCode == android.view.KeyEvent.KEYCODE_BACK
                    && event != null
                    && event.getAction() == android.view.KeyEvent.ACTION_UP) {
                if (sNativeCloseUnlocked) {
                    dismissNativeAdOverlayInternal("user_closed", true);
                }
                return true;
            }
            return false;
        });
        overlay.setOnApplyWindowInsetsListener((v, insets) -> {
            int topInset;
            int bottomInset;
            int leftInset;
            int rightInset;
            if (Build.VERSION.SDK_INT >= 30) {
                android.graphics.Insets sys = insets.getInsets(WindowInsets.Type.statusBars() | WindowInsets.Type.navigationBars() | WindowInsets.Type.displayCutout());
                topInset = sys.top;
                bottomInset = sys.bottom;
                leftInset = sys.left;
                rightInset = sys.right;
            } else {
                topInset = insets.getSystemWindowInsetTop();
                bottomInset = insets.getSystemWindowInsetBottom();
                leftInset = insets.getSystemWindowInsetLeft();
                rightInset = insets.getSystemWindowInsetRight();
            }
            int padH = dp(activity, 18);
            int padV = dp(activity, 14);
            v.setPadding(leftInset + padH, topInset + padV, rightInset + padH, bottomInset + padV);
            return insets;
        });

        LinearLayout contentCol = new LinearLayout(activity);
        contentCol.setOrientation(LinearLayout.VERTICAL);
        contentCol.setGravity(Gravity.CENTER_HORIZONTAL);
        overlay.addView(contentCol, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.MATCH_PARENT
        ));

        // 1. TOP HEADER BAR — STRICTLY OUTSIDE NativeAdView's clickable hierarchy!
        // Shows 3 -> 2 -> 1 countdown (disabled) then unlocks into clickable Close (X) button.
        LinearLayout headerBar = new LinearLayout(activity);
        headerBar.setOrientation(LinearLayout.HORIZONTAL);
        headerBar.setGravity(Gravity.CENTER_VERTICAL);
        LinearLayout.LayoutParams headerLp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.WRAP_CONTENT
        );
        headerLp.bottomMargin = dp(activity, 18);
        contentCol.addView(headerBar, headerLp);

        TextView statusTxt = new TextView(activity);
        statusTxt.setText("SPONSORED");
        statusTxt.setTextColor(Color.parseColor("#B8C9EC"));
        statusTxt.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13f);
        statusTxt.setTypeface(Typeface.DEFAULT_BOLD);
        headerBar.addView(statusTxt, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));

        final int closeSize = dp(activity, 44);
        TextView closeBtn = new TextView(activity);
        closeBtn.setText(String.valueOf(countdownSec));
        closeBtn.setContentDescription("Close ad");
        closeBtn.setTextColor(Color.parseColor("#F5C542"));
        closeBtn.setTextSize(TypedValue.COMPLEX_UNIT_SP, 18f);
        closeBtn.setTypeface(Typeface.DEFAULT_BOLD);
        closeBtn.setGravity(Gravity.CENTER);
        closeBtn.setBackground(makeRoundedBg(Color.parseColor("#10204A"), Color.parseColor("#6E82B0"), dp(activity, 2), closeSize / 2f));
        closeBtn.setEnabled(false);
        closeBtn.setClickable(false);
        closeBtn.setFocusable(false);
        closeBtn.setOnClickListener(v -> {
            if (sNativeCloseUnlocked) {
                dismissNativeAdOverlayInternal("user_closed", true);
            }
        });
        headerBar.addView(closeBtn, new LinearLayout.LayoutParams(closeSize, closeSize));

        // 2. CENTER STAGE — displays the real Native Advanced Ad IMMEDIATELY below the separate header bar!
        FrameLayout centerStage = new FrameLayout(activity);
        contentCol.addView(centerStage, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                0,
                1f
        ));

        ScrollView scroll = new ScrollView(activity);
        scroll.setFillViewport(false);
        centerStage.addView(scroll, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.WRAP_CONTENT,
                Gravity.CENTER
        ));

        try {
            NativeAdView adView = buildAndBindNativeAdView(activity, ad);
            sNativeAdView = adView;
            scroll.addView(adView, new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT,
                    ViewGroup.LayoutParams.WRAP_CONTENT
            ));
        } catch (Throwable t) {
            Log.w(TAG, "NativeAdView bind failed: " + t.getMessage());
            emitDiagnosticToUnity("gma_native_bind_err:" + t.getMessage());
            destroyDisplayedNativeAdLocked();
            sNativeAdOverlayVisible = false;
            sNativeCloseUnlocked = false;
            syncBannerContainersOnUiThread();
            emitNativeAdOverlayClosed("bind_error");
            return;
        }

        sNativeOverlayRoot = overlay;
        sNativeCloseBtn = closeBtn;
        sNativeAdScrollContainer = scroll;

        activity.addContentView(overlay, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.MATCH_PARENT
        ));
        overlay.requestApplyInsets();
        overlay.requestFocus();

        final int[] remaining = new int[] { countdownSec };
        sNativeCountdownRunnable = new Runnable() {
            @Override
            public void run() {
                if (sessionSeq != sNativeOverlaySessionSeq || !sNativeAdOverlayVisible || !isActivityAlive(sActivity)) {
                    return;
                }
                remaining[0]--;
                if (remaining[0] > 0) {
                    if (sNativeCloseBtn != null) {
                        sNativeCloseBtn.setText(String.valueOf(remaining[0]));
                    }
                    MAIN_HANDLER.postDelayed(this, 1000L);
                } else {
                    sNativeCountdownRunnable = null;
                    sNativeCloseUnlocked = true;
                    if (sNativeCloseBtn != null) {
                        sNativeCloseBtn.setText("X");
                        sNativeCloseBtn.setTextColor(Color.WHITE);
                        sNativeCloseBtn.setBackground(makeRoundedBg(Color.parseColor("#1D3263"), Color.parseColor("#E8C15A"), dp(sActivity, 2), closeSize / 2f));
                        sNativeCloseBtn.setEnabled(true);
                        sNativeCloseBtn.setClickable(true);
                        sNativeCloseBtn.setFocusable(true);
                    }
                }
            }
        };
        MAIN_HANDLER.postDelayed(sNativeCountdownRunnable, 1000L);
    }

    private static NativeAdView buildAndBindNativeAdView(final Activity activity, final NativeAd nativeAd) {
        NativeAdView adView = new NativeAdView(activity);
        adView.setBackground(makeRoundedBg(Color.parseColor("#10204A"), Color.parseColor("#C9A44C"), dp(activity, 2), dp(activity, 18)));
        int pad = dp(activity, 16);
        adView.setPadding(pad, pad, pad, pad);

        LinearLayout cardCol = new LinearLayout(activity);
        cardCol.setOrientation(LinearLayout.VERTICAL);
        adView.addView(cardCol, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.WRAP_CONTENT
        ));

        // Top attribution row: leave top-left corner clear for SDK ADCHOICES_TOP_LEFT + visible "Ad" badge
        LinearLayout attrRow = new LinearLayout(activity);
        attrRow.setOrientation(LinearLayout.HORIZONTAL);
        attrRow.setGravity(Gravity.CENTER_VERTICAL);
        LinearLayout.LayoutParams attrLp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.WRAP_CONTENT
        );
        attrLp.bottomMargin = dp(activity, 12);
        cardCol.addView(attrRow, attrLp);

        TextView adBadge = new TextView(activity);
        adBadge.setText("Ad");
        adBadge.setTextColor(Color.parseColor("#09132B"));
        adBadge.setTextSize(TypedValue.COMPLEX_UNIT_SP, 11f);
        adBadge.setTypeface(Typeface.DEFAULT_BOLD);
        adBadge.setPadding(dp(activity, 8), dp(activity, 2), dp(activity, 8), dp(activity, 2));
        adBadge.setBackground(makeRoundedBg(Color.parseColor("#F5C542"), 0, 0, dp(activity, 6)));
        LinearLayout.LayoutParams badgeLp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.WRAP_CONTENT,
                ViewGroup.LayoutParams.WRAP_CONTENT
        );
        badgeLp.leftMargin = dp(activity, 26); // Clear space for Google SDK AdChoices top-left icon
        attrRow.addView(adBadge, badgeLp);

        // Icon + Headline + Advertiser row
        LinearLayout topRow = new LinearLayout(activity);
        topRow.setOrientation(LinearLayout.HORIZONTAL);
        topRow.setGravity(Gravity.CENTER_VERTICAL);
        LinearLayout.LayoutParams topRowLp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.WRAP_CONTENT
        );
        topRowLp.bottomMargin = dp(activity, 12);
        cardCol.addView(topRow, topRowLp);

        ImageView iconView = new ImageView(activity);
        iconView.setScaleType(ImageView.ScaleType.CENTER_CROP);
        int iconSize = dp(activity, 48);
        LinearLayout.LayoutParams iconLp = new LinearLayout.LayoutParams(iconSize, iconSize);
        iconLp.rightMargin = dp(activity, 12);
        if (nativeAd.getIcon() != null && nativeAd.getIcon().getDrawable() != null) {
            iconView.setImageDrawable(nativeAd.getIcon().getDrawable());
            iconView.setVisibility(View.VISIBLE);
        } else {
            iconView.setVisibility(View.GONE);
        }
        topRow.addView(iconView, iconLp);
        adView.setIconView(iconView);

        LinearLayout titleCol = new LinearLayout(activity);
        titleCol.setOrientation(LinearLayout.VERTICAL);
        topRow.addView(titleCol, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));

        TextView headlineView = new TextView(activity);
        headlineView.setText(nativeAd.getHeadline() != null ? nativeAd.getHeadline() : "");
        headlineView.setTextColor(Color.WHITE);
        headlineView.setTextSize(TypedValue.COMPLEX_UNIT_SP, 17f);
        headlineView.setTypeface(Typeface.DEFAULT_BOLD);
        headlineView.setMaxLines(2);
        headlineView.setEllipsize(TextUtils.TruncateAt.END);
        titleCol.addView(headlineView, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.WRAP_CONTENT
        ));
        adView.setHeadlineView(headlineView);

        TextView advertiserView = new TextView(activity);
        String advText = nativeAd.getAdvertiser();
        if (advText != null && !advText.trim().isEmpty()) {
            advertiserView.setText(advText);
            advertiserView.setVisibility(View.VISIBLE);
        } else {
            advertiserView.setVisibility(View.GONE);
        }
        advertiserView.setTextColor(Color.parseColor("#9EB8E8"));
        advertiserView.setTextSize(TypedValue.COMPLEX_UNIT_SP, 12f);
        advertiserView.setMaxLines(1);
        advertiserView.setEllipsize(TextUtils.TruncateAt.END);
        titleCol.addView(advertiserView, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.WRAP_CONTENT
        ));
        adView.setAdvertiserView(advertiserView);

        // Mandatory MediaView for main image/video creative
        MediaView mediaView = new MediaView(activity);
        mediaView.setBackgroundColor(Color.parseColor("#081432"));
        LinearLayout.LayoutParams mediaLp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                dp(activity, 210)
        );
        mediaLp.bottomMargin = dp(activity, 12);
        cardCol.addView(mediaView, mediaLp);
        adView.setMediaView(mediaView);
        if (nativeAd.getMediaContent() != null) {
            mediaView.setMediaContent(nativeAd.getMediaContent());
        }

        // Body copy
        TextView bodyView = new TextView(activity);
        String bodyText = nativeAd.getBody();
        if (bodyText != null && !bodyText.trim().isEmpty()) {
            bodyView.setText(bodyText);
            bodyView.setVisibility(View.VISIBLE);
        } else {
            bodyView.setVisibility(View.GONE);
        }
        bodyView.setTextColor(Color.parseColor("#DCE6FF"));
        bodyView.setTextSize(TypedValue.COMPLEX_UNIT_SP, 14f);
        bodyView.setMaxLines(3);
        bodyView.setEllipsize(TextUtils.TruncateAt.END);
        LinearLayout.LayoutParams bodyLp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.WRAP_CONTENT
        );
        bodyLp.bottomMargin = dp(activity, 14);
        cardCol.addView(bodyView, bodyLp);
        adView.setBodyView(bodyView);

        // Call-To-Action button (bottom of card, far from top-right external Close X button)
        Button ctaBtn = new Button(activity);
        String ctaText = nativeAd.getCallToAction();
        if (ctaText != null && !ctaText.trim().isEmpty()) {
            ctaBtn.setText(ctaText);
            ctaBtn.setVisibility(View.VISIBLE);
        } else {
            ctaBtn.setVisibility(View.GONE);
        }
        ctaBtn.setTextColor(Color.WHITE);
        ctaBtn.setTextSize(TypedValue.COMPLEX_UNIT_SP, 15f);
        ctaBtn.setTypeface(Typeface.DEFAULT_BOLD);
        ctaBtn.setAllCaps(true);
        ctaBtn.setBackground(makeRoundedBg(Color.parseColor("#18B86A"), Color.parseColor("#0E7A45"), dp(activity, 2), dp(activity, 12)));
        cardCol.addView(ctaBtn, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                dp(activity, 48)
        ));
        adView.setCallToActionView(ctaBtn);

        adView.setNativeAd(nativeAd);
        return adView;
    }

    private static void dismissNativeAdOverlayInternal(final String reason, final boolean notifyUnity) {
        if (sNativeCountdownRunnable != null) {
            MAIN_HANDLER.removeCallbacks(sNativeCountdownRunnable);
            sNativeCountdownRunnable = null;
        }
        sNativeOverlaySessionSeq++;
        boolean wasVisible = sNativeAdOverlayVisible;
        sNativeAdOverlayVisible = false;
        sNativeCloseUnlocked = false;

        destroyDisplayedNativeAdLocked();

        if (sNativeOverlayRoot != null) {
            try {
                ViewGroup p = (ViewGroup) sNativeOverlayRoot.getParent();
                if (p != null) p.removeView(sNativeOverlayRoot);
                sNativeOverlayRoot.removeAllViews();
            } catch (Throwable ignored) {}
            sNativeOverlayRoot = null;
        }
        sNativeCloseBtn = null;
        sNativeAdScrollContainer = null;

        syncBannerContainersOnUiThread();
        if (isActivityAlive(sActivity) && sPreloadedNativeAd == null && !sNativeUnitId.isEmpty()) {
            preloadNativeAd(sActivity);
        }
        if (notifyUnity && wasVisible) {
            emitNativeAdOverlayClosed(reason);
        }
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
                        emitDiagnosticToUnity("unity_init_fail:" + msg);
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
        long now = System.currentTimeMillis();
        if (sUnityInterstitialLoading && (now - sLastUnityInterstitialAttemptMs) >= 20000L) {
            sUnityInterstitialLoading = false;
        }
        if (sUnityInterstitialReady || sUnityInterstitialLoading) return;
        try {
            final int epoch = sActivityEpoch;
            sUnityInterstitialLoading = true;
            sLastUnityInterstitialAttemptMs = now;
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
                    emitDiagnosticToUnity("unity_interstitial_load_fail:" + msg);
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
        long now = System.currentTimeMillis();
        if (sUnityRewardedLoading && (now - sLastUnityRewardedAttemptMs) >= 20000L) {
            sUnityRewardedLoading = false;
        }
        if (sUnityRewardedReady || sUnityRewardedLoading) return;
        try {
            final int epoch = sActivityEpoch;
            sUnityRewardedLoading = true;
            sLastUnityRewardedAttemptMs = now;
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
                    emitDiagnosticToUnity("unity_rewarded_load_fail:" + msg);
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
                    emitInterstitialClosed(false);
                    return;
                }
                Class<?> unityAdsCls = Class.forName("com.unity3d.ads.UnityAds");
                Class<?> showListenerCls = Class.forName("com.unity3d.ads.IUnityAdsShowListener");
                Object showListener = createCallbackProxy(showListenerCls, (name, args) -> {
                    if ("onUnityAdsShowStart".equals(name)) {
                        MAIN_HANDLER.post(() -> emitImpressionToUnity("unity_ads:interstitial"));
                    } else if ("onUnityAdsShowComplete".equals(name)) {
                        MAIN_HANDLER.post(() -> {
                            sUnityInterstitialRetryAttempt = 0;
                            emitInterstitialClosed(true);
                            preloadUnityInterstitial(sActivity);
                        });
                    } else if ("onUnityAdsShowFailure".equals(name)) {
                        MAIN_HANDLER.post(() -> {
                            sUnityInterstitialRetryAttempt = 0;
                            emitInterstitialClosed(false);
                            preloadUnityInterstitial(sActivity);
                        });
                    }
                });
                unityAdsCls.getMethod("show", Activity.class, String.class, showListenerCls)
                        .invoke(null, sActivity, sUnityInterstitialPlacement, showListener);
            } catch (Throwable t) {
                Log.w(TAG, "Unity Interstitial fallback show warning: " + t.getMessage());
                emitInterstitialClosed(false);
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
        long now = System.currentTimeMillis();
        if (sUnityBannerLoading && !sUnityBannerLoaded && (now - sLastUnityBannerAttemptMs) >= 15000L) {
            destroyUnityBannerViewOnly();
        }
        if (sBannerLoaded || sUnityBannerLoaded || sUnityBannerLoading || sUnityBannerView != null) return;
        try {
            final int epoch = sActivityEpoch;
            sUnityBannerLoading = true;
            sLastUnityBannerAttemptMs = now;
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
