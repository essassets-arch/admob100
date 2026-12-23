package com.emperorsmartsolutions.nonogramduelstudio;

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
 * Native Firebase Google Analytics bridge for InkClash: Nonogram Duel (Android).
 * - Uses the default FirebaseApp created from the per-game google-services.json
 *   (central project ess-multigame-notifications, app 1:403886749307:android:23ab97e7aa02b11c96d4de).
 * - Offloads FirebaseAnalytics acquisition, JSON parsing, and logging onto one background
 *   daemon executor so UnityMain never stalls on JNI/Binder IPC.
 * - Never receives PII: callers send only sanitized identifiers and numeric metrics.
 */
public final class InkClashFirebaseAnalyticsBridge {
    private static final String TAG = "InkClashFirebaseAnalytics";
    private static final ExecutorService EXECUTOR = Executors.newSingleThreadExecutor(r -> {
        Thread t = new Thread(r, "ess-firebase-analytics");
        t.setDaemon(true);
        return t;
    });
    private static volatile FirebaseAnalytics sAnalytics;

    private InkClashFirebaseAnalyticsBridge() {}

    private static Context safeContext(final Activity activity) {
        if (activity == null) return null;
        Context app = activity.getApplicationContext();
        return app != null ? app : activity;
    }

    private static FirebaseAnalytics resolveInstance(final Context context) {
        if (context == null) return sAnalytics;
        if (sAnalytics == null) {
            synchronized (InkClashFirebaseAnalyticsBridge.class) {
                if (sAnalytics == null) {
                    sAnalytics = FirebaseAnalytics.getInstance(context);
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
        final Context ctx = safeContext(activity);
        if (ctx == null) return;
        EXECUTOR.execute(() -> {
            try {
                FirebaseAnalytics fa = resolveInstance(ctx);
                if (fa != null) fa.setAnalyticsCollectionEnabled(true);
            } catch (Throwable t) {
                Log.w(TAG, "initialize warning: " + t.getMessage());
            }
        });
    }

    public static void setUserId(final Activity activity, final String userId) {
        if (userId == null || userId.trim().isEmpty()) return;
        final Context ctx = safeContext(activity);
        final String clampedId = clamp(userId, 64);
        EXECUTOR.execute(() -> {
            try {
                FirebaseAnalytics fa = resolveInstance(ctx);
                if (fa != null) fa.setUserId(clampedId);
            } catch (Throwable t) {
                Log.w(TAG, "setUserId warning: " + t.getMessage());
            }
        });
    }

    public static void setUserProperty(final Activity activity, final String name, final String value) {
        if (name == null || name.trim().isEmpty() || value == null) return;
        final Context ctx = safeContext(activity);
        final String clampedName = clamp(name, 24);
        final String clampedVal = clamp(value, 36);
        EXECUTOR.execute(() -> {
            try {
                FirebaseAnalytics fa = resolveInstance(ctx);
                if (fa != null) fa.setUserProperty(clampedName, clampedVal);
            } catch (Throwable t) {
                Log.w(TAG, "setUserProperty warning: " + t.getMessage());
            }
        });
    }

    public static void logEvent(final Activity activity, final String eventName, final String paramsJson) {
        if (eventName == null || eventName.trim().isEmpty()) return;
        final Context ctx = safeContext(activity);
        final String clampedName = clamp(eventName, 40);
        EXECUTOR.execute(() -> {
            try {
                FirebaseAnalytics fa = resolveInstance(ctx);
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
