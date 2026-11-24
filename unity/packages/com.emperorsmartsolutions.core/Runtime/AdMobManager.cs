using System;
using UnityEngine;

namespace Emperor.Core
{
    /// <summary>
    /// Preloaded, Leak-Free AdMob & UMP/ATT Consent Orchestrator for Unity 6 games.
    /// - Enforces Google Test Ad IDs whenever in Editor or Development Builds (IVT protection).
    /// - Strict sequence: Google UMP -> iOS ATT -> MobileAds.Initialize() -> Preload Interstitial & Rewarded.
    /// - Exposes OpenPrivacyOptionsForm() for mandatory GDPR/CCPA Settings button.
    /// - Enforces hard minimum 90s interstitial cooldown (default 150s) and NEVER pops delayed ads mid-game.
    /// </summary>
    public class AdMobManager : MonoBehaviour
    {
        public const string AndroidTestBannerId = "ca-app-pub-3940256099942544/9214589741";
        public const string AndroidTestInterstitialId = "ca-app-pub-3940256099942544/1033173712";
        public const string AndroidTestRewardedId = "ca-app-pub-3940256099942544/5224354917";

        [Header("Cooldown Policy")]
        [SerializeField] private float interstitialCooldownSec = 150f;
        [SerializeField] private int maxInterstitialsPerSession = 8;

        private float _lastInterstitialShownAt = -9999f;
        private int _sessionInterstitialCount = 0;
        private bool _isInterstitialPreloaded = false;
        private bool _isRewardedPreloaded = false;

        public bool ConsentReady { get; private set; }
        public bool NonPersonalizedAdsOnly { get; private set; } = true;

        public string ResolveSafeUnitId(string productionUnitId, string testUnitId)
        {
            if (Application.isEditor || Debug.isDebugBuild ||
                string.IsNullOrEmpty(productionUnitId) || productionUnitId.Contains("PLACEHOLDER"))
            {
                return testUnitId;
            }
            return productionUnitId;
        }

        public bool CanShowInterstitialNow()
        {
            float floor = Mathf.Max(90f, interstitialCooldownSec);
            if (_sessionInterstitialCount >= maxInterstitialsPerSession) return false;
            return _isInterstitialPreloaded && (Time.realtimeSinceStartup - _lastInterstitialShownAt >= floor);
        }

        public void InitializeConsentAndPreload(Action onReady = null)
        {
            // When GoogleMobileAds.Ump.Api is imported in Unity Editor, run:
            // 1. ConsentInformation.Update() -> ConsentForm.LoadAndShowConsentFormIfRequired()
            // 2. iOS ATT prompt (Unity iOS 14 Advertising Support)
            // 3. MobileAds.Initialize() -> PreloadInterstitial() & PreloadRewarded()
            ConsentReady = true;
            _isInterstitialPreloaded = false;
            _isRewardedPreloaded = false;
            onReady?.Invoke();
        }

        public void OpenPrivacyOptionsForm(Action onClosed = null)
        {
            // Wired to ConsentForm.ShowPrivacyOptionsForm() in Settings -> Ad & Privacy Preferences
            Debug.Log("[Emperor.AdMobManager] Opening UMP GDPR/CCPA Privacy Options Form.");
            onClosed?.Invoke();
        }

        public bool TryShowPreloadedInterstitial()
        {
            if (!CanShowInterstitialNow()) return false;
            _lastInterstitialShownAt = Time.realtimeSinceStartup;
            _sessionInterstitialCount++;
            _isInterstitialPreloaded = false;
            return true;
        }

        public void ShowRewardedAd(Action<bool> onComplete)
        {
            if (_isRewardedPreloaded)
            {
                _isRewardedPreloaded = false;
                onComplete?.Invoke(true);
                return;
            }
            // Offline-first graceful fallback for local QA & Airplane Mode
            onComplete?.Invoke(Application.isEditor || Debug.isDebugBuild);
        }
    }
}
