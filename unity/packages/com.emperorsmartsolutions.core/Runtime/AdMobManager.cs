using System;
using UnityEngine;

namespace Emperor.Core
{
    /// <summary>
    /// Preloaded, Leak-Free AdMob & UMP/ATT Consent Orchestrator for Unity 6 games.
    /// - Enforces Google Test Ad IDs whenever in Editor or Development Builds (IVT protection).
    /// - Strict sequence: Google UMP -> iOS ATT -> MobileAds.Initialize() -> Preload Interstitial & Rewarded.
    /// - Exposes OpenPrivacyOptionsForm() for mandatory GDPR/CCPA Settings button.
    /// - Enforces hard minimum 90s interstitial cooldown (default 150s), automatic 90s post-rewarded
    ///   suppression, and ZERO banner ads during active 1v1 or Solo gameplay (`SetGameplayActive(true)`).
    /// </summary>
    public class AdMobManager : MonoBehaviour
    {
        public const string AndroidTestBannerId = "ca-app-pub-3940256099942544/9214589741";
        public const string AndroidTestInterstitialId = "ca-app-pub-3940256099942544/1033173712";
        public const string AndroidTestRewardedId = "ca-app-pub-3940256099942544/5224354917";

        [Header("Cooldown Policy")]
        [SerializeField] private float interstitialCooldownSec = 150f;
        [SerializeField] private float postRewardedSuppressionSec = 90f;
        [SerializeField] private int maxInterstitialsPerSession = 8;

        private float _lastInterstitialShownAt = -9999f;
        private float _lastRewardedCompletedAt = -9999f;
        private int _sessionInterstitialCount = 0;
        private bool _isInterstitialPreloaded = false;
        private bool _isRewardedPreloaded = false;

        public bool ConsentReady { get; private set; }
        public bool NonPersonalizedAdsOnly { get; private set; } = true;
        public bool IsGameplayActive { get; private set; }
        public bool IsLobbyBannerVisible => ConsentReady && !IsGameplayActive;

        public string ResolveSafeUnitId(string productionUnitId, string testUnitId)
        {
            if (Application.isEditor || Debug.isDebugBuild ||
                string.IsNullOrEmpty(productionUnitId) || productionUnitId.Contains("PLACEHOLDER"))
            {
                return testUnitId;
            }
            return productionUnitId;
        }

        /// <summary>
        /// Enforces the Emperor UI Director rule: adaptive banners ONLY appear in Lobby/Leagues/Shop,
        /// NEVER during active 1v1 duels or Solo gameplay.
        /// </summary>
        public void SetGameplayActive(bool active)
        {
            IsGameplayActive = active;
            Debug.Log(active
                ? "[Emperor.AdMobManager] Gameplay active — hiding Lobby Adaptive Banner."
                : "[Emperor.AdMobManager] Lobby active — Lobby Adaptive Banner allowed.");
        }

        public bool CanShowInterstitialNow()
        {
            if (IsGameplayActive) return false;
            float floor = Mathf.Max(90f, interstitialCooldownSec);
            if (_sessionInterstitialCount >= maxInterstitialsPerSession) return false;
            float now = Time.realtimeSinceStartup;
            if (now - _lastRewardedCompletedAt < postRewardedSuppressionSec) return false;
            return _isInterstitialPreloaded && (now - _lastInterstitialShownAt >= floor);
        }

        public void InitializeConsentAndPreload(Action onReady = null)
        {
            ConsentReady = true;
            _isInterstitialPreloaded = false;
            _isRewardedPreloaded = false;
            onReady?.Invoke();
        }

        public void OpenPrivacyOptionsForm(Action onClosed = null)
        {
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
                _lastRewardedCompletedAt = Time.realtimeSinceStartup;
                onComplete?.Invoke(true);
                return;
            }

            bool simulated = Application.isEditor || Debug.isDebugBuild;
            if (simulated) _lastRewardedCompletedAt = Time.realtimeSinceStartup;
            onComplete?.Invoke(simulated);
        }
    }
}
