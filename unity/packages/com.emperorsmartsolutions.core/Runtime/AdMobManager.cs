using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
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
        [DllImport("__Internal")] private static extern void EssIosAdMob_ConfigureUnityAdsFallback(string gameId, string bannerPlacement, string interPlacement, string rewardPlacement, bool testMode);
        [DllImport("__Internal")] private static extern void EssIosAdMob_Initialize(string unityObj, string bannerId, string interId, string rewardId, string appOpenId);
        [DllImport("__Internal")] private static extern void EssIosAdMob_UpdateUnitIds(string bannerId, string interId, string rewardId, string appOpenId);
        [DllImport("__Internal")] private static extern void EssIosAdMob_SetBannerVisible(bool visible);
        [DllImport("__Internal")] private static extern void EssIosAdMob_SetBannerAtTop(bool top);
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
        [DllImport("__Internal")] private static extern IntPtr EssIosAdMob_GetDiagnosticSummary();
        [DllImport("__Internal")] private static extern void EssIosAdMob_FreeString(IntPtr ptr);
#endif

        private const string UniversalBridgeClass = "com.emperorsmartsolutions.core.EssAdMobBridge";
        private const string PrefFirstLaunchSeen = "ESS_AdMob_FirstLaunchSeen_V1";
        private const string PrefLifetimeMatches = "ESS_AdMob_LifetimeMatches_V1";
        private const string PrefLastAppOpenUtcSec = "ESS_AdMob_LastAppOpenUtcSec_V1";

        [Header("Short Interstitial Click Policy (30s Cooldown & Short Ads)")]
        [SerializeField] private float interstitialCooldownSec = 30f;
        [SerializeField] private float postRewardedSuppressionSec = 30f;
        [SerializeField] private int maxInterstitialsPerSession = 24;
        [SerializeField] private int matchesPerInterstitial = 1;
        [SerializeField] private int adFreeFirstNGames = 1;
        [SerializeField] private int appOpenCooldownHours = 1;
        [SerializeField] private bool allowBottomBannerInGameplay = false;
        [SerializeField] private bool allowTopBannerInGameplay = false;
        [SerializeField] private bool bannerAtTop = false;
        private const float RewardedTapWaitTimeoutSec = 6.0f;
        private const float BonusInterstitialTapWaitTimeoutSec = 3.5f;
        private const float ColdStartAppOpenWindowSec = 12.0f;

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
        private string _unityGameId = "";
        private string _unityBannerPlacement = "";
        private string _unityInterstitialPlacement = "";
        private string _unityRewardedPlacement = "";
        private bool? _unityTestModeOverride = null;
        private string _activeRewardedProvider = "admob";
        private Action<bool> _pendingRewardedCallback;
        private string _pendingRewardedPlacementId = "";
        private bool _isRewardedInFlight = false;
        private bool _isWaitingForRewardedLoad = false;
        private Coroutine _rewardedWaitCoroutine;
        private Action _pendingInterstitialClosedCallback;
        private bool _isInterstitialInFlight = false;
        private bool _isWaitingForBonusInterstitial = false;
        private Coroutine _bonusInterstitialWaitCoroutine;
        private float _interstitialStartedAt = -999f;
        private float _interstitialFocusReturnedAt = -999f;
        private bool _coldStartAppOpenPending = false;
        private float _consentReadyAtRealtime = -1f;
        private float _rewardedStartedAt = -999f;
        private float _rewardedFocusReturnedAt = -999f;
        private Action _pendingPrivacyClosedCallback;
        private bool _nativeInitialized = false;
        private float _consentInitStartedAt = -999f;
        private bool _hasSentBannerVisible = false;
        private bool _lastSentBannerVisible = false;
        private string _pushedBannerUnitId = "";
        private string _pushedInterstitialUnitId = "";
        private string _pushedRewardedUnitId = "";
        private string _pushedAppOpenUnitId = "";
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass _cachedAndroidBridge;
#endif

        private readonly HashSet<string> _allowedBannerScreens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "LOBBY",
            "LEAGUES",
            "SHOP"
        };
        private readonly Dictionary<string, EssRemoteAdPlacementDto> _placements = new Dictionary<string, EssRemoteAdPlacementDto>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _placementDailyCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> _placementLastShownAt = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _recentDiagnostics = new List<string>(8);
        private string _dailyCountUtcDate = "";

        public event Action<string, string> OnAdTelemetryEvent;
        public event Action<int> OnBannerHeightPxChanged;

        public bool AdsEnabled => _masterAdsEnabled;
        public bool ConsentReady { get; private set; }
        public bool NonPersonalizedAdsOnly { get; private set; } = true;
        public bool IsGameplayActive { get; private set; }
        public bool BannerAtTop => bannerAtTop;
        public bool AllowTopBannerInGameplay => allowTopBannerInGameplay;
        public bool IsModalOverlayOpen { get; private set; }
        public int CurrentBannerHeightPx { get; private set; }
        public int CompletedMatchesThisSession => _completedMatchesThisSession;
        public int LifetimeMatchesCompleted => _lifetimeMatchesCompleted;
        public int AdFreeFirstNGames => adFreeFirstNGames;
        public float InterstitialCooldownSec => interstitialCooldownSec;
        public float PostRewardedSuppressionSec => postRewardedSuppressionSec;
        public float RewardedWinMultiplier { get; private set; } = 2f;
        public string LastResolvedUnitId { get; private set; } = "";
        public string LastInterstitialSkipReason { get; private set; } = "NONE";
        public string LastRewardedSkipReason { get; private set; } = "NONE";
        public string LastAppOpenSkipReason { get; private set; } = "NONE";
        public IReadOnlyList<string> RecentDiagnostics => _recentDiagnostics;
        public bool HasUnityAdsFallbackConfigured => !string.IsNullOrWhiteSpace(_unityGameId);
        public string UnityGameId => _unityGameId;
        public string UnityBannerPlacement => _unityBannerPlacement;
        public string UnityInterstitialPlacement => _unityInterstitialPlacement;
        public string UnityRewardedPlacement => _unityRewardedPlacement;
        public bool HasColdStartAppOpenPending => _coldStartAppOpenPending && !_isFirstLaunchSession;
        public bool IsRewardedBusy => _isRewardedInFlight || _isWaitingForRewardedLoad;
        public bool IsBonusInterstitialBusy => _isInterstitialInFlight || _isWaitingForBonusInterstitial;
        public string LastImpressionFormat { get; private set; } = "";
        public string LastRewardedProvider { get; private set; } = "admob";

        public bool IsLobbyBannerVisible
        {
            get
            {
                if (!_masterAdsEnabled || !ConsentReady || IsModalOverlayOpen) return false;
                bool gameplayTopAllowed = IsGameplayActive && bannerAtTop && allowTopBannerInGameplay;
                if (IsGameplayActive && !allowBottomBannerInGameplay && !gameplayTopAllowed) return false;
                if (!IsPlacementEnabled("lobby_banner")) return false;
                if (gameplayTopAllowed) return true;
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
            _coldStartAppOpenPending = !_isFirstLaunchSession;
            _lifetimeMatchesCompleted = Mathf.Max(0, PlayerPrefs.GetInt(PrefLifetimeMatches, 0));
            _dailyCountUtcDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
        }

        private void Update()
        {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            if (!ConsentReady && _nativeInitialized && _consentInitStartedAt > 0f && (Time.realtimeSinceStartup - _consentInitStartedAt) >= 8f)
            {
                OnNativeAdsReady("1");
            }
#endif
            if (_coldStartAppOpenPending && ConsentReady && _consentReadyAtRealtime > 0f &&
                (Time.realtimeSinceStartup - _consentReadyAtRealtime) >= ColdStartAppOpenWindowSec)
            {
                _coldStartAppOpenPending = false;
            }
            if (_isRewardedInFlight)
            {
                float now = Time.realtimeSinceStartup;
                bool focusTimedOut = _rewardedFocusReturnedAt > 0f && (now - _rewardedFocusReturnedAt) >= 3.0f;
                bool overallTimedOut = (now - _rewardedStartedAt) >= 75.0f;
                if (focusTimedOut || overallTimedOut)
                {
                    Debug.LogWarning("[Emperor.AdMobManager] Rewarded ad watchdog expired — releasing pending UI lock safely.");
                    ResolvePendingRewarded(earned: false);
                }
            }
            if (_isInterstitialInFlight)
            {
                float now = Time.realtimeSinceStartup;
                bool focusTimedOut = _interstitialFocusReturnedAt > 0f && (now - _interstitialFocusReturnedAt) >= 1.5f;
                bool overallTimedOut = (now - _interstitialStartedAt) >= 60.0f;
                if (focusTimedOut || overallTimedOut)
                {
                    Debug.LogWarning("[Emperor.AdMobManager] Interstitial ad watchdog expired — continuing cleanly.");
                    ResolvePendingInterstitial();
                }
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && _isRewardedInFlight && _rewardedFocusReturnedAt < 0f && (Time.realtimeSinceStartup - _rewardedStartedAt) >= 0.4f)
            {
                _rewardedFocusReturnedAt = Time.realtimeSinceStartup;
            }
            if (hasFocus && _isInterstitialInFlight && _interstitialFocusReturnedAt < 0f && (Time.realtimeSinceStartup - _interstitialStartedAt) >= 0.4f)
            {
                _interstitialFocusReturnedAt = Time.realtimeSinceStartup;
            }
        }

        private void OnDestroy()
        {
            if (_rewardedWaitCoroutine != null)
            {
                StopCoroutine(_rewardedWaitCoroutine);
                _rewardedWaitCoroutine = null;
            }
            if (_bonusInterstitialWaitCoroutine != null)
            {
                StopCoroutine(_bonusInterstitialWaitCoroutine);
                _bonusInterstitialWaitCoroutine = null;
            }
            _isWaitingForRewardedLoad = false;
            _isWaitingForBonusInterstitial = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { _cachedAndroidBridge?.Dispose(); } catch { }
            _cachedAndroidBridge = null;
#endif
        }

        public void SetAllowBottomBannerInGameplay(bool allow)
        {
            allowBottomBannerInGameplay = allow;
            UpdateNativeBannerVisibility();
        }

        public void SetAllowTopBannerInGameplay(bool allow)
        {
            if (allowTopBannerInGameplay == allow) return;
            allowTopBannerInGameplay = allow;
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

        public void ConfigureUnityAdsFallback(
            string gameId,
            string bannerPlacement,
            string interstitialPlacement,
            string rewardedPlacement,
            bool? forceTestMode = null)
        {
            _unityGameId = string.IsNullOrWhiteSpace(gameId) ? string.Empty : gameId.Trim();
            _unityBannerPlacement = string.IsNullOrWhiteSpace(bannerPlacement) ? string.Empty : bannerPlacement.Trim();
            _unityInterstitialPlacement = string.IsNullOrWhiteSpace(interstitialPlacement) ? string.Empty : interstitialPlacement.Trim();
            _unityRewardedPlacement = string.IsNullOrWhiteSpace(rewardedPlacement) ? string.Empty : rewardedPlacement.Trim();
            _unityTestModeOverride = forceTestMode;
            PushUnityAdsFallbackConfigToNative();
            PushBannerPositionToNative();
        }

        public bool ResolveEffectiveUnityTestMode()
        {
            return _unityTestModeOverride ?? (Application.isEditor || Debug.isDebugBuild);
        }

        private void PushUnityAdsFallbackConfigToNative()
        {
            if (string.IsNullOrEmpty(_unityGameId)) return;
            bool testMode = ResolveEffectiveUnityTestMode();
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var bridge = GetAndroidBridge();
                bridge?.CallStatic(
                    "configureUnityAdsFallback",
                    _unityGameId,
                    _unityBannerPlacement,
                    _unityInterstitialPlacement,
                    _unityRewardedPlacement,
                    testMode);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native Android Unity Ads fallback config warning: {ex.Message}");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                EssIosAdMob_ConfigureUnityAdsFallback(
                    _unityGameId,
                    _unityBannerPlacement,
                    _unityInterstitialPlacement,
                    _unityRewardedPlacement,
                    testMode);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native iOS Unity Ads fallback config warning: {ex.Message}");
            }
#endif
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
            interstitialCooldownSec = Mathf.Clamp(policy.interstitialCooldownSec, 30, 600);
            matchesPerInterstitial = Mathf.Clamp(policy.interstitialEveryNMatches, 1, 10);
            maxInterstitialsPerSession = Mathf.Clamp(policy.maxInterstitialsPerSession, 0, 30);
            postRewardedSuppressionSec = Mathf.Clamp(policy.suppressInterstitialAfterRewardedSec, 15, 600);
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
                PushUpdatedUnitIdsIfChanged();
            }

            UpdateNativeBannerVisibility();
        }

        private void PushUpdatedUnitIdsIfChanged()
        {
            if (!_nativeInitialized) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            string safeBanner = ResolveSafeUnitId(_prodBannerUnitId, AndroidTestBannerId);
            string safeInter = ResolveSafeUnitId(_prodInterstitialUnitId, AndroidTestInterstitialId);
            string safeReward = ResolveSafeUnitId(_prodRewardedUnitId, AndroidTestRewardedId);
            string safeAppOpen = string.IsNullOrEmpty(_prodAppOpenUnitId) ? "" : ResolveSafeUnitId(_prodAppOpenUnitId, AndroidTestAppOpenId);
            if (safeBanner == _pushedBannerUnitId && safeInter == _pushedInterstitialUnitId &&
                safeReward == _pushedRewardedUnitId && safeAppOpen == _pushedAppOpenUnitId)
            {
                return;
            }
            _pushedBannerUnitId = safeBanner;
            _pushedInterstitialUnitId = safeInter;
            _pushedRewardedUnitId = safeReward;
            _pushedAppOpenUnitId = safeAppOpen;
            try { GetAndroidBridge()?.CallStatic("updateUnitIds", safeBanner, safeInter, safeReward, safeAppOpen); } catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            string safeBanner = ResolveSafeUnitId(_prodBannerUnitId, IosTestBannerId);
            string safeInter = ResolveSafeUnitId(_prodInterstitialUnitId, IosTestInterstitialId);
            string safeReward = ResolveSafeUnitId(_prodRewardedUnitId, IosTestRewardedId);
            string safeAppOpen = string.IsNullOrEmpty(_prodAppOpenUnitId) ? "" : ResolveSafeUnitId(_prodAppOpenUnitId, IosTestAppOpenId);
            if (safeBanner == _pushedBannerUnitId && safeInter == _pushedInterstitialUnitId &&
                safeReward == _pushedRewardedUnitId && safeAppOpen == _pushedAppOpenUnitId)
            {
                return;
            }
            _pushedBannerUnitId = safeBanner;
            _pushedInterstitialUnitId = safeInter;
            _pushedRewardedUnitId = safeReward;
            _pushedAppOpenUnitId = safeAppOpen;
            try { EssIosAdMob_UpdateUnitIds(safeBanner, safeInter, safeReward, safeAppOpen); } catch { }
#endif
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

        public void SetBannerAtTop(bool top)
        {
            bannerAtTop = top;
            PushBannerPositionToNative();
        }

        private void PushBannerPositionToNative()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { GetAndroidBridge()?.CallStatic("setBannerAtTop", bannerAtTop); } catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_SetBannerAtTop(bannerAtTop); } catch { }
#endif
        }

        public void WarmUpInterstitialIfEligible()
        {
            if (!_masterAdsEnabled || _sessionInterstitialCount >= maxInterstitialsPerSession) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { GetAndroidBridge()?.CallStatic("warmUpInterstitial"); } catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_WarmUpInterstitial(); } catch { }
#endif
        }

        public void WarmUpRewardedIfEligible()
        {
            if (!_masterAdsEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { GetAndroidBridge()?.CallStatic("warmUpRewarded"); } catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_WarmUpRewarded(); } catch { }
#endif
        }

        public void WarmUpAppOpenIfEligible()
        {
            if (!_masterAdsEnabled || _isFirstLaunchSession) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { GetAndroidBridge()?.CallStatic("warmUpAppOpen"); } catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_WarmUpAppOpen(); } catch { }
#endif
        }

        public void WarmUpAllEligibleAds()
        {
            UpdateNativeBannerVisibility(forcePush: true);
            WarmUpInterstitialIfEligible();
            WarmUpRewardedIfEligible();
            WarmUpAppOpenIfEligible();
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass GetAndroidBridge()
        {
            if (_cachedAndroidBridge != null) return _cachedAndroidBridge;
            try
            {
                _cachedAndroidBridge = new AndroidJavaClass(UniversalBridgeClass);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Failed to load EssAdMobBridge: {ex.Message}");
                _cachedAndroidBridge = null;
            }
            return _cachedAndroidBridge;
        }
#endif

        private void UpdateNativeBannerVisibility(bool forcePush = false)
        {
            if (!_masterAdsEnabled)
            {
                if (_lastSentBannerVisible || !_hasSentBannerVisible || forcePush)
                {
                    _lastSentBannerVisible = false;
                    _hasSentBannerVisible = true;
#if UNITY_ANDROID && !UNITY_EDITOR
                    try { GetAndroidBridge()?.CallStatic("setBannerVisible", false); } catch { }
#elif UNITY_IOS && !UNITY_EDITOR
                    try { EssIosAdMob_SetBannerVisible(false); } catch { }
#endif
                }
                if (CurrentBannerHeightPx > 0)
                {
                    CurrentBannerHeightPx = 0;
                    OnBannerHeightPxChanged?.Invoke(0);
                }
                return;
            }
            bool showBanner = IsLobbyBannerVisible;
            if (!forcePush && _hasSentBannerVisible && showBanner == _lastSentBannerVisible)
            {
                return;
            }
            _hasSentBannerVisible = true;
            _lastSentBannerVisible = showBanner;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                GetAndroidBridge()?.CallStatic("setBannerVisible", showBanner);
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
            bool ready = EvaluateInterstitialReadiness(placementId);
            if (!ready && string.Equals(LastInterstitialSkipReason, "AD_NOT_READY", StringComparison.Ordinal))
            {
                WarmUpInterstitialIfEligible();
            }
            return ready;
        }

        public bool EvaluateInterstitialReadiness(string placementId = "post_match_interstitial")
        {
            if (!_masterAdsEnabled)
            {
                LastInterstitialSkipReason = "DISABLED";
                return false;
            }
            if (IsGameplayActive)
            {
                LastInterstitialSkipReason = "GAMEPLAY_ACTIVE";
                return false;
            }
            if (_isRewardedInFlight)
            {
                LastInterstitialSkipReason = "REWARDED_BUSY";
                return false;
            }
            if (!IsPlacementEnabled(placementId))
            {
                LastInterstitialSkipReason = "PLACEMENT_OFF_OR_CAP";
                return false;
            }
            float floor = Mathf.Max(30f, interstitialCooldownSec);
            if (_sessionInterstitialCount >= maxInterstitialsPerSession)
            {
                LastInterstitialSkipReason = "SESSION_CAP";
                return false;
            }
            float now = Time.realtimeSinceStartup;
            float postRewardedRemaining = postRewardedSuppressionSec - (now - _lastRewardedCompletedAt);
            if (postRewardedRemaining > 0f)
            {
                LastInterstitialSkipReason = $"POST_REWARDED_WAIT_{Mathf.CeilToInt(postRewardedRemaining)}s";
                return false;
            }
            float cooldownRemaining = floor - (now - _lastInterstitialShownAt);
            if (cooldownRemaining > 0f)
            {
                LastInterstitialSkipReason = $"COOLDOWN_{Mathf.CeilToInt(cooldownRemaining)}s";
                return false;
            }
            bool nativeReady;
#if UNITY_ANDROID && !UNITY_EDITOR
            nativeReady = _isInterstitialPreloaded;
            try
            {
                var bridge = GetAndroidBridge();
                if (bridge != null) nativeReady = bridge.CallStatic<bool>("isInterstitialReady");
            }
            catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            nativeReady = _isInterstitialPreloaded;
            try { nativeReady = EssIosAdMob_IsInterstitialReady(); } catch { }
#else
            nativeReady = _isInterstitialPreloaded;
#endif
            if (!nativeReady)
            {
                LastInterstitialSkipReason = "AD_NOT_READY";
                return false;
            }
            LastInterstitialSkipReason = "READY";
            return true;
        }

        public void InitializeConsentAndPreload(Action onReady = null)
        {
#if UNITY_EDITOR || (!UNITY_ANDROID && !UNITY_IOS)
            ConsentReady = true;
#else
            ConsentReady = false;
            _consentInitStartedAt = Time.realtimeSinceStartup;
#endif
            _nativeInitialized = true;
            _isInterstitialPreloaded = false;
            _isRewardedPreloaded = false;
            _isAppOpenPreloaded = false;
            if (!_masterAdsEnabled)
            {
                ConsentReady = true;
                onReady?.Invoke();
                return;
            }
            PushUnityAdsFallbackConfigToNative();
            PushBannerPositionToNative();
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                string safeBanner = ResolveSafeUnitId(_prodBannerUnitId, AndroidTestBannerId);
                string safeInter = ResolveSafeUnitId(_prodInterstitialUnitId, AndroidTestInterstitialId);
                string safeReward = ResolveSafeUnitId(_prodRewardedUnitId, AndroidTestRewardedId);
                string safeAppOpen = string.IsNullOrEmpty(_prodAppOpenUnitId)
                    ? ""
                    : ResolveSafeUnitId(_prodAppOpenUnitId, AndroidTestAppOpenId);
                _pushedBannerUnitId = safeBanner;
                _pushedInterstitialUnitId = safeInter;
                _pushedRewardedUnitId = safeReward;
                _pushedAppOpenUnitId = safeAppOpen;
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    var bridge = GetAndroidBridge();
                    bridge?.CallStatic("initializeWithAppOpen", activity, gameObject.name, safeBanner, safeInter, safeReward, safeAppOpen);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native Android init warning: {ex.Message}");
                ConsentReady = true;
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
                _pushedBannerUnitId = safeBanner;
                _pushedInterstitialUnitId = safeInter;
                _pushedRewardedUnitId = safeReward;
                _pushedAppOpenUnitId = safeAppOpen;
                EssIosAdMob_Initialize(gameObject.name, safeBanner, safeInter, safeReward, safeAppOpen);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Native iOS init warning: {ex.Message}");
                ConsentReady = true;
            }
#endif
            UpdateNativeBannerVisibility();
            onReady?.Invoke();
        }

        public void OnNativeAdsReady(string readyFlag)
        {
            ConsentReady = true;
            _consentInitStartedAt = -999f;
            _consentReadyAtRealtime = Time.realtimeSinceStartup;
            UpdateNativeBannerVisibility(forcePush: true);
            if (!_isFirstLaunchSession) WarmUpAppOpenIfEligible();
            WarmUpInterstitialIfEligible();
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
            ResolvePendingRewarded(earnedFlag == "1");
        }

        private void ResolvePendingRewarded(bool earned)
        {
            _isRewardedInFlight = false;
            _rewardedStartedAt = -999f;
            _rewardedFocusReturnedAt = -999f;
            string placement = string.IsNullOrEmpty(_pendingRewardedPlacementId) ? "rewarded" : _pendingRewardedPlacementId;
            _pendingRewardedPlacementId = "";
            LastRewardedProvider = _activeRewardedProvider;
            _activeRewardedProvider = "admob";
            if (earned)
            {
                _lastRewardedCompletedAt = Time.realtimeSinceStartup;
                RecordPlacementUse(placement);
                string telemetryDetail = string.Equals(LastRewardedProvider, "unity_ads", StringComparison.Ordinal)
                    ? $"unity_ads:{placement}"
                    : placement;
                OnAdTelemetryEvent?.Invoke("AD_REWARDED_COMPLETE", telemetryDetail);
            }
            var cb = _pendingRewardedCallback;
            _pendingRewardedCallback = null;
            cb?.Invoke(earned);
        }

        public void OnNativePrivacyOptionsClosed(string _)
        {
            var cb = _pendingPrivacyClosedCallback;
            _pendingPrivacyClosedCallback = null;
            cb?.Invoke();
        }

        public void OnNativeInterstitialClosed(string _)
        {
            ResolvePendingInterstitial();
        }

        private void ResolvePendingInterstitial()
        {
            _isInterstitialInFlight = false;
            _interstitialStartedAt = -999f;
            _interstitialFocusReturnedAt = -999f;
            var cb = _pendingInterstitialClosedCallback;
            _pendingInterstitialClosedCallback = null;
            cb?.Invoke();
        }

        public void OnNativeAdImpression(string format)
        {
            if (!string.IsNullOrEmpty(format))
            {
                LastImpressionFormat = format;
                if (format.StartsWith("unity_ads:rewarded", StringComparison.OrdinalIgnoreCase))
                {
                    _activeRewardedProvider = "unity_ads";
                }
                else if (string.Equals(format, "rewarded", StringComparison.OrdinalIgnoreCase))
                {
                    _activeRewardedProvider = "admob";
                }
                OnAdTelemetryEvent?.Invoke("AD_IMPRESSION", format);
            }
        }

        public void OnNativeAdDiagnostic(string detail)
        {
            if (!string.IsNullOrEmpty(detail))
            {
                _recentDiagnostics.Add(detail);
                while (_recentDiagnostics.Count > 8)
                {
                    _recentDiagnostics.RemoveAt(0);
                }
                Debug.LogWarning($"[Emperor.AdMobManager] Native ad diagnostic: {detail}");
                OnAdTelemetryEvent?.Invoke("AD_DIAGNOSTIC", detail);
            }
        }

        public string GetNativeDiagnosticSummaryJson()
        {
#if UNITY_IOS && !UNITY_EDITOR
            try
            {
                IntPtr ptr = EssIosAdMob_GetDiagnosticSummary();
                if (ptr == IntPtr.Zero) return "{}";
                try
                {
                    int len = 0;
                    while (len < 16384 && Marshal.ReadByte(ptr, len) != 0) len++;
                    if (len <= 0) return "{}";
                    byte[] bytes = new byte[len];
                    Marshal.Copy(ptr, bytes, 0, len);
                    return Encoding.UTF8.GetString(bytes);
                }
                finally
                {
                    EssIosAdMob_FreeString(ptr);
                }
            }
            catch (Exception ex)
            {
                return $"{{\"err\":\"{ex.Message.Replace("\"", "'")}\"}}";
            }
#else
            return "{}";
#endif
        }

        public string GetDiagnosticSnapshot(string placementId = "interstitial_lobby_play_computer")
        {
            EvaluateInterstitialReadiness(placementId);
            float now = Time.realtimeSinceStartup;
            float interLeft = Mathf.Max(0f, Mathf.Max(30f, interstitialCooldownSec) - (now - _lastInterstitialShownAt));
            float postRewLeft = Mathf.Max(0f, postRewardedSuppressionSec - (now - _lastRewardedCompletedAt));
            bool rewardedReady = false;
#if UNITY_IOS && !UNITY_EDITOR
            try { rewardedReady = EssIosAdMob_IsRewardedReady(); } catch { }
#elif UNITY_ANDROID && !UNITY_EDITOR
            try { rewardedReady = GetAndroidBridge()?.CallStatic<bool>("isRewardedReady") ?? false; } catch { }
#else
            rewardedReady = _isRewardedPreloaded;
#endif
            var sb = new StringBuilder();
            sb.AppendLine($"Platform: {Application.platform} | AdsEnabled: {_masterAdsEnabled} | ConsentReady: {ConsentReady}");
            sb.AppendLine($"Screen: {_currentScreen} | ModalOpen: {IsModalOverlayOpen} | Gameplay: {IsGameplayActive}");
            sb.AppendLine($"BannerVisible: {IsLobbyBannerVisible} (H={CurrentBannerHeightPx}px)");
            sb.AppendLine($"Interstitial: {LastInterstitialSkipReason} (CooldownLeft={Mathf.CeilToInt(interLeft)}s, PostRewWait={Mathf.CeilToInt(postRewLeft)}s, Count={_sessionInterstitialCount}/{maxInterstitialsPerSession}, Matches={_lifetimeMatchesCompleted}, FreeFirst={adFreeFirstNGames})");
            sb.AppendLine($"Rewarded: Ready={rewardedReady} | LastSkip={LastRewardedSkipReason} | Provider={LastRewardedProvider} | LastImpression={LastImpressionFormat} | WaitTimeout={RewardedTapWaitTimeoutSec:0.0}s");
            EvaluateAppOpenReadiness("app_open_resume");
            sb.AppendLine($"AppOpen: {LastAppOpenSkipReason} | ColdWindow={ColdStartAppOpenWindowSec:0.0}s | FirstLaunch={_isFirstLaunchSession} | CooldownHr={appOpenCooldownHours}");
            sb.AppendLine($"Native: {GetNativeDiagnosticSummaryJson()}");
            if (_recentDiagnostics.Count > 0)
            {
                sb.AppendLine("Recent Events: " + string.Join(" ; ", _recentDiagnostics));
            }
            return sb.ToString();
        }

        public bool IsPrivacyOptionsRequired()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var bridge = GetAndroidBridge();
                return bridge != null && bridge.CallStatic<bool>("isPrivacyOptionsRequired");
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
            Debug.Log("[Emperor.AdMobManager] Opening UMP GDPR/CCPA Privacy Options Form.");
#if UNITY_ANDROID && !UNITY_EDITOR
            _pendingPrivacyClosedCallback = onClosed;
            try
            {
                var bridge = GetAndroidBridge();
                if (bridge != null)
                {
                    bridge.CallStatic("openPrivacyOptionsForm");
                    return;
                }
            }
            catch { }
            OnNativePrivacyOptionsClosed("1");
#elif UNITY_IOS && !UNITY_EDITOR
            _pendingPrivacyClosedCallback = onClosed;
            try
            {
                EssIosAdMob_OpenPrivacyOptionsForm();
                return;
            }
            catch { }
            OnNativePrivacyOptionsClosed("1");
#else
            onClosed?.Invoke();
#endif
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
                LastInterstitialSkipReason = $"HONEYMOON_MATCH_{_lifetimeMatchesCompleted}_OF_{adFreeFirstNGames}";
                return false;
            }
            int cadence = Mathf.Max(1, matchesPerInterstitial);
            int postHoneymoonIndex = _lifetimeMatchesCompleted - adFreeFirstNGames;
            if (postHoneymoonIndex < cadence || (postHoneymoonIndex % cadence) != 0)
            {
                LastInterstitialSkipReason = "MATCH_CADENCE_SKIP";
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
                GetAndroidBridge()?.CallStatic("showInterstitial");
            }
            catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_ShowInterstitial(); } catch { }
#else
            OnAdTelemetryEvent?.Invoke("AD_IMPRESSION", placementId);
#endif
            return true;
        }

        /// <summary>
        /// Shows a preloaded AdMob / Unity fallback interstitial if eligible, then runs <paramref name="onClosed"/>
        /// once dismissed (or immediately if no interstitial is ready or cooldown is active).
        /// Returns true when a native full-screen interstitial was launched asynchronously.
        /// </summary>
        public bool ShowInterstitialThen(string placementId, Action onClosed)
        {
            if (_isInterstitialInFlight) return true;
            if (!CanShowInterstitialNow(placementId))
            {
                WarmUpInterstitialIfEligible();
                onClosed?.Invoke();
                return false;
            }
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            _isInterstitialInFlight = true;
            _interstitialStartedAt = Time.realtimeSinceStartup;
            _interstitialFocusReturnedAt = -999f;
            _pendingInterstitialClosedCallback = onClosed;
            if (!TryShowPreloadedInterstitial(placementId))
            {
                ResolvePendingInterstitial();
                return false;
            }
            return true;
#else
            TryShowPreloadedInterstitial(placementId);
            onClosed?.Invoke();
            return false;
#endif
        }

        /// <summary>
        /// Shows a short, skippable Interstitial ad (never a 30s Rewarded video) for explicit bonus CTAs
        /// such as 2X coins, Extra Spin, 2X Coin Bucket, Chest Boost, Low-Coin Rescue, and 24H Trials.
        /// Bypasses passive navigation cooldown while enforcing placement enablement, dailyCap, and inflight locks.
        /// </summary>
        public void ShowBonusInterstitialPlacement(string placementId, Action<bool> onComplete)
        {
            if (!_masterAdsEnabled)
            {
                LastInterstitialSkipReason = "DISABLED";
                onComplete?.Invoke(false);
                return;
            }
            if (_isInterstitialInFlight || _isWaitingForBonusInterstitial || _isRewardedInFlight)
            {
                LastInterstitialSkipReason = "ALREADY_BUSY";
                onComplete?.Invoke(false);
                return;
            }
            if (!IsPlacementEnabled(placementId))
            {
                LastInterstitialSkipReason = "PLACEMENT_OFF_OR_CAP";
                onComplete?.Invoke(false);
                return;
            }

            string placement = string.IsNullOrWhiteSpace(placementId) ? "interstitial_bonus" : placementId.Trim();
            ResolvePlacementUnitId(placement, "INTERSTITIAL");

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var bridge = GetAndroidBridge();
                if (bridge != null && bridge.CallStatic<bool>("isInterstitialReady"))
                {
                    LaunchBonusInterstitialNow(placement, onComplete, bridge);
                    return;
                }
                WarmUpInterstitialIfEligible();
                if (bridge != null && isActiveAndEnabled)
                {
                    _isWaitingForBonusInterstitial = true;
                    _bonusInterstitialWaitCoroutine = StartCoroutine(WaitAndShowBonusInterstitialRoutine(placement, onComplete));
                    return;
                }
            }
            catch (Exception ex)
            {
                _isInterstitialInFlight = false;
                _isWaitingForBonusInterstitial = false;
                Debug.LogWarning($"[Emperor.AdMobManager] Native bonus interstitial warning: {ex.Message}");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                if (EssIosAdMob_IsInterstitialReady())
                {
                    LaunchBonusInterstitialNow(placement, onComplete);
                    return;
                }
                WarmUpInterstitialIfEligible();
                if (isActiveAndEnabled)
                {
                    _isWaitingForBonusInterstitial = true;
                    _bonusInterstitialWaitCoroutine = StartCoroutine(WaitAndShowBonusInterstitialRoutine(placement, onComplete));
                    return;
                }
            }
            catch (Exception ex)
            {
                _isInterstitialInFlight = false;
                _isWaitingForBonusInterstitial = false;
                Debug.LogWarning($"[Emperor.AdMobManager] Native iOS bonus interstitial warning: {ex.Message}");
            }
#endif
            if (_isInterstitialPreloaded || Application.isEditor || Debug.isDebugBuild)
            {
                _isInterstitialPreloaded = false;
                _lastInterstitialShownAt = Time.realtimeSinceStartup;
                _sessionInterstitialCount++;
                RecordPlacementUse(placement);
                LastInterstitialSkipReason = "READY";
                OnAdTelemetryEvent?.Invoke("AD_IMPRESSION", placement);
                onComplete?.Invoke(true);
                return;
            }
            LastInterstitialSkipReason = "AD_NOT_READY";
            onComplete?.Invoke(false);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void LaunchBonusInterstitialNow(string placement, Action<bool> onComplete, AndroidJavaClass bridge)
        {
            _isInterstitialInFlight = true;
            _interstitialStartedAt = Time.realtimeSinceStartup;
            _interstitialFocusReturnedAt = -999f;
            _lastInterstitialShownAt = Time.realtimeSinceStartup;
            _sessionInterstitialCount++;
            _isInterstitialPreloaded = false;
            RecordPlacementUse(placement);
            LastInterstitialSkipReason = "READY";
            _pendingInterstitialClosedCallback = () => onComplete?.Invoke(true);
            try { bridge.CallStatic("showInterstitial"); }
            catch
            {
                _isInterstitialInFlight = false;
                _pendingInterstitialClosedCallback = null;
                onComplete?.Invoke(false);
            }
        }
#elif UNITY_IOS && !UNITY_EDITOR
        private void LaunchBonusInterstitialNow(string placement, Action<bool> onComplete)
        {
            _isInterstitialInFlight = true;
            _interstitialStartedAt = Time.realtimeSinceStartup;
            _interstitialFocusReturnedAt = -999f;
            _lastInterstitialShownAt = Time.realtimeSinceStartup;
            _sessionInterstitialCount++;
            _isInterstitialPreloaded = false;
            RecordPlacementUse(placement);
            LastInterstitialSkipReason = "READY";
            _pendingInterstitialClosedCallback = () => onComplete?.Invoke(true);
            try { EssIosAdMob_ShowInterstitial(); }
            catch
            {
                _isInterstitialInFlight = false;
                _pendingInterstitialClosedCallback = null;
                onComplete?.Invoke(false);
            }
        }
#endif

        private System.Collections.IEnumerator WaitAndShowBonusInterstitialRoutine(string placement, Action<bool> onComplete)
        {
            float deadline = Time.realtimeSinceStartup + BonusInterstitialTapWaitTimeoutSec;
            try
            {
                while (Time.realtimeSinceStartup < deadline)
                {
                    yield return new WaitForSecondsRealtime(0.20f);
                    if (!_masterAdsEnabled) break;
#if UNITY_ANDROID && !UNITY_EDITOR
                    var bridge = GetAndroidBridge();
                    if (bridge != null && bridge.CallStatic<bool>("isInterstitialReady"))
                    {
                        _isWaitingForBonusInterstitial = false;
                        _bonusInterstitialWaitCoroutine = null;
                        LaunchBonusInterstitialNow(placement, onComplete, bridge);
                        yield break;
                    }
#elif UNITY_IOS && !UNITY_EDITOR
                    if (EssIosAdMob_IsInterstitialReady())
                    {
                        _isWaitingForBonusInterstitial = false;
                        _bonusInterstitialWaitCoroutine = null;
                        LaunchBonusInterstitialNow(placement, onComplete);
                        yield break;
                    }
#endif
                }
            }
            finally
            {
                _isWaitingForBonusInterstitial = false;
                _bonusInterstitialWaitCoroutine = null;
            }
            LastInterstitialSkipReason = "BONUS_AD_NOT_READY";
            onComplete?.Invoke(false);
        }

        public bool TryShowColdStartAppOpenIfReady(string placementId = "app_open_resume")
        {
            if (!_coldStartAppOpenPending || !ConsentReady) return false;
            if (_consentReadyAtRealtime > 0f && (Time.realtimeSinceStartup - _consentReadyAtRealtime) >= ColdStartAppOpenWindowSec)
            {
                _coldStartAppOpenPending = false;
                return false;
            }
            bool shown = TryShowAppOpen(placementId);
            if (shown)
            {
                _coldStartAppOpenPending = false;
            }
            return shown;
        }

        public bool EvaluateAppOpenReadiness(string placementId = "app_open_resume")
        {
            if (!_masterAdsEnabled)
            {
                LastAppOpenSkipReason = "DISABLED";
                return false;
            }
            if (!ConsentReady)
            {
                LastAppOpenSkipReason = "CONSENT_PENDING";
                return false;
            }
            if (_isFirstLaunchSession)
            {
                LastAppOpenSkipReason = "FIRST_LAUNCH_SKIP";
                return false;
            }
            if (IsGameplayActive)
            {
                LastAppOpenSkipReason = "GAMEPLAY_ACTIVE";
                return false;
            }
            if (IsModalOverlayOpen)
            {
                LastAppOpenSkipReason = "MODAL_OPEN";
                return false;
            }
            if (_isRewardedInFlight || _isInterstitialInFlight)
            {
                LastAppOpenSkipReason = "FULLSCREEN_BUSY";
                return false;
            }
            float now = Time.realtimeSinceStartup;
            float postRewLeft = Mathf.Max(postRewardedSuppressionSec, 90f) - (now - _lastRewardedCompletedAt);
            if (postRewLeft > 0f)
            {
                LastAppOpenSkipReason = $"POST_REWARDED_WAIT_{Mathf.CeilToInt(postRewLeft)}s";
                return false;
            }
            float interLeft = 30f - (now - _lastInterstitialShownAt);
            if (interLeft > 0f)
            {
                LastAppOpenSkipReason = $"POST_INTER_WAIT_{Mathf.CeilToInt(interLeft)}s";
                return false;
            }
            if (!IsPlacementEnabled(placementId))
            {
                LastAppOpenSkipReason = "PLACEMENT_OFF_OR_CAP";
                return false;
            }
            float cooldownSec = Mathf.Max(1800f, appOpenCooldownHours * 3600f);
            float memLeft = cooldownSec - (now - _lastAppOpenShownAt);
            if (memLeft > 0f)
            {
                LastAppOpenSkipReason = $"COOLDOWN_{Mathf.CeilToInt(memLeft)}s";
                return false;
            }
            long nowUtcSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (long.TryParse(PlayerPrefs.GetString(PrefLastAppOpenUtcSec, "0"), out long lastPersistedUtc) &&
                lastPersistedUtc > 0 && (nowUtcSec - lastPersistedUtc) < (long)cooldownSec)
            {
                LastAppOpenSkipReason = $"COOLDOWN_{(long)cooldownSec - (nowUtcSec - lastPersistedUtc)}s";
                return false;
            }
            bool nativeReady;
#if UNITY_IOS && !UNITY_EDITOR
            nativeReady = _isAppOpenPreloaded;
            try { nativeReady = EssIosAdMob_IsAppOpenReady(); } catch { nativeReady = false; }
#elif UNITY_ANDROID && !UNITY_EDITOR
            nativeReady = _isAppOpenPreloaded;
            try
            {
                var bridge = GetAndroidBridge();
                nativeReady = bridge != null && bridge.CallStatic<bool>("isAppOpenReady");
            }
            catch { nativeReady = false; }
#else
            nativeReady = _isAppOpenPreloaded;
#endif
            if (!nativeReady)
            {
                LastAppOpenSkipReason = "AD_NOT_READY";
                return false;
            }
            LastAppOpenSkipReason = "READY";
            return true;
        }

        public bool TryShowAppOpen(string placementId = "app_open_resume")
        {
            if (!EvaluateAppOpenReadiness(placementId))
            {
                if (string.Equals(LastAppOpenSkipReason, "AD_NOT_READY", StringComparison.Ordinal))
                {
                    WarmUpAppOpenIfEligible();
                }
                return false;
            }
            ResolvePlacementUnitId(placementId, "APP_OPEN");
            long nowUtcSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var bridge = GetAndroidBridge();
                if (bridge == null || !bridge.CallStatic<bool>("isAppOpenReady"))
                {
                    LastAppOpenSkipReason = "AD_NOT_READY";
                    return false;
                }
                _lastAppOpenShownAt = Time.realtimeSinceStartup;
                PlayerPrefs.SetString(PrefLastAppOpenUtcSec, nowUtcSec.ToString());
                PlayerPrefs.Save();
                RecordPlacementUse(placementId);
                bridge.CallStatic("showAppOpen");
                return true;
            }
            catch { return false; }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                if (!EssIosAdMob_IsAppOpenReady())
                {
                    LastAppOpenSkipReason = "AD_NOT_READY";
                    return false;
                }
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

        public bool TryShowSmokeAppOpenDiagnostic(out string status)
        {
            if (!_masterAdsEnabled)
            {
                status = "DISABLED";
                return false;
            }
            if (!ConsentReady)
            {
                status = "CONSENT_PENDING";
                return false;
            }
#if UNITY_IOS && !UNITY_EDITOR
            try
            {
                if (!EssIosAdMob_IsAppOpenReady())
                {
                    WarmUpAppOpenIfEligible();
                    status = "AD_NOT_READY (warming up)";
                    return false;
                }
                EssIosAdMob_ShowAppOpen();
                status = "App Open launched.";
                return true;
            }
            catch (Exception ex)
            {
                status = $"ERR:{ex.Message}";
                return false;
            }
#elif UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var bridge = GetAndroidBridge();
                if (bridge == null || !bridge.CallStatic<bool>("isAppOpenReady"))
                {
                    WarmUpAppOpenIfEligible();
                    status = "AD_NOT_READY (warming up)";
                    return false;
                }
                bridge.CallStatic("showAppOpen");
                status = "App Open launched.";
                return true;
            }
            catch (Exception ex)
            {
                status = $"ERR:{ex.Message}";
                return false;
            }
#else
            status = "EDITOR_SIMULATED";
            return true;
#endif
        }

        public void ShowRewardedAd(Action<bool> onComplete)
        {
            ShowRewardedAd(onComplete, null, null);
        }

        public void ShowRewardedPlacement(string placementId, string ssvUserId, Action<bool> onComplete, string ssvCustomDataOverride = null)
        {
            if (_isRewardedInFlight || _isWaitingForRewardedLoad)
            {
                LastRewardedSkipReason = "ALREADY_BUSY";
                onComplete?.Invoke(false);
                return;
            }
            if (!IsPlacementEnabled(placementId))
            {
                LastRewardedSkipReason = "PLACEMENT_OFF_OR_CAP";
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
                LastRewardedSkipReason = "DISABLED";
                onComplete?.Invoke(false);
                return;
            }
            if (_isRewardedInFlight || _isWaitingForRewardedLoad)
            {
                LastRewardedSkipReason = "ALREADY_BUSY";
                onComplete?.Invoke(false);
                return;
            }
            LastRewardedSkipReason = "READY";
            string placement = string.IsNullOrEmpty(_pendingRewardedPlacementId)
                ? (string.IsNullOrEmpty(ssvCustomData) ? "rewarded" : ssvCustomData)
                : _pendingRewardedPlacementId;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var bridge = GetAndroidBridge();
                if (bridge != null && bridge.CallStatic<bool>("isRewardedReady"))
                {
                    _isRewardedInFlight = true;
                    _rewardedStartedAt = Time.realtimeSinceStartup;
                    _rewardedFocusReturnedAt = -999f;
                    _pendingRewardedPlacementId = placement;
                    _pendingRewardedCallback = onComplete;
                    bridge.CallStatic("showRewardedWithSsv", ssvUserId ?? string.Empty, ssvCustomData ?? placement);
                    return;
                }
                try { bridge?.CallStatic("warmUpRewarded"); } catch { }
                if (bridge != null && isActiveAndEnabled)
                {
                    _isWaitingForRewardedLoad = true;
                    _pendingRewardedPlacementId = placement;
                    _rewardedWaitCoroutine = StartCoroutine(WaitAndShowRewardedRoutine(placement, ssvUserId ?? string.Empty, ssvCustomData ?? placement, onComplete));
                    return;
                }
            }
            catch (Exception ex)
            {
                _isRewardedInFlight = false;
                _isWaitingForRewardedLoad = false;
                _pendingRewardedCallback = null;
                Debug.LogWarning($"[Emperor.AdMobManager] Native rewarded show warning: {ex.Message}");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                if (EssIosAdMob_IsRewardedReady())
                {
                    _isRewardedInFlight = true;
                    _rewardedStartedAt = Time.realtimeSinceStartup;
                    _rewardedFocusReturnedAt = -999f;
                    _pendingRewardedPlacementId = placement;
                    _pendingRewardedCallback = onComplete;
                    EssIosAdMob_ShowRewardedWithSsv(ssvUserId ?? string.Empty, ssvCustomData ?? placement);
                    return;
                }
                try { EssIosAdMob_WarmUpRewarded(); } catch { }
                if (isActiveAndEnabled)
                {
                    _isWaitingForRewardedLoad = true;
                    _pendingRewardedPlacementId = placement;
                    _rewardedWaitCoroutine = StartCoroutine(WaitAndShowRewardedRoutine(placement, ssvUserId ?? string.Empty, ssvCustomData ?? placement, onComplete));
                    return;
                }
            }
            catch (Exception ex)
            {
                _isRewardedInFlight = false;
                _isWaitingForRewardedLoad = false;
                _pendingRewardedCallback = null;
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

        private System.Collections.IEnumerator WaitAndShowRewardedRoutine(string placement, string ssvUserId, string ssvCustomData, Action<bool> onComplete)
        {
            float deadline = Time.realtimeSinceStartup + RewardedTapWaitTimeoutSec;
            try
            {
                while (Time.realtimeSinceStartup < deadline)
                {
                    yield return new WaitForSecondsRealtime(0.25f);
                    if (!_masterAdsEnabled) break;
#if UNITY_ANDROID && !UNITY_EDITOR
                    var bridge = GetAndroidBridge();
                    if (bridge != null && bridge.CallStatic<bool>("isRewardedReady"))
                    {
                        _isWaitingForRewardedLoad = false;
                        _rewardedWaitCoroutine = null;
                        _isRewardedInFlight = true;
                        _rewardedStartedAt = Time.realtimeSinceStartup;
                        _rewardedFocusReturnedAt = -999f;
                        _pendingRewardedPlacementId = placement;
                        _pendingRewardedCallback = onComplete;
                        bridge.CallStatic("showRewardedWithSsv", ssvUserId, ssvCustomData);
                        yield break;
                    }
#elif UNITY_IOS && !UNITY_EDITOR
                    if (EssIosAdMob_IsRewardedReady())
                    {
                        _isWaitingForRewardedLoad = false;
                        _rewardedWaitCoroutine = null;
                        _isRewardedInFlight = true;
                        _rewardedStartedAt = Time.realtimeSinceStartup;
                        _rewardedFocusReturnedAt = -999f;
                        _pendingRewardedPlacementId = placement;
                        _pendingRewardedCallback = onComplete;
                        EssIosAdMob_ShowRewardedWithSsv(ssvUserId, ssvCustomData);
                        yield break;
                    }
#endif
                }
            }
            finally
            {
                _isWaitingForRewardedLoad = false;
                _rewardedWaitCoroutine = null;
            }
            _pendingRewardedPlacementId = "";
            LastRewardedSkipReason = "WAIT_TIMEOUT";
            onComplete?.Invoke(false);
        }
    }
}
