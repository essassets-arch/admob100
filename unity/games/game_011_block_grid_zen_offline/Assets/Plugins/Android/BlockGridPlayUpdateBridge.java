package com.emperorsmartsolutions.block_grid_zen_offline;

import android.app.Activity;
import android.content.Context;
import android.content.Intent;
import android.net.Uri;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.util.Log;

import com.google.android.gms.tasks.Task;
import com.google.android.play.core.appupdate.AppUpdateInfo;
import com.google.android.play.core.appupdate.AppUpdateManager;
import com.google.android.play.core.appupdate.AppUpdateManagerFactory;
import com.google.android.play.core.appupdate.AppUpdateOptions;
import com.google.android.play.core.install.model.AppUpdateType;
import com.google.android.play.core.install.model.UpdateAvailability;
import com.unity3d.player.UnityPlayer;

import org.json.JSONObject;

/**
 * Native Google Play In-App Updates + Store Redirect + Clean App Exit Bridge for Block Grid Zen.
 * - Detects newer Play Store versions via AppUpdateManager (UPDATE_AVAILABLE / DEVELOPER_TRIGGERED_UPDATE_IN_PROGRESS).
 * - Starts Play Store's Immediate Update flow when available, automatically falling back to launching
 *   Google Play Store directly (`market://details?id=...` -> `https://play.google.com/store/apps/details?id=...`).
 * - Exits the Android app cleanly (`finishAndRemoveTask()`) when the player chooses Cancel / Exit.
 */
public final class BlockGridPlayUpdateBridge {
    private static final String TAG = "BlockGridPlayUpdate";
    private static final int REQUEST_CODE_IMMEDIATE_UPDATE = 49011;
    private static final Handler MAIN_HANDLER = new Handler(Looper.getMainLooper());

    private static volatile AppUpdateManager sUpdateManager;
    private static volatile AppUpdateInfo sLatestUpdateInfo;
    private static volatile String sCallbackObject = "BlockGridMandatoryUpdate";

    private BlockGridPlayUpdateBridge() {}

    public static void checkForUpdate(final String callbackGameObjectName) {
        if (callbackGameObjectName != null && !callbackGameObjectName.trim().isEmpty()) {
            sCallbackObject = callbackGameObjectName.trim();
        }
        final Activity activity = getCurrentActivitySafe();
        if (!isActivityAlive(activity)) {
            emitCheckResult(false, 0, false, false);
            return;
        }
        final Context appCtx = activity.getApplicationContext();
        activity.runOnUiThread(() -> {
            try {
                AppUpdateManager manager = AppUpdateManagerFactory.create(appCtx);
                sUpdateManager = manager;
                Task<AppUpdateInfo> task = manager.getAppUpdateInfo();
                task.addOnSuccessListener(info -> {
                    if (info == null) {
                        sLatestUpdateInfo = null;
                        emitCheckResult(false, 0, false, false);
                        return;
                    }
                    sLatestUpdateInfo = info;
                    int availability = info.updateAvailability();
                    boolean inProgress = availability == UpdateAvailability.DEVELOPER_TRIGGERED_UPDATE_IN_PROGRESS;
                    boolean updateAvailable = availability == UpdateAvailability.UPDATE_AVAILABLE || inProgress;
                    int availableVersionCode = updateAvailable ? info.availableVersionCode() : 0;
                    boolean immediateAllowed = updateAvailable && info.isUpdateTypeAllowed(AppUpdateType.IMMEDIATE);
                    Log.i(TAG, "Play update check: available=" + updateAvailable
                            + " code=" + availableVersionCode
                            + " immediate=" + immediateAllowed
                            + " inProgress=" + inProgress);
                    emitCheckResult(updateAvailable, availableVersionCode, immediateAllowed, inProgress);
                });
                task.addOnFailureListener(err -> {
                    Log.w(TAG, "Play update check skipped/unavailable: " + (err != null ? err.getMessage() : "unknown"));
                    sLatestUpdateInfo = null;
                    emitCheckResult(false, 0, false, false);
                });
            } catch (Throwable t) {
                Log.w(TAG, "checkForUpdate warning: " + t.getMessage());
                sLatestUpdateInfo = null;
                emitCheckResult(false, 0, false, false);
            }
        });
    }

    /**
     * Triggered when the player taps UPDATE NOW on the mandatory update popup.
     * Attempts Google Play's Immediate In-App Update flow first; if unavailable or rejected by Play Core,
     * redirects directly to the Google Play Store app listing.
     */
    public static void startImmediateUpdateOrOpenPlayStore(final String packageName) {
        final Activity activity = getCurrentActivitySafe();
        if (!isActivityAlive(activity)) return;
        final String resolvedPkg = (packageName != null && !packageName.trim().isEmpty())
                ? packageName.trim()
                : activity.getPackageName();

        activity.runOnUiThread(() -> {
            if (!isActivityAlive(activity)) return;
            boolean launchedImmediate = false;
            try {
                AppUpdateManager manager = sUpdateManager;
                AppUpdateInfo info = sLatestUpdateInfo;
                if (manager != null && info != null) {
                    int availability = info.updateAvailability();
                    boolean canStartImmediate =
                            (availability == UpdateAvailability.UPDATE_AVAILABLE
                                    || availability == UpdateAvailability.DEVELOPER_TRIGGERED_UPDATE_IN_PROGRESS)
                                    && info.isUpdateTypeAllowed(AppUpdateType.IMMEDIATE);
                    if (canStartImmediate) {
                        AppUpdateOptions options = AppUpdateOptions.newBuilder(AppUpdateType.IMMEDIATE).build();
                        launchedImmediate = manager.startUpdateFlowForResult(
                                info,
                                activity,
                                options,
                                REQUEST_CODE_IMMEDIATE_UPDATE
                        );
                        if (launchedImmediate) {
                            Log.i(TAG, "Launched Google Play Immediate update flow.");
                        }
                    }
                }
            } catch (Throwable t) {
                Log.w(TAG, "Immediate update flow fallback to Play Store redirect: " + t.getMessage());
                launchedImmediate = false;
            }

            if (!launchedImmediate) {
                openPlayStoreListingOnUiThread(activity, resolvedPkg);
            }
        });
    }

    public static void openPlayStoreListing(final String packageName) {
        final Activity activity = getCurrentActivitySafe();
        if (!isActivityAlive(activity)) return;
        final String resolvedPkg = (packageName != null && !packageName.trim().isEmpty())
                ? packageName.trim()
                : activity.getPackageName();
        activity.runOnUiThread(() -> {
            if (!isActivityAlive(activity)) return;
            openPlayStoreListingOnUiThread(activity, resolvedPkg);
        });
    }

    private static void openPlayStoreListingOnUiThread(final Activity activity, final String packageName) {
        try {
            Intent marketIntent = new Intent(Intent.ACTION_VIEW, Uri.parse("market://details?id=" + packageName));
            marketIntent.setPackage("com.android.vending");
            marketIntent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            activity.startActivity(marketIntent);
            Log.i(TAG, "Redirected player to Google Play Store app for " + packageName);
            return;
        } catch (Throwable ignored) {
        }

        try {
            Intent genericMarket = new Intent(Intent.ACTION_VIEW, Uri.parse("market://details?id=" + packageName));
            genericMarket.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            activity.startActivity(genericMarket);
            return;
        } catch (Throwable ignored) {
        }

        try {
            Intent webIntent = new Intent(
                    Intent.ACTION_VIEW,
                    Uri.parse("https://play.google.com/store/apps/details?id=" + packageName)
            );
            webIntent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            activity.startActivity(webIntent);
        } catch (Throwable t) {
            Log.w(TAG, "Failed to open Play Store listing: " + t.getMessage());
        }
    }

    /**
     * Triggered when the player taps CANCEL / EXIT on the mandatory update popup.
     * Cleanly finishes and removes the task so an outdated version cannot continue running.
     */
    public static void exitApplicationCleanly() {
        final Activity activity = getCurrentActivitySafe();
        if (activity != null) {
            activity.runOnUiThread(() -> {
                try {
                    if (Build.VERSION.SDK_INT >= 21) {
                        activity.finishAndRemoveTask();
                    } else {
                        activity.finish();
                    }
                } catch (Throwable ignored) {
                    try { activity.finish(); } catch (Throwable ignored2) {}
                }
                MAIN_HANDLER.postDelayed(() -> {
                    try {
                        android.os.Process.killProcess(android.os.Process.myPid());
                    } catch (Throwable ignored) {
                    }
                    System.exit(0);
                }, 120L);
            });
        } else {
            System.exit(0);
        }
    }

    private static void emitCheckResult(
            final boolean updateAvailable,
            final int availableVersionCode,
            final boolean immediateAllowed,
            final boolean inProgress
    ) {
        try {
            JSONObject obj = new JSONObject();
            obj.put("updateAvailable", updateAvailable);
            obj.put("availableVersionCode", availableVersionCode);
            obj.put("immediateAllowed", immediateAllowed);
            obj.put("inProgress", inProgress);
            UnityPlayer.UnitySendMessage(sCallbackObject, "OnNativePlayUpdateCheckResult", obj.toString());
        } catch (Throwable t) {
            Log.w(TAG, "emitCheckResult warning: " + t.getMessage());
        }
    }

    private static Activity getCurrentActivitySafe() {
        try {
            return UnityPlayer.currentActivity;
        } catch (Throwable ignored) {
            return null;
        }
    }

    private static boolean isActivityAlive(final Activity activity) {
        return activity != null && !activity.isFinishing() && !activity.isDestroyed();
    }
}
