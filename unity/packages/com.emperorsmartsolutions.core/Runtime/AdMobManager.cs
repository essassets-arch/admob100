using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Emperor.Core
{
    public enum EssAdScreen
    {
        Lobby,
        Shop,
        Leagues,
        Gameplay,
        Modal
    }

    /// <summary>
    /// Universal Preloaded, Policy-Safe AdMob & UMP/ATT Consent Orchestrator for ALL ESS Unity 6 games.
    /// - Controlled live from ESS Master Super Admin via ApplyRemotePolicy(EssRemoteAdMobPolicyDto).
    /// - Enforces Google Test Ad IDs in Editor & Debug builds automatically (IVT protection).
    /// - Enforces hard-locked bannerInGameplay = false, honeymoon games, cooldowns, post-rewarded
    ///   suppression, per-placement toggles/caps, and App Open first-launch skip.
    /// </summary>
    public class AdMobManager : MonoBehaviour
    {
        public const string AndroidTestBannerId = "ca-app-pub-3940256099942544/9214589741";
        public const string AndroidTestInterstitialId = "ca-app-pub-3940256099942544/1033173712";
        public const string AndroidTestRewardedId = "ca-app-pub-3940256099942544/5224354917";
        public const string AndroidTestAppOpenId = "ca-app-pub-3940256099942544/9257395921";

        public const string IosTestBannerId = "ca-app-pub-3940256099942544/2435281174";
        public const string IosTestInterstitialId = "ca-app-pub-3940256099942544/4411468910";
        public const string IosTestRewardedId = "ca-app-pub-3940256099942544/1712485313";
        public const string IosTestAppOpenId = "ca-app-pub-3940256099942544/5575463023";

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void EssIosAdMob_Initialize(string unityObj, string bannerId, string interId, string rewardId, string appOpenId);
        [DllImport("__Internal")] private static extern void EssIosAdMob_SetBannerVisible(bool visible);
        [DllImport("__Internal")] private static extern bool EssIosAdMob_IsInterstitialReady();
        [DllImport("__Internal")] private static extern void EssIosAdMob_WarmUpInterstitial();
        [DllImport("__Internal")] private static extern void EssIosAdMob_ShowInterstitial();
        [DllImport("__Internal")] private static extern bool EssIosAdMob_IsRewardedReady();
        [DllImport("__Internal")] private static extern void EssIosAdMob_WarmUpRewarded();
        [DllImport("__Internal")] private static extern void EssIosAdMob_ShowRewardedWithSsv(string ssvUserId, string ssvCustomData);
        [DllImport("__Internal")] private static extern bool EssIosAdMob_IsAppOpenReady();
        [DllImport("__Internal")] private static extern void EssIosAdMob_WarmUpAppOpen();
        [DllImport("__Internal")] private static extern void EssIosAdMob_ShowAppOpen();
        [DllImport("__Internal")] private static extern bool EssIosAdMob_IsPrivacyOptionsRequired();
        [DllImport("__Internal")] private static extern void EssIosAdMob_OpenPrivacyOptionsForm();
#endif

        private const string UniversalBridgeClass = "com.emperorsmartsolutions.core.EssAdMobBridge";
        private const string LegacyCarromBridgeClass = "com.emperorsmartsolutions.carromclash.CarromAdMobBridge";
        private const string PrefFirstLaunchSeen = "ESS_AdMob_FirstLaunchSeen_V1";
        private const string PrefLifetimeMatches = "ESS_AdMob_LifetimeMatches_V1";
        private const string PrefLastAppOpenUtcSec = "ESS_AdMob_LastAppOpenUtcSec_V1";

        [Header("Balanced High-ARPDAU Policy (Option A)")]
        [SerializeField] private float interstitialCooldownSec = 120f;
        [SerializeField] private float postRewardedSuppressionSec = 90f;
        [SerializeField] private int maxInterstitialsPerSession = 8;
        [SerializeField] private int matchesPerInterstitial = 1;
        [SerializeField] private int adFreeFirstNGames = 1;
        [SerializeField] private int appOpenCooldownHours = 2;
        [SerializeField] private bool allowBottomBannerInGameplay = false;

        private bool _masterAdsEnabled = true;
        private float _lastInterstitialShownAt = -9999f;
        private float _lastRewardedCompletedAt = -9999f;
        private float _lastAppOpenShownAt = -99999f;
        private int _sessionInterstitialCount = 0;
        private int _completedMatchesThisSession = 0;
        private int _lifetimeMatchesCompleted = 0;
        private bool _isFirstLaunchSession = false;
        private bool _isInterstitialPreloaded = false;
        private bool _isRewardedPreloaded = false;
        private bool _isAppOpenPreloaded = false;
        private EssAdScreen _currentScreen = EssAdScreen.Lobby;

        private string _prodBannerUnitId = "";
        private string _prodInterstitialUnitId = "";
        private string _prodRewardedUnitId = "";
        private string _prodAppOpenUnitId = "";
        private Action<bool> _pendingRewardedCallback;
        private string _pendingRewardedPlacementId = "";

        private readonly HashSet<string> _allowedBannerScreens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "LOBBY",
            "LEAGUES",
            "SHOP"
        };
        private readonly Dictionary<string, EssRemoteAdPlacementDto> _placements = new Dictionary<string, EssRemoteAdPlacementDto>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _placementDailyCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> _placementLastShownAt = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private string _dailyCountUtcDate = "";

        public event Action<string, string> OnAdTelemetryEvent;
        public event Action<int> OnBannerHeightPxChanged;

        public bool AdsEnabled => _masterAdsEnabled;
        public bool ConsentReady { get; private set; }
        public bool NonPersonalizedAdsOnly { get; private set; } = true;
        public bool IsGameplayActive { get; private set; }
        public bool IsModalOverlayOpen { get; private set; }
        public int CurrentBannerHeightPx { get; private set; }
        public int CompletedMatchesThisSession => _completedMatchesThisSession;
        public int LifetimeMatchesCompleted => _lifetimeMatchesCompleted;
        public int AdFreeFirstNGames => adFreeFirstNGames;
        public float InterstitialCooldownSec => interstitialCooldownSec;
        public float PostRewardedSuppressionSec => postRewardedSuppressionSec;
        public float RewardedWinMultiplier { get; private set; } = 2f;
        public string LastResolvedUnitId { get; private set; } = "";

        public bool IsLobbyBannerVisible
        {
            get
            {
                if (!_masterAdsEnabled || !ConsentReady || IsModalOverlayOpen) return false;
                if (IsGameplayActive && !allowBottomBannerInGameplay) return false;
                if (!IsPlacementEnabled("lobby_banner")) return false;
                return IsCurrentScreenBannerAllowed();
            }
        }

        private void Awake()
        {
            _isFirstLaunchSession = PlayerPrefs.GetInt(PrefFirstLaunchSeen, 0) == 0;
            if (_isFirstLaunchSession)
            {
                PlayerPrefs.SetInt(PrefFirstLaunchSeen, 1);
                PlayerPrefs.Save();
            }
            _lifetimeMatchesCompleted = Mathf.Max(0, PlayerPrefs.GetInt(PrefLifetimeMatches, 0));
            _dailyCountUtcDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
        }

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

        public void SetScreenContext(EssAdScreen screen)
        {
            _currentScreen = screen;
            IsGameplayActive = screen == EssAdScreen.Gameplay;
            if (screen == EssAdScreen.Modal)
            {
                IsModalOverlayOpen = true;
            }
            else if (screen == EssAdScreen.Lobby || screen == EssAdScreen.Shop || screen == EssAdScreen.Leagues)
            {
                IsModalOverlayOpen = false;
            }
            UpdateNativeBannerVisibility();
        }

        private bool IsCurrentScreenBannerAllowed()
        {
            if (_currentScreen == EssAdScreen.Gameplay || _currentScreen == EssAdScreen.Modal) return false;
            if (_allowedBannerScreens.Count == 0) return true;
            string key = _currentScreen switch
            {
                EssAdScreen.Shop => "SHOP",
                EssAdScreen.Leagues => "LEAGUES",
                _ => "LOBBY"
            };
            return _allowedBannerScreens.Contains(key);
        }

        public void SetMasterAdsEnabled(bool enabled)
        {
            _masterAdsEnabled = enabled;
            if (!enabled)
            {
                _isInterstitialPreloaded = false;
                _isRewardedPreloaded = false;
                _isAppOpenPreloaded = false;
                if (CurrentBannerHeightPx > 0)
                {
                    CurrentBannerHeightPx = 0;
                    OnBannerHeightPxChanged?.Invoke(0);
                }
            }
            else
            {
                UpdateNativeBannerVisibility();
            }
        }

        public void ConfigureProductionUnitIds(string bannerUnitId, string interstitialUnitId, string rewardedUnitId, string appOpenUnitId = "")
        {
            _prodBannerUnitId = bannerUnitId ?? string.Empty;
            _prodInterstitialUnitId = interstitialUnitId ?? string.Empty;
            _prodRewardedUnitId = rewardedUnitId ?? string.Empty;
            _prodAppOpenUnitId = appOpenUnitId ?? string.Empty;
        }

        /// <summary>
        /// Applies live policy pushed from ESS Master Super Admin (/v1/public/games/:gameId/bootstrap).
        /// Always keeps bannerInGameplay hard-locked false.
        /// </summary>
        public void ApplyRemotePolicy(EssRemoteAdMobPolicyDto policy)
        {
            if (policy == null) return;
            _masterAdsEnabled = policy.enabled;
            adFreeFirstNGames = Mathf.Clamp(policy.adFreeFirstNGames, 0, 20);
            interstitialCooldownSec = Mathf.Clamp(policy.interstitialCooldownSec, 90, 600);
            matchesPerInterstitial = Mathf.Clamp(policy.interstitialEveryNMatches, 1, 10);
            maxInterstitialsPerSession = Mathf.Clamp(policy.maxInterstitialsPerSession, 0, 12);
            postRewardedSuppressionSec = Mathf.Clamp(policy.suppressInterstitialAfterRewardedSec, 60, 600);
            RewardedWinMultiplier = Mathf.Clamp(policy.rewardedWinMultiplier <= 0f ? 2f : policy.rewardedWinMultiplier, 1f, 4f);
            appOpenCooldownHours = Mathf.Clamp(policy.appOpenCooldownHours, 1, 24);
            allowBottomBannerInGameplay = false; // Hard constitution lock

            if (policy.bannerAllowedScreens != null && policy.bannerAllowedScreens.Length > 0)
            {
                _allowedBannerScreens.Clear();
                for (int i = 0; i < policy.bannerAllowedScreens.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(policy.bannerAllowedScreens[i]))
                        _allowedBannerScreens.Add(policy.bannerAllowedScreens[i].Trim());
                }
            }

            _placements.Clear();
            if (policy.placements != null)
            {
                for (int i = 0; i < policy.placements.Length; i++)
                {
                    var pl = policy.placements[i];
                    if (pl != null && !string.IsNullOrWhiteSpace(pl.id))
                    {
                        string trimmedId = pl.id.Trim();
                        if (EssPublisherBootstrapParser.IsGameplayBannerPlacement(trimmedId, pl.format))
                        {
                            pl.enabled = false;
                        }
                        _placements[trimmedId] = pl;
                    }
                }
            }

#if UNITY_IOS && !UNITY_EDITOR
            var units = policy.iosUnitIds;
#else
            var units = policy.androidUnitIds;
#endif
            if (units != null)
            {
                string PickProdUnit(string incoming, string existing)
                {
                    if (string.IsNullOrWhiteSpace(incoming) ||
                        incoming.Contains("3940256099942544", StringComparison.Ordinal) ||
                        incoming.Contains("PLACEHOLDER", StringComparison.OrdinalIgnoreCase))
                    {
                        return existing;
                    }
                    return incoming.Trim();
                }

                ConfigureProductionUnitIds(
                    PickProdUnit(units.banner, _prodBannerUnitId),
                    PickProdUnit(units.interstitial, _prodInterstitialUnitId),
                    PickProdUnit(units.rewarded, _prodRewardedUnitId),
                    PickProdUnit(units.appOpen, _prodAppOpenUnitId));
            }

            UpdateNativeBannerVisibility();
        }

        public bool IsPlacementEnabled(string placementId)
        {
            if (!_masterAdsEnabled) return false;
            if (string.IsNullOrWhiteSpace(placementId)) return true;

            ResetDailyCountersIfNewUtcDay();
            if (_placements.TryGetValue(placementId, out EssRemoteAdPlacementDto rule))
            {
                if (!rule.enabled) return false;
                if (rule.dailyCap > 0 && _placementDailyCounts.TryGetValue(placementId, out int used) && used >= rule.dailyCap)
                {
                    return false;
                }
                if (rule.cooldownSec > 0 && _placementLastShownAt.TryGetValue(placementId, out float lastAt))
                {
                    if (Time.realtimeSinceStartup - lastAt < rule.cooldownSec) return false;
                }
            }
            return true;
        }

        private void RecordPlacementUse(string placementId)
        {
            if (string.IsNullOrWhiteSpace(placementId)) return;
            ResetDailyCountersIfNewUtcDay();
            _placementDailyCounts[placementId] = _placementDailyCounts.TryGetValue(placementId, out int c) ? c + 1 : 1;
            _placementLastShownAt[placementId] = Time.realtimeSinceStartup;
        }

        private void ResetDailyCountersIfNewUtcDay()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (!string.Equals(_dailyCountUtcDate, today, StringComparison.Ordinal))
            {
                _dailyCountUtcDate = today;
                _placementDailyCounts.Clear();
            }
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

        public string ResolveRawPlacementProdId(string placementId, string format, bool useIos)
        {
            string fmt = (format ?? "").Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(placementId) && _placements.TryGetValue(placementId.Trim(), out EssRemoteAdPlacementDto pl))
            {
                string platformOverride = useIos ? pl.unitIdOverrideIos : pl.unitIdOverrideAndroid;
                if (!string.IsNullOrWhiteSpace(platformOverride))
                {
                    return platformOverride.Trim();
                }
            }
            switch (fmt)
            {
                case "BANNER": return _prodBannerUnitId;
                case "INTERSTITIAL": return _prodInterstitialUnitId;
                case "APP_OPEN": return _prodAppOpenUnitId;
                default: return _prodRewardedUnitId;
            }
        }

        public string ResolvePlacementUnitId(string placementId, string format, bool forceIosPlatform = false)
        {
            bool useIos = forceIosPlatform;
#if UNITY_IOS && !UNITY_EDITOR
            useIos = true;
#endif
            string rawProd = ResolveRawPlacementProdId(placementId, format, useIos);
            string fmt = (format ?? "").Trim().ToUpperInvariant();
            string testId = fmt switch
            {
                "BANNER" => useIos ? IosTestBannerId : AndroidTestBannerId,
                "INTERSTITIAL" => useIos ? IosTestInterstitialId : AndroidTestInterstitialId,
                "APP_OPEN" => useIos ? IosTestAppOpenId : AndroidTestAppOpenId,
                _ => useIos ? IosTestRewardedId : AndroidTestRewardedId,
            };
            string resolved = ResolveSafeUnitId(rawProd, testId);
            LastResolvedUnitId = resolved;
            return resolved;
        }

        public void SetGameplayActive(bool active)
        {
            IsGameplayActive = active;
            if (active)
            {
                _currentScreen = EssAdScreen.Gameplay;
                if (_lifetimeMatchesCompleted >= adFreeFirstNGames)
                {
                    WarmUpInterstitialIfEligible();
                }
            }
            else if (_currentScreen == EssAdScreen.Gameplay)
            {
                _currentScreen = EssAdScreen.Lobby;
            }
            UpdateNativeBannerVisibility();
        }

        public void WarmUpInterstitialIfEligible()
        {
            if (!_masterAdsEnabled || _sessionInterstitialCount >= maxInterstitialsPerSession) return;
#if UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_WarmUpInterstitial(); } catch { }
#endif
        }

        public void WarmUpAppOpenIfEligible()
        {
            if (!_masterAdsEnabled || _isFirstLaunchSession) return;
#if UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_WarmUpAppOpen(); } catch { }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaClass OpenAndroidBridge()
        {
            try
            {
                return new AndroidJavaClass(UniversalBridgeClass);
            }
            catch
            {
                return new AndroidJavaClass(LegacyCarromBridgeClass);
            }
        }
#endif

        private void UpdateNativeBannerVisibility()
        {
            if (!_masterAdsEnabled)
            {
                if (CurrentBannerHeightPx > 0)
                {
                    CurrentBannerHeightPx = 0;
                    OnBannerHeightPxChanged?.Invoke(0);
                }
                return;
            }
            bool showBanner = IsLobbyBannerVisible;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = OpenAndroidBridge())
                {
                    bridge.CallStatic("setBannerVisible", showBanner);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native banner toggle warning: {ex.Message}");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_SetBannerVisible(showBanner); }
            catch (Exception ex) { Debug.LogWarning($"[Emperor.AdMobManager] iOS banner toggle warning: {ex.Message}"); }
#endif
            if (!showBanner && CurrentBannerHeightPx > 0)
            {
                CurrentBannerHeightPx = 0;
                OnBannerHeightPxChanged?.Invoke(0);
            }
        }

        public bool CanShowInterstitialNow(string placementId = "post_match_interstitial")
        {
            if (!_masterAdsEnabled || IsGameplayActive) return false;
            if (!IsPlacementEnabled(placementId)) return false;
            float floor = Mathf.Max(90f, interstitialCooldownSec);
            if (_sessionInterstitialCount >= maxInterstitialsPerSession) return false;
            float now = Time.realtimeSinceStartup;
            if (now - _lastRewardedCompletedAt < postRewardedSuppressionSec) return false;
#if UNITY_ANDROID && !UNITY_EDITOR
            bool ready = _isInterstitialPreloaded;
            try
            {
                using (var bridge = OpenAndroidBridge())
                {
                    ready = bridge.CallStatic<bool>("isInterstitialReady");
                }
            }
            catch { }
            return ready && (now - _lastInterstitialShownAt >= floor);
#elif UNITY_IOS && !UNITY_EDITOR
            bool ready = _isInterstitialPreloaded;
            try { ready = EssIosAdMob_IsInterstitialReady(); } catch { }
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
            _isAppOpenPreloaded = false;
            if (!_masterAdsEnabled)
            {
                onReady?.Invoke();
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                string safeBanner = ResolveSafeUnitId(_prodBannerUnitId, AndroidTestBannerId);
                string safeInter = ResolveSafeUnitId(_prodInterstitialUnitId, AndroidTestInterstitialId);
                string safeReward = ResolveSafeUnitId(_prodRewardedUnitId, AndroidTestRewardedId);
                string safeAppOpen = string.IsNullOrEmpty(_prodAppOpenUnitId)
                    ? ""
                    : ResolveSafeUnitId(_prodAppOpenUnitId, AndroidTestAppOpenId);
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var bridge = OpenAndroidBridge())
                {
                    try
                    {
                        bridge.CallStatic("initializeWithAppOpen", activity, gameObject.name, safeBanner, safeInter, safeReward, safeAppOpen);
                    }
                    catch
                    {
                        bridge.CallStatic("initialize", activity, gameObject.name, safeBanner, safeInter, safeReward);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native Android init warning: {ex.Message}");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                string safeBanner = ResolveSafeUnitId(_prodBannerUnitId, IosTestBannerId);
                string safeInter = ResolveSafeUnitId(_prodInterstitialUnitId, IosTestInterstitialId);
                string safeReward = ResolveSafeUnitId(_prodRewardedUnitId, IosTestRewardedId);
                string safeAppOpen = string.IsNullOrEmpty(_prodAppOpenUnitId)
                    ? ""
                    : ResolveSafeUnitId(_prodAppOpenUnitId, IosTestAppOpenId);
                EssIosAdMob_Initialize(gameObject.name, safeBanner, safeInter, safeReward, safeAppOpen);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native iOS init warning: {ex.Message}");
            }
#endif
            UpdateNativeBannerVisibility();
            onReady?.Invoke();
        }

        public void OnNativeAdsReady(string readyFlag)
        {
            ConsentReady = true;
            UpdateNativeBannerVisibility();
            if (!_isFirstLaunchSession) WarmUpAppOpenIfEligible();
            if (_lifetimeMatchesCompleted >= adFreeFirstNGames) WarmUpInterstitialIfEligible();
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
            string placement = string.IsNullOrEmpty(_pendingRewardedPlacementId) ? "rewarded" : _pendingRewardedPlacementId;
            _pendingRewardedPlacementId = "";
            if (earned)
            {
                _lastRewardedCompletedAt = Time.realtimeSinceStartup;
                RecordPlacementUse(placement);
                OnAdTelemetryEvent?.Invoke("AD_REWARDED_COMPLETE", placement);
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
                using (var bridge = OpenAndroidBridge())
                {
                    return bridge.CallStatic<bool>("isPrivacyOptionsRequired");
                }
            }
            catch { return false; }
#elif UNITY_IOS && !UNITY_EDITOR
            try { return EssIosAdMob_IsPrivacyOptionsRequired(); } catch { return false; }
#else
            return true;
#endif
        }

        public void OpenPrivacyOptionsForm(Action onClosed = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = OpenAndroidBridge())
                {
                    bridge.CallStatic("openPrivacyOptionsForm");
                }
            }
            catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_OpenPrivacyOptionsForm(); } catch { }
#endif
            Debug.Log("[Emperor.AdMobManager] Opening UMP GDPR/CCPA Privacy Options Form.");
            onClosed?.Invoke();
        }

        /// <summary>
        /// Call strictly AFTER the player sees match results and taps Play Again / Home.
        /// Respects adFreeFirstNGames honeymoon (Match 1 skipped), persistent cross-session cadence,
        /// 120s cooldown, and 90s post-rewarded suppression.
        /// </summary>
        public bool OnMatchResultAcknowledged(string placementId = "post_match_interstitial")
        {
            return RecordCompletedMatchAndTryShowInterstitial(placementId);
        }

        public bool RecordCompletedMatchAndTryShowInterstitial(string placementId = "post_match_interstitial")
        {
            _completedMatchesThisSession++;
            _lifetimeMatchesCompleted++;
            PlayerPrefs.SetInt(PrefLifetimeMatches, _lifetimeMatchesCompleted);
            PlayerPrefs.Save();
            if (_lifetimeMatchesCompleted <= adFreeFirstNGames)
            {
                return false;
            }
            int cadence = Mathf.Max(1, matchesPerInterstitial);
            int postHoneymoonIndex = _lifetimeMatchesCompleted - adFreeFirstNGames;
            if (postHoneymoonIndex < cadence || (postHoneymoonIndex % cadence) != 0)
            {
                return false;
            }
            return TryShowPreloadedInterstitial(placementId);
        }

        public bool TryShowPreloadedInterstitial(string placementId = "post_match_interstitial")
        {
            if (!CanShowInterstitialNow(placementId)) return false;
            ResolvePlacementUnitId(placementId, "INTERSTITIAL");
            _lastInterstitialShownAt = Time.realtimeSinceStartup;
            _sessionInterstitialCount++;
            _isInterstitialPreloaded = false;
            RecordPlacementUse(placementId);
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = OpenAndroidBridge())
                {
                    bridge.CallStatic("showInterstitial");
                }
            }
            catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_ShowInterstitial(); } catch { }
#endif
            OnAdTelemetryEvent?.Invoke("AD_IMPRESSION", placementId);
            return true;
        }

        public bool TryShowAppOpen(string placementId = "app_open_resume")
        {
            if (!_masterAdsEnabled || _isFirstLaunchSession || IsGameplayActive || IsModalOverlayOpen) return false;
            if (!IsPlacementEnabled(placementId)) return false;
            ResolvePlacementUnitId(placementId, "APP_OPEN");
            float cooldownSec = Mathf.Max(1800f, appOpenCooldownHours * 3600f);
            if (Time.realtimeSinceStartup - _lastAppOpenShownAt < cooldownSec) return false;
            long nowUtcSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (long.TryParse(PlayerPrefs.GetString(PrefLastAppOpenUtcSec, "0"), out long lastPersistedUtc) &&
                lastPersistedUtc > 0 && (nowUtcSec - lastPersistedUtc) < (long)cooldownSec)
            {
                return false;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = OpenAndroidBridge())
                {
                    if (!bridge.CallStatic<bool>("isAppOpenReady")) return false;
                    _lastAppOpenShownAt = Time.realtimeSinceStartup;
                    PlayerPrefs.SetString(PrefLastAppOpenUtcSec, nowUtcSec.ToString());
                    PlayerPrefs.Save();
                    RecordPlacementUse(placementId);
                    bridge.CallStatic("showAppOpen");
                    return true;
                }
            }
            catch { return false; }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                if (!EssIosAdMob_IsAppOpenReady()) return false;
                _lastAppOpenShownAt = Time.realtimeSinceStartup;
                PlayerPrefs.SetString(PrefLastAppOpenUtcSec, nowUtcSec.ToString());
                PlayerPrefs.Save();
                RecordPlacementUse(placementId);
                EssIosAdMob_ShowAppOpen();
                return true;
            }
            catch { return false; }
#else
            if (!_isAppOpenPreloaded) return false;
            _isAppOpenPreloaded = false;
            _lastAppOpenShownAt = Time.realtimeSinceStartup;
            PlayerPrefs.SetString(PrefLastAppOpenUtcSec, nowUtcSec.ToString());
            PlayerPrefs.Save();
            RecordPlacementUse(placementId);
            OnAdTelemetryEvent?.Invoke("AD_IMPRESSION", placementId);
            return true;
#endif
        }

        public void ShowRewardedAd(Action<bool> onComplete)
        {
            ShowRewardedAd(onComplete, null, null);
        }

        public void ShowRewardedPlacement(string placementId, string ssvUserId, Action<bool> onComplete, string ssvCustomDataOverride = null)
        {
            if (!IsPlacementEnabled(placementId))
            {
                onComplete?.Invoke(false);
                return;
            }
            ResolvePlacementUnitId(placementId, "REWARDED");
            _pendingRewardedPlacementId = placementId ?? "rewarded";
            string customData = string.IsNullOrEmpty(ssvCustomDataOverride) ? _pendingRewardedPlacementId : ssvCustomDataOverride;
            ShowRewardedAd(onComplete, ssvUserId, customData);
        }

        public void ShowRewardedAd(Action<bool> onComplete, string ssvUserId, string ssvCustomData)
        {
            if (!_masterAdsEnabled)
            {
                onComplete?.Invoke(false);
                return;
            }
            string placement = string.IsNullOrEmpty(_pendingRewardedPlacementId)
                ? (string.IsNullOrEmpty(ssvCustomData) ? "rewarded" : ssvCustomData)
                : _pendingRewardedPlacementId;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = OpenAndroidBridge())
                {
                    if (bridge.CallStatic<bool>("isRewardedReady"))
                    {
                        _pendingRewardedPlacementId = placement;
                        _pendingRewardedCallback = onComplete;
                        bridge.CallStatic("showRewardedWithSsv", ssvUserId ?? string.Empty, ssvCustomData ?? placement);
                        return;
                    }
                    try { bridge.CallStatic("warmUpRewarded"); } catch { }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native rewarded show warning: {ex.Message}");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                if (EssIosAdMob_IsRewardedReady())
                {
                    _pendingRewardedPlacementId = placement;
                    _pendingRewardedCallback = onComplete;
                    EssIosAdMob_ShowRewardedWithSsv(ssvUserId ?? string.Empty, ssvCustomData ?? placement);
                    return;
                }
                try { EssIosAdMob_WarmUpRewarded(); } catch { }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native iOS rewarded show warning: {ex.Message}");
            }
#endif
            if (_isRewardedPreloaded)
            {
                _isRewardedPreloaded = false;
                _lastRewardedCompletedAt = Time.realtimeSinceStartup;
                RecordPlacementUse(placement);
                _pendingRewardedPlacementId = "";
                OnAdTelemetryEvent?.Invoke("AD_REWARDED_COMPLETE", placement);
                onComplete?.Invoke(true);
                return;
            }

            bool simulated = Application.isEditor || Debug.isDebugBuild;
            if (simulated)
            {
                _lastRewardedCompletedAt = Time.realtimeSinceStartup;
                RecordPlacementUse(placement);
                OnAdTelemetryEvent?.Invoke("AD_REWARDED_COMPLETE", placement + "_dev");
            }
            _pendingRewardedPlacementId = "";
            onComplete?.Invoke(simulated);
        }
    }
}
