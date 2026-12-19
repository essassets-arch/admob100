package com.emperorsmartsolutions.carrom;

import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Handler;
import android.os.Looper;
import com.google.android.play.core.appupdate.AppUpdateInfo;
import com.google.android.play.core.appupdate.AppUpdateManager;
import com.google.android.play.core.appupdate.AppUpdateManagerFactory;
import com.google.android.play.core.appupdate.AppUpdateOptions;
import com.google.android.play.core.install.model.AppUpdateType;
import com.google.android.play.core.install.model.UpdateAvailability;
import com.unity3d.player.UnityPlayer;

/**
 * Native Google Play In-App Updates (IMMEDIATE) + Store Fallback & Clean Exit bridge for Carrom Clash.
 * Always dispatches UnitySendMessage callbacks on Android's main Looper and never blocks UI threads.
 */
public final class CarromAppUpdateBridge {
    private static final int REQUEST_CODE_APP_UPDATE = 4918;
    private static final Handler MAIN_HANDLER = new Handler(Looper.getMainLooper());

    private CarromAppUpdateBridge() {}

    public static void checkForPlayUpdate(final String unityObjectName) {
        MAIN_HANDLER.post(new Runnable() {
            @Override
            public void run() {
                try {
                    final Activity activity = UnityPlayer.currentActivity;
                    if (activity == null || activity.isFinishing() || activity.isDestroyed()) {
                        sendResult(unityObjectName, "OnPlayUpdateAvailabilityResult", "NONE");
                        return;
                    }
                    final AppUpdateManager mgr = AppUpdateManagerFactory.create(activity.getApplicationContext());
                    mgr.getAppUpdateInfo()
                        .addOnSuccessListener(info -> {
                            int avail = info.updateAvailability();
                            boolean hasUpdate = avail == UpdateAvailability.UPDATE_AVAILABLE
                                || avail == UpdateAvailability.DEVELOPER_TRIGGERED_UPDATE_IN_PROGRESS;
                            boolean immediateAllowed = info.isUpdateTypeAllowed(AppUpdateType.IMMEDIATE);
                            if (hasUpdate) {
                                int verCode = info.availableVersionCode();
                                sendResult(
                                    unityObjectName,
                                    "OnPlayUpdateAvailabilityResult",
                                    "AVAILABLE:" + verCode + ":" + (immediateAllowed ? "1" : "0")
                                );
                            } else {
                                sendResult(unityObjectName, "OnPlayUpdateAvailabilityResult", "NONE");
                            }
                        })
                        .addOnFailureListener(err -> {
                            String msg = err != null && err.getMessage() != null ? err.getMessage() : "check_failed";
                            sendResult(unityObjectName, "OnPlayUpdateAvailabilityResult", "ERROR:" + msg);
                        });
                } catch (Throwable t) {
                    String msg = t.getMessage() != null ? t.getMessage() : "bridge_exception";
                    sendResult(unityObjectName, "OnPlayUpdateAvailabilityResult", "ERROR:" + msg);
                }
            }
        });
    }

    public static void startImmediateUpdateOrOpenPlayStore(final String unityObjectName, final String fallbackWebUrl) {
        MAIN_HANDLER.post(new Runnable() {
            @Override
            public void run() {
                try {
                    final Activity activity = UnityPlayer.currentActivity;
                    if (activity == null || activity.isFinishing() || activity.isDestroyed()) {
                        sendResult(unityObjectName, "OnPlayUpdateStoreFallback", fallbackWebUrl != null ? fallbackWebUrl : "");
                        return;
                    }
                    final AppUpdateManager mgr = AppUpdateManagerFactory.create(activity.getApplicationContext());
                    mgr.getAppUpdateInfo()
                        .addOnSuccessListener(info -> {
                            MAIN_HANDLER.post(new Runnable() {
                                @Override
                                public void run() {
                                    Activity cur = UnityPlayer.currentActivity;
                                    if (cur == null || cur.isFinishing() || cur.isDestroyed()) {
                                        cur = activity;
                                    }
                                    int avail = info.updateAvailability();
                                    boolean hasUpdate = avail == UpdateAvailability.UPDATE_AVAILABLE
                                        || avail == UpdateAvailability.DEVELOPER_TRIGGERED_UPDATE_IN_PROGRESS;
                                    if (hasUpdate && info.isUpdateTypeAllowed(AppUpdateType.IMMEDIATE)) {
                                        try {
                                            boolean started = mgr.startUpdateFlowForResult(
                                                info,
                                                cur,
                                                AppUpdateOptions.newBuilder(AppUpdateType.IMMEDIATE).build(),
                                                REQUEST_CODE_APP_UPDATE
                                            );
                                            if (started) {
                                                return;
                                            }
                                        } catch (Throwable ignored) {
                                            // Fall through directly to Play Store app listing below.
                                        }
                                    }
                                    openPlayStoreListing(cur, unityObjectName, fallbackWebUrl);
                                }
                            });
                        })
                        .addOnFailureListener(err -> MAIN_HANDLER.post(new Runnable() {
                            @Override
                            public void run() {
                                openPlayStoreListing(activity, unityObjectName, fallbackWebUrl);
                            }
                        }));
                } catch (Throwable t) {
                    Activity activity = UnityPlayer.currentActivity;
                    if (activity != null) {
                        openPlayStoreListing(activity, unityObjectName, fallbackWebUrl);
                    } else {
                        sendResult(unityObjectName, "OnPlayUpdateStoreFallback", fallbackWebUrl != null ? fallbackWebUrl : "");
                    }
                }
            }
        });
    }

    public static void exitApplicationCleanly() {
        MAIN_HANDLER.post(new Runnable() {
            @Override
            public void run() {
                try {
                    Activity activity = UnityPlayer.currentActivity;
                    if (activity != null && !activity.isFinishing()) {
                        try {
                            activity.finishAndRemoveTask();
                        } catch (Throwable ignored) {
                            activity.finish();
                        }
                    }
                } catch (Throwable ignored) {
                }
            }
        });
    }

    private static void openPlayStoreListing(Activity activity, String unityObjectName, String fallbackWebUrl) {
        String pkg = activity.getPackageName();
        String marketUri = "market://details?id=" + pkg;
        String webUri = (fallbackWebUrl != null && fallbackWebUrl.trim().length() > 0)
            ? fallbackWebUrl.trim()
            : ("https://play.google.com/store/apps/details?id=" + pkg);

        try {
            Intent vendingIntent = new Intent(Intent.ACTION_VIEW, Uri.parse(marketUri));
            vendingIntent.setPackage("com.android.vending");
            vendingIntent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            activity.startActivity(vendingIntent);
            return;
        } catch (Throwable ignored) {
        }

        try {
            Intent marketIntent = new Intent(Intent.ACTION_VIEW, Uri.parse(marketUri));
            marketIntent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            activity.startActivity(marketIntent);
            return;
        } catch (Throwable ignored) {
        }

        try {
            Intent webIntent = new Intent(Intent.ACTION_VIEW, Uri.parse(webUri));
            webIntent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            activity.startActivity(webIntent);
            return;
        } catch (Throwable ignored) {
        }

        sendResult(unityObjectName, "OnPlayUpdateStoreFallback", webUri);
    }

    private static void sendResult(final String unityObjectName, final String methodName, final String message) {
        if (unityObjectName == null || unityObjectName.isEmpty()) return;
        MAIN_HANDLER.post(new Runnable() {
            @Override
            public void run() {
                try {
                    UnityPlayer.UnitySendMessage(unityObjectName, methodName, message != null ? message : "");
                } catch (Throwable ignored) {
                }
            }
        });
    }
}
