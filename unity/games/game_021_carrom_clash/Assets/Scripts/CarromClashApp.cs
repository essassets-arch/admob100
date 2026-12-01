using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Emperor.CarromClash.Core;
using Emperor.Core;
using Emperor.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Emperor.CarromClash
{
    [Serializable]
    public class CosmeticsCatalogFile
    {
        public string version;
        public bool zeroPayToWinGuarantee;
        public CosmeticItemDto[] items;
    }

    [Serializable]
    public class CosmeticItemDto
    {
        public string id;
        public string category;
        public string name;
        public string subtitle;
        public string rarity;
        public int requiredLevel;
        public int coinCost;
        public string primaryHex;
        public string accentHex;
        public bool cosmeticOnly;
    }

    [Serializable]
    public class WsRoomCreatedDto { public string roomId; public string roomCode; public string mode; public int playerCount; }

    [Serializable]
    public class WsMatchStartedDto { public string roomId; public string roomCode; public string mode; public int playerCount; public string matchSeed; public WsSeatDto[] seats; }

    [Serializable]
    public class WsSeatDto { public int seat; public int team; public string userId; public string displayName; public int eloRating; public string equippedStrikerId; public bool isBot; }

    [Serializable]
    public class WsShotCmdDto
    {
        public int strikerSlideMicro;
        public int aimDirXMicro;
        public int aimDirYMicro;
        public int powerMicro;
        public bool useBoricPowder;
        public bool usePowerShot;
        public bool useProSight;
    }

    [Serializable]
    public class WsPieceStateDto { public int id; public int kind; public long x; public long y; public bool pocketed; }

    [Serializable]
    public class WsStateDto
    {
        public int activeSeat;
        public int turnNumber;
        public int shotCount;
        public int queenState;
        public int team0Score;
        public int team1Score;
        public int powderTurnsRemaining;
        public int powderUsedMask;
        public int powerShotUsedMask;
        public int proSightUsedMask;
        public bool isFinished;
        public int winnerTeam;
        public WsPieceStateDto[] pieces;
    }

    [Serializable]
    public class WsShotResultDto { public int seat; public WsShotCmdDto cmd; public WsStateDto state; }

    [Serializable]
    public class WsRoomStateSyncDto { public string roomId; public string status; public WsStateDto state; }

    [Serializable]
    public class WsErrorDto { public string code; public string message; public string rejectReason; }

    [Serializable]
    public class WsMatchFinishedDto { public int winnerTeam; public bool antiFarmSuppressed; public int team0Score; public int team1Score; }

    [Serializable]
    public class WsRematchInviteDto { public string roomId; public string fromUserId; public string fromName; public int expiresInSec; }

    [Serializable]
    public class ForceUpdateConfigDto
    {
        public int minSupportedVersionCode;
        public string latestVersionName;
        public string playStoreUrl;
        public bool forceUpdate;
        public string message;
    }

    [Serializable]
    public class WsEmoteDto { public int seat; public string emote; }

    [Serializable]
    public class WsSocialChatInboundDto { public int seat; public string senderId; public string senderName; public string text; public bool isQuick; }

    [Serializable]
    public class WsSocialAudioInboundDto { public int seat; public string senderId; public string senderName; public string clipId; public string label; }

    [Serializable]
    public class WsSocialGiftInboundDto { public int seat; public string senderId; public string senderName; public string giftId; public string label; }

    /// <summary>
    /// Carrom Clash v2.0 — Dark Warm Heritage Club Lounge App Orchestrator (Unity 6.3 Native-First).
    /// - Deep Espresso Walnut, Smoked Rosewood, Club Wool Baize, Antique Brass & Crimson Queen palette.
    /// - 6 Swipeable Heritage City Club Arenas (Mumbai Gymkhana, Jaipur Haveli, Kolkata Parlour,
    ///   Delhi Durbar, London Club, Dubai Majlis) paired with our True 3D Beveled Tabletop World Camera.
    /// - ZERO banner ads anywhere (100% Zero Pay-to-Win + Opt-In Rewarded AdMob bonuses only).
    /// - Responsive SafeArea container, nested HUD isolation, 9 physical coin pips per player,
    ///   and multi-velocity studio Carrom wood & powder audio + native Android haptics.
    /// </summary>
    public class CarromClashApp : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CarromCopyText(string text);
#endif

        private struct CityClubDef
        {
            public string Id;
            public string Name;
            public string ShortName;
            public string Subtitle;
            public string BoardId;
            public int EntryCoins;
            public int PrizeCoins;
            public int OnlineCount;
            public int UnlockLevel;
        }

        private static readonly CityClubDef[] CityClubs =
        {
            new CityClubDef { Id = "mumbai",  Name = "MUMBAI GYMKHANA", ShortName = "Mumbai",  Subtitle = "English Birch & Rosewood · Classic Heritage", BoardId = "board_hinoki_maple",     EntryCoins = 100,   PrizeCoins = 200,    OnlineCount = 2410, UnlockLevel = 1 },
            new CityClubDef { Id = "jaipur",  Name = "JAIPUR HAVELI",   ShortName = "Jaipur",  Subtitle = "Sandalwood & Emerald Marquetry · Royal Club", BoardId = "board_kyoto_bamboo",     EntryCoins = 500,   PrizeCoins = 1000,   OnlineCount = 1480, UnlockLevel = 1 },
            new CityClubDef { Id = "kolkata", Name = "KOLKATA PARLOUR", ShortName = "Kolkata", Subtitle = "Burma Teak & Antique-Brass Corner Collars",   BoardId = "board_kolkata_parlour",  EntryCoins = 1500,  PrizeCoins = 3000,   OnlineCount = 960,  UnlockLevel = 1 },
            new CityClubDef { Id = "delhi",   Name = "DELHI DURBAR",    ShortName = "Delhi",   Subtitle = "Carved Sheesham & Gold Mughal Filigree",      BoardId = "board_delhi_durbar",     EntryCoins = 5000,  PrizeCoins = 10000,  OnlineCount = 620,  UnlockLevel = 3 },
            new CityClubDef { Id = "london",  Name = "LONDON CLUB",     ShortName = "London",  Subtitle = "Smoked Club Mahogany & Brushed Brass",        BoardId = "board_porcelain_studio", EntryCoins = 15000, PrizeCoins = 30000,  OnlineCount = 415,  UnlockLevel = 5 },
            new CityClubDef { Id = "dubai",   Name = "DUBAI MAJLIS",    ShortName = "Dubai",   Subtitle = "Ebonized Black-Walnut & 24k Champagne Star",  BoardId = "board_dubai_majlis",     EntryCoins = 50000, PrizeCoins = 100000, OnlineCount = 285,  UnlockLevel = 8 }
        };

        // Locked Palette A — Royal Sapphire & Sunlit Honey Maple (Carrom Pool 500M+ High-Contrast Standard)
        private static readonly Color ColBgDeep = new Color(0.024f, 0.071f, 0.188f, 1f);              // #061230 Deep Royal Navy
        private static readonly Color ColCardTop = new Color(0.114f, 0.271f, 0.608f, 0.96f);          // #1D459B Glossy Royal Sapphire
        private static readonly Color ColCardBot = new Color(0.051f, 0.141f, 0.349f, 0.98f);          // #0D2459 Deep Cobalt Navy
        private static readonly Color ColCardWarmTop = new Color(0.149f, 0.345f, 0.745f, 0.96f);      // #2658BE Elevated Sapphire
        private static readonly Color ColCardWarmBot = new Color(0.063f, 0.173f, 0.420f, 0.98f);      // #102C6B
        private static readonly Color ColBaizeTop = new Color(0.294f, 0.580f, 1.000f, 1f);            // #4B94FF Royal Cobalt CTA Top
        private static readonly Color ColBaizeBot = new Color(0.102f, 0.310f, 0.769f, 1f);            // #1A4FC4 Royal Cobalt CTA Bot
        private static readonly Color ColCobaltLip = new Color(0.063f, 0.200f, 0.522f, 1f);           // #103385 Cobalt Physical Lip
        private static readonly Color ColBorderWarm = new Color(0.576f, 0.773f, 0.992f, 0.28f);       // Ice Sapphire Trim
        private static readonly Color ColBorderBrass = new Color(0.988f, 0.827f, 0.302f, 0.65f);      // #FCD34D Champagne Gold Rim
        private static readonly Color ColInk = new Color(1.000f, 1.000f, 1.000f, 1f);                 // #FFFFFF Crisp White
        private static readonly Color ColInkSub = new Color(0.749f, 0.859f, 0.996f, 1f);              // #BFDBFE Soft Sky
        private static readonly Color ColInkMuted = new Color(0.576f, 0.773f, 0.992f, 0.82f);         // #93C5FD Sapphire Mist
        private static readonly Color ColGold = new Color(0.988f, 0.827f, 0.302f, 1f);                // #FCD34D Sunshine Gold
        private static readonly Color ColEmeraldTop = new Color(0.180f, 0.910f, 0.467f, 1f);          // #2EE877 Electric Emerald CTA
        private static readonly Color ColEmeraldBot = new Color(0.055f, 0.600f, 0.267f, 1f);          // #0E9944
        private static readonly Color ColEmeraldLip = new Color(0.031f, 0.408f, 0.176f, 1f);          // #08682D
        private static readonly Color ColEmeraldBright = new Color(0.431f, 0.906f, 0.718f, 1f);       // #6EE7B7
        private static readonly Color ColSaffronTop = new Color(1.000f, 0.847f, 0.349f, 1f);          // #FFD859 Warm Gold CTA
        private static readonly Color ColSaffronBot = new Color(0.863f, 0.522f, 0.024f, 1f);          // #DC8506
        private static readonly Color ColSaffronLip = new Color(0.604f, 0.345f, 0.000f, 1f);          // #9A5800
        private static readonly Color ColCrimson = new Color(0.882f, 0.114f, 0.282f, 1f);             // #E11D48 Ruby Queen
        private static readonly Color ColCrimsonTint = new Color(0.106f, 0.220f, 0.478f, 0.92f);
        private static readonly Color ColCrimsonSoftText = new Color(0.996f, 0.804f, 0.827f, 1f);
        private static readonly Color ColDarkText = new Color(0.169f, 0.078f, 0.000f, 1f);            // #2B1400 High-Contrast Gold Ink

        private CarromSoundStudio _sound;
        private CarromTabletop3D _tabletop3D;
        private CarromAwsClient _aws;
        private CarromDuelSocket _ws;
        private CarromShareCardRenderer _share;
        private EssPlatformCoreClient _coreClient;
        private AdMobManager _adMob;
        private EssDailyHooksController _dailyHooks;
        private EssGameSocialHud _socialHud;
        private float _bucketUiTickTimer = 0f;

        private TMP_FontAsset _fontDisplay;
        private TMP_FontAsset _fontBody;
        private TMP_FontAsset _fontMono;
        private Sprite _roundedSprite;
        private Sprite _circleSprite;
        private readonly Dictionary<string, Sprite> _artCache = new Dictionary<string, Sprite>();

        private CarromSaveData _save;
        private CosmeticsCatalogFile _catalog;

        // Background & Safe Area + Zero-Clip Bottom Ad Dock
        private Image _rootBgImg;
        private Image _loungeBackdropImg;
        private Image _loungeVignetteImg;
        private RectTransform _safeAreaRoot;
        private CarromSafeAreaFitter _safeAreaFitter;
        private GameObject _bannerGuardStrip;

        // 8 Screens + Universal Modals
        private GameObject _lobbyScreen;
        private GameObject _tourScreen;
        private GameObject _vsScreen;
        private GameObject _playScreen;
        private GameObject _victoryScreen;
        private GameObject _tricksScreen;
        private GameObject _kitBagScreen;
        private GameObject _ranksScreen;
        private GameObject _tabBar;
        private GameObject _offlinePickerModal;
        private GameObject _spinnerModal;
        private GameObject _bucketModal;
        private GameObject _chestsModal;
        private GameObject _socialConnectModal;
        private GameObject _settingsModal;
        private GameObject _leaveConfirmModal;
        private GameObject _privateRoomModal;
        private readonly TMP_Text[] _tabLabels = new TMP_Text[4];
        private readonly Image[] _tabIcons = new Image[4];

        // Settings Modal Refs (3 Independent Toggles: Sound SFX / Club Music / Vibration)
        private Image _setSfxIcon;
        private TMP_Text _setSfxState;
        private Image _setMusicIcon;
        private TMP_Text _setMusicState;
        private Image _setVibIcon;
        private TMP_Text _setVibState;
        private GameObject _setLeaveMatchBtnGo;
        private TMP_Text _leaveConfirmBodyText;

        // Home Lounge Refs (Option 1A — Minimal Luxury Club Stage)
        private TMP_Text _lobbyPlayerName;
        private TMP_Text _lobbyEloText;
        private TMP_Text _lobbyCoinsText;
        private RectTransform _lobbyCoinPillRect;
        private RectTransform _heroTableBreathRect;
        private TMP_Text _lobbyHeroClubBadge;
        private TMP_Text _lobbyStatusToast;
        private TMP_Text _lobbySpinBadgeText;
        private TMP_Text _lobbyBucketBadgeText;
        private TMP_Text _lobbyKeysBadgeText;
        private GameObject _spinRedDot;
        private GameObject _bucketRedDot;
        private GameObject _chestsRedDot;
        private TMP_Text _socialConnectStatusText;
        private TMP_Text _lobbySocialTagText;
        private Image _lobbyAvatarImg;
        private TMP_Text _lobbyAvatarInit;
        private CarromOAuthConfigDto _oauthConfig;
        private string _pendingOAuthSessionId = "";
        private string _pendingOAuthProvider = "";
        private bool _googleAutoPromptedThisSession = false;
        private bool _lastGoogleRequestWasExplicit = false;
        private bool _isPollingOAuth = false;
        private CarromLuckyWheelView _luckyWheelView;
        private CarromCoinFlyVfx _coinFlyVfx;
        private TMP_Text _spinnerStatusText;
        private TMP_Text _bucketStatusText;
        private Image _bucketFillImg;
        private bool _isSpinnerSpinning = false;
        private readonly TMP_Text[] _kitBoxLabels = new TMP_Text[4];
        private readonly Image[] _kitBoxIcons = new Image[4];
        private readonly Button[] _kitBoxButtons = new Button[4];

        // City Club Tour Refs (Option 2A — Full-Width Horizontal Swipe Carousel)
        private int _selectedClubIndex = 0;
        private TMP_Text _tourCoinsText;
        private RectTransform _tourCoinPillRect;
        private CarromSwipeCarousel _citySwipeCarousel;
        private readonly StudioCardSurface[] _tourModeSurfaces = new StudioCardSurface[4];

        // Live VS Matchmaking Stage & Private Friend Table Refs
        private TMP_Text _vsHeaderText;
        private TMP_Text _vsRoomCodeText;
        private TMP_Text _vsPlayer1Text;
        private TMP_Text _vsPlayer2Text;
        private TMP_Text _vsStatusText;
        private TMP_Text _vsPotAmountText;
        private TMP_Text _vsSearchTimerText;
        private RectTransform _vsRadarRing1;
        private RectTransform _vsRadarRing2;
        private Image _vsP2ReelImg;
        private TMP_InputField _joinCodeInput;
        private bool _vsIsPublicSearch = false;
        private bool _vsMatchLocked = false;
        private float _vsSearchElapsed = 0f;
        private float _vsReelTickTimer = 0f;
        private int _vsReelIndex = 0;
        private Coroutine _vsLockLaunchCo;

        // Radial Avatar Turn Timers & Top Pot Pill
        private Image _hudP1TimerRing;
        private Image _hudP2TimerRing;
        private TMP_Text _hudPotBadgeText;
        private string _kitCategoryFilter = "all";
        private readonly StudioCardSurface[] _kitFilterSurfaces = new StudioCardSurface[5];
        private string _ranksScopeFilter = "global";
        private readonly StudioCardSurface[] _ranksScopeSurfaces = new StudioCardSurface[3];
        private TMP_Text _ranksSelfBarText;

        // Real-Time Zero-Hang Prediction & FIFO Remote Shot Queue
        private readonly Queue<WsShotResultDto> _pendingRemoteShots = new Queue<WsShotResultDto>();
        private WsStateDto _pendingAuthoritativeState = null;
        private bool _localShotInFlight = false;

        // Live 3D Tabletop HUD Refs (Option 3A Hybrid Pass & Play + Option 5A Bigger Board + Auto Queen Banner)
        private TMP_Text _hudP1Name;
        private TMP_Text _hudP2Name;
        private readonly Image[] _hudP1Pips = new Image[9];
        private readonly Image[] _hudP2Pips = new Image[9];
        private TMP_Text _hudTurnLabel;
        private TMP_Text _hudClockText;
        private TMP_Text _hudQueenPillText;
        private TMP_Text _hudToastText;
        private GameObject _bottomBaselineRailCard;
        private GameObject _topBaselineRailCard;
        private TMP_Text _hudRailClearanceText;
        private TMP_Text _hudTopRailClearanceText;
        private Image _hudRailGlowImg;
        private Image _hudTopRailGlowImg;
        private Slider _baselineSlider;
        private Slider _topBaselineSlider;
        private Image _sliderStrikerKnob;
        private Image _topSliderStrikerKnob;
        private GameObject _passPlayModeToggleGo;
        private TMP_Text _passPlayModeToggleLabel;
        private GameObject _queenCelebrationBanner;
        private TMP_Text _queenCelebrationSubText;
        private Coroutine _queenBannerCo;
        private int _lastOfflineBotIndex = -1;
        private Image _hudP1AvatarImg;
        private Image _hudP2AvatarImg;
        private TMP_Text _hudP1AvatarInit;
        private TMP_Text _hudP2AvatarInit;
        private Button _tacPowderBtn;
        private Button _tacPowerShotBtn;
        private Button _tacProSightBtn;
        private TMP_Text _tacPowderLabel;
        private TMP_Text _tacPowerShotLabel;
        private TMP_Text _tacProSightLabel;
        private bool _uiArmedPowder;
        private bool _uiArmedPowerShot;
        private bool _uiArmedProSight;

        // Victory Refs
        private TMP_Text _vicTitleText;
        private TMP_Text _vicSubtitleText;
        private TMP_Text _vicScoreText;
        private TMP_Text _vicEloText;
        private TMP_Text _vicCoinsText;
        private TMP_Text _vicQueenBadgeText;
        private GameObject _vicSocialCtaGo;
        private GameObject _rematchInviteModal;
        private TMP_Text _rematchInviteTitle;
        private TMP_Text _vicRematchBtnTitle;
        private bool _opponentLeftVictory;
        private string _hudRivalDisplayName = "Rival";
        private GameObject _forceUpdateModal;
        private TMP_Text _forceUpdateBodyText;
        private string _forceUpdateStoreUrl = "https://play.google.com/store/apps/details?id=com.emperorsmartsolutions.carromclash";

        // Dynamic Scroll Lists
        private Transform _tricksListRoot;
        private Transform _kitBagGridRoot;
        private Transform _ranksListRoot;
        private TMP_Text _tricksStarsHeader;
        private TMP_Text _kitBagCoinsHeader;

        // Runtime Match State
        private CarromMode _selectedMode = CarromMode.ClassicQueen;
        private int _selectedPlayerCount = 2;
        private bool _isOnlineMatch = false;
        private bool _isPassAndPlay = false;
        private bool _isVsBotOffline = false;
        private CarromBotTier _offlineBotTier = CarromBotTier.ClubRegular;
        private TMP_Text _offlineBotTierLabel;
        private string _activeRoomCode = "";
        private int _localSeat = 0;
        private CarromMatchState _matchState;
        private float _turnClockSec = 25f;
        private int _lastDisplayedClockSec = -1;
        private bool _doubleCoinsClaimed = false;
        private int _lastMatchCoinsWon = 0;
        private int _lastMatchEloDelta = 0;
        private bool _lastMatchQueenCovered = false;
        private bool _dailyPurseClaimed = false;

        private void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
#else
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 120;
#endif
            _sound = FindFirstObjectByType<CarromSoundStudio>();
            _tabletop3D = FindFirstObjectByType<CarromTabletop3D>();
            if (_tabletop3D == null)
            {
                var ttGo = new GameObject("CarromTabletop3DRuntime", typeof(CarromTabletop3D));
                _tabletop3D = ttGo.GetComponent<CarromTabletop3D>();
            }
            _aws = FindFirstObjectByType<CarromAwsClient>();
            _ws = FindFirstObjectByType<CarromDuelSocket>();
            _share = FindFirstObjectByType<CarromShareCardRenderer>();
            _coreClient = FindFirstObjectByType<EssPlatformCoreClient>();
            if (_coreClient == null)
            {
                var coreGo = new GameObject("EssPlatformCoreRuntime", typeof(EssPlatformCoreClient));
                _coreClient = coreGo.GetComponent<EssPlatformCoreClient>();
            }
            _adMob = FindFirstObjectByType<AdMobManager>();
            if (_adMob == null)
            {
                _adMob = gameObject.AddComponent<AdMobManager>();
            }
            CarromBuildConfig buildCfg = Resources.Load<CarromBuildConfig>("CarromBuildConfig");
            string bannerId = buildCfg != null ? buildCfg.androidBannerUnitId : "ca-app-pub-9661048212416719/3281338563";
            string interId = buildCfg != null ? buildCfg.androidInterstitialUnitId : "ca-app-pub-9661048212416719/1395869265";
            string rewardId = buildCfg != null ? buildCfg.androidRewardedUnitId : "ca-app-pub-9661048212416719/9463603533";
            _adMob.ConfigureProductionUnitIds(bannerId, interId, rewardId);
            _adMob.SetAllowBottomBannerInGameplay(true);
            _adMob.OnBannerHeightPxChanged += HandleBannerHeightPxChanged;
            _adMob.OnAdTelemetryEvent += (evType, fmt) =>
            {
                _coreClient?.TrackTelemetryEvent("carrom_clash_021", evType, _save?.deviceKey, _save?.countryCode, $"{{\"format\":\"{fmt}\"}}");
            };
            _adMob.InitializeConsentAndPreload();

            _fontDisplay = Resources.Load<TMP_FontAsset>("Fonts/Outfit-Black SDF") ?? TMP_Settings.defaultFontAsset;
            _fontBody = Resources.Load<TMP_FontAsset>("Fonts/PlusJakartaSans-Bold SDF") ?? TMP_Settings.defaultFontAsset;
            _fontMono = Resources.Load<TMP_FontAsset>("Fonts/JetBrainsMono-Bold SDF") ?? TMP_Settings.defaultFontAsset;
            _roundedSprite = Resources.Load<Sprite>("Art/UI/RoundedCard");
            _circleSprite = Resources.Load<Sprite>("Art/UI/CircleDot");

            _save = CarromSaveStore.Load();
            _dailyHooks = new EssDailyHooksController(_save.dailyHooks, DateTime.UtcNow);
            _sound?.SetAudioSettings(_save.soundMuted, _save.musicMuted, _save.vibrationMuted);
            LoadCosmeticsCatalog();
            _coreClient.FetchGameBootstrap("carrom_clash_021", (boot, slots) =>
            {
                _socialHud?.ApplyRemoteAudioCatalog(slots, globalKillSwitch: false);
            });

            // Initialize True 3D Beveled Tabletop World Camera
            _tabletop3D.Initialize(Camera.main, _sound);
            _tabletop3D.OnLocalShotCommitted += HandleLocalShotCommitted;
            _tabletop3D.OnShotAnimationCompleted += HandleShotAnimationCompleted;
            _tabletop3D.OnStrikerClearanceChanged += HandleStrikerClearanceChanged;
            _tabletop3D.OnStrikerSlideSynced += HandleStrikerSlideSynced;
            _tabletop3D.OnQueenPocketedLive += HandleQueenPocketedLive;

            BuildAllScreens();
            WireWebSocketHandlers();
            RefreshAllHudLabels();
            ShowScreen("lobby");

            _coreClient?.TrackTelemetryEvent("carrom_clash_021", "APP_INSTALL", _save.deviceKey, _save.countryCode);
            _coreClient?.TrackTelemetryEvent("carrom_clash_021", "SESSION_START", _save.deviceKey, _save.countryCode);

            Application.deepLinkActivated += HandleDeepLinkActivated;
            AuthenticateSilently();
            bool isQaRun = false;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            string[] cliArgs = Environment.GetCommandLineArgs();
            for (int i = 0; i < cliArgs.Length; i++)
            {
                if (cliArgs[i].StartsWith("-qaCaptureDir=", StringComparison.OrdinalIgnoreCase))
                {
                    isQaRun = true;
                    string qaDir = cliArgs[i].Substring("-qaCaptureDir=".Length).Trim('"');
                    StartCoroutine(RunVisualQaCaptureSequence(qaDir));
                    break;
                }
            }
#endif
            if (!isQaRun)
            {
                StartCoroutine(CheckForceUpdateGateRoutine());
            }
            if (!string.IsNullOrEmpty(Application.absoluteURL) && Application.absoluteURL.StartsWith("carromclash://oauth", StringComparison.OrdinalIgnoreCase))
            {
                HandleDeepLinkActivated(Application.absoluteURL);
            }
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        private IEnumerator RunVisualQaCaptureSequence(string outDir)
        {
            System.IO.Directory.CreateDirectory(outDir);
            yield return new WaitForSecondsRealtime(0.45f);

            // Simulate realistic bottom AdMob banner dock (140px on 960p) so user sees zero-clip layout!
            HandleBannerHeightPxChanged(88);
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            // 1. Club Lobby
            ShowScreen("lobby");
            yield return CaptureFrame(outDir, "01_lobby.png");

            // 2. Settings Gear Modal (SFX / Club Music / Vibration)
            OpenSettingsModal(inMatch: false);
            yield return CaptureFrame(outDir, "02_settings_modal.png");
            _settingsModal.SetActive(false);

            // 3. City Club Tour
            ShowScreen("tour");
            yield return CaptureFrame(outDir, "03_city_club_tour.png");

            // 4. High-Pulse Live VS Matchmaking
            _vsIsPublicSearch = true;
            _vsMatchLocked = false;
            _vsSearchElapsed = 1.4f;
            if (_vsHeaderText != null) _vsHeaderText.text = "MUMBAI GYMKHANA · CLASSIC QUEEN";
            if (_vsPlayer1Text != null) _vsPlayer1Text.text = $"{_save.displayName} (1,200 ELO)";
            if (_vsPlayer2Text != null) _vsPlayer2Text.text = "Ananya_Club";
            if (_vsPotAmountText != null) _vsPotAmountText.text = "200";
            ShowScreen("vs");
            yield return new WaitForSecondsRealtime(0.25f);
            yield return CaptureFrame(outDir, "04_live_vs_pulse.png");
            _vsIsPublicSearch = false;

            // 5. Dedicated Private Friend Table Modal
            ShowScreen("lobby");
            _activeRoomCode = "CAR-7K9P";
            OpenPrivateRoomModal();
            yield return CaptureFrame(outDir, "05_private_friend_modal.png");
            _privateRoomModal.SetActive(false);

            // 6. Live 3D Gameplay HUD (with Radial Timer, Center 3D Pot, 3D Booster Icons, Zero-Clip Dock)
            _isOnlineMatch = true;
            _isPassAndPlay = false;
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            StartGameplayView(_save.displayName, "Anjali_Pure", CityClubs[0].BoardId);
            _turnClockSec = 18f;
            yield return new WaitForSecondsRealtime(0.25f);
            yield return CaptureFrame(outDir, "06_gameplay_3d_hud.png");

            // 7. High-Contrast Dual-Layer Aiming Overlay Pulled Back on 3D Board!
            _tabletop3D.PreviewHighContrastAimForQa(0.76f, new Vector2(0.24f, 0.97f));
            yield return CaptureFrame(outDir, "07_gameplay_high_contrast_aim.png");

            // 7b. Dubai Majlis Board Contrast + Right-Corner Striker & 1:1 Slider Sync Verification!
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            StartGameplayView(_save.displayName, "Nadia_Dubai", "board_dubai_majlis");
            _tabletop3D.SetStrikerSlideNormalized(0.82f);
            yield return new WaitForSecondsRealtime(0.20f);
            yield return CaptureFrame(outDir, "13_dubai_majlis_corner_striker.png");

            // 8. Safe Leave / Forfeit Confirmation Modal over Gameplay
            OpenLeaveConfirmModal();
            yield return CaptureFrame(outDir, "08_safe_leave_confirm.png");
            _leaveConfirmModal.SetActive(false);

            // 9. Victory Podium (with Rewarded Video 2X Coins, Share & Club Home icons)
            _lastMatchCoinsWon = 200;
            ShowVictoryPodium(true, 24, 11, 24, 200);
            yield return CaptureFrame(outDir, "09_victory_podium.png");

            // 10. Trick Shots Saga (3D Star triplets + 3D Coin rewards)
            CarromSaveStore.UpsertSagaProgress(_save, 1, 3, 2);
            CarromSaveStore.UpsertSagaProgress(_save, 2, 2, 3);
            ShowScreen("tricks");
            yield return CaptureFrame(outDir, "10_trick_shots.png");

            // 11. Kit Bag Armory (5 Category Filter Tabs + 24H Trial Video icon)
            ShowScreen("kitbag");
            yield return CaptureFrame(outDir, "11_kit_bag_armory.png");

            // 12. Club Ranks (Global/India/Club tabs + 3D Gold/Silver/Bronze Medals + Sticky Self Bar)
            ShowScreen("ranks");
            AddRankRow(1, "Arjun_Mumbai", "IN", 2140, 14);
            AddRankRow(2, "Meera_Queen", "IN", 1985, 12);
            AddRankRow(3, "Kenji_Master", "JP", 1890, 11);
            AddRankRow(4, "Panjabi Parvindar", "IN", 1420, 6);
            yield return CaptureFrame(outDir, "12_club_ranks.png");

            Application.Quit(0);
        }

        private IEnumerator CaptureFrame(string outDir, string fileName)
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            int w = Screen.width;
            int h = Screen.height;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply(false, false);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, fileName), tex.EncodeToPNG());
            Destroy(tex);
            yield return new WaitForSecondsRealtime(0.08f);
        }
#endif

        private void OnDestroy()
        {
            Application.deepLinkActivated -= HandleDeepLinkActivated;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && !string.IsNullOrEmpty(_pendingOAuthSessionId) && !_isPollingOAuth)
            {
                StartCoroutine(PollPendingOAuthSessionCoroutine());
            }
            if (hasFocus && _isOnlineMatch && _matchState != null && !_matchState.IsFinished)
            {
                if (_ws != null && _ws.IsConnected)
                {
                    _ws.SendJson("{\"type\":\"SYNC_ROOM_STATE\"}");
                }
                else
                {
                    AuthenticateSilently();
                }
            }
        }

        private void HandleBannerHeightPxChanged(int bannerHeightPx)
        {
            float density = Screen.dpi > 0f ? (Screen.dpi / 160f) : 2.5f;
            int safetyGuardPx = bannerHeightPx > 0 ? Mathf.RoundToInt(14f * density) : 0;
            int totalInsetPx = bannerHeightPx + safetyGuardPx;
            if (_safeAreaFitter != null) _safeAreaFitter.SetExtraBottomPx(totalInsetPx);
            if (_bannerGuardStrip != null)
            {
                _bannerGuardStrip.SetActive(bannerHeightPx > 0);
                var grt = _bannerGuardStrip.GetComponent<RectTransform>();
                float normH = totalInsetPx / (float)Mathf.Max(1, Screen.height);
                grt.anchorMin = new Vector2(0f, 0f);
                grt.anchorMax = new Vector2(1f, Mathf.Clamp(normH, 0f, 0.24f));
            }
            if (_tabletop3D != null)
            {
                _tabletop3D.SetBottomBannerNormInset(totalInsetPx / (float)Mathf.Max(1, Screen.height));
            }
        }

        private Sprite LoadArt(string relPath)
        {
            if (string.IsNullOrEmpty(relPath)) return null;
            if (_artCache.TryGetValue(relPath, out Sprite cached) && cached != null) return cached;

            // 100% Procedural Code-Generated Boards, Strikers, Coins & Royal Sapphire Backdrops (ZERO AI board PNGs!)
            if (relPath.StartsWith("Boards3D/", StringComparison.OrdinalIgnoreCase))
            {
                string boardId = relPath.Substring("Boards3D/".Length);
                Sprite bSp = ProceduralCarromBoardBuilder.GetOrCreateArenaPreviewSprite(boardId, includeMiniRack: true, resolution: 384);
                _artCache[relPath] = bSp;
                return bSp;
            }
            if (relPath.StartsWith("Pieces3D/striker_", StringComparison.OrdinalIgnoreCase))
            {
                string strikerId = relPath.Substring("Pieces3D/".Length);
                Sprite sSp = ProceduralCarromPieces3D.GetStrikerSprite(strikerId);
                _artCache[relPath] = sSp;
                return sSp;
            }
            if (relPath.StartsWith("Pieces3D/", StringComparison.OrdinalIgnoreCase))
            {
                Texture2D pt = relPath.Contains("queen")
                    ? ProceduralCarromPieces3D.GetQueenTexture()
                    : relPath.Contains("black")
                        ? ProceduralCarromPieces3D.GetBlackCoinTexture()
                        : ProceduralCarromPieces3D.GetWhiteCoinTexture();
                Sprite pSp = Sprite.Create(pt, new Rect(0, 0, pt.width, pt.height), new Vector2(0.5f, 0.5f), 100f);
                _artCache[relPath] = pSp;
                return pSp;
            }
            if (relPath.StartsWith("Lounge3D/", StringComparison.OrdinalIgnoreCase))
            {
                Sprite bgSp = ProceduralCarromPieces3D.GetRoyalSapphireBackdropSprite();
                _artCache[relPath] = bgSp;
                return bgSp;
            }

            Sprite sp = Resources.Load<Sprite>($"Art/{relPath}");
            _artCache[relPath] = sp;
            return sp;
        }

        private void Update()
        {
            if (_playScreen != null && _playScreen.activeSelf && _matchState != null && !_matchState.IsFinished && !_tabletop3D.IsAnimating)
            {
                _turnClockSec -= Time.deltaTime;
                if (_turnClockSec < 0f) _turnClockSec = 0f;
                int sec = Mathf.CeilToInt(_turnClockSec);
                if (sec != _lastDisplayedClockSec)
                {
                    _lastDisplayedClockSec = sec;
                    if (_hudClockText != null) _hudClockText.text = $"00:{sec:00}";
                    if (sec >= 1 && sec <= 5) _sound?.PlayTimerHeartbeat(sec);
                }

                // Smooth Radial Avatar Ring Countdown (Emerald -> Gold -> Pulsing Crimson)
                float frac = Mathf.Clamp01(_turnClockSec / 25f);
                Color ringCol = frac > 0.45f ? ColEmeraldBright : frac > 0.22f ? ColGold : Color.Lerp(ColCrimson, Color.white, 0.28f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f)));
                bool p1Active = _matchState.ActiveSeat == _localSeat;
                if (_hudP1TimerRing != null)
                {
                    _hudP1TimerRing.fillAmount = p1Active ? frac : 0f;
                    _hudP1TimerRing.color = ringCol;
                }
                if (_hudP2TimerRing != null)
                {
                    _hudP2TimerRing.fillAmount = !p1Active ? frac : 0f;
                    _hudP2TimerRing.color = ringCol;
                }
            }

            // High-Pulse Live VS Radar Sonar + Challenger Avatar Slot-Reel Animation!
            if (_vsScreen != null && _vsScreen.activeSelf && _vsIsPublicSearch && !_vsMatchLocked)
            {
                _vsSearchElapsed += Time.unscaledDeltaTime;
                if (_vsRadarRing1 != null)
                {
                    float t1 = Mathf.Repeat(_vsSearchElapsed * 0.72f, 1f);
                    float s1 = Mathf.Lerp(0.65f, 1.55f, t1);
                    _vsRadarRing1.localScale = new Vector3(s1, s1, 1f);
                    var i1 = _vsRadarRing1.GetComponent<Image>();
                    if (i1 != null) i1.color = new Color(ColGold.r, ColGold.g, ColGold.b, (1f - t1) * 0.45f);
                }
                if (_vsRadarRing2 != null)
                {
                    float t2 = Mathf.Repeat(_vsSearchElapsed * 0.72f + 0.5f, 1f);
                    float s2 = Mathf.Lerp(0.65f, 1.55f, t2);
                    _vsRadarRing2.localScale = new Vector3(s2, s2, 1f);
                    var i2 = _vsRadarRing2.GetComponent<Image>();
                    if (i2 != null) i2.color = new Color(ColEmeraldBright.r, ColEmeraldBright.g, ColEmeraldBright.b, (1f - t2) * 0.42f);
                }
                if (_vsSearchTimerText != null)
                {
                    int eloBand = 80 + Mathf.Min(240, Mathf.FloorToInt(_vsSearchElapsed * 35f));
                    _vsSearchTimerText.text = $"SEARCHING LIVE PLAYERS  ·  {_vsSearchElapsed:0.0}s  ·  ±{eloBand} ELO";
                }
                _vsReelTickTimer += Time.unscaledDeltaTime;
                if (_vsReelTickTimer >= 0.14f)
                {
                    _vsReelTickTimer = 0f;
                    _vsReelIndex = (_vsReelIndex + 1) % 8;
                    if (_vsP2ReelImg != null) _vsP2ReelImg.sprite = CarromAvatarLoader.GetDefaultCircularCrest(_vsReelIndex + 1);
                    if (_vsPlayer2Text != null)
                    {
                        string[] reelNames = { "Ananya_Club", "Riya_Striker", "Meera_Queen", "Kavya_Pro", "Diya_Mumbai", "Priya_Royal", "Neha_Jaipur", "Zara_Blitz" };
                        _vsPlayer2Text.text = reelNames[_vsReelIndex];
                    }
                    _sound?.PlayMatchmakingTick();
                }
            }

            if (_lobbyScreen != null && _lobbyScreen.activeSelf && _heroTableBreathRect != null)
            {
                float b = 1f + 0.012f * Mathf.Sin(Time.unscaledTime * 1.45f);
                _heroTableBreathRect.localScale = new Vector3(b, b, 1f);
            }

            if ((_lobbyScreen != null && _lobbyScreen.activeSelf) || (_bucketModal != null && _bucketModal.activeSelf))
            {
                _bucketUiTickTimer += Time.unscaledDeltaTime;
                if (_bucketUiTickTimer >= 1.0f)
                {
                    _bucketUiTickTimer = 0f;
                    RefreshDailyHooksUi();
                }
            }
        }

        private void LoadCosmeticsCatalog()
        {
            TextAsset ta = Resources.Load<TextAsset>("carrom_cosmetics");
            if (ta != null) _catalog = JsonUtility.FromJson<CosmeticsCatalogFile>(ta.text);
            if (_catalog == null || _catalog.items == null)
            {
                _catalog = new CosmeticsCatalogFile { version = "1.0.0", zeroPayToWinGuarantee = true, items = Array.Empty<CosmeticItemDto>() };
            }
        }

        private void AuthenticateSilently()
        {
            if (_aws == null) return;
            _aws.AuthenticateGuest(
                _save.deviceKey,
                _save.displayName,
                _save.countryCode,
                auth =>
                {
                    _save.accessToken = auth.accessToken;
                    _save.refreshToken = auth.refreshToken;
                    ApplyServerPlayerDto(auth.player);
                    if (_ws != null && !_ws.IsConnected) _ws.Connect(_aws.GetWebSocketUrl());
                    ShowLobbyToast("6 CITY CLUBS OPEN · EQUAL STRIKER PHYSICS");

                    // Fetch live server OAuth config & trigger automatic Android Google One-Tap login for unlinked guests!
                    _aws.FetchOAuthConfig(cfg =>
                    {
                        _oauthConfig = cfg;
                        bool alreadyLinked = (_save.linkedProviders != null && _save.linkedProviders.Count > 0)
                            || (!string.IsNullOrEmpty(_save.provider) && _save.provider != "guest");
                        if (!alreadyLinked && !_googleAutoPromptedThisSession && cfg != null && cfg.googleConfigured && !string.IsNullOrEmpty(cfg.googleWebClientId))
                        {
                            _googleAutoPromptedThisSession = true;
                            TryStartNativeAndroidGoogleSignIn(autoLaunch: true);
                        }
                    });
                },
                err =>
                {
                    ShowLobbyToast("OFFLINE CLUB MODE · 20 TRICK SHOTS & PRACTICE READY");
                });
        }

        private void ApplyServerPlayerDto(CarromPlayerDto dto)
        {
            if (dto == null) return;
            _save.userId = dto.userId;
            _save.provider = dto.provider;
            _save.displayName = dto.displayName;
            if (!string.IsNullOrEmpty(dto.avatarUrl)) _save.avatarUrl = dto.avatarUrl;
            if (!string.IsNullOrEmpty(dto.avatarProvider)) _save.avatarProvider = dto.avatarProvider;
            _save.countryCode = dto.countryCode;
            _save.playerLevel = dto.playerLevel;
            _save.playerXp = dto.playerXp;
            _save.eloRating = dto.eloRating;
            _save.winStreak = dto.winStreak;
            _save.bestWinStreak = dto.bestWinStreak;
            _save.totalMatches = dto.totalMatches;
            _save.totalWins = dto.totalWins;
            _save.queensCovered = dto.queensCovered;
            _save.coins = dto.coins;
            _save.freezes = dto.freezes;
            _save.equippedStrikerId = dto.equippedStrikerId;
            _save.equippedBoardId = dto.equippedBoardId;
            _save.equippedPuckId = dto.equippedPuckId;
            _save.equippedTrailId = dto.equippedTrailId;
            if (dto.ownedCosmetics != null) _save.ownedCosmetics = new List<string>(dto.ownedCosmetics);
            _save.winChests.Clear();
            if (dto.winChests != null)
            {
                for (int i = 0; i < dto.winChests.Length; i++)
                {
                    _save.winChests.Add(new CarromChestSave
                    {
                        id = dto.winChests[i].id,
                        slotIndex = dto.winChests[i].slotIndex,
                        rarity = dto.winChests[i].rarity,
                        unlocksAtIso = dto.winChests[i].unlocksAt
                    });
                }
            }
            CarromSaveStore.Save(_save);
            RefreshAllHudLabels();
        }

        private void WireWebSocketHandlers()
        {
            if (_ws == null) return;
            _ws.OnMessage += HandleWsMessage;
            _ws.OnDisconnected += _ => ShowLobbyToast("RECONNECTING TO CLUB LOUNGE...");
        }

        private void HandleWsMessage(string type, string rawJson)
        {
            if (type == "ROOM_CREATED")
            {
                var dto = JsonUtility.FromJson<WsRoomCreatedDto>(rawJson);
                _activeRoomCode = dto.roomCode;
                if (_vsRoomCodeText != null) _vsRoomCodeText.text = dto.roomCode;
                if (_vsStatusText != null) _vsStatusText.text = $"SHARE TABLE CODE {dto.roomCode} · WAITING FOR FRIEND";
                if (_privateRoomModal != null) _privateRoomModal.SetActive(true);
            }
            else if (type == "MATCH_STARTED")
            {
                var dto = JsonUtility.FromJson<WsMatchStartedDto>(rawJson);
                _isOnlineMatch = true;
                _activeRoomCode = dto.roomCode ?? "";
                _pendingRemoteShots.Clear();
                _pendingAuthoritativeState = null;
                _localShotInFlight = false;
                if (_privateRoomModal != null) _privateRoomModal.SetActive(false);

                CarromMode m = dto.mode == "disc_pool" ? CarromMode.DiscPool : dto.mode == "freestyle" ? CarromMode.Freestyle : CarromMode.ClassicQueen;
                _matchState = CarromEngine.CreateStandardMatch(m, dto.playerCount);
                _localSeat = 0;
                string p1 = _save.displayName;
                string p2 = "Challenger";
                if (dto.seats != null)
                {
                    for (int i = 0; i < dto.seats.Length; i++)
                    {
                        if (dto.seats[i].userId == _save.userId) _localSeat = dto.seats[i].seat;
                        if (dto.seats[i].seat == 0 && !string.IsNullOrEmpty(dto.seats[i].displayName)) p1 = dto.seats[i].displayName;
                        if (dto.seats[i].seat == 1 && !string.IsNullOrEmpty(dto.seats[i].displayName)) p2 = dto.seats[i].displayName;
                    }
                }
                string boardId = CityClubs[_selectedClubIndex].BoardId;
                if (_vsScreen != null && _vsScreen.activeSelf && _vsIsPublicSearch)
                {
                    if (_vsLockLaunchCo != null) StopCoroutine(_vsLockLaunchCo);
                    _vsLockLaunchCo = StartCoroutine(LaunchLockedVsMatchRoutine(p1, p2, boardId));
                }
                else
                {
                    StartGameplayView(p1, p2, boardId);
                }
            }
            else if (type == "SHOT_RESULT")
            {
                var dto = JsonUtility.FromJson<WsShotResultDto>(rawJson);
                if (_matchState == null || dto == null || dto.cmd == null) return;

                // Own shot echo while Frame-0 local prediction is already rolling -> store authoritative snapshot only!
                if (dto.seat == _localSeat && _localShotInFlight)
                {
                    _localShotInFlight = false;
                    _pendingAuthoritativeState = dto.state;
                    if (!_tabletop3D.IsAnimating && _pendingAuthoritativeState != null)
                    {
                        ApplyAuthoritativeServerState(_pendingAuthoritativeState);
                        _pendingAuthoritativeState = null;
                    }
                    return;
                }

                // Remote or Bot shot arriving while previous shot is still rolling -> queue in FIFO so it NEVER hangs!
                if (_tabletop3D.IsAnimating)
                {
                    _pendingRemoteShots.Enqueue(dto);
                    return;
                }

                StartQueuedRemoteShot(dto);
            }
            else if (type == "ROOM_STATE_SYNC")
            {
                var dto = JsonUtility.FromJson<WsRoomStateSyncDto>(rawJson);
                if (_matchState != null && dto != null && dto.state != null && !_tabletop3D.IsAnimating)
                {
                    ApplyAuthoritativeServerState(dto.state);
                }
            }
            else if (type == "SHOT_REJECTED" || type == "ERROR")
            {
                _localShotInFlight = false;
                var err = JsonUtility.FromJson<WsErrorDto>(rawJson);
                if (_matchState != null && !_tabletop3D.IsAnimating)
                {
                    _tabletop3D.SetCanShoot(_matchState.ActiveSeat == _localSeat);
                    _ws?.SendJson("{\"type\":\"SYNC_ROOM_STATE\"}");
                }
                if (_hudToastText != null && err != null && !string.IsNullOrEmpty(err.rejectReason))
                {
                    _hudToastText.text = $"SYNCING TURN ({err.rejectReason})";
                }
            }
            else if (type == "EMOTE")
            {
                var dto = JsonUtility.FromJson<WsEmoteDto>(rawJson);
                if (_hudToastText != null && dto != null) _hudToastText.text = $"SEAT {dto.seat + 1}: {dto.emote.ToUpperInvariant()}";
            }
            else if (type == "CHAT_MESSAGE" || type == "CHAT_BROADCAST")
            {
                var dto = JsonUtility.FromJson<WsSocialChatInboundDto>(rawJson);
                if (dto != null) _socialHud?.ReceiveRemoteChat(dto.senderId ?? $"seat_{dto.seat}", dto.senderName ?? $"Seat {dto.seat + 1}", dto.text ?? "", dto.isQuick ? "quick" : "chat");
            }
            else if (type == "AUDIO_MEME")
            {
                var dto = JsonUtility.FromJson<WsSocialAudioInboundDto>(rawJson);
                if (dto != null)
                {
                    _sound?.PlayVoiceMeme(dto.clipId);
                    _socialHud?.ReceiveRemoteAudioMeme(dto.senderId ?? $"seat_{dto.seat}", dto.senderName ?? $"Seat {dto.seat + 1}", dto.label ?? dto.clipId ?? "Club Audio");
                }
            }
            else if (type == "GIFT_THROW")
            {
                var dto = JsonUtility.FromJson<WsSocialGiftInboundDto>(rawJson);
                if (dto != null)
                {
                    _sound?.PlayChestSparkle();
                    _socialHud?.ReceiveRemoteGift(dto.senderId ?? $"seat_{dto.seat}", dto.senderName ?? $"Seat {dto.seat + 1}", dto.label ?? dto.giftId ?? "Cutting Chai");
                }
            }
            else if (type == "MATCH_FINISHED")
            {
                var dto = JsonUtility.FromJson<WsMatchFinishedDto>(rawJson);
                if (_matchState != null && dto != null)
                {
                    int localTeam = CarromEngine.GetTeamForSeat(_localSeat, _matchState.PlayerCount);
                    bool won = dto.winnerTeam == localTeam;
                    int prize = CityClubs[_selectedClubIndex].PrizeCoins;
                    if (won && !dto.antiFarmSuppressed && _dailyHooks != null)
                    {
                        _dailyHooks.AwardOnlineMatchGoldenKey(out _);
                        CarromSaveStore.Save(_save);
                    }
                    ShowVictoryPodium(won, dto.team0Score, dto.team1Score, dto.antiFarmSuppressed ? 0 : (won ? 24 : -18), won && !dto.antiFarmSuppressed ? prize : 0);
                }
            }
            else if (type == "REMATCH_INVITE")
            {
                var dto = JsonUtility.FromJson<WsRematchInviteDto>(rawJson);
                string who = dto != null && !string.IsNullOrEmpty(dto.fromName) ? dto.fromName : _hudRivalDisplayName;
                if (_rematchInviteTitle != null) _rematchInviteTitle.text = $"{who} WANTS A REMATCH!";
                if (_rematchInviteModal != null) _rematchInviteModal.SetActive(true);
                _sound?.PlayTap();
            }
            else if (type == "REMATCH_DECLINED")
            {
                if (_rematchInviteModal != null) _rematchInviteModal.SetActive(false);
                if (_vicSubtitleText != null) _vicSubtitleText.text = "RIVAL DECLINED REMATCH · START A NEW TABLE!";
                if (_vicRematchBtnTitle != null) _vicRematchBtnTitle.text = "FIND NEW MATCH";
                _opponentLeftVictory = true;
            }
            else if (type == "OPPONENT_LEFT")
            {
                if (_rematchInviteModal != null) _rematchInviteModal.SetActive(false);
                _opponentLeftVictory = true;
                if (_vicSubtitleText != null) _vicSubtitleText.text = "OPPONENT LEFT TABLE · FIND NEW MATCH NOW";
                if (_vicRematchBtnTitle != null) _vicRematchBtnTitle.text = "FIND NEW MATCH";
                if (_hudToastText != null) _hudToastText.text = "OPPONENT LEFT TABLE";
            }
        }

        private void StartQueuedRemoteShot(WsShotResultDto dto)
        {
            if (_matchState == null || dto == null || dto.cmd == null) return;
            _pendingAuthoritativeState = dto.state;
            var cmd = new ShotCommand
            {
                Seat = dto.seat,
                StrikerSlideMicro = dto.cmd.strikerSlideMicro,
                AimDirXMicro = dto.cmd.aimDirXMicro,
                AimDirYMicro = dto.cmd.aimDirYMicro,
                PowerMicro = dto.cmd.powerMicro,
                UseBoricPowder = dto.cmd.useBoricPowder,
                UsePowerShot = dto.cmd.usePowerShot,
                UseProSight = dto.cmd.useProSight
            };
            ShotRejectReason rej = _tabletop3D.StartLiveShot(_matchState, cmd);
            if (rej != ShotRejectReason.None && _pendingAuthoritativeState != null)
            {
                // Fallback direct state reconciliation so match can NEVER freeze!
                ApplyAuthoritativeServerState(_pendingAuthoritativeState);
                _pendingAuthoritativeState = null;
            }
        }

        private void ApplyAuthoritativeServerState(WsStateDto s)
        {
            if (_matchState == null || s == null) return;
            _matchState.ActiveSeat = s.activeSeat;
            _matchState.TurnNumber = s.turnNumber;
            _matchState.ShotCount = s.shotCount;
            _matchState.QueenState = (QueenState)s.queenState;
            _matchState.Team0Score = s.team0Score;
            _matchState.Team1Score = s.team1Score;
            _matchState.PowderTurnsRemaining = s.powderTurnsRemaining;
            _matchState.PowderUsedMask = s.powderUsedMask;
            _matchState.PowerShotUsedMask = s.powerShotUsedMask;
            _matchState.ProSightUsedMask = s.proSightUsedMask;
            _matchState.IsFinished = s.isFinished;
            _matchState.WinnerTeam = s.winnerTeam;
            if (s.pieces != null)
            {
                for (int i = 0; i < s.pieces.Length; i++)
                {
                    WsPieceStateDto sp = s.pieces[i];
                    for (int j = 0; j < _matchState.Pieces.Count; j++)
                    {
                        if (_matchState.Pieces[j].Id == sp.id)
                        {
                            _matchState.Pieces[j].X = sp.x;
                            _matchState.Pieces[j].Y = sp.y;
                            _matchState.Pieces[j].Pocketed = sp.pocketed;
                            _matchState.Pieces[j].Vx = 0L;
                            _matchState.Pieces[j].Vy = 0L;
                            break;
                        }
                    }
                }
            }
            _tabletop3D.SyncVisualPositionsFromState();
            bool myTurn = _matchState.ActiveSeat == _localSeat && !_matchState.IsFinished;
            _tabletop3D.SetCanShoot(myTurn);
            UpdateGameplayHud();
        }

        private IEnumerator LaunchLockedVsMatchRoutine(string p1, string p2, string boardId)
        {
            _vsMatchLocked = true;
            _sound?.PlayMatchLocked();
            if (_vsPlayer2Text != null) _vsPlayer2Text.text = p2;
            if (_vsSearchTimerText != null) _vsSearchTimerText.text = "CHALLENGER LOCKED  ·  STAKING PRIZE POT!";
            if (_vsP2ReelImg != null) _vsP2ReelImg.sprite = CarromAvatarLoader.GetDefaultCircularCrest(Mathf.Abs(p2.GetHashCode()) % 8);
            if (_coinFlyVfx != null && _vsPotAmountText != null)
            {
                var potRt = _vsPotAmountText.rectTransform;
                _coinFlyVfx.PlayCoinBurst(new Vector3(Screen.width * 0.25f, Screen.height * 0.68f, 0f), potRt, null, 0, 0, 8);
                _coinFlyVfx.PlayCoinBurst(new Vector3(Screen.width * 0.75f, Screen.height * 0.38f, 0f), potRt, null, 0, 0, 8);
            }
            yield return new WaitForSecondsRealtime(0.95f);
            _vsIsPublicSearch = false;
            _vsMatchLocked = false;
            StartGameplayView(p1, p2, boardId);
        }

        // ==================== MODE & CITY CLUB LAUNCHERS ====================

        private void StartSelectedCityClubMatch()
        {
            _sound?.PlayTap();
            _isPassAndPlay = false;
            _isVsBotOffline = false;
            CityClubDef club = CityClubs[_selectedClubIndex];
            string modeWire = _selectedMode == CarromMode.DiscPool ? "disc_pool" : _selectedMode == CarromMode.Freestyle ? "freestyle" : "classic_queen";

            if (_ws != null && _ws.IsConnected)
            {
                _vsIsPublicSearch = true;
                _vsMatchLocked = false;
                _vsSearchElapsed = 0f;
                _vsReelTickTimer = 0f;
                if (_vsHeaderText != null) _vsHeaderText.text = $"{club.Name} · {(_selectedPlayerCount == 4 ? "2v2 PAIRS" : modeWire.Replace("_", " ").ToUpperInvariant())}";
                if (_vsPlayer1Text != null) _vsPlayer1Text.text = $"{_save.displayName} ({_save.eloRating} ELO)";
                if (_vsPlayer2Text != null) _vsPlayer2Text.text = "SCANNING CLUB...";
                if (_vsPotAmountText != null) _vsPotAmountText.text = $"{club.PrizeCoins:N0}";
                if (_vsSearchTimerText != null) _vsSearchTimerText.text = "SEARCHING LIVE PLAYERS  ·  0.0s";
                if (_vsStatusText != null) _vsStatusText.text = $"ENTRY {club.EntryCoins:N0} + {club.EntryCoins:N0}  ->  {club.PrizeCoins:N0} CLUB POT";
                ShowScreen("vs");
                _ws.SendJson($"{{\"type\":\"JOIN_QUEUE\",\"mode\":\"{modeWire}\",\"playerCount\":{_selectedPlayerCount},\"allowBotFallback\":true}}");
            }
            else
            {
                StartOfflineVsBot();
            }
        }

        private void StartOfflinePassAndPlay(int playerCount)
        {
            _sound?.PlayTap();
            if (_offlinePickerModal != null) _offlinePickerModal.SetActive(false);
            _isOnlineMatch = false;
            _isPassAndPlay = true;
            _isVsBotOffline = false;
            _selectedPlayerCount = playerCount == 4 ? 4 : 2;
            _matchState = CarromEngine.CreateStandardMatch(_selectedMode, _selectedPlayerCount);
            _localSeat = 0;
            CityClubDef club = CityClubs[_selectedClubIndex];
            string p1 = _selectedPlayerCount == 4 ? "Team A (S/N)" : "Player 1 (S)";
            string p2 = _selectedPlayerCount == 4 ? "Team B (E/W)" : "Player 2 (N)";
            StartGameplayView(p1, p2, club.BoardId);
            if (_hudToastText != null) _hudToastText.text = "";
        }

        private void StartOfflineVsBot()
        {
            _sound?.PlayTap();
            if (_offlinePickerModal != null) _offlinePickerModal.SetActive(false);
            _isOnlineMatch = false;
            _isPassAndPlay = false;
            _isVsBotOffline = true;
            _matchState = CarromEngine.CreateStandardMatch(_selectedMode, 2);
            _localSeat = 0;
            OfflineFemaleBotProfile bot = CarromOfflineBotRoster.PickRandomNearElo(_save.eloRating, _lastOfflineBotIndex);
            _lastOfflineBotIndex = bot.Index;
            CityClubDef club = CityClubs[_selectedClubIndex];
            StartGameplayView(_save.displayName, bot.DisplayName, club.BoardId);
            RefreshMatchAvatars(_save.avatarUrl, "", _save.displayName, bot.DisplayName, bot.Index);
            if (_hudToastText != null) _hudToastText.text = $"VS {bot.DisplayName.ToUpperInvariant()} · {bot.CityClub.ToUpperInvariant()}";
        }

        private void OpenPrivateRoomModal()
        {
            _sound?.PlayTap();
            _vsIsPublicSearch = false;
            if (_vsRoomCodeText != null) _vsRoomCodeText.text = string.IsNullOrEmpty(_activeRoomCode) ? "CAR-XXXX" : _activeRoomCode;
            if (_vsStatusText != null) _vsStatusText.text = "HOST OR ENTER FRIEND CODE · ANDROID / iOS / WEB CROSS-PLAY";
            if (_privateRoomModal != null) _privateRoomModal.SetActive(true);
        }

        private void CreatePrivateRoomAction()
        {
            _sound?.PlayTap();
            if (_ws == null || !_ws.IsConnected)
            {
                _vsStatusText.text = "CONNECTING TO CLUB LOUNGE... TRY AGAIN IN 1S";
                AuthenticateSilently();
                return;
            }
            string modeWire = _selectedMode == CarromMode.DiscPool ? "disc_pool" : _selectedMode == CarromMode.Freestyle ? "freestyle" : "classic_queen";
            _ws.SendJson($"{{\"type\":\"CREATE_ROOM\",\"mode\":\"{modeWire}\",\"playerCount\":{_selectedPlayerCount}}}");
        }

        private void JoinPrivateRoomAction()
        {
            _sound?.PlayTap();
            string code = _joinCodeInput != null ? _joinCodeInput.text.Trim().ToUpperInvariant() : "";
            if (code.Length != 8 || !code.StartsWith("CAR-"))
            {
                _vsStatusText.text = "ENTER VALID TABLE CODE (E.G. CAR-7K9P)";
                return;
            }
            if (_ws == null || !_ws.IsConnected)
            {
                _vsStatusText.text = "OFFLINE — CANNOT JOIN REMOTE TABLE";
                return;
            }
            _ws.SendJson($"{{\"type\":\"JOIN_ROOM\",\"roomCode\":\"{code}\"}}");
        }

        private void StartTrickShotLevel(int levelId)
        {
            _sound?.PlayTap();
            TrickShotDefinition def = CarromTrickShotCatalog.GetById(levelId);
            if (def == null) return;
            _isOnlineMatch = false;
            _localSeat = 0;
            _matchState = CarromEngine.CreateTrickShotMatch(def);
            string trickBoard = def.Chapter >= 3 ? "board_delhi_durbar" : def.Chapter == 2 ? "board_kolkata_parlour" : "board_kyoto_bamboo";
            StartGameplayView(_save.displayName, $"PAR {def.ParShots} · BOARD {def.Id}", trickBoard);
        }

        private void StartGameplayView(string p1Name, string p2Name, string boardOverrideId)
        {
            ShowScreen("play");
            _opponentLeftVictory = false;
            if (_rematchInviteModal != null) _rematchInviteModal.SetActive(false);
            if (_vicRematchBtnTitle != null) _vicRematchBtnTitle.text = "RE-RACK & REMATCH";
            _hudRivalDisplayName = string.IsNullOrEmpty(p2Name) ? "Rival" : p2Name;
            _hudP1Name.text = _isOnlineMatch ? _save.displayName : p1Name;
            _hudP2Name.text = _hudRivalDisplayName;
            _turnClockSec = 25f;
            _lastDisplayedClockSec = 25;
            if (_hudClockText != null) _hudClockText.text = "00:25";
            if (_hudPotBadgeText != null)
            {
                _hudPotBadgeText.text = _isOnlineMatch
                    ? $"{CityClubs[_selectedClubIndex].PrizeCoins:N0}"
                    : (_matchState != null && _matchState.Mode == CarromMode.TrickShot ? "TRICK" : "FREE");
            }
            if (_hudToastText != null) _hudToastText.text = "";
            if (_queenCelebrationBanner != null) _queenCelebrationBanner.SetActive(false);

            Sprite knobSprite = LoadArt($"Pieces3D/{_save.equippedStrikerId}") ?? LoadArt("Pieces3D/striker_cobalt_comet");
            if (_sliderStrikerKnob != null && knobSprite != null)
            {
                _sliderStrikerKnob.sprite = knobSprite;
                _sliderStrikerKnob.color = Color.white;
            }
            if (_topSliderStrikerKnob != null && knobSprite != null)
            {
                _topSliderStrikerKnob.sprite = knobSprite;
                _topSliderStrikerKnob.color = Color.white;
            }

            string boardToUse = !string.IsNullOrEmpty(boardOverrideId) ? boardOverrideId : _save.equippedBoardId;
            _tabletop3D.ApplyBoardTheme(boardToUse, _save.equippedStrikerId);

            // P0 ONLINE PERSPECTIVE GUARANTEE:
            // In Online 1v1 & 2v2, ALWAYS rotate camera to _localSeat so YOUR striker is ALWAYS at the BOTTOM rail!
            float initialYaw = _isOnlineMatch
                ? CarromTabletop3D.ComputeCameraYawForSeat(_localSeat, _matchState.PlayerCount)
                : (_isPassAndPlay && _save.passPlayRotateBoard
                    ? CarromTabletop3D.ComputeCameraYawForSeat(_matchState.ActiveSeat, _matchState.PlayerCount)
                    : 0f);
            _tabletop3D.SetBoardCameraYaw(initialYaw, instant: true);

            bool myTurn = _matchState.ActiveSeat == _localSeat;
            _tabletop3D.BindMatchState(_matchState, _localSeat, myTurn, _save.equippedStrikerId);
            HandleStrikerSlideSynced(_tabletop3D.CurrentSlideNormalized);
            _socialHud?.ConfigureMatchContext(string.IsNullOrEmpty(_activeRoomCode) ? "carrom_table" : _activeRoomCode, _save.displayName, _hudRivalDisplayName, _save.isUnder13QuickChatOnly);
            if (_passPlayModeToggleGo != null) _passPlayModeToggleGo.SetActive(_isPassAndPlay);
            if (_hudClockText != null) _hudClockText.gameObject.SetActive(!_isPassAndPlay);
            RefreshPassAndPlayRails();
            UpdateGameplayHud();
        }

        private void TogglePassPlayCameraMode()
        {
            _sound?.PlayTap();
            _save.passPlayRotateBoard = !_save.passPlayRotateBoard;
            CarromSaveStore.Save(_save);
            if (_isPassAndPlay && _matchState != null)
            {
                float targetYaw = _save.passPlayRotateBoard
                    ? CarromTabletop3D.ComputeCameraYawForSeat(_matchState.ActiveSeat, _matchState.PlayerCount)
                    : 0f;
                _tabletop3D.SetBoardCameraYaw(targetYaw, instant: false);
            }
            RefreshPassAndPlayRails();
            if (_hudToastText != null)
            {
                _hudToastText.text = _save.passPlayRotateBoard
                    ? "ROTATE-BOARD MODE · CAMERA ORBITS TO ACTIVE PLAYER"
                    : "FACE-TO-FACE MODE · P1 BOTTOM RAIL <-> P2 TOP RAIL";
            }
        }

        private void RefreshPassAndPlayRails()
        {
            if (_passPlayModeToggleLabel != null)
            {
                _passPlayModeToggleLabel.text = _save.passPlayRotateBoard ? "180° ON" : "FLIP 180°";
            }
            if (_bottomBaselineRailCard == null || _topBaselineRailCard == null) return;

            bool faceToFaceTopTurn = _isPassAndPlay && !_save.passPlayRotateBoard && _matchState != null &&
                ((_matchState.PlayerCount == 2 && _matchState.ActiveSeat == 1) ||
                 (_matchState.PlayerCount == 4 && _matchState.ActiveSeat == 2));

            _bottomBaselineRailCard.SetActive(!faceToFaceTopTurn);
            _topBaselineRailCard.SetActive(faceToFaceTopTurn);
        }

        private void HandleQueenPocketedLive()
        {
            _sound?.PlayVoiceMeme("meme_rani_to_pappa_ni");
            if (_queenBannerCo != null) StopCoroutine(_queenBannerCo);
            _queenBannerCo = StartCoroutine(ShowQueenCelebrationBannerRoutine("RANI TO PAPPA NI!", "RED QUEEN POCKETED · COVER TO SCORE +3!"));
        }

        private IEnumerator ShowQueenCelebrationBannerRoutine(string title, string sub)
        {
            if (_queenCelebrationBanner == null) yield break;
            if (_queenCelebrationSubText != null) _queenCelebrationSubText.text = sub;
            _queenCelebrationBanner.SetActive(true);
            var rt = _queenCelebrationBanner.GetComponent<RectTransform>();
            float t = 0f;
            while (t < 0.24f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.24f);
                float pop = Mathf.LerpUnclamped(0.55f, 1.06f, 1f - Mathf.Pow(1f - u, 3f));
                rt.localScale = new Vector3(pop, pop, 1f);
                yield return null;
            }
            rt.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(1.95f);
            _queenCelebrationBanner.SetActive(false);
        }

        private void HandleStrikerClearanceChanged(bool clear)
        {
            string msg = clear ? "CLEAR · PULL BACK ON STRIKER" : "ADJUSTING PAST COIN";
            Color col = clear ? ColEmeraldBright : ColGold;
            Color glow = clear ? new Color(0.165f, 0.776f, 0.455f, 0.48f) : new Color(0.961f, 0.780f, 0.357f, 0.45f);
            if (_hudRailClearanceText != null) { _hudRailClearanceText.text = msg; _hudRailClearanceText.color = col; }
            if (_hudTopRailClearanceText != null) { _hudTopRailClearanceText.text = msg; _hudTopRailClearanceText.color = col; }
            if (_hudRailGlowImg != null) _hudRailGlowImg.color = glow;
            if (_hudTopRailGlowImg != null) _hudTopRailGlowImg.color = glow;
        }

        private void HandleLocalShotCommitted(ShotCommand cmd)
        {
            if (_matchState == null || _matchState.IsFinished) return;
            _uiArmedPowder = false;
            _uiArmedPowerShot = false;
            _uiArmedProSight = false;
            if (_isOnlineMatch && _ws != null && _ws.IsConnected)
            {
                _tabletop3D.SetCanShoot(false);
                _tabletop3D.ClearArmedTactics();
                // Instant Frame-0 local prediction (0ms release lag!) + authoritative server reconciliation on settle
                ShotRejectReason localRej = _tabletop3D.StartLiveShot(_matchState, cmd);
                if (localRej != ShotRejectReason.None)
                {
                    _tabletop3D.SetCanShoot(true);
                    if (_hudToastText != null) _hudToastText.text = $"ADJUST STRIKER POSITION ({localRej})";
                    return;
                }
                _localShotInFlight = true;
                string bPow = cmd.UseBoricPowder ? "true" : "false";
                string bPwr = cmd.UsePowerShot ? "true" : "false";
                string bSgh = cmd.UseProSight ? "true" : "false";
                _ws.SendJson(
                    $"{{\"type\":\"SUBMIT_SHOT\",\"strikerSlideMicro\":{cmd.StrikerSlideMicro},\"aimDirXMicro\":{cmd.AimDirXMicro},\"aimDirYMicro\":{cmd.AimDirYMicro},\"powerMicro\":{cmd.PowerMicro},\"useBoricPowder\":{bPow},\"usePowerShot\":{bPwr},\"useProSight\":{bSgh}}}");
                RefreshTacticalDock();
                return;
            }

            ShotRejectReason reject = _tabletop3D.StartLiveShot(_matchState, cmd);
            RefreshTacticalDock();
            if (reject != ShotRejectReason.None)
            {
                _hudToastText.text = $"ADJUST STRIKER POSITION ({reject})";
            }
        }

        private void HandleShotAnimationCompleted(ShotOutcome outcome)
        {
            if (_matchState == null) return;
            if (_isOnlineMatch && _pendingAuthoritativeState != null)
            {
                WsStateDto syncState = _pendingAuthoritativeState;
                _pendingAuthoritativeState = null;
                ApplyAuthoritativeServerState(syncState);
            }
            if (_isOnlineMatch && _pendingRemoteShots.Count > 0)
            {
                StartQueuedRemoteShot(_pendingRemoteShots.Dequeue());
                return;
            }

            _turnClockSec = 25f;
            _lastDisplayedClockSec = 25;
            if (_hudClockText != null) _hudClockText.text = "00:25";
            UpdateGameplayHud();

            if (_matchState.IsFinished)
            {
                if (_matchState.Mode == CarromMode.TrickShot)
                {
                    bool won = _matchState.WinnerTeam == 0;
                    TrickShotDefinition def = CarromTrickShotCatalog.GetById(_matchState.TrickShotId);
                    int reward = won && def != null ? def.CoinReward : 0;
                    if (won)
                    {
                        CarromSaveStore.UpsertSagaProgress(_save, _matchState.TrickShotId, _matchState.TrickStarsEarned, _matchState.ShotCount);
                        _save.coins += reward;
                        CarromSaveStore.Save(_save);
                        _aws?.SyncTrickShotCompletion(_matchState.TrickShotId, _matchState.TrickStarsEarned, _matchState.ShotCount, ApplyServerPlayerDto, _ => { });
                    }
                    ShowVictoryPodium(won, _matchState.Team0Score, _matchState.TrickParShots, 0, reward);
                }
                else if (!_isOnlineMatch)
                {
                    bool won = _matchState.WinnerTeam == 0;
                    // Offline vs. Online Anti-Cheat Economy Split: Pass & Play & vs Bot grant Practice XP ONLY (0 coins, 0 ELO, 0 Keys)
                    EssOfflinePracticeResult practice = _dailyHooks != null
                        ? _dailyHooks.RecordOfflinePracticeMatch(DateTime.UtcNow, won ? 45 : 25)
                        : new EssOfflinePracticeResult { AwardedXp = 30, DailyCapXp = 300 };
                    _save.playerXp += practice.AwardedXp;
                    _save.totalMatches++;
                    CarromSaveStore.Save(_save);
                    ShowVictoryPodium(won, _matchState.Team0Score, _matchState.Team1Score, 0, 0);
                    if (_vicQueenBadgeText != null)
                        _vicQueenBadgeText.text = $"OFFLINE PRACTICE · +{practice.AwardedXp} XP ({practice.DailyUsedXp}/{practice.DailyCapXp} TODAY · COINS ONLINE)";
                }
                return;
            }

            if (outcome != null && outcome.StrikerFouled)
            {
                _sound?.PlayVoiceMeme("meme_striker_gayo");
            }

            if (_isPassAndPlay)
            {
                _localSeat = _matchState.ActiveSeat;
                _tabletop3D.SetLocalSeatForPassAndPlay(_localSeat, rotateCameraToSeat: _save.passPlayRotateBoard);
                _tabletop3D.SetCanShoot(true);
                HandleStrikerSlideSynced(_tabletop3D.CurrentSlideNormalized);
                RefreshPassAndPlayRails();
                CarromBaselineSpec b = CarromWorldGeometry.GetBaselineForSeat(_matchState.ActiveSeat, _matchState.PlayerCount);
                if (_hudTurnLabel != null) _hudTurnLabel.text = $"P{_matchState.ActiveSeat + 1} · {b.Name}";
                if (_hudToastText != null) _hudToastText.text = _save.passPlayRotateBoard
                    ? $"BOARD ROTATED -> PLAYER {_matchState.ActiveSeat + 1} ({b.Name} BASELINE)"
                    : $"PLAYER {_matchState.ActiveSeat + 1}'S TURN · SLIDE ON {b.Name} RAIL!";
                return;
            }

            bool myTurn = _matchState.ActiveSeat == _localSeat;
            _tabletop3D.SetCanShoot(myTurn);

            if (!_isOnlineMatch && !myTurn && _matchState.Mode != CarromMode.TrickShot)
            {
                Invoke(nameof(ExecuteOfflineBotTurn), 0.65f);
            }
        }

        private void HandleStrikerSlideSynced(float slideNorm)
        {
            float clamped = Mathf.Clamp(slideNorm, -1f, 1f);
            if (_baselineSlider != null) _baselineSlider.SetValueWithoutNotify(clamped);
            if (_topBaselineSlider != null) _topBaselineSlider.SetValueWithoutNotify(clamped);
        }

        private void ExecuteOfflineBotTurn()
        {
            if (_matchState == null || _matchState.IsFinished || _matchState.ActiveSeat == _localSeat) return;
            ShotCommand cmd = CarromBotBrain.ComputeShot(_matchState, _offlineBotTier);
            float pwr = Mathf.Clamp01((float)cmd.PowerMicro / CarromFixedMath.SCALE);
            _sound?.PlayStrikerFlick(pwr);
            _tabletop3D.StartLiveShot(_matchState, cmd);
        }

        private void UpdateGameplayHud()
        {
            if (_matchState == null) return;

            int whitePocketed = 0;
            int blackPocketed = 0;
            for (int i = 0; i < _matchState.Pieces.Count; i++)
            {
                var p = _matchState.Pieces[i];
                if (!p.Pocketed) continue;
                if (p.Kind == PieceKind.White) whitePocketed++;
                else if (p.Kind == PieceKind.Black) blackPocketed++;
            }

            int localTeam = _isOnlineMatch
                ? CarromEngine.GetTeamForSeat(_localSeat, _matchState.PlayerCount)
                : 0;
            int myPocketed = localTeam == 0 ? whitePocketed : blackPocketed;
            int rivalPocketed = localTeam == 0 ? blackPocketed : whitePocketed;
            string myColorTag = localTeam == 0 ? "WHT" : "BLK";
            string rivalColorTag = localTeam == 0 ? "BLK" : "WHT";

            if (_hudP1Name != null)
            {
                string baseN = _save.displayName.Length > 9 ? _save.displayName.Substring(0, 9) : _save.displayName;
                _hudP1Name.text = _matchState.Mode == CarromMode.TrickShot
                    ? $"{baseN} · {_matchState.Team0Score}"
                    : $"{baseN} ({myColorTag}) {myPocketed}/9";
            }
            if (_hudP2Name != null)
            {
                if (_matchState.Mode == CarromMode.TrickShot)
                {
                    _hudP2Name.text = $"SHOT {_matchState.ShotCount}/{_matchState.TrickMaxShots}";
                }
                else
                {
                    string rivN = string.IsNullOrEmpty(_hudRivalDisplayName) ? "Rival" : (_hudRivalDisplayName.Length > 9 ? _hudRivalDisplayName.Substring(0, 9) : _hudRivalDisplayName);
                    _hudP2Name.text = $"{rivN} ({rivalColorTag}) {rivalPocketed}/9";
                }
            }

            Color myPipOn = localTeam == 0 ? ColInk : ColGold;
            Color rivalPipOn = localTeam == 0 ? ColGold : ColInk;
            for (int i = 0; i < 9; i++)
            {
                if (_hudP1Pips[i] != null)
                {
                    _hudP1Pips[i].color = i < myPocketed ? myPipOn : new Color(1f, 1f, 1f, 0.14f);
                }
                if (_hudP2Pips[i] != null)
                {
                    _hudP2Pips[i].color = i < rivalPocketed ? rivalPipOn : new Color(1f, 1f, 1f, 0.14f);
                }
            }

            bool myTurn = _matchState.ActiveSeat == _localSeat;
            if (_hudTurnLabel != null) _hudTurnLabel.text = myTurn ? "YOUR TURN" : $"SEAT {_matchState.ActiveSeat + 1}";

            if (_hudQueenPillText != null)
            {
                _hudQueenPillText.text = _matchState.QueenState switch
                {
                    QueenState.PendingCoverTeam0 => "COVER THE QUEEN (+3)",
                    QueenState.PendingCoverTeam1 => "RIVAL TO COVER QUEEN",
                    QueenState.CoveredTeam0 => "QUEEN COVERED (+3)",
                    QueenState.CoveredTeam1 => "RIVAL COVERED QUEEN",
                    _ => ""
                };
            }

            RefreshTacticalDock();
        }

        private void ToggleBoricPowder()
        {
            if (_matchState == null || _matchState.IsFinished || _tabletop3D == null || _tabletop3D.IsAnimating) return;
            int seat = _isPassAndPlay ? _matchState.ActiveSeat : _localSeat;
            if (_matchState.ActiveSeat != seat) return;
            if (!CarromEngine.CanSeatUsePowder(_matchState, seat))
            {
                if (_hudToastText != null) _hudToastText.text = "BORIC POWDER ALREADY USED THIS MATCH";
                return;
            }
            _uiArmedPowder = !_uiArmedPowder;
            _tabletop3D.SetBoricPowderArmed(_uiArmedPowder, triggerSprinkle: _uiArmedPowder);
            if (_hudToastText != null)
                _hudToastText.text = _uiArmedPowder ? "BORIC POWDER SPRINKLED · SILK GLIDE (-32% FRICTION)!" : "BORIC POWDER DISARMED";
            RefreshTacticalDock();
        }

        private void TogglePowerShot()
        {
            if (_matchState == null || _matchState.IsFinished || _tabletop3D == null || _tabletop3D.IsAnimating) return;
            int seat = _isPassAndPlay ? _matchState.ActiveSeat : _localSeat;
            if (_matchState.ActiveSeat != seat) return;
            if (!CarromEngine.CanSeatUsePowerShot(_matchState, seat))
            {
                if (_hudToastText != null) _hudToastText.text = "POWER SHOT ALREADY USED THIS MATCH";
                return;
            }
            _uiArmedPowerShot = !_uiArmedPowerShot;
            _tabletop3D.SetPowerShotArmed(_uiArmedPowerShot);
            if (_hudToastText != null)
                _hudToastText.text = _uiArmedPowerShot ? "THUNDER POWER SHOT ARMED · +35% STRIKE FORCE!" : "POWER SHOT DISARMED";
            RefreshTacticalDock();
        }

        private void ToggleProSight()
        {
            if (_matchState == null || _matchState.IsFinished || _tabletop3D == null || _tabletop3D.IsAnimating) return;
            int seat = _isPassAndPlay ? _matchState.ActiveSeat : _localSeat;
            if (_matchState.ActiveSeat != seat) return;
            if (!CarromEngine.CanSeatUseProSight(_matchState, seat))
            {
                if (_hudToastText != null) _hudToastText.text = "PRO SIGHT ALREADY USED THIS MATCH";
                return;
            }
            _uiArmedProSight = !_uiArmedProSight;
            _tabletop3D.SetProSightArmed(_uiArmedProSight);
            if (_hudToastText != null)
                _hudToastText.text = _uiArmedProSight ? "PRO AIM SIGHT ARMED · EXTENDED CUT & BANK GUIDE!" : "PRO SIGHT DISARMED";
            RefreshTacticalDock();
        }

        private void RefreshTacticalDock()
        {
            if (_matchState == null) return;
            int seat = _isPassAndPlay ? _matchState.ActiveSeat : _localSeat;
            bool myTurn = _matchState.ActiveSeat == seat && !_matchState.IsFinished && (_tabletop3D == null || !_tabletop3D.IsAnimating);

            bool canPowder = CarromEngine.CanSeatUsePowder(_matchState, seat);
            bool canPower = CarromEngine.CanSeatUsePowerShot(_matchState, seat);
            bool canSight = CarromEngine.CanSeatUseProSight(_matchState, seat);

            if (_tacPowderBtn != null) _tacPowderBtn.interactable = myTurn && canPowder;
            if (_tacPowerShotBtn != null) _tacPowerShotBtn.interactable = myTurn && canPower;
            if (_tacProSightBtn != null) _tacProSightBtn.interactable = myTurn && canSight;

            if (_tacPowderLabel != null)
                _tacPowderLabel.text = _uiArmedPowder ? "POWDER · ON" : _matchState.PowderTurnsRemaining > 0 ? $"GLIDE {_matchState.PowderTurnsRemaining}T" : canPowder ? "POWDER · 1" : "USED";
            if (_tacPowerShotLabel != null)
                _tacPowerShotLabel.text = _uiArmedPowerShot ? "POWER · ARMED" : canPower ? "POWER · 1" : "USED";
            if (_tacProSightLabel != null)
                _tacProSightLabel.text = _uiArmedProSight ? "SIGHT · ON" : canSight ? "SIGHT · 1" : "USED";
        }

        private void RefreshMatchAvatars(string p1AvatarUrl, string p2AvatarUrl, string p1Name, string p2Name, int p2Seed = 1)
        {
            if (_hudP1AvatarInit != null)
            {
                string init1 = string.IsNullOrWhiteSpace(p1Name) ? "P1" : p1Name.Trim().Substring(0, Math.Min(2, p1Name.Trim().Length)).ToUpperInvariant();
                _hudP1AvatarInit.text = init1;
                _hudP1AvatarInit.gameObject.SetActive(true);
            }
            if (_hudP2AvatarInit != null)
            {
                string init2 = string.IsNullOrWhiteSpace(p2Name) ? "P2" : p2Name.Trim().Substring(0, Math.Min(2, p2Name.Trim().Length)).ToUpperInvariant();
                _hudP2AvatarInit.text = init2;
                _hudP2AvatarInit.gameObject.SetActive(true);
            }
            if (_hudP1AvatarImg != null)
            {
                StartCoroutine(CarromAvatarLoader.LoadCircularAvatarRoutine(p1AvatarUrl, _hudP1AvatarImg, 2, loadedRemote =>
                {
                    if (_hudP1AvatarInit != null) _hudP1AvatarInit.gameObject.SetActive(!loadedRemote);
                }));
            }
            if (_hudP2AvatarImg != null)
            {
                StartCoroutine(CarromAvatarLoader.LoadCircularAvatarRoutine(p2AvatarUrl, _hudP2AvatarImg, p2Seed, loadedRemote =>
                {
                    if (_hudP2AvatarInit != null) _hudP2AvatarInit.gameObject.SetActive(!loadedRemote);
                }));
            }
        }

        private void ShowVictoryPodium(bool won, int score0, int score1, int eloDelta, int coinsWon)
        {
            _doubleCoinsClaimed = false;
            _lastMatchCoinsWon = coinsWon;
            _lastMatchEloDelta = eloDelta;
            _lastMatchQueenCovered = _matchState != null &&
                (_matchState.QueenState == QueenState.CoveredTeam0 || _matchState.QueenState == QueenState.CoveredTeam1);

            if (won) _sound?.PlayVictory(); else _sound?.PlayFoul();

            CityClubDef club = CityClubs[_selectedClubIndex];
            _vicTitleText.text = won ? "BOARD CLEARED" : "MATCH COMPLETE";
            _vicSubtitleText.text = _matchState != null && _matchState.Mode == CarromMode.TrickShot
                ? $"TRICK BOARD {_matchState.TrickShotId} · {_matchState.TrickStarsEarned} STARS EARNED"
                : $"{club.Name} · {(_matchState?.ShotCount ?? 0)} STRIKES";
            _vicScoreText.text = $"{score0}  —  {score1}";
            _vicEloText.text = eloDelta >= 0 ? $"+{eloDelta}" : eloDelta.ToString();
            _vicEloText.color = eloDelta >= 0 ? ColEmeraldBright : ColCrimsonSoftText;
            _vicCoinsText.text = $"+{coinsWon:N0}";
            _vicQueenBadgeText.text = _lastMatchQueenCovered ? "RED QUEEN COVERED (+3 BONUS)" : "CLEAN FINISH · EQUAL STRIKER WEIGHT";

            RefreshAllHudLabels();
            ShowScreen("victory");
            _adMob?.TryShowPreloadedInterstitial();
        }

        // ==================== SCREEN NAVIGATION ====================

        private void ShowScreen(string id)
        {
            bool isPlay = id == "play";
            _lobbyScreen.SetActive(id == "lobby");
            _tourScreen.SetActive(id == "tour");
            _vsScreen.SetActive(id == "vs");
            _playScreen.SetActive(isPlay);
            _victoryScreen.SetActive(id == "victory");
            _tricksScreen.SetActive(id == "tricks");
            _kitBagScreen.SetActive(id == "kitbag");
            _ranksScreen.SetActive(id == "ranks");

            // Hide 2D canvas backdrops during live play so True 3D Beveled Tabletop renders directly through!
            if (_rootBgImg != null) _rootBgImg.enabled = !isPlay;
            if (_loungeBackdropImg != null)
            {
                _loungeBackdropImg.enabled = !isPlay;
                if (!isPlay)
                {
                    bool royalBg = id == "tour" || id == "vs" || id == "victory";
                    Sprite bgSp = LoadArt(royalBg ? "Lounge3D/bg_royal_jaipur_lounge" : "Lounge3D/bg_club_walnut_lounge");
                    if (bgSp != null) _loungeBackdropImg.sprite = bgSp;
                }
            }
            if (_loungeVignetteImg != null) _loungeVignetteImg.enabled = !isPlay;

            _tabletop3D?.SetTableVisible(isPlay);
            _sound?.SetInMatch(isPlay);
            _adMob?.SetGameplayActive(isPlay);

            if (_offlinePickerModal != null) _offlinePickerModal.SetActive(false);
            if (_spinnerModal != null) _spinnerModal.SetActive(false);
            if (_bucketModal != null) _bucketModal.SetActive(false);
            if (_chestsModal != null) _chestsModal.SetActive(false);
            if (_socialConnectModal != null) _socialConnectModal.SetActive(false);
            if (_settingsModal != null) _settingsModal.SetActive(false);
            if (_leaveConfirmModal != null) _leaveConfirmModal.SetActive(false);
            if (_privateRoomModal != null) _privateRoomModal.SetActive(false);
            if (_queenCelebrationBanner != null) _queenCelebrationBanner.SetActive(false);

            bool showTabBar = id == "lobby" || id == "tricks" || id == "kitbag" || id == "ranks";
            _tabBar.SetActive(showTabBar);
            UpdateTabBarHighlight(id);

            if (id == "tour" && _citySwipeCarousel != null) _citySwipeCarousel.SnapTo(_selectedClubIndex, instant: true);
            if (id == "tricks") RebuildTricksList();
            if (id == "kitbag") RebuildKitBagGrid();
            if (id == "ranks") RefreshRanksList();
            if (id == "victory" && _vicSocialCtaGo != null) _vicSocialCtaGo.SetActive(!_save.socialLinkBonusClaimed);
        }

        private void UpdateTabBarHighlight(string activeId)
        {
            string[] ids = { "lobby", "tricks", "kitbag", "ranks" };
            for (int i = 0; i < 4; i++)
            {
                Color c = ids[i] == activeId ? ColGold : ColInkMuted;
                if (_tabLabels[i] != null) _tabLabels[i].color = c;
                if (_tabIcons[i] != null) _tabIcons[i].color = c;
            }
        }

        private void RefreshAllHudLabels()
        {
            if (_lobbyPlayerName != null) _lobbyPlayerName.text = _save.displayName;
            if (_lobbyEloText != null) _lobbyEloText.text = $"LV {_save.playerLevel} · {_save.eloRating:N0} ELO · STREAK {_save.winStreak}";
            bool isLinked = (_save.linkedProviders != null && _save.linkedProviders.Count > 0)
                || (!string.IsNullOrEmpty(_save.provider) && _save.provider != "guest");
            if (_lobbySocialTagText != null)
            {
                _lobbySocialTagText.text = isLinked ? "CLOUD SAFE" : "LINK +500";
                _lobbySocialTagText.color = isLinked ? ColEmeraldBright : ColGold;
            }
            if (_lobbyAvatarInit != null)
            {
                string nm = string.IsNullOrWhiteSpace(_save.displayName) ? "S" : _save.displayName.Trim();
                _lobbyAvatarInit.text = char.ToUpperInvariant(nm[0]).ToString();
            }
            if (_lobbyAvatarImg != null && CarromAvatarLoader.IsTrustedAvatarUrl(_save.avatarUrl))
            {
                StartCoroutine(CarromAvatarLoader.LoadCircularAvatarRoutine(_save.avatarUrl, _lobbyAvatarImg, 0, ok =>
                {
                    if (_lobbyAvatarImg != null) _lobbyAvatarImg.gameObject.SetActive(ok);
                    if (_lobbyAvatarInit != null) _lobbyAvatarInit.gameObject.SetActive(!ok);
                }));
            }
            else
            {
                if (_lobbyAvatarImg != null) _lobbyAvatarImg.gameObject.SetActive(false);
                if (_lobbyAvatarInit != null) _lobbyAvatarInit.gameObject.SetActive(true);
            }
            if (_lobbyCoinsText != null) _lobbyCoinsText.text = _save.coins.ToString("N0");
            if (_tourCoinsText != null) _tourCoinsText.text = _save.coins.ToString("N0");
            if (_kitBagCoinsHeader != null) _kitBagCoinsHeader.text = _save.coins.ToString("N0");
            if (_tricksStarsHeader != null) _tricksStarsHeader.text = $"{CarromSaveStore.GetTotalSagaStars(_save)} / 60 STARS";
            if (_lobbyHeroClubBadge != null) _lobbyHeroClubBadge.text = $"{CityClubs[_selectedClubIndex].Name} READY";
            RefreshDailyHooksUi();

            for (int slot = 0; slot < 4; slot++)
            {
                CarromChestSave box = null;
                for (int i = 0; i < _save.winChests.Count; i++)
                {
                    if (_save.winChests[i].slotIndex == slot) { box = _save.winChests[i]; break; }
                }
                if (_kitBoxLabels[slot] != null)
                {
                    string boxName = box != null ? box.rarity.ToLowerInvariant() switch
                    {
                        "silver" => "CASE\nOPEN",
                        "gold" => "TRUNK\nOPEN",
                        "emperor" => "VAULT\nOPEN",
                        _ => "CADDY\nOPEN"
                    } : "WIN 1v1";
                    _kitBoxLabels[slot].text = boxName;
                    _kitBoxLabels[slot].color = box != null ? ColEmeraldBright : ColInkMuted;
                }
                if (_kitBoxIcons[slot] != null)
                {
                    string key = box != null ? box.rarity.ToLowerInvariant() switch
                    {
                        "silver" => "Icons3D/icon_chest_silver",
                        "gold" => "Icons3D/icon_chest_gold",
                        "emperor" => "Icons3D/icon_chest_emperor",
                        _ => "Icons3D/icon_chest_bronze"
                    } : "Icons3D/icon_chest_bronze";
                    _kitBoxIcons[slot].sprite = LoadArt(key);
                    _kitBoxIcons[slot].color = box != null ? Color.white : new Color(1f, 1f, 1f, 0.25f);
                }
                if (_kitBoxButtons[slot] != null)
                {
                    int capturedSlot = slot;
                    _kitBoxButtons[slot].onClick.RemoveAllListeners();
                    if (box != null)
                    {
                        string capturedId = box.id;
                        _kitBoxButtons[slot].onClick.AddListener(() => ClaimKitBoxAction(capturedId, capturedSlot));
                    }
                }
            }
        }

        private void ClaimKitBoxAction(string chestId, int slotIndex)
        {
            _sound?.PlayChestSparkle();
            if (_aws != null && _aws.IsOnlineAuthenticated)
            {
                _aws.ClaimChest(chestId, true, res =>
                {
                    ApplyServerPlayerDto(res.player);
                    ShowLobbyToast($"KIT BOX OPENED: +{res.coinsAwarded} COINS, +{res.xpAwarded} XP");
                }, _ =>
                {
                    _save.coins += 180;
                    _save.winChests.RemoveAll(c => c.slotIndex == slotIndex);
                    CarromSaveStore.Save(_save);
                    RefreshAllHudLabels();
                    ShowLobbyToast("ROSEWOOD CADDY OPENED (+180 CLUB COINS)");
                });
            }
            else
            {
                _save.coins += 180;
                _save.winChests.RemoveAll(c => c.slotIndex == slotIndex);
                CarromSaveStore.Save(_save);
                RefreshAllHudLabels();
                ShowLobbyToast("CLUB KIT BOX OPENED (+180 CLUB COINS)");
            }
        }

        private void ShowLobbyToast(string msg)
        {
            if (_lobbyStatusToast != null) _lobbyStatusToast.text = msg;
        }

        // ==================== UI BUILDER (DARK WARM HERITAGE CLUB LOUNGE) ====================

        private void BuildAllScreens()
        {
            // Full-bleed Dark Espresso Walnut Base (disabled during live play so 3D camera renders unobstructed!)
            _rootBgImg = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            _rootBgImg.color = ColBgDeep;
            _rootBgImg.raycastTarget = false;

            var bgArtGo = new GameObject("LoungeBackdropImg", typeof(RectTransform), typeof(Image));
            bgArtGo.transform.SetParent(transform, false);
            var bgRt = bgArtGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            _loungeBackdropImg = bgArtGo.GetComponent<Image>();
            _loungeBackdropImg.sprite = ProceduralCarromPieces3D.GetRoyalSapphireBackdropSprite();
            _loungeBackdropImg.color = Color.white;
            _loungeBackdropImg.raycastTarget = false;

            var vigGo = new GameObject("LoungeVignette", typeof(RectTransform), typeof(Image));
            vigGo.transform.SetParent(transform, false);
            var vigRt = vigGo.GetComponent<RectTransform>();
            vigRt.anchorMin = Vector2.zero;
            vigRt.anchorMax = Vector2.one;
            vigRt.offsetMin = Vector2.zero;
            vigRt.offsetMax = Vector2.zero;
            _loungeVignetteImg = vigGo.GetComponent<Image>();
            _loungeVignetteImg.color = new Color(0.02f, 0.05f, 0.14f, 0.14f);
            _loungeVignetteImg.raycastTarget = false;

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(CarromSafeAreaFitter));
            safeGo.transform.SetParent(transform, false);
            _safeAreaRoot = safeGo.GetComponent<RectTransform>();
            _safeAreaRoot.anchorMin = Vector2.zero;
            _safeAreaRoot.anchorMax = Vector2.one;
            _safeAreaRoot.offsetMin = Vector2.zero;
            _safeAreaRoot.offsetMax = Vector2.zero;
            _safeAreaFitter = safeGo.GetComponent<CarromSafeAreaFitter>();
            _safeAreaFitter.ApplySafeArea(force: true);

            // Non-clickable #050C1E safety guard strip behind/above the bottom AdMob Banner Dock (prevents accidental slider taps!)
            _bannerGuardStrip = new GameObject("BottomAdSafetyGuard", typeof(RectTransform), typeof(Image));
            _bannerGuardStrip.transform.SetParent(transform, false);
            var guardRt = _bannerGuardStrip.GetComponent<RectTransform>();
            guardRt.anchorMin = Vector2.zero;
            guardRt.anchorMax = new Vector2(1f, 0.08f);
            guardRt.offsetMin = Vector2.zero;
            guardRt.offsetMax = Vector2.zero;
            var guardImg = _bannerGuardStrip.GetComponent<Image>();
            guardImg.color = new Color(0.020f, 0.047f, 0.118f, 1f);
            guardImg.raycastTarget = true;
            _bannerGuardStrip.SetActive(false);

            _lobbyScreen = CreateScreenRoot("01_Dark_Club_Home_Lounge");
            _tourScreen = CreateScreenRoot("02_City_Club_Arena_Tour");
            _vsScreen = CreateScreenRoot("02b_Live_Pulse_VS");
            _playScreen = CreateScreenRoot("03_Live_3D_Tabletop_HUD");
            _victoryScreen = CreateScreenRoot("04_Board_Cleared_Rematch");
            _tricksScreen = CreateScreenRoot("05_Offline_Trick_Shots");
            _kitBagScreen = CreateScreenRoot("06_Striker_Kit_Bag");
            _ranksScreen = CreateScreenRoot("07_Club_Ranks");

            BuildLobbyScreen();
            BuildCityClubTourScreen();
            BuildVsScreen();
            BuildGameplayHudScreen();
            BuildVictoryScreen();
            BuildTricksScreen();
            BuildKitBagScreen();
            BuildRanksScreen();
            BuildBottomTabBar();
            BuildOfflinePickerModal();
            BuildDailySpinnerModal();
            BuildCoinBucketModal();
            BuildChestsVaultModal();
            BuildSocialConnectModal();
            BuildPrivateRoomModal();
            BuildSettingsModal();
            BuildLeaveConfirmModal();
            BuildForceUpdateModal();

            // Top-most Coin-Fly VFX overlay layer (soars cleanly above every modal into HUD wallet!)
            var fxGo = new GameObject("CoinFlyVfxLayer", typeof(RectTransform), typeof(CarromCoinFlyVfx));
            fxGo.transform.SetParent(_safeAreaRoot != null ? _safeAreaRoot : transform, false);
            var fxRt = fxGo.GetComponent<RectTransform>();
            fxRt.anchorMin = Vector2.zero; fxRt.anchorMax = Vector2.one;
            fxRt.offsetMin = Vector2.zero; fxRt.offsetMax = Vector2.zero;
            _coinFlyVfx = fxGo.GetComponent<CarromCoinFlyVfx>();
            _coinFlyVfx.Initialize(fxRt, LoadArt("Icons3D/icon_coin_gold"), _sound);
        }

        private void BuildLobbyScreen()
        {
            var root = _lobbyScreen.transform;

            // 1. ULTRA-CLEAN ROYAL SAPPHIRE TOP HEADER BAR (No squished standing dolls!)
            var header = CreateRect("Header", root, new Vector2(0f, 0.916f), new Vector2(1f, 0.980f), new Vector2(32f, 0f), new Vector2(-32f, 0f));

            var leftCluster = CreateStudioCard("ProfileCluster", header, new Vector2(0f, 0.06f), new Vector2(0.56f, 0.94f), ColCardTop, ColCardBot, ColBorderWarm, 0.46f);
            var profBtn = leftCluster.AddComponent<Button>();
            profBtn.targetGraphic = leftCluster.GetComponent<Image>();
            leftCluster.AddComponent<TactileBevelButton>();
            profBtn.onClick.AddListener(OpenSocialConnectModal);

            var avBadge = CreateStudioCard("AvatarCrest", leftCluster.transform, new Vector2(0.03f, 0.12f), new Vector2(0.21f, 0.88f), ColSaffronTop, ColSaffronBot, ColGold, 0.50f);
            _lobbyAvatarInit = CreateText("AvInit", avBadge.transform, "A", _fontDisplay, 30, ColDarkText, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            var avPhotoGo = new GameObject("AvatarPhoto", typeof(RectTransform), typeof(Image));
            avPhotoGo.transform.SetParent(avBadge.transform, false);
            var avPhotoRt = avPhotoGo.GetComponent<RectTransform>();
            avPhotoRt.anchorMin = Vector2.zero;
            avPhotoRt.anchorMax = Vector2.one;
            avPhotoRt.offsetMin = Vector2.zero;
            avPhotoRt.offsetMax = Vector2.zero;
            _lobbyAvatarImg = avPhotoGo.GetComponent<Image>();
            _lobbyAvatarImg.preserveAspect = true;
            _lobbyAvatarImg.raycastTarget = false;
            avPhotoGo.SetActive(false);
            _lobbyPlayerName = CreateText("PlayerName", leftCluster.transform, _save.displayName, _fontDisplay, 27, ColInk, TextAlignmentOptions.Left, new Vector2(0.25f, 0.48f), new Vector2(0.95f, 0.92f));
            _lobbyEloText = CreateText("PlayerElo", leftCluster.transform, "1,200 ELO", _fontBody, 17, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.25f, 0.08f), new Vector2(0.66f, 0.46f));
            _lobbySocialTagText = CreateText("SocialLinkTag", leftCluster.transform, "LINK +500", _fontDisplay, 16, ColGold, TextAlignmentOptions.Right, new Vector2(0.62f, 0.08f), new Vector2(0.94f, 0.46f));

            var coinCard = CreateStudioCard("CoinPill", header, new Vector2(0.58f, 0.10f), new Vector2(0.86f, 0.90f), ColCardBot, ColBgDeep, ColBorderBrass, 0.46f);
            _lobbyCoinPillRect = coinCard.GetComponent<RectTransform>();
            CreateArtImage("ClubCoin3D", coinCard.transform, "Icons3D/icon_coin_gold", new Vector2(0.08f, 0.14f), new Vector2(0.36f, 0.86f));
            _lobbyCoinsText = CreateText("CoinsVal", coinCard.transform, "500", _fontDisplay, 27, ColGold, TextAlignmentOptions.Center, new Vector2(0.36f, 0f), new Vector2(0.96f, 1f));

            var gearBtn = CreateTactileButton("SettingsGearBtn", header, "", "", new Vector2(0.88f, 0.10f), new Vector2(1f, 0.90f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 19, 0.05f, 0f, () => OpenSettingsModal(inMatch: false));
            CreateUtilityIconImage("GearIcon", gearBtn.transform, CarromUtilityIconKind.Gear, ColGold, new Vector2(0.20f, 0.18f), new Vector2(0.80f, 0.82f));

            // 2. NON-OVERLAPPING 3-TILE HORIZONTAL QUICK ACTIVITY STRIP ABOVE HERO STAGE (ZERO BOARD COLLISION!)
            BuildQuickStripTile(root, "DailySpinnerIcon", "Icons3D/icon_lucky_spinner_brass", "SPIN", new Vector2(0.04f, 0.836f), new Vector2(0.335f, 0.902f), OpenDailySpinnerModal, out _lobbySpinBadgeText, out _spinRedDot);
            BuildQuickStripTile(root, "CoinBucketIcon", "Icons3D/icon_coin_bucket_walnut", "BUCKET", new Vector2(0.352f, 0.836f), new Vector2(0.648f, 0.902f), OpenCoinBucketModal, out _lobbyBucketBadgeText, out _bucketRedDot);
            BuildQuickStripTile(root, "KitVaultIcon", "Icons3D/icon_chest_gold", "CHESTS", new Vector2(0.665f, 0.836f), new Vector2(0.96f, 0.902f), OpenChestsVaultModal, out _lobbyKeysBadgeText, out _chestsRedDot);

            // 3. CLEAN BREATHING HERO STAGE WITH 100% PROCEDURAL MATHEMATICAL CARROM BOARD (ZERO BLACK BOXES, ZERO DEV BADGES!)
            CreateText("HeroBrand", root, "CARROM CLASH", _fontDisplay, 58, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.748f), new Vector2(0.95f, 0.822f));
            _lobbyHeroClubBadge = CreateText("HeroClubBadge", root, "MUMBAI GYMKHANA · SEASON 1", _fontDisplay, 21, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.06f, 0.710f), new Vector2(0.94f, 0.752f));

            var heroImgGo = new GameObject("HeroProceduralCarromBoard", typeof(RectTransform), typeof(Image));
            heroImgGo.transform.SetParent(root, false);
            var hrt = heroImgGo.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.14f, 0.398f);
            hrt.anchorMax = new Vector2(0.86f, 0.706f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            _heroTableBreathRect = hrt;
            var heroImg = heroImgGo.GetComponent<Image>();
            heroImg.sprite = ProceduralCarromBoardBuilder.GetOrCreateArenaPreviewSprite(CityClubs[_selectedClubIndex].BoardId, includeMiniRack: true, resolution: 512);
            heroImg.preserveAspect = true;
            heroImg.color = Color.white;
            heroImg.raycastTarget = false;

            // 4. THUMB ACTION ZONE — 1 DOMINANT EMERALD HERO CTA + ROYAL COBALT PASS & PLAY + WARM GOLD FRIENDS (WITH CRISP ICONS!)
            var onlineBtn = CreateTactileButton("PlayOnlineHeroBtn", root, "   PLAY ONLINE", "   1v1 · 2v2 Pairs · 6 City Arenas",
                new Vector2(0.045f, 0.264f), new Vector2(0.955f, 0.376f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 40, 0.12f, 0.65f, () =>
                {
                    _sound?.PlayTap();
                    ShowScreen("tour");
                });
            CreateUtilityIconImage("OnlineGlobeIco", onlineBtn.transform, CarromUtilityIconKind.OnlineGlobe, Color.white, new Vector2(0.06f, 0.24f), new Vector2(0.18f, 0.78f));

            var offBtn = CreateTactileButton("PlayOfflineBtn", root, "    PASS & PLAY", "    Offline 1v1 · 2v2 · Bot",
                new Vector2(0.045f, 0.146f), new Vector2(0.488f, 0.246f), ColBaizeTop, ColBaizeBot, ColCobaltLip, Color.white, 26, 0.11f, 0f, OpenOfflinePickerModal);
            CreateArtImage("OffMode3D", offBtn.transform, "Icons3D/icon_offline_passplay", new Vector2(0.05f, 0.20f), new Vector2(0.24f, 0.82f));

            var frBtn = CreateTactileButton("ModePrivate", root, "   FRIENDS", "   Private Room · Social",
                new Vector2(0.512f, 0.146f), new Vector2(0.955f, 0.246f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 27, 0.11f, 0f, OpenPrivateRoomModal);
            CreateUtilityIconImage("FriendsIco", frBtn.transform, CarromUtilityIconKind.FriendsPeople, ColDarkText, new Vector2(0.06f, 0.24f), new Vector2(0.22f, 0.78f));

            _lobbyStatusToast = CreateText("LobbyToast", root, "", _fontDisplay, 19, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.098f), new Vector2(0.95f, 0.136f));
        }

        private void BuildQuickStripTile(
            Transform parent,
            string name,
            string iconRel,
            string title,
            Vector2 aMin,
            Vector2 aMax,
            Action onClick,
            out TMP_Text subOut,
            out GameObject redDotOut)
        {
            var cardGo = CreateStudioCard(name, parent, aMin, aMax, ColCardTop, ColCardBot, ColBorderWarm, 0.28f, 0.05f);
            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = cardGo.GetComponent<Image>();
            cardGo.AddComponent<TactileBevelButton>();
            btn.onClick.AddListener(() => onClick());

            CreateArtImage("Icon3D", cardGo.transform, iconRel, new Vector2(0.07f, 0.14f), new Vector2(0.36f, 0.86f));
            CreateText("Lbl", cardGo.transform, title, _fontDisplay, 20, ColInk, TextAlignmentOptions.Left, new Vector2(0.40f, 0.48f), new Vector2(0.94f, 0.90f));
            subOut = CreateText("Sub", cardGo.transform, "FREE!", _fontDisplay, 17, ColGold, TextAlignmentOptions.Left, new Vector2(0.40f, 0.08f), new Vector2(0.94f, 0.50f));

            var dotGo = new GameObject("RedDot", typeof(RectTransform), typeof(Image));
            dotGo.transform.SetParent(cardGo.transform, false);
            var drt = dotGo.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.86f, 0.72f); drt.anchorMax = new Vector2(0.98f, 0.98f);
            drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;
            var dImg = dotGo.GetComponent<Image>();
            dImg.sprite = _circleSprite;
            dImg.preserveAspect = true;
            dImg.color = ColCrimson;
            dImg.raycastTarget = false;
            redDotOut = dotGo;
        }

        private void RefreshDailyHooksUi()
        {
            if (_dailyHooks == null) return;
            DateTime now = DateTime.UtcNow;
            bool freeReady = _dailyHooks.CanSpinFreeToday(now);
            int adLeft = _dailyHooks.RemainingRewardedSpinsToday(now);
            if (_lobbySpinBadgeText != null)
            {
                _lobbySpinBadgeText.text = freeReady ? "FREE!" : adLeft > 0 ? $"{adLeft} AD" : "WAIT";
                _lobbySpinBadgeText.color = freeReady ? ColEmeraldBright : ColGold;
            }
            if (_spinRedDot != null) _spinRedDot.SetActive(freeReady);

            EssCoinBucketSnapshot bucket = _dailyHooks.GetCoinBucketSnapshot(now);
            bool bucketReady = bucket.AccumulatedCoins >= 25;
            if (_lobbyBucketBadgeText != null)
            {
                _lobbyBucketBadgeText.text = bucketReady ? $"+{bucket.AccumulatedCoins}" : $"{Mathf.RoundToInt(bucket.FillRatio * 100f)}%";
                _lobbyBucketBadgeText.color = bucketReady ? ColGold : ColInkSub;
            }
            if (_bucketRedDot != null) _bucketRedDot.SetActive(bucketReady);

            if (_bucketStatusText != null)
            {
                _bucketStatusText.text = $"{bucket.AccumulatedCoins} / {bucket.MaxCapacityCoins} COINS · {(bucket.IsFull ? "FULL!" : $"{EssDailyHooksController.FormatCountdown(bucket.SecondsUntilFull)} TO FULL")}";
            }
            if (_bucketFillImg != null)
            {
                var rt = _bucketFillImg.rectTransform;
                rt.anchorMax = new Vector2(Mathf.Clamp01(bucket.FillRatio), 1f);
            }

            int keys = _dailyHooks.State.goldenKeys;
            int req = EssDailyHooksController.GoldenKeysPerVaultChest;
            bool vaultOrChestReady = keys >= req || (_save != null && _save.winChests != null && _save.winChests.Count > 0);
            if (_lobbyKeysBadgeText != null)
            {
                _lobbyKeysBadgeText.text = keys >= req ? "OPEN!" : $"{keys}/{req}";
                _lobbyKeysBadgeText.color = vaultOrChestReady ? ColEmeraldBright : ColGold;
            }
            if (_chestsRedDot != null) _chestsRedDot.SetActive(vaultOrChestReady);

            if (_lobbySocialTagText != null && _save != null)
            {
                bool linked = _save.linkedProviders != null && _save.linkedProviders.Count > 0;
                _lobbySocialTagText.text = linked ? _save.linkedProviders[0].ToUpperInvariant() : "LINK +500";
                _lobbySocialTagText.color = linked ? ColGold : ColEmeraldBright;
            }
        }

        private void OpenOfflinePickerModal()
        {
            _sound?.PlayTap();
            if (_offlinePickerModal != null) _offlinePickerModal.SetActive(true);
        }

        private void OpenDailySpinnerModal()
        {
            _sound?.PlayTap();
            RefreshDailyHooksUi();
            if (_spinnerModal != null) _spinnerModal.SetActive(true);
        }

        private void OpenCoinBucketModal()
        {
            _sound?.PlayTap();
            RefreshDailyHooksUi();
            if (_bucketModal != null) _bucketModal.SetActive(true);
        }

        private void OpenChestsVaultModal()
        {
            _sound?.PlayTap();
            RefreshAllHudLabels();
            if (_chestsModal != null) _chestsModal.SetActive(true);
        }

        private void OpenSocialConnectModal()
        {
            _sound?.PlayTap();
            RefreshSocialConnectUi();
            if (_socialConnectModal != null) _socialConnectModal.SetActive(true);
        }

        private void TryOpenGoldenKeyVaultAction()
        {
            if (_dailyHooks == null) return;
            if (!_dailyHooks.TryOpenGoldenKeyVault(out int coinsAwarded, out int xpAwarded))
            {
                _sound?.PlayTap();
                ShowLobbyToast($"WIN ONLINE MATCHES FOR GOLDEN KEYS ({_dailyHooks.State.goldenKeys}/{EssDailyHooksController.GoldenKeysPerVaultChest})");
                return;
            }
            _sound?.PlayVictory();
            int prev = _save.coins;
            _save.coins += coinsAwarded;
            _save.playerXp += xpAwarded;
            CarromSaveStore.Save(_save);
            RefreshAllHudLabels();
            _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prev, _save.coins, 18);
            ShowLobbyToast($"GOLDEN KEY VAULT OPENED: +{coinsAwarded} COINS, +{xpAwarded} XP!");
        }

        private void BuildOfflinePickerModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _offlinePickerModal = CreateStudioCard("OfflinePickerModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.01f, 0.005f, 0.84f), new Color(0.02f, 0.01f, 0.005f, 0.90f), Color.clear, 0f);
            var card = CreateStudioCard("OfflineCard", _offlinePickerModal.transform, new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.81f), ColCardTop, ColCardBot, ColBorderBrass, 0.10f);

            CreateArtImage("OffIcon", card.transform, "Icons3D/icon_offline_passplay", new Vector2(0.36f, 0.78f), new Vector2(0.64f, 0.96f));
            CreateText("OffTitle", card.transform, "PASS & PLAY OFFLINE", _fontDisplay, 40, ColInk, TextAlignmentOptions.Center, new Vector2(0.05f, 0.69f), new Vector2(0.95f, 0.78f));
            CreateText("OffSub", card.transform, "FACE-TO-FACE & 180° FLIP · PRACTICE XP ONLY (COINS ONLINE)", _fontMono, 15, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0.63f), new Vector2(0.96f, 0.69f));

            CreateTactileButton("PassPlay1v1Btn", card.transform, "PASS & PLAY  1v1", "P1 SOUTH RAIL <-> P2 NORTH RAIL ON ONE PHONE", new Vector2(0.06f, 0.49f), new Vector2(0.94f, 0.605f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 26, 0.10f, 0f, () => StartOfflinePassAndPlay(2));
            CreateTactileButton("PassPlay2v2Btn", card.transform, "PASS & PLAY  2v2 TEAMS", "4 SEATS (S/N vs E/W) · AUTO SIDE SWITCH", new Vector2(0.06f, 0.355f), new Vector2(0.94f, 0.470f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 25, 0.10f, 0f, () => StartOfflinePassAndPlay(4));
            CreateTactileButton("OfflineBotBtn", card.transform, "PRACTICE vs CLUB BOT", "SMART GHOST-BALL AI · TAP LEVEL ->", new Vector2(0.06f, 0.220f), new Vector2(0.68f, 0.335f), ColCardWarmTop, ColCardWarmBot, ColBorderBrass, ColInk, 23, 0.08f, 0f, StartOfflineVsBot);
            var botTierBtn = CreateTactileButton("OfflineBotTierBtn", card.transform, "MEDIUM", "AI LEVEL", new Vector2(0.70f, 0.220f), new Vector2(0.94f, 0.335f), ColBaizeTop, ColBaizeBot, ColEmeraldBright, Color.white, 21, 0.08f, 0f, () =>
            {
                _sound?.PlayTap();
                _offlineBotTier = _offlineBotTier == CarromBotTier.Casual
                    ? CarromBotTier.ClubRegular
                    : (_offlineBotTier == CarromBotTier.ClubRegular ? CarromBotTier.Grandmaster : CarromBotTier.Casual);
                if (_offlineBotTierLabel != null)
                {
                    _offlineBotTierLabel.text = _offlineBotTier == CarromBotTier.Casual ? "EASY" : (_offlineBotTier == CarromBotTier.ClubRegular ? "MEDIUM" : "PRO");
                }
            });
            _offlineBotTierLabel = botTierBtn.transform.Find("Title")?.GetComponent<TMP_Text>();
            CreateTactileButton("OfflineTricksBtn", card.transform, "20 TRICK SHOTS", "PRECISION SAGA", new Vector2(0.06f, 0.105f), new Vector2(0.62f, 0.195f), ColCardBot, ColBgDeep, ColBorderWarm, ColGold, 20, 0.06f, 0f, () => { _offlinePickerModal.SetActive(false); ShowScreen("tricks"); });
            CreateTactileButton("OfflineCloseBtn", card.transform, "CLOSE", "", new Vector2(0.65f, 0.105f), new Vector2(0.94f, 0.195f), ColCrimson, ColCardBot, ColBorderBrass, Color.white, 20, 0.06f, 0f, () => _offlinePickerModal.SetActive(false));
            _offlinePickerModal.SetActive(false);
        }

        private void BuildDailySpinnerModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _spinnerModal = CreateStudioCard("DailySpinnerModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.05f, 0.14f, 0.88f), new Color(0.01f, 0.03f, 0.09f, 0.95f), Color.clear, 0f);
            var card = CreateStudioCard("SpinnerCard", _spinnerModal.transform, new Vector2(0.05f, 0.11f), new Vector2(0.95f, 0.89f), ColCardTop, ColCardBot, ColBorderBrass, 0.09f);

            CreateText("SpinTitle", card.transform, "DAILY LUCKY SPIN", _fontDisplay, 42, ColGold, TextAlignmentOptions.Center, new Vector2(0.08f, 0.89f), new Vector2(0.86f, 0.965f));
            CreateTactileButton("CloseSpinBtn", card.transform, "X", "", new Vector2(0.85f, 0.905f), new Vector2(0.955f, 0.968f), ColCardBot, ColBgDeep, ColBorderWarm, ColInk, 24, 0.04f, 0f, () => { if (!_isSpinnerSpinning) _spinnerModal.SetActive(false); });
            _spinnerStatusText = CreateText("SpinStatus", card.transform, "1 Free Spin Ready · Win up to 1,500 Coins", _fontBody, 20, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.04f, 0.835f), new Vector2(0.96f, 0.892f));

            // Clickable + Flickable Physical 8-Wedge Royal Sapphire Casino Wheel!
            var wheelBox = CreateRect("PhysicalWheelContainer", card.transform, new Vector2(0.05f, 0.295f), new Vector2(0.95f, 0.825f), Vector2.zero, Vector2.zero);
            _luckyWheelView = wheelBox.gameObject.AddComponent<CarromLuckyWheelView>();
            _luckyWheelView.BuildWheel(
                wheelBox,
                _sound,
                _fontDisplay,
                _fontMono,
                LoadArt("Icons3D/icon_coin_gold"),
                LoadArt("Icons3D/icon_golden_key_heritage"));
            _luckyWheelView.OnSpinRequested += () =>
            {
                bool useAd = _dailyHooks != null && !_dailyHooks.CanSpinFreeToday(DateTime.UtcNow);
                TriggerLuckySpin(viaRewardedAd: useAd);
            };

            CreateText("SpinHint", card.transform, "Tap center SPIN button or flick the wheel!", _fontBody, 18, ColGold, TextAlignmentOptions.Center, new Vector2(0.08f, 0.242f), new Vector2(0.92f, 0.288f));

            CreateTactileButton("FreeSpinBtn", card.transform, "SPIN FREE", "", new Vector2(0.06f, 0.132f), new Vector2(0.94f, 0.232f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 34, 0.11f, 0.65f, () => TriggerLuckySpin(viaRewardedAd: false));
            CreateTactileButton("AdSpinBtn", card.transform, "EXTRA SPIN  (2 LEFT)", "", new Vector2(0.06f, 0.036f), new Vector2(0.94f, 0.118f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 24, 0.09f, 0f, () => TriggerLuckySpin(viaRewardedAd: true));
            _spinnerModal.SetActive(false);
        }

        private void TriggerLuckySpin(bool viaRewardedAd)
        {
            if (_isSpinnerSpinning || _dailyHooks == null || _luckyWheelView == null) return;
            if (viaRewardedAd)
            {
                if (_dailyHooks.RemainingRewardedSpinsToday(DateTime.UtcNow) <= 0)
                {
                    _sound?.PlayFoul();
                    if (_spinnerStatusText != null) _spinnerStatusText.text = "ALL DAILY SPINS CLAIMED · RETURN TOMORROW!";
                    return;
                }
                if (_adMob != null)
                {
                    if (_spinnerStatusText != null) _spinnerStatusText.text = "LOADING REWARDED VIDEO...";
                    _adMob.ShowRewardedAd(earned =>
                    {
                        if (!earned)
                        {
                            if (_spinnerStatusText != null) _spinnerStatusText.text = "VIDEO NOT COMPLETED · TRY AGAIN SOON";
                            return;
                        }
                        ExecuteLuckySpinCore(viaRewardedAd: true);
                    });
                    return;
                }
            }
            ExecuteLuckySpinCore(viaRewardedAd);
        }

        private void ExecuteLuckySpinCore(bool viaRewardedAd)
        {
            if (_isSpinnerSpinning || _dailyHooks == null || _luckyWheelView == null) return;
            var outcome = _dailyHooks.SpinLuckyWheel(DateTime.UtcNow, viaRewardedAd);
            if (!outcome.Spun)
            {
                _sound?.PlayFoul();
                if (_spinnerStatusText != null) _spinnerStatusText.text = outcome.RejectReason == "FREE_SPIN_ALREADY_USED_TODAY"
                    ? "FREE SPIN CLAIMED · TRY OPT-IN BONUS SPIN!"
                    : "ALL DAILY SPINS CLAIMED · RETURN TOMORROW!";
                return;
            }

            _isSpinnerSpinning = true;
            if (_spinnerStatusText != null) _spinnerStatusText.text = "SPINNING PHYSICAL CLUB WHEEL...";
            _luckyWheelView.SpinToOutcome(outcome, (won, wheelCenterPos) =>
            {
                _isSpinnerSpinning = false;
                int prevCoins = _save.coins;
                _save.coins += won.CoinsAwarded;
                CarromSaveStore.Save(_save);
                if (won.CoinsAwarded >= 1000) _sound?.PlayVictory();
                else _sound?.PlayChestSparkle();

                int freeLeft = _dailyHooks.CanSpinFreeToday(DateTime.UtcNow) ? 1 : 0;
                int adLeft = _dailyHooks.RemainingRewardedSpinsToday(DateTime.UtcNow);
                if (_spinnerStatusText != null) _spinnerStatusText.text = $"JACKPOT WIN: {won.SegmentLabel}! ({freeLeft} FREE · {adLeft} AD LEFT)";
                ShowLobbyToast($"ROYAL WHEEL WON: {won.SegmentLabel}!");
                RefreshDailyHooksUi();

                if (won.CoinsAwarded > 0 && _coinFlyVfx != null && _lobbyCoinPillRect != null)
                {
                    _coinFlyVfx.PlayCoinBurst(wheelCenterPos, _lobbyCoinPillRect, _lobbyCoinsText, prevCoins, _save.coins, won.CoinsAwarded >= 500 ? 18 : 12);
                }
                else
                {
                    RefreshAllHudLabels();
                }
            });
        }

        private void BuildCoinBucketModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _bucketModal = CreateStudioCard("CoinBucketModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.01f, 0.005f, 0.86f), new Color(0.02f, 0.01f, 0.005f, 0.92f), Color.clear, 0f);
            var card = CreateStudioCard("BucketCard", _bucketModal.transform, new Vector2(0.06f, 0.20f), new Vector2(0.94f, 0.82f), ColCardTop, ColCardBot, ColBorderBrass, 0.10f);

            CreateText("BktTitle", card.transform, "TIMED CLUB COIN BUCKET", _fontDisplay, 38, ColInk, TextAlignmentOptions.Center, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.95f));
            CreateArtImage("BktIcon3D", card.transform, "Icons3D/icon_coin_bucket_walnut", new Vector2(0.24f, 0.45f), new Vector2(0.76f, 0.84f));

            var barTrack = CreateStudioCard("BktTrack", card.transform, new Vector2(0.08f, 0.37f), new Vector2(0.92f, 0.425f), ColBgDeep, ColBgDeep, ColBorderBrass, 0.45f);
            barTrack.AddComponent<RectMask2D>();
            var fillGo = new GameObject("BktFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barTrack.transform, false);
            var frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0.65f, 1f); frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            _bucketFillImg = fillGo.GetComponent<Image>();
            _bucketFillImg.color = ColEmeraldTop;

            _bucketStatusText = CreateText("BktStatus", card.transform, "273 / 420 COINS ACCRUED · 3.5H CYCLE", _fontMono, 18, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0.305f), new Vector2(0.96f, 0.365f));

            CreateTactileButton("CollectBucketBtn", card.transform, "COLLECT COINS", "FREE TIMED REWARD", new Vector2(0.06f, 0.185f), new Vector2(0.94f, 0.290f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 26, 0.10f, 0f, () => ClaimCoinBucketAction(false));
            CreateTactileButton("DoubleBucketBtn", card.transform, "2X COIN BOOST", "DOUBLE YOUR BUCKET HAUL", new Vector2(0.06f, 0.075f), new Vector2(0.65f, 0.168f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 20, 0.08f, 0f, () => ClaimCoinBucketAction(true));
            CreateTactileButton("CloseBucketBtn", card.transform, "CLOSE", "", new Vector2(0.68f, 0.075f), new Vector2(0.94f, 0.168f), ColCardBot, ColBgDeep, ColBorderBrass, ColInk, 20, 0.06f, 0f, () => _bucketModal.SetActive(false));
            _bucketModal.SetActive(false);
        }

        private void ClaimCoinBucketAction(bool doubled)
        {
            if (_dailyHooks == null) return;
            if (doubled && _adMob != null)
            {
                if (_bucketStatusText != null) _bucketStatusText.text = "LOADING 2X BOOST VIDEO...";
                _adMob.ShowRewardedAd(earned =>
                {
                    if (!earned)
                    {
                        if (_bucketStatusText != null) _bucketStatusText.text = "VIDEO NOT READY · TAP COLLECT FREE OR RETRY";
                        return;
                    }
                    ExecuteCoinBucketClaim(doubled: true);
                });
                return;
            }
            ExecuteCoinBucketClaim(doubled);
        }

        private void ExecuteCoinBucketClaim(bool doubled)
        {
            if (_dailyHooks == null) return;
            var res = _dailyHooks.ClaimCoinBucket(DateTime.UtcNow, doubled);
            if (!res.Claimed)
            {
                _sound?.PlayTap();
                if (_bucketStatusText != null) _bucketStatusText.text = "BUCKET FILLING · CHECK BACK IN A FEW MINUTES!";
                return;
            }
            _sound?.PlayChestSparkle();
            int prevCoins = _save.coins;
            _save.coins += res.CoinsAwarded;
            CarromSaveStore.Save(_save);
            RefreshDailyHooksUi();
            if (_bucketStatusText != null) _bucketStatusText.text = $"COLLECTED +{res.CoinsAwarded} COINS{(doubled ? " (2X BOOST)" : "")}!";
            ShowLobbyToast($"COIN BUCKET COLLECTED: +{res.CoinsAwarded} COINS!");
            _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.55f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevCoins, _save.coins, 14);
        }

        private void BuildChestsVaultModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _chestsModal = CreateStudioCard("ChestsVaultModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.01f, 0.005f, 0.86f), new Color(0.02f, 0.01f, 0.005f, 0.92f), Color.clear, 0f);
            var card = CreateStudioCard("ChestsCard", _chestsModal.transform, new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.79f), ColCardTop, ColCardBot, ColBorderBrass, 0.10f);

            CreateText("ChestsTitle", card.transform, "4-SLOT KIT BOXES & VAULT", _fontDisplay, 34, ColInk, TextAlignmentOptions.Center, new Vector2(0.05f, 0.85f), new Vector2(0.95f, 0.95f));
            CreateText("ChestsSub", card.transform, "WIN ONLINE MATCHES TO FILL CHESTS & GOLDEN KEYS", _fontMono, 16, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.85f));

            for (int slot = 0; slot < 4; slot++)
            {
                float x0 = 0.04f + slot * 0.235f;
                var slotGo = CreateStudioCard($"KitBoxSlot_{slot}", card.transform, new Vector2(x0, 0.44f), new Vector2(x0 + 0.215f, 0.74f), ColCardWarmTop, ColCardWarmBot, slot == 2 ? ColBorderBrass : ColBorderWarm, 0.18f);
                var btn = slotGo.AddComponent<Button>();
                btn.targetGraphic = slotGo.GetComponent<Image>();
                slotGo.AddComponent<TactileBevelButton>();
                _kitBoxIcons[slot] = CreateArtImage("KitBoxIcon3D", slotGo.transform, "Icons3D/icon_chest_bronze", new Vector2(0.12f, 0.34f), new Vector2(0.88f, 0.94f));
                _kitBoxLabels[slot] = CreateText("KitBoxLbl", slotGo.transform, "WIN 1v1", _fontMono, 17, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.36f));
                _kitBoxButtons[slot] = btn;
            }

            CreateTactileButton("OpenKeyVaultBtn", card.transform, "OPEN GOLDEN KEY VAULT", "10 KEYS = 1,200 COINS + 250 XP", new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.39f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 24, 0.10f, 0f, TryOpenGoldenKeyVaultAction);
            CreateTactileButton("CloseChestsBtn", card.transform, "CLOSE", "", new Vector2(0.28f, 0.08f), new Vector2(0.72f, 0.20f), ColCardBot, ColBgDeep, ColBorderBrass, ColInk, 22, 0.06f, 0f, () => _chestsModal.SetActive(false));
            _chestsModal.SetActive(false);
        }

        // ==================== OPTION 7A: GOOGLE · APPLE · FACEBOOK · SNAPCHAT SOCIAL CONNECT ====================

        private TMP_Text _profileStatsSummaryText;

        private void BuildSocialConnectModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _socialConnectModal = CreateStudioCard("SocialConnectModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.01f, 0.005f, 0.88f), new Color(0.02f, 0.01f, 0.005f, 0.94f), Color.clear, 0f);
            var card = CreateStudioCard("SocialCard", _socialConnectModal.transform, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.88f), ColCardTop, ColCardBot, ColBorderBrass, 0.10f);

            CreateArtImage("SocTrophy", card.transform, "Icons3D/icon_club_crest", new Vector2(0.06f, 0.83f), new Vector2(0.22f, 0.96f));
            CreateText("SocTitle", card.transform, "PLAYER PROFILE & CLOUD", _fontDisplay, 32, ColGold, TextAlignmentOptions.Left, new Vector2(0.24f, 0.88f), new Vector2(0.94f, 0.96f));
            _profileStatsSummaryText = CreateText("ProfStats", card.transform, "ELO 1,200 · WINS 0 · COINS 1,000", _fontDisplay, 20, ColInk, TextAlignmentOptions.Left, new Vector2(0.24f, 0.82f), new Vector2(0.94f, 0.88f));

            var copyIdBtn = CreateTactileButton("CopyPlayerIdBtn", card.transform, "COPY PLAYER ID", "", new Vector2(0.07f, 0.725f), new Vector2(0.93f, 0.795f), ColCardWarmTop, ColCardWarmBot, ColBorderBrass, ColGold, 22, 0.06f, 0f, () =>
            {
                string pid = string.IsNullOrEmpty(_save?.userId) ? "ESS-GUEST" : $"ESS-{_save.userId.Substring(0, Math.Min(8, _save.userId.Length)).ToUpperInvariant()}";
                GUIUtility.systemCopyBuffer = pid;
                _sound?.PlayTap();
                if (_socialConnectStatusText != null) _socialConnectStatusText.text = $"COPIED PLAYER ID: {pid}";
            });

            _socialConnectStatusText = CreateText("SocSub", card.transform, "LINK CLOUD TO SYNC ACROSS DEVICES (+500 COINS)", _fontDisplay, 18, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.05f, 0.655f), new Vector2(0.95f, 0.715f));

            CreateTactileButton("LinkGoogleBtn", card.transform, "CONTINUE WITH GOOGLE", "SYNC CLOUD PROFILE & GOOGLE PLAY", new Vector2(0.07f, 0.535f), new Vector2(0.93f, 0.635f), new Color(0.97f, 0.96f, 0.94f), new Color(0.86f, 0.84f, 0.80f), new Color(0.26f, 0.52f, 0.96f), new Color(0.11f, 0.11f, 0.14f), 25, 0.09f, 0f, () => LinkSocialProviderAction("google"));
            CreateTactileButton("LinkFacebookBtn", card.transform, "CONTINUE WITH FACEBOOK", "CHALLENGE FACEBOOK FRIENDS LIVE", new Vector2(0.07f, 0.420f), new Vector2(0.93f, 0.520f), new Color(0.12f, 0.50f, 0.98f), new Color(0.07f, 0.36f, 0.78f), new Color(0.05f, 0.24f, 0.56f), Color.white, 25, 0.09f, 0f, () => LinkSocialProviderAction("facebook"));
            CreateTactileButton("LinkSnapchatBtn", card.transform, "CONTINUE WITH SNAPCHAT", "BITMOJI AVATAR & STORY INVITES", new Vector2(0.07f, 0.305f), new Vector2(0.93f, 0.405f), new Color(1.00f, 0.98f, 0.12f), new Color(0.92f, 0.84f, 0.02f), new Color(0.68f, 0.58f, 0.00f), new Color(0.09f, 0.08f, 0.05f), 25, 0.09f, 0f, () => LinkSocialProviderAction("snapchat"));
            CreateTactileButton("LinkAppleBtn", card.transform, "SIGN IN WITH APPLE", "PRIVATE RELAY · iPHONE & iPAD SYNC", new Vector2(0.07f, 0.190f), new Vector2(0.93f, 0.290f), new Color(0.18f, 0.18f, 0.20f), new Color(0.08f, 0.08f, 0.10f), ColBorderBrass, Color.white, 25, 0.09f, 0f, () => LinkSocialProviderAction("apple"));

            CreateTactileButton("CloseSocialBtn", card.transform, "CLOSE PROFILE", "", new Vector2(0.18f, 0.065f), new Vector2(0.82f, 0.155f), ColCardBot, ColBgDeep, ColBorderWarm, ColInk, 24, 0.06f, 0f, () => _socialConnectModal.SetActive(false));
            _socialConnectModal.SetActive(false);
        }

        private void BuildForceUpdateModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _forceUpdateModal = CreateStudioCard("ForceUpdateBlockingModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.03f, 0.07f, 0.96f), new Color(0.01f, 0.01f, 0.03f, 0.99f), Color.clear, 0f);
            var card = CreateStudioCard("ForceUpdateCard", _forceUpdateModal.transform, new Vector2(0.06f, 0.25f), new Vector2(0.94f, 0.75f), ColCardTop, ColCardBot, ColGold, 0.12f);
            CreateArtImage("ForceUpdCrest", card.transform, "Icons3D/icon_club_crest", new Vector2(0.36f, 0.72f), new Vector2(0.64f, 0.94f));
            CreateText("ForceUpdTitle", card.transform, "UPDATE REQUIRED", _fontDisplay, 40, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.72f));
            _forceUpdateBodyText = CreateText("ForceUpdBody", card.transform, "A mandatory Carrom Clash update is live with critical online fixes. Please update on Google Play to continue.", _fontDisplay, 22, ColInk, TextAlignmentOptions.Center, new Vector2(0.07f, 0.30f), new Vector2(0.93f, 0.56f));
            _forceUpdateBodyText.textWrappingMode = TextWrappingModes.Normal;
            CreateTactileButton("ForceUpdPlayBtn", card.transform, "UPDATE ON GOOGLE PLAY", "REQUIRED TO CONTINUE PLAYING", new Vector2(0.07f, 0.09f), new Vector2(0.93f, 0.27f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 28, 0.10f, 0.65f, () =>
            {
                _sound?.PlayTap();
                Application.OpenURL(_forceUpdateStoreUrl);
            });
            _forceUpdateModal.SetActive(false);
        }

        private System.Collections.IEnumerator CheckForceUpdateGateRoutine()
        {
            var cfg = Resources.Load<CarromBuildConfig>("CarromBuildConfig");
            string baseUrl = cfg != null ? cfg.ResolveBaseApiUrl(Application.absoluteURL) : "https://carrom.emperorsmartsolutions.com";
            string url = $"{baseUrl}/v1/config/version";
            using (var req = UnityEngine.Networking.UnityWebRequest.Get(url))
            {
                req.timeout = 6;
                yield return req.SendWebRequest();
                if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success) yield break;
                var dto = JsonUtility.FromJson<ForceUpdateConfigDto>(req.downloadHandler.text);
                if (dto == null) yield break;
                if (!string.IsNullOrEmpty(dto.playStoreUrl)) _forceUpdateStoreUrl = dto.playStoreUrl;
                if (dto.minSupportedVersionCode > CarromBuildConfig.CurrentAndroidVersionCode)
                {
                    if (_forceUpdateBodyText != null && !string.IsNullOrEmpty(dto.message))
                    {
                        _forceUpdateBodyText.text = dto.message;
                    }
                    if (_forceUpdateModal != null)
                    {
                        _forceUpdateModal.transform.SetAsLastSibling();
                        _forceUpdateModal.SetActive(true);
                    }
                }
            }
        }

        private void RefreshSocialConnectUi()
        {
            if (_profileStatsSummaryText != null && _save != null)
            {
                _profileStatsSummaryText.text = $"{_save.displayName} · ELO {_save.eloRating:N0} · WINS {_save.totalWins}/{_save.totalMatches} · QUEENS {_save.queensCovered}";
            }
            if (_socialConnectStatusText == null || _save == null) return;
            if (_save.linkedProviders != null && _save.linkedProviders.Count > 0)
            {
                _socialConnectStatusText.text = $"CONNECTED: {string.Join(" · ", _save.linkedProviders).ToUpperInvariant()} (CLOUD SAFE)";
                _socialConnectStatusText.color = ColGold;
            }
            else
            {
                _socialConnectStatusText.text = "PLAYING AS ONLINE GUEST · LINK FOR +500 COINS!";
                _socialConnectStatusText.color = ColEmeraldBright;
            }
        }

        private void FinalizeVerifiedSocialLink(string cleanProv, CarromPlayerDto serverPlayer = null)
        {
            if (_save.linkedProviders == null) _save.linkedProviders = new List<string>();
            if (serverPlayer != null) ApplyServerPlayerDto(serverPlayer);
            if (!_save.linkedProviders.Contains(cleanProv)) _save.linkedProviders.Add(cleanProv);
            _save.provider = cleanProv;

            int bonus = 0;
            int prevCoins = _save.coins;
            if (!_save.socialLinkBonusClaimed)
            {
                _save.socialLinkBonusClaimed = true;
                bonus = 500;
                _save.coins += bonus;
            }
            CarromSaveStore.Save(_save);
            RefreshAllHudLabels();
            RefreshSocialConnectUi();
            if (_socialConnectModal != null) _socialConnectModal.SetActive(false);
            if (_vicSocialCtaGo != null) _vicSocialCtaGo.SetActive(false);
            _sound?.PlayChestSparkle();

            _coreClient?.TrackTelemetryEvent("carrom_clash_021", "SOCIAL_LOGIN", _save.deviceKey, _save.countryCode, $"{{\"provider\":\"{cleanProv}\"}}");

            string bitmojiNote = cleanProv == "snapchat" && !string.IsNullOrEmpty(_save.avatarUrl) ? " · BITMOJI SYNCED" : "";
            if (bonus > 0)
            {
                _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevCoins, _save.coins, 14);
                ShowLobbyToast($"CONNECTED {cleanProv.ToUpperInvariant()}{bitmojiNote} · +500 COINS!");
            }
            else
            {
                ShowLobbyToast($"WELCOME {_save.displayName.ToUpperInvariant()}{bitmojiNote}!");
            }
        }

        private void TryStartNativeAndroidGoogleSignIn(bool autoLaunch)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            string webClientId = (_oauthConfig != null && !string.IsNullOrWhiteSpace(_oauthConfig.googleWebClientId))
                ? _oauthConfig.googleWebClientId
                : "186676048596-cjr8b1a61ggrdtn7fhi0511a2lteaelj.apps.googleusercontent.com";
            if (string.IsNullOrWhiteSpace(webClientId))
            {
                if (!autoLaunch) StartBrowserOAuthFlow("google");
                return;
            }
            _lastGoogleRequestWasExplicit = !autoLaunch;
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carromclash.CarromGoogleAuthBridge"))
                {
                    bridge.CallStatic(autoLaunch ? "signInAuto" : "signInExplicit", activity, webClientId, gameObject.name);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CarromClash] Native Google CredentialManager fallback: {ex.Message}");
                if (!autoLaunch) StartBrowserOAuthFlow("google");
            }
#else
            if (!autoLaunch) StartBrowserOAuthFlow("google");
#endif
        }

        // Invoked from CarromGoogleAuthBridge.java via UnitySendMessage
        public void OnNativeGoogleIdToken(string idToken)
        {
            if (string.IsNullOrWhiteSpace(idToken) || _aws == null || !_aws.IsOnlineAuthenticated) return;
            _aws.LinkSocialProvider("google", idToken, res =>
            {
                if (res != null && !string.IsNullOrEmpty(res.accessToken)) _save.accessToken = res.accessToken;
                FinalizeVerifiedSocialLink("google", res?.player);
            }, err =>
            {
                if (_lastGoogleRequestWasExplicit)
                {
                    ShowLobbyToast("GOOGLE VERIFICATION FAILED · TRY AGAIN");
                }
            });
        }

        // Invoked from CarromGoogleAuthBridge.java via UnitySendMessage
        public void OnNativeGoogleAuthError(string reason)
        {
            if (!_lastGoogleRequestWasExplicit) return;
            _lastGoogleRequestWasExplicit = false;
            if (string.Equals(reason, "CANCELED", StringComparison.OrdinalIgnoreCase))
            {
                ShowLobbyToast("GOOGLE SIGN-IN CANCELLED");
                return;
            }
            // Fallback seamlessly to server-brokered OAuth 2.0 PKCE in Chrome Custom Tab / Browser!
            StartBrowserOAuthFlow("google");
        }

        private void StartBrowserOAuthFlow(string cleanProv)
        {
            if (_aws == null || !_aws.IsOnlineAuthenticated)
            {
                ShowLobbyToast("CONNECTING TO SERVER · TAP AGAIN IN A MOMENT");
                AuthenticateSilently();
                return;
            }

            string sessionId = $"co_{Guid.NewGuid():N}";
            _pendingOAuthSessionId = sessionId;
            _pendingOAuthProvider = cleanProv;
            if (_socialConnectStatusText != null)
            {
                _socialConnectStatusText.text = $"COMPLETING {cleanProv.ToUpperInvariant()} SIGN-IN IN BROWSER...";
                _socialConnectStatusText.color = ColGold;
            }
            ShowLobbyToast($"OPENING {cleanProv.ToUpperInvariant()} LOGIN...");
            Application.OpenURL(_aws.BuildOAuthStartUrl(cleanProv, sessionId));
        }

        private void HandleDeepLinkActivated(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            if (!url.StartsWith("carromclash://oauth", StringComparison.OrdinalIgnoreCase)) return;

            try
            {
                var uri = new Uri(url);
                string q = uri.Query.TrimStart('?');
                foreach (string pair in q.Split('&'))
                {
                    string[] kv = pair.Split('=');
                    if (kv.Length == 2 && string.Equals(kv[0], "sessionId", StringComparison.OrdinalIgnoreCase))
                    {
                        _pendingOAuthSessionId = Uri.UnescapeDataString(kv[1]);
                    }
                    else if (kv.Length == 2 && string.Equals(kv[0], "provider", StringComparison.OrdinalIgnoreCase))
                    {
                        _pendingOAuthProvider = Uri.UnescapeDataString(kv[1]).ToLowerInvariant();
                    }
                }
            }
            catch { }

            if (!string.IsNullOrEmpty(_pendingOAuthSessionId) && !_isPollingOAuth)
            {
                StartCoroutine(PollPendingOAuthSessionCoroutine());
            }
        }

        private System.Collections.IEnumerator PollPendingOAuthSessionCoroutine()
        {
            if (_isPollingOAuth || string.IsNullOrEmpty(_pendingOAuthSessionId) || _aws == null) yield break;
            _isPollingOAuth = true;
            string sid = _pendingOAuthSessionId;

            for (int attempt = 0; attempt < 4; attempt++)
            {
                bool finished = false;
                bool keepTrying = false;

                _aws.CompleteOAuthSession(sid, res =>
                {
                    if (res == null || res.status == "PENDING")
                    {
                        keepTrying = true;
                    }
                    else if (res.status == "COMPLETED")
                    {
                        _pendingOAuthSessionId = "";
                        if (!string.IsNullOrEmpty(res.accessToken)) _save.accessToken = res.accessToken;
                        FinalizeVerifiedSocialLink(string.IsNullOrEmpty(res.provider) ? _pendingOAuthProvider : res.provider.ToLowerInvariant(), res.player);
                    }
                    else
                    {
                        _pendingOAuthSessionId = "";
                        RefreshSocialConnectUi();
                        ShowLobbyToast(string.IsNullOrEmpty(res.message) ? "SIGN-IN NOT COMPLETED" : res.message.ToUpperInvariant());
                    }
                    finished = true;
                }, _ =>
                {
                    _pendingOAuthSessionId = "";
                    finished = true;
                });

                while (!finished) yield return null;
                if (string.IsNullOrEmpty(_pendingOAuthSessionId) || !keepTrying) break;
                yield return new WaitForSeconds(1.0f);
            }

            _isPollingOAuth = false;
        }

        private void LinkSocialProviderAction(string provider)
        {
            _sound?.PlayTap();
            string cleanProv = provider.ToLowerInvariant();
            if (_save.linkedProviders == null) _save.linkedProviders = new List<string>();

            if (_aws != null && _aws.IsOnlineAuthenticated)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                bool realConfigured = _oauthConfig != null && (
                    (cleanProv == "google" && _oauthConfig.googleConfigured) ||
                    (cleanProv == "snapchat" && _oauthConfig.snapchatConfigured) ||
                    (cleanProv == "facebook" && _oauthConfig.facebookConfigured));
                if (!realConfigured)
                {
                    string devToken = $"dev:{_save.deviceKey}:{cleanProv}@club.local:{_save.displayName}";
                    _aws.LinkSocialProvider(cleanProv, devToken, res =>
                    {
                        FinalizeVerifiedSocialLink(cleanProv, res?.player);
                    }, _ => FinalizeVerifiedSocialLink(cleanProv));
                    return;
                }
#endif
                if (cleanProv == "google")
                {
                    TryStartNativeAndroidGoogleSignIn(autoLaunch: false);
                }
                else
                {
                    StartBrowserOAuthFlow(cleanProv);
                }
            }
            else
            {
                ShowLobbyToast("CONNECTING TO SERVER · PLEASE TRY AGAIN");
                AuthenticateSilently();
            }
        }

        private void BuildModeTile(Transform parent, string name, string iconRel, string title, string sub, Vector2 aMin, Vector2 aMax, Action onClick)
        {
            var cardGo = CreateStudioCard(name, parent, aMin, aMax, ColCardTop, ColCardBot, ColBorderWarm, 0.20f, 0.06f);
            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = cardGo.GetComponent<Image>();
            cardGo.AddComponent<TactileBevelButton>();
            btn.onClick.AddListener(() => onClick());

            CreateArtImage("TileIcon", cardGo.transform, iconRel, new Vector2(0.05f, 0.14f), new Vector2(0.32f, 0.86f));
            CreateText("TileTitle", cardGo.transform, title, _fontDisplay, 25, ColInk, TextAlignmentOptions.Left, new Vector2(0.35f, 0.48f), new Vector2(0.95f, 0.88f));
            CreateText("TileSub", cardGo.transform, sub, _fontMono, 17, ColGold, TextAlignmentOptions.Left, new Vector2(0.35f, 0.14f), new Vector2(0.95f, 0.48f));
        }

        // ==================== SCREEN 02: OPTION 2A FULL-WIDTH HORIZONTAL SWIPE CITY CAROUSEL ====================

        private void BuildCityClubTourScreen()
        {
            var root = _tourScreen.transform;

            var tourBackBtn = CreateTactileButton("TourBackBtn", root, "", "", new Vector2(0.04f, 0.916f), new Vector2(0.16f, 0.972f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 22, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                ShowScreen("lobby");
            });
            CreateUtilityIconImage("TourBackIco", tourBackBtn.transform, CarromUtilityIconKind.BackArrow, ColInk, new Vector2(0.22f, 0.20f), new Vector2(0.78f, 0.80f));
            CreateText("TourKicker", root, "SWIPE TO CHOOSE ARENA", _fontMono, 18, ColGold, TextAlignmentOptions.Center, new Vector2(0.24f, 0.948f), new Vector2(0.74f, 0.978f));
            CreateText("TourTitle", root, "CITY CLUB TOUR", _fontDisplay, 38, ColInk, TextAlignmentOptions.Center, new Vector2(0.22f, 0.908f), new Vector2(0.76f, 0.952f));

            var coinPill = CreateStudioCard("TourCoins", root, new Vector2(0.76f, 0.918f), new Vector2(0.96f, 0.970f), ColCardTop, ColCardBot, ColBorderBrass, 0.42f);
            _tourCoinPillRect = coinPill.GetComponent<RectTransform>();
            CreateArtImage("TCoin", coinPill.transform, "Icons3D/icon_coin_gold", new Vector2(0.08f, 0.14f), new Vector2(0.36f, 0.86f));
            _tourCoinsText = CreateText("TCoinVal", coinPill.transform, "500", _fontMono, 24, ColGold, TextAlignmentOptions.Center, new Vector2(0.36f, 0f), new Vector2(0.96f, 1f));

            // 4-Mode Segmented Control
            var seg = CreateStudioCard("TourModeSeg", root, new Vector2(0.04f, 0.835f), new Vector2(0.96f, 0.895f), ColCardBot, ColBgDeep, ColBorderWarm, 0.24f);
            string[] modes = { "Classic", "Disc Pool", "Freestyle", "2v2 Pairs" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var btn = CreateTactileButton($"TourMode_{i}", seg.transform, modes[i], "",
                    new Vector2(0.015f + i * 0.244f, 0.10f), new Vector2(0.252f + i * 0.244f, 0.90f),
                    i == 0 ? ColCardTop : new Color(0, 0, 0, 0),
                    i == 0 ? ColCardBot : new Color(0, 0, 0, 0),
                    i == 0 ? ColBorderBrass : Color.clear,
                    i == 0 ? ColGold : ColInkMuted, 22, 0f, 0f, () => SelectTourMode(idx));
                _tourModeSurfaces[i] = btn.GetComponent<StudioCardSurface>();
            }

            // FULL-WIDTH HORIZONTAL SWIPE VIEWPORT (8 Ball Pool / Carrom Pool style — ZERO 6-tables-underneath strip!)
            var viewportGo = new GameObject("CitySwipeViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(CarromSwipeCarousel));
            viewportGo.transform.SetParent(root, false);
            var vpRt = viewportGo.GetComponent<RectTransform>();
            vpRt.anchorMin = new Vector2(0f, 0.185f);
            vpRt.anchorMax = new Vector2(1f, 0.818f);
            vpRt.offsetMin = Vector2.zero; vpRt.offsetMax = Vector2.zero;
            var vpImg = viewportGo.GetComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.001f); // Transparent drag catcher across full swipe viewport
            vpImg.raycastTarget = true;

            _citySwipeCarousel = viewportGo.GetComponent<CarromSwipeCarousel>();
            _citySwipeCarousel.Initialize(vpRt);
            _citySwipeCarousel.OnSelectedIndexChanged += idx =>
            {
                _sound?.PlayTap();
                _selectedClubIndex = idx;
                if (_lobbyHeroClubBadge != null) _lobbyHeroClubBadge.text = $"{CityClubs[idx].Name} READY";
            };

            for (int i = 0; i < CityClubs.Length; i++)
            {
                int capturedIdx = i;
                CityClubDef c = CityClubs[i];
                var cardGo = CreateStudioCard($"SwipeClubCard_{i}", viewportGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ColCardTop, ColCardBot, ColBorderBrass, 0.09f);
                CreateText("ClubIdx", cardGo.transform, $"ARENA {i + 1} OF {CityClubs.Length}", _fontDisplay, 19, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.06f, 0.90f), new Vector2(0.54f, 0.96f));
                // Sculpted dark-navy player count chip (ZERO AI neon green LIVE badge!)
                var popChip = CreateStudioCard("PlayerCountChip", cardGo.transform, new Vector2(0.66f, 0.90f), new Vector2(0.94f, 0.96f), ColBgDeep, ColBgDeep, ColBorderWarm, 0.34f);
                CreateText("ClubOn", popChip.transform, $"{c.OnlineCount:N0}", _fontDisplay, 20, ColInk, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                CreateText("ClubName", cardGo.transform, c.Name, _fontDisplay, 40, ColInk, TextAlignmentOptions.Center, new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.90f));
                CreateText("ClubSub", cardGo.transform, c.Subtitle, _fontBody, 19, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.81f));

                // 100% Procedural Mathematical City Board Preview (Rounded Corners — ZERO white PNG artifacts!)
                CreateArtImage("ClubBoard3D", cardGo.transform, $"Boards3D/{c.BoardId}", new Vector2(0.11f, 0.315f), new Vector2(0.89f, 0.735f));

                var stakesCard = CreateStudioCard("StakesBar", cardGo.transform, new Vector2(0.06f, 0.180f), new Vector2(0.94f, 0.298f), ColBgDeep, ColCardBot, ColBorderWarm, 0.22f);
                CreateText("EntryK", stakesCard.transform, "ENTRY", _fontDisplay, 16, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.02f, 0.54f), new Vector2(0.48f, 0.94f));
                CreateText("EntryV", stakesCard.transform, c.EntryCoins.ToString("N0"), _fontDisplay, 30, ColInk, TextAlignmentOptions.Center, new Vector2(0.02f, 0.06f), new Vector2(0.48f, 0.56f));
                CreateText("PrizeK", stakesCard.transform, "WINNER PRIZE", _fontDisplay, 16, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.52f, 0.54f), new Vector2(0.98f, 0.94f));
                CreateText("PrizeV", stakesCard.transform, c.PrizeCoins.ToString("N0"), _fontDisplay, 30, ColGold, TextAlignmentOptions.Center, new Vector2(0.52f, 0.06f), new Vector2(0.98f, 0.56f));

                CreateTactileButton($"PlayClubBtn_{i}", cardGo.transform, $"PLAY {c.ShortName.ToUpperInvariant()}", "",
                    new Vector2(0.06f, 0.036f), new Vector2(0.94f, 0.160f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 32, 0.11f, 0.65f, () =>
                    {
                        _selectedClubIndex = capturedIdx;
                        StartSelectedCityClubMatch();
                    });

                _citySwipeCarousel.RegisterCard(cardGo.GetComponent<RectTransform>());
            }

            // Crisp Minimal Pagination Dots (tappable too — ZERO mini-table strip!)
            var dotsRow = CreateRect("PaginationDots", root, new Vector2(0.24f, 0.128f), new Vector2(0.76f, 0.172f), Vector2.zero, Vector2.zero);
            for (int i = 0; i < CityClubs.Length; i++)
            {
                int dotIdx = i;
                float u0 = (float)i / CityClubs.Length;
                float u1 = (float)(i + 1) / CityClubs.Length;
                var dotBtnGo = new GameObject($"ClubDot_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                dotBtnGo.transform.SetParent(dotsRow, false);
                var drt = dotBtnGo.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2(u0 + 0.04f, 0.24f);
                drt.anchorMax = new Vector2(u1 - 0.04f, 0.76f);
                drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;
                var dImg = dotBtnGo.GetComponent<Image>();
                dImg.sprite = _circleSprite;
                dImg.preserveAspect = true;
                var dBtn = dotBtnGo.GetComponent<Button>();
                dBtn.targetGraphic = dImg;
                dBtn.onClick.AddListener(() => _citySwipeCarousel.SnapTo(dotIdx, instant: false));
                _citySwipeCarousel.RegisterPaginationDot(dImg);
            }
            _citySwipeCarousel.SnapTo(0, instant: true);

            // Private Cross-Play Bar
            CreateTactileButton("TourPrivateBar", root, "PRIVATE FRIEND TABLE  ·  CAR-XXXX", "INVITE VIA WHATSAPP · SNAPCHAT · FACEBOOK",
                new Vector2(0.04f, 0.028f), new Vector2(0.96f, 0.112f), ColCardTop, ColCardBot, ColBorderBrass, ColGold, 23, 0.07f, 0f, OpenPrivateRoomModal);
        }

        private void SelectTourMode(int idx)
        {
            _sound?.PlayTap();
            if (idx == 0) { _selectedMode = CarromMode.ClassicQueen; _selectedPlayerCount = 2; }
            else if (idx == 1) { _selectedMode = CarromMode.DiscPool; _selectedPlayerCount = 2; }
            else if (idx == 2) { _selectedMode = CarromMode.Freestyle; _selectedPlayerCount = 2; }
            else { _selectedMode = CarromMode.ClassicQueen; _selectedPlayerCount = 4; }

            for (int i = 0; i < 4; i++)
            {
                if (_tourModeSurfaces[i] == null) continue;
                bool active = i == idx;
                _tourModeSurfaces[i].Configure(
                    active ? ColCardTop : new Color(0, 0, 0, 0),
                    active ? ColCardBot : new Color(0, 0, 0, 0),
                    active ? ColBorderBrass : Color.clear,
                    Color.clear, 0.22f, active ? 0.014f : 0f, 0f, active ? 0.16f : 0f, 0f);
                var lbl = _tourModeSurfaces[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.color = active ? ColGold : ColInkMuted;
            }
        }

        // ==================== SCREEN 02b: HIGH-PULSE LIVE VS MATCHMAKING STAGE ====================

        private void BuildVsScreen()
        {
            var root = _vsScreen.transform;
            var backBtn = CreateTactileButton("VsBackBtn", root, "", "", new Vector2(0.04f, 0.912f), new Vector2(0.16f, 0.968f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 22, 0.05f, 0f, () =>
            {
                _sound?.PlayTap();
                _vsIsPublicSearch = false;
                _ws?.SendJson("{\"type\":\"LEAVE_QUEUE\"}");
                ShowScreen("tour");
            });
            CreateUtilityIconImage("VsBackIco", backBtn.transform, CarromUtilityIconKind.BackArrow, ColInk, new Vector2(0.22f, 0.20f), new Vector2(0.78f, 0.80f));

            _vsHeaderText = CreateText("VsHeader", root, "CLASSIC QUEEN · 1v1 CLUB MATCH", _fontDisplay, 32, ColInk, TextAlignmentOptions.Center, new Vector2(0.18f, 0.912f), new Vector2(0.95f, 0.968f));

            // Concentric Expanding Sonar Radar Rings behind the VS Arena Stage
            var r1Go = new GameObject("VsRadarRing1", typeof(RectTransform), typeof(Image));
            r1Go.transform.SetParent(root, false);
            _vsRadarRing1 = r1Go.GetComponent<RectTransform>();
            _vsRadarRing1.anchorMin = new Vector2(0.18f, 0.34f); _vsRadarRing1.anchorMax = new Vector2(0.82f, 0.72f);
            _vsRadarRing1.offsetMin = Vector2.zero; _vsRadarRing1.offsetMax = Vector2.zero;
            var r1Img = r1Go.GetComponent<Image>();
            r1Img.sprite = _circleSprite; r1Img.preserveAspect = true; r1Img.color = new Color(ColGold.r, ColGold.g, ColGold.b, 0.25f); r1Img.raycastTarget = false;

            var r2Go = new GameObject("VsRadarRing2", typeof(RectTransform), typeof(Image));
            r2Go.transform.SetParent(root, false);
            _vsRadarRing2 = r2Go.GetComponent<RectTransform>();
            _vsRadarRing2.anchorMin = new Vector2(0.18f, 0.34f); _vsRadarRing2.anchorMax = new Vector2(0.82f, 0.72f);
            _vsRadarRing2.offsetMin = Vector2.zero; _vsRadarRing2.offsetMax = Vector2.zero;
            var r2Img = r2Go.GetComponent<Image>();
            r2Img.sprite = _circleSprite; r2Img.preserveAspect = true; r2Img.color = new Color(ColEmeraldBright.r, ColEmeraldBright.g, ColEmeraldBright.b, 0.22f); r2Img.raycastTarget = false;

            // Player 1 Card
            var p1Card = CreateStudioCard("P1Card", root, new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.82f), ColCardTop, ColCardBot, ColEmeraldBright, 0.16f);
            CreateArtImage("P1Figurine", p1Card.transform, "Characters/char_01_arjun_striker", new Vector2(0.04f, 0.08f), new Vector2(0.24f, 0.92f));
            _vsPlayer1Text = CreateText("P1Label", p1Card.transform, _save.displayName, _fontDisplay, 32, ColEmeraldBright, TextAlignmentOptions.Left, new Vector2(0.27f, 0.10f), new Vector2(0.95f, 0.90f));

            // Center 3D Gold Coin Stake Pot Medallion (100 + 100 -> 200 POT)
            var potCard = CreateStudioCard("VsPotCard", root, new Vector2(0.24f, 0.485f), new Vector2(0.76f, 0.645f), ColCardWarmTop, ColCardWarmBot, ColGold, 0.26f);
            CreateArtImage("VsPotCoin3D", potCard.transform, "Icons3D/icon_coin_gold", new Vector2(0.08f, 0.16f), new Vector2(0.34f, 0.84f));
            CreateText("VsPotKicker", potCard.transform, "WINNER PRIZE POT", _fontMono, 18, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.36f, 0.56f), new Vector2(0.95f, 0.88f));
            _vsPotAmountText = CreateText("VsPotAmt", potCard.transform, "200", _fontDisplay, 48, ColGold, TextAlignmentOptions.Left, new Vector2(0.36f, 0.10f), new Vector2(0.95f, 0.60f));

            // Challenger Slot-Reel Card
            var p2Card = CreateStudioCard("P2Card", root, new Vector2(0.06f, 0.305f), new Vector2(0.94f, 0.445f), ColCardTop, ColCardBot, ColCrimson, 0.16f);
            var p2ReelGo = new GameObject("P2AvatarReel", typeof(RectTransform), typeof(Image));
            p2ReelGo.transform.SetParent(p2Card.transform, false);
            var p2ReelRt = p2ReelGo.GetComponent<RectTransform>();
            p2ReelRt.anchorMin = new Vector2(0.75f, 0.10f); p2ReelRt.anchorMax = new Vector2(0.95f, 0.90f);
            p2ReelRt.offsetMin = Vector2.zero; p2ReelRt.offsetMax = Vector2.zero;
            _vsP2ReelImg = p2ReelGo.GetComponent<Image>();
            _vsP2ReelImg.sprite = CarromAvatarLoader.GetDefaultCircularCrest(1);
            _vsP2ReelImg.preserveAspect = true;
            _vsP2ReelImg.raycastTarget = false;
            _vsPlayer2Text = CreateText("P2Label", p2Card.transform, "SCANNING CLUB...", _fontDisplay, 30, ColCrimsonSoftText, TextAlignmentOptions.Right, new Vector2(0.05f, 0.10f), new Vector2(0.72f, 0.90f));

            _vsSearchTimerText = CreateText("VsSearchTimer", root, "SEARCHING LIVE PLAYERS  ·  0.0s", _fontMono, 22, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.215f), new Vector2(0.95f, 0.275f));
            _vsStatusText = CreateText("VsStatus", root, "EQUAL STRIKER WEIGHT · FAIR CLUB RULES", _fontBody, 20, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.05f, 0.155f), new Vector2(0.95f, 0.205f));

            var cancelBtn = CreateTactileButton("VsCancelBtn", root, "CANCEL SEARCH", "", new Vector2(0.22f, 0.055f), new Vector2(0.78f, 0.130f), ColCardBot, ColBgDeep, ColBorderWarm, ColInkSub, 22, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                _vsIsPublicSearch = false;
                _ws?.SendJson("{\"type\":\"LEAVE_QUEUE\"}");
                ShowScreen("tour");
            });
            CreateUtilityIconImage("VsCancelIco", cancelBtn.transform, CarromUtilityIconKind.CloseX, ColInkSub, new Vector2(0.08f, 0.26f), new Vector2(0.18f, 0.74f));
        }

        private void BuildPrivateRoomModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _privateRoomModal = CreateStudioCard("PrivateRoomModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.05f, 0.14f, 0.88f), new Color(0.01f, 0.03f, 0.09f, 0.94f), Color.clear, 0f);
            var card = CreateStudioCard("PrivateCard", _privateRoomModal.transform, new Vector2(0.06f, 0.20f), new Vector2(0.94f, 0.82f), ColCardTop, ColCardBot, ColBorderBrass, 0.10f);

            CreateText("PrivTitle", card.transform, "PRIVATE FRIEND TABLE", _fontDisplay, 36, ColGold, TextAlignmentOptions.Center, new Vector2(0.08f, 0.86f), new Vector2(0.84f, 0.95f));
            var closeBtn = CreateTactileButton("PrivCloseBtn", card.transform, "", "", new Vector2(0.84f, 0.875f), new Vector2(0.955f, 0.955f), ColCardBot, ColBgDeep, ColBorderWarm, ColInk, 22, 0.04f, 0f, () => _privateRoomModal.SetActive(false));
            CreateUtilityIconImage("PrivCloseX", closeBtn.transform, CarromUtilityIconKind.CloseX, ColInk, new Vector2(0.24f, 0.22f), new Vector2(0.76f, 0.78f));

            var codeBox = CreateStudioCard("PrivCodeBox", card.transform, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.82f), ColCardBot, ColBgDeep, ColBorderBrass, 0.16f);
            CreateText("PrivCodeKicker", codeBox.transform, "SHAREABLE TABLE CODE", _fontBody, 19, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.92f));
            _vsRoomCodeText = CreateText("CodeValue", codeBox.transform, "CAR-XXXX", _fontMono, 48, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.70f));

            CreateTactileButton("CreateRoomBtn", card.transform, "HOST TABLE", "", new Vector2(0.06f, 0.42f), new Vector2(0.49f, 0.53f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 24, 0.09f, 0f, CreatePrivateRoomAction);

            var copyBtn = CreateTactileButton("CopyCodeBtn", card.transform, "   COPY", "", new Vector2(0.51f, 0.42f), new Vector2(0.73f, 0.53f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 21, 0.09f, 0f, () =>
            {
                _sound?.PlayTap();
                if (!string.IsNullOrEmpty(_activeRoomCode))
                {
#if UNITY_WEBGL && !UNITY_EDITOR
                    CarromCopyText(_activeRoomCode);
#else
                    GUIUtility.systemCopyBuffer = _activeRoomCode;
#endif
                    ShowLobbyToast($"COPIED {_activeRoomCode}!");
                }
            });
            CreateUtilityIconImage("CopyIco", copyBtn.transform, CarromUtilityIconKind.Copy, ColDarkText, new Vector2(0.10f, 0.25f), new Vector2(0.32f, 0.75f));

            var shareBtn = CreateTactileButton("ShareCodeBtn", card.transform, "   INVITE", "", new Vector2(0.75f, 0.42f), new Vector2(0.94f, 0.53f), ColBaizeTop, ColBaizeBot, ColCobaltLip, Color.white, 20, 0.09f, 0f, () =>
            {
                _sound?.PlayTap();
                string code = string.IsNullOrEmpty(_activeRoomCode) ? "CAR-XXXX" : _activeRoomCode;
                string inviteMsg = $"Join my Carrom Clash table! Code: {code} — https://play.google.com/store/apps/details?id=com.emperorsmartsolutions.carromclash";
                GUIUtility.systemCopyBuffer = inviteMsg;
                Application.OpenURL($"https://wa.me/?text={Uri.EscapeDataString(inviteMsg)}");
            });
            CreateUtilityIconImage("ShareIco", shareBtn.transform, CarromUtilityIconKind.Share, Color.white, new Vector2(0.10f, 0.25f), new Vector2(0.32f, 0.75f));

            CreateText("JoinKicker", card.transform, "OR JOIN A FRIEND'S TABLE", _fontBody, 19, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.38f));
            var joinCard = CreateStudioCard("JoinInputCard", card.transform, new Vector2(0.06f, 0.16f), new Vector2(0.62f, 0.28f), ColCardBot, ColBgDeep, ColBorderBrass, 0.22f);
            _joinCodeInput = CreateInputField("JoinCodeInput", joinCard.transform, "CAR-XXXX");
            CreateTactileButton("JoinCodeBtn", card.transform, "JOIN", "", new Vector2(0.65f, 0.16f), new Vector2(0.94f, 0.28f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 24, 0.09f, 0f, JoinPrivateRoomAction);

            CreateText("PrivFoot", card.transform, "ANDROID · iOS · WEB CROSS-PLAY · EQUAL STRIKER PHYSICS", _fontMono, 15, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.13f));
            _privateRoomModal.SetActive(false);
        }

        private void BuildSettingsModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _settingsModal = CreateStudioCard("SettingsModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.05f, 0.14f, 0.88f), new Color(0.01f, 0.03f, 0.09f, 0.94f), Color.clear, 0f);
            var card = CreateStudioCard("SettingsCard", _settingsModal.transform, new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.84f), ColCardTop, ColCardBot, ColBorderBrass, 0.10f);

            CreateUtilityIconImage("SetTitleGear", card.transform, CarromUtilityIconKind.Gear, ColGold, new Vector2(0.06f, 0.875f), new Vector2(0.15f, 0.955f));
            CreateText("SetTitle", card.transform, "CLUB SETTINGS", _fontDisplay, 38, ColGold, TextAlignmentOptions.Left, new Vector2(0.17f, 0.87f), new Vector2(0.82f, 0.96f));
            var closeBtn = CreateTactileButton("SetCloseBtn", card.transform, "", "", new Vector2(0.84f, 0.875f), new Vector2(0.955f, 0.955f), ColCardBot, ColBgDeep, ColBorderWarm, ColInk, 22, 0.04f, 0f, () => _settingsModal.SetActive(false));
            CreateUtilityIconImage("SetCloseX", closeBtn.transform, CarromUtilityIconKind.CloseX, ColInk, new Vector2(0.24f, 0.22f), new Vector2(0.76f, 0.78f));

            // 1. Sound Effects (SFX) Toggle Row
            BuildSettingsToggleRow(card.transform, "RowSfx", "SOUND EFFECTS", "Striker clacks, pockets & voices", 0.69f, 0.82f, CarromUtilityIconKind.SoundOn, out _setSfxIcon, out _setSfxState, () =>
            {
                _save.soundMuted = !_save.soundMuted;
                _sound?.SetAudioSettings(_save.soundMuted, _save.musicMuted, _save.vibrationMuted);
                CarromSaveStore.Save(_save);
                if (!_save.soundMuted) _sound?.PlayTap();
                RefreshSettingsModalUi();
            });

            // 2. Club Music (BGM) Toggle Row
            BuildSettingsToggleRow(card.transform, "RowMusic", "CLUB MUSIC", "Warm lounge background ambience", 0.53f, 0.66f, CarromUtilityIconKind.MusicOn, out _setMusicIcon, out _setMusicState, () =>
            {
                _save.musicMuted = !_save.musicMuted;
                _sound?.SetAudioSettings(_save.soundMuted, _save.musicMuted, _save.vibrationMuted);
                CarromSaveStore.Save(_save);
                _sound?.PlayTap();
                RefreshSettingsModalUi();
            });

            // 3. Vibration / Haptics Toggle Row
            BuildSettingsToggleRow(card.transform, "RowVib", "VIBRATION", "Tactile pulse on strikes & fouls", 0.37f, 0.50f, CarromUtilityIconKind.VibrateOn, out _setVibIcon, out _setVibState, () =>
            {
                _save.vibrationMuted = !_save.vibrationMuted;
                _sound?.SetAudioSettings(_save.soundMuted, _save.musicMuted, _save.vibrationMuted);
                CarromSaveStore.Save(_save);
                _sound?.PlayTap();
                if (!_save.vibrationMuted) _sound?.TriggerHaptic(1);
                RefreshSettingsModalUi();
            });

            // Account & Legal Links Row
            CreateTactileButton("SetAccountBtn", card.transform, "GOOGLE & SOCIAL ACCOUNT", "", new Vector2(0.06f, 0.23f), new Vector2(0.94f, 0.33f), ColBaizeTop, ColBaizeBot, ColCobaltLip, Color.white, 22, 0.08f, 0f, () =>
            {
                _settingsModal.SetActive(false);
                OpenSocialConnectModal();
            });

            CreateTactileButton("SetPrivacyBtn", card.transform, "PRIVACY POLICY", "", new Vector2(0.06f, 0.135f), new Vector2(0.485f, 0.205f), ColCardBot, ColBgDeep, ColBorderWarm, ColInkSub, 17, 0.04f, 0f, () => Application.OpenURL("https://carrom.emperorsmartsolutions.com/privacy"));
            CreateTactileButton("SetDeleteBtn", card.transform, "DATA & ACCOUNT", "", new Vector2(0.515f, 0.135f), new Vector2(0.94f, 0.205f), ColCardBot, ColBgDeep, ColBorderWarm, ColInkSub, 17, 0.04f, 0f, () => Application.OpenURL("https://carrom.emperorsmartsolutions.com/account-deletion"));

            // Contextual In-Match Leave Button (shown only when opened during active match!)
            var leaveBtn = CreateTactileButton("SetLeaveMatchBtn", card.transform, "   LEAVE MATCH", "", new Vector2(0.06f, 0.038f), new Vector2(0.94f, 0.118f), ColCrimson, new Color(0.52f, 0.06f, 0.16f, 1f), ColBorderBrass, Color.white, 23, 0.08f, 0f, () =>
            {
                _settingsModal.SetActive(false);
                OpenLeaveConfirmModal();
            });
            CreateUtilityIconImage("SetLeaveIco", leaveBtn.transform, CarromUtilityIconKind.ExitDoor, Color.white, new Vector2(0.24f, 0.24f), new Vector2(0.32f, 0.76f));
            _setLeaveMatchBtnGo = leaveBtn.gameObject;
            _setLeaveMatchBtnGo.SetActive(false);

            _settingsModal.SetActive(false);
        }

        private void BuildSettingsToggleRow(Transform parent, string name, string title, string sub, float yMin, float yMax, CarromUtilityIconKind iconKind, out Image iconOut, out TMP_Text stateOut, Action onClick)
        {
            var row = CreateStudioCard(name, parent, new Vector2(0.06f, yMin), new Vector2(0.94f, yMax), ColCardBot, ColBgDeep, ColBorderWarm, 0.18f);
            var btn = row.AddComponent<Button>();
            btn.targetGraphic = row.GetComponent<Image>();
            row.AddComponent<TactileBevelButton>();
            btn.onClick.AddListener(() => onClick());

            iconOut = CreateUtilityIconImage("Ico", row.transform, iconKind, ColGold, new Vector2(0.04f, 0.20f), new Vector2(0.16f, 0.80f));
            CreateText("Lbl", row.transform, title, _fontDisplay, 24, ColInk, TextAlignmentOptions.Left, new Vector2(0.19f, 0.46f), new Vector2(0.72f, 0.90f));
            CreateText("Sub", row.transform, sub, _fontBody, 16, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.19f, 0.10f), new Vector2(0.72f, 0.48f));
            var pill = CreateStudioCard("StatePill", row.transform, new Vector2(0.74f, 0.22f), new Vector2(0.95f, 0.78f), ColCardTop, ColCardBot, ColBorderBrass, 0.42f);
            stateOut = CreateText("StateTxt", pill.transform, "ON", _fontDisplay, 22, ColEmeraldBright, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
        }

        private void OpenSettingsModal(bool inMatch)
        {
            _sound?.PlayTap();
            if (_setLeaveMatchBtnGo != null) _setLeaveMatchBtnGo.SetActive(inMatch);
            RefreshSettingsModalUi();
            if (_settingsModal != null) _settingsModal.SetActive(true);
        }

        private void RefreshSettingsModalUi()
        {
            if (_setSfxIcon != null)
            {
                _setSfxIcon.sprite = CarromUtilityIcons.Get(_save.soundMuted ? CarromUtilityIconKind.SoundOff : CarromUtilityIconKind.SoundOn);
                _setSfxIcon.color = _save.soundMuted ? ColCrimsonSoftText : ColEmeraldBright;
            }
            if (_setSfxState != null) { _setSfxState.text = _save.soundMuted ? "OFF" : "ON"; _setSfxState.color = _save.soundMuted ? ColCrimsonSoftText : ColEmeraldBright; }

            if (_setMusicIcon != null)
            {
                _setMusicIcon.sprite = CarromUtilityIcons.Get(_save.musicMuted ? CarromUtilityIconKind.MusicOff : CarromUtilityIconKind.MusicOn);
                _setMusicIcon.color = _save.musicMuted ? ColCrimsonSoftText : ColEmeraldBright;
            }
            if (_setMusicState != null) { _setMusicState.text = _save.musicMuted ? "OFF" : "ON"; _setMusicState.color = _save.musicMuted ? ColCrimsonSoftText : ColEmeraldBright; }

            if (_setVibIcon != null)
            {
                _setVibIcon.sprite = CarromUtilityIcons.Get(_save.vibrationMuted ? CarromUtilityIconKind.VibrateOff : CarromUtilityIconKind.VibrateOn);
                _setVibIcon.color = _save.vibrationMuted ? ColCrimsonSoftText : ColEmeraldBright;
            }
            if (_setVibState != null) { _setVibState.text = _save.vibrationMuted ? "OFF" : "ON"; _setVibState.color = _save.vibrationMuted ? ColCrimsonSoftText : ColEmeraldBright; }
        }

        private void BuildLeaveConfirmModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _leaveConfirmModal = CreateStudioCard("LeaveConfirmModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.05f, 0.14f, 0.88f), new Color(0.01f, 0.03f, 0.09f, 0.94f), Color.clear, 0f);
            var card = CreateStudioCard("LeaveCard", _leaveConfirmModal.transform, new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.66f), ColCardTop, ColCardBot, ColCrimson, 0.12f);

            CreateUtilityIconImage("LeaveIco", card.transform, CarromUtilityIconKind.ExitDoor, ColCrimsonSoftText, new Vector2(0.42f, 0.72f), new Vector2(0.58f, 0.94f));
            CreateText("LeaveTitle", card.transform, "LEAVE THIS MATCH?", _fontDisplay, 34, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.72f));
            _leaveConfirmBodyText = CreateText("LeaveBody", card.transform, "Forfeiting an online match awards the pot to your opponent.", _fontBody, 20, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.56f));

            CreateTactileButton("ResumeMatchBtn", card.transform, "RESUME", "", new Vector2(0.06f, 0.09f), new Vector2(0.48f, 0.28f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 24, 0.09f, 0f, () =>
            {
                _sound?.PlayTap();
                _leaveConfirmModal.SetActive(false);
            });
            CreateTactileButton("ConfirmLeaveBtn", card.transform, "FORFEIT", "", new Vector2(0.52f, 0.09f), new Vector2(0.94f, 0.28f), ColCrimson, new Color(0.52f, 0.06f, 0.16f, 1f), ColBorderBrass, Color.white, 24, 0.09f, 0f, () =>
            {
                _sound?.PlayTap();
                _leaveConfirmModal.SetActive(false);
                if (_isOnlineMatch && _ws != null && _ws.IsConnected) _ws.SendJson("{\"type\":\"FORFEIT\"}");
                _pendingRemoteShots.Clear();
                _localShotInFlight = false;
                ShowScreen("lobby");
            });
            _leaveConfirmModal.SetActive(false);
        }

        private void OpenLeaveConfirmModal()
        {
            _sound?.PlayTap();
            if (!_isOnlineMatch)
            {
                // Offline practice / Trick shots exit cleanly without penalty
                ShowScreen("lobby");
                return;
            }
            if (_leaveConfirmBodyText != null)
            {
                int entry = CityClubs[_selectedClubIndex].EntryCoins;
                _leaveConfirmBodyText.text = $"Leaving now forfeits your {entry:N0}-coin stake & ELO rating.";
            }
            if (_leaveConfirmModal != null) _leaveConfirmModal.SetActive(true);
        }

        // ==================== SCREEN 03: LIVE 3D TABLETOP HUD (REV 2 — 1-ROW CLEAN HUD + BRUSHED METALLIC RAIL!) ====================

        private void BuildGameplayHudScreen()
        {
            var root = _playScreen.transform;

            // ONE ULTRA-CLEAN TOP HUD ROW + RADIAL AVATAR RING TIMERS + 3D PRIZE POT + SETTINGS GEAR & SAFE EXIT ICONS!
            var p1Card = CreateStudioCard("HudP1", root, new Vector2(0.030f, 0.908f), new Vector2(0.415f, 0.978f), ColCardTop, ColCardBot, ColGold, 0.28f);
            p1Card.GetComponent<Image>().raycastTarget = false;
            var p1RingGo = new GameObject("HudP1TimerRing", typeof(RectTransform), typeof(Image));
            p1RingGo.transform.SetParent(p1Card.transform, false);
            var p1RingRt = p1RingGo.GetComponent<RectTransform>();
            p1RingRt.anchorMin = new Vector2(0f, 0.5f); p1RingRt.anchorMax = new Vector2(0f, 0.5f);
            p1RingRt.sizeDelta = new Vector2(92f, 92f); p1RingRt.anchoredPosition = new Vector2(50f, 0f);
            _hudP1TimerRing = p1RingGo.GetComponent<Image>();
            _hudP1TimerRing.sprite = _circleSprite;
            _hudP1TimerRing.type = Image.Type.Filled;
            _hudP1TimerRing.fillMethod = Image.FillMethod.Radial360;
            _hudP1TimerRing.fillOrigin = (int)Image.Origin360.Top;
            _hudP1TimerRing.fillClockwise = false;
            _hudP1TimerRing.color = ColEmeraldBright;
            _hudP1TimerRing.raycastTarget = false;

            var p1Av = CreateStudioCard("HudP1Avatar", p1Card.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), ColBaizeTop, ColBaizeBot, ColEmeraldTop, 0.50f);
            var p1AvRt = p1Av.GetComponent<RectTransform>();
            p1AvRt.sizeDelta = new Vector2(76f, 76f);
            p1AvRt.anchoredPosition = new Vector2(50f, 0f);
            _hudP1AvatarImg = p1Av.GetComponent<Image>();
            _hudP1AvatarInit = CreateText("P1Init", p1Av.transform, "P1", _fontDisplay, 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            _hudP1Name = CreateText("P1Name", p1Card.transform, "You 0/9", _fontDisplay, 23, ColInk, TextAlignmentOptions.Left, new Vector2(0.28f, 0.48f), new Vector2(0.96f, 0.92f));
            BuildCoinPipRow(p1Card.transform, _hudP1Pips, 0.28f, 0.96f);

            // Compact Center Utility Stack: Top = Settings Gear + Safe Exit Door icons, Bottom = 3D Stake Pot / Clock
            var hudGearBtn = CreateTactileButton("HudSettingsBtn", root, "", "", new Vector2(0.428f, 0.946f), new Vector2(0.496f, 0.978f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 16, 0.04f, 0f, () => OpenSettingsModal(inMatch: true));
            CreateUtilityIconImage("HudGearIco", hudGearBtn.transform, CarromUtilityIconKind.Gear, ColGold, new Vector2(0.20f, 0.16f), new Vector2(0.80f, 0.84f));

            var hudExitBtn = CreateTactileButton("ExitMatchBtn", root, "", "", new Vector2(0.504f, 0.946f), new Vector2(0.572f, 0.978f), ColCardTop, ColCardBot, ColBorderWarm, ColInk, 16, 0.04f, 0f, OpenLeaveConfirmModal);
            CreateUtilityIconImage("HudExitIco", hudExitBtn.transform, CarromUtilityIconKind.ExitDoor, ColCrimsonSoftText, new Vector2(0.20f, 0.16f), new Vector2(0.80f, 0.84f));

            var potPill = CreateStudioCard("HudPotPill", root, new Vector2(0.428f, 0.908f), new Vector2(0.572f, 0.942f), ColCardBot, ColBgDeep, ColBorderBrass, 0.42f);
            CreateArtImage("HudPotCoin3D", potPill.transform, "Icons3D/icon_coin_gold", new Vector2(0.06f, 0.12f), new Vector2(0.32f, 0.88f));
            _hudPotBadgeText = CreateText("HudPotTxt", potPill.transform, "200", _fontMono, 18, ColGold, TextAlignmentOptions.Center, new Vector2(0.32f, 0f), new Vector2(0.96f, 1f));
            _hudClockText = null;
            _hudTurnLabel = null;
            _hudQueenPillText = null;

            var flipBtn = CreateTactileButton("PassPlayFlipBtn", root, "", "", new Vector2(0.428f, 0.908f), new Vector2(0.572f, 0.942f), ColCardWarmTop, ColCardWarmBot, ColGold, ColGold, 15, 0.04f, 0f, TogglePassPlayCameraMode);
            CreateUtilityIconImage("RotateIco", flipBtn.transform, CarromUtilityIconKind.Rotate180, ColGold, new Vector2(0.10f, 0.16f), new Vector2(0.34f, 0.84f));
            _passPlayModeToggleLabel = CreateText("FlipLbl", flipBtn.transform, "FLIP", _fontDisplay, 15, ColGold, TextAlignmentOptions.Center, new Vector2(0.34f, 0f), new Vector2(0.95f, 1f));
            _passPlayModeToggleGo = flipBtn.gameObject;
            _passPlayModeToggleGo.SetActive(false);

            var p2Card = CreateStudioCard("HudP2", root, new Vector2(0.585f, 0.908f), new Vector2(0.970f, 0.978f), ColCardTop, ColCardBot, ColBorderWarm, 0.28f);
            p2Card.GetComponent<Image>().raycastTarget = false;
            var p2RingGo = new GameObject("HudP2TimerRing", typeof(RectTransform), typeof(Image));
            p2RingGo.transform.SetParent(p2Card.transform, false);
            var p2RingRt = p2RingGo.GetComponent<RectTransform>();
            p2RingRt.anchorMin = new Vector2(1f, 0.5f); p2RingRt.anchorMax = new Vector2(1f, 0.5f);
            p2RingRt.sizeDelta = new Vector2(92f, 92f); p2RingRt.anchoredPosition = new Vector2(-50f, 0f);
            _hudP2TimerRing = p2RingGo.GetComponent<Image>();
            _hudP2TimerRing.sprite = _circleSprite;
            _hudP2TimerRing.type = Image.Type.Filled;
            _hudP2TimerRing.fillMethod = Image.FillMethod.Radial360;
            _hudP2TimerRing.fillOrigin = (int)Image.Origin360.Top;
            _hudP2TimerRing.fillClockwise = false;
            _hudP2TimerRing.color = ColGold;
            _hudP2TimerRing.fillAmount = 0f;
            _hudP2TimerRing.raycastTarget = false;

            var p2Av = CreateStudioCard("HudP2Avatar", p2Card.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), ColCrimson, new Color(0.53f, 0.07f, 0.21f, 1f), ColBorderWarm, 0.50f);
            var p2AvRt = p2Av.GetComponent<RectTransform>();
            p2AvRt.sizeDelta = new Vector2(76f, 76f);
            p2AvRt.anchoredPosition = new Vector2(-50f, 0f);
            _hudP2AvatarImg = p2Av.GetComponent<Image>();
            _hudP2AvatarInit = CreateText("P2Init", p2Av.transform, "P2", _fontDisplay, 24, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            _hudP2Name = CreateText("P2Name", p2Card.transform, "Rival 0/9", _fontDisplay, 23, ColInk, TextAlignmentOptions.Right, new Vector2(0.04f, 0.48f), new Vector2(0.72f, 0.92f));
            BuildCoinPipRow(p2Card.transform, _hudP2Pips, 0.04f, 0.72f);

            // Mirrored Brushed-Steel TOP (North) Slider Rail for Face-to-Face Pass & Play Player 2!
            _topBaselineRailCard = new GameObject("TopBaselineRailCard", typeof(RectTransform));
            _topBaselineRailCard.transform.SetParent(root, false);
            var topRt = _topBaselineRailCard.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0.055f, 0.804f);
            topRt.anchorMax = new Vector2(0.945f, 0.886f);
            topRt.offsetMin = Vector2.zero; topRt.offsetMax = Vector2.zero;
            topRt.localRotation = Quaternion.Euler(0f, 0f, 180f);
            _hudTopRailClearanceText = null;
            _topBaselineSlider = CreateBaselineSlider(_topBaselineRailCard.transform, out _hudTopRailGlowImg, out _topSliderStrikerKnob);
            _topBaselineSlider.onValueChanged.AddListener(v => _tabletop3D.SetStrikerSlideNormalized(v));
            _topBaselineRailCard.SetActive(false);

            // CENTER 0.140 .. 0.896 IS 100% OPEN TRANSPARENT WINDOW EXPOSING 95%-WIDTH 3D PROCEDURAL CARROM BOARD!

            // Brushed-Steel Metallic Bottom (South) Carrom Pool Slider Rail (Zero dev text, zero neon halo!)
            _bottomBaselineRailCard = new GameObject("BaselineRailCard", typeof(RectTransform));
            _bottomBaselineRailCard.transform.SetParent(root, false);
            var botRt = _bottomBaselineRailCard.GetComponent<RectTransform>();
            botRt.anchorMin = new Vector2(0.055f, 0.036f);
            botRt.anchorMax = new Vector2(0.945f, 0.118f);
            botRt.offsetMin = Vector2.zero; botRt.offsetMax = Vector2.zero;
            _hudRailClearanceText = null;
            _baselineSlider = CreateBaselineSlider(_bottomBaselineRailCard.transform, out _hudRailGlowImg, out _sliderStrikerKnob);
            _baselineSlider.onValueChanged.AddListener(v => _tabletop3D.SetStrikerSlideNormalized(v));

            // Pure Carrom Pool Clean Tabletop: POWDER / POWER / SIGHT booster buttons removed!
            _tacPowderBtn = null;
            _tacPowerShotBtn = null;
            _tacProSightBtn = null;
            _tacPowderLabel = null;
            _tacPowerShotLabel = null;
            _tacProSightLabel = null;

            _hudToastText = CreateText("HudToast", root, "", _fontDisplay, 22, ColGold, TextAlignmentOptions.Left, new Vector2(0.055f, 0.130f), new Vector2(0.730f, 0.184f));

            // Dramatic Auto-Triggered "RANI TO PAPPA NI!" Red Queen Celebration Pill
            _queenCelebrationBanner = CreateStudioCard("QueenRaniBanner", root, new Vector2(0.10f, 0.822f), new Vector2(0.90f, 0.892f), ColSaffronTop, ColSaffronBot, ColGold, 0.44f);
            _queenCelebrationBanner.GetComponent<Image>().raycastTarget = false;
            CreateText("RaniTitle", _queenCelebrationBanner.transform, "RANI TO PAPPA NI!  ·  COVER QUEEN +3", _fontDisplay, 24, ColDarkText, TextAlignmentOptions.Center, new Vector2(0.04f, 0.34f), new Vector2(0.96f, 0.94f));
            _queenCelebrationSubText = CreateText("RaniSub", _queenCelebrationBanner.transform, "RED QUEEN POCKETED!", _fontBody, 15, ColDarkText, TextAlignmentOptions.Center, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.40f));
            _queenCelebrationBanner.SetActive(false);

            // Calm Low-Contrast Translucent Royal Navy Glass Social Soundboard & Chat HUD
            var socialGo = new GameObject("CarromSocialHudOverlay", typeof(RectTransform), typeof(EssGameSocialHud));
            socialGo.transform.SetParent(root, false);
            var srt = socialGo.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
            _socialHud = socialGo.GetComponent<EssGameSocialHud>();
            _socialHud.Initialize(
                socialGo.transform,
                "carrom_clash_021",
                new EssSocialHudTheme
                {
                    PanelBg = new Color(0.038f, 0.078f, 0.175f, 0.86f),
                    HeaderBg = new Color(0.062f, 0.118f, 0.255f, 0.84f),
                    Accent = new Color(0.92f, 0.78f, 0.44f, 0.90f),
                    AccentSecondary = new Color(0.18f, 0.68f, 0.48f, 0.88f),
                    TextPrimary = new Color(0.94f, 0.95f, 0.98f, 0.94f),
                    TextMuted = new Color(0.68f, 0.74f, 0.86f, 0.84f),
                    ButtonBg = new Color(0.095f, 0.165f, 0.320f, 0.78f),
                    Danger = new Color(0.76f, 0.22f, 0.30f, 0.85f),
                    GiftIconResourcePath = "Art/Icons3D/icon_gift_chai",
                    ToggleIconResourcePath = "Art/Icons3D/icon_social_chat_brass"
                },
                _fontDisplay,
                _fontBody,
                _fontMono,
                new Vector2(0.775f, 0.130f),
                new Vector2(0.955f, 0.184f));
            _socialHud.OnSendChatRequested += (txt, isQuick) =>
            {
                _sound?.PlayTap();
                if (_hudToastText != null) _hudToastText.text = $"YOU: {txt.ToUpperInvariant()}";
                string esc = txt.Replace("\\", "\\\\").Replace("\"", "\\\"");
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                    _ws.SendJson($"{{\"type\":\"CHAT_SEND\",\"text\":\"{esc}\",\"isQuick\":{(isQuick ? "true" : "false")}}}");
            };
            _socialHud.OnSendAudioMemeRequested += clipId =>
            {
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                    _ws.SendJson($"{{\"type\":\"AUDIO_MEME\",\"clipId\":\"{clipId}\"}}");
            };
            _socialHud.OnPlayLocalAudioClip += clipId =>
            {
                _sound?.PlayVoiceMeme(clipId);
                if (clipId == "meme_rani_to_pappa_ni")
                {
                    if (_queenBannerCo != null) StopCoroutine(_queenBannerCo);
                    _queenBannerCo = StartCoroutine(ShowQueenCelebrationBannerRoutine("RANI TO PAPPA NI!", "CLUB VOICE MEME BROADCAST!"));
                }
            };
            _socialHud.OnSendGiftRequested += giftId =>
            {
                _sound?.PlayChestSparkle();
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                    _ws.SendJson($"{{\"type\":\"GIFT_THROW\",\"giftId\":\"{giftId}\"}}");
            };
            _socialHud.OnReportSubmitted += payload =>
            {
                _coreClient?.SubmitSocialReport("carrom_clash_021", _save.accessToken, payload);
            };
        }

        private void BuildCoinPipRow(Transform parent, Image[] dest, float xStart, float xEnd)
        {
            float span = xEnd - xStart;
            float step = span / 9f;
            for (int i = 0; i < 9; i++)
            {
                var go = new GameObject($"Pip_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(xStart + i * step + 0.005f, 0.14f);
                rt.anchorMax = new Vector2(xStart + (i + 1) * step - 0.008f, 0.40f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                var img = go.GetComponent<Image>();
                img.sprite = _circleSprite;
                img.preserveAspect = true;
                img.color = new Color(1f, 1f, 1f, 0.14f);
                img.raycastTarget = false;
                dest[i] = img;
            }
        }

        // ==================== SCREEN 04: BOARD CLEARED & REMATCH ====================

        private void BuildVictoryScreen()
        {
            var root = _victoryScreen.transform;

            CreateArtImage("VictoryTrophy3D", root, "Icons3D/icon_trophy_arena", new Vector2(0.30f, 0.785f), new Vector2(0.70f, 0.965f));
            _vicTitleText = CreateText("VicTitle", root, "BOARD CLEARED", _fontDisplay, 56, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.705f), new Vector2(0.94f, 0.785f));
            _vicSubtitleText = CreateText("VicSub", root, "JAIPUR HAVELI · CLASSIC QUEEN 1v1", _fontBody, 22, ColGold, TextAlignmentOptions.Center, new Vector2(0.06f, 0.662f), new Vector2(0.94f, 0.702f));

            var statsCard = CreateStudioCard("VicStatsCard", root, new Vector2(0.05f, 0.435f), new Vector2(0.95f, 0.648f), ColCardTop, ColCardBot, ColBorderBrass, 0.14f);
            _vicScoreText = CreateText("VicScore", statsCard.transform, "24  —  11", _fontMono, 54, ColInk, TextAlignmentOptions.Center, new Vector2(0.05f, 0.64f), new Vector2(0.95f, 0.92f));
            CreateArtImage("VicQueenIcon", statsCard.transform, "Icons3D/icon_crown_queen", new Vector2(0.10f, 0.45f), new Vector2(0.19f, 0.61f));
            _vicQueenBadgeText = CreateText("VicQueen", statsCard.transform, "RED QUEEN COVERED (+3 BONUS)", _fontBody, 21, ColCrimsonSoftText, TextAlignmentOptions.Center, new Vector2(0.18f, 0.46f), new Vector2(0.92f, 0.60f));

            var eloTile = CreateStudioCard("EloTile", statsCard.transform, new Vector2(0.05f, 0.08f), new Vector2(0.47f, 0.42f), ColCardBot, ColBgDeep, ColBorderWarm, 0.18f);
            CreateText("EloK", eloTile.transform, "CLUB RATING", _fontBody, 20, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.92f));
            _vicEloText = CreateText("EloV", eloTile.transform, "+24", _fontMono, 36, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0f, 0.08f), new Vector2(1f, 0.56f));

            var coinTile = CreateStudioCard("CoinTile", statsCard.transform, new Vector2(0.53f, 0.08f), new Vector2(0.95f, 0.42f), ColCardBot, ColBgDeep, ColBorderWarm, 0.18f);
            CreateArtImage("VicCoin3D", coinTile.transform, "Icons3D/icon_coin_gold", new Vector2(0.10f, 0.12f), new Vector2(0.32f, 0.54f));
            CreateText("CoinK", coinTile.transform, "CLUB POT", _fontBody, 20, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.92f));
            _vicCoinsText = CreateText("CoinV", coinTile.transform, "+1,000", _fontMono, 34, ColGold, TextAlignmentOptions.Center, new Vector2(0.28f, 0.08f), new Vector2(0.96f, 0.56f));

            var rematchBtn = CreateTactileButton("RematchBtn", root, "RE-RACK & REMATCH", "FRESH BOARD · ALTERNATE BREAK", new Vector2(0.05f, 0.288f), new Vector2(0.95f, 0.405f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 36, 0.11f, 0.65f, () =>
            {
                _sound?.PlayTap();
                if (_opponentLeftVictory)
                {
                    StartSelectedCityClubMatch();
                    return;
                }
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                {
                    _ws.SendJson("{\"type\":\"REMATCH\"}");
                    _vicSubtitleText.text = "REMATCH INVITE SENT (15s) · WAITING FOR CHALLENGER...";
                }
                else if (_matchState != null && _matchState.Mode == CarromMode.TrickShot) StartTrickShotLevel(_matchState.TrickShotId);
                else if (_isPassAndPlay) StartOfflinePassAndPlay(_selectedPlayerCount);
                else if (_isVsBotOffline) StartOfflineVsBot();
                else StartSelectedCityClubMatch();
            });
            _vicRematchBtnTitle = rematchBtn.transform.Find("Title")?.GetComponent<TMP_Text>();

            var dblBtn = CreateTactileButton("DoubleCoinsBtn", root, "    2X CLUB COINS", "    WATCH SHORT VIDEO FOR DOUBLE REWARD", new Vector2(0.05f, 0.195f), new Vector2(0.95f, 0.278f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 27, 0.10f, 0f, () =>
            {
                if (_doubleCoinsClaimed || _lastMatchCoinsWon <= 0) return;
                _sound?.PlayTap();
                Action grantDouble = () =>
                {
                    if (_doubleCoinsClaimed) return;
                    _doubleCoinsClaimed = true;
                    _sound?.PlayChestSparkle();
                    int prev = _save.coins;
                    _save.coins += _lastMatchCoinsWon;
                    CarromSaveStore.Save(_save);
                    _vicCoinsText.text = $"+{_lastMatchCoinsWon * 2:N0} (2X)";
                    RefreshAllHudLabels();
                    _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.35f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prev, _save.coins, 14);
                };
                if (_adMob != null)
                {
                    if (_vicSubtitleText != null) _vicSubtitleText.text = "LOADING 2X REWARDED VIDEO...";
                    _adMob.ShowRewardedAd(earned =>
                    {
                        if (earned) grantDouble();
                        else if (_vicSubtitleText != null) _vicSubtitleText.text = "VIDEO NOT COMPLETED · TRY AGAIN";
                    });
                }
                else grantDouble();
            });
            CreateUtilityIconImage("DblVidIco", dblBtn.transform, CarromUtilityIconKind.RewardVideo, ColDarkText, new Vector2(0.05f, 0.22f), new Vector2(0.14f, 0.78f));

            var vicSoc = CreateTactileButton("VicSocialLinkBtn", root, "LINK GOOGLE · FB · SNAP (+500)", "SAVE WIN STREAK & CHALLENGE FRIENDS", new Vector2(0.05f, 0.118f), new Vector2(0.95f, 0.184f), ColBaizeTop, ColBaizeBot, ColEmeraldBright, Color.white, 21, 0.06f, 0f, OpenSocialConnectModal);
            _vicSocialCtaGo = vicSoc.gameObject;

            var shareCardBtn = CreateTactileButton("ShareCardBtn", root, "   SHARE CARD", "", new Vector2(0.05f, 0.032f), new Vector2(0.48f, 0.108f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 23, 0.07f, 0f, () =>
            {
                _sound?.PlayTap();
                _share?.ExportAndShare(_save.displayName, _selectedMode.ToString(), _matchState?.Team0Score ?? 0, _matchState?.Team1Score ?? 0, _lastMatchEloDelta, _lastMatchQueenCovered);
                _vicSubtitleText.text = "MATCH CARD EXPORTED!";
            });
            CreateUtilityIconImage("VicShareIco", shareCardBtn.transform, CarromUtilityIconKind.Share, ColGold, new Vector2(0.07f, 0.24f), new Vector2(0.19f, 0.76f));

            var homeBtn = CreateTactileButton("VicHomeBtn", root, "   CLUB LOUNGE", "", new Vector2(0.52f, 0.032f), new Vector2(0.95f, 0.108f), ColCardTop, ColCardBot, ColBorderBrass, ColGold, 25, 0.07f, 0f, () =>
            {
                _sound?.PlayTap();
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                {
                    _ws.SendJson("{\"type\":\"LEAVE_ROOM\"}");
                }
                ShowScreen("lobby");
            });
            CreateUtilityIconImage("VicHomeIco", homeBtn.transform, CarromUtilityIconKind.ClubHome, ColGold, new Vector2(0.07f, 0.24f), new Vector2(0.19f, 0.76f));

            // 15-Second Rematch Invitation Popup Modal (Shown to Player 2 when Player 1 requests Rematch!)
            _rematchInviteModal = CreateStudioCard("RematchInviteModal", root, Vector2.zero, Vector2.one, new Color(0.02f, 0.02f, 0.05f, 0.80f), new Color(0.02f, 0.02f, 0.05f, 0.86f), Color.clear, 0f);
            var invCard = CreateStudioCard("RematchInviteCard", _rematchInviteModal.transform, new Vector2(0.07f, 0.34f), new Vector2(0.93f, 0.66f), ColCardTop, ColCardBot, ColGold, 0.12f);
            CreateText("InvBadge", invCard.transform, "REMATCH INVITATION · 15s", _fontMono, 20, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.92f));
            _rematchInviteTitle = CreateText("InvTitle", invCard.transform, "RIVAL WANTS A REMATCH!", _fontDisplay, 34, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.54f), new Vector2(0.95f, 0.78f));
            CreateText("InvSub", invCard.transform, "FRESH BOARD · ALTERNATE BREAK", _fontBody, 20, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.05f, 0.38f), new Vector2(0.95f, 0.54f));
            CreateTactileButton("InvDeclineBtn", invCard.transform, "DECLINE", "", new Vector2(0.06f, 0.10f), new Vector2(0.47f, 0.32f), ColCrimson, ColCardBot, ColBorderBrass, Color.white, 26, 0.08f, 0f, () =>
            {
                _sound?.PlayTap();
                _rematchInviteModal.SetActive(false);
                if (_ws != null && _ws.IsConnected) _ws.SendJson("{\"type\":\"REMATCH_DECLINE\"}");
            });
            CreateTactileButton("InvAcceptBtn", invCard.transform, "ACCEPT", "", new Vector2(0.53f, 0.10f), new Vector2(0.94f, 0.32f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 26, 0.08f, 0f, () =>
            {
                _sound?.PlayTap();
                _rematchInviteModal.SetActive(false);
                if (_ws != null && _ws.IsConnected) _ws.SendJson("{\"type\":\"REMATCH\"}");
            });
            _rematchInviteModal.SetActive(false);
        }

        // ==================== SCREEN 05: OFFLINE TRICK SHOTS ====================

        private void BuildTricksScreen()
        {
            var root = _tricksScreen.transform;
            CreateArtImage("TricksCoachFigurine", root, "Characters/char_04_zara_blitz", new Vector2(0.04f, 0.878f), new Vector2(0.18f, 0.972f));
            CreateText("TricksTitle", root, "TRICK SHOTS", _fontDisplay, 44, ColInk, TextAlignmentOptions.Left, new Vector2(0.20f, 0.915f), new Vector2(0.68f, 0.970f));
            _tricksStarsHeader = CreateText("TricksStars", root, "0 / 60 STARS", _fontMono, 24, ColGold, TextAlignmentOptions.Right, new Vector2(0.66f, 0.918f), new Vector2(0.95f, 0.966f));
            CreateText("TricksSub", root, "20 OFFLINE CARROM BOARDS · ZERO ENERGY WALLS", _fontBody, 19, ColEmeraldBright, TextAlignmentOptions.Left, new Vector2(0.20f, 0.878f), new Vector2(0.95f, 0.914f));

            _tricksListRoot = CreateVerticalScroll("TricksScroll", root, new Vector2(0.04f, 0.100f), new Vector2(0.96f, 0.865f));
        }

        private void RebuildTricksList()
        {
            if (_tricksListRoot == null) return;
            for (int i = _tricksListRoot.childCount - 1; i >= 0; i--) Destroy(_tricksListRoot.GetChild(i).gameObject);

            for (int i = 0; i < CarromTrickShotCatalog.All.Length; i++)
            {
                TrickShotDefinition def = CarromTrickShotCatalog.All[i];
                int earnedStars = 0;
                for (int s = 0; s < _save.sagaProgress.Count; s++)
                {
                    if (_save.sagaProgress[s].levelId == def.Id) { earnedStars = _save.sagaProgress[s].stars; break; }
                }

                var row = new GameObject($"BoardRow_{def.Id}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                row.transform.SetParent(_tricksListRoot, false);
                var surf = row.AddComponent<StudioCardSurface>();
                bool boss = def.Id % 5 == 0;
                surf.Configure(boss ? ColCardWarmTop : ColCardTop, boss ? ColCardWarmBot : ColCardBot, boss ? ColBorderBrass : ColBorderWarm, Color.clear, 0.16f, 0.012f, 0f, 0.14f, 0f);
                row.GetComponent<LayoutElement>().preferredHeight = 134f;

                string iconPath = earnedStars >= 3 ? "Icons3D/icon_crown_queen" : boss ? "Icons3D/icon_chest_emperor" : "Icons3D/icon_emote_nice";
                CreateArtImage("StageBadge", row.transform, iconPath, new Vector2(0.03f, 0.18f), new Vector2(0.13f, 0.82f));
                CreateText("LvNum", row.transform, $"BOARD {def.Id:00}  ·  PAR {def.ParShots}", _fontMono, 19, earnedStars > 0 ? ColEmeraldBright : ColGold, TextAlignmentOptions.Left, new Vector2(0.15f, 0.62f), new Vector2(0.56f, 0.92f));
                CreateText("LvTitle", row.transform, def.Title, _fontDisplay, 27, ColInk, TextAlignmentOptions.Left, new Vector2(0.15f, 0.30f), new Vector2(0.72f, 0.64f));

                // 3 Visual 3D Gold Stars + 3D Coin Reward Badge
                for (int st = 0; st < 3; st++)
                {
                    var stImg = CreateArtImage($"Star3D_{st}", row.transform, "Icons3D/icon_star_gold_3d", new Vector2(0.15f + st * 0.055f, 0.06f), new Vector2(0.20f + st * 0.055f, 0.30f));
                    stImg.color = st < earnedStars ? Color.white : new Color(0.28f, 0.34f, 0.46f, 0.45f);
                }
                CreateArtImage("RwCoin3D", row.transform, "Icons3D/icon_coin_gold", new Vector2(0.35f, 0.07f), new Vector2(0.40f, 0.29f));
                CreateText("LvMeta", row.transform, $"+{def.CoinReward}", _fontMono, 18, ColGold, TextAlignmentOptions.Left, new Vector2(0.41f, 0.06f), new Vector2(0.70f, 0.30f));

                int capturedId = def.Id;
                CreateTactileButton($"PlayBoard_{def.Id}", row.transform, "STRIKE", "", new Vector2(0.74f, 0.18f), new Vector2(0.96f, 0.82f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 23, 0.10f, 0f, () => StartTrickShotLevel(capturedId));
            }
        }

        // ==================== SCREEN 06: STRIKER KIT BAG (ZERO BANNER ADS!) ====================

        private void BuildKitBagScreen()
        {
            var root = _kitBagScreen.transform;
            CreateText("KitBagTitle", root, "KIT BAG", _fontDisplay, 44, ColInk, TextAlignmentOptions.Left, new Vector2(0.05f, 0.912f), new Vector2(0.55f, 0.970f));
            var cPill = CreateStudioCard("KitCoinPill", root, new Vector2(0.68f, 0.916f), new Vector2(0.96f, 0.968f), ColCardTop, ColCardBot, ColBorderBrass, 0.42f);
            CreateArtImage("KitBagCoin3D", cPill.transform, "Icons3D/icon_coin_gold", new Vector2(0.08f, 0.14f), new Vector2(0.36f, 0.86f));
            _kitBagCoinsHeader = CreateText("KitBagCoins", cPill.transform, "500", _fontMono, 26, ColGold, TextAlignmentOptions.Center, new Vector2(0.36f, 0f), new Vector2(0.96f, 1f));
            CreateText("KitBagGuarantee", root, "100% COSMETIC · EQUAL STRIKER PHYSICS", _fontBody, 17, ColEmeraldBright, TextAlignmentOptions.Left, new Vector2(0.05f, 0.880f), new Vector2(0.95f, 0.912f));

            // 5 Category Filter Tabs (ALL · STRIKERS · BOARDS · PUCKS · TRAILS)
            string[] catLabels = { "ALL", "STRIKERS", "BOARDS", "PUCKS", "TRAILS" };
            string[] catIds = { "all", "striker", "board", "puck", "trail" };
            var filterStrip = CreateStudioCard("KitFilterStrip", root, new Vector2(0.04f, 0.822f), new Vector2(0.96f, 0.874f), ColCardBot, ColBgDeep, ColBorderWarm, 0.24f);
            for (int i = 0; i < 5; i++)
            {
                string cat = catIds[i];
                int idx = i;
                var tabGo = CreateStudioCard($"KitTab_{cat}", filterStrip.transform, new Vector2(0.01f + i * 0.196f, 0.10f), new Vector2(0.20f + i * 0.196f, 0.90f),
                    i == 0 ? ColCardTop : new Color(0, 0, 0, 0), i == 0 ? ColCardBot : new Color(0, 0, 0, 0), i == 0 ? ColBorderBrass : Color.clear, 0.24f);
                var btn = tabGo.AddComponent<Button>();
                btn.targetGraphic = tabGo.GetComponent<Image>();
                btn.onClick.AddListener(() => SelectKitCategory(cat, idx));
                CreateText("Lbl", tabGo.transform, catLabels[i], _fontDisplay, 16, i == 0 ? ColGold : ColInkMuted, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                _kitFilterSurfaces[i] = tabGo.GetComponent<StudioCardSurface>();
            }

            _kitBagGridRoot = CreateVerticalScroll("KitBagScroll", root, new Vector2(0.04f, 0.100f), new Vector2(0.96f, 0.812f));
        }

        private void SelectKitCategory(string cat, int idx)
        {
            _sound?.PlayTap();
            _kitCategoryFilter = cat;
            for (int i = 0; i < 5; i++)
            {
                if (_kitFilterSurfaces[i] == null) continue;
                bool active = i == idx;
                _kitFilterSurfaces[i].Configure(
                    active ? ColCardTop : new Color(0, 0, 0, 0),
                    active ? ColCardBot : new Color(0, 0, 0, 0),
                    active ? ColBorderBrass : Color.clear,
                    Color.clear, 0.24f, active ? 0.014f : 0f, 0f, active ? 0.14f : 0f, 0f);
                var lbl = _kitFilterSurfaces[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.color = active ? ColGold : ColInkMuted;
            }
            RebuildKitBagGrid();
        }

        private string ResolveCosmeticArtPath(CosmeticItemDto item)
        {
            if (item.category == "striker") return $"Pieces3D/{item.id}";
            if (item.category == "board") return $"Boards3D/{item.id}";
            if (item.category == "puck") return item.id == "puck_jade_mahogany" ? "Pieces3D/piece_queen_crimson" : "Pieces3D/piece_puck_white";
            return item.id == "trail_kintsugi_ribbon" ? "Icons3D/icon_flame_streak" : "Icons3D/icon_emote_clutch";
        }

        private void RebuildKitBagGrid()
        {
            if (_kitBagGridRoot == null || _catalog == null || _catalog.items == null) return;
            for (int i = _kitBagGridRoot.childCount - 1; i >= 0; i--) Destroy(_kitBagGridRoot.GetChild(i).gameObject);

            for (int i = 0; i < _catalog.items.Length; i++)
            {
                CosmeticItemDto item = _catalog.items[i];
                if (_kitCategoryFilter != "all" && !string.Equals(item.category, _kitCategoryFilter, StringComparison.OrdinalIgnoreCase))
                    continue;
                bool owned = _save.ownedCosmetics.Contains(item.id);
                bool equipped = _save.equippedStrikerId == item.id || _save.equippedBoardId == item.id ||
                                _save.equippedPuckId == item.id || _save.equippedTrailId == item.id;

                var row = new GameObject($"Kit_{item.id}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                row.transform.SetParent(_kitBagGridRoot, false);
                var surf = row.AddComponent<StudioCardSurface>();
                surf.Configure(ColCardTop, ColCardBot, equipped ? ColEmeraldBright : ColBorderWarm, Color.clear, 0.16f, equipped ? 0.020f : 0.012f, 0f, 0.14f, 0f);
                row.GetComponent<LayoutElement>().preferredHeight = 152f;

                var ped = CreateStudioCard("Pedestal", row.transform, new Vector2(0.025f, 0.12f), new Vector2(0.18f, 0.88f), ColBaizeTop, ColBaizeBot, ColBorderBrass, 0.24f);
                CreateArtImage("Preview3D", ped.transform, ResolveCosmeticArtPath(item), new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
                CreateText("Name", row.transform, item.name, _fontDisplay, 28, ColInk, TextAlignmentOptions.Left, new Vector2(0.20f, 0.50f), new Vector2(0.68f, 0.90f));
                CreateText("Sub", row.transform, $"{item.category.ToUpperInvariant()} · LV {item.requiredLevel} · {item.coinCost:N0} COINS", _fontMono, 18, ColGold, TextAlignmentOptions.Left, new Vector2(0.20f, 0.12f), new Vector2(0.68f, 0.48f));

                string cid = item.id;
                string cat = item.category;
                string btnLbl = equipped ? "IN PLAY" : owned ? "USE" : "   24H TRIAL";
                Color topC = equipped ? ColBaizeTop : owned ? ColEmeraldTop : ColSaffronTop;
                Color botC = equipped ? ColBaizeBot : owned ? ColEmeraldBot : ColSaffronBot;
                Color lipC = equipped ? ColEmeraldBright : owned ? ColEmeraldLip : ColSaffronLip;
                Color txtCol = (!equipped && !owned) ? ColDarkText : Color.white;
                var actBtn = CreateTactileButton($"Act_{cid}", row.transform, btnLbl, "", new Vector2(0.69f, 0.20f), new Vector2(0.96f, 0.80f), topC, botC, lipC, txtCol, 20, equipped ? 0f : 0.10f, 0f, () =>
                {
                    _sound?.PlayTap();
                    if (owned)
                    {
                        if (cat == "striker") _save.equippedStrikerId = cid;
                        else if (cat == "board") _save.equippedBoardId = cid;
                        else if (cat == "puck") _save.equippedPuckId = cid;
                        else _save.equippedTrailId = cid;
                        CarromSaveStore.Save(_save);
                        _aws?.EquipCosmetic(cid, ApplyServerPlayerDto, _ => { });
                        RefreshAllHudLabels();
                        RebuildKitBagGrid();
                    }
                    else
                    {
                        Action activateTrial = () =>
                        {
                            if (cat == "striker") _save.equippedStrikerId = cid;
                            else if (cat == "board") _save.equippedBoardId = cid;
                            CarromSaveStore.Save(_save);
                            _aws?.StartCosmeticTrial(cid, ApplyServerPlayerDto, _ => { });
                            _sound?.PlayChestSparkle();
                            RefreshAllHudLabels();
                            RebuildKitBagGrid();
                        };
                        if (_adMob != null)
                        {
                            _adMob.ShowRewardedAd(earned => { if (earned) activateTrial(); });
                        }
                        else activateTrial();
                    }
                });
                if (!equipped && !owned)
                {
                    CreateUtilityIconImage("TrialVidIco", actBtn.transform, CarromUtilityIconKind.RewardVideo, ColDarkText, new Vector2(0.06f, 0.24f), new Vector2(0.22f, 0.76f));
                }
            }
        }

        // ==================== SCREEN 07: CLUB RANKS ====================

        private void BuildRanksScreen()
        {
            var root = _ranksScreen.transform;
            CreateArtImage("RanksTrophy", root, "Icons3D/icon_trophy_arena", new Vector2(0.04f, 0.888f), new Vector2(0.16f, 0.972f));
            CreateText("RanksTitle", root, "CLUB RANKS", _fontDisplay, 44, ColInk, TextAlignmentOptions.Left, new Vector2(0.18f, 0.918f), new Vector2(0.95f, 0.972f));
            CreateText("RanksSub", root, "LIVE GLOBAL & NATIONAL STANDINGS", _fontBody, 17, ColGold, TextAlignmentOptions.Left, new Vector2(0.18f, 0.884f), new Vector2(0.95f, 0.916f));

            // 3 Clickable Scope Tabs (GLOBAL · INDIA · REGIONAL)
            string[] scopes = { "GLOBAL", "INDIA (IN)", "MY CLUB" };
            string[] scopeIds = { "global", "in", "club" };
            var scopeStrip = CreateStudioCard("RanksScopeStrip", root, new Vector2(0.04f, 0.824f), new Vector2(0.96f, 0.876f), ColCardBot, ColBgDeep, ColBorderWarm, 0.24f);
            for (int i = 0; i < 3; i++)
            {
                string sc = scopeIds[i];
                int idx = i;
                var tabGo = CreateStudioCard($"RankScope_{sc}", scopeStrip.transform, new Vector2(0.015f + i * 0.325f, 0.10f), new Vector2(0.335f + i * 0.325f, 0.90f),
                    i == 0 ? ColCardTop : new Color(0, 0, 0, 0), i == 0 ? ColCardBot : new Color(0, 0, 0, 0), i == 0 ? ColBorderBrass : Color.clear, 0.24f);
                var btn = tabGo.AddComponent<Button>();
                btn.targetGraphic = tabGo.GetComponent<Image>();
                btn.onClick.AddListener(() => SelectRanksScope(sc, idx));
                CreateText("Lbl", tabGo.transform, scopes[i], _fontDisplay, 19, i == 0 ? ColGold : ColInkMuted, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                _ranksScopeSurfaces[i] = tabGo.GetComponent<StudioCardSurface>();
            }

            _ranksListRoot = CreateVerticalScroll("RanksScroll", root, new Vector2(0.04f, 0.172f), new Vector2(0.96f, 0.814f));

            // Pinned Sticky "Your Rank & ELO" Bar cleanly above Bottom Tab Bar
            var selfBar = CreateStudioCard("YourRankStickyBar", root, new Vector2(0.04f, 0.098f), new Vector2(0.96f, 0.162f), ColCardWarmTop, ColCardWarmBot, ColGold, 0.20f);
            CreateArtImage("SelfBarCrest", selfBar.transform, "Icons3D/icon_club_crest", new Vector2(0.03f, 0.12f), new Vector2(0.11f, 0.88f));
            _ranksSelfBarText = CreateText("SelfBarTxt", selfBar.transform, "YOUR STANDING  ·  1,200 ELO  ·  LV 1", _fontDisplay, 21, ColGold, TextAlignmentOptions.Left, new Vector2(0.13f, 0.08f), new Vector2(0.96f, 0.92f));
        }

        private void SelectRanksScope(string scope, int idx)
        {
            _sound?.PlayTap();
            _ranksScopeFilter = scope;
            for (int i = 0; i < 3; i++)
            {
                if (_ranksScopeSurfaces[i] == null) continue;
                bool active = i == idx;
                _ranksScopeSurfaces[i].Configure(
                    active ? ColCardTop : new Color(0, 0, 0, 0),
                    active ? ColCardBot : new Color(0, 0, 0, 0),
                    active ? ColBorderBrass : Color.clear,
                    Color.clear, 0.24f, active ? 0.014f : 0f, 0f, active ? 0.14f : 0f, 0f);
                var lbl = _ranksScopeSurfaces[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.color = active ? ColGold : ColInkMuted;
            }
            RefreshRanksList();
        }

        private void RefreshRanksList()
        {
            if (_ranksListRoot == null) return;
            for (int i = _ranksListRoot.childCount - 1; i >= 0; i--) Destroy(_ranksListRoot.GetChild(i).gameObject);
            if (_ranksSelfBarText != null && _save != null)
            {
                _ranksSelfBarText.text = $"YOU: {_save.displayName}  ·  {_save.eloRating:N0} ELO  ·  LV {_save.playerLevel}";
            }

            if (_aws != null)
            {
                _aws.FetchGlobalLeaderboard(25, res =>
                {
                    if (res?.entries == null) return;
                    for (int i = _ranksListRoot.childCount - 1; i >= 0; i--) Destroy(_ranksListRoot.GetChild(i).gameObject);
                    int shown = 0;
                    for (int i = 0; i < res.entries.Length; i++)
                    {
                        var r = res.entries[i];
                        if (_ranksScopeFilter == "in" && !string.Equals(r.countryCode, "IN", StringComparison.OrdinalIgnoreCase)) continue;
                        shown++;
                        AddRankRow(shown, r.displayName, r.countryCode, r.eloRating, r.playerLevel);
                    }
                    if (shown == 0) AddRankRow(1, _save.displayName, _save.countryCode, _save.eloRating, _save.playerLevel);
                }, _ =>
                {
                    AddRankRow(1, _save.displayName, _save.countryCode, _save.eloRating, _save.playerLevel);
                });
            }
        }

        private void AddRankRow(int rank, string name, string cc, int elo, int lv)
        {
            var row = new GameObject($"Lb_{rank}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(_ranksListRoot, false);
            var surf = row.AddComponent<StudioCardSurface>();
            surf.Configure(rank <= 3 ? ColCardWarmTop : ColCardTop, rank <= 3 ? ColCardWarmBot : ColCardBot, rank <= 3 ? ColBorderBrass : ColBorderWarm, Color.clear, 0.18f, 0.012f, 0f, 0.14f, 0f);
            row.GetComponent<LayoutElement>().preferredHeight = 114f;

            string[] chars = { "Characters/char_01_arjun_striker", "Characters/char_02_meera_queen", "Characters/char_03_kenji_master", "Characters/char_04_zara_blitz" };
            if (rank <= 3)
            {
                string medalPath = rank == 1 ? "Icons3D/icon_trophy_arena" : rank == 2 ? "Icons3D/icon_medal_silver_3d" : "Icons3D/icon_medal_bronze_3d";
                CreateArtImage("Medal3D", row.transform, medalPath, new Vector2(0.02f, 0.12f), new Vector2(0.12f, 0.88f));
            }
            else
            {
                CreateText("Rk", row.transform, $"#{rank}", _fontMono, 25, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.02f, 0.1f), new Vector2(0.13f, 0.9f));
            }
            CreateArtImage("Av", row.transform, chars[(rank - 1) % chars.Length], new Vector2(0.13f, 0.12f), new Vector2(0.23f, 0.88f));
            CreateText("Nm", row.transform, $"{name} ({cc})", _fontDisplay, 26, ColInk, TextAlignmentOptions.Left, new Vector2(0.25f, 0.1f), new Vector2(0.68f, 0.9f));
            CreateText("El", row.transform, $"LV {lv} · {elo:N0}", _fontMono, 22, ColEmeraldBright, TextAlignmentOptions.Right, new Vector2(0.68f, 0.1f), new Vector2(0.95f, 0.9f));
        }

        // ==================== DARK ROSEWOOD & BRASS BOTTOM NAV (WITH CRISP UTILITY ICONS!) ====================

        private void BuildBottomTabBar()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _tabBar = CreateStudioCard("BottomTabBar", uiRoot, new Vector2(0f, 0f), new Vector2(1f, 0.086f), ColCardTop, ColBgDeep, ColBorderBrass, 0.02f);
            string[] tabs = { "CLUB", "TRICKS", "KIT BAG", "RANKS" };
            string[] ids = { "lobby", "tricks", "kitbag", "ranks" };
            CarromUtilityIconKind[] icons = { CarromUtilityIconKind.ClubHome, CarromUtilityIconKind.TargetCrosshair, CarromUtilityIconKind.KitBriefcase, CarromUtilityIconKind.RankPodium };
            for (int i = 0; i < 4; i++)
            {
                string target = ids[i];
                var btn = CreateTactileButton($"Tab_{tabs[i]}", _tabBar.transform, "", "",
                    new Vector2(0.02f + i * 0.245f, 0.10f), new Vector2(0.255f + i * 0.245f, 0.90f),
                    ColCardBot, ColBgDeep, ColBorderWarm, i == 0 ? ColGold : ColInkMuted, 18, 0.05f, 0f, () => { _sound?.PlayTap(); ShowScreen(target); });
                _tabIcons[i] = CreateUtilityIconImage($"TabIco_{i}", btn.transform, icons[i], i == 0 ? ColGold : ColInkMuted, new Vector2(0.32f, 0.42f), new Vector2(0.68f, 0.92f));
                _tabLabels[i] = CreateText($"TabLbl_{i}", btn.transform, tabs[i], _fontDisplay, 16, i == 0 ? ColGold : ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.42f));
            }
        }

        private Image CreateUtilityIconImage(string name, Transform parent, CarromUtilityIconKind kind, Color color, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = CarromUtilityIcons.Get(kind);
            img.preserveAspect = true;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        // ==================== COMPACT TACTILE STUDIO PRIMITIVES ====================

        private GameObject CreateScreenRoot(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_safeAreaRoot != null ? _safeAreaRoot : transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private RectTransform CreateRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            return rt;
        }

        private GameObject CreateStudioCard(string name, Transform parent, Vector2 aMin, Vector2 aMax, Color top, Color bottom, Color border, float cornerRadius = 0.14f, float lipHeight = 0f, float sheenSpeed = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var surf = go.AddComponent<StudioCardSurface>();
            surf.Configure(top, bottom, border, border, cornerRadius, border.a > 0.01f ? 0.014f : 0f, lipHeight, 0.14f, sheenSpeed);
            return go;
        }

        private Image CreateArtImage(string name, Transform parent, string artRelPath, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            Sprite sp = LoadArt(artRelPath);
            if (sp != null) { img.sprite = sp; img.color = Color.white; }
            else { img.sprite = _circleSprite; img.color = new Color(0.88f, 0.80f, 0.65f, 0.35f); }
            return img;
        }

        private TMP_Text CreateText(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.font = font;
            tmp.fontSize = size;
            tmp.enableAutoSizing = false;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private Button CreateTactileButton(string name, Transform parent, string title, string subtitle, Vector2 aMin, Vector2 aMax, Color topCol, Color botCol, Color lipOrBorderCol, Color fg, float fontSize, float lipHeight, float sheenSpeed, Action onClick)
        {
            var go = CreateStudioCard(name, parent, aMin, aMax, topCol, botCol, lipOrBorderCol, 0.22f, lipHeight, sheenSpeed);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            go.AddComponent<TactileBevelButton>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            if (string.IsNullOrEmpty(subtitle))
            {
                CreateText("Label", go.transform, title, _fontDisplay, fontSize, fg, TextAlignmentOptions.Center, new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.94f));
            }
            else
            {
                CreateText("Title", go.transform, title, _fontDisplay, fontSize, fg, TextAlignmentOptions.Center, new Vector2(0.04f, 0.44f), new Vector2(0.96f, 0.92f));
                CreateText("Sub", go.transform, subtitle, _fontMono, Mathf.Max(17f, fontSize * 0.48f), new Color(fg.r, fg.g, fg.b, 0.90f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.46f));
            }
            return btn;
        }

        private TMP_InputField CreateInputField(string name, Transform parent, string placeholder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TMP_InputField));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, 0.1f);
            rt.anchorMax = new Vector2(0.95f, 0.9f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var textArea = CreateRect("TextArea", go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var ph = CreateText("Placeholder", textArea, placeholder, _fontMono, 30, ColInkMuted, TextAlignmentOptions.Left, Vector2.zero, Vector2.one);
            var txt = CreateText("Text", textArea, "", _fontMono, 32, ColGold, TextAlignmentOptions.Left, Vector2.zero, Vector2.one);

            var inp = go.GetComponent<TMP_InputField>();
            inp.textViewport = textArea;
            inp.textComponent = txt;
            inp.placeholder = ph;
            inp.characterLimit = 8;
            return inp;
        }

        private Slider CreateBaselineSlider(Transform parent, out Image glowImgOut, out Image knobImgOut)
        {
            var go = new GameObject("BaselineSlider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Brushed-Steel Metallic Carrom Pool Slider Rail (matching v4_ui_09_strikers_and_controls.png!)
            var trackGo = new GameObject("BrushedMetallicTrack", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(go.transform, false);
            var trt = trackGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.14f);
            trt.anchorMax = new Vector2(1f, 0.86f);
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var trackImg = trackGo.GetComponent<Image>();
            trackImg.sprite = ProceduralCarromPieces3D.GetBrushedMetallicRailSprite();
            trackImg.color = Color.white;
            trackImg.raycastTarget = false;
            glowImgOut = null;

            var handleArea = CreateRect("HandleArea", go.transform, new Vector2(0.085f, 0f), new Vector2(0.915f, 1f), Vector2.zero, Vector2.zero);
            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(handleArea, false);
            var hrt = handleGo.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(102f, 102f);
            knobImgOut = handleGo.GetComponent<Image>();
            knobImgOut.preserveAspect = true;
            knobImgOut.sprite = ProceduralCarromPieces3D.GetStrikerSprite(_save != null ? _save.equippedStrikerId : "striker_cobalt_comet");
            knobImgOut.color = Color.white;

            var slider = go.GetComponent<Slider>();
            slider.minValue = -1f;
            slider.maxValue = 1f;
            slider.value = 0f;
            slider.handleRect = hrt;
            slider.targetGraphic = knobImgOut;
            return slider;
        }

        private Transform CreateVerticalScroll(string name, Transform parent, Vector2 aMin, Vector2 aMax)
        {
            var svGo = new GameObject(name, typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
            svGo.transform.SetParent(parent, false);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.anchorMin = aMin;
            svRt.anchorMax = aMax;
            svRt.offsetMin = Vector2.zero;
            svRt.offsetMax = Vector2.zero;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(svGo.transform, false);
            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = svGo.GetComponent<ScrollRect>();
            sr.viewport = svRt;
            sr.content = crt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 30f;

            return contentGo.transform;
        }
    }
}
