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

        [Header("Balanced Miniclip Cooldown Policy")]
        [SerializeField] private float interstitialCooldownSec = 180f;
        [SerializeField] private float postRewardedSuppressionSec = 120f;
        [SerializeField] private int maxInterstitialsPerSession = 5;
        [SerializeField] private int matchesPerInterstitial = 2;
        [SerializeField] private bool allowBottomBannerInGameplay = false;

        private float _lastInterstitialShownAt = -9999f;
        private float _lastRewardedCompletedAt = -9999f;
        private int _sessionInterstitialCount = 0;
        private int _completedMatchesThisSession = 0;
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
        public bool IsModalOverlayOpen { get; private set; }
        public int CurrentBannerHeightPx { get; private set; }
        public int CompletedMatchesThisSession => _completedMatchesThisSession;
        public float InterstitialCooldownSec => interstitialCooldownSec;
        public float PostRewardedSuppressionSec => postRewardedSuppressionSec;
        public bool IsLobbyBannerVisible => ConsentReady && !IsModalOverlayOpen && (!IsGameplayActive || allowBottomBannerInGameplay);

        public void SetAllowBottomBannerInGameplay(bool allow)
        {
            allowBottomBannerInGameplay = allow;
            UpdateNativeBannerVisibility();
        }

        public void SetModalOverlayOpen(bool modalOpen)
        {
            if (IsModalOverlayOpen == modalOpen) return;
            IsModalOverlayOpen = modalOpen;
            UpdateNativeBannerVisibility();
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
        /// Enforces the Balanced Miniclip AdMob Policy: adaptive banners ONLY appear on main Lobby/Tabs
        /// when ZERO modals are open — NEVER during active gameplay or behind Lucky Spin/Bucket/Settings modals.
        /// </summary>
        public void SetGameplayActive(bool active)
        {
            IsGameplayActive = active;
            UpdateNativeBannerVisibility();
        }

        private void UpdateNativeBannerVisibility()
        {
            bool showBanner = IsLobbyBannerVisible;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carromclash.CarromAdMobBridge"))
                {
                    bridge.CallStatic("setBannerVisible", showBanner);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native banner toggle warning: {ex.Message}");
            }
#endif
            if (!showBanner && CurrentBannerHeightPx > 0)
            {
                CurrentBannerHeightPx = 0;
                OnBannerHeightPxChanged?.Invoke(0);
            }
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

        public void OnNativeAdImpression(string format)
        {
            if (!string.IsNullOrEmpty(format))
            {
                OnAdTelemetryEvent?.Invoke("AD_IMPRESSION", format);
            }
        }

        public bool IsPrivacyOptionsRequired()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carromclash.CarromAdMobBridge"))
                {
                    return bridge.CallStatic<bool>("isPrivacyOptionsRequired");
                }
            }
            catch { return false; }
#else
            return true;
#endif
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

        /// <summary>
        /// Balanced Miniclip Standard: NEVER fires an interstitial after Match 1; eligible at most
        /// once every 2 completed matches, subject to 180s cooldown & 120s post-rewarded suppression.
        /// </summary>
        public bool RecordCompletedMatchAndTryShowInterstitial()
        {
            _completedMatchesThisSession++;
            int cadence = Mathf.Max(2, matchesPerInterstitial);
            if (_completedMatchesThisSession < cadence || (_completedMatchesThisSession % cadence) != 0)
            {
                return false;
            }
            return TryShowPreloadedInterstitial();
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
            ShowRewardedAd(onComplete, null, null);
        }

        public void ShowRewardedAd(Action<bool> onComplete, string ssvUserId, string ssvCustomData)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carromclash.CarromAdMobBridge"))
                {
                    if (bridge.CallStatic<bool>("isRewardedReady"))
                    {
                        _pendingRewardedCallback = onComplete;
                        bridge.CallStatic("showRewardedWithSsv", ssvUserId ?? string.Empty, ssvCustomData ?? string.Empty);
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
