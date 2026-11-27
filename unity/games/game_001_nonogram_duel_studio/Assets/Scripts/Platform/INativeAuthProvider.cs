using System;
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
#if INKCLASH_NATIVE_SDK
            return new NativeGoogleAppleAuthBridge();
#elif DEVELOPMENT_BUILD || UNITY_EDITOR
            return new DevFallbackAuthProvider();
#else
            return new NativeGoogleAppleAuthBridge();
#endif
        }
    }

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
    /// Production Native OAuth Bridge for Android Credential Manager (Google Sign-In) & iOS Sign in with Apple.
    /// Never mints `dev-*` tokens. Flip on the `INKCLASH_NATIVE_SDK` scripting define symbol when bundling
    /// Google Play Services / Apple AuthenticationServices plugins in Codemagic store builds.
    /// </summary>
    public sealed class NativeGoogleAppleAuthBridge : INativeAuthProvider
    {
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
                    ErrorMessage = $"Native Google Sign-In unavailable: {ex.Message}"
                });
                return;
            }
#endif
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = false,
                Provider = "google",
                ErrorMessage = "Native Google Credential Manager requires a store build with INKCLASH_NATIVE_SDK enabled."
            });
        }

        public void RequestAppleIdToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
#if INKCLASH_NATIVE_SDK && UNITY_IOS && !UNITY_EDITOR
            // Apple ASAuthorizationAppleIDProvider native callback attaches here when INKCLASH_NATIVE_SDK is enabled in Xcode.
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = false,
                Provider = "apple",
                ErrorMessage = "Waiting for native Sign in with Apple entitlement callback."
            });
            return;
#endif
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = false,
                Provider = "apple",
                ErrorMessage = "Sign in with Apple requires an iOS store build with INKCLASH_NATIVE_SDK enabled."
            });
        }

        public void RequestFacebookIdToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = false,
                Provider = "facebook",
                ErrorMessage = "Facebook Limited Login OIDC requires a native store build with INKCLASH_NATIVE_SDK enabled."
            });
        }

        public void RequestSnapchatAuthToken(string deviceId, string fallbackDisplayName, Action<NativeAuthTokenResult> onComplete)
        {
            onComplete?.Invoke(new NativeAuthTokenResult
            {
                Success = false,
                Provider = "snapchat",
                ErrorMessage = "Snapchat OAuth 2.0 + PKCE requires a store build with INKCLASH_NATIVE_SDK enabled."
            });
        }
    }
}
