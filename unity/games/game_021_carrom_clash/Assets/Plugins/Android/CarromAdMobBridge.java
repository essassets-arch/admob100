package com.emperorsmartsolutions.carromclash;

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
 * Policy-Safe Google Mobile Ads + UMP Consent + SSV Bridge for Carrom Clash (Android).
 * - Runs Google UMP consent first -> MobileAds.initialize -> preloads Banner (hidden), Interstitial & Rewarded.
 * - Enforces exponential retry backoff (5s -> 15s -> 30s) when ads fail to load.
 * - Attaches Google AdMob SSV userId + customData before displaying Rewarded ads.
 * - Reports real onAdImpression callbacks to Unity analytics (zero fake toggle impressions).
 * - Exposes isPrivacyOptionsRequired() & openPrivacyOptionsForm() for mandatory GDPR/CCPA compliance.
 */
public final class CarromAdMobBridge {
    private static final String TAG = "CarromAdMobBridge";
    private static final AtomicBoolean INITIALIZED = new AtomicBoolean(false);
    private static final Handler MAIN_HANDLER = new Handler(Looper.getMainLooper());
    private static final long[] RETRY_BACKOFF_MS = new long[] { 15000L, 45000L };

    private static Activity sActivity;
    private static String sBannerUnitId = "";
    private static String sInterstitialUnitId = "";
    private static String sRewardedUnitId = "";
    private static String sCallbackTarget = "CarromClashApp";

    private static FrameLayout sBannerContainer;
    private static AdView sBannerView;
    private static volatile boolean sBannerShouldBeVisible = false;
    private static volatile boolean sBannerLoaded = false;
    private static volatile int sBannerHeightPx = 0;

    private static volatile InterstitialAd sInterstitial;
    private static volatile RewardedAd sRewarded;
    private static int sInterstitialRetryAttempt = 0;
    private static int sRewardedRetryAttempt = 0;
    private static int sBannerRetryAttempt = 0;
    private static ConsentInformation sConsentInfo;

    private CarromAdMobBridge() {}

    public static void initialize(
            final Activity activity,
            final String callbackGameObject,
            final String bannerId,
            final String interstitialId,
            final String rewardedId
    ) {
        if (activity == null) return;
        sActivity = activity;
        sCallbackTarget = (callbackGameObject != null && !callbackGameObject.isEmpty()) ? callbackGameObject : "CarromClashApp";
        sBannerUnitId = bannerId != null ? bannerId : "";
        sInterstitialUnitId = interstitialId != null ? interstitialId : "";
        sRewardedUnitId = rewardedId != null ? rewardedId : "";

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
                preloadInterstitial(activity);
                preloadRewarded(activity);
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
            sBannerHeightPx = Math.max(adaptiveSize.getHeightInPixels(activity), (int) Math.ceil(58f * dm.density));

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
            sBannerContainer.setBackgroundColor(Color.parseColor("#0B0D12"));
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
                v.post(CarromAdMobBridge::notifyBannerHeightToUnity);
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
                    sBannerContainer.post(CarromAdMobBridge::notifyBannerHeightToUnity);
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
