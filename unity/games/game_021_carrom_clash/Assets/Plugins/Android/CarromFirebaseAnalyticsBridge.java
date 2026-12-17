package com.emperorsmartsolutions.carromclash;

import android.app.Activity;
import android.content.Context;
import android.os.Bundle;
import android.util.Log;

import com.google.firebase.analytics.FirebaseAnalytics;

import org.json.JSONObject;

import java.util.Iterator;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/**
 * Policy-Safe Native Firebase Google Analytics Bridge for Carrom Clash (Android).
 * - Offloads FirebaseAnalytics singleton acquisition, JSON parsing, and event logging
 *   onto a dedicated background daemon executor so UnityMain never stalls on JNI/Binder IPC.
 */
public final class CarromFirebaseAnalyticsBridge {
    private static final String TAG = "CarromFirebaseAnalytics";
    private static final ExecutorService EXECUTOR = Executors.newSingleThreadExecutor(r -> {
        Thread t = new Thread(r, "ess-firebase-analytics");
        t.setDaemon(true);
        return t;
    });
    private static volatile FirebaseAnalytics sAnalytics;

    private CarromFirebaseAnalyticsBridge() {}

    private static FirebaseAnalytics resolveInstance(final Context context) {
        if (context == null) {
            return sAnalytics;
        }
        if (sAnalytics == null) {
            synchronized (CarromFirebaseAnalyticsBridge.class) {
                if (sAnalytics == null) {
                    Context appCtx = context.getApplicationContext();
                    sAnalytics = FirebaseAnalytics.getInstance(appCtx != null ? appCtx : context);
                }
            }
        }
        return sAnalytics;
    }

    private static String clamp(final String value, final int maxLen) {
        if (value == null) return "";
        String trimmed = value.trim();
        return trimmed.length() <= maxLen ? trimmed : trimmed.substring(0, maxLen);
    }

    public static void initialize(final Activity activity) {
        final Context ctx = activity != null ? activity.getApplicationContext() : null;
        if (ctx == null && activity == null) return;
        final Context safeCtx = ctx != null ? ctx : activity;
        EXECUTOR.execute(() -> {
            try {
                FirebaseAnalytics fa = resolveInstance(safeCtx);
                if (fa != null) {
                    fa.setAnalyticsCollectionEnabled(true);
                }
            } catch (Throwable t) {
                Log.w(TAG, "initialize warning: " + t.getMessage());
            }
        });
    }

    public static void setUserId(final Activity activity, final String userId) {
        if (userId == null || userId.trim().isEmpty()) return;
        final Context safeCtx = activity != null && activity.getApplicationContext() != null ? activity.getApplicationContext() : activity;
        final String clampedId = clamp(userId, 64);
        EXECUTOR.execute(() -> {
            try {
                FirebaseAnalytics fa = resolveInstance(safeCtx);
                if (fa != null) {
                    fa.setUserId(clampedId);
                }
            } catch (Throwable t) {
                Log.w(TAG, "setUserId warning: " + t.getMessage());
            }
        });
    }

    public static void setUserProperty(final Activity activity, final String name, final String value) {
        if (name == null || name.trim().isEmpty() || value == null) return;
        final Context safeCtx = activity != null && activity.getApplicationContext() != null ? activity.getApplicationContext() : activity;
        final String clampedName = clamp(name, 24);
        final String clampedVal = clamp(value, 36);
        EXECUTOR.execute(() -> {
            try {
                FirebaseAnalytics fa = resolveInstance(safeCtx);
                if (fa != null) {
                    fa.setUserProperty(clampedName, clampedVal);
                }
            } catch (Throwable t) {
                Log.w(TAG, "setUserProperty warning: " + t.getMessage());
            }
        });
    }

    public static void logEvent(final Activity activity, final String eventName, final String paramsJson) {
        if (eventName == null || eventName.trim().isEmpty()) return;
        final Context safeCtx = activity != null && activity.getApplicationContext() != null ? activity.getApplicationContext() : activity;
        final String clampedName = clamp(eventName, 40);
        EXECUTOR.execute(() -> {
            try {
                FirebaseAnalytics fa = resolveInstance(safeCtx);
                if (fa == null) return;

                Bundle bundle = null;
                if (paramsJson != null && !paramsJson.trim().isEmpty()) {
                    JSONObject json = new JSONObject(paramsJson);
                    bundle = new Bundle();
                    Iterator<String> keys = json.keys();
                    int count = 0;
                    while (keys.hasNext() && count < 25) {
                        String rawKey = keys.next();
                        String key = clamp(rawKey, 40);
                        if (key.isEmpty() || json.isNull(rawKey)) continue;

                        Object val = json.get(rawKey);
                        if (val instanceof Number) {
                            if (val instanceof Double || val instanceof Float) {
                                bundle.putDouble(key, ((Number) val).doubleValue());
                            } else {
                                bundle.putLong(key, ((Number) val).longValue());
                            }
                        } else if (val instanceof Boolean) {
                            bundle.putLong(key, ((Boolean) val) ? 1L : 0L);
                        } else {
                            bundle.putString(key, clamp(String.valueOf(val), 100));
                        }
                        count++;
                    }
                }

                fa.logEvent(clampedName, bundle);
            } catch (Throwable t) {
                Log.w(TAG, "logEvent warning: " + t.getMessage());
            }
        });
    }
}
