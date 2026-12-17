package com.emperorsmartsolutions.carromclash;

import android.app.Activity;
import android.os.CancellationSignal;
import android.util.Log;

import androidx.annotation.NonNull;
import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;

import com.google.android.libraries.identity.googleid.GetGoogleIdOption;
import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;
import com.unity3d.player.UnityPlayer;

import java.util.concurrent.Executor;
import java.util.concurrent.Executors;
import java.util.concurrent.atomic.AtomicBoolean;

/**
 * Native Android Google Credential Manager Bridge for Carrom Clash.
 * - Single-flight guarded so duplicate taps never spawn competing sheets or spurious browser fallbacks.
 * - Defensively guarded with Activity lifecycle & Throwable catches.
 */
public final class CarromGoogleAuthBridge {
    private static final String TAG = "CarromGoogleAuth";
    private static final Executor CALLBACK_EXECUTOR = Executors.newSingleThreadExecutor();
    private static final AtomicBoolean IN_FLIGHT = new AtomicBoolean(false);
    private static CancellationSignal sActiveCancellation;

    private CarromGoogleAuthBridge() {}

    private static boolean isActivityAlive(final Activity activity) {
        return activity != null && !activity.isFinishing() && !activity.isDestroyed();
    }

    public static void cancelInFlight() {
        CancellationSignal sig = sActiveCancellation;
        sActiveCancellation = null;
        if (sig != null) {
            try { sig.cancel(); } catch (Throwable ignored) {}
        }
        IN_FLIGHT.set(false);
    }

    public static void signInAuto(
            final Activity activity,
            final String webClientId,
            final String callbackGameObject
    ) {
        performSignIn(activity, webClientId, callbackGameObject, true);
    }

    public static void signInExplicit(
            final Activity activity,
            final String webClientId,
            final String callbackGameObject
    ) {
        performSignIn(activity, webClientId, callbackGameObject, false);
    }

    private static void performSignIn(
            final Activity activity,
            final String webClientId,
            final String callbackGameObject,
            final boolean isAutoLaunch
    ) {
        final String target = (callbackGameObject != null && !callbackGameObject.isEmpty())
                ? callbackGameObject
                : "CarromClashApp";

        if (!isActivityAlive(activity) || webClientId == null || webClientId.trim().isEmpty()) {
            sendError(target, isAutoLaunch ? "AUTO_SKIPPED" : "MISSING_CLIENT_ID");
            return;
        }

        if (!IN_FLIGHT.compareAndSet(false, true)) {
            Log.i(TAG, "Ignoring duplicate Google signIn call while previous credential request is active.");
            return;
        }

        activity.runOnUiThread(() -> {
            try {
                if (!isActivityAlive(activity)) {
                    IN_FLIGHT.set(false);
                    sendError(target, "ACTIVITY_DESTROYED");
                    return;
                }

                final CredentialManager credentialManager = CredentialManager.create(activity);
                final GetCredentialRequest request;

                if (isAutoLaunch) {
                    GetGoogleIdOption googleIdOption = new GetGoogleIdOption.Builder()
                            .setFilterByAuthorizedAccounts(false)
                            .setServerClientId(webClientId.trim())
                            .setAutoSelectEnabled(true)
                            .build();
                    request = new GetCredentialRequest.Builder()
                            .addCredentialOption(googleIdOption)
                            .build();
                } else {
                    GetSignInWithGoogleOption signInOption = new GetSignInWithGoogleOption.Builder(webClientId.trim())
                            .build();
                    request = new GetCredentialRequest.Builder()
                            .addCredentialOption(signInOption)
                            .build();
                }

                final CancellationSignal signal = new CancellationSignal();
                sActiveCancellation = signal;

                credentialManager.getCredentialAsync(
                        activity,
                        request,
                        signal,
                        CALLBACK_EXECUTOR,
                        new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                            @Override
                            public void onResult(GetCredentialResponse result) {
                                sActiveCancellation = null;
                                IN_FLIGHT.set(false);
                                try {
                                    Credential credential = result.getCredential();
                                    if (credential instanceof CustomCredential
                                            && GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(credential.getType())) {
                                        GoogleIdTokenCredential googleIdCred = GoogleIdTokenCredential.createFrom(credential.getData());
                                        String idToken = googleIdCred.getIdToken();
                                        if (idToken != null && !idToken.isEmpty()) {
                                            UnityPlayer.UnitySendMessage(target, "OnNativeGoogleIdToken", idToken);
                                            return;
                                        }
                                    }
                                    sendError(target, isAutoLaunch ? "AUTO_UNEXPECTED_CRED" : "UNEXPECTED_CREDENTIAL");
                                } catch (Throwable t) {
                                    Log.w(TAG, "Credential parse warning: " + t.getMessage());
                                    sendError(target, isAutoLaunch ? "AUTO_PARSE_ERR" : "PARSE_ERROR");
                                }
                            }

                            @Override
                            public void onError(@NonNull GetCredentialException e) {
                                sActiveCancellation = null;
                                IN_FLIGHT.set(false);
                                Log.i(TAG, "Google CredentialManager info: " + e.getType() + " - " + e.getMessage());
                                if (e instanceof GetCredentialCancellationException) {
                                    sendError(target, "CANCELED");
                                } else {
                                    sendError(target, isAutoLaunch ? "AUTO_NO_CREDENTIAL" : ("CRED_ERR:" + e.getType()));
                                }
                            }
                        }
                );
            } catch (Throwable t) {
                sActiveCancellation = null;
                IN_FLIGHT.set(false);
                Log.w(TAG, "Google CredentialManager init warning: " + t.getMessage());
                sendError(target, isAutoLaunch ? "AUTO_UNAVAILABLE" : "UNAVAILABLE");
            }
        });
    }

    private static void sendError(final String target, final String reason) {
        try {
            UnityPlayer.UnitySendMessage(target, "OnNativeGoogleAuthError", reason != null ? reason : "ERROR");
        } catch (Throwable ignored) {}
    }
}
