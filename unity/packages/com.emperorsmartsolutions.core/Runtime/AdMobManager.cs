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
        public const string AndroidTestNativeId = "ca-app-pub-3940256099942544/2247696110";

        public const string IosTestBannerId = "ca-app-pub-3940256099942544/2435281174";
        public const string IosTestInterstitialId = "ca-app-pub-3940256099942544/4411468910";
        public const string IosTestRewardedId = "ca-app-pub-3940256099942544/1712485313";
        public const string IosTestAppOpenId = "ca-app-pub-3940256099942544/5575463023";
        public const string IosTestNativeId = "ca-app-pub-3940256099942544/3986624511";

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void EssIosAdMob_ConfigureUnityAdsFallback(string gameId, string bannerPlacement, string interPlacement, string rewardPlacement, bool testMode);
        [DllImport("__Internal")] private static extern void EssIosAdMob_Initialize(string unityObj, string bannerId, string interId, string rewardId, string appOpenId);
        [DllImport("__Internal")] private static extern void EssIosAdMob_UpdateUnitIds(string bannerId, string interId, string rewardId, string appOpenId);
        [DllImport("__Internal")] private static extern void EssIosAdMob_SetBannerVisible(bool visible);
        [DllImport("__Internal")] private static extern void EssIosAdMob_SetBannerAtTop(bool top);
        [DllImport("__Internal")] private static extern bool EssIosAdMob_IsInterstitialReady();
        [DllImport("__Internal")] private static extern bool EssIosAdMob_IsAdMobInterstitialReady();
        [DllImport("__Internal")] private static extern void EssIosAdMob_WarmUpInterstitial();
        [DllImport("__Internal")] private static extern void EssIosAdMob_ShowInterstitial();
        [DllImport("__Internal")] private static extern void EssIosAdMob_ShowInterstitialWithFallbackOption(bool allowUnityFallback);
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
        [DllImport("__Internal")] private static extern void EssIosAdMob_ConfigureNativeAdUnitId(string nativeUnitId);
        [DllImport("__Internal")] private static extern bool EssIosAdMob_IsNativeAdReady();
        [DllImport("__Internal")] private static extern bool EssIosAdMob_IsNativeAdOverlayVisible();
        [DllImport("__Internal")] private static extern void EssIosAdMob_WarmUpNativeAd();
        [DllImport("__Internal")] private static extern bool EssIosAdMob_ShowNativeAdOverlay(int countdownSec);
        [DllImport("__Internal")] private static extern void EssIosAdMob_DismissNativeAdOverlay();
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
        private const float LobbyPlayAdWaitTimeoutSec = 1.8f;
        private const float ColdStartAppOpenWindowSec = 12.0f;

        private bool _masterAdsEnabled = true;
        private float _lastInterstitialShownAt = -9999f;
        private float _lastInterstitialClosedAt = -9999f;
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
        private string _prodNativeUnitId = "";
        private string _pushedNativeUnitId = "";
        private bool _editorSimulateNativeUnavailable = false;
        private bool _isNativeOverlayInFlight = false;
        private bool _isWaitingForLobbyPlayAd = false;
        private Coroutine _lobbyPlayAdWaitCoroutine;
        private float _nativeOverlayStartedAt = -999f;
        private float _nextNativeOverlayWatchdogAt = -999f;
        private int _sessionNativeOverlayCount = 0;
        private Action _pendingNativeOverlayClosedCallback;
        private string _pendingNativeOverlayPlacementId = "";
        private string _lastNativeOverlayReason = "NONE";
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
        private Action<bool> _pendingBonusInterstitialCallback;
        private string _pendingBonusInterstitialPlacementId = "";
        private bool _isInterstitialInFlight = false;
        private bool _isWaitingForBonusInterstitial = false;
        private Coroutine _bonusInterstitialWaitCoroutine;
        private float _interstitialStartedAt = -999f;
        private float _interstitialFocusReturnedAt = -999f;
        private bool _coldStartAppOpenPending = false;
        private float _nextColdStartAppOpenCheckAt = -999f;
        private float _consentReadyAtRealtime = -1f;
        private float _rewardedStartedAt = -999f;
        private float _rewardedFocusReturnedAt = -999f;
        private Action _pendingPrivacyClosedCallback;
        private bool _nativeInitialized = false;
        private float _consentInitStartedAt = -999f;
        private bool _hasSentBannerVisible = false;
        private bool _lastSentBannerVisible = false;
        private bool _hasPushedBannerPosition = false;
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
        public bool IsNativeOverlayBusy => _isNativeOverlayInFlight || _isWaitingForLobbyPlayAd;
        public string LastNativeOverlaySkipReason { get; private set; } = "NONE";
        public string LastNativeOverlayCloseReason => _lastNativeOverlayReason;
        public string ConfiguredNativeUnitId => _prodNativeUnitId;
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
                    ResolvePendingInterstitial(shown: false);
                }
            }
            if (_isNativeOverlayInFlight)
            {
                float now = Time.realtimeSinceStartup;
                if ((now - _nativeOverlayStartedAt) >= 1.5f && now >= _nextNativeOverlayWatchdogAt)
                {
                    _nextNativeOverlayWatchdogAt = now + 2.0f;
                    bool stillVisible = IsNativeAdOverlayVisibleNative();
                    if (!stillVisible || (now - _nativeOverlayStartedAt) >= 300.0f)
                    {
                        Debug.LogWarning("[Emperor.AdMobManager] Native Ad overlay watchdog recovered detached overlay cleanly.");
                        OnNativeAdOverlayClosed(stillVisible ? "watchdog_timeout" : "detached_recovered");
                    }
                }
            }
        }

        private bool IsNativeAdOverlayVisibleNative()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { return GetAndroidBridge()?.CallStatic<bool>("isNativeAdOverlayVisible") ?? false; } catch { return false; }
#elif UNITY_IOS && !UNITY_EDITOR
            try { return EssIosAdMob_IsNativeAdOverlayVisible(); } catch { return false; }
#else
            return false;
#endif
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
            if (_lobbyPlayAdWaitCoroutine != null)
            {
                StopCoroutine(_lobbyPlayAdWaitCoroutine);
                _lobbyPlayAdWaitCoroutine = null;
            }
            _isWaitingForRewardedLoad = false;
            _isWaitingForBonusInterstitial = false;
            _isWaitingForLobbyPlayAd = false;
            DismissNativeAdOverlay();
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

        /// <summary>
        /// Atomically updates screen gameplay flag, top/bottom anchor, top-gameplay permission, and modal suppression
        /// so native bridges receive at most ONE position change and ONE visibility update (zero banner flicker on Play <-> Lobby).
        /// </summary>
        public void ApplyScreenBannerState(bool isGameplay, bool atTop, bool allowTopInGameplay, bool modalOpen)
        {
            bool posChanged = (bannerAtTop != atTop) || !_hasPushedBannerPosition;
            bannerAtTop = atTop;
            allowTopBannerInGameplay = allowTopInGameplay;
            IsModalOverlayOpen = modalOpen;
            IsGameplayActive = isGameplay;
            if (isGameplay)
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
            if (posChanged)
            {
                _hasPushedBannerPosition = true;
                PushBannerPositionToNative();
            }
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
                DismissNativeAdOverlay();
                UpdateNativeBannerVisibility(forcePush: true);
            }
            else
            {
                UpdateNativeBannerVisibility(forcePush: true);
            }
        }

        public void ConfigureProductionUnitIds(string bannerUnitId, string interstitialUnitId, string rewardedUnitId, string appOpenUnitId = "", string nativeUnitId = "")
        {
            _prodBannerUnitId = bannerUnitId ?? string.Empty;
            _prodInterstitialUnitId = interstitialUnitId ?? string.Empty;
            _prodRewardedUnitId = rewardedUnitId ?? string.Empty;
            _prodAppOpenUnitId = appOpenUnitId ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(nativeUnitId))
            {
                _prodNativeUnitId = nativeUnitId.Trim();
            }
            PushNativeUnitIdToNativeIfChanged();
        }

        public void ConfigureProductionNativeUnitId(string nativeUnitId)
        {
            _prodNativeUnitId = string.IsNullOrWhiteSpace(nativeUnitId) ? string.Empty : nativeUnitId.Trim();
            PushNativeUnitIdToNativeIfChanged();
        }

        private void PushNativeUnitIdToNativeIfChanged()
        {
            if (!_nativeInitialized && string.IsNullOrEmpty(_prodNativeUnitId)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            string safeNative = string.IsNullOrEmpty(_prodNativeUnitId)
                ? ""
                : ResolveSafeUnitId(_prodNativeUnitId, AndroidTestNativeId);
            if (safeNative == _pushedNativeUnitId) return;
            _pushedNativeUnitId = safeNative;
            try { GetAndroidBridge()?.CallStatic("configureNativeAdUnitId", safeNative); } catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            string safeNative = string.IsNullOrEmpty(_prodNativeUnitId)
                ? ""
                : ResolveSafeUnitId(_prodNativeUnitId, IosTestNativeId);
            if (safeNative == _pushedNativeUnitId) return;
            _pushedNativeUnitId = safeNative;
            try { EssIosAdMob_ConfigureNativeAdUnitId(safeNative); } catch { }
#endif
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
            PushNativeUnitIdToNativeIfChanged();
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
                static string ExtractAdMobPublisherPrefix(string unitId)
                {
                    if (string.IsNullOrWhiteSpace(unitId)) return string.Empty;
                    string t = unitId.Trim();
                    int slash = t.IndexOf('/');
                    if (slash > 0 && t.StartsWith("ca-app-pub-", StringComparison.OrdinalIgnoreCase))
                    {
                        return t.Substring(0, slash);
                    }
                    return string.Empty;
                }

                string PickProdUnit(string incoming, string existing)
                {
                    if (string.IsNullOrWhiteSpace(incoming) ||
                        incoming.Contains("3940256099942544", StringComparison.Ordinal) ||
                        incoming.Contains("PLACEHOLDER", StringComparison.OrdinalIgnoreCase))
                    {
                        return existing;
                    }
                    string trimmed = incoming.Trim();
                    // Never allow remote bootstrap from a different AdMob publisher account to override
                    // the publisher bound to this binary's AndroidManifest / Info.plist App ID (prevents INVALID_REQUEST).
                    string existingPub = ExtractAdMobPublisherPrefix(existing);
                    string incomingPub = ExtractAdMobPublisherPrefix(trimmed);
                    if (!string.IsNullOrEmpty(existingPub) && !string.IsNullOrEmpty(incomingPub) &&
                        !string.Equals(existingPub, incomingPub, StringComparison.OrdinalIgnoreCase))
                    {
                        return existing;
                    }
                    return trimmed;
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
                case "NATIVE": return _prodNativeUnitId;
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
                "NATIVE" => useIos ? IosTestNativeId : AndroidTestNativeId,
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
            bool changed = (bannerAtTop != top) || !_hasPushedBannerPosition;
            bannerAtTop = top;
            if (!changed) return;
            _hasPushedBannerPosition = true;
            PushBannerPositionToNative();
            UpdateNativeBannerVisibility();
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

        public void WarmUpNativeAdIfEligible()
        {
            if (!_masterAdsEnabled || string.IsNullOrEmpty(_prodNativeUnitId)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { GetAndroidBridge()?.CallStatic("warmUpNativeAd"); } catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_WarmUpNativeAd(); } catch { }
#endif
        }

        public bool IsNativeAdReady()
        {
            if (!_masterAdsEnabled || string.IsNullOrEmpty(_prodNativeUnitId)) return false;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { return GetAndroidBridge()?.CallStatic<bool>("isNativeAdReady") ?? false; } catch { return false; }
#elif UNITY_IOS && !UNITY_EDITOR
            try { return EssIosAdMob_IsNativeAdReady(); } catch { return false; }
#else
            return !_editorSimulateNativeUnavailable;
#endif
        }

        public void DismissNativeAdOverlay()
        {
            _isNativeOverlayInFlight = false;
            _nativeOverlayStartedAt = -999f;
            _nextNativeOverlayWatchdogAt = -999f;
            _pendingNativeOverlayClosedCallback = null;
            _pendingNativeOverlayPlacementId = "";
#if UNITY_ANDROID && !UNITY_EDITOR
            try { GetAndroidBridge()?.CallStatic("dismissNativeAdOverlay"); } catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            try { EssIosAdMob_DismissNativeAdOverlay(); } catch { }
#endif
            UpdateNativeBannerVisibility();
        }

        public bool ShowNativeAdOverlayThen(string placementId, Action onClosed, int countdownSec = 3)
        {
            int safeCountdown = Mathf.Clamp(countdownSec, 1, 5);
            if (!_masterAdsEnabled)
            {
                LastNativeOverlaySkipReason = "DISABLED";
                onClosed?.Invoke();
                return false;
            }
            if (IsGameplayActive)
            {
                LastNativeOverlaySkipReason = "GAMEPLAY_ACTIVE";
                onClosed?.Invoke();
                return false;
            }
            if (_isNativeOverlayInFlight || _isWaitingForLobbyPlayAd || _isInterstitialInFlight || _isWaitingForBonusInterstitial || _isRewardedInFlight || _isWaitingForRewardedLoad)
            {
                LastNativeOverlaySkipReason = "ALREADY_BUSY";
                return false;
            }
            if (!IsPlacementEnabled(placementId))
            {
                LastNativeOverlaySkipReason = "PLACEMENT_OFF_OR_CAP";
                onClosed?.Invoke();
                return false;
            }
            if (maxInterstitialsPerSession > 0 && _sessionNativeOverlayCount >= maxInterstitialsPerSession)
            {
                LastNativeOverlaySkipReason = "SESSION_CAP";
                onClosed?.Invoke();
                return false;
            }
            if (string.IsNullOrEmpty(_prodNativeUnitId))
            {
                LastNativeOverlaySkipReason = "NO_NATIVE_UNIT_ID";
                onClosed?.Invoke();
                return false;
            }

            ResolvePlacementUnitId(placementId, "NATIVE");
            LastNativeOverlaySkipReason = "SHOWN";
#if UNITY_ANDROID && !UNITY_EDITOR
            _isNativeOverlayInFlight = true;
            _nativeOverlayStartedAt = Time.realtimeSinceStartup;
            _nextNativeOverlayWatchdogAt = _nativeOverlayStartedAt + 1.5f;
            _pendingNativeOverlayPlacementId = placementId ?? "native_overlay";
            _pendingNativeOverlayClosedCallback = onClosed;
            try
            {
                var bridge = GetAndroidBridge();
                bool launched = bridge != null && bridge.CallStatic<bool>("showNativeAdOverlay", safeCountdown);
                if (launched)
                {
                    _sessionNativeOverlayCount++;
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] Android Native Ad overlay warning: {ex.Message}");
            }
            _isNativeOverlayInFlight = false;
            _nativeOverlayStartedAt = -999f;
            _nextNativeOverlayWatchdogAt = -999f;
            _pendingNativeOverlayPlacementId = "";
            _pendingNativeOverlayClosedCallback = null;
            LastNativeOverlaySkipReason = "NATIVE_UNAVAILABLE";
            WarmUpNativeAdIfEligible();
            onClosed?.Invoke();
            return false;
#elif UNITY_IOS && !UNITY_EDITOR
            _isNativeOverlayInFlight = true;
            _nativeOverlayStartedAt = Time.realtimeSinceStartup;
            _nextNativeOverlayWatchdogAt = _nativeOverlayStartedAt + 1.5f;
            _pendingNativeOverlayPlacementId = placementId ?? "native_overlay";
            _pendingNativeOverlayClosedCallback = onClosed;
            try
            {
                bool launched = EssIosAdMob_ShowNativeAdOverlay(safeCountdown);
                if (launched)
                {
                    _sessionNativeOverlayCount++;
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Emperor.AdMobManager] iOS Native Ad overlay warning: {ex.Message}");
            }
            _isNativeOverlayInFlight = false;
            _nativeOverlayStartedAt = -999f;
            _nextNativeOverlayWatchdogAt = -999f;
            _pendingNativeOverlayPlacementId = "";
            _pendingNativeOverlayClosedCallback = null;
            LastNativeOverlaySkipReason = "NATIVE_UNAVAILABLE";
            WarmUpNativeAdIfEligible();
            onClosed?.Invoke();
            return false;
#else
            if (_editorSimulateNativeUnavailable)
            {
                LastNativeOverlaySkipReason = "NATIVE_UNAVAILABLE";
                onClosed?.Invoke();
                return false;
            }
            _sessionNativeOverlayCount++;
            RecordPlacementUse(placementId);
            _lastInterstitialClosedAt = Time.realtimeSinceStartup;
            _lastNativeOverlayReason = "editor_simulated";
            OnAdTelemetryEvent?.Invoke("AD_IMPRESSION", $"native_advanced:{placementId}");
            onClosed?.Invoke();
            return true;
#endif
        }

        private static bool IsFailedNativeOverlayReason(string reason)
        {
            return string.Equals(reason, "load_failed", StringComparison.OrdinalIgnoreCase)
                || string.Equals(reason, "no_fill", StringComparison.OrdinalIgnoreCase)
                || string.Equals(reason, "bind_error", StringComparison.OrdinalIgnoreCase)
                || string.Equals(reason, "no_vc", StringComparison.OrdinalIgnoreCase)
                || string.Equals(reason, "activity_dead", StringComparison.OrdinalIgnoreCase)
                || string.Equals(reason, "activity_destroyed", StringComparison.OrdinalIgnoreCase)
                || string.Equals(reason, "detached_recovered", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Bonus Strict Native Advanced launcher (ZERO Interstitial fallback on iOS & Android):
        /// Shows the 3 -> 2 -> 1 -> X Native Advanced overlay and invokes onComplete(true) ONLY when
        /// the Native Ad genuinely presented and closed; invokes onComplete(false) on No Fill / failure
        /// (never falls back to an Interstitial and never burns dailyCap on failed load).
        /// </summary>
        public void ShowBonusStrictNativeAdPlacement(
            string placementId,
            Action<bool> onComplete,
            int countdownSec = 3)
        {
            if (!_masterAdsEnabled)
            {
                LastNativeOverlaySkipReason = "DISABLED";
                onComplete?.Invoke(false);
                return;
            }
            if (IsGameplayActive)
            {
                LastNativeOverlaySkipReason = "GAMEPLAY_ACTIVE";
                onComplete?.Invoke(false);
                return;
            }
            if (_isNativeOverlayInFlight || _isWaitingForLobbyPlayAd || _isInterstitialInFlight || _isWaitingForBonusInterstitial || _isRewardedInFlight || _isWaitingForRewardedLoad)
            {
                LastNativeOverlaySkipReason = "ALREADY_BUSY";
                onComplete?.Invoke(false);
                return;
            }
            if (!IsPlacementEnabled(placementId))
            {
                LastNativeOverlaySkipReason = "PLACEMENT_OFF_OR_CAP";
                onComplete?.Invoke(false);
                return;
            }
            if (string.IsNullOrEmpty(_prodNativeUnitId))
            {
                LastNativeOverlaySkipReason = "NO_NATIVE_UNIT_ID";
                onComplete?.Invoke(false);
                return;
            }
            if (maxInterstitialsPerSession > 0 && _sessionNativeOverlayCount >= maxInterstitialsPerSession)
            {
                LastNativeOverlaySkipReason = "SESSION_CAP";
                onComplete?.Invoke(false);
                return;
            }

            if (IsNativeAdReady())
            {
                bool launched = ShowNativeAdOverlayThen(placementId, () =>
                {
                    bool ok = !string.IsNullOrEmpty(_lastNativeOverlayReason) && !IsFailedNativeOverlayReason(_lastNativeOverlayReason);
                    onComplete?.Invoke(ok);
                }, countdownSec);
                if (!launched && !_isNativeOverlayInFlight)
                {
                    // ShowNativeAdOverlayThen already called its onClosed when returning false before native launch.
                }
                return;
            }

            WarmUpNativeAdIfEligible();
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (Application.internetReachability != NetworkReachability.NotReachable && isActiveAndEnabled)
            {
                _isWaitingForLobbyPlayAd = true;
                _lobbyPlayAdWaitCoroutine = StartCoroutine(WaitAndShowBonusStrictNativeAdRoutine(placementId, onComplete, countdownSec));
                return;
            }
#endif
            LastNativeOverlaySkipReason = "NATIVE_NO_FILL_NO_INTERSTITIAL_FALLBACK";
            onComplete?.Invoke(false);
        }

        private System.Collections.IEnumerator WaitAndShowBonusStrictNativeAdRoutine(
            string placementId,
            Action<bool> onComplete,
            int countdownSec)
        {
            float deadline = Time.realtimeSinceStartup + 3.5f;
            bool launched = false;
            try
            {
                while (Time.realtimeSinceStartup < deadline)
                {
                    yield return new WaitForSecondsRealtime(0.15f);
                    if (!_masterAdsEnabled || IsGameplayActive) break;

                    bool nativeReady = !string.IsNullOrEmpty(_prodNativeUnitId)
                        && (maxInterstitialsPerSession <= 0 || _sessionNativeOverlayCount < maxInterstitialsPerSession)
                        && IsNativeAdReady();
                    if (nativeReady)
                    {
                        _isWaitingForLobbyPlayAd = false;
                        _lobbyPlayAdWaitCoroutine = null;
                        launched = true;
                        ShowNativeAdOverlayThen(placementId, () =>
                        {
                            bool ok = !string.IsNullOrEmpty(_lastNativeOverlayReason) && !IsFailedNativeOverlayReason(_lastNativeOverlayReason);
                            onComplete?.Invoke(ok);
                        }, countdownSec);
                        yield break;
                    }
                }
            }
            finally
            {
                _isWaitingForLobbyPlayAd = false;
                _lobbyPlayAdWaitCoroutine = null;
            }
            if (!launched)
            {
                LastNativeOverlaySkipReason = "NATIVE_NO_FILL_NO_INTERSTITIAL_FALLBACK";
                onComplete?.Invoke(false);
            }
        }

        /// <summary>
        /// Strict Native Advanced ONLY launcher (ZERO Interstitial fallback on iOS & Android):
        /// 1) Tier 1 (0ms): If a fresh preloaded AdMob Native Advanced ad is ready, launches the full-screen
        ///    Native Ad overlay (immediate ad + 3 -> 2 -> 1 -> X outside NativeAdView).
        /// 2) Tier 2 (Online cold-start wait <= 1.8s): Warms up Native Advanced and polls strictly IsNativeAdReady()
        ///    so slow-loading Native ads still catch the tap WITHOUT ever substituting an Interstitial.
        /// 3) Never blocks navigation: if Native has no fill or offline, invokes <paramref name="onClosed"/> immediately.
        /// </summary>
        public bool ShowStrictNativeAdThen(
            string placementId,
            Action onClosed,
            int countdownSec = 3)
        {
            if (!_masterAdsEnabled)
            {
                LastNativeOverlaySkipReason = "DISABLED";
                onClosed?.Invoke();
                return false;
            }
            if (IsGameplayActive)
            {
                LastNativeOverlaySkipReason = "GAMEPLAY_ACTIVE";
                onClosed?.Invoke();
                return false;
            }
            if (_isNativeOverlayInFlight || _isWaitingForLobbyPlayAd || _isInterstitialInFlight || _isWaitingForBonusInterstitial || _isRewardedInFlight || _isWaitingForRewardedLoad)
            {
                LastNativeOverlaySkipReason = "ALREADY_BUSY";
                return false;
            }
            if (!IsPlacementEnabled(placementId))
            {
                LastNativeOverlaySkipReason = "PLACEMENT_OFF_OR_CAP";
                onClosed?.Invoke();
                return false;
            }
            if (string.IsNullOrEmpty(_prodNativeUnitId))
            {
                LastNativeOverlaySkipReason = "NO_NATIVE_UNIT_ID";
                onClosed?.Invoke();
                return false;
            }
            if (maxInterstitialsPerSession > 0 && _sessionNativeOverlayCount >= maxInterstitialsPerSession)
            {
                LastNativeOverlaySkipReason = "SESSION_CAP";
                onClosed?.Invoke();
                return false;
            }

            if (IsNativeAdReady())
            {
                return ShowNativeAdOverlayThen(placementId, onClosed, countdownSec);
            }

            WarmUpNativeAdIfEligible();
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (Application.internetReachability != NetworkReachability.NotReachable && isActiveAndEnabled)
            {
                _isWaitingForLobbyPlayAd = true;
                _lobbyPlayAdWaitCoroutine = StartCoroutine(WaitAndShowStrictNativeAdRoutine(placementId, onClosed, countdownSec));
                return true;
            }
#endif
            LastNativeOverlaySkipReason = "NATIVE_NO_FILL_NO_INTERSTITIAL_FALLBACK";
            onClosed?.Invoke();
            return false;
        }

        private System.Collections.IEnumerator WaitAndShowStrictNativeAdRoutine(
            string placementId,
            Action onClosed,
            int countdownSec)
        {
            float deadline = Time.realtimeSinceStartup + LobbyPlayAdWaitTimeoutSec;
            bool launched = false;
            try
            {
                while (Time.realtimeSinceStartup < deadline)
                {
                    yield return new WaitForSecondsRealtime(0.15f);
                    if (!_masterAdsEnabled || IsGameplayActive) break;

                    bool nativeReady = !string.IsNullOrEmpty(_prodNativeUnitId)
                        && (maxInterstitialsPerSession <= 0 || _sessionNativeOverlayCount < maxInterstitialsPerSession)
                        && IsNativeAdReady();
                    if (nativeReady)
                    {
                        _isWaitingForLobbyPlayAd = false;
                        _lobbyPlayAdWaitCoroutine = null;
                        launched = true;
                        ShowNativeAdOverlayThen(placementId, onClosed, countdownSec);
                        yield break;
                    }
                }
            }
            finally
            {
                _isWaitingForLobbyPlayAd = false;
                _lobbyPlayAdWaitCoroutine = null;
            }
            if (!launched)
            {
                LastNativeOverlaySkipReason = "NATIVE_NO_FILL_NO_INTERSTITIAL_FALLBACK";
                onClosed?.Invoke();
            }
        }

        /// <summary>
        /// 2-Tier Home Lounge Play-Button Waterfall:
        /// 1) Primary: Google AdMob Native Advanced full-screen overlay (immediate ad + 3 -> 2 -> 1 -> X outside NativeAdView).
        /// 2) Automatic Fallback: If AdMob Native has No Fill / isn't ready yet, warms up Native in the background and
        ///    immediately falls back to a preloaded Interstitial (AdMob + Unity Ads Mediation/Fallback) so ads play reliably.
        /// 3) Never blocks navigation: if both are unavailable or on cooldown, invokes <paramref name="onClosed"/> immediately.
        /// </summary>
        public bool ShowNativeOrFallbackInterstitialThen(
            string placementId,
            Action onClosed,
            int countdownSec = 3,
            bool allowUnityFallback = true)
        {
            if (!_masterAdsEnabled)
            {
                LastNativeOverlaySkipReason = "DISABLED";
                onClosed?.Invoke();
                return false;
            }
            if (IsGameplayActive)
            {
                LastNativeOverlaySkipReason = "GAMEPLAY_ACTIVE";
                onClosed?.Invoke();
                return false;
            }
            if (_isNativeOverlayInFlight || _isWaitingForLobbyPlayAd || _isInterstitialInFlight || _isWaitingForBonusInterstitial || _isRewardedInFlight || _isWaitingForRewardedLoad)
            {
                LastNativeOverlaySkipReason = "ALREADY_BUSY";
                return false;
            }
            if (!IsPlacementEnabled(placementId))
            {
                LastNativeOverlaySkipReason = "PLACEMENT_OFF_OR_CAP";
                onClosed?.Invoke();
                return false;
            }

            // Tier 1 (0ms): Try Google AdMob Native Advanced (3 -> 2 -> 1 -> X) first when a fresh NativeAd is ready.
            bool nativeEligible = !string.IsNullOrEmpty(_prodNativeUnitId)
                && (maxInterstitialsPerSession <= 0 || _sessionNativeOverlayCount < maxInterstitialsPerSession)
                && IsNativeAdReady();
            if (nativeEligible)
            {
                bool nativeLaunched = ShowNativeAdOverlayThen(placementId, onClosed, countdownSec);
                if (nativeLaunched)
                {
                    return true;
                }
                return false;
            }

            // Tier 2 (0ms): Native Advanced had No Fill / not loaded -> warm Native in background & fall back immediately to Interstitial (AdMob + Unity Ads).
            LastNativeOverlaySkipReason = string.IsNullOrEmpty(_prodNativeUnitId) ? "NO_NATIVE_UNIT_ID_FALLBACK" : "NATIVE_NO_FILL_FALLBACK_INTER";
            WarmUpNativeAdIfEligible();
            if (CanShowInterstitialNow(placementId, allowUnityFallback))
            {
                return ShowInterstitialThen(placementId, onClosed, allowUnityFallback);
            }

            // Tier 3 (Online cold-start catch up to 1.8s): If neither Native nor Unity/AdMob Interstitial finished loading yet
            // (strictly AD_NOT_READY, never during cooldown/cap/offline), wait briefly so Unity Ads fallback catches the tap!
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (string.Equals(LastInterstitialSkipReason, "AD_NOT_READY", StringComparison.Ordinal)
                && Application.internetReachability != NetworkReachability.NotReachable
                && isActiveAndEnabled)
            {
                WarmUpInterstitialIfEligible();
                _isWaitingForLobbyPlayAd = true;
                _lobbyPlayAdWaitCoroutine = StartCoroutine(WaitAndShowLobbyPlayAdRoutine(placementId, onClosed, countdownSec, allowUnityFallback));
                return true;
            }
#endif
            WarmUpInterstitialIfEligible();
            onClosed?.Invoke();
            return false;
        }

        private System.Collections.IEnumerator WaitAndShowLobbyPlayAdRoutine(
            string placementId,
            Action onClosed,
            int countdownSec,
            bool allowUnityFallback)
        {
            float deadline = Time.realtimeSinceStartup + LobbyPlayAdWaitTimeoutSec;
            bool launched = false;
            try
            {
                while (Time.realtimeSinceStartup < deadline)
                {
                    yield return new WaitForSecondsRealtime(0.15f);
                    if (!_masterAdsEnabled || IsGameplayActive) break;

                    bool nativeReady = !string.IsNullOrEmpty(_prodNativeUnitId)
                        && (maxInterstitialsPerSession <= 0 || _sessionNativeOverlayCount < maxInterstitialsPerSession)
                        && IsNativeAdReady();
                    if (nativeReady)
                    {
                        _isWaitingForLobbyPlayAd = false;
                        _lobbyPlayAdWaitCoroutine = null;
                        launched = true;
                        ShowNativeAdOverlayThen(placementId, onClosed, countdownSec);
                        yield break;
                    }

                    bool interReady = IsNativeInterstitialReadyForFallback(allowUnityFallback);
                    if (interReady)
                    {
                        _isWaitingForLobbyPlayAd = false;
                        _lobbyPlayAdWaitCoroutine = null;
                        launched = true;
                        ShowInterstitialThen(placementId, onClosed, allowUnityFallback);
                        yield break;
                    }
                }
            }
            finally
            {
                _isWaitingForLobbyPlayAd = false;
                _lobbyPlayAdWaitCoroutine = null;
            }
            if (!launched)
            {
                onClosed?.Invoke();
            }
        }

        private bool IsNativeInterstitialReadyForFallback(bool allowUnityFallback)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var bridge = GetAndroidBridge();
                return bridge != null && bridge.CallStatic<bool>(allowUnityFallback ? "isInterstitialReady" : "isAdMobInterstitialReady");
            }
            catch { return false; }
#elif UNITY_IOS && !UNITY_EDITOR
            try { return allowUnityFallback ? EssIosAdMob_IsInterstitialReady() : EssIosAdMob_IsAdMobInterstitialReady(); } catch { return false; }
#else
            return _isInterstitialPreloaded;
#endif
        }

        public void WarmUpAllEligibleAds()
        {
            UpdateNativeBannerVisibility(forcePush: true);
            WarmUpInterstitialIfEligible();
            WarmUpRewardedIfEligible();
            WarmUpAppOpenIfEligible();
            WarmUpNativeAdIfEligible();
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

        public bool CanShowInterstitialNow(string placementId = "post_match_interstitial", bool allowUnityFallback = true)
        {
            bool ready = EvaluateInterstitialReadiness(placementId, allowUnityFallback);
            if (!ready && string.Equals(LastInterstitialSkipReason, "AD_NOT_READY", StringComparison.Ordinal))
            {
                WarmUpInterstitialIfEligible();
            }
            return ready;
        }

        public bool EvaluateInterstitialReadiness(string placementId = "post_match_interstitial", bool allowUnityFallback = true)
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
            if (_isRewardedInFlight || _isWaitingForRewardedLoad)
            {
                LastInterstitialSkipReason = "REWARDED_BUSY";
                return false;
            }
            if (_isInterstitialInFlight || _isWaitingForBonusInterstitial || _isNativeOverlayInFlight || _isWaitingForLobbyPlayAd)
            {
                LastInterstitialSkipReason = "ALREADY_BUSY";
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
                if (bridge != null) nativeReady = bridge.CallStatic<bool>(allowUnityFallback ? "isInterstitialReady" : "isAdMobInterstitialReady");
            }
            catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            nativeReady = _isInterstitialPreloaded;
            try { nativeReady = allowUnityFallback ? EssIosAdMob_IsInterstitialReady() : EssIosAdMob_IsAdMobInterstitialReady(); } catch { }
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
            PushNativeUnitIdToNativeIfChanged();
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
            WarmUpNativeAdIfEligible();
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

        public void OnNativeInterstitialClosed(string shownFlag)
        {
            bool shown = !string.Equals(shownFlag, "0", StringComparison.Ordinal);
            ResolvePendingInterstitial(shown);
        }

        public void OnNativeAdOverlayClosed(string reason)
        {
            _isNativeOverlayInFlight = false;
            _nativeOverlayStartedAt = -999f;
            _nextNativeOverlayWatchdogAt = -999f;
            _lastNativeOverlayReason = string.IsNullOrEmpty(reason) ? "closed" : reason;
            bool failedLoad = IsFailedNativeOverlayReason(_lastNativeOverlayReason);
            if (!failedLoad)
            {
                _lastInterstitialClosedAt = Time.realtimeSinceStartup;
                RecordPlacementUse(_pendingNativeOverlayPlacementId);
            }
            _pendingNativeOverlayPlacementId = "";
            var cb = _pendingNativeOverlayClosedCallback;
            _pendingNativeOverlayClosedCallback = null;
            UpdateNativeBannerVisibility(forcePush: true);
            cb?.Invoke();
        }

        private void ResolvePendingInterstitial(bool shown = true)
        {
            _isInterstitialInFlight = false;
            _interstitialStartedAt = -999f;
            _interstitialFocusReturnedAt = -999f;
            if (shown)
            {
                _lastInterstitialClosedAt = Time.realtimeSinceStartup;
            }
            var cb = _pendingInterstitialClosedCallback;
            _pendingInterstitialClosedCallback = null;
            var bonusCb = _pendingBonusInterstitialCallback;
            string bonusPlacement = _pendingBonusInterstitialPlacementId;
            _pendingBonusInterstitialCallback = null;
            _pendingBonusInterstitialPlacementId = "";
            if (bonusCb != null)
            {
                if (shown)
                {
                    _lastInterstitialShownAt = Time.realtimeSinceStartup;
                    _sessionInterstitialCount++;
                    RecordPlacementUse(bonusPlacement);
                    LastInterstitialSkipReason = "READY";
                    bonusCb.Invoke(true);
                }
                else
                {
                    LastInterstitialSkipReason = "SHOW_FAILED";
                    bonusCb.Invoke(false);
                }
            }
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
#elif UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                return GetAndroidBridge()?.CallStatic<string>("getDiagnosticSummaryJson") ?? "{}";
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
            sb.AppendLine($"NativeAdvanced: Ready={IsNativeAdReady()} | Skip={LastNativeOverlaySkipReason} | LastClose={_lastNativeOverlayReason} | Count={_sessionNativeOverlayCount}/{maxInterstitialsPerSession}");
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

        public bool RecordCompletedMatchAndShowInterstitialThen(Action onClosed, string placementId = "post_match_interstitial")
        {
            _completedMatchesThisSession++;
            _lifetimeMatchesCompleted++;
            PlayerPrefs.SetInt(PrefLifetimeMatches, _lifetimeMatchesCompleted);
            PlayerPrefs.Save();
            if (_lifetimeMatchesCompleted <= adFreeFirstNGames)
            {
                LastInterstitialSkipReason = $"HONEYMOON_MATCH_{_lifetimeMatchesCompleted}_OF_{adFreeFirstNGames}";
                onClosed?.Invoke();
                return false;
            }
            int cadence = Mathf.Max(1, matchesPerInterstitial);
            int postHoneymoonIndex = _lifetimeMatchesCompleted - adFreeFirstNGames;
            if (postHoneymoonIndex < cadence || (postHoneymoonIndex % cadence) != 0)
            {
                LastInterstitialSkipReason = "MATCH_CADENCE_SKIP";
                onClosed?.Invoke();
                return false;
            }
            return ShowInterstitialThen(placementId, onClosed);
        }

        public bool TryShowPreloadedInterstitial(string placementId = "post_match_interstitial", bool allowUnityFallback = true)
        {
            if (!CanShowInterstitialNow(placementId, allowUnityFallback)) return false;
            return DispatchNativeInterstitial(placementId, allowUnityFallback);
        }

        private bool DispatchNativeInterstitial(string placementId, bool allowUnityFallback)
        {
            ResolvePlacementUnitId(placementId, "INTERSTITIAL");
            _lastInterstitialShownAt = Time.realtimeSinceStartup;
            _sessionInterstitialCount++;
            _isInterstitialPreloaded = false;
            RecordPlacementUse(placementId);
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var bridge = GetAndroidBridge();
                if (bridge == null) return false;
                bridge.CallStatic("showInterstitialWithFallbackOption", allowUnityFallback);
                return true;
            }
            catch { return false; }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                EssIosAdMob_ShowInterstitialWithFallbackOption(allowUnityFallback);
                return true;
            }
            catch { return false; }
#else
            OnAdTelemetryEvent?.Invoke("AD_IMPRESSION", placementId);
            return true;
#endif
        }

        /// <summary>
        /// Shows a preloaded AdMob (or optional Unity fallback) interstitial if eligible, then runs <paramref name="onClosed"/>
        /// once dismissed (or immediately if no interstitial is ready or cooldown is active).
        /// Pass <paramref name="allowUnityFallback"/> = false for strict 0-second closable AdMob-only interstitials.
        /// </summary>
        public bool ShowInterstitialThen(string placementId, Action onClosed, bool allowUnityFallback = true)
        {
            if (_isInterstitialInFlight || _isWaitingForBonusInterstitial || _isRewardedInFlight || _isWaitingForRewardedLoad || _isNativeOverlayInFlight || _isWaitingForLobbyPlayAd)
            {
                LastInterstitialSkipReason = "ALREADY_BUSY";
                onClosed?.Invoke();
                return false;
            }
            if (!CanShowInterstitialNow(placementId, allowUnityFallback))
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
            if (!DispatchNativeInterstitial(placementId, allowUnityFallback))
            {
                ResolvePendingInterstitial(shown: false);
                return false;
            }
            return true;
#else
            DispatchNativeInterstitial(placementId, allowUnityFallback);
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
            if (_isInterstitialInFlight || _isWaitingForBonusInterstitial || _isRewardedInFlight || _isWaitingForRewardedLoad || _isNativeOverlayInFlight || _isWaitingForLobbyPlayAd)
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
            _isInterstitialPreloaded = false;
            LastInterstitialSkipReason = "READY";
            _pendingBonusInterstitialPlacementId = placement;
            _pendingBonusInterstitialCallback = onComplete;
            try { bridge.CallStatic("showInterstitial"); }
            catch
            {
                _isInterstitialInFlight = false;
                _pendingBonusInterstitialPlacementId = "";
                _pendingBonusInterstitialCallback = null;
                LastInterstitialSkipReason = "SHOW_FAILED";
                onComplete?.Invoke(false);
            }
        }
#elif UNITY_IOS && !UNITY_EDITOR
        private void LaunchBonusInterstitialNow(string placement, Action<bool> onComplete)
        {
            _isInterstitialInFlight = true;
            _interstitialStartedAt = Time.realtimeSinceStartup;
            _interstitialFocusReturnedAt = -999f;
            _isInterstitialPreloaded = false;
            LastInterstitialSkipReason = "READY";
            _pendingBonusInterstitialPlacementId = placement;
            _pendingBonusInterstitialCallback = onComplete;
            try { EssIosAdMob_ShowInterstitial(); }
            catch
            {
                _isInterstitialInFlight = false;
                _pendingBonusInterstitialPlacementId = "";
                _pendingBonusInterstitialCallback = null;
                LastInterstitialSkipReason = "SHOW_FAILED";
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
            float now = Time.realtimeSinceStartup;
            if (_consentReadyAtRealtime > 0f && (now - _consentReadyAtRealtime) >= ColdStartAppOpenWindowSec)
            {
                _coldStartAppOpenPending = false;
                return false;
            }
            if (now < _nextColdStartAppOpenCheckAt) return false;
            _nextColdStartAppOpenCheckAt = now + 0.5f;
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
            if (_isRewardedInFlight || _isInterstitialInFlight || _isNativeOverlayInFlight || _isWaitingForLobbyPlayAd)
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
            float interLeft = 30f - (now - Mathf.Max(_lastInterstitialShownAt, _lastInterstitialClosedAt));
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
            if (_isRewardedInFlight || _isWaitingForRewardedLoad || _isInterstitialInFlight || _isWaitingForBonusInterstitial || _isNativeOverlayInFlight || _isWaitingForLobbyPlayAd)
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
            if (_isRewardedInFlight || _isWaitingForRewardedLoad || _isInterstitialInFlight || _isWaitingForBonusInterstitial || _isNativeOverlayInFlight || _isWaitingForLobbyPlayAd)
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
