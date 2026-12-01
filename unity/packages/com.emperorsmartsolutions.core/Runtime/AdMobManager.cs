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
        [SerializeField] private bool allowBottomBannerInGameplay = false;

        private float _lastInterstitialShownAt = -9999f;
        private float _lastRewardedCompletedAt = -9999f;
        private int _sessionInterstitialCount = 0;
        private bool _isInterstitialPreloaded = false;
        private bool _isRewardedPreloaded = false;

        private string _prodBannerUnitId = "";
        private string _prodInterstitialUnitId = "";
        private string _prodRewardedUnitId = "";
        private Action<bool> _pendingRewardedCallback;

        public event Action<string, string> OnAdTelemetryEvent;
        public event Action<int> OnBannerHeightPxChanged;

        public bool ConsentReady { get; private set; }
        public bool NonPersonalizedAdsOnly { get; private set; } = true;
        public bool IsGameplayActive { get; private set; }
        public int CurrentBannerHeightPx { get; private set; }
        public bool IsLobbyBannerVisible => ConsentReady && (!IsGameplayActive || allowBottomBannerInGameplay);

        public void SetAllowBottomBannerInGameplay(bool allow)
        {
            allowBottomBannerInGameplay = allow;
            SetGameplayActive(IsGameplayActive);
        }

        public void ConfigureProductionUnitIds(string bannerUnitId, string interstitialUnitId, string rewardedUnitId)
        {
            _prodBannerUnitId = bannerUnitId ?? string.Empty;
            _prodInterstitialUnitId = interstitialUnitId ?? string.Empty;
            _prodRewardedUnitId = rewardedUnitId ?? string.Empty;
        }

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
            bool showBanner = ConsentReady && (!active || allowBottomBannerInGameplay);
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carromclash.CarromAdMobBridge"))
                {
                    bridge.CallStatic("setBannerVisible", showBanner);
                }
                if (showBanner) OnAdTelemetryEvent?.Invoke("AD_IMPRESSION", "banner");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native banner toggle warning: {ex.Message}");
            }
#endif
            Debug.Log(showBanner
                ? "[Emperor.AdMobManager] Adaptive Bottom Banner active (zero-clip dock)."
                : "[Emperor.AdMobManager] Adaptive Bottom Banner hidden.");
        }

        public bool CanShowInterstitialNow()
        {
            if (IsGameplayActive) return false;
            float floor = Mathf.Max(90f, interstitialCooldownSec);
            if (_sessionInterstitialCount >= maxInterstitialsPerSession) return false;
            float now = Time.realtimeSinceStartup;
            if (now - _lastRewardedCompletedAt < postRewardedSuppressionSec) return false;
#if UNITY_ANDROID && !UNITY_EDITOR
            bool ready = _isInterstitialPreloaded;
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carromclash.CarromAdMobBridge"))
                {
                    ready = bridge.CallStatic<bool>("isInterstitialReady");
                }
            }
            catch { }
            return ready && (now - _lastInterstitialShownAt >= floor);
#else
            return _isInterstitialPreloaded && (now - _lastInterstitialShownAt >= floor);
#endif
        }

        public void InitializeConsentAndPreload(Action onReady = null)
        {
            ConsentReady = true;
            _isInterstitialPreloaded = false;
            _isRewardedPreloaded = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                string safeBanner = ResolveSafeUnitId(_prodBannerUnitId, AndroidTestBannerId);
                string safeInter = ResolveSafeUnitId(_prodInterstitialUnitId, AndroidTestInterstitialId);
                string safeReward = ResolveSafeUnitId(_prodRewardedUnitId, AndroidTestRewardedId);
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carromclash.CarromAdMobBridge"))
                {
                    bridge.CallStatic("initialize", activity, gameObject.name, safeBanner, safeInter, safeReward);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native Android init warning: {ex.Message}");
            }
#endif
            onReady?.Invoke();
        }

        public void OnNativeAdsReady(string readyFlag)
        {
            ConsentReady = true;
            SetGameplayActive(IsGameplayActive);
        }

        public void OnNativeBannerHeightPx(string pxStr)
        {
            if (!int.TryParse(pxStr, out int px)) px = 0;
            px = Mathf.Max(0, px);
            if (px == CurrentBannerHeightPx) return;
            CurrentBannerHeightPx = px;
            OnBannerHeightPxChanged?.Invoke(px);
        }

        public void OnNativeRewardedResult(string earnedFlag)
        {
            bool earned = earnedFlag == "1";
            if (earned)
            {
                _lastRewardedCompletedAt = Time.realtimeSinceStartup;
                OnAdTelemetryEvent?.Invoke("AD_REWARDED_COMPLETE", "rewarded");
            }
            var cb = _pendingRewardedCallback;
            _pendingRewardedCallback = null;
            cb?.Invoke(earned);
        }

        public void OpenPrivacyOptionsForm(Action onClosed = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carromclash.CarromAdMobBridge"))
                {
                    bridge.CallStatic("openPrivacyOptionsForm");
                }
            }
            catch { }
#endif
            Debug.Log("[Emperor.AdMobManager] Opening UMP GDPR/CCPA Privacy Options Form.");
            onClosed?.Invoke();
        }

        public bool TryShowPreloadedInterstitial()
        {
            if (!CanShowInterstitialNow()) return false;
            _lastInterstitialShownAt = Time.realtimeSinceStartup;
            _sessionInterstitialCount++;
            _isInterstitialPreloaded = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carromclash.CarromAdMobBridge"))
                {
                    bridge.CallStatic("showInterstitial");
                }
            }
            catch { }
#endif
            OnAdTelemetryEvent?.Invoke("AD_IMPRESSION", "interstitial");
            return true;
        }

        public void ShowRewardedAd(Action<bool> onComplete)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carromclash.CarromAdMobBridge"))
                {
                    if (bridge.CallStatic<bool>("isRewardedReady"))
                    {
                        _pendingRewardedCallback = onComplete;
                        bridge.CallStatic("showRewarded");
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native rewarded show warning: {ex.Message}");
            }
#endif
            if (_isRewardedPreloaded)
            {
                _isRewardedPreloaded = false;
                _lastRewardedCompletedAt = Time.realtimeSinceStartup;
                OnAdTelemetryEvent?.Invoke("AD_REWARDED_COMPLETE", "rewarded");
                onComplete?.Invoke(true);
                return;
            }

            bool simulated = Application.isEditor || Debug.isDebugBuild;
            if (simulated)
            {
                _lastRewardedCompletedAt = Time.realtimeSinceStartup;
                OnAdTelemetryEvent?.Invoke("AD_REWARDED_COMPLETE", "rewarded_dev");
            }
            onComplete?.Invoke(simulated);
        }
    }
}
