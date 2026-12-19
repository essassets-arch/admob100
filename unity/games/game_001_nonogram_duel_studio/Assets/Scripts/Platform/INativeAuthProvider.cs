using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    public struct NativeAuthTokenResult
    {
        public bool Success;
        public string Provider;
        public string IdToken;
        public string DisplayName;
        public string ErrorMessage;
    }

    /// <summary>
    /// Cross-platform OAuth identity provider contract for InkClash (Apple Guideline 4.8 + Google Credential Manager).
    /// Dev fallback tokens (`dev-google:*` / `dev-apple:*`) are strictly stripped from Release binaries via preprocessor gating.
    /// </summary>
    public interface INativeAuthProvider
    {
        string ProviderLabel { get; }
        bool SupportsDevFallbackTokens { get; }
        void RequestGoogleIdToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete);
        void RequestAppleIdToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete);
        void RequestFacebookIdToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete);
        void RequestSnapchatAuthToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete);
    }

    public static class NativeAuthProviderFactory
    {
        public static INativeAuthProvider CreateDefault()
        {
#if INKCLASH_NATIVE_SDK || (UNITY_IOS && !UNITY_EDITOR)
            return new NativeGoogleAppleAuthBridge();
#elif DEVELOPMENT_BUILD || UNITY_EDITOR
            return new DevFallbackAuthProvider();
#else
            return new NativeGoogleAppleAuthBridge();
#endif
        }
    }

#if UNITY_IOS && !UNITY_EDITOR
    internal sealed class InkClashAppleSignInReceiver : MonoBehaviour
    {
        public const string ReceiverObjectName = "InkClashAppleSignInReceiver";
        private Action<NativeAuthTokenResult> _pendingCallback;
        private string _pendingDisplayName = "Emperor Pro";

        public static InkClashAppleSignInReceiver EnsureInstance()
        {
            var existing = FindFirstObjectByType<InkClashAppleSignInReceiver>();
            if (existing != null) return existing;
            var go = new GameObject(ReceiverObjectName);
            DontDestroyOnLoad(go);
            return go.AddComponent<InkClashAppleSignInReceiver>();
        }

        public void BeginSignIn(string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
            _pendingDisplayName = string.IsNullOrWhiteSpace(fallbackDisplayName) ? "Emperor Pro" : fallbackDisplayName.Trim();
            _pendingCallback = onComplete;
        }

        public void OnNativeAppleSignInToken(string idToken)
        {
            var cb = _pendingCallback;
            _pendingCallback = null;
            cb?.Invoke(new NativeAuthTokenResult
            {
                Success = !string.IsNullOrWhiteSpace(idToken),
                Provider = "apple",
                IdToken = idToken ?? string.Empty,
                DisplayName = _pendingDisplayName,
                ErrorMessage = string.IsNullOrWhiteSpace(idToken) ? "Apple Sign-In did not return a valid token." : string.Empty
            });
        }

        public void OnNativeAppleSignInError(string errorMessage)
        {
            var cb = _pendingCallback;
            _pendingCallback = null;
            cb?.Invoke(new NativeAuthTokenResult
            {
                Success = false,
                Provider = "apple",
                ErrorMessage = string.IsNullOrWhiteSpace(errorMessage) ? "Sign in with Apple was cancelled." : errorMessage
            });
        }
    }
#endif

#if DEVELOPMENT_BUILD || UNITY_EDITOR
    /// <summary>
    /// Local Development & Unity Editor OAuth helper.
    /// Strictly compiled ONLY under `DEVELOPMENT_BUILD || UNITY_EDITOR` — impossible to ship in Release store builds.
    /// </summary>
    public sealed class DevFallbackAuthProvider : INativeAuthProvider
    {
        public string ProviderLabel => "DevFallbackAuthProvider (Editor/Dev Only)";
        public bool SupportsDevFallbackTokens => true;

        public void RequestGoogleIdToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
            string cleanDev = string.IsNullOrWhiteSpace(deviceId) ? "dev-device" : deviceId.Trim();
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = true,
                Provider = "google",
                IdToken = $"dev-google:{cleanDev}",
                DisplayName = string.IsNullOrWhiteSpace(fallbackDisplayName) ? "Emperor Pro" : fallbackDisplayName
            });
        }

        public void RequestAppleIdToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
            string cleanDev = string.IsNullOrWhiteSpace(deviceId) ? "dev-device" : deviceId.Trim();
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = true,
                Provider = "apple",
                IdToken = $"dev-apple:{cleanDev}",
                DisplayName = string.IsNullOrWhiteSpace(fallbackDisplayName) ? "Emperor Pro" : fallbackDisplayName
            });
        }

        public void RequestFacebookIdToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
            string cleanDev = string.IsNullOrWhiteSpace(deviceId) ? "dev-device" : deviceId.Trim();
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = true,
                Provider = "facebook",
                IdToken = $"dev-facebook:{cleanDev}",
                DisplayName = string.IsNullOrWhiteSpace(fallbackDisplayName) ? "Emperor Pro" : fallbackDisplayName
            });
        }

        public void RequestSnapchatAuthToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
            string cleanDev = string.IsNullOrWhiteSpace(deviceId) ? "dev-device" : deviceId.Trim();
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = true,
                Provider = "snapchat",
                IdToken = $"dev-snapchat:{cleanDev}",
                DisplayName = string.IsNullOrWhiteSpace(fallbackDisplayName) ? "Emperor Pro" : fallbackDisplayName
            });
        }
    }
#endif

    /// <summary>
    /// Production Native OAuth Bridge for Android Credential Manager (Google Sign-In) & iOS Sign in with Apple
    /// (ASAuthorizationAppleIDProvider via InkClashIosAuthBridge.mm). Never mints `dev-*` tokens.
    /// </summary>
    public sealed class NativeGoogleAppleAuthBridge : INativeAuthProvider
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void InkClashIos_StartSignInWithApple(string unityCallbackObject);
#endif

        public string ProviderLabel => "NativeGoogleAppleAuthBridge";
        public bool SupportsDevFallbackTokens => false;

        public void RequestGoogleIdToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
#if INKCLASH_NATIVE_SDK && UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.inkclash.auth.GoogleCredentialBridge"))
                {
                    string token = bridge.CallStatic<string>("requestSignInBlocking");
                    if (!string.IsNullOrEmpty(token))
                    {
                        onComplete?.Invoke(new NativeAuthTokenResult
                        {
                            Success = true,
                            Provider = "google",
                            IdToken = token,
                            DisplayName = string.IsNullOrWhiteSpace(fallbackDisplayName) ? "Master Player" : fallbackDisplayName
                        });
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                onComplete?.Invoke(new NativeAuthTokenResult
                {
                    Success = false,
                    Provider = "google",
                    ErrorMessage = $"Sign-in unavailable: {ex.Message}"
                });
                return;
            }
#endif
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = false,
                Provider = "google",
                ErrorMessage = "Google Sign-In is currently unavailable on this device."
            });
        }

        public void RequestAppleIdToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
#if UNITY_IOS && !UNITY_EDITOR
            try
            {
                var receiver = InkClashAppleSignInReceiver.EnsureInstance();
                receiver.BeginSignIn(fallbackDisplayName, onComplete);
                InkClashIos_StartSignInWithApple(InkClashAppleSignInReceiver.ReceiverObjectName);
                return;
            }
            catch (Exception ex)
            {
                onComplete?.Invoke(new NativeAuthTokenResult
                {
                    Success = false,
                    Provider = "apple",
                    ErrorMessage = $"Sign in with Apple unavailable: {ex.Message}"
                });
                return;
            }
#else
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = false,
                Provider = "apple",
                ErrorMessage = "Sign in with Apple is available on iOS devices."
            });
#endif
        }

        public void RequestFacebookIdToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = false,
                Provider = "facebook",
                ErrorMessage = "Facebook sign-in is currently unavailable."
            });
        }

        public void RequestSnapchatAuthToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = false,
                Provider = "snapchat",
                ErrorMessage = "Snapchat sign-in is currently unavailable."
            });
        }
    }
}
