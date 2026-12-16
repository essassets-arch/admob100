package com.emperorsmartsolutions.carromclash;

import android.app.Activity;
import android.content.Context;
import android.os.Bundle;
import android.util.Log;

import com.google.firebase.analytics.FirebaseAnalytics;

import org.json.JSONObject;

import java.util.Iterator;

/**
 * Policy-Safe Native Firebase Google Analytics Bridge for Carrom Clash (Android).
 * - Initializes FirebaseAnalytics cleanly from Application context.
 * - Parses flat JSON telemetry parameters into Android Bundles without PII.
 * - Guards every call with null checks and Throwable catches so missing Play
 *   Services or restricted OEM devices can never interrupt gameplay.
 */
public final class CarromFirebaseAnalyticsBridge {
    private static final String TAG = "CarromFirebaseAnalytics";
    private static volatile FirebaseAnalytics sAnalytics;

    private CarromFirebaseAnalyticsBridge() {}

    private static FirebaseAnalytics resolveInstance(final Activity activity) {
        if (activity == null) {
            return sAnalytics;
        }
        if (sAnalytics == null) {
            synchronized (CarromFirebaseAnalyticsBridge.class) {
                if (sAnalytics == null) {
                    Context appCtx = activity.getApplicationContext();
                    sAnalytics = FirebaseAnalytics.getInstance(appCtx != null ? appCtx : activity);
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
        try {
            FirebaseAnalytics fa = resolveInstance(activity);
            if (fa != null) {
                fa.setAnalyticsCollectionEnabled(true);
            }
        } catch (Throwable t) {
            Log.w(TAG, "initialize warning: " + t.getMessage());
        }
    }

    public static void setUserId(final Activity activity, final String userId) {
        try {
            if (userId == null || userId.trim().isEmpty()) return;
            FirebaseAnalytics fa = resolveInstance(activity);
            if (fa != null) {
                fa.setUserId(clamp(userId, 64));
            }
        } catch (Throwable t) {
            Log.w(TAG, "setUserId warning: " + t.getMessage());
        }
    }

    public static void setUserProperty(final Activity activity, final String name, final String value) {
        try {
            if (name == null || name.trim().isEmpty() || value == null) return;
            FirebaseAnalytics fa = resolveInstance(activity);
            if (fa != null) {
                fa.setUserProperty(clamp(name, 24), clamp(value, 36));
            }
        } catch (Throwable t) {
            Log.w(TAG, "setUserProperty warning: " + t.getMessage());
        }
    }

    public static void logEvent(final Activity activity, final String eventName, final String paramsJson) {
        try {
            if (eventName == null || eventName.trim().isEmpty()) return;
            FirebaseAnalytics fa = resolveInstance(activity);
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

            fa.logEvent(clamp(eventName, 40), bundle);
        } catch (Throwable t) {
            Log.w(TAG, "logEvent warning: " + t.getMessage());
        }
    }
}
