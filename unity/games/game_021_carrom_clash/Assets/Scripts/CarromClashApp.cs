using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Emperor.CarromClash.Core;
using Emperor.Core;
using Emperor.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Fires immediately on PointerDown (frame 0) so a second-thumb tap on CANCEL SHOT
    /// aborts the active aim immediately without waiting for tap release.
    /// </summary>
    public class CarromPointerDownTrigger : MonoBehaviour, IPointerDownHandler
    {
        public Action OnDown;
        public void OnPointerDown(PointerEventData eventData) => OnDown?.Invoke();
    }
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
    public class WsRoomCreatedDto { public string roomId; public string roomCode; public string mode; public int playerCount; public string hostUserId; public WsSeatDto[] seats; }

    [Serializable]
    public class WsMatchStartedDto { public string roomId; public string roomCode; public string clubId; public int entryCoins; public int prizeCoins; public string mode; public int playerCount; public string hostUserId; public int firstTurnSeat; public int turnDurationMs; public int turnRemainingMs; public int introCountdownMs; public string matchSeed; public WsSeatDto[] seats; public WsStateDto state; }

    [Serializable]
    public class WsAimPreviewDto { public int seat; public long strikerSlideMicro; public long aimDirXMicro; public long aimDirYMicro; public long powerMicro; }

    [Serializable]
    public class WsSeatDto { public int seat; public int team; public string userId; public string displayName; public int eloRating; public string equippedStrikerId; public string avatarUrl; public bool isBot; public bool open; }

    [Serializable]
    public class WsShotCmdDto
    {
        public long strikerSlideMicro;
        public long aimDirXMicro;
        public long aimDirYMicro;
        public long powerMicro;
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
        public int team2Score;
        public int eliminatedMask;
        public int powderTurnsRemaining;
        public int powderUsedMask;
        public int powerShotUsedMask;
        public int proSightUsedMask;
        public bool isFinished;
        public int winnerTeam;
        public WsPieceStateDto[] pieces;
    }

    [Serializable]
    public class WsShotResultDto { public int seat; public int clientShotSeq; public int turnDurationMs; public int turnRemainingMs; public WsShotCmdDto cmd; public WsStateDto state; }

    [Serializable]
    public class WsRoomStateSyncDto { public string roomId; public string roomCode; public string clubId; public string mode; public int playerCount; public string hostUserId; public string status; public int turnDurationMs; public int turnRemainingMs; public WsSeatDto[] seats; public WsStateDto state; }

    [Serializable]
    public class WsErrorDto { public string code; public string message; public string rejectReason; public int clientShotSeq; public int turnDurationMs; public int turnRemainingMs; public string clubId; public int currentCoins; public int requiredCoins; public int currentLevel; public int requiredLevel; public WsStateDto state; }

    [Serializable]
    public class WsRematchDeclinedDto { public string roomId; public string reason; }

    public enum ClubGateStatus
    {
        Eligible = 0,
        LockedLevel = 1,
        InsufficientCoins = 2,
    }

    [Serializable]
    public class WsTurnTimeoutDto { public string roomId; public int timedOutSeat; public int nextSeat; public int timeoutsCount; public int turnDurationMs; public int turnRemainingMs; public WsStateDto state; }

    [Serializable]
    public class WsReconnectDto { public string roomId; public int seat; public string userId; public string displayName; public int graceSec; }

    [Serializable]
    public class WsMatchFinishedDto
    {
        public string roomId;
        public string matchId;
        public string clubId;
        public int prizeCoins;
        public bool isRanked;
        public int winnerTeam;
        public bool antiFarmSuppressed;
        public int team0Score;
        public int team1Score;
        public int team2Score;
        public int eloDelta;
        public int coinsAwarded;
        public int xpAwarded;
        public CarromPlayerDto player;
    }

    [Serializable]
    public class WsRematchInviteDto { public string roomId; public string fromUserId; public string fromName; public int expiresInSec; }

    [Serializable]
    public class ForceUpdateConfigDto
    {
        public int minSupportedVersionCode;
        public int minSupportedIosBuildNumber;
        public string latestVersionName;
        public string playStoreUrl;
        public string appStoreUrl;
        public bool forceUpdate;
        public bool maintenanceMode;
        public string maintenanceMessage;
        public string lobbyAnnouncementBanner;
        public float eventCoinMultiplier;
        public string message;
    }

    [Serializable]
    public class WsMaintenanceModeDto
    {
        public bool enabled;
        public string message;
    }

    [Serializable]
    public class ItunesLookupResultDto
    {
        public string version;
        public string trackViewUrl;
    }

    [Serializable]
    public class ItunesLookupResponseDto
    {
        public int resultCount;
        public ItunesLookupResultDto[] results;
    }

    [Serializable]
    public class WsEmoteDto { public int seat; public string emote; }

    [Serializable]
    public class WsSocialChatInboundDto { public int seat; public string senderId; public string senderName; public string text; public string body; public string kind; public bool isQuick; }

    [Serializable]
    public class WsSocialAudioInboundDto { public int seat; public string senderId; public string senderName; public string clipId; public string label; public string caption; }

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
    public partial class CarromClashApp : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CarromCopyText(string text);
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CarromIos_StartSignInWithApple(string unityObj);
        [DllImport("__Internal")] private static extern void CarromIos_StartWebOAuth(string unityObj, string authUrl, string callbackScheme);
        [DllImport("__Internal")] private static extern void CarromIos_ShareText(string shareText);
#endif

        private struct CityClubDef
        {
            public string Id;
            public string Name;
            public string ShortName;
            public string Subtitle;
            public string BoardId;
            public string ArenaBannerPath;
            public int EntryCoins;
            public int PrizeCoins;
            public int OnlineCount;
            public int UnlockLevel;
        }

        private static readonly CityClubDef[] CityClubs =
        {
            new CityClubDef { Id = "mumbai",  Name = "MUMBAI GYMKHANA", ShortName = "Mumbai",  Subtitle = "English Birch & Rosewood · Classic Heritage", BoardId = "board_hinoki_maple",     ArenaBannerPath = "Arenas/arena_mumbai", EntryCoins = 100,   PrizeCoins = 200,    OnlineCount = 2410, UnlockLevel = 1 },
            new CityClubDef { Id = "jaipur",  Name = "JAIPUR HAVELI",   ShortName = "Jaipur",  Subtitle = "Sandalwood & Emerald Marquetry · Royal Club", BoardId = "board_kyoto_bamboo",     ArenaBannerPath = "Arenas/arena_jaipur", EntryCoins = 500,   PrizeCoins = 1000,   OnlineCount = 1480, UnlockLevel = 1 },
            new CityClubDef { Id = "kolkata", Name = "KOLKATA PARLOUR", ShortName = "Kolkata", Subtitle = "Burma Teak & Antique-Brass Corner Collars",   BoardId = "board_kolkata_parlour",  ArenaBannerPath = "Arenas/arena_tokyo",  EntryCoins = 1500,  PrizeCoins = 3000,   OnlineCount = 960,  UnlockLevel = 1 },
            new CityClubDef { Id = "delhi",   Name = "DELHI DURBAR",    ShortName = "Delhi",   Subtitle = "Carved Sheesham & Gold Mughal Filigree",      BoardId = "board_delhi_durbar",     ArenaBannerPath = "Arenas/arena_monaco", EntryCoins = 5000,  PrizeCoins = 10000,  OnlineCount = 620,  UnlockLevel = 3 },
            new CityClubDef { Id = "london",  Name = "LONDON CLUB",     ShortName = "London",  Subtitle = "Smoked Club Mahogany & Brushed Brass",        BoardId = "board_porcelain_studio", ArenaBannerPath = "Arenas/arena_london", EntryCoins = 15000, PrizeCoins = 30000,  OnlineCount = 415,  UnlockLevel = 5 },
            new CityClubDef { Id = "dubai",   Name = "DUBAI MAJLIS",    ShortName = "Dubai",   Subtitle = "Ebonized Black-Walnut & 24k Champagne Star",  BoardId = "board_dubai_majlis",     ArenaBannerPath = "Arenas/arena_dubai",  EntryCoins = 50000, PrizeCoins = 100000, OnlineCount = 285,  UnlockLevel = 8 }
        };

        // Royal Arcade Tournament Palette (Miniclip Carrom Pool x 8 Ball Pool — Illuminated Royal Sapphire, Glossy Emerald, Radiant Champion Gold & Sky Azure!)
        private static readonly Color ColBgDeep = new Color(0.039f, 0.094f, 0.247f, 1f);              // #0A183F Deep Championship Sapphire
        public static int FindClubIndexById(string clubId)
        {
            if (string.IsNullOrWhiteSpace(clubId)) return 0;
            string needle = clubId.Trim();
            for (int i = 0; i < CityClubs.Length; i++)
            {
                if (string.Equals(CityClubs[i].Id, needle, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return 0;
        }

        public static ClubGateStatus EvaluateClubEligibility(
            int clubIndex,
            int playerLevel,
            int coins,
            out int requiredLevel,
            out int requiredCoins)
        {
            int safeIdx = Math.Max(0, Math.Min(CityClubs.Length - 1, clubIndex));
            CityClubDef club = CityClubs[safeIdx];
            requiredLevel = club.UnlockLevel;
            requiredCoins = club.EntryCoins;
            if (playerLevel < club.UnlockLevel) return ClubGateStatus.LockedLevel;
            if (coins < club.EntryCoins) return ClubGateStatus.InsufficientCoins;
            return ClubGateStatus.Eligible;
        }

        public static int ResolveSafeOfflineClubIndex(int requestedIndex, int playerLevel, int coins)
        {
            int safeRequested = Math.Max(0, Math.Min(CityClubs.Length - 1, requestedIndex));
            if (EvaluateClubEligibility(safeRequested, playerLevel, coins, out _, out _) == ClubGateStatus.Eligible)
            {
                return safeRequested;
            }
            for (int i = CityClubs.Length - 1; i >= 0; i--)
            {
                if (EvaluateClubEligibility(i, playerLevel, coins, out _, out _) == ClubGateStatus.Eligible)
                {
                    return i;
                }
            }
            return 0;
        }

        public static string ResolveHeroClubBadgeLabel(int requestedIndex, int playerLevel, int coins)
        {
            int safeClub = ResolveSafeOfflineClubIndex(requestedIndex, playerLevel, coins);
            CityClubDef club = CityClubs[safeClub];
            return CarromLocalization.Tf("hero_club_classic_fmt", CarromLocalization.GetClubName(club.Id, club.Name));
        }

        public static string BuildOfflineFallbackNotice(int requestedIndex, int activeIndex, int playerLevel, int coins)
        {
            if (requestedIndex < 0 || requestedIndex >= CityClubs.Length || activeIndex < 0 || activeIndex >= CityClubs.Length || activeIndex == requestedIndex)
            {
                return "";
            }
            ClubGateStatus gate = EvaluateClubEligibility(requestedIndex, playerLevel, coins, out int reqLevel, out int reqCoins);
            string reqReason = gate == ClubGateStatus.LockedLevel
                ? CarromLocalization.Tf("req_lv_fmt", reqLevel)
                : CarromLocalization.Tf("req_coins_fmt", reqCoins.ToString("N0"));
            CityClubDef activeClub = CityClubs[activeIndex];
            CityClubDef reqClub = CityClubs[requestedIndex];
            string activeShort = CarromLocalization.GetClubShortName(activeClub.Id, activeClub.ShortName).ToUpperInvariant();
            string reqShort = CarromLocalization.GetClubShortName(reqClub.Id, reqClub.ShortName).ToUpperInvariant();
            return CarromLocalization.Tf("practice_fallback_fmt", activeShort, reqShort, reqReason);
        }

        private static readonly Color ColCardTop = new Color(0.118f, 0.235f, 0.510f, 0.94f);          // #1E3C82 Frosted Royal Sapphire Glass
        private static readonly Color ColCardBot = new Color(0.055f, 0.122f, 0.302f, 0.97f);          // #0E1F4D Deep Midnight Cobalt
        private static readonly Color ColCardWarmTop = new Color(0.145f, 0.290f, 0.616f, 0.96f);      // #254A9D Illuminated Royal Arena Top
        private static readonly Color ColCardWarmBot = new Color(0.067f, 0.149f, 0.369f, 0.98f);      // #11265E Deep Royal Indigo Bot
        private static readonly Color ColBaizeTop = new Color(0.243f, 0.745f, 1.000f, 1f);            // #3EBEFF Arcade Sky Blue CTA Top
        private static readonly Color ColBaizeBot = new Color(0.075f, 0.435f, 0.875f, 1f);            // #136FDF Arcade Cobalt Blue CTA Bot
        private static readonly Color ColCobaltLip = new Color(0.039f, 0.247f, 0.569f, 1f);           // #0A3F91 Deep Azure Physical Lip
        private static readonly Color ColBorderWarm = new Color(0.455f, 0.706f, 1.000f, 0.48f);       // #74B4FF Luminous Sky Hairline
        private static readonly Color ColBorderBrass = new Color(1.000f, 0.835f, 0.369f, 0.84f);      // #FFD55E Radiant Champion Gold Trim
        private static readonly Color ColInk = new Color(1.000f, 1.000f, 1.000f, 1f);                 // #FFFFFF Crisp Pure White
        private static readonly Color ColInkSub = new Color(0.678f, 0.816f, 1.000f, 1f);              // #ADD0FF Crisp Ice-Blue Subtitle
        private static readonly Color ColInkMuted = new Color(0.514f, 0.678f, 0.929f, 0.94f);         // #83ADED Soft Royal Slate
        private static readonly Color ColGold = new Color(1.000f, 0.886f, 0.420f, 1f);                // #FFE26B Radiant Champion Gold
        private static readonly Color ColEmeraldTop = new Color(0.188f, 0.902f, 0.510f, 1f);          // #30E682 Juicy Arcade Emerald Top
        private static readonly Color ColEmeraldBot = new Color(0.055f, 0.655f, 0.318f, 1f);          // #0EA751 Deep Arcade Emerald Bot
        private static readonly Color ColEmeraldLip = new Color(0.024f, 0.412f, 0.192f, 1f);          // #066931 Emerald Physical Lip
        private static readonly Color ColEmeraldBright = new Color(0.345f, 0.961f, 0.616f, 1f);       // #58F59D Vibrant Emerald Accent Ink
        private static readonly Color ColSaffronTop = new Color(1.000f, 0.894f, 0.443f, 1f);          // #FFE471 Radiant Champion Gold Top
        private static readonly Color ColSaffronBot = new Color(0.957f, 0.620f, 0.043f, 1f);          // #F49E0B Warm Amber Gold Bot
        private static readonly Color ColSaffronLip = new Color(0.608f, 0.345f, 0.000f, 1f);          // #9B5800 Deep Gold Physical Lip
        private static readonly Color ColCrimson = new Color(0.894f, 0.145f, 0.302f, 1f);             // #E4254D Vibrant Arcade Crimson
        private static readonly Color ColCrimsonTint = new Color(0.325f, 0.075f, 0.180f, 0.94f);      // Royal Crimson Panel
        private static readonly Color ColCrimsonSoftText = new Color(1.000f, 0.725f, 0.788f, 1f);     // Bright Rose Ink
        private static readonly Color ColDarkText = new Color(0.184f, 0.082f, 0.000f, 1f);            // #2F1500 Rich Umber Ink on Gold

        // Armory Rarity Frame Accents (Carrom Pool / Brawl Stars Tier System)
        private static readonly Color ColRarityCommon = new Color(0.133f, 0.827f, 0.486f, 1f);        // #22D37C Common Emerald
        private static readonly Color ColRarityRare = new Color(0.220f, 0.659f, 1.000f, 1f);          // #38A8FF Rare Sapphire
        private static readonly Color ColRarityEpic = new Color(0.710f, 0.396f, 1.000f, 1f);          // #B565FF Epic Amethyst
        private static readonly Color ColRarityLegendary = new Color(1.000f, 0.745f, 0.180f, 1f);     // #FFBE2E Legendary Solar Gold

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
        private RectTransform _bannerGuardDividerRt;
        private int _lastReportedNativeBannerPx = 0;
        private int _lastBannerLayoutScreenH = -1;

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
        private GameObject _setVersionFooterGo;
        private GameObject _adSmokeModal;
        private TMP_Text _adSmokeBodyText;
        private TMP_Text _adSmokeActionStatusText;
        private int _settingsSmokeTapCount;
        private float _settingsSmokeLastTapAt = -10f;
        private GameObject _languageModal;
        private GameObject _leaveConfirmModal;
        private GameObject _privateRoomModal;
        private readonly TMP_Text[] _tabLabels = new TMP_Text[4];
        private readonly Image[] _tabIcons = new Image[4];
        private readonly StudioCardSurface[] _tabSurfaces = new StudioCardSurface[4];

        private struct LocBindingEntry
        {
            public TMP_Text Text;
            public string Key;
            public TextAlignmentOptions LtrAlign;
        }
        private readonly List<LocBindingEntry> _locBindings = new List<LocBindingEntry>();
        private readonly StudioCardSurface[] _languageCardSurfaces = new StudioCardSurface[8];
        private readonly TMP_Text[] _languageCardCheckLabels = new TMP_Text[8];
        private readonly TMP_Text[] _tourModeLabels = new TMP_Text[4];
        private readonly TMP_Text[] _clubNameTexts = new TMP_Text[6];
        private readonly TMP_Text[] _clubSubTexts = new TMP_Text[6];
        private readonly TMP_Text[] _clubIdxTexts = new TMP_Text[6];
        private readonly TMP_Text[] _streakDayNumTexts = new TMP_Text[7];
        private TMP_Text _setLanguageState;
        private Image _setLanguageIcon;
        private TMP_Text _setAccountBtnLabel;
        private TMP_Text _offlineBotTierSubLabel;
        private bool _isStartingVsBotAfterAd;
        private bool _cloudAccountRequiresSignIn;

        // Showcase Armory Hero Stage Refs (Carrom Pool-Style Stage + 2-Col Rarity Grid)
        private string _selectedArmoryItemId = "";
        private Transform _armoryStageHost;
        private StudioCardSurface _hudClockPillSurface;
        private GameObject _hudClockPillGo;
        private Image _lobbyHeroBoardImg;

        // Settings Modal Refs (3 Independent Toggles + Aim Sensitivity Selector)
        private Image _setSfxIcon;
        private TMP_Text _setSfxState;
        private Image _setMusicIcon;
        private TMP_Text _setMusicState;
        private Image _setVibIcon;
        private TMP_Text _setVibState;
        private Image _setAimSensIcon;
        private TMP_Text _setAimSensState;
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
        private string _pendingOAuthPollSecret = "";
        private string _pendingOAuthProvider = "";
        private bool _lastGoogleRequestWasExplicit = false;
        private bool _isPollingOAuth = false;
        private bool _isAuthenticatingSilently = false;
        private bool _resumeClubMatchAfterSignIn = false;
        private bool _resumePrivateModalAfterSignIn = false;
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
        private int _activeMatchClubIndex = 0;
        private bool _activeMatchIsPrivateFree = false;
        private TMP_Text _tourCoinsText;
        private RectTransform _tourCoinPillRect;
        private CarromSwipeCarousel _citySwipeCarousel;
        private readonly StudioCardSurface[] _tourModeSurfaces = new StudioCardSurface[4];
        private GameObject _tourStatusBanner;
        private StudioCardSurface _tourStatusSurface;
        private TMP_Text _tourStatusText;
        private float _tourStatusHideAtUnscaledTime = -1f;
        private bool _pendingAutoQueueOnConnect = false;
        private float _pendingQueueConnectStartedAt = -1f;
        private bool _vsQueueAcked = false;
        private const float PendingWsConnectTimeoutSec = 12f;

        // Live VS Matchmaking Stage & Private Friend Table Refs
        private TMP_Text _vsHeaderText;
        private TMP_Text _vsRoomCodeText;
        private TMP_Text _vsPlayer1Text;
        private TMP_Text _vsPlayer2Text;
        private TMP_Text _vsP1MetaText;
        private TMP_Text _vsP2MetaText;
        private Image _vsP1AvatarImg;
        private TMP_Text _vsP1Init;
        private TMP_Text _vsP2Init;
        private TMP_Text _vsStatusText;
        private TMP_Text _vsPotAmountText;
        private TMP_Text _vsSearchTimerText;
        private RectTransform _vsRadarRing1;
        private RectTransform _vsRadarRing2;
        private Image _vsRadarImg1;
        private Image _vsRadarImg2;
        private string _pendingVsModeWire = "classic_queen";
        private string _pendingVsClubId = "";
        private static readonly string[] VsReelNames = { "Ananya_Club", "Riya_Striker", "Meera_Queen", "Kavya_Pro", "Diya_Mumbai", "Priya_Royal", "Neha_Jaipur", "Zara_Blitz" };
        private int _lastVsTimerTenth = -1;
        private Image _vsP2ReelImg;
        private Sprite _radialGlowSprite;
        private TMP_InputField _joinCodeInput;
        private RectTransform _privateModalCardRect;
        private TMP_Text _privateModalStatusText;
        private bool _qaForcePrivateKeyboardLift = false;
        private bool _activeRoomIsWaitingHost = false;
        private int _pendingPrivateAction = 0; // 0=None, 1=CreateRoom, 2=JoinRoom
        private string _pendingPrivateJoinCode = "";
        private float _pendingPrivateStartedAt = -1f;
        private bool _isSanitizingJoinInput = false;
        private int _privatePlayerPreset = 2; // 2=1v1, 3=3 Friends + 1 Bot (4-seat board), 4=2v2 Teams
        private CarromMode _privateMode = CarromMode.ClassicQueen;
        private int _activeRoomWireCount = 2;
        private int _activeRoomHumanTarget = 2;
        private int _activeRoomSeatedCount = 0;
        private bool _privateAutoStartSentForRoom = false;
        private readonly StudioCardSurface[] _privPlayerSurfaces = new StudioCardSurface[3];
        private readonly TMP_Text[] _privPlayerLabels = new TMP_Text[3];
        private readonly StudioCardSurface[] _privModeSurfaces = new StudioCardSurface[3];
        private readonly TMP_Text[] _privModeLabels = new TMP_Text[3];
        private GameObject _privCreateRoomBtnGo;
        private GameObject _privStartBotsBtnGo;
        private TMP_Text _privStartBotsLabel;
        private GameObject _privMainView;
        private GameObject _privCreateSetupView;
        private TMP_Text _privModalTitle;
        private TMP_Text _privConfigSummaryText;
        private TMP_Text _privSetupRuleNote;
        private readonly WsSeatDto[] _activeRoomSeats = new WsSeatDto[4];
        private GameObject _privWaitingRoomView;
        private TMP_Text _privWaitCodeText;
        private TMP_Text _privWaitMetaText;
        private TMP_Text _privWaitCountPillText;
        private TMP_Text _privWaitStatusText;
        private GameObject _privWaitStartBotsBtnGo;
        private TMP_Text _privWaitStartBotsLabel;
        private RectTransform _privWaitLeaveBtnRect;
        private readonly RectTransform[] _privWaitSeatRects = new RectTransform[4];
        private readonly StudioCardSurface[] _privWaitSeatSurfaces = new StudioCardSurface[4];
        private readonly StudioCardSurface[] _privWaitSeatBadgeSurfaces = new StudioCardSurface[4];
        private readonly TMP_Text[] _privWaitSeatBadges = new TMP_Text[4];
        private readonly TMP_Text[] _privWaitSeatNames = new TMP_Text[4];
        private readonly TMP_Text[] _privWaitSeatRoles = new TMP_Text[4];
        private readonly TMP_Text[] _privWaitSeatTags = new TMP_Text[4];
        private readonly RectTransform[] _privWaitSeatBadgeRects = new RectTransform[4];
        private readonly RectTransform[] _privWaitSeatNameRects = new RectTransform[4];
        private readonly RectTransform[] _privWaitSeatRoleRects = new RectTransform[4];
        private readonly RectTransform[] _privWaitSeatTagRects = new RectTransform[4];
        private readonly CanvasGroup[] _privWaitSeatCanvasGroups = new CanvasGroup[4];
        private readonly GameObject[] _privWaitSeatGripGos = new GameObject[4];
        private readonly CarromWaitSeatDragHandler[] _privWaitSeatDraggers = new CarromWaitSeatDragHandler[4];
        private GameObject _privWaitTeamHeaderRowGo;
        private TMP_Text _privWaitTeamAHdrText;
        private TMP_Text _privWaitTeamBHdrText;
        private RectTransform _privWaitDragGhostRect;
        private StudioCardSurface _privWaitDragGhostSurface;
        private TMP_Text _privWaitDragGhostBadge;
        private TMP_Text _privWaitDragGhostName;
        private TMP_Text _privWaitDragGhostTag;
        private string _activeRoomHostUserId = "";
        private int _selectedPrivSwapSeat = -1;
        private int _draggingPrivSeat = -1;
        private int _privHoverDropSeat = -1;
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
        private readonly Image[] _podiumCrestImgs = new Image[3];
        private readonly TMP_Text[] _podiumInits = new TMP_Text[3];
        private readonly TMP_Text[] _podiumNames = new TMP_Text[3];
        private readonly TMP_Text[] _podiumElos = new TMP_Text[3];

        // Real-Time Zero-Hang Prediction, Shot-Ack Sequence & FIFO Remote Shot Queue
        private readonly Queue<WsShotResultDto> _pendingRemoteShots = new Queue<WsShotResultDto>();
        private WsStateDto _pendingAuthoritativeState = null;
        private CarromMatchState _preShotRollbackState = null;
        private string _inFlightShotJson = null;
        private int _inFlightShotTurn = -1;
        private bool _localShotAckRetrySent = false;
        private bool _pendingFocusResync = false;
        private int _pendingTurnDurationMs = 0;
        private int _pendingTurnRemainingMs = 0;
        private float _pendingTurnTimingReceivedAt = 0f;
        private bool _localShotInFlight = false;
        private int _clientShotSeq = 0;
        private int _inFlightShotSeq = 0;
        private float _localShotSentAt = 0f;
        private float _localShotAnimDoneAt = -1f;
        private int _lastServerTurnNumber = -1;
        private int _lastServerShotCount = 0;
        private float _lastHudTimerFrac = -1f;
        private int _lastHudTimerStateKey = -1;
        private int _lastPillClockSec = -1;
        private int _lastPillStateTier = -1;
        private bool _lastPillP1Active = false;
        private bool _lastPillClockActive = false;
        private string _lastPillLocCode = "";
        private readonly CarromShotTelemetry _shotTelemetry = new CarromShotTelemetry();

        // Faded 3-2-1 Stopwatch Match Intro + Smooth "BOARD CLEARED!" Finish Transition
        private GameObject _matchCountdownRoot;
        private CanvasGroup _countdownGroup;
        private Image _countdownRingFillImg;
        private TMP_Text _countdownDigitText;
        private TMP_Text _countdownSubText;
        private RectTransform _countdownDigitRect;
        private Coroutine _matchCountdownCo;
        private bool _isMatchIntroCountdownActive = false;
        private const float MatchIntroBeatSec = 1.0f;
        private WsMatchFinishedDto _pendingMatchFinishedDto;
        private bool _pendingFinishWon;
        private int _pendingFinishCoins;
        private int _pendingFinishElo;
        private Coroutine _matchFinishTransitionCo;
        private const float BoardClearedHoldSec = 0.9f;

        // Live 3D Tabletop HUD Refs (Option 3A Hybrid Pass & Play + Option 5A Bigger Board + Auto Queen Banner)
        private RectTransform _hudP1CardRect;
        private RectTransform _hudP2CardRect;
        private Image _hudP1CoinTypeImg;
        private Image _hudP2CoinTypeImg;
        private Image _hudP1QueenPip;
        private Image _hudP2QueenPip;
        private Image _hudP1TurnBar;
        private Image _hudP2TurnBar;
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
        private GameObject _cancelShotButtonGo;
        private RectTransform _cancelShotButtonRect;
        private StudioCardSurface _cancelShotButtonSurface;
        private TMP_Text _cancelShotButtonLabel;
        private bool _isAimCancelHudActive = false;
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
        private StudioCardSurface _queenBannerSurface;
        private TMP_Text _queenCelebrationTitleText;
        private TMP_Text _queenCelebrationSubText;
        private Coroutine _queenBannerCo;
        private Coroutine _offlineBotTurnCo;
        private bool _isOfflineBotTelegraphing;
        private float _serverTurnDurationSec = 25f;
        private int _lastOfflineFirstTurnSeat = -1;
        private int _lastOfflineBotIndex = -1;
        private Image _hudP1AvatarImg;
        private Image _hudP2AvatarImg;
        private TMP_Text _hudP1AvatarInit;
        private TMP_Text _hudP2AvatarInit;
        private GameObject _hudP3CardGo;
        private RectTransform _hudP3CardRect;
        private StudioCardSurface _hudP3CardSurface;
        private Image _hudP3AvatarImg;
        private TMP_Text _hudP3AvatarInit;
        private Image _hudP3TimerRing;
        private TMP_Text _hudP3Name;
        private RectTransform _hudP3NameRect;
        private TMP_Text _hudP3ScoreText;
        private Image _hudP3QueenBadge;
        private Image _hudP3CoinBadge;
        private Image _hudP3TurnBar;
        private GameObject _hudP4CardGo;
        private RectTransform _hudP4CardRect;
        private StudioCardSurface _hudP4CardSurface;
        private Image _hudP4AvatarImg;
        private TMP_Text _hudP4AvatarInit;
        private Image _hudP4TimerRing;
        private TMP_Text _hudP4Name;
        private Image _hudP4CoinBadge;
        private Image _hudP4TurnBar;
        private RectTransform _hudClockPillRect;
        private readonly string[] _matchSeatNames = { "You", "Challenger", "Friend 3", "Partner" };
        private readonly string[] _matchSeatAvatarUrls = new string[4];
        private int _lastPillActiveSeat = -1;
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
        private TMP_Text _vicDoubleCoinsBtnTitle;
        private TMP_Text _vicDoubleCoinsBtnSub;
        private bool _opponentLeftVictory;
        private string _hudRivalDisplayName = "Rival";
        private GameObject _forceUpdateModal;
        private TMP_Text _forceUpdateBodyText;
        private GameObject _maintenanceModal;
        private TMP_Text _maintenanceBodyText;
        private bool _maintenanceModeActive;
        private string _maintenanceMessage = "";
        private GameObject _lobbyClubChipObj;
        private GameObject _lobbyAnnouncementBar;
        private TMP_Text _lobbyAnnouncementText;
        private string _lastSyncedPushToken = "";
        private bool _isCheckingForceUpdate;
        private bool _isCheckingIosStore;
        private bool _playStoreUpdateAvailable;
        private int _playStoreAvailableVersionCode;
        private bool _iosAppStoreUpdateAvailable;
        private int _serverMinVersionCode;
        private int _serverMinIosBuild;
        private string _serverForceUpdateMessage = "";
        private bool _mandatoryUpdateFlowLaunched;
#if UNITY_IOS
        private string _forceUpdateStoreUrl = "https://apps.apple.com/app/id6843290784";
#else
        private string _forceUpdateStoreUrl = "https://play.google.com/store/apps/details?id=com.emperorsmartsolutions.carromclash";
#endif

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
        private int _lastUrgentHalfTick = -1;
        private bool _doubleCoinsClaimed = false;
        private bool _pendingPostMatchInterstitial = false;
        private bool _lastMatchWon = false;
        private int _lastMatchCoinsWon = 0;
        private int _lastMatchEloDelta = 0;
        private bool _lastMatchQueenCovered = false;
        private string _lastOnlineMatchId = "";
        private string _lastDismissedOnlineMatchId = "";
        private float _backgroundedAtRealtime = -1f;
        private float _matchStartedAtRealtime = -1f;
        private bool _isQaCaptureActive = false;
        private readonly Dictionary<GameObject, Coroutine> _modalAnimCoroutines = new Dictionary<GameObject, Coroutine>(8);
        private Coroutine _vicCoinsRollCo;

        // Phase 4 & 5 UI Refs: Dynamic Spins, Live Club Counts, Delete Account, Daily Streak, Daily Missions & First-Break Coach
        private TMP_Text _adSpinBtnLabel;
        private TMP_Text _lobbyMissionsBadgeText;
        private GameObject _missionsRedDot;
        private TMP_Text _lobbyStreakPillText;
        private GameObject _streakRedDot;
        private readonly TMP_Text[] _clubPopTexts = new TMP_Text[6];
        private readonly StudioCardSurface[] _clubPopChipSurfaces = new StudioCardSurface[6];
        private readonly StudioCardSurface[] _clubPlayBtnSurfaces = new StudioCardSurface[6];
        private readonly TMP_Text[] _clubPlayBtnTitles = new TMP_Text[6];
        private readonly int[] _clubLiveCountsCache = new int[6];
        private GameObject _deleteAccountModal;
        private TMP_Text _deleteAccountStatusText;
        private GameObject _dailyStreakModal;
        private TMP_Text _streakHeaderSubText;
        private GameObject _coinRescueModal;
        private TMP_Text _coinRescueBodyText;
        private TMP_Text _coinRescueStatusText;
        private TMP_Text _chestsStatusText;
        private TMP_Text _streakFreezeCountText;
        private readonly StudioCardSurface[] _streakDayCards = new StudioCardSurface[7];
        private readonly TMP_Text[] _streakDayStatusTexts = new TMP_Text[7];
        private Button _streakClaimFreeBtn;
        private Button _streakClaim2xBtn;
        private GameObject _dailyMissionsModal;
        private Transform _missionsListRoot;
        private TMP_Text _missionsHeaderSubText;
        private GameObject _firstBreakCoachCard;
        private TMP_Text _firstBreakStepBadgeText;
        private TMP_Text _firstBreakTitleText;
        private TMP_Text _firstBreakBodyText;
        private TMP_Text _firstBreakNextLabel;
        private int _firstBreakStep = 0;
        private CarromDailyMissionDto[] _serverMissions;
        private CarromCoinBucketDto _serverBucket;
        private int _serverFreeSpinsLeft = -1;
        private int _serverAdSpinsLeft = -1;
        private bool _autoPoppedStreakThisSession = false;

        private void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
#else
            QualitySettings.vSyncCount = 0;
            // Balanced 60 FPS lock: matches 4x 240Hz physics interpolation cleanly while preventing thermal throttling on mobile.
            Application.targetFrameRate = 60;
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
#if UNITY_IOS && !UNITY_EDITOR
            string bannerId = buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.iosBannerUnitId) ? buildCfg.iosBannerUnitId : "ca-app-pub-9242941777849545/3389299136";
            string interId = buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.iosInterstitialUnitId) ? buildCfg.iosInterstitialUnitId : "ca-app-pub-9242941777849545/7834288091";
            string rewardId = buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.iosRewardedUnitId) ? buildCfg.iosRewardedUnitId : "ca-app-pub-9242941777849545/3495587832";
            string appOpenId = buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.iosAppOpenUnitId) ? buildCfg.iosAppOpenUnitId : "ca-app-pub-9242941777849545/1772965139";
            string nativeId = buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.iosNativeUnitId)
                ? buildCfg.iosNativeUnitId
                : "ca-app-pub-9242941777849545/1413359137";
            _adMob.ConfigureProductionUnitIds(bannerId, interId, rewardId, appOpenId, nativeId);
            _adMob.ConfigureUnityAdsFallback(
                buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.iosUnityAdsGameId) ? buildCfg.iosUnityAdsGameId : "800536591",
                buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.iosUnityAdsBannerPlacement) ? buildCfg.iosUnityAdsBannerPlacement : "Banner_iOS",
                buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.iosUnityAdsInterstitialPlacement) ? buildCfg.iosUnityAdsInterstitialPlacement : "Interstitial_iOS",
                buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.iosUnityAdsRewardedPlacement) ? buildCfg.iosUnityAdsRewardedPlacement : "Rewarded_iOS");
#else
            string bannerId = buildCfg != null ? buildCfg.androidBannerUnitId : "ca-app-pub-9242941777849545/5076262810";
            string interId = buildCfg != null ? buildCfg.androidInterstitialUnitId : "ca-app-pub-9242941777849545/3383907196";
            string rewardId = buildCfg != null ? buildCfg.androidRewardedUnitId : "ca-app-pub-9242941777849545/9994235932";
            string appOpenId = buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.androidAppOpenUnitId)
                ? buildCfg.androidAppOpenUnitId
                : "ca-app-pub-9242941777849545/7731355475";
            string nativeId = buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.androidNativeUnitId)
                ? buildCfg.androidNativeUnitId
                : "ca-app-pub-9242941777849545/8401952667";
            _adMob.ConfigureProductionUnitIds(bannerId, interId, rewardId, appOpenId, nativeId);
            _adMob.ConfigureUnityAdsFallback(
                buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.androidUnityAdsGameId) ? buildCfg.androidUnityAdsGameId : "800536583",
                buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.androidUnityAdsBannerPlacement) ? buildCfg.androidUnityAdsBannerPlacement : "Banner_Android",
                buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.androidUnityAdsInterstitialPlacement) ? buildCfg.androidUnityAdsInterstitialPlacement : "Interstitial_Android",
                buildCfg != null && !string.IsNullOrWhiteSpace(buildCfg.androidUnityAdsRewardedPlacement) ? buildCfg.androidUnityAdsRewardedPlacement : "Rewarded_Android");
#endif
            _adMob.SetAllowBottomBannerInGameplay(false);
            _adMob.SetAllowTopBannerInGameplay(false);
            _adMob.SetBannerAtTop(false);
            _adMob.OnBannerHeightPxChanged += HandleBannerHeightPxChanged;
            _adMob.OnAdTelemetryEvent += (evType, fmt) =>
            {
                _coreClient?.TrackTelemetryEvent("carrom_clash_021", evType, _save?.deviceKey, _save?.countryCode, $"{{\"format\":\"{CarromAnalytics.EscapeJson(fmt)}\"}}");
                CarromAnalytics.LogAdEvent(evType, fmt);
            };
            _adMob.InitializeConsentAndPreload();

            _fontDisplay = Resources.Load<TMP_FontAsset>("Fonts/Outfit-Black SDF") ?? TMP_Settings.defaultFontAsset;
            _fontBody = Resources.Load<TMP_FontAsset>("Fonts/PlusJakartaSans-Bold SDF") ?? TMP_Settings.defaultFontAsset;
            _fontMono = Resources.Load<TMP_FontAsset>("Fonts/JetBrainsMono-Bold SDF") ?? TMP_Settings.defaultFontAsset;
            _roundedSprite = Resources.Load<Sprite>("Art/UI/RoundedCard");
            _circleSprite = Resources.Load<Sprite>("Art/UI/CircleDot");

            _save = CarromSaveStore.Load();
            CarromScriptShaper.EnsureDevanagariLoaded();
            CarromLocalization.Initialize(_save.languageCode);
            _dailyHooks = new EssDailyHooksController(_save.dailyHooks, DateTime.UtcNow);
            _sound?.SetAudioSettings(_save.soundMuted, _save.musicMuted, _save.vibrationMuted);
            LoadCosmeticsCatalog();
            _coreClient.FetchGameBootstrap("carrom_clash_021", (boot, slots) =>
            {
                _socialHud?.ApplyRemoteAudioCatalog(slots, globalKillSwitch: false);
                var remoteAdMob = boot?.admob ?? boot?.liveBible?.admob;
                if (remoteAdMob != null && (!remoteAdMob.enabled || boot.bibleVersion >= 2))
                {
                    _adMob?.ApplyRemotePolicy(remoteAdMob);
                }
            });

            // Initialize True 3D Beveled Tabletop World Camera
            _tabletop3D.Initialize(Camera.main, _sound);
            _tabletop3D.SetAimSensitivity(CarromTabletop3D.ParseAimSensitivity(_save.aimSensitivity));
            _tabletop3D.OnLocalShotCommitted += HandleLocalShotCommitted;
            _tabletop3D.OnAimPreviewChanged += HandleLocalAimPreviewChanged;
            _tabletop3D.OnShotAnimationCompleted += HandleShotAnimationCompleted;
            _tabletop3D.OnStrikerClearanceChanged += HandleStrikerClearanceChanged;
            _tabletop3D.OnStrikerSlideSynced += HandleStrikerSlideSynced;
            _tabletop3D.OnQueenPocketedLive += HandleQueenPocketedLive;
            _tabletop3D.OnPiecePocketedLive += HandlePiecePocketedLive;
            _tabletop3D.OnBeginAim += HandleFirstBreakAimStarted;
            _tabletop3D.OnAimInteractionChanged += HandleAimInteractionChanged;
            _tabletop3D.OnAimCanceled += HandleAimCanceled;

            if (_aws != null)
            {
                _aws.OnTokensRefreshed += (newAccess, newRefresh, refreshedPlayer) =>
                {
                    if (!string.IsNullOrEmpty(newAccess)) _save.accessToken = newAccess;
                    if (!string.IsNullOrEmpty(newRefresh)) _save.refreshToken = newRefresh;
                    if (refreshedPlayer != null) ApplyServerPlayerDto(refreshedPlayer);
                    else CarromSaveStore.Save(_save);
                };
            }

            ConfigureEventSystemDragThreshold();
            BuildAllScreens();
            WireWebSocketHandlers();
            RefreshAllHudLabels();
            ShowScreen("lobby");

            _coreClient?.TrackTelemetryEvent("carrom_clash_021", "APP_INSTALL", _save.deviceKey, _save.countryCode);
            _coreClient?.TrackTelemetryEvent("carrom_clash_021", "SESSION_START", _save.deviceKey, _save.countryCode);
            CarromAnalytics.Initialize();
            CarromAnalytics.LogSessionStart(Application.version, Application.platform.ToString());
            if (!string.IsNullOrEmpty(_save?.userId)) CarromAnalytics.SetUserId(_save.userId);

            Application.deepLinkActivated += HandleDeepLinkActivated;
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
                if (cliArgs[i].StartsWith("-promoCaptureDir=", StringComparison.OrdinalIgnoreCase))
                {
                    isQaRun = true;
                    string promoDir = cliArgs[i].Substring("-promoCaptureDir=".Length).Trim('"');
                    StartCoroutine(RunPromoVideoCaptureSequence(promoDir));
                    break;
                }
                if (cliArgs[i].StartsWith("-trailer16x9Dir=", StringComparison.OrdinalIgnoreCase))
                {
                    isQaRun = true;
                    string trailerDir = cliArgs[i].Substring("-trailer16x9Dir=".Length).Trim('"');
                    StartCoroutine(RunTrailer16x9CaptureSequence(trailerDir));
                    break;
                }
                if (cliArgs[i].StartsWith("-mobile9x16Dir=", StringComparison.OrdinalIgnoreCase))
                {
                    isQaRun = true;
                    string mobileDir = cliArgs[i].Substring("-mobile9x16Dir=".Length).Trim('"');
                    StartCoroutine(RunMobile9x16GameplayCaptureSequence(mobileDir));
                    break;
                }
            }
#endif
            if (!isQaRun)
            {
                AuthenticateSilently();
                TriggerMandatoryUpdateCheck(includePlayStoreNative: true);
                StartCoroutine(FirstLaunchRegisterPromptRoutine());
            }
            if (!string.IsNullOrEmpty(Application.absoluteURL) && Application.absoluteURL.StartsWith("carromclash://oauth", StringComparison.OrdinalIgnoreCase))
            {
                HandleDeepLinkActivated(Application.absoluteURL);
            }
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        private IEnumerator RunVisualQaCaptureSequence(string outDir)
        {
            _isQaCaptureActive = true;
            System.IO.Directory.CreateDirectory(outDir);
            yield return new WaitForSecondsRealtime(0.45f);

            // 1. Club Lobby (Clean without banner — banner lives strictly on top of Play Online non-gameplay screens)
            ApplyLanguageToEntireUi("en");
            ShowScreen("lobby");
            HandleBannerHeightPxChanged(88);
            yield return CaptureFrame(outDir, "01_lobby.png");

            // 1b. Lucky Spin Modal (Fixed Circular Close X + Luxury Wheel + Banner Hidden!)
            HandleBannerHeightPxChanged(0);
            OpenDailySpinnerModal();
            yield return CaptureFrame(outDir, "15_lucky_spin_modal.png");
            SetModalVisible(_spinnerModal, false);

            // 1c. Coin Bucket Modal at edge-case 5/600 (0.8%) verifying crisp pill fill inside track + Banner Hidden!
            OpenCoinBucketModal();
            if (_bucketStatusText != null) _bucketStatusText.text = "5 / 600 COINS · 03:28:01 TO FULL";
            if (_bucketFillImg != null)
            {
                _bucketFillImg.gameObject.SetActive(true);
                _bucketFillImg.rectTransform.anchorMax = new Vector2(0.068f, 1f);
            }
            yield return CaptureFrame(outDir, "16_coin_bucket_modal.png");
            SetModalVisible(_bucketModal, false);

            // 1d. Phase 5: 7-Day Daily Streak Calendar Modal
            OpenDailyStreakModal();
            yield return CaptureFrame(outDir, "18_daily_streak_modal.png");
            SetModalVisible(_dailyStreakModal, false);

            // 1e. Phase 5: Daily Quests / Missions Modal (showing claimable + in-progress bars)
            _serverMissions = new[]
            {
                new CarromDailyMissionDto { id = "m_pocket_10", title = "Pocket 10 Coins", target = 10, progress = 10, rewardCoins = 150, claimed = false },
                new CarromDailyMissionDto { id = "m_cover_queen", title = "Cover the Red Queen", target = 1, progress = 0, rewardCoins = 250, claimed = false },
                new CarromDailyMissionDto { id = "m_win_2", title = "Win 2 Club Matches", target = 2, progress = 1, rewardCoins = 300, claimed = false }
            };
            OpenDailyMissionsModal();
            yield return CaptureFrame(outDir, "19_daily_missions_modal.png");
            SetModalVisible(_dailyMissionsModal, false);

            // 2. Settings Gear Modal (SFX / Club Music / Vibration / Aim Sensitivity / Language Selector)
            OpenSettingsModal(inMatch: false);
            yield return CaptureFrame(outDir, "02_settings_modal.png");

            // 2a. 2x4 Language Picker Modal (English active)
            OpenLanguagePickerModal();
            yield return CaptureFrame(outDir, "02b_language_picker.png");
            SetModalVisible(_languageModal, false);
            SetModalVisible(_settingsModal, false);

            // 2b. Phase 5: In-App Account Deletion Confirmation Modal
            OpenDeleteAccountModal();
            yield return CaptureFrame(outDir, "21_delete_account_confirm.png");
            SetModalVisible(_deleteAccountModal, false);

            // 3. City Club Tour (Play Online) + Top Banner Dock + Visible Tour Status Banner QA
            ShowScreen("tour");
            HandleBannerHeightPxChanged(88);
            yield return CaptureFrame(outDir, "03_city_club_tour.png");
            ShowTourStatus(CarromLocalization.Tf("tour_locked_toast_fmt", CarromLocalization.GetClubName("delhi", "DELHI DURBAR"), 3), isError: true);
            yield return CaptureFrame(outDir, "03b_tour_locked_banner.png");
            if (_tourStatusBanner != null) _tourStatusBanner.SetActive(false);

            // 4. High-Pulse Live VS Matchmaking + Top Banner Dock
            _vsIsPublicSearch = true;
            _vsMatchLocked = false;
            _vsSearchElapsed = 1.4f;
            if (_vsHeaderText != null) _vsHeaderText.text = "MUMBAI GYMKHANA · CLASSIC QUEEN";
            if (_vsPlayer1Text != null) _vsPlayer1Text.text = _save.displayName;
            if (_vsP1MetaText != null) _vsP1MetaText.text = $"LV {_save.playerLevel} · {_save.eloRating:N0} ELO · YOU";
            if (_vsP1Init != null) _vsP1Init.text = ExtractMonogram(_save.displayName, "P1");
            if (_vsPlayer2Text != null) _vsPlayer2Text.text = "Ananya_Club";
            if (_vsP2MetaText != null) _vsP2MetaText.text = "MUMBAI CLUB · 1,240 ELO";
            if (_vsP2Init != null) _vsP2Init.text = "AN";
            if (_vsPotAmountText != null) _vsPotAmountText.text = "200";
            ShowScreen("vs");
            HandleBannerHeightPxChanged(88);
            yield return new WaitForSecondsRealtime(0.25f);
            yield return CaptureFrame(outDir, "04_live_vs_pulse.png");
            HandleBannerHeightPxChanged(0);
            _vsIsPublicSearch = false;

            // 5. Dedicated Private Friend Table Modal (resting + keyboard-lifted clearance QA)
            ShowScreen("lobby");
            _activeRoomCode = "CAR-7K9P";
            OpenPrivateRoomModal();
            if (_joinCodeInput != null) _joinCodeInput.SetTextWithoutNotify("7K9P");
            yield return CaptureFrame(outDir, "05_private_friend_modal.png");
            _qaForcePrivateKeyboardLift = true;
            UpdatePrivateModalKeyboardLift(instant: true);
            yield return CaptureFrame(outDir, "05b_private_modal_keyboard_lifted.png");
            _qaForcePrivateKeyboardLift = false;
            UpdatePrivateModalKeyboardLift(instant: true);

            // 5c. 4-Player Host Waiting Room (Team A vs Team B Columns + Drag Grip Handles) & After Host Move
            string qaPrevUserId = _save.userId;
            string qaPrevDisplayName = _save.displayName;
            _save.userId = "qa_host_1";
            _save.displayName = "Harsh";
            _activeRoomCode = "CAR-4P9X";
            _activeRoomWireCount = 4;
            _activeRoomHumanTarget = 4;
            _activeRoomHostUserId = "qa_host_1";
            _activeRoomIsWaitingHost = true;
            ApplyPrivateWaitingRoomSeats(new[]
            {
                new WsSeatDto { seat = 0, team = 0, userId = "qa_host_1", displayName = "Harsh" },
                new WsSeatDto { seat = 1, team = 1, userId = "qa_f1", displayName = "Priya_Jaipur" },
                new WsSeatDto { seat = 2, team = 0, userId = "qa_f2", displayName = "Arjun_Mumbai" },
                new WsSeatDto { seat = 3, team = 1, open = true }
            }, 4, ensureSelfSeat0: false);
            SetPrivateModalView("waiting");
            RefreshPrivateModalRoomStateUi();
            SetPrivateModalStatus(FormatPrivateWaitingStatus(_activeRoomCode, 3, 4), isError: false);
            yield return CaptureFrame(outDir, "31_private_wait_4p_host_drag.png");

            // Host swaps self onto Seat 3 (Team B) -> HOST badge & drag handles move cleanly with Host!
            _save.userId = "qa_host_1";
            ApplyPrivateWaitingSwapLocal(_activeRoomSeats, 4, 0, 3);
            RefreshPrivateModalRoomStateUi();
            yield return CaptureFrame(outDir, "32_private_wait_4p_after_swap.png");
            ClearPrivateWaitingRoomState();
            _save.userId = qaPrevUserId;
            _save.displayName = qaPrevDisplayName;
            RefreshAllHudLabels();
            SetModalVisible(_privateRoomModal, false);

            // 6. Live 3D Online Gameplay HUD (Fixed Top Banner Dock strictly ABOVE player names & controls!)
            _isOnlineMatch = true;
            _isPassAndPlay = false;
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            StartGameplayView(_save.displayName, "Anjali_Pure", CityClubs[0].BoardId);
            HandleBannerHeightPxChanged(88);
            if (_queenCelebrationBanner != null) _queenCelebrationBanner.SetActive(false);
            _turnClockSec = 18f;
            yield return new WaitForSecondsRealtime(0.25f);
            yield return CaptureFrame(outDir, "06_gameplay_3d_hud.png");

            // 6a-unloaded. Verify ZERO empty top bar when no banner is loaded (0px collapse!)
            HandleBannerHeightPxChanged(0);
            yield return new WaitForSecondsRealtime(0.15f);
            yield return CaptureFrame(outDir, "35_gameplay_no_banner_collapsed.png");

            // 6b. 4-Player (2v2) Online Gameplay HUD showing Fixed Top Banner Dock + ALL 4 Player Names below it!
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 4);
            _localSeat = 0;
            _matchSeatNames[0] = "Striker_4383";
            _matchSeatNames[1] = "Priya_Jaipur";
            _matchSeatNames[2] = "Arjun_Club";
            _matchSeatNames[3] = "Kabir_Max";
            Array.Clear(_matchSeatAvatarUrls, 0, _matchSeatAvatarUrls.Length);
            _matchState.ActiveSeat = 2; // Highlight Partner shooting on Team A!
            StartGameplayView("Striker_4383", "Priya_Jaipur", CityClubs[0].BoardId);
            HandleBannerHeightPxChanged(88);
            if (_queenCelebrationBanner != null) _queenCelebrationBanner.SetActive(false);
            _turnClockSec = 22f;
            _lastPillClockActive = false;
            _lastHudTimerStateKey = -1;
            yield return new WaitForSecondsRealtime(0.25f);
            yield return CaptureFrame(outDir, "33_gameplay_4p_all_names.png");

            // 6c. Offline vs Bot Gameplay HUD (verifies fixed Top Banner dock on Offline matches too!)
            _isOnlineMatch = false;
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            StartGameplayView(_save.displayName, "Neha_Delhi", CityClubs[0].BoardId);
            HandleBannerHeightPxChanged(88);
            if (_queenCelebrationBanner != null) _queenCelebrationBanner.SetActive(false);
            yield return new WaitForSecondsRealtime(0.20f);
            yield return CaptureFrame(outDir, "34_gameplay_offline_top_banner.png");

            // Restore Online 1v1 for Aiming / Coach / Chat / Foul QA frames
            _isOnlineMatch = true;
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            StartGameplayView(_save.displayName, "Anjali_Pure", CityClubs[0].BoardId);
            HandleBannerHeightPxChanged(88);
            if (_queenCelebrationBanner != null) _queenCelebrationBanner.SetActive(false);

            // 7. High-Contrast Dual-Layer Aiming Overlay + Live CANCEL SHOT Button!
            _tabletop3D.PreviewHighContrastAimForQa(0.76f, new Vector2(0.24f, 0.97f));
            yield return CaptureFrame(outDir, "07_gameplay_high_contrast_aim.png");

            // 7-Cancel. Hovering Cancel Zone -> Crimson Dial + RELEASE TO CANCEL feedback!
            _tabletop3D.PreviewCancelHoverForQa();
            yield return CaptureFrame(outDir, "25_aim_cancel_hover.png");
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);

            // 7-Coach. Phase 5: 3-Step First-Break Tabletop Coach Overlay (Non-Blocking!)
            ShowFirstBreakCoachStep(1);
            yield return CaptureFrame(outDir, "20_first_break_coach.png");
            if (_firstBreakCoachCard != null) _firstBreakCoachCard.SetActive(false);

            // 7a. Open Chat Modal (QUICK CHAT Tab + Voice Packs Tab!) — Explicitly requested real GPU screenshots!
            _tabletop3D.HideAimOverlay();
            _socialHud?.ReceiveRemoteChat("rival_1", "Anjali_Pure", "Nice shot! Good luck!", "quick");
            _socialHud?.SetDrawerOpenForQa(true, 0);
            yield return CaptureFrame(outDir, "14_open_chat_drawer.png");
            _socialHud?.SetDrawerOpenForQa(true, 1);
            yield return CaptureFrame(outDir, "14b_open_chat_voice_tab.png");
            _socialHud?.SetDrawerOpenForQa(false, 0);

            // 7b. Foul & Queen Returned Tabletop Callout Banner + Live Opponent North-Rail Aim Preview!
            _matchState.ActiveSeat = 1;
            _tabletop3D.SetCanShoot(false);
            _tabletop3D.ShowOpponentAimPreview(1, 360_000L, -180_000L, -980_000L, 680_000L);
            ShowMatchCalloutBanner("FOUL · STRIKER POCKETED", "PENALTY COIN RETURNED TO CENTER · TURN PASSED", CalloutStyle.CrimsonFoul, 5.0f);
            yield return new WaitForSecondsRealtime(0.30f);
            yield return CaptureFrame(outDir, "17_foul_and_queen_banner.png");
            _tabletop3D.ClearOpponentAimPreview();
            if (_queenCelebrationBanner != null) _queenCelebrationBanner.SetActive(false);

            // 7b-2. Faded 3-2-1 Stopwatch Match Intro over the live 3D board (v1.0.8)
            _matchState.ActiveSeat = 0;
            BeginMatchIntroCountdown("YOU BREAK FIRST", null);
            yield return new WaitForSecondsRealtime(0.40f);
            yield return CaptureFrame(outDir, "23_match_start_countdown.png");
            StopMatchIntroCountdown();

            // 7b-3. Classic Queen covered -> "7/9 + Q" HUD progress (Queen counts as 1 of 9)
            int whitesToPocket = 7;
            int blacksToPocket = 3;
            for (int i = 0; i < _matchState.Pieces.Count; i++)
            {
                PieceState qp = _matchState.Pieces[i];
                if (qp.Kind == PieceKind.Queen) qp.Pocketed = true;
                else if (qp.Kind == PieceKind.White && whitesToPocket > 0) { qp.Pocketed = true; whitesToPocket--; }
                else if (qp.Kind == PieceKind.Black && blacksToPocket > 0) { qp.Pocketed = true; blacksToPocket--; }
            }
            _matchState.QueenState = QueenState.CoveredTeam0;
            if (_hudToastText != null) _hudToastText.text = "";
            _tabletop3D.SyncVisualPositionsFromState();
            UpdateGameplayHud();
            yield return new WaitForSecondsRealtime(0.15f);
            yield return CaptureFrame(outDir, "24_hud_queen_8_progress.png");
            if (_hudToastText != null) _hudToastText.text = "";

            // 7c. Dubai Majlis Board Contrast + Right-Corner Striker & 1:1 Slider Sync Verification!
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            StartGameplayView(_save.displayName, "Nadia_Dubai", "board_dubai_majlis");
            if (_queenCelebrationBanner != null) _queenCelebrationBanner.SetActive(false);
            _tabletop3D.SetStrikerSlideNormalized(0.82f);
            yield return new WaitForSecondsRealtime(0.20f);
            yield return CaptureFrame(outDir, "13_dubai_majlis_corner_striker.png");

            // 8. Safe Leave / Forfeit Confirmation Modal over Gameplay
            OpenLeaveConfirmModal();
            yield return CaptureFrame(outDir, "08_safe_leave_confirm.png");
            SetModalVisible(_leaveConfirmModal, false);

            // 9. Victory Podium (with Top Banner Dock, Rewarded Video 2X Coins, Share & Club Home icons)
            _lastMatchCoinsWon = 200;
            ShowVictoryPodium(true, 24, 11, 24, 200);
            HandleBannerHeightPxChanged(88);
            yield return CaptureFrame(outDir, "09_victory_podium.png");

            // 10. Trick Shots Saga (Banner-free tab layout)
            HandleBannerHeightPxChanged(0);
            CarromSaveStore.UpsertSagaProgress(_save, 1, 3, 2);
            CarromSaveStore.UpsertSagaProgress(_save, 2, 2, 3);
            ShowScreen("tricks");
            yield return CaptureFrame(outDir, "10_trick_shots.png");

            // 11. Kit Bag Armory (5 Category Filter Tabs + 24H Trial Video icon)
            ShowScreen("kitbag");
            yield return CaptureFrame(outDir, "11_kit_bag_armory.png");

            // 12. Club Ranks (Global/India/Club tabs + Elevated Top-3 Champions Podium + Circular Crest Standings + Sticky Self Bar)
            ShowScreen("ranks");
            AddRankRow(1, "Arjun_Mumbai", "IN", 2140, 14);
            AddRankRow(2, "Meera_Queen", "IN", 1985, 12);
            AddRankRow(3, "Kenji_Master", "JP", 1890, 11);
            AddRankRow(4, "Panjabi Parvindar", "IN", 1420, 6);
            AddRankRow(5, "Zara_Jaipur", "IN", 1365, 5);
            AddRankRow(6, "Vikram_Club", "IN", 1290, 4);
            yield return CaptureFrame(outDir, "12_club_ranks.png");

            // 13. Multi-Language Live Switching Showcase (Hindi Devanagari + Arabic BiDi RTL + Spanish!)
            HandleBannerHeightPxChanged(0);
            ApplyLanguageToEntireUi("hi");
            ShowScreen("lobby");
            yield return CaptureFrame(outDir, "26_lobby_hindi.png");
            OpenSettingsModal(inMatch: false);
            yield return CaptureFrame(outDir, "27_settings_hindi.png");
            SetModalVisible(_settingsModal, false);

            ApplyLanguageToEntireUi("ar");
            ShowScreen("lobby");
            yield return CaptureFrame(outDir, "28_lobby_arabic_rtl.png");

            ApplyLanguageToEntireUi("es");
            ShowScreen("tour");
            yield return CaptureFrame(outDir, "29_club_tour_spanish.png");

            ApplyLanguageToEntireUi("en");
            ShowScreen("lobby");
            if (_forceUpdateModal != null)
            {
                _forceUpdateModal.transform.SetAsLastSibling();
                SetModalVisible(_forceUpdateModal, true);
                yield return CaptureFrame(outDir, "30_mandatory_update_modal.png");
                SetModalVisible(_forceUpdateModal, false);
            }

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
            Emperor.CarromClash.Push.ESSGamePushBootstrap.OnPushTokenCaptured -= HandlePushTokenCaptured;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _backgroundedAtRealtime = Time.realtimeSinceStartup;
                CarromSaveStore.FlushIfDirty();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                _backgroundedAtRealtime = Time.realtimeSinceStartup;
                return;
            }
            ConfigureEventSystemDragThreshold();
            UpdateScreenWakeLock();
            float awaySec = _backgroundedAtRealtime > 0f ? (Time.realtimeSinceStartup - _backgroundedAtRealtime) : 0f;
            _backgroundedAtRealtime = -1f;
            bool forceOpen = _forceUpdateModal != null && _forceUpdateModal.activeSelf;
            bool maintOpen = _maintenanceModal != null && _maintenanceModal.activeSelf;
            if (forceOpen || maintOpen || _mandatoryUpdateFlowLaunched || (_activeScreenId != "play" && awaySec >= 20f))
            {
                _mandatoryUpdateFlowLaunched = false;
                TriggerMandatoryUpdateCheck(includePlayStoreNative: true);
            }
            if (!string.IsNullOrEmpty(_pendingOAuthSessionId) && !_isPollingOAuth)
            {
                StartCoroutine(PollPendingOAuthSessionCoroutine());
            }
            else if (awaySec >= 8f && _activeScreenId != "play" && _activeScreenId != "vs" && !IsAnyModalOpen())
            {
                _adMob?.TryShowAppOpen("app_open_resume");
            }
            if (_activeScreenId == "play" && _isOnlineMatch && _matchState != null && !_matchState.IsFinished)
            {
                if (_localShotInFlight || (_tabletop3D != null && _tabletop3D.IsAnimating))
                {
                    _pendingFocusResync = true;
                }
                else if (_ws != null && _ws.IsConnected)
                {
                    _ws.SendJson("{\"type\":\"SYNC_ROOM_STATE\"}");
                }
                else
                {
                    RecoverSessionAndReconnectWs(forceTokenRefresh: awaySec >= 60f);
                }
            }
            else if ((_activeScreenId == "tour" || _activeScreenId == "vs" || _activeScreenId == "lobby") &&
                     _ws != null && !_ws.IsConnected && !_ws.IsConnecting)
            {
                RecoverSessionAndReconnectWs(forceTokenRefresh: awaySec >= 600f);
            }
        }

        public static int ComputeScaledDragThresholdPx(float dpi)
        {
            float scale = dpi > 0f ? (dpi / 160f) : 2.5f;
            return Mathf.Clamp(Mathf.RoundToInt(18f * scale), 24, 56);
        }

        private void ConfigureEventSystemDragThreshold()
        {
            var es = EventSystem.current != null ? EventSystem.current : FindFirstObjectByType<EventSystem>();
            if (es != null)
            {
                es.pixelDragThreshold = ComputeScaledDragThresholdPx(Screen.dpi);
            }
        }

        private void HandleBannerHeightPxChanged(int bannerHeightPx)
        {
            _lastReportedNativeBannerPx = Mathf.Max(0, bannerHeightPx);
            RefreshBannerDockLayout();
        }

        private void RefreshBannerDockLayout()
        {
            bool atTop = ShouldBannerBeAtTopForScreen(_activeScreenId, _isOnlineMatch);
            bool allowBannerHere = ShouldShowCarromBannerForScreen(_activeScreenId, IsAnyModalOpen(), _isOnlineMatch);
            int reportedPx = allowBannerHere ? _lastReportedNativeBannerPx : 0;
            int totalInsetPx = ComputeEffectiveBannerInsetPx(reportedPx, Screen.dpi, Screen.height);
            bool hasLoadedBanner = totalInsetPx > 0;
            _lastBannerLayoutScreenH = Screen.height;

            if (_safeAreaFitter != null)
            {
                _safeAreaFitter.SetExtraTopPx(atTop ? totalInsetPx : 0);
                _safeAreaFitter.SetExtraBottomPx(atTop ? 0 : totalInsetPx);
            }
            if (_bannerGuardStrip != null)
            {
                _bannerGuardStrip.SetActive(hasLoadedBanner);
                if (hasLoadedBanner)
                {
                    var grt = _bannerGuardStrip.GetComponent<RectTransform>();
                    float normH = totalInsetPx / (float)Mathf.Max(1, Screen.height);
                    if (atTop)
                    {
                        float minY = _safeAreaFitter != null ? _safeAreaFitter.ComputedTopNorm : Mathf.Clamp01(1f - normH);
                        grt.anchorMin = new Vector2(0f, minY);
                        grt.anchorMax = Vector2.one;
                        if (_bannerGuardDividerRt != null)
                        {
                            _bannerGuardDividerRt.anchorMin = new Vector2(0f, 0f);
                            _bannerGuardDividerRt.anchorMax = new Vector2(1f, 0f);
                            _bannerGuardDividerRt.pivot = new Vector2(0.5f, 0f);
                            _bannerGuardDividerRt.offsetMin = Vector2.zero;
                            _bannerGuardDividerRt.offsetMax = new Vector2(0f, 2f);
                        }
                    }
                    else
                    {
                        float maxY = _safeAreaFitter != null ? _safeAreaFitter.ComputedBottomNorm : Mathf.Clamp(normH, 0f, 0.24f);
                        grt.anchorMin = Vector2.zero;
                        grt.anchorMax = new Vector2(1f, maxY);
                        if (_bannerGuardDividerRt != null)
                        {
                            _bannerGuardDividerRt.anchorMin = new Vector2(0f, 1f);
                            _bannerGuardDividerRt.anchorMax = new Vector2(1f, 1f);
                            _bannerGuardDividerRt.pivot = new Vector2(0.5f, 1f);
                            _bannerGuardDividerRt.offsetMin = new Vector2(0f, -2f);
                            _bannerGuardDividerRt.offsetMax = Vector2.zero;
                        }
                    }
                }
            }
            if (_tabletop3D != null)
            {
                float topDockNorm = (atTop && hasLoadedBanner)
                    ? (_safeAreaFitter != null ? (1f - _safeAreaFitter.ComputedTopNorm) : (totalInsetPx / (float)Mathf.Max(1, Screen.height)))
                    : 0f;
                float botDockNorm = (!atTop && hasLoadedBanner)
                    ? (totalInsetPx / (float)Mathf.Max(1, Screen.height))
                    : 0f;
                _tabletop3D.SetTopBannerNormInset(topDockNorm);
                _tabletop3D.SetBottomBannerNormInset(botDockNorm);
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

        private static readonly string[] CharacterPortraitPaths =
        {
            "Characters/char_01_arjun_striker",
            "Characters/char_02_meera_queen",
            "Characters/char_03_kenji_master",
            "Characters/char_04_zara_blitz"
        };

        private Sprite LoadCharacterPortrait(int seed)
        {
            int idx = Mathf.Abs(seed) % CharacterPortraitPaths.Length;
            return LoadArt(CharacterPortraitPaths[idx]);
        }

        private static void GetCosmeticRarityStyle(CosmeticItemDto item, out string label, out Color badgeColor)
        {
            string r = (item != null ? item.rarity : null) ?? "";
            if (string.Equals(r, "signature", StringComparison.OrdinalIgnoreCase) || (item != null && item.coinCost >= 2000))
            {
                label = CarromLocalization.T("armory_rarity_legendary");
                badgeColor = ColRarityLegendary;
            }
            else if (string.Equals(r, "artisan", StringComparison.OrdinalIgnoreCase) || (item != null && item.coinCost >= 1000))
            {
                label = CarromLocalization.T("armory_rarity_artisan");
                badgeColor = ColRarityEpic;
            }
            else if (string.Equals(r, "classic", StringComparison.OrdinalIgnoreCase) || (item != null && item.coinCost > 0))
            {
                label = CarromLocalization.T("armory_rarity_classic");
                badgeColor = ColRarityRare;
            }
            else
            {
                label = CarromLocalization.T("armory_rarity_starter");
                badgeColor = ColRarityCommon;
            }
        }

        private void Update()
        {
            if ((_forceUpdateModal != null && _forceUpdateModal.activeSelf) ||
                (_maintenanceModal != null && _maintenanceModal.activeSelf))
            {
#if ENABLE_LEGACY_INPUT_MANAGER
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    ExitAppFromForceUpdate();
                }
#endif
                return;
            }
            if (_activeScreenId == "play" && Screen.height > 0 && Screen.height != _lastBannerLayoutScreenH)
            {
                RefreshBannerDockLayout();
            }
            if (_activeScreenId == "lobby" && !IsAnyModalOpen() && _adMob != null && _adMob.HasColdStartAppOpenPending)
            {
                _adMob.TryShowColdStartAppOpenIfReady("app_open_resume");
            }
            if (_playScreen != null && _playScreen.activeSelf && _matchState != null && !_matchState.IsFinished)
            {
                if (_isOnlineMatch && _localShotInFlight)
                {
                    _shotTelemetry.SampleActiveFrame(Time.unscaledDeltaTime);
                    float sentElapsed = Time.unscaledTime - _localShotSentAt;
                    float settledElapsed = _localShotAnimDoneAt > 0f ? (Time.unscaledTime - _localShotAnimDoneAt) : -1f;
                    int avgRtt = _ws != null ? _ws.AvgRttMs : 0;
                    if (CarromShotSyncPolicy.ShouldTriggerShotAckWatchdog(
                        _isOnlineMatch,
                        _localShotInFlight,
                        _tabletop3D != null && _tabletop3D.IsAnimating,
                        sentElapsed,
                        settledElapsed,
                        avgRtt,
                        out bool settledTimeout))
                    {
                        if (!_localShotAckRetrySent && _ws != null && _ws.IsConnected && !string.IsNullOrEmpty(_inFlightShotJson) && settledTimeout)
                        {
                            _localShotAckRetrySent = true;
                            _localShotAnimDoneAt = Time.unscaledTime;
                            _shotTelemetry.MarkWatchdogRecovery(_inFlightShotSeq);
                            Debug.LogWarning($"[CarromNetTrace] ACK delayed after settle ({settledElapsed:F2}s), retrying idempotent seq={_inFlightShotSeq} rtt={avgRtt}ms");
                            _ws.SendJson(_inFlightShotJson, isCoalescedPreview: false);
                        }
                        else
                        {
                            _localShotInFlight = false;
                            _localShotAnimDoneAt = -1f;
                            _localShotAckRetrySent = false;
                            _inFlightShotJson = null;
                            _pendingRemoteShots.Clear();
                            _pendingAuthoritativeState = null;
                            _pendingTurnDurationMs = 0;
                            _pendingTurnRemainingMs = 0;
                            _shotTelemetry.MarkWatchdogRecovery(_inFlightShotSeq);
                            Debug.LogWarning($"[CarromNetTrace] Watchdog forcing table resync seq={_inFlightShotSeq} sentElapsed={sentElapsed:F2}s settledElapsed={settledElapsed:F2}s");
                            if (_hudToastText != null) { _hudToastText.text = "RE-SYNCING TABLE..."; _hudToastText.color = ColGold; }
                            if (_ws != null && _ws.IsConnected) _ws.SendJson("{\"type\":\"SYNC_ROOM_STATE\"}");
                            else RecoverSessionAndReconnectWs(forceTokenRefresh: false);
                        }
                    }
                }
            }

            if (_playScreen != null && _playScreen.activeSelf && _matchState != null && !_matchState.IsFinished && !_tabletop3D.IsAnimating)
            {
                bool p1Active = _matchState.ActiveSeat == _localSeat;
                bool coachPaused = !_isOnlineMatch && _firstBreakCoachCard != null && _firstBreakCoachCard.activeSelf;
                bool botTelegraphPaused = !_isOnlineMatch && !p1Active && _isOfflineBotTelegraphing;
                bool awaitingShotAck = _isOnlineMatch && _localShotInFlight;
                bool clockEnforced = !_isPassAndPlay && _matchState.Mode != CarromMode.TrickShot && !coachPaused && !botTelegraphPaused && !awaitingShotAck && !_isMatchIntroCountdownActive;

                if (clockEnforced)
                {
                    _turnClockSec -= Time.deltaTime;
                    if (_turnClockSec < 0f) _turnClockSec = 0f;
                    int sec = Mathf.CeilToInt(_turnClockSec);

                    if (sec != _lastDisplayedClockSec)
                    {
                        _lastDisplayedClockSec = sec;
                        if (_hudClockText != null) _hudClockText.text = $"00:{sec:00}";
                        if (p1Active && sec >= 4 && sec <= 8)
                        {
                            _sound?.PlayTimerHeartbeat(sec, urgentSubTick: false);
                        }
                        if (p1Active && sec >= 1 && sec <= 8 && _hudToastText != null)
                        {
                            _hudToastText.text = sec <= 3 ? $"SHOOT NOW!  00:0{sec}" : $"HURRY · 00:0{sec}";
                            _hudToastText.color = sec <= 3 ? ColCrimsonSoftText : ColGold;
                        }
                    }

                    // Final 3.5 seconds on YOUR turn: urgent rapid "tick-tick-tick" every 0.5s so you immediately know to fire!
                    if (p1Active && _turnClockSec > 0.05f && _turnClockSec <= 3.5f)
                    {
                        int halfStep = Mathf.CeilToInt(_turnClockSec * 2f);
                        if (halfStep != _lastUrgentHalfTick)
                        {
                            _lastUrgentHalfTick = halfStep;
                            _sound?.PlayTimerHeartbeat(Mathf.Max(1, sec), urgentSubTick: (halfStep % 2) == 1);
                        }
                    }
                    else
                    {
                        _lastUrgentHalfTick = -1;
                    }
                }

                // Smooth Radial Avatar Ring Countdown + Live Numeric Shot-Clock Pill (dirty-throttled to avoid 60Hz uGUI mesh rebuilds)
                float durDenom = Mathf.Max(1f, _serverTurnDurationSec);
                float frac = clockEnforced ? Mathf.Clamp01(_turnClockSec / durDenom) : 1f;
                int dispSec = Mathf.Max(0, Mathf.CeilToInt(_turnClockSec));
                int urgentTier = dispSec > 8 ? 0 : (dispSec > 3 ? 1 : 2);
                bool is3P = _matchState.PlayerCount == 3;
                bool is4P = _matchState.PlayerCount == 4;
                int sRight = is3P ? ((_localSeat + 1) % 3) : -1;
                int sThird = is3P ? ((_localSeat + 2) % 3) : -1;
                int sRival1 = is4P ? ((_localSeat + 1) % 4) : -1;
                int sPartner = is4P ? ((_localSeat + 2) % 4) : -1;
                int sRival2 = is4P ? ((_localSeat + 3) % 4) : -1;
                bool p2Active = is4P ? (_matchState.ActiveSeat == sRival1) : (is3P ? (_matchState.ActiveSeat == sRight) : !p1Active);
                bool p3Active = is4P ? (_matchState.ActiveSeat == sPartner) : (is3P && _matchState.ActiveSeat == sThird);
                bool p4Active = is4P && _matchState.ActiveSeat == sRival2;
                int timerStateKey = (_matchState.ActiveSeat & 7)
                    | ((_matchState.PlayerCount & 7) << 3)
                    | (urgentTier << 6)
                    | (clockEnforced ? 256 : 0);

                if (urgentTier == 2 || timerStateKey != _lastHudTimerStateKey || Mathf.Abs(frac - _lastHudTimerFrac) >= 0.008f)
                {
                    _lastHudTimerFrac = frac;
                    bool barDirty = timerStateKey != _lastHudTimerStateKey;
                    _lastHudTimerStateKey = timerStateKey;
                    Color ringCol = dispSec > 8 ? ColEmeraldBright : dispSec > 3 ? ColGold : Color.Lerp(ColCrimson, Color.white, 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 10f)));
                    Color p2RingCol = dispSec > 8 ? ColGold : ringCol;
                    Color p3RingCol = is4P
                        ? ringCol
                        : (dispSec > 8 ? new Color(0.45f, 0.88f, 1f, 1f) : ringCol);
                    Color p4RingCol = dispSec > 8 ? ColGold : ringCol;
                    if (_hudP1TimerRing != null)
                    {
                        float f1 = p1Active ? frac : 0f;
                        if (barDirty || p1Active) _hudP1TimerRing.fillAmount = f1;
                        if (barDirty || (p1Active && urgentTier == 2)) _hudP1TimerRing.color = ringCol;
                    }
                    if (_hudP2TimerRing != null)
                    {
                        float f2 = p2Active ? frac : 0f;
                        if (barDirty || p2Active) _hudP2TimerRing.fillAmount = f2;
                        if (barDirty || (p2Active && urgentTier == 2)) _hudP2TimerRing.color = p2RingCol;
                    }
                    if (_hudP3TimerRing != null && (is3P || is4P))
                    {
                        float f3 = p3Active ? frac : 0f;
                        if (barDirty || p3Active) _hudP3TimerRing.fillAmount = f3;
                        if (barDirty || (p3Active && urgentTier == 2)) _hudP3TimerRing.color = p3RingCol;
                    }
                    if (_hudP4TimerRing != null && is4P)
                    {
                        float f4 = p4Active ? frac : 0f;
                        if (barDirty || p4Active) _hudP4TimerRing.fillAmount = f4;
                        if (barDirty || (p4Active && urgentTier == 2)) _hudP4TimerRing.color = p4RingCol;
                    }
                    if (barDirty || urgentTier == 2)
                    {
                        Color offCol = new Color(1f, 1f, 1f, 0f);
                        if (_hudP1TurnBar != null) _hudP1TurnBar.color = p1Active ? ringCol : offCol;
                        if (_hudP2TurnBar != null) _hudP2TurnBar.color = p2Active ? p2RingCol : offCol;
                        if (_hudP3TurnBar != null && (is3P || is4P)) _hudP3TurnBar.color = p3Active ? p3RingCol : offCol;
                        if (_hudP4TurnBar != null && is4P) _hudP4TurnBar.color = p4Active ? p4RingCol : offCol;
                    }
                }

                bool calloutCovering = _queenCelebrationBanner != null && _queenCelebrationBanner.activeSelf;
                bool showClockPill = !_isPassAndPlay && _matchState.Mode != CarromMode.TrickShot && !calloutCovering;
                if (_hudClockPillGo != null && _hudClockPillGo.activeSelf != showClockPill)
                {
                    _hudClockPillGo.SetActive(showClockPill);
                }
                if (!showClockPill || _isMatchIntroCountdownActive)
                {
                    _lastPillClockActive = false;
                }
                else if (_hudClockText != null)
                {
                    int stateTier = (dispSec <= 3 && clockEnforced) ? 2 : ((dispSec <= 8 && clockEnforced) ? 1 : 0);
                    string locCode = CarromLocalization.CurrentCode;
                    bool sameTeamActive = p1Active || (is4P && p3Active);
                    if (!_lastPillClockActive || dispSec != _lastPillClockSec || p1Active != _lastPillP1Active || _matchState.ActiveSeat != _lastPillActiveSeat || locCode != _lastPillLocCode)
                    {
                        _lastPillClockSec = dispSec;
                        _lastPillActiveSeat = _matchState.ActiveSeat;
                        _lastPillLocCode = locCode;
                        string turnLbl = p1Active
                            ? CarromLocalization.T("hud_your_turn")
                            : ((is3P || is4P)
                                ? ShortUpperSeatName(_matchState.ActiveSeat)
                                : CarromLocalization.T("hud_rival_turn"));
                        _hudClockText.text = $"{turnLbl}  00:{dispSec:00}";
                    }
                    bool styleChanged = !_lastPillClockActive || stateTier != _lastPillStateTier || sameTeamActive != _lastPillP1Active;
                    _lastPillClockActive = true;
                    _lastPillStateTier = stateTier;
                    _lastPillP1Active = sameTeamActive;

                    if (stateTier == 2)
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f);
                        _hudClockText.color = Color.Lerp(Color.white, ColGold, pulse * 0.45f);
                        if (styleChanged)
                        {
                            _hudClockPillSurface?.Configure(ColCrimson, new Color(0.54f, 0.06f, 0.14f, 1f), ColGold, new Color(0.36f, 0.03f, 0.08f, 1f), 0.48f, 0.014f, 0.06f, 0.18f, 0f);
                        }
                    }
                    else if (styleChanged && stateTier == 1)
                    {
                        _hudClockText.color = ColDarkText;
                        _hudClockPillSurface?.Configure(ColSaffronTop, ColSaffronBot, ColSaffronLip, ColSaffronLip, 0.48f, 0.014f, 0.06f, 0.20f, 0f);
                    }
                    else if (styleChanged)
                    {
                        _hudClockText.color = ColInk;
                        Color borderC = sameTeamActive ? ColEmeraldBright : ColBorderBrass;
                        _hudClockPillSurface?.Configure(ColCardTop, ColCardBot, borderC, ColBgDeep, 0.48f, 0.012f, 0.04f, 0.16f, 0f);
                    }
                }

                // Offline vs Bot turn timer auto-pass (strict single-seat alternation; cancels any stale bot coroutine!)
                if (clockEnforced && !_isOnlineMatch && _turnClockSec <= 0f)
                {
                    CancelOfflineBotTurn();
                    _turnClockSec = _serverTurnDurationSec;
                    _lastDisplayedClockSec = Mathf.CeilToInt(_turnClockSec);
                    _lastUrgentHalfTick = -1;
                    _matchState.ActiveSeat = (_matchState.ActiveSeat + 1) % _matchState.PlayerCount;
                    _matchState.TurnNumber++;
                    _tabletop3D.RestoreStrikerToPreferredBaseline(usePreferredSeatCorner: false);
                    bool nextMine = _matchState.ActiveSeat == _localSeat;
                    _tabletop3D.SetCanShoot(nextMine);
                    UpdateGameplayHud();
                    if (_hudToastText != null) { _hudToastText.text = ""; _hudToastText.color = ColGold; }
                    ShowMatchCalloutBanner(
                        CarromLocalization.T("hud_time_up"),
                        nextMine ? CarromLocalization.T("hud_your_turn_strike") : CarromLocalization.T("hud_opponent_turn"),
                        CalloutStyle.CrimsonFoul,
                        2.0f);
                    if (!nextMine) ScheduleOfflineBotTurn(0.55f);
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
                    if (_vsRadarImg1 != null) _vsRadarImg1.color = new Color(ColGold.r, ColGold.g, ColGold.b, (1f - t1) * 0.45f);
                }
                if (_vsRadarRing2 != null)
                {
                    float t2 = Mathf.Repeat(_vsSearchElapsed * 0.72f + 0.5f, 1f);
                    float s2 = Mathf.Lerp(0.65f, 1.55f, t2);
                    _vsRadarRing2.localScale = new Vector3(s2, s2, 1f);
                    if (_vsRadarImg2 != null) _vsRadarImg2.color = new Color(ColEmeraldBright.r, ColEmeraldBright.g, ColEmeraldBright.b, (1f - t2) * 0.42f);
                }
                if (_vsSearchTimerText != null)
                {
                    int tenth = Mathf.FloorToInt(_vsSearchElapsed * 10f);
                    if (tenth != _lastVsTimerTenth)
                    {
                        _lastVsTimerTenth = tenth;
                        int eloBand = 80 + Mathf.Min(240, Mathf.FloorToInt(_vsSearchElapsed * 35f));
                        _vsSearchTimerText.text = $"{CarromLocalization.Tf("vs_searching_fmt", _vsSearchElapsed.ToString("0.0"))} · +/-{eloBand} {CarromLocalization.T("elo_short")}";
                    }
                }
                _vsReelTickTimer += Time.unscaledDeltaTime;
                if (_vsReelTickTimer >= 0.14f)
                {
                    _vsReelTickTimer = 0f;
                    _vsReelIndex = (_vsReelIndex + 1) % VsReelNames.Length;
                    Sprite reelPortrait = LoadCharacterPortrait(1 + (_vsReelIndex % 3));
                    if (_vsP2ReelImg != null) _vsP2ReelImg.sprite = reelPortrait ?? CarromAvatarLoader.GetDefaultCircularCrest(_vsReelIndex);
                    if (_vsPlayer2Text != null) _vsPlayer2Text.text = VsReelNames[_vsReelIndex];
                    if (_vsP2Init != null) _vsP2Init.gameObject.SetActive(reelPortrait == null);
                    _sound?.PlayMatchmakingTick();
                }

                if (_pendingAutoQueueOnConnect)
                {
                    if (_ws != null && _ws.IsConnected && !string.IsNullOrEmpty(_pendingVsClubId))
                    {
                        _pendingAutoQueueOnConnect = false;
                        _pendingQueueConnectStartedAt = -1f;
                        if (_vsStatusText != null) _vsStatusText.text = CarromLocalization.T("vs_fair_rules");
                        _ws.SendJson($"{{\"type\":\"JOIN_QUEUE\",\"mode\":\"{_pendingVsModeWire}\",\"playerCount\":{_selectedPlayerCount},\"clubId\":\"{_pendingVsClubId}\",\"allowBotFallback\":true}}");
                    }
                    else if (_cloudAccountRequiresSignIn && (_aws == null || !_aws.IsOnlineAuthenticated))
                    {
                        _pendingAutoQueueOnConnect = false;
                        _pendingQueueConnectStartedAt = -1f;
                        _vsIsPublicSearch = false;
                        ShowScreen("tour");
                        ShowTourStatus(CarromLocalization.T("toast_cloud_requires_signin"), isError: true);
                        _sound?.PlayFoul();
                    }
                    else if (_pendingQueueConnectStartedAt > 0f && (Time.unscaledTime - _pendingQueueConnectStartedAt) >= PendingWsConnectTimeoutSec)
                    {
                        _pendingAutoQueueOnConnect = false;
                        _pendingQueueConnectStartedAt = -1f;
                        _vsIsPublicSearch = false;
                        ShowScreen("tour");
                        ShowTourStatus(CarromLocalization.T("tour_connect_failed"), isError: true);
                        _sound?.PlayFoul();
                    }
                }
            }

            if (_tourStatusBanner != null && _tourStatusBanner.activeSelf &&
                _tourStatusHideAtUnscaledTime > 0f && Time.unscaledTime >= _tourStatusHideAtUnscaledTime)
            {
                _tourStatusBanner.SetActive(false);
                _tourStatusHideAtUnscaledTime = -1f;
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

            if (_privateRoomModal != null && _privateRoomModal.activeSelf)
            {
                if (_pendingPrivateAction != 0)
                {
                    if (_ws != null && _ws.IsConnected)
                    {
                        DispatchPendingPrivateAction();
                    }
                    else if (_pendingPrivateStartedAt > 0f && (Time.unscaledTime - _pendingPrivateStartedAt) >= PendingWsConnectTimeoutSec)
                    {
                        _pendingPrivateAction = 0;
                        _pendingPrivateStartedAt = -1f;
                        SetPrivateModalStatus(CarromLocalization.T("tour_connect_failed"), isError: true);
                        _sound?.PlayFoul();
                    }
                }
                UpdatePrivateModalKeyboardLift(instant: false);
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
            if (_aws == null || _isAuthenticatingSilently) return;
            _isAuthenticatingSilently = true;
            _aws.SetStoredSessionTokens(_save.accessToken, _save.refreshToken);

            // Always fetch public OAuth config early so even unauthenticated/OAuth-locked devices have live client IDs.
            if (_oauthConfig == null)
            {
                _aws.FetchOAuthConfig(cfg => { if (cfg != null) _oauthConfig = cfg; });
            }

            Action<CarromAuthResponseDto> onAuthenticated = auth =>
            {
                _isAuthenticatingSilently = false;
                _save.accessToken = auth.accessToken;
                if (!string.IsNullOrEmpty(auth.refreshToken)) _save.refreshToken = auth.refreshToken;
                ApplyServerPlayerDto(auth.player);
                if (_ws != null && !_ws.IsConnected) _ws.Connect(_aws.GetWebSocketUrl());
                ShowLobbyToast(CarromLocalization.T("vs_fair_rules"));
                RefreshClubLiveCountsFromServer();

                // Fetch live server OAuth config quietly in background — NEVER auto-open any Google/Account or Daily Streak popup!
                _cloudAccountRequiresSignIn = false;
                _aws.FetchOAuthConfig(cfg => { if (cfg != null) _oauthConfig = cfg; });
            };

            Action runGuestAuth = () =>
            {
                _aws.AuthenticateGuest(
                    _save.deviceKey,
                    _save.displayName,
                    _save.countryCode,
                    onAuthenticated,
                    err =>
                    {
                        _isAuthenticatingSilently = false;
                        if (!string.IsNullOrEmpty(err) && err.IndexOf("ACCOUNT_REQUIRES_OAUTH", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            _cloudAccountRequiresSignIn = true;
                            RefreshAllHudLabels();
                            RefreshSettingsModalUi();
                            ShowLobbyToast(CarromLocalization.T("toast_cloud_requires_signin"));
                            return;
                        }
                        ShowLobbyToast(CarromLocalization.T("toast_offline_mode"));
                    });
            };

            if (!string.IsNullOrEmpty(_save.refreshToken))
            {
                _aws.RefreshSession(_save.refreshToken, onAuthenticated, _ =>
                {
                    _save.refreshToken = "";
                    _save.accessToken = "";
                    _aws.ClearSessionTokens();
                    CarromSaveStore.Save(_save);
                    runGuestAuth();
                });
            }
            else
            {
                runGuestAuth();
            }
        }

        private void RefreshClubLiveCountsFromServer()
        {
            if (_aws == null) return;
            _aws.FetchClubLiveCounts(res =>
            {
                if (res?.clubs == null) return;
                for (int i = 0; i < CityClubs.Length && i < _clubLiveCountsCache.Length; i++)
                {
                    int liveCount = 0;
                    for (int j = 0; j < res.clubs.Length; j++)
                    {
                        if (string.Equals(res.clubs[j].id, CityClubs[i].Id, StringComparison.OrdinalIgnoreCase))
                        {
                            liveCount = res.clubs[j].activePlayers;
                            break;
                        }
                    }
                    _clubLiveCountsCache[i] = liveCount;
                }
                RefreshTourCards();
            }, _ => { });
        }

        private bool _recoveringWsSession = false;

        private void RecoverSessionAndReconnectWs(bool forceTokenRefresh = false)
        {
            if (_aws == null || _ws == null) return;
            if (!forceTokenRefresh && _aws.IsOnlineAuthenticated)
            {
                if (!_ws.IsConnected && !_ws.IsConnecting)
                {
                    _ws.Connect(_aws.GetWebSocketUrl());
                }
                return;
            }
            if (_recoveringWsSession) return;
            if (!string.IsNullOrEmpty(_save.refreshToken))
            {
                _recoveringWsSession = true;
                _aws.RefreshSession(_save.refreshToken, auth =>
                {
                    _recoveringWsSession = false;
                    _save.accessToken = auth.accessToken;
                    if (!string.IsNullOrEmpty(auth.refreshToken)) _save.refreshToken = auth.refreshToken;
                    if (auth.player != null) ApplyServerPlayerDto(auth.player);
                    else CarromSaveStore.Save(_save);
                    _cloudAccountRequiresSignIn = false;
                    if (_ws != null && !_ws.IsConnected) _ws.Connect(_aws.GetWebSocketUrl());
                }, err =>
                {
                    _recoveringWsSession = false;
                    bool invalidRefresh = !string.IsNullOrEmpty(err) &&
                        (err.Contains("401", StringComparison.Ordinal) || err.Contains("403", StringComparison.Ordinal));
                    if (invalidRefresh)
                    {
                        _save.refreshToken = "";
                        _save.accessToken = "";
                        _aws.ClearSessionTokens();
                        CarromSaveStore.Save(_save);
                        AuthenticateSilently();
                    }
                    else if (forceTokenRefresh && _aws.IsOnlineAuthenticated && _ws != null && !_ws.IsConnected && !_ws.IsConnecting)
                    {
                        _ws.Connect(_aws.GetWebSocketUrl());
                    }
                });
            }
            else
            {
                AuthenticateSilently();
            }
        }

        private void ApplyServerPlayerDto(CarromPlayerDto dto)
        {
            if (dto == null) return;
            _save.userId = dto.userId;
            _save.provider = dto.provider;
            _save.displayName = dto.displayName;
            TrySyncPushTokenToCarromApi();
            if (!string.IsNullOrEmpty(dto.avatarUrl)) _save.avatarUrl = dto.avatarUrl;
            else if (string.Equals(dto.avatarProvider, "default", StringComparison.OrdinalIgnoreCase)) _save.avatarUrl = "";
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
            _save.dailyStreakDay = dto.dailyStreakDay;
            if (!string.IsNullOrEmpty(dto.lastDailyClaimUtc)) _save.lastDailyClaimUtc = dto.lastDailyClaimUtc;
            _save.socialLinkBonusClaimed = dto.socialLinkBonusClaimed;
            if (dto.linkedProviders != null)
            {
                _save.linkedProviders = new List<string>(dto.linkedProviders);
                if (_save.linkedProviders.Count > 0)
                {
                    MarkFirstLaunchRegisterPromptSeen();
                }
            }
            if (_dailyHooks != null) _dailyHooks.State.goldenKeys = Mathf.Max(0, dto.goldenKeys);
            if (dto.dailyMissions != null && dto.dailyMissions.Length > 0) _serverMissions = dto.dailyMissions;
            if (dto.coinBucket != null && dto.coinBucket.maxCapacityCoins > 0) _serverBucket = dto.coinBucket;
            _serverFreeSpinsLeft = dto.freeSpinsRemainingToday;
            _serverAdSpinsLeft = dto.rewardedSpinsRemainingToday;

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
            if (!string.IsNullOrEmpty(_save.userId))
            {
                CarromAnalytics.SetUserId(_save.userId);
                int tierClubIdx = Mathf.Clamp(_selectedClubIndex, 0, CityClubs.Length - 1);
                CarromAnalytics.SetClubTierProperty(CityClubs[tierClubIdx].Id, _save.playerLevel);
            }
            _tabletop3D?.ApplyEquippedCosmetics(_save.equippedBoardId, _save.equippedStrikerId, _save.equippedPuckId, _save.equippedTrailId);
            RefreshAllHudLabels();
            if (_dailyStreakModal != null && _dailyStreakModal.activeSelf) RefreshDailyStreakUi();
            if (_dailyMissionsModal != null && _dailyMissionsModal.activeSelf) RebuildDailyMissionsList();
            if (_kitBagScreen != null && _kitBagScreen.activeSelf) RebuildKitBagGrid();
        }

        private void WireWebSocketHandlers()
        {
            if (_ws == null) return;
            _ws.SetUrlProvider(() => _aws != null && _aws.IsOnlineAuthenticated ? _aws.GetWebSocketUrl() : string.Empty);
            _ws.OnMessage += HandleWsMessage;
            _ws.OnAuthExpired += _ =>
            {
                if (_aws != null)
                {
                    RecoverSessionAndReconnectWs(forceTokenRefresh: true);
                }
            };
            _ws.OnConnected += () =>
            {
                if (_tourStatusBanner != null && _tourScreen != null && _tourScreen.activeSelf && !_pendingAutoQueueOnConnect)
                {
                    _tourStatusBanner.SetActive(false);
                    _tourStatusHideAtUnscaledTime = -1f;
                }
                if (_activeScreenId == "play" && _isOnlineMatch && _matchState != null && !_matchState.IsFinished)
                {
                    _ws.SendRejoinRoom();
                }
                else if (!_isOnlineMatch && HasActiveWaitingRoom())
                {
                    _ws.SendRejoinRoom();
                }
                else if (_vsScreen != null && _vsScreen.activeSelf && _vsIsPublicSearch && !_vsMatchLocked && !string.IsNullOrEmpty(_pendingVsClubId))
                {
                    _pendingAutoQueueOnConnect = false;
                    _pendingQueueConnectStartedAt = -1f;
                    if (_vsStatusText != null) _vsStatusText.text = CarromLocalization.T("vs_fair_rules");
                    _ws.SendJson($"{{\"type\":\"JOIN_QUEUE\",\"mode\":\"{_pendingVsModeWire}\",\"playerCount\":{_selectedPlayerCount},\"clubId\":\"{_pendingVsClubId}\",\"allowBotFallback\":true}}");
                }
                if (_privateRoomModal != null && _privateRoomModal.activeSelf)
                {
                    if (_pendingPrivateAction != 0)
                    {
                        DispatchPendingPrivateAction();
                    }
                    else if (!_activeRoomIsWaitingHost && string.IsNullOrEmpty(_activeRoomCode))
                    {
                        SetPrivateModalStatus(CarromLocalization.T("priv_status_hint"), isError: false);
                    }
                }
            };
            _ws.OnReconnecting += attempt =>
            {
                ShowLobbyToast($"RECONNECTING TO CLUB LOUNGE (TRY {attempt})...");
                if (_isOnlineMatch && _matchState != null && !_matchState.IsFinished)
                {
                    _tabletop3D?.SetCanShoot(false);
                    if (_hudToastText != null)
                    {
                        _hudToastText.text = $"RECONNECTING TO TABLE ({attempt})...";
                        _hudToastText.color = ColGold;
                    }
                }
            };
            _ws.OnDisconnected += _ =>
            {
                ShowLobbyToast("CONNECTION PAUSED · AUTO-RECONNECTING...");
                if (_isOnlineMatch && _matchState != null && !_matchState.IsFinished)
                {
                    _tabletop3D?.SetCanShoot(false);
                    if (_hudToastText != null)
                    {
                        _hudToastText.text = "CONNECTION PAUSED · RECONNECTING...";
                        _hudToastText.color = ColGold;
                    }
                }
            };
        }

        private void HandleWsMessage(string type, string rawJson)
        {
            if (type == "PONG") return;

            if (type == "MAINTENANCE_MODE")
            {
                var mDto = JsonUtility.FromJson<WsMaintenanceModeDto>(rawJson);
                ApplyMaintenanceModeState(mDto != null && mDto.enabled, mDto?.message);
                return;
            }

            if (type == "QUEUE_JOINED")
            {
                _pendingAutoQueueOnConnect = false;
                _pendingQueueConnectStartedAt = -1f;
                _vsQueueAcked = true;
                if (_vsStatusText != null) _vsStatusText.text = CarromLocalization.T("vs_fair_rules");
                return;
            }

            if (type == "ROOM_CREATED")
            {
                var dto = JsonUtility.FromJson<WsRoomCreatedDto>(rawJson);
                _pendingPrivateAction = 0;
                _pendingPrivateStartedAt = -1f;
                _activeRoomIsWaitingHost = true;
                _activeRoomHostUserId = dto != null && !string.IsNullOrEmpty(dto.hostUserId) ? dto.hostUserId : _save.userId;
                _selectedPrivSwapSeat = -1;
                _privateAutoStartSentForRoom = false;
                if (dto != null)
                {
                    if (dto.mode == "disc_pool") _privateMode = CarromMode.DiscPool;
                    else if (dto.mode == "freestyle") _privateMode = CarromMode.Freestyle;
                    else if (dto.mode == "classic_queen") _privateMode = CarromMode.ClassicQueen;
                }
                int wireCount = dto != null ? (dto.playerCount == 4 ? 4 : (dto.playerCount == 3 ? 3 : 2)) : ResolvePrivateWirePlayerCount(_privatePlayerPreset);
                _activeRoomWireCount = wireCount;
                _activeRoomHumanTarget = wireCount;
                _activeRoomCode = dto != null && dto.roomCode != null ? dto.roomCode : "";
                ApplyPrivateWaitingRoomSeats(dto != null ? dto.seats : null, wireCount, ensureSelfSeat0: true);
                if (_vsRoomCodeText != null) _vsRoomCodeText.text = string.IsNullOrEmpty(_activeRoomCode) ? "CAR-XXXX" : _activeRoomCode;
                SetPrivateModalStep(false);
                RefreshPrivateModalControls();
                RefreshPrivateModalRoomStateUi();
                string waitMsg = FormatPrivateWaitingStatus(_activeRoomCode, Mathf.Max(1, _activeRoomSeatedCount), _activeRoomHumanTarget);
                if (_vsStatusText != null) _vsStatusText.text = waitMsg;
                SetPrivateModalStatus(waitMsg, isError: false);
                if (_privateRoomModal != null)
                {
                    SetModalVisible(_privateRoomModal, true);
                }
            }
            else if (type == "ROOM_UPDATED")
            {
                var dto = JsonUtility.FromJson<WsRoomStateSyncDto>(rawJson);
                if (dto != null)
                {
                    if (!string.IsNullOrEmpty(dto.roomCode))
                    {
                        _activeRoomCode = dto.roomCode;
                        if (_vsRoomCodeText != null) _vsRoomCodeText.text = _activeRoomCode;
                    }
                    if (dto.mode == "disc_pool") _privateMode = CarromMode.DiscPool;
                    else if (dto.mode == "freestyle") _privateMode = CarromMode.Freestyle;
                    else if (dto.mode == "classic_queen") _privateMode = CarromMode.ClassicQueen;
                    int wireTarget = dto.playerCount == 4 ? 4 : (dto.playerCount == 3 ? 3 : 2);
                    _activeRoomWireCount = wireTarget;
                    _activeRoomHumanTarget = wireTarget;
                    _selectedPrivSwapSeat = -1;
                    ApplyPrivateWaitingRoomSeats(dto.seats, wireTarget, ensureSelfSeat0: false);
                    _activeRoomIsWaitingHost = ResolveWaitingHostStatus(
                        dto.hostUserId,
                        dto.seats,
                        _save.userId,
                        _activeRoomHostUserId,
                        out string resolvedHostId);
                    _activeRoomHostUserId = resolvedHostId;
                    if (_privateRoomModal != null && _privateRoomModal.activeSelf && _activeRoomSeatedCount > 0 && !string.IsNullOrEmpty(_activeRoomCode))
                    {
                        SetPrivateModalStep(false);
                    }
                    RefreshPrivateModalRoomStateUi();

                    if (_privateRoomModal != null && _privateRoomModal.activeSelf && _activeRoomSeatedCount > 0)
                    {
                        string msg = _activeRoomSeatedCount >= wireTarget
                            ? "ALL PLAYERS JOINED · STARTING MATCH..."
                            : FormatPrivateWaitingStatus(_activeRoomCode, _activeRoomSeatedCount, wireTarget);
                        SetPrivateModalStatus(msg, isError: false);
                    }
                }
            }
            else if (type == "MATCH_STARTED")
            {
                var dto = JsonUtility.FromJson<WsMatchStartedDto>(rawJson);
                _pendingAutoQueueOnConnect = false;
                _pendingQueueConnectStartedAt = -1f;
                _pendingPrivateAction = 0;
                _pendingPrivateStartedAt = -1f;
                _activeRoomIsWaitingHost = false;
                _activeRoomHostUserId = "";
                _selectedPrivSwapSeat = -1;
                _privateAutoStartSentForRoom = false;
                _activeRoomSeatedCount = 0;
                Array.Clear(_activeRoomSeats, 0, _activeRoomSeats.Length);
                _vsQueueAcked = true;
                _isOnlineMatch = true;
                _activeRoomCode = dto.roomCode ?? "";
                _activeMatchIsPrivateFree = !string.IsNullOrEmpty(dto.roomCode) || dto.entryCoins <= 0 || string.IsNullOrEmpty(dto.clubId);
                _activeMatchClubIndex = string.IsNullOrEmpty(dto.clubId)
                    ? ResolveSafeOfflineClubIndex(_selectedClubIndex, _save.playerLevel, _save.coins)
                    : FindClubIndexById(dto.clubId);
                _pendingRemoteShots.Clear();
                _pendingAuthoritativeState = null;
                _preShotRollbackState = null;
                _inFlightShotJson = null;
                _inFlightShotTurn = -1;
                _localShotAckRetrySent = false;
                _pendingFocusResync = false;
                _pendingTurnDurationMs = 0;
                _pendingTurnRemainingMs = 0;
                _localShotInFlight = false;
                _inFlightShotSeq = 0;
                _localShotAnimDoneAt = -1f;
                _lastHudTimerFrac = -1f;
                _lastHudTimerStateKey = -1;
                _shotTelemetry.Reset();
                _lastServerTurnNumber = dto.state != null ? dto.state.turnNumber : -1;
                _lastServerShotCount = dto.state != null ? dto.state.shotCount : 0;
                _pendingMatchFinishedDto = null;
                if (_matchFinishTransitionCo != null) { StopCoroutine(_matchFinishTransitionCo); _matchFinishTransitionCo = null; }
                if (_privateRoomModal != null) _privateRoomModal.SetActive(false);

                CarromMode m = dto.mode == "disc_pool" ? CarromMode.DiscPool : dto.mode == "freestyle" ? CarromMode.Freestyle : CarromMode.ClassicQueen;
                int matchPlayers = dto.playerCount == 4 ? 4 : (dto.playerCount == 3 ? 3 : 2);
                _matchState = CarromEngine.CreateStandardMatch(m, matchPlayers);
                int firstSeat = dto.state != null ? dto.state.activeSeat : dto.firstTurnSeat;
                _matchState.ActiveSeat = Math.Max(0, Math.Min(matchPlayers - 1, firstSeat));
                _localSeat = 0;
                _matchSeatNames[0] = "Player 1";
                _matchSeatNames[1] = "Player 2";
                _matchSeatNames[2] = "Player 3";
                _matchSeatNames[3] = "Player 4";
                Array.Clear(_matchSeatAvatarUrls, 0, _matchSeatAvatarUrls.Length);
                if (dto.seats != null)
                {
                    for (int i = 0; i < dto.seats.Length; i++)
                    {
                        var st = dto.seats[i];
                        if (st == null) continue;
                        if (st.userId == _save.userId) _localSeat = st.seat;
                        if (st.seat >= 0 && st.seat < 4)
                        {
                            if (!string.IsNullOrEmpty(st.displayName))
                                _matchSeatNames[st.seat] = st.displayName;
                            else if (st.userId == _save.userId && !string.IsNullOrWhiteSpace(_save.displayName))
                                _matchSeatNames[st.seat] = _save.displayName.Trim();
                            _matchSeatAvatarUrls[st.seat] = !string.IsNullOrEmpty(st.avatarUrl)
                                ? st.avatarUrl
                                : (st.userId == _save.userId ? _save.avatarUrl : "");
                        }
                    }
                }
                if (dto.turnDurationMs > 0) _serverTurnDurationSec = Mathf.Clamp(dto.turnDurationMs / 1000f, 5f, 60f);
                string rivalName = matchPlayers == 4
                    ? _matchSeatNames[(_localSeat + 1) % 4]
                    : (matchPlayers == 3
                        ? _matchSeatNames[(_localSeat + 1) % 3]
                        : _matchSeatNames[(_localSeat + 1) % 2]);
                string boardId = CityClubs[_activeMatchClubIndex].BoardId;
                if (_vsScreen != null && _vsScreen.activeSelf && _vsIsPublicSearch)
                {
                    if (_vsLockLaunchCo != null) StopCoroutine(_vsLockLaunchCo);
                    _vsLockLaunchCo = StartCoroutine(LaunchLockedVsMatchRoutine(_save.displayName, rivalName, boardId));
                }
                else
                {
                    StartGameplayView(_save.displayName, rivalName, boardId);
                }
                SyncClockFromServerTiming(dto.turnDurationMs, dto.turnRemainingMs, isMidTurnSync: false);
            }
            else if (type == "AIM_PREVIEW")
            {
                var dto = JsonUtility.FromJson<WsAimPreviewDto>(rawJson);
                if (dto != null && dto.seat != _localSeat && _tabletop3D != null && !_tabletop3D.IsAnimating && !_isMatchIntroCountdownActive)
                {
                    _tabletop3D.ShowOpponentAimPreview(dto.seat, dto.strikerSlideMicro, dto.aimDirXMicro, dto.aimDirYMicro, dto.powerMicro);
                }
            }
            else if (type == "SHOT_RESULT")
            {
                var dto = JsonUtility.FromJson<WsShotResultDto>(rawJson);
                if (_matchState == null || dto == null || dto.cmd == null) return;

                // Early opponent/bot shot arriving during the 0.95s VS match-lock or the 3-2-1 intro countdown -> queue safely until BREAK!
                if (_vsMatchLocked || _isMatchIntroCountdownActive)
                {
                    _pendingRemoteShots.Enqueue(dto);
                    return;
                }

                // Own shot ACK while Frame-0 local prediction is rolling (or just finished fast tap roll) -> reconcile authoritatively!
                bool matchesInFlight = dto.seat == _localSeat && _localShotInFlight
                    && (dto.clientShotSeq == 0 || dto.clientShotSeq == _inFlightShotSeq);
                if (matchesInFlight)
                {
                    int rttMs = Mathf.RoundToInt((Time.unscaledTime - _localShotSentAt) * 1000f);
                    _shotTelemetry.MarkAckConfirmed(_inFlightShotSeq, rttMs, _ws != null ? _ws.LastRttMs : 0);
                    _localShotInFlight = false;
                    _localShotAnimDoneAt = -1f;
                    _localShotAckRetrySent = false;
                    _inFlightShotJson = null;
                    _preShotRollbackState = null;
                    _pendingFocusResync = false;
                    _pendingAuthoritativeState = HasValidPieces(dto.state) ? dto.state : null;
                    _pendingTurnDurationMs = dto.turnDurationMs;
                    _pendingTurnRemainingMs = dto.turnRemainingMs;
                    _pendingTurnTimingReceivedAt = Time.unscaledTime;
                    if (!_tabletop3D.IsAnimating)
                    {
                        if (_pendingAuthoritativeState != null)
                        {
                            WsStateDto syncState = _pendingAuthoritativeState;
                            _pendingAuthoritativeState = null;
                            ApplyAuthoritativeServerState(syncState);
                        }
                        ApplyPendingTurnTimingIfPresent(fallbackMidTurn: true);
                        while (_pendingRemoteShots.Count > 0)
                        {
                            if (StartQueuedRemoteShot(_pendingRemoteShots.Dequeue())) break;
                        }
                    }
                    return;
                }

                // Stale/duplicate echo of our own already-applied shot -> reconcile state safely, NEVER replay own shot twice!
                if (dto.seat == _localSeat && !_localShotInFlight && HasValidPieces(dto.state) && dto.state.shotCount <= Mathf.Max(_matchState.ShotCount, _lastServerShotCount))
                {
                    if (!_tabletop3D.IsAnimating)
                    {
                        ApplyAuthoritativeServerState(dto.state);
                        SyncClockFromServerTiming(dto.turnDurationMs, dto.turnRemainingMs, isMidTurnSync: true);
                    }
                    else
                    {
                        _pendingAuthoritativeState = dto.state;
                        _pendingTurnDurationMs = dto.turnDurationMs;
                        _pendingTurnRemainingMs = dto.turnRemainingMs;
                        _pendingTurnTimingReceivedAt = Time.unscaledTime;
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
                if (dto != null && HasValidPieces(dto.state))
                {
                    _localShotInFlight = false;
                    if (ShouldAutoRejoinFromRoomStateSync(_activeScreenId, _matchState != null, dto.state.isFinished) && !string.IsNullOrEmpty(dto.mode))
                    {
                        ClearPrivateWaitingRoomState();
                        if (_privateRoomModal != null) _privateRoomModal.SetActive(false);
                        CarromMode m = dto.mode == "disc_pool" ? CarromMode.DiscPool : dto.mode == "freestyle" ? CarromMode.Freestyle : CarromMode.ClassicQueen;
                        int pCount = dto.playerCount == 4 ? 4 : (dto.playerCount == 3 ? 3 : 2);
                        _matchState = CarromEngine.CreateStandardMatch(m, pCount);
                        _isOnlineMatch = true;
                        _activeRoomCode = dto.roomCode ?? "";
                        _activeMatchIsPrivateFree = !string.IsNullOrEmpty(dto.roomCode) || string.IsNullOrEmpty(dto.clubId);
                        _activeMatchClubIndex = string.IsNullOrEmpty(dto.clubId)
                            ? ResolveSafeOfflineClubIndex(_selectedClubIndex, _save.playerLevel, _save.coins)
                            : FindClubIndexById(dto.clubId);
                        _localSeat = 0;
                        _matchSeatNames[0] = "Player 1";
                        _matchSeatNames[1] = "Player 2";
                        _matchSeatNames[2] = "Player 3";
                        _matchSeatNames[3] = "Player 4";
                        Array.Clear(_matchSeatAvatarUrls, 0, _matchSeatAvatarUrls.Length);
                        if (dto.seats != null)
                        {
                            for (int i = 0; i < dto.seats.Length; i++)
                            {
                                var st = dto.seats[i];
                                if (st == null) continue;
                                if (st.userId == _save.userId) _localSeat = st.seat;
                                if (st.seat >= 0 && st.seat < 4)
                                {
                                    if (!string.IsNullOrEmpty(st.displayName))
                                        _matchSeatNames[st.seat] = st.displayName;
                                    else if (st.userId == _save.userId && !string.IsNullOrWhiteSpace(_save.displayName))
                                        _matchSeatNames[st.seat] = _save.displayName.Trim();
                                    _matchSeatAvatarUrls[st.seat] = !string.IsNullOrEmpty(st.avatarUrl)
                                        ? st.avatarUrl
                                        : (st.userId == _save.userId ? _save.avatarUrl : "");
                                }
                            }
                        }
                        string rNameSync = pCount == 4
                            ? _matchSeatNames[(_localSeat + 1) % 4]
                            : (pCount == 3
                                ? _matchSeatNames[(_localSeat + 1) % 3]
                                : _matchSeatNames[(_localSeat + 1) % 2]);
                        StartGameplayView(_save.displayName, rNameSync, CityClubs[_activeMatchClubIndex].BoardId, runIntroCountdown: false);
                    }
                    if (_vsMatchLocked)
                    {
                        _pendingAuthoritativeState = dto.state;
                        _pendingTurnDurationMs = dto.turnDurationMs;
                        _pendingTurnRemainingMs = dto.turnRemainingMs;
                        _pendingTurnTimingReceivedAt = Time.unscaledTime;
                        return;
                    }
                    if (_matchState != null && (_activeScreenId == "play" || _activeScreenId == "vs"))
                    {
                        bool serverAdvancedShot = dto.state.shotCount > _lastServerShotCount || dto.state.turnNumber > _lastServerTurnNumber;
                        if (serverAdvancedShot)
                        {
                            if (_localShotInFlight)
                            {
                                int rttMs = Mathf.RoundToInt((Time.unscaledTime - _localShotSentAt) * 1000f);
                                _shotTelemetry.MarkAckConfirmed(_inFlightShotSeq, rttMs, _ws != null ? _ws.LastRttMs : 0);
                            }
                            _pendingRemoteShots.Clear();
                            _localShotInFlight = false;
                            _localShotAnimDoneAt = -1f;
                            _localShotAckRetrySent = false;
                            _inFlightShotJson = null;
                            _preShotRollbackState = null;
                            _pendingFocusResync = false;
                        }
                        else if (_localShotInFlight)
                        {
                            _shotTelemetry.MarkRollback(_inFlightShotSeq, "SYNC_REVERTED");
                            _localShotInFlight = false;
                            _localShotAnimDoneAt = -1f;
                            _localShotAckRetrySent = false;
                            _inFlightShotJson = null;
                            _preShotRollbackState = null;
                            _tabletop3D.CancelLiveAnimationForSync();
                            if (_hudToastText != null) { _hudToastText.text = "CONNECTION GLITCH · TABLE SYNCED"; _hudToastText.color = ColGold; }
                        }
                        if (_tabletop3D.IsAnimating && (dto.state.turnNumber > Mathf.Max(_matchState.TurnNumber, _lastServerTurnNumber) || dto.state.isFinished))
                        {
                            _tabletop3D.CancelLiveAnimationForSync();
                        }
                        if (!_tabletop3D.IsAnimating)
                        {
                            _pendingAuthoritativeState = null;
                            ApplyAuthoritativeServerState(dto.state, forceServerStrikerPos: dto.state.turnNumber > _lastServerTurnNumber);
                            SyncClockFromServerTiming(dto.turnDurationMs, dto.turnRemainingMs, isMidTurnSync: true);
                            if (dto.state.isFinished && _activeScreenId == "play" && _pendingMatchFinishedDto == null && _matchFinishTransitionCo == null)
                            {
                                _aws?.FetchCurrentPlayer(p => { if (p != null) ApplyServerPlayerDto(p); }, _ => { });
                                int lTeam = CarromEngine.GetTeamForSeat(_localSeat, _matchState.PlayerCount);
                                bool lWon = dto.state.winnerTeam == lTeam;
                                BeginBoardClearedTransition(
                                    lWon,
                                    CarromLocalization.T("hud_board_cleared"),
                                    lWon ? CarromLocalization.T("vic_victory") : CarromLocalization.T("vic_match_complete"),
                                    () => ShowVictoryPodium(lWon, _matchState.Team0Score, _matchState.Team1Score, 0, 0));
                            }
                        }
                        else
                        {
                            _pendingAuthoritativeState = dto.state;
                            _pendingTurnDurationMs = dto.turnDurationMs;
                            _pendingTurnRemainingMs = dto.turnRemainingMs;
                            _pendingTurnTimingReceivedAt = Time.unscaledTime;
                        }
                    }
                }
            }
            else if (type == "TURN_TIMEOUT")
            {
                var dto = JsonUtility.FromJson<WsTurnTimeoutDto>(rawJson);
                if (_matchState != null && dto != null && dto.state != null)
                {
                    // Guard against stale/out-of-order timeout messages arriving after a newer turn already resolved
                    if (dto.state.turnNumber <= Mathf.Max(_matchState.TurnNumber, _lastServerTurnNumber)) return;
                    CancelOfflineBotTurn();
                    _localShotInFlight = false;
                    _localShotAnimDoneAt = -1f;
                    _pendingRemoteShots.Clear();
                    _pendingAuthoritativeState = null;
                    SyncClockFromServerTiming(dto.turnDurationMs, dto.turnRemainingMs, isMidTurnSync: false);
                    _tabletop3D?.CancelLiveAnimationForSync();
                    ApplyAuthoritativeServerState(dto.state, forceServerStrikerPos: true);
                    bool myTurn = _matchState.ActiveSeat == _localSeat;
                    if (_hudToastText != null) { _hudToastText.text = ""; _hudToastText.color = ColGold; }
                    ShowMatchCalloutBanner(
                        CarromLocalization.T("hud_time_up"),
                        myTurn ? CarromLocalization.T("hud_your_turn_strike") : CarromLocalization.T("hud_opponent_turn"),
                        CalloutStyle.CrimsonFoul,
                        2.2f);
                }
            }
            else if (type == "OPPONENT_RECONNECTING")
            {
                var dto = JsonUtility.FromJson<WsReconnectDto>(rawJson);
                string who = dto != null && !string.IsNullOrEmpty(dto.displayName) ? dto.displayName.ToUpperInvariant() : _hudRivalDisplayName.ToUpperInvariant();
                int grace = dto != null && dto.graceSec > 0 ? dto.graceSec : 30;
                ShowMatchCalloutBanner($"{who} RECONNECTING...", $"WAITING UP TO {grace}s BEFORE FORFEIT", CalloutStyle.ObsidianGold, 3.0f);
            }
            else if (type == "OPPONENT_RECONNECTED")
            {
                var dto = JsonUtility.FromJson<WsReconnectDto>(rawJson);
                string who = dto != null && !string.IsNullOrEmpty(dto.displayName) ? dto.displayName.ToUpperInvariant() : _hudRivalDisplayName.ToUpperInvariant();
                ShowMatchCalloutBanner($"{who} BACK AT TABLE!", "MATCH CONTINUES", CalloutStyle.EmeraldSuccess, 2.0f);
            }
            else if (type == "SHOT_REJECTED" || type == "ERROR")
            {
                var err = JsonUtility.FromJson<WsErrorDto>(rawJson);
                if (err != null && err.code == "MAINTENANCE_MODE")
                {
                    ApplyMaintenanceModeState(true, err.message);
                    return;
                }
                if (err != null && _privateRoomModal != null && _privateRoomModal.activeSelf &&
                    (err.code == "ROOM_NOT_FOUND" || err.code == "ROOM_UNAVAILABLE" || err.code == "ROOM_FULL" || err.code == "INVALID_ROOM_CODE" || err.code == "INVALID_PAYLOAD" || err.code == "RATE_LIMITED" || err.code == "NO_BOTS_IN_3P" || err.code == "NOT_HOST" || err.code == "SEATS_OPEN" || err.code == "ROOM_EXPIRED" || err.code == "NO_ACTIVE_ROOM" || err.code == "NOT_IN_ROOM"))
                {
                    _pendingPrivateAction = 0;
                    _pendingPrivateStartedAt = -1f;
                    if (err.code == "ROOM_NOT_FOUND" || err.code == "ROOM_UNAVAILABLE" || err.code == "ROOM_EXPIRED" || err.code == "NO_ACTIVE_ROOM" || err.code == "NOT_IN_ROOM")
                    {
                        ClearPrivateWaitingRoomState();
                        SetPrivateModalView("main");
                    }
                    string pMsg = !string.IsNullOrEmpty(err.message) ? err.message.ToUpperInvariant() : err.code;
                    SetPrivateModalStatus(pMsg, isError: true);
                    _sound?.PlayFoul();
                    return;
                }
                if (err != null && (err.code == "CLUB_LEVEL_LOCKED" || err.code == "INSUFFICIENT_COINS" || err.code == "RATE_LIMITED"))
                {
                    _pendingAutoQueueOnConnect = false;
                    _pendingQueueConnectStartedAt = -1f;
                    _localShotInFlight = false;
                    _vsIsPublicSearch = false;
                    if (err.requiredCoins > 0)
                    {
                        _save.coins = Mathf.Max(0, err.currentCoins);
                        CarromSaveStore.Save(_save);
                    }
                    RefreshAllHudLabels();
                    _aws?.FetchCurrentPlayer(dto =>
                    {
                        if (dto != null) ApplyServerPlayerDto(dto);
                    }, _ => { });
                    if (_vsScreen != null && _vsScreen.activeSelf) ShowScreen("tour");
                    string msg = !string.IsNullOrEmpty(err.message) ? err.message.ToUpperInvariant() : err.code;
                    ShowLobbyToast(msg);
                    if (_hudToastText != null) _hudToastText.text = msg;
                    if (err.code == "INSUFFICIENT_COINS" && err.requiredCoins > 0)
                    {
                        OpenCoinRescueModal($"NEED {err.requiredCoins:N0} COINS TO ENTER THIS TABLE");
                    }
                    return;
                }

                if (err != null && _isOnlineMatch && (_activeScreenId == "play" || _activeScreenId == "vs") &&
                    (err.code == "ROOM_EXPIRED" || err.code == "ROOM_NOT_FOUND"))
                {
                    _localShotInFlight = false;
                    _localShotAnimDoneAt = -1f;
                    _pendingRemoteShots.Clear();
                    _pendingAuthoritativeState = null;
                    _isOnlineMatch = false;
                    _matchState = null;
                    _vsMatchLocked = false;
                    _vsIsPublicSearch = false;
                    _tabletop3D?.CancelLiveAnimationForSync();
                    ShowScreen("tour");
                    ShowLobbyToast("TABLE SESSION ENDED · RETURNED TO CLUB TOUR");
                    return;
                }

                bool isShotFailure = CarromShotSyncPolicy.ShouldRollbackOnServerError(type, err != null ? err.code : null);

                if (isShotFailure && _matchState != null)
                {
                    bool staleSeq = err != null && err.clientShotSeq > 0 && _inFlightShotSeq > 0 && err.clientShotSeq != _inFlightShotSeq;
                    if (staleSeq) return;

                    bool wasInFlight = _localShotInFlight;
                    _shotTelemetry.MarkRollback(_inFlightShotSeq, err != null && !string.IsNullOrEmpty(err.code) ? err.code : type);
                    _localShotInFlight = false;
                    _localShotAnimDoneAt = -1f;
                    _localShotAckRetrySent = false;
                    _inFlightShotJson = null;
                    _pendingFocusResync = false;
                    _pendingAuthoritativeState = null;
                    _pendingTurnDurationMs = 0;
                    _pendingTurnRemainingMs = 0;

                    if (wasInFlight || _tabletop3D.IsAnimating)
                    {
                        _tabletop3D?.CancelLiveAnimationForSync();
                    }

                    if (err != null && HasValidPieces(err.state))
                    {
                        _preShotRollbackState = null;
                        ApplyAuthoritativeServerState(err.state, forceServerStrikerPos: true);
                        SyncClockFromServerTiming(err.turnDurationMs, err.turnRemainingMs, isMidTurnSync: true);
                    }
                    else if (_preShotRollbackState != null)
                    {
                        _matchState.CopyFrom(_preShotRollbackState);
                        _preShotRollbackState = null;
                        _tabletop3D?.SyncVisualPositionsFromState(animateStrikerGlide: false);
                        _tabletop3D?.SetCanShoot(_matchState.ActiveSeat == _localSeat);
                        _ws?.SendJson("{\"type\":\"SYNC_ROOM_STATE\"}");
                    }
                    else
                    {
                        _tabletop3D?.SetCanShoot(_matchState.ActiveSeat == _localSeat);
                        _ws?.SendJson("{\"type\":\"SYNC_ROOM_STATE\"}");
                    }

                    if (_hudToastText != null)
                    {
                        _hudToastText.text = "RE-SYNCING TABLE...";
                        _hudToastText.color = ColGold;
                    }
                }
            }
            else if (type == "EMOTE")
            {
                var dto = JsonUtility.FromJson<WsEmoteDto>(rawJson);
                if (_hudToastText != null && dto != null) _hudToastText.text = $"SEAT {dto.seat + 1}: {dto.emote.ToUpperInvariant()}";
            }
            else if (type == "CHAT_MESSAGE" || type == "CHAT_BROADCAST" || type == "SOCIAL_CHAT")
            {
                var dto = JsonUtility.FromJson<WsSocialChatInboundDto>(rawJson);
                if (dto != null && dto.seat != _localSeat)
                {
                    string msgTxt = !string.IsNullOrEmpty(dto.body) ? dto.body : (dto.text ?? "");
                    string kindStr = !string.IsNullOrEmpty(dto.kind) ? dto.kind : (dto.isQuick ? "quick" : "chat");
                    _socialHud?.ReceiveRemoteChat(dto.senderId ?? $"seat_{dto.seat}", dto.senderName ?? _hudRivalDisplayName, msgTxt, kindStr);
                }
            }
            else if (type == "AUDIO_MEME" || type == "SOCIAL_AUDIO_MEME")
            {
                var dto = JsonUtility.FromJson<WsSocialAudioInboundDto>(rawJson);
                if (dto != null && dto.seat != _localSeat)
                {
                    _sound?.PlayVoiceMeme(dto.clipId);
                    string lbl = !string.IsNullOrEmpty(dto.caption) ? dto.caption : (!string.IsNullOrEmpty(dto.label) ? dto.label : (dto.clipId ?? "Club Audio"));
                    _socialHud?.ReceiveRemoteAudioMeme(dto.senderId ?? $"seat_{dto.seat}", dto.senderName ?? _hudRivalDisplayName, lbl);
                }
            }
            else if (type == "GIFT_THROW" || type == "SOCIAL_GIFT_THROW")
            {
                var dto = JsonUtility.FromJson<WsSocialGiftInboundDto>(rawJson);
                if (dto != null && dto.seat != _localSeat)
                {
                    _sound?.PlayChestSparkle();
                    _socialHud?.ReceiveRemoteGift(dto.senderId ?? $"seat_{dto.seat}", dto.senderName ?? _hudRivalDisplayName, dto.label ?? dto.giftId ?? "Cutting Chai");
                }
            }
            else if (type == "MATCH_FINISHED")
            {
                var dto = JsonUtility.FromJson<WsMatchFinishedDto>(rawJson);
                if (dto != null)
                {
                    if (!ShouldAcceptOnlineMatchFinished(_activeScreenId, _isOnlineMatch, _matchState != null, dto.matchId, _lastDismissedOnlineMatchId))
                    {
                        if (dto.player != null) ApplyServerPlayerDto(dto.player);
                        return;
                    }
                    _lastOnlineMatchId = dto.matchId ?? "";
                    if (_matchState.PlayerCount == 3)
                    {
                        _matchState.Team2Score = dto.team2Score;
                    }
                    int localTeam = CarromEngine.GetTeamForSeat(_localSeat, _matchState.PlayerCount);
                    bool won = dto.winnerTeam == localTeam;
                    if (dto.player != null)
                    {
                        ApplyServerPlayerDto(dto.player);
                    }
                    else if (won && !dto.antiFarmSuppressed && _dailyHooks != null)
                    {
                        _dailyHooks.AwardOnlineMatchGoldenKey(out _);
                        CarromSaveStore.Save(_save);
                    }
                    int serverCoins = dto.coinsAwarded > 0
                        ? dto.coinsAwarded
                        : (won && !dto.antiFarmSuppressed ? (_activeMatchIsPrivateFree ? 0 : (dto.prizeCoins > 0 ? dto.prizeCoins : CityClubs[_activeMatchClubIndex].PrizeCoins)) : 0);
                    int serverElo = dto.eloDelta != 0
                        ? dto.eloDelta
                        : (dto.antiFarmSuppressed || !dto.isRanked ? 0 : (won ? 24 : -18));

                    // Never rip the player away mid-shot or during VS lock countdown: settle briskly, then celebrate.
                    if (_vsMatchLocked || (_tabletop3D != null && (_tabletop3D.IsAnimating || _pendingRemoteShots.Count > 0)))
                    {
                        _pendingMatchFinishedDto = dto;
                        _pendingFinishWon = won;
                        _pendingFinishCoins = serverCoins;
                        _pendingFinishElo = serverElo;
                        if (_tabletop3D != null && _tabletop3D.IsAnimating) _tabletop3D.AccelerateTailForConfirmedFinish();
                        return;
                    }
                    BeginOnlineFinishTransition(dto, won, serverCoins, serverElo);
                }
            }
            else if (type == "REMATCH_INVITE")
            {
                var dto = JsonUtility.FromJson<WsRematchInviteDto>(rawJson);
                string who = dto != null && !string.IsNullOrEmpty(dto.fromName) ? dto.fromName : _hudRivalDisplayName;
                if (_rematchInviteTitle != null) _rematchInviteTitle.text = $"{who} WANTS A REMATCH!";
                SetModalVisible(_rematchInviteModal, true);
                _sound?.PlayTap();
            }
            else if (type == "REMATCH_DECLINED")
            {
                var dec = JsonUtility.FromJson<WsRematchDeclinedDto>(rawJson);
                SetModalVisible(_rematchInviteModal, false);
                if (_vicSubtitleText != null)
                {
                    _vicSubtitleText.text = dec != null && dec.reason == "INSUFFICIENT_COINS"
                        ? "INSUFFICIENT COINS FOR THIS CLUB REMATCH · START A NEW TABLE!"
                        : "RIVAL DECLINED REMATCH · START A NEW TABLE!";
                }
                if (_vicRematchBtnTitle != null) _vicRematchBtnTitle.text = "FIND NEW MATCH";
                _opponentLeftVictory = true;
            }
            else if (type == "OPPONENT_LEFT")
            {
                var leftDto = JsonUtility.FromJson<WsReconnectDto>(rawJson);
                if (_privateRoomModal != null && _privateRoomModal.activeSelf && HasActiveWaitingRoom() && !_isOnlineMatch)
                {
                    string leftWho = leftDto != null && !string.IsNullOrEmpty(leftDto.displayName)
                        ? leftDto.displayName.ToUpperInvariant()
                        : "FRIEND";
                    SetPrivateModalStatus($"{leftWho} LEFT · SEAT OPEN FOR ANOTHER PLAYER", isError: false);
                    return;
                }
                SetModalVisible(_rematchInviteModal, false);
                _opponentLeftVictory = true;
                if (_vicSubtitleText != null) _vicSubtitleText.text = "OPPONENT LEFT TABLE · FIND NEW MATCH NOW";
                if (_vicRematchBtnTitle != null) _vicRematchBtnTitle.text = "FIND NEW MATCH";
                if (_matchState != null && _matchState.PlayerCount == 3 && !_matchState.IsFinished && _activeScreenId == "play")
                {
                    string who = leftDto != null && !string.IsNullOrEmpty(leftDto.displayName)
                        ? leftDto.displayName.ToUpperInvariant()
                        : "PLAYER";
                    ShowMatchCalloutBanner($"{who} LEFT TABLE", "REMAINING PLAYERS CONTINUE", CalloutStyle.ObsidianGold, 2.5f);
                }
                else if (_hudToastText != null)
                {
                    _hudToastText.text = "OPPONENT LEFT TABLE";
                }
            }
        }

        private static bool HasValidPieces(WsStateDto state)
        {
            return state != null && state.pieces != null && state.pieces.Length > 0;
        }

        private void ApplyPendingTurnTimingIfPresent(bool fallbackMidTurn)
        {
            if (_pendingTurnDurationMs <= 0 && _pendingTurnRemainingMs <= 0) return;
            int durMs = _pendingTurnDurationMs;
            int remMs = _pendingTurnRemainingMs;
            float elapsedMs = Mathf.Max(0f, (Time.unscaledTime - _pendingTurnTimingReceivedAt) * 1000f);
            _pendingTurnDurationMs = 0;
            _pendingTurnRemainingMs = 0;

            int adjustedRemMs = remMs > 0 ? Mathf.Max(1000, remMs - Mathf.RoundToInt(elapsedMs)) : 0;
            SyncClockFromServerTiming(durMs, adjustedRemMs, isMidTurnSync: fallbackMidTurn && adjustedRemMs > 0);
        }

        private bool StartQueuedRemoteShot(WsShotResultDto dto)
        {
            if (_matchState == null || dto == null || dto.cmd == null) return false;
            _pendingAuthoritativeState = HasValidPieces(dto.state) ? dto.state : null;
            _pendingTurnDurationMs = dto.turnDurationMs;
            _pendingTurnRemainingMs = dto.turnRemainingMs;
            _pendingTurnTimingReceivedAt = Time.unscaledTime;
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
            if (rej == ShotRejectReason.None)
            {
                if (_pendingMatchFinishedDto != null)
                {
                    _tabletop3D.AccelerateTailForConfirmedFinish();
                }
                return true;
            }
            if (_pendingAuthoritativeState != null)
            {
                // Fallback direct state reconciliation so match can NEVER freeze!
                ApplyAuthoritativeServerState(_pendingAuthoritativeState, forceServerStrikerPos: true);
                _pendingAuthoritativeState = null;
                ApplyPendingTurnTimingIfPresent(fallbackMidTurn: true);
            }
            return false;
        }

        private void ApplyAuthoritativeServerState(WsStateDto s, bool forceServerStrikerPos = false)
        {
            if (_matchState == null || s == null) return;
            int prevTurn = _matchState.TurnNumber;
            int prevSeat = _matchState.ActiveSeat;
            bool wasMySameTurn = !forceServerStrikerPos && prevSeat == _localSeat && s.activeSeat == _localSeat && prevTurn == s.turnNumber && !s.isFinished;

            _lastServerTurnNumber = Mathf.Max(_lastServerTurnNumber, s.turnNumber);
            _lastServerShotCount = Mathf.Max(_lastServerShotCount, s.shotCount);
            _matchState.ActiveSeat = s.activeSeat;
            _matchState.TurnNumber = s.turnNumber;
            _matchState.ShotCount = s.shotCount;
            _matchState.QueenState = (QueenState)s.queenState;
            _matchState.Team0Score = s.team0Score;
            _matchState.Team1Score = s.team1Score;
            _matchState.Team2Score = s.team2Score;
            _matchState.EliminatedMask = s.eliminatedMask;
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
                            // Preserve the player's current striker slide when syncing the SAME local turn (prevents unexpected auto-jump!)
                            if (wasMySameTurn && _matchState.Pieces[j].Kind == PieceKind.Striker)
                            {
                                _matchState.Pieces[j].Pocketed = false;
                                break;
                            }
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
            bool myTurn = _matchState.ActiveSeat == _localSeat && !_matchState.IsFinished;
            if (wasMySameTurn)
            {
                _tabletop3D.SyncVisualPositionsFromState(animateStrikerGlide: false);
            }
            else if (myTurn)
            {
                // Cleanly place striker ONCE on preferred clear baseline (NEVER glide to center then teleport away!)
                _tabletop3D.RestoreStrikerToPreferredBaseline(usePreferredSeatCorner: true);
            }
            else
            {
                _tabletop3D.SyncVisualPositionsFromState(animateStrikerGlide: true);
            }
            _tabletop3D.SetCanShoot(myTurn && !_isMatchIntroCountdownActive);
            if (prevTurn != s.turnNumber || prevSeat != s.activeSeat)
            {
                _turnClockSec = _serverTurnDurationSec;
                _lastDisplayedClockSec = Mathf.CeilToInt(_serverTurnDurationSec);
                _lastUrgentHalfTick = -1;
            }
            UpdateGameplayHud();
        }

        private IEnumerator LaunchLockedVsMatchRoutine(string p1, string p2, string boardId)
        {
            _vsMatchLocked = true;
            _sound?.PlayMatchLocked();
            if (_vsPlayer2Text != null) _vsPlayer2Text.text = p2;
            if (_vsP2Init != null) _vsP2Init.text = ExtractMonogram(p2, "RV");
            if (_vsP2MetaText != null) _vsP2MetaText.text = "MATCH LOCKED · LIVE TABLE";
            if (_vsSearchTimerText != null) _vsSearchTimerText.text = "CHALLENGER LOCKED  ·  STAKING PRIZE POT!";
            Sprite lockedP2 = LoadCharacterPortrait(1 + (Mathf.Abs(p2.GetHashCode()) % 3));
            if (_vsP2ReelImg != null) _vsP2ReelImg.sprite = lockedP2 ?? CarromAvatarLoader.GetDefaultCircularCrest(Mathf.Abs(p2.GetHashCode()) % 8);
            if (_vsP2Init != null) _vsP2Init.gameObject.SetActive(lockedP2 == null);
            if (_coinFlyVfx != null && _vsPotAmountText != null)
            {
                var potRt = _vsPotAmountText.rectTransform;
                _coinFlyVfx.PlayCoinBurst(new Vector3(Screen.width * 0.25f, Screen.height * 0.68f, 0f), potRt, null, 0, 0, 8);
                _coinFlyVfx.PlayCoinBurst(new Vector3(Screen.width * 0.75f, Screen.height * 0.38f, 0f), potRt, null, 0, 0, 8);
            }
            yield return new WaitForSecondsRealtime(0.95f);
            _vsIsPublicSearch = false;
            _vsMatchLocked = false;
            _vsLockLaunchCo = null;
            StartGameplayView(p1, p2, boardId, runIntroCountdown: true, preservePendingFinish: true);
            if (_isOnlineMatch && _pendingAuthoritativeState != null)
            {
                WsStateDto syncState = _pendingAuthoritativeState;
                _pendingAuthoritativeState = null;
                ApplyAuthoritativeServerState(syncState, forceServerStrikerPos: true);
                ApplyPendingTurnTimingIfPresent(fallbackMidTurn: true);
            }
            while (_isOnlineMatch && _pendingRemoteShots.Count > 0 && !_tabletop3D.IsAnimating && !_isMatchIntroCountdownActive)
            {
                if (StartQueuedRemoteShot(_pendingRemoteShots.Dequeue())) break;
            }
            if (_isOnlineMatch && _pendingMatchFinishedDto != null && !_tabletop3D.IsAnimating && _pendingRemoteShots.Count == 0)
            {
                WsMatchFinishedDto fin = _pendingMatchFinishedDto;
                _pendingMatchFinishedDto = null;
                BeginOnlineFinishTransition(fin, _pendingFinishWon, _pendingFinishCoins, _pendingFinishElo);
            }
        }

        // ==================== MODE & CITY CLUB LAUNCHERS ====================

        private void StartSelectedCityClubMatch()
        {
            _sound?.PlayTap();
            _isPassAndPlay = false;
            _isVsBotOffline = false;
            _selectedClubIndex = Mathf.Clamp(_selectedClubIndex, 0, CityClubs.Length - 1);
            CityClubDef club = CityClubs[_selectedClubIndex];
            string modeWire = _selectedMode == CarromMode.DiscPool ? "disc_pool" : _selectedMode == CarromMode.Freestyle ? "freestyle" : "classic_queen";

            ClubGateStatus gate = EvaluateClubEligibility(_selectedClubIndex, _save.playerLevel, _save.coins, out int reqLevel, out int reqCoins);
            if (gate == ClubGateStatus.LockedLevel)
            {
                _sound?.PlayFoul();
                string lockMsg = CarromLocalization.Tf("tour_locked_toast_fmt", CarromLocalization.GetClubName(club.Id, club.Name), reqLevel);
                ShowTourStatus(lockMsg, isError: true);
                ShowLobbyToast(lockMsg);
                return;
            }
            if (gate == ClubGateStatus.InsufficientCoins)
            {
                _sound?.PlayFoul();
                OpenCoinRescueModal(CarromLocalization.Tf("rescue_need_coins_fmt", reqCoins.ToString("N0"), CarromLocalization.GetClubShortName(club.Id, club.ShortName).ToUpperInvariant()));
                return;
            }

            if (_cloudAccountRequiresSignIn && (_aws == null || !_aws.IsOnlineAuthenticated))
            {
                _resumeClubMatchAfterSignIn = true;
                _resumePrivateModalAfterSignIn = false;
                ShowTourStatus(CarromLocalization.T("toast_cloud_requires_signin"), isError: true);
                OpenSocialConnectModal();
                return;
            }

            BeginSelectedCityClubMatch(club, modeWire);
        }

        private void BeginSelectedCityClubMatch(CityClubDef club, string modeWire)
        {
            bool wsReady = _ws != null && _ws.IsConnected;
            _activeMatchClubIndex = _selectedClubIndex;
            _activeMatchIsPrivateFree = false;
            _pendingVsModeWire = modeWire;
            _pendingVsClubId = club.Id;

            _vsIsPublicSearch = true;
            _vsMatchLocked = false;
            _vsQueueAcked = false;
            _vsSearchElapsed = 0f;
            _lastVsTimerTenth = -1;
            _vsReelTickTimer = 0f;
            string vsModeStr = _selectedPlayerCount == 4
                ? CarromLocalization.T("mode_2v2")
                : (_selectedMode == CarromMode.DiscPool ? CarromLocalization.T("mode_disc_pool") : (_selectedMode == CarromMode.Freestyle ? CarromLocalization.T("mode_freestyle") : CarromLocalization.T("mode_classic")));
            if (_vsHeaderText != null) _vsHeaderText.text = $"{CarromLocalization.GetClubName(club.Id, club.Name)} · {vsModeStr.ToUpperInvariant()}";
            if (_vsPlayer1Text != null) _vsPlayer1Text.text = _save.displayName;
            if (_vsP1MetaText != null) _vsP1MetaText.text = CarromLocalization.Tf("vs_p1_meta_fmt", _save.playerLevel, _save.eloRating.ToString("N0"));
            if (_vsP1Init != null) _vsP1Init.text = ExtractMonogram(_save.displayName, "P1");
            if (_vsP1AvatarImg != null)
            {
                if (CarromAvatarLoader.IsTrustedAvatarUrl(_save.avatarUrl))
                {
                    StartCoroutine(CarromAvatarLoader.LoadCircularAvatarRoutine(_save.avatarUrl, _vsP1AvatarImg, 1, ok =>
                    {
                        if (_vsP1Init != null) _vsP1Init.gameObject.SetActive(!ok);
                    }));
                }
                else
                {
                    Sprite p1Portrait = LoadCharacterPortrait(0);
                    _vsP1AvatarImg.sprite = p1Portrait ?? CarromAvatarLoader.GetDefaultCircularCrest(1);
                    if (_vsP1Init != null) _vsP1Init.gameObject.SetActive(p1Portrait == null);
                }
            }
            if (_vsPlayer2Text != null) _vsPlayer2Text.text = CarromLocalization.T("vs_scanning");
            if (_vsP2MetaText != null) _vsP2MetaText.text = CarromLocalization.T("vs_rival_meta");
            if (_vsP2ReelImg != null) _vsP2ReelImg.sprite = LoadCharacterPortrait(1) ?? CarromAvatarLoader.GetDefaultCircularCrest(0);
            if (_vsP2Init != null) _vsP2Init.gameObject.SetActive(false);
            if (_vsPotAmountText != null) _vsPotAmountText.text = $"{club.PrizeCoins:N0}";
            if (_vsSearchTimerText != null) _vsSearchTimerText.text = CarromLocalization.Tf("vs_searching_fmt", "0.0");
            if (_vsStatusText != null)
            {
                _vsStatusText.text = wsReady
                    ? CarromLocalization.T("vs_fair_rules")
                    : CarromLocalization.T("tour_connecting_vs");
            }
            ShowScreen("vs");

            if (wsReady)
            {
                _pendingAutoQueueOnConnect = false;
                _pendingQueueConnectStartedAt = -1f;
                _ws.SendJson($"{{\"type\":\"JOIN_QUEUE\",\"mode\":\"{modeWire}\",\"playerCount\":{_selectedPlayerCount},\"clubId\":\"{club.Id}\",\"allowBotFallback\":true}}");
            }
            else
            {
                _pendingAutoQueueOnConnect = true;
                _pendingQueueConnectStartedAt = Time.unscaledTime;
                RecoverSessionAndReconnectWs(forceTokenRefresh: _aws != null && _aws.IsOnlineAuthenticated && (_ws == null || !_ws.IsConnecting));
            }
        }

        private int PickFairOfflineFirstTurnSeat(int playerCount)
        {
            if (playerCount <= 1) return 0;
            if (_lastOfflineFirstTurnSeat >= 0 && _lastOfflineFirstTurnSeat < playerCount)
            {
                _lastOfflineFirstTurnSeat = (_lastOfflineFirstTurnSeat + 1) % playerCount;
            }
            else
            {
                _lastOfflineFirstTurnSeat = UnityEngine.Random.Range(0, playerCount);
            }
            return _lastOfflineFirstTurnSeat;
        }

        private void StartOfflinePassAndPlay(int playerCount)
        {
            _sound?.PlayTap();
            SetModalVisible(_offlinePickerModal, false);
            _isOnlineMatch = false;
            _isPassAndPlay = true;
            _isVsBotOffline = false;
            _selectedPlayerCount = playerCount == 4 ? 4 : 2;
            if (_selectedPlayerCount == 4 && !_save.passPlayRotateBoard)
            {
                // Auto-enable board orbit for 4-player Pass & Play so East/West seats always strike comfortably from the bottom rail!
                _save.passPlayRotateBoard = true;
                CarromSaveStore.Save(_save);
            }
            _matchState = CarromEngine.CreateStandardMatch(_selectedMode, _selectedPlayerCount);
            int firstSeat = PickFairOfflineFirstTurnSeat(_selectedPlayerCount);
            _matchState.ActiveSeat = firstSeat;
            _localSeat = firstSeat;
            _matchSeatNames[0] = "Player 1";
            _matchSeatNames[1] = "Player 2";
            _matchSeatNames[2] = "Player 3";
            _matchSeatNames[3] = "Player 4";
            Array.Clear(_matchSeatAvatarUrls, 0, _matchSeatAvatarUrls.Length);
            _activeMatchClubIndex = ResolveSafeOfflineClubIndex(_selectedClubIndex, _save.playerLevel, _save.coins);
            _activeMatchIsPrivateFree = false;
            CityClubDef club = CityClubs[_activeMatchClubIndex];
            string p1 = _selectedPlayerCount == 4 ? "Team A (S/N)" : "Player 1 (S)";
            string p2 = _selectedPlayerCount == 4 ? "Team B (E/W)" : "Player 2 (N)";
            StartGameplayView(p1, p2, club.BoardId);
            string fallbackNotice = BuildOfflineFallbackNotice(_selectedClubIndex, _activeMatchClubIndex, _save.playerLevel, _save.coins);
            if (!string.IsNullOrEmpty(fallbackNotice))
            {
                if (_hudToastText != null) _hudToastText.text = fallbackNotice;
                ShowLobbyToast(fallbackNotice);
            }
            else if (_hudToastText != null) _hudToastText.text = "";
        }

        private void StartOfflineVsBot() => StartOfflineVsBotInternal(playTap: true);

        private void StartOfflineVsBotInternal(bool playTap)
        {
            if (playTap) _sound?.PlayTap();
            SetModalVisible(_offlinePickerModal, false);
            _isOnlineMatch = false;
            _isPassAndPlay = false;
            _isVsBotOffline = true;
            _matchState = CarromEngine.CreateStandardMatch(_selectedMode, 2);
            _localSeat = 0;
            int firstSeat = PickFairOfflineFirstTurnSeat(2);
            _matchState.ActiveSeat = firstSeat;
            OfflineFemaleBotProfile bot = CarromOfflineBotRoster.PickRandomNearElo(_save.eloRating, _lastOfflineBotIndex);
            _lastOfflineBotIndex = bot.Index;
            _activeMatchClubIndex = ResolveSafeOfflineClubIndex(_selectedClubIndex, _save.playerLevel, _save.coins);
            _activeMatchIsPrivateFree = false;
            CityClubDef club = CityClubs[_activeMatchClubIndex];
            StartGameplayView(_save.displayName, bot.DisplayName, club.BoardId);
            RefreshMatchAvatars(_save.avatarUrl, "", _save.displayName, bot.DisplayName, bot.Index);
            string botFallbackNotice = BuildOfflineFallbackNotice(_selectedClubIndex, _activeMatchClubIndex, _save.playerLevel, _save.coins);
            if (!string.IsNullOrEmpty(botFallbackNotice))
            {
                if (_hudToastText != null) _hudToastText.text = botFallbackNotice;
                ShowLobbyToast(botFallbackNotice);
            }
            else if (_hudToastText != null) _hudToastText.text = $"VS {bot.DisplayName.ToUpperInvariant()} · {bot.CityClub.ToUpperInvariant()}";
            // Coin-toss result is announced inside the 3-2-1 countdown; a bot breaking first only moves AFTER "BREAK!".
        }

        private void LaunchLobbyPlayActionWithStrictNativeAd(string placementId, Action onProceed, bool playTap = true)
        {
            if (_isStartingVsBotAfterAd) return;
            if (_adMob != null && (_adMob.IsNativeOverlayBusy || _adMob.IsBonusInterstitialBusy || _adMob.IsRewardedBusy)) return;
            if (playTap) _sound?.PlayTap();
            if (_adMob == null)
            {
                onProceed?.Invoke();
                return;
            }
            _isStartingVsBotAfterAd = true;
            // Strict Native Advanced ONLY (3 -> 2 -> 1 -> X outside NativeAdView; ZERO Interstitial fallback on iOS & Android).
            bool launched = _adMob.ShowStrictNativeAdThen(placementId, () =>
            {
                _isStartingVsBotAfterAd = false;
                onProceed?.Invoke();
            }, countdownSec: 3);
            if (!launched)
            {
                _isStartingVsBotAfterAd = false;
            }
        }

        private void LaunchOfflineVsBotWithInterstitial()
        {
            if (_isStartingVsBotAfterAd) return;
            SetModalVisible(_offlinePickerModal, false);
            LaunchLobbyPlayActionWithStrictNativeAd("interstitial_lobby_play_computer", () =>
            {
                StartOfflineVsBotInternal(playTap: false);
            });
        }

        private void CycleOfflineBotDifficulty()
        {
            _sound?.PlayTap();
            _offlineBotTier = _offlineBotTier == CarromBotTier.Casual
                ? CarromBotTier.ClubRegular
                : (_offlineBotTier == CarromBotTier.ClubRegular ? CarromBotTier.Grandmaster : CarromBotTier.Casual);
            RefreshOfflineBotTierUi();
        }

        private void RefreshOfflineBotTierUi()
        {
            string tierText = CarromLocalization.T(BotDifficultyLocKey(_offlineBotTier));
            string kickerText = CarromLocalization.T("offline_bot_level_kicker");
            if (_offlineBotTierLabel != null) _offlineBotTierLabel.text = tierText;
            if (_offlineBotTierSubLabel != null) _offlineBotTierSubLabel.text = kickerText;
        }

        private static readonly HashSet<string> PrivateInviteStopWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "JOIN", "CLUB", "PLAY", "GAME", "CODE", "ROOM", "LINK", "HTTP", "APPS", "LIVE",
            "WITH", "MINE", "FROM", "HERE", "TEST", "YOUR", "OPEN", "HOST", "COPY", "THAT",
            "THIS", "USED", "USER", "HTML", "WAIT", "FREE", "MORE", "APPS", "VIEW"
        };

        public static char ValidatePrivateCodeChar(string currentText, int charIndex, char addedChar)
        {
            if (addedChar == '\0' || addedChar == '\r' || addedChar == '\n' || addedChar == '\t')
            {
                return '\0';
            }
            if (addedChar >= 'a' && addedChar <= 'z')
            {
                return (char)(addedChar - ('a' - 'A'));
            }
            if ((addedChar >= 'A' && addedChar <= 'Z') || (addedChar >= '0' && addedChar <= '9'))
            {
                return addedChar;
            }
            // Allow URL/invite delimiters so pasting full invite links reaches ExtractPrivateCodeSuffix intact.
            if (addedChar == '-' || addedChar == ' ' || addedChar == ':' || addedChar == '/' ||
                addedChar == '?' || addedChar == '=' || addedChar == '&' || addedChar == '.' ||
                addedChar == '!' || addedChar == ',' || addedChar == '_')
            {
                return addedChar;
            }
            return '\0';
        }

        public static bool IsCleanUpperAlnumMax4(string value)
        {
            if (string.IsNullOrEmpty(value)) return true;
            if (value.Length > 4) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool ok = (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
                if (!ok) return false;
            }
            return true;
        }

        private static bool HasAsciiDigit(string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] >= '0' && value[i] <= '9') return true;
            }
            return false;
        }

        public static string ExtractPrivateCodeSuffix(string rawInput)
        {
            if (string.IsNullOrWhiteSpace(rawInput)) return "";
            string upper = rawInput.Trim().ToUpperInvariant();

            // 1. Handle pasted full code or WhatsApp invite message containing "CAR-XXXX"
            int carDashIdx = upper.IndexOf("CAR-", StringComparison.Ordinal);
            if (carDashIdx >= 0)
            {
                var sbDash = new System.Text.StringBuilder(4);
                for (int i = carDashIdx + 4; i < upper.Length && sbDash.Length < 4; i++)
                {
                    char c = upper[i];
                    if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) sbDash.Append(c);
                    else if (sbDash.Length > 0) break;
                }
                return sbDash.ToString();
            }

            // 2. Check explicit key/value URL params or prefix words ("?room=7K9P", "CODE: 7K9P", "CAR 7K9P")
            var labeledMatch = System.Text.RegularExpressions.Regex.Match(
                upper,
                @"(?:\b(?:ROOM|CODE|TABLE)\s*[:=]\s*|\bCAR\s+)([A-Z0-9]{4})\b");
            if (labeledMatch.Success)
            {
                return labeledMatch.Groups[1].Value;
            }

            // 3. Multi-token pasted invite/URL without "CAR-": inspect isolated alphanumeric tokens instead of blindly taking "JOIN"/"HTTP"
            var tokenMatches = System.Text.RegularExpressions.Regex.Matches(upper, @"[A-Z0-9]+");
            if (tokenMatches.Count > 1)
            {
                for (int i = 0; i < tokenMatches.Count; i++)
                {
                    string tok = tokenMatches[i].Value;
                    if (tok.Length == 7 && tok.StartsWith("CAR", StringComparison.Ordinal))
                    {
                        return tok.Substring(3, 4);
                    }
                }
                for (int i = tokenMatches.Count - 1; i >= 0; i--)
                {
                    string tok = tokenMatches[i].Value;
                    if (tok.Length == 4 && HasAsciiDigit(tok))
                    {
                        return tok;
                    }
                }
                for (int i = tokenMatches.Count - 1; i >= 0; i--)
                {
                    string tok = tokenMatches[i].Value;
                    if (tok.Length == 4 && !PrivateInviteStopWords.Contains(tok))
                    {
                        return tok;
                    }
                }
                return "";
            }

            // 4. Single continuous alphanumeric input ("7K9P", "CAR2", "CAR7K9P")
            string clean = tokenMatches.Count == 1 ? tokenMatches[0].Value : "";
            if (clean.Length >= 7 && clean.StartsWith("CAR", StringComparison.Ordinal))
            {
                clean = clean.Substring(3);
            }
            return clean.Length > 4 ? clean.Substring(0, 4) : clean;
        }

        public static string BuildCanonicalPrivateRoomCode(string rawInput)
        {
            string suffix = ExtractPrivateCodeSuffix(rawInput);
            return suffix.Length == 4 ? $"CAR-{suffix}" : "";
        }

        public static int ResolvePrivateWirePlayerCount(int humanPreset)
            => humanPreset == 4 ? 4 : (humanPreset == 3 ? 3 : 2);

        public static bool ShouldAutoStartPrivateRoomWithBots(bool isWaitingHost, int humanTarget, int seatedCount, int wireTargetCount)
            => false; // 3P always waits for 3 real friends (zero Bots); 4P uses explicit Start+Bot if host requests it.

        public static bool ComputePrivateStartBotsAvailability(bool isWaitingHost, int seatedCount, int wireTargetCount)
            => isWaitingHost && wireTargetCount == 4 && seatedCount >= 1 && seatedCount < 4;

        public static void ComputePrivateModalVerticalAnchors(bool keyboardActive, float keyboardHeightNormalized, out float yMin, out float yMax)
        {
            if (!keyboardActive)
            {
                yMin = 0.18f;
                yMax = 0.82f;
                return;
            }
            // Guarantee JoinInputCard & JOIN button stay safely above Android soft keyboards even when GameActivity reports area=0
            float kbNorm = keyboardHeightNormalized > 0.05f
                ? Mathf.Clamp(keyboardHeightNormalized, 0.38f, 0.56f)
                : 0.48f;
            yMin = Mathf.Clamp(kbNorm - 0.04f, 0.40f, 0.46f);
            yMax = Mathf.Min(0.985f, yMin + 0.54f);
        }

        public static int ComputeDesiredSleepTimeout(string activeScreenId, bool privateRoomModalOpen)
        {
            bool keepAwake = activeScreenId == "play" || activeScreenId == "vs" || privateRoomModalOpen;
            return keepAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }

        private void UpdateScreenWakeLock()
        {
            bool privateOpen = _privateRoomModal != null && _privateRoomModal.activeSelf;
            Screen.sleepTimeout = ComputeDesiredSleepTimeout(_activeScreenId, privateOpen);
        }

        private void SetPrivateModalStatus(string message, bool isError)
        {
            string safeMsg = message ?? "";
            if (_privateModalStatusText != null)
            {
                _privateModalStatusText.text = safeMsg;
                _privateModalStatusText.color = isError ? ColCrimsonSoftText : ColEmeraldBright;
            }
            if (_privWaitStatusText != null)
            {
                _privWaitStatusText.text = safeMsg;
                _privWaitStatusText.color = isError ? ColCrimsonSoftText : ColEmeraldBright;
            }
            if (_privSetupRuleNote != null && _privCreateSetupView != null && _privCreateSetupView.activeSelf && !string.IsNullOrEmpty(safeMsg))
            {
                _privSetupRuleNote.text = safeMsg;
                _privSetupRuleNote.color = isError ? ColCrimsonSoftText : ColGold;
            }
            if (_vsStatusText != null && !string.IsNullOrEmpty(safeMsg))
            {
                _vsStatusText.text = safeMsg;
            }
        }

        private void UpdatePrivateModalKeyboardLift(bool instant)
        {
            if (_privateModalCardRect == null) return;
            bool kbActive = _qaForcePrivateKeyboardLift ||
                            (_joinCodeInput != null && _joinCodeInput.isFocused) ||
                            TouchScreenKeyboard.visible;
            float kbNorm = 0f;
            if (TouchScreenKeyboard.visible && Screen.height > 0 && TouchScreenKeyboard.area.height > 1f)
            {
                kbNorm = TouchScreenKeyboard.area.height / Screen.height;
            }
            ComputePrivateModalVerticalAnchors(kbActive, kbNorm, out float targetYMin, out float targetYMax);

            Vector2 curMin = _privateModalCardRect.anchorMin;
            Vector2 curMax = _privateModalCardRect.anchorMax;
            if (instant)
            {
                _privateModalCardRect.anchorMin = new Vector2(curMin.x, targetYMin);
                _privateModalCardRect.anchorMax = new Vector2(curMax.x, targetYMax);
                return;
            }
            float t = 1f - Mathf.Exp(-15f * Mathf.Clamp(Time.unscaledDeltaTime, 0.004f, 0.05f));
            _privateModalCardRect.anchorMin = new Vector2(curMin.x, Mathf.Lerp(curMin.y, targetYMin, t));
            _privateModalCardRect.anchorMax = new Vector2(curMax.x, Mathf.Lerp(curMax.y, targetYMax, t));
        }

        private string ResolvePrivateModeWire()
        {
            return _privateMode == CarromMode.DiscPool
                ? "disc_pool"
                : _privateMode == CarromMode.Freestyle
                    ? "freestyle"
                    : "classic_queen";
        }

        private string DescribePrivatePresetLabel(int preset)
        {
            if (preset == 3) return "3 PLAYERS (3 FRIENDS)";
            if (preset == 4) return "4 PLAYERS (2V2 TEAMS)";
            return "2 PLAYERS (1V1 DUEL)";
        }

        private string DescribePrivateModeTitle(CarromMode m)
        {
            if (m == CarromMode.DiscPool) return CarromLocalization.T("mode_disc_pool").ToUpperInvariant();
            if (m == CarromMode.Freestyle) return CarromLocalization.T("mode_freestyle").ToUpperInvariant();
            return CarromLocalization.T("mode_classic").ToUpperInvariant();
        }

        public static string ResolvePrivateModalViewMode(bool showCreateSetup, bool hasActiveWaitingRoom)
        {
            if (showCreateSetup) return "setup";
            return hasActiveWaitingRoom ? "waiting" : "main";
        }

        public static void ComputePrivateWaitSeatAnchors(int seatIndex, int wireCount, out Vector2 anchorMin, out Vector2 anchorMax)
        {
            int idx = Mathf.Clamp(seatIndex, 0, 3);
            if (wireCount == 4)
            {
                // 2v2 Teams: Team A (Seats 0 & 2) on Left column, Team B (Seats 1 & 3) on Right column below TEAM A/B headers
                bool isRightCol = (idx % 2) == 1;
                bool isTopRow = idx < 2;
                float xMin = isRightCol ? 0.515f : 0.00f;
                float xMax = isRightCol ? 1.00f : 0.485f;
                float yMin = isTopRow ? 0.465f : 0.020f;
                float yMax = isTopRow ? 0.875f : 0.430f;
                anchorMin = new Vector2(xMin, yMin);
                anchorMax = new Vector2(xMax, yMax);
                return;
            }
            if (wireCount == 3)
            {
                int slot = Mathf.Clamp(idx, 0, 2);
                float[] yMins = { 0.68f, 0.35f, 0.02f };
                float[] yMaxs = { 0.98f, 0.65f, 0.32f };
                anchorMin = new Vector2(0.00f, yMins[slot]);
                anchorMax = new Vector2(1.00f, yMaxs[slot]);
                return;
            }
            int pair = Mathf.Clamp(idx, 0, 1);
            anchorMin = new Vector2(0.00f, pair == 0 ? 0.52f : 0.04f);
            anchorMax = new Vector2(1.00f, pair == 0 ? 0.96f : 0.48f);
        }

        public static bool CanHostDragWaitingSeat(bool isHost, int wireCount, WsSeatDto[] seats, int seatIndex)
        {
            if (!isHost || wireCount != 4 || seats == null || seatIndex < 0 || seatIndex >= 4 || seatIndex >= seats.Length)
                return false;
            var s = seats[seatIndex];
            return s != null && !s.open && !string.IsNullOrEmpty(s.userId);
        }

        public static string BuildSwapWaitingSeatsJson(int fromSeat, int toSeat)
        {
            int a = Mathf.Clamp(fromSeat, 0, 3);
            int b = Mathf.Clamp(toSeat, 0, 3);
            return $"{{\"type\":\"SWAP_WAITING_SEATS\",\"fromSeat\":{a},\"toSeat\":{b}}}";
        }

        public static bool ApplyPrivateWaitingSwapLocal(WsSeatDto[] seats, int playerCount, int fromSeat, int toSeat)
        {
            if (seats == null || playerCount != 4 || fromSeat < 0 || fromSeat >= 4 || toSeat < 0 || toSeat >= 4 || fromSeat == toSeat)
                return false;
            if (fromSeat >= seats.Length || toSeat >= seats.Length) return false;
            var a = seats[fromSeat];
            var b = seats[toSeat];
            bool aEmpty = a == null || a.open || string.IsNullOrEmpty(a.userId);
            bool bEmpty = b == null || b.open || string.IsNullOrEmpty(b.userId);
            if (aEmpty && bEmpty)
                return false;
            seats[fromSeat] = b;
            seats[toSeat] = a;
            if (a != null)
            {
                a.seat = toSeat;
                a.team = CarromEngine.GetTeamForSeat(toSeat, playerCount);
            }
            if (b != null)
            {
                b.seat = fromSeat;
                b.team = CarromEngine.GetTeamForSeat(fromSeat, playerCount);
            }
            return true;
        }

        public static bool ResolveWaitingHostStatus(
            string payloadHostUserId,
            WsSeatDto[] seats,
            string localUserId,
            string currentHostUserId,
            out string resolvedHostUserId)
        {
            if (!string.IsNullOrEmpty(payloadHostUserId))
                resolvedHostUserId = payloadHostUserId;
            else if (!string.IsNullOrEmpty(currentHostUserId))
                resolvedHostUserId = currentHostUserId;
            else if (seats != null && seats.Length > 0 && seats[0] != null && !string.IsNullOrEmpty(seats[0].userId))
                resolvedHostUserId = seats[0].userId;
            else
                resolvedHostUserId = "";
            return !string.IsNullOrEmpty(localUserId) && localUserId == resolvedHostUserId;
        }

        public static void FormatPrivateWaitSeatDisplay(
            WsSeatDto seat,
            int seatIndex,
            int wireCount,
            string localUserId,
            string roomCode,
            out bool occupied,
            out string badge,
            out string title,
            out string subtitle,
            out string tag)
        {
            FormatPrivateWaitSeatDisplay(seat, seatIndex, wireCount, localUserId, null, roomCode,
                out occupied, out badge, out title, out subtitle, out tag);
        }

        public static void FormatPrivateWaitSeatDisplay(
            WsSeatDto seat,
            int seatIndex,
            int wireCount,
            string localUserId,
            string hostUserId,
            string roomCode,
            out bool occupied,
            out string badge,
            out string title,
            out string subtitle,
            out string tag)
        {
            occupied = seat != null && !seat.open && !string.IsNullOrEmpty(seat.userId);
            if (wireCount == 4)
            {
                tag = (seatIndex % 2 == 0) ? "TEAM A" : "TEAM B";
            }
            else if (wireCount == 3)
            {
                tag = occupied ? $"SEAT {seatIndex + 1}" : "OPEN";
            }
            else
            {
                tag = occupied ? (seatIndex == 0 ? "HOST" : "RIVAL") : "OPEN";
            }

            if (occupied)
            {
                string rawName = string.IsNullOrWhiteSpace(seat.displayName) ? $"PLAYER {seatIndex + 1}" : seat.displayName.Trim().ToUpperInvariant();
                char ch = 'P';
                for (int i = 0; i < rawName.Length; i++)
                {
                    if (char.IsLetterOrDigit(rawName[i])) { ch = rawName[i]; break; }
                }
                badge = ch.ToString();
                title = rawName;
                bool isSelf = !string.IsNullOrEmpty(localUserId) && seat.userId == localUserId;
                bool isSeatHost = !string.IsNullOrEmpty(hostUserId) ? (seat.userId == hostUserId) : (seatIndex == 0);
                if (seat.isBot) subtitle = "CLUB BOT · READY";
                else if (isSeatHost && isSelf) subtitle = "YOU · HOST · READY";
                else if (isSeatHost) subtitle = "TABLE HOST · READY";
                else if (isSelf) subtitle = "YOU · JOINED";
                else subtitle = "FRIEND · JOINED";
            }
            else
            {
                badge = "?";
                title = $"SEAT {seatIndex + 1} · WAITING";
                subtitle = string.IsNullOrEmpty(roomCode) ? "WAITING FOR PLAYER..." : $"WAITING FOR FRIEND · {roomCode}";
            }
        }

        private string FormatPrivateWaitingStatus(string roomCode, int seated, int target)
        {
            string codeStr = string.IsNullOrEmpty(roomCode) ? "CAR-XXXX" : roomCode;
            int remaining = Mathf.Max(0, target - seated);
            if (remaining <= 0) return "ALL PLAYERS JOINED · STARTING MATCH...";
            if (target == 3)
            {
                string noun = remaining == 1 ? "FRIEND" : "FRIENDS";
                return $"WAITING FOR {remaining} {noun} ({seated}/3) · AUTO-STARTS AT 3/3";
            }
            if (target == 4)
            {
                return _activeRoomIsWaitingHost
                    ? CarromLocalization.Tf("priv_wait_drag_hint_fmt", seated)
                    : CarromLocalization.Tf("priv_wait_guest_4p_fmt", codeStr, seated);
            }
            return $"WAITING FOR FRIEND ({seated}/2) · SHARE {codeStr}";
        }

        private bool HasActiveWaitingRoom()
        {
            return !string.IsNullOrEmpty(_activeRoomCode) && (_activeRoomIsWaitingHost || _activeRoomSeatedCount > 0);
        }

        private void ClearPrivateWaitingRoomState()
        {
            _activeRoomIsWaitingHost = false;
            _activeRoomHostUserId = "";
            _selectedPrivSwapSeat = -1;
            CancelPrivSeatDragPreview();
            _privateAutoStartSentForRoom = false;
            _activeRoomSeatedCount = 0;
            _activeRoomCode = "";
            Array.Clear(_activeRoomSeats, 0, _activeRoomSeats.Length);
            if (_vsRoomCodeText != null) _vsRoomCodeText.text = "CAR-XXXX";
        }

        private void ApplyPrivateWaitingRoomSeats(WsSeatDto[] seats, int wireTarget, bool ensureSelfSeat0)
        {
            Array.Clear(_activeRoomSeats, 0, _activeRoomSeats.Length);
            int seated = 0;
            if (seats != null)
            {
                for (int i = 0; i < seats.Length; i++)
                {
                    var s = seats[i];
                    if (s == null || s.open || string.IsNullOrEmpty(s.userId)) continue;
                    int slot = (s.seat >= 0 && s.seat < 4) ? s.seat : i;
                    if (slot >= 0 && slot < 4)
                    {
                        _activeRoomSeats[slot] = s;
                    }
                }
            }
            if (ensureSelfSeat0 && (_activeRoomSeats[0] == null || string.IsNullOrEmpty(_activeRoomSeats[0].userId)))
            {
                _activeRoomSeats[0] = new WsSeatDto
                {
                    seat = 0,
                    team = 0,
                    userId = string.IsNullOrEmpty(_save.userId) ? "local-host" : _save.userId,
                    displayName = string.IsNullOrEmpty(_save.displayName) ? "YOU" : _save.displayName,
                    isBot = false
                };
            }
            for (int i = 0; i < Mathf.Min(4, wireTarget); i++)
            {
                if (_activeRoomSeats[i] != null && !string.IsNullOrEmpty(_activeRoomSeats[i].userId)) seated++;
            }
            _activeRoomSeatedCount = ensureSelfSeat0 ? Mathf.Max(1, seated) : seated;
        }

        private void SetPrivateModalView(string viewMode)
        {
            bool showSetup = viewMode == "setup";
            bool showWait = viewMode == "waiting";
            bool showMain = !showSetup && !showWait;
            if (_privMainView != null) _privMainView.SetActive(showMain);
            if (_privCreateSetupView != null) _privCreateSetupView.SetActive(showSetup);
            if (_privWaitingRoomView != null) _privWaitingRoomView.SetActive(showWait);
            if (_privModalTitle != null)
            {
                if (showSetup) _privModalTitle.text = CarromLocalization.T("priv_setup_title");
                else if (showWait) _privModalTitle.text = "MULTIPLAYER TABLE";
                else _privModalTitle.text = CarromLocalization.T("priv_title");
            }
            if (showSetup)
            {
                RefreshPrivateModalControls();
            }
            else if (showWait)
            {
                RefreshPrivateModalRoomStateUi();
            }
        }

        private void SetPrivateModalStep(bool showSetup)
        {
            SetPrivateModalView(ResolvePrivateModalViewMode(showSetup, HasActiveWaitingRoom()));
        }

        private void OpenPrivateCreateSetup()
        {
            _sound?.PlayTap();
            RefreshPrivateModalControls();
            SetPrivateModalView("setup");
        }

        private void ConfirmCreatePrivateRoom()
        {
            _sound?.PlayTap();
            if (HasActiveWaitingRoom() && _ws != null && _ws.IsConnected)
            {
                _ws.SendJson("{\"type\":\"LEAVE_ROOM\"}");
                ClearPrivateWaitingRoomState();
            }
            CreatePrivateRoomAction();
        }

        private void RefreshPrivateModalControls()
        {
            int[] presets = { 2, 3, 4 };
            for (int i = 0; i < 3; i++)
            {
                if (_privPlayerSurfaces[i] != null)
                {
                    bool active = _privatePlayerPreset == presets[i];
                    _privPlayerSurfaces[i].Configure(
                        active ? ColSaffronTop : new Color(0f, 0f, 0f, 0f),
                        active ? ColSaffronBot : new Color(0f, 0f, 0f, 0f),
                        active ? ColSaffronLip : Color.clear,
                        active ? ColSaffronLip : Color.clear,
                        0.22f, active ? 0.012f : 0f, active ? 0.08f : 0f, active ? 0.22f : 0f, 0f);
                }
                if (_privPlayerLabels[i] != null)
                {
                    _privPlayerLabels[i].color = _privatePlayerPreset == presets[i] ? ColDarkText : ColInkSub;
                }
            }

            CarromMode[] modes = { CarromMode.ClassicQueen, CarromMode.DiscPool, CarromMode.Freestyle };
            for (int i = 0; i < 3; i++)
            {
                if (_privModeSurfaces[i] != null)
                {
                    bool active = _privateMode == modes[i];
                    _privModeSurfaces[i].Configure(
                        active ? ColEmeraldTop : new Color(0f, 0f, 0f, 0f),
                        active ? ColEmeraldBot : new Color(0f, 0f, 0f, 0f),
                        active ? ColEmeraldLip : Color.clear,
                        active ? ColEmeraldLip : Color.clear,
                        0.24f, active ? 0.012f : 0f, active ? 0.08f : 0f, active ? 0.22f : 0f, 0f);
                }
                if (_privModeLabels[i] != null)
                {
                    _privModeLabels[i].color = _privateMode == modes[i] ? Color.white : ColInkSub;
                }
            }

            if (_privSetupRuleNote != null)
            {
                _privSetupRuleNote.color = ColGold;
                if (_privatePlayerPreset == 3)
                {
                    _privSetupRuleNote.text = "3 REAL FRIENDS · ZERO BOTS · POCKET ANY COIN · HIGHEST SCORE WINS";
                }
                else if (_privatePlayerPreset == 4)
                {
                    _privSetupRuleNote.text = $"2V2 TEAMS · PARTNERS SIT OPPOSITE · {DescribePrivateModeTitle(_privateMode)}";
                }
                else
                {
                    _privSetupRuleNote.text = $"1V1 DUEL · {DescribePrivateModeTitle(_privateMode)}";
                }
            }

            if (_privConfigSummaryText != null)
            {
                _privConfigSummaryText.text = string.IsNullOrEmpty(_activeRoomCode)
                    ? $"{DescribePrivatePresetLabel(_privatePlayerPreset)} · {DescribePrivateModeTitle(_privateMode)}"
                    : $"{DescribePrivatePresetLabel(_activeRoomWireCount)} · {DescribePrivateModeTitle(_privateMode)} · {_activeRoomSeatedCount}/{_activeRoomWireCount}";
            }
        }

        private void RefreshPrivateModalRoomStateUi()
        {
            bool showStartBot = ComputePrivateStartBotsAvailability(_activeRoomIsWaitingHost, _activeRoomSeatedCount, _activeRoomWireCount);
            if (_privCreateRoomBtnGo != null) _privCreateRoomBtnGo.SetActive(!showStartBot);
            if (_privStartBotsBtnGo != null) _privStartBotsBtnGo.SetActive(showStartBot);
            if (_privStartBotsLabel != null && showStartBot)
            {
                _privStartBotsLabel.text = CarromLocalization.Tf("priv_start_bot_fmt", _activeRoomSeatedCount, _activeRoomWireCount);
            }
            if (_privConfigSummaryText != null)
            {
                _privConfigSummaryText.text = string.IsNullOrEmpty(_activeRoomCode)
                    ? $"{DescribePrivatePresetLabel(_privatePlayerPreset)} · {DescribePrivateModeTitle(_privateMode)}"
                    : $"{DescribePrivatePresetLabel(_activeRoomWireCount)} · {DescribePrivateModeTitle(_privateMode)} · {_activeRoomSeatedCount}/{_activeRoomWireCount}";
            }

            if (_privWaitCodeText != null)
            {
                _privWaitCodeText.text = string.IsNullOrEmpty(_activeRoomCode) ? "CAR-XXXX" : _activeRoomCode;
            }
            if (_privWaitMetaText != null)
            {
                _privWaitMetaText.text = $"{_activeRoomWireCount}P MULTIPLAYER · {DescribePrivateModeTitle(_privateMode)}";
            }
            if (_privWaitCountPillText != null)
            {
                _privWaitCountPillText.text = $"{Mathf.Max(1, _activeRoomSeatedCount)}/{Mathf.Max(2, _activeRoomWireCount)} READY";
            }
            if (_privWaitStartBotsBtnGo != null) _privWaitStartBotsBtnGo.SetActive(showStartBot);
            if (_privWaitStartBotsLabel != null && showStartBot)
            {
                _privWaitStartBotsLabel.text = CarromLocalization.Tf("priv_start_bot_fmt", _activeRoomSeatedCount, _activeRoomWireCount);
            }
            if (_privWaitLeaveBtnRect != null)
            {
                _privWaitLeaveBtnRect.anchorMin = new Vector2(showStartBot ? 0.06f : 0.18f, 0.04f);
                _privWaitLeaveBtnRect.anchorMax = new Vector2(showStartBot ? 0.38f : 0.82f, 0.13f);
                _privWaitLeaveBtnRect.offsetMin = Vector2.zero;
                _privWaitLeaveBtnRect.offsetMax = Vector2.zero;
            }

            bool isFourPlayer = _activeRoomWireCount == 4;
            if (_privWaitTeamHeaderRowGo != null)
            {
                _privWaitTeamHeaderRowGo.SetActive(isFourPlayer);
                if (isFourPlayer)
                {
                    if (_privWaitTeamAHdrText != null) _privWaitTeamAHdrText.text = CarromLocalization.T("priv_wait_team_a");
                    if (_privWaitTeamBHdrText != null) _privWaitTeamBHdrText.text = CarromLocalization.T("priv_wait_team_b");
                }
            }
            for (int i = 0; i < 4; i++)
            {
                var cardRect = _privWaitSeatRects[i];
                if (cardRect == null) continue;
                bool activeSeatSlot = i < _activeRoomWireCount;
                cardRect.gameObject.SetActive(activeSeatSlot);
                if (!activeSeatSlot) continue;

                ComputePrivateWaitSeatAnchors(i, _activeRoomWireCount, out Vector2 aMin, out Vector2 aMax);
                cardRect.anchorMin = aMin;
                cardRect.anchorMax = aMax;
                cardRect.offsetMin = Vector2.zero;
                cardRect.offsetMax = Vector2.zero;

                FormatPrivateWaitSeatDisplay(_activeRoomSeats[i], i, _activeRoomWireCount, _save.userId, _activeRoomHostUserId, _activeRoomCode,
                    out bool occupied, out string badge, out string title, out string subtitle, out string tag);

                bool canDrag = CanHostDragWaitingSeat(_activeRoomIsWaitingHost, _activeRoomWireCount, _activeRoomSeats, i);
                if (_privWaitSeatGripGos[i] != null) _privWaitSeatGripGos[i].SetActive(canDrag);
                if (_privWaitSeatDraggers[i] != null)
                {
                    _privWaitSeatDraggers[i].SeatIndex = i;
                    _privWaitSeatDraggers[i].CanDrag = canDrag;
                    _privWaitSeatDraggers[i].AllowTap = _activeRoomIsWaitingHost && isFourPlayer && (canDrag || _selectedPrivSwapSeat >= 0);
                }
                if (_privWaitSeatCanvasGroups[i] != null)
                {
                    _privWaitSeatCanvasGroups[i].alpha = (_draggingPrivSeat == i) ? 0.40f : 1f;
                }

                bool isDropHighlight = (_draggingPrivSeat >= 0 && _privHoverDropSeat == i && _draggingPrivSeat != i)
                    || (_selectedPrivSwapSeat == i);
                bool isTeamA = (i % 2) == 0;

                if (_privWaitSeatSurfaces[i] != null)
                {
                    Color cardTop = isDropHighlight
                        ? ColCardWarmTop
                        : (occupied ? ColCardWarmTop : ColCardBot);
                    Color cardBot = occupied ? ColCardTop : ColBgDeep;
                    Color rimLip = isDropHighlight
                        ? ColSaffronLip
                        : (occupied ? (isFourPlayer && !isTeamA ? ColSaffronLip : ColEmeraldLip) : ColBorderBrass);
                    Color rimBorder = isDropHighlight
                        ? ColGold
                        : (occupied ? (isFourPlayer && !isTeamA ? ColGold : ColEmeraldBright) : ColBorderWarm);
                    _privWaitSeatSurfaces[i].Configure(
                        cardTop,
                        cardBot,
                        rimLip,
                        rimBorder,
                        0.18f, isDropHighlight ? 0.024f : (occupied ? 0.015f : 0.010f), 0.05f, isDropHighlight ? 0.34f : (occupied ? 0.24f : 0.08f), 0f);
                }
                if (_privWaitSeatBadgeSurfaces[i] != null)
                {
                    bool teamBBadge = isFourPlayer && !isTeamA && occupied;
                    _privWaitSeatBadgeSurfaces[i].Configure(
                        occupied ? (teamBBadge ? ColSaffronTop : ColEmeraldTop) : ColCardWarmTop,
                        occupied ? (teamBBadge ? ColSaffronBot : ColEmeraldBot) : ColBgDeep,
                        occupied ? (teamBBadge ? ColSaffronLip : ColEmeraldLip) : ColBorderBrass,
                        occupied ? (teamBBadge ? ColGold : ColEmeraldBright) : ColBorderWarm,
                        0.32f, 0.015f, 0.05f, 0.18f, 0f);
                }
                if (_privWaitSeatBadgeRects[i] != null && _privWaitSeatNameRects[i] != null &&
                    _privWaitSeatRoleRects[i] != null && _privWaitSeatTagRects[i] != null)
                {
                    if (isFourPlayer)
                    {
                        _privWaitSeatBadgeRects[i].anchorMin = new Vector2(0.05f, 0.50f);
                        _privWaitSeatBadgeRects[i].anchorMax = new Vector2(0.24f, 0.90f);
                        _privWaitSeatTagRects[i].anchorMin = new Vector2(0.27f, 0.56f);
                        _privWaitSeatTagRects[i].anchorMax = new Vector2(canDrag ? 0.79f : 0.94f, 0.86f);
                        _privWaitSeatNameRects[i].anchorMin = new Vector2(0.06f, 0.25f);
                        _privWaitSeatNameRects[i].anchorMax = new Vector2(0.94f, 0.50f);
                        _privWaitSeatRoleRects[i].anchorMin = new Vector2(0.06f, 0.05f);
                        _privWaitSeatRoleRects[i].anchorMax = new Vector2(0.94f, 0.25f);
                    }
                    else
                    {
                        _privWaitSeatBadgeRects[i].anchorMin = new Vector2(0.03f, 0.16f);
                        _privWaitSeatBadgeRects[i].anchorMax = new Vector2(0.15f, 0.84f);
                        _privWaitSeatNameRects[i].anchorMin = new Vector2(0.18f, 0.46f);
                        _privWaitSeatNameRects[i].anchorMax = new Vector2(0.70f, 0.88f);
                        _privWaitSeatRoleRects[i].anchorMin = new Vector2(0.18f, 0.12f);
                        _privWaitSeatRoleRects[i].anchorMax = new Vector2(0.70f, 0.46f);
                        _privWaitSeatTagRects[i].anchorMin = new Vector2(0.72f, 0.24f);
                        _privWaitSeatTagRects[i].anchorMax = new Vector2(0.97f, 0.76f);
                    }
                    _privWaitSeatBadgeRects[i].offsetMin = Vector2.zero; _privWaitSeatBadgeRects[i].offsetMax = Vector2.zero;
                    _privWaitSeatNameRects[i].offsetMin = Vector2.zero; _privWaitSeatNameRects[i].offsetMax = Vector2.zero;
                    _privWaitSeatRoleRects[i].offsetMin = Vector2.zero; _privWaitSeatRoleRects[i].offsetMax = Vector2.zero;
                    _privWaitSeatTagRects[i].offsetMin = Vector2.zero; _privWaitSeatTagRects[i].offsetMax = Vector2.zero;
                }
                if (_privWaitSeatBadges[i] != null)
                {
                    _privWaitSeatBadges[i].text = badge;
                    _privWaitSeatBadges[i].color = (occupied && isFourPlayer && !isTeamA) ? ColDarkText : (occupied ? Color.white : ColGold);
                }
                if (_privWaitSeatNames[i] != null)
                {
                    _privWaitSeatNames[i].text = title;
                    _privWaitSeatNames[i].color = occupied ? Color.white : ColInkSub;
                }
                if (_privWaitSeatRoles[i] != null)
                {
                    _privWaitSeatRoles[i].text = _selectedPrivSwapSeat == i ? "TAP ANOTHER SEAT TO SWAP" : subtitle;
                    _privWaitSeatRoles[i].color = _selectedPrivSwapSeat == i ? ColGold : (occupied ? (isFourPlayer && !isTeamA ? ColGold : ColEmeraldBright) : ColInkMuted);
                }
                if (_privWaitSeatTags[i] != null)
                {
                    _privWaitSeatTags[i].text = tag;
                    _privWaitSeatTags[i].color = occupied ? (isFourPlayer && isTeamA ? ColEmeraldBright : ColGold) : ColInkMuted;
                }
            }
        }

        private void CancelPrivSeatDragPreview()
        {
            _draggingPrivSeat = -1;
            _privHoverDropSeat = -1;
            if (_privWaitDragGhostRect != null) _privWaitDragGhostRect.gameObject.SetActive(false);
        }

        private int ResolveHoveredPrivSeat(Vector2 screenPos, Camera cam, int ignoreSeat)
        {
            for (int i = 0; i < 4 && i < _activeRoomWireCount; i++)
            {
                if (i == ignoreSeat || _privWaitSeatRects[i] == null || !_privWaitSeatRects[i].gameObject.activeSelf) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(_privWaitSeatRects[i], screenPos, cam))
                {
                    return i;
                }
            }
            return -1;
        }

        private void HandlePrivSeatDragBegan(int seatIndex, Vector2 screenPos, Camera cam)
        {
            if (!CanHostDragWaitingSeat(_activeRoomIsWaitingHost, _activeRoomWireCount, _activeRoomSeats, seatIndex))
                return;
            _sound?.PlayTap();
            _selectedPrivSwapSeat = -1;
            _draggingPrivSeat = seatIndex;
            _privHoverDropSeat = -1;
            if (_privWaitDragGhostRect != null && _privWaitingRoomView != null)
            {
                FormatPrivateWaitSeatDisplay(_activeRoomSeats[seatIndex], seatIndex, _activeRoomWireCount, _save.userId, _activeRoomHostUserId, _activeRoomCode,
                    out _, out string badge, out string title, out _, out string tag);
                if (_privWaitDragGhostBadge != null) _privWaitDragGhostBadge.text = badge;
                if (_privWaitDragGhostName != null) _privWaitDragGhostName.text = title;
                if (_privWaitDragGhostTag != null) _privWaitDragGhostTag.text = tag;
                _privWaitDragGhostRect.gameObject.SetActive(true);
                PositionPrivDragGhost(screenPos, cam);
            }
            RefreshPrivateModalRoomStateUi();
        }

        private void HandlePrivSeatDragMoved(int seatIndex, Vector2 screenPos, Camera cam)
        {
            if (_draggingPrivSeat != seatIndex) return;
            PositionPrivDragGhost(screenPos, cam);
            int hovered = ResolveHoveredPrivSeat(screenPos, cam, seatIndex);
            if (hovered != _privHoverDropSeat)
            {
                _privHoverDropSeat = hovered;
                RefreshPrivateModalRoomStateUi();
            }
        }

        private void HandlePrivSeatDragEnded(int seatIndex, Vector2 screenPos, Camera cam)
        {
            if (_draggingPrivSeat != seatIndex) return;
            int targetSeat = ResolveHoveredPrivSeat(screenPos, cam, seatIndex);
            CancelPrivSeatDragPreview();
            if (targetSeat >= 0 && targetSeat != seatIndex)
            {
                SendPrivateSeatSwap(seatIndex, targetSeat);
            }
            else
            {
                RefreshPrivateModalRoomStateUi();
            }
        }

        private void HandlePrivSeatClicked(int seatIndex)
        {
            if (!_activeRoomIsWaitingHost || _activeRoomWireCount != 4 || _draggingPrivSeat >= 0) return;
            if (_selectedPrivSwapSeat < 0)
            {
                if (!CanHostDragWaitingSeat(_activeRoomIsWaitingHost, _activeRoomWireCount, _activeRoomSeats, seatIndex)) return;
                _sound?.PlayTap();
                _selectedPrivSwapSeat = seatIndex;
                RefreshPrivateModalRoomStateUi();
                return;
            }
            if (_selectedPrivSwapSeat == seatIndex)
            {
                _sound?.PlayTap();
                _selectedPrivSwapSeat = -1;
                RefreshPrivateModalRoomStateUi();
                return;
            }
            int fromSeat = _selectedPrivSwapSeat;
            _selectedPrivSwapSeat = -1;
            SendPrivateSeatSwap(fromSeat, seatIndex);
        }

        private void PositionPrivDragGhost(Vector2 screenPos, Camera cam)
        {
            if (_privWaitDragGhostRect == null || _privWaitingRoomView == null) return;
            var viewRect = _privWaitingRoomView.transform as RectTransform;
            if (viewRect == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(viewRect, screenPos, cam, out Vector2 localPt))
            {
                _privWaitDragGhostRect.anchoredPosition = localPt;
            }
        }

        private void SendPrivateSeatSwap(int fromSeat, int toSeat)
        {
            if (!_activeRoomIsWaitingHost || _activeRoomWireCount != 4 || fromSeat == toSeat) return;
            if (_ws == null || !_ws.IsConnected)
            {
                SetPrivateModalStatus("RECONNECTING TO CLUB LOUNGE...", isError: true);
                _sound?.PlayFoul();
                return;
            }
            if (ApplyPrivateWaitingSwapLocal(_activeRoomSeats, _activeRoomWireCount, fromSeat, toSeat))
            {
                _sound?.PlayTap();
                RefreshPrivateModalRoomStateUi();
            }
            _ws.SendJson(BuildSwapWaitingSeatsJson(fromSeat, toSeat));
        }

        private void LeaveWaitingPrivateRoomAction()
        {
            _sound?.PlayTap();
            if (HasActiveWaitingRoom() && _ws != null && _ws.IsConnected && !_isOnlineMatch)
            {
                _ws.SendJson("{\"type\":\"LEAVE_ROOM\"}");
            }
            ClearPrivateWaitingRoomState();
            SetPrivateModalView("main");
            RefreshPrivateModalRoomStateUi();
            SetPrivateModalStatus(CarromLocalization.T("priv_status_hint"), isError: false);
        }

        private void CopyActivePrivateRoomCode()
        {
            _sound?.PlayTap();
            if (!string.IsNullOrEmpty(_activeRoomCode))
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                CarromCopyText(_activeRoomCode);
#else
                GUIUtility.systemCopyBuffer = _activeRoomCode;
#endif
                ShowLobbyToast(CarromLocalization.Tf("toast_copied_code_fmt", _activeRoomCode));
                SetPrivateModalStatus(CarromLocalization.Tf("priv_copied_status_fmt", _activeRoomCode), isError: false);
            }
            else
            {
                SetPrivateModalStatus("TAP HOST TABLE FIRST TO GENERATE A CODE", isError: true);
                _sound?.PlayFoul();
            }
        }

        private void ShareActivePrivateRoomCode()
        {
            _sound?.PlayTap();
            if (string.IsNullOrEmpty(_activeRoomCode))
            {
                SetPrivateModalStatus("TAP HOST TABLE FIRST TO INVITE A FRIEND", isError: true);
                _sound?.PlayFoul();
                return;
            }
            string code = _activeRoomCode;
            string tag = _activeRoomWireCount == 3 ? "3-Player" : _activeRoomWireCount == 4 ? "2v2 4P" : "1v1";
#if UNITY_IOS
            string inviteMsg = $"Join my Carrom Clash {tag} table! Code: {code} - https://carrom.emperorsmartsolutions.com/?room={code}";
            GUIUtility.systemCopyBuffer = inviteMsg;
#if !UNITY_EDITOR
            CarromIos_ShareText(inviteMsg);
#else
            ShowLobbyToast(CarromLocalization.Tf("toast_copied_code_fmt", code));
#endif
#else
            string inviteMsg = $"Join my Carrom Clash {tag} table! Code: {code} - https://play.google.com/store/apps/details?id=com.emperorsmartsolutions.carromclash";
            GUIUtility.systemCopyBuffer = inviteMsg;
            Application.OpenURL($"https://wa.me/?text={Uri.EscapeDataString(inviteMsg)}");
#endif
        }

        private void SelectPrivatePlayerPreset(int preset)
        {
            _sound?.PlayTap();
            _privatePlayerPreset = preset == 3 || preset == 4 ? preset : 2;
            RefreshPrivateModalControls();
        }

        private void SelectPrivateMode(CarromMode mode)
        {
            _sound?.PlayTap();
            _privateMode = mode;
            RefreshPrivateModalControls();
        }

        private void StartPrivateRoomWithBotsAction()
        {
            _sound?.PlayTap();
            if (!_activeRoomIsWaitingHost || _ws == null || !_ws.IsConnected || _activeRoomWireCount != 4)
            {
                SetPrivateModalStatus("AVAILABLE FOR 4-PLAYER TABLES ONLY", isError: true);
                _sound?.PlayFoul();
                return;
            }
            _privateAutoStartSentForRoom = true;
            SetPrivateModalStatus("FILLING OPEN SEATS WITH BOT & STARTING...", isError: false);
            _ws.SendJson("{\"type\":\"START_ROOM\",\"fillBots\":true}");
        }

        private void OpenPrivateRoomModal()
        {
            _sound?.PlayTap();
            _vsIsPublicSearch = false;
            _pendingPrivateAction = 0;
            _pendingPrivateStartedAt = -1f;
            if (!_activeRoomIsWaitingHost)
            {
                _privateMode = _selectedMode == CarromMode.TrickShot ? CarromMode.ClassicQueen : _selectedMode;
                if (_tourScreen != null && _tourScreen.activeSelf && _selectedPlayerCount == 4 && _privatePlayerPreset == 2)
                {
                    _privatePlayerPreset = 4;
                }
            }
            SetPrivateModalStep(false);
            RefreshPrivateModalControls();
            RefreshPrivateModalRoomStateUi();
            if (_vsRoomCodeText != null) _vsRoomCodeText.text = string.IsNullOrEmpty(_activeRoomCode) ? "CAR-XXXX" : _activeRoomCode;
            if (_ws != null && !_ws.IsConnected)
            {
                SetPrivateModalStatus("RECONNECTING TO CLUB LOUNGE...", isError: false);
                if (!_ws.IsConnecting)
                {
                    RecoverSessionAndReconnectWs(forceTokenRefresh: _aws != null && _aws.IsOnlineAuthenticated);
                }
            }
            else if (!string.IsNullOrEmpty(_activeRoomCode))
            {
                SetPrivateModalStatus(FormatPrivateWaitingStatus(_activeRoomCode, Mathf.Max(1, _activeRoomSeatedCount), Mathf.Max(2, _activeRoomHumanTarget)), isError: false);
            }
            else
            {
                SetPrivateModalStatus(CarromLocalization.T("priv_status_hint"), isError: false);
            }
            UpdatePrivateModalKeyboardLift(instant: true);
            SetModalVisible(_privateRoomModal, true);
        }

        private void ClosePrivateRoomModal()
        {
            _sound?.PlayTap();
            _pendingPrivateAction = 0;
            _pendingPrivateStartedAt = -1f;
            if (_joinCodeInput != null)
            {
                if (_joinCodeInput.isFocused) _joinCodeInput.DeactivateInputField();
                _isSanitizingJoinInput = true;
                _joinCodeInput.SetTextWithoutNotify("");
                _isSanitizingJoinInput = false;
            }
            if ((_activeRoomIsWaitingHost || _activeRoomSeatedCount > 0) && _ws != null && _ws.IsConnected && !_isOnlineMatch)
            {
                _ws.SendJson("{\"type\":\"LEAVE_ROOM\"}");
            }
            ClearPrivateWaitingRoomState();
            RefreshPrivateModalRoomStateUi();
            SetModalVisible(_privateRoomModal, false);
        }

        private void DispatchPendingPrivateAction()
        {
            int pending = _pendingPrivateAction;
            string joinCode = _pendingPrivateJoinCode;
            _pendingPrivateAction = 0;
            _pendingPrivateStartedAt = -1f;
            if (_ws == null || !_ws.IsConnected) return;

            if (pending == 1)
            {
                int wireCount = ResolvePrivateWirePlayerCount(_privatePlayerPreset);
                SetPrivateModalStatus($"CREATING {DescribePrivatePresetLabel(_privatePlayerPreset)}...", isError: false);
                _ws.SendJson($"{{\"type\":\"CREATE_ROOM\",\"mode\":\"{ResolvePrivateModeWire()}\",\"playerCount\":{wireCount}}}");
            }
            else if (pending == 2 && !string.IsNullOrEmpty(joinCode))
            {
                SetPrivateModalStatus($"JOINING {joinCode}...", isError: false);
                _ws.SendJson($"{{\"type\":\"JOIN_ROOM\",\"roomCode\":\"{joinCode}\"}}");
            }
        }

        private void CreatePrivateRoomAction()
        {
            _sound?.PlayTap();
            if (_cloudAccountRequiresSignIn && (_aws == null || !_aws.IsOnlineAuthenticated))
            {
                _resumePrivateModalAfterSignIn = true;
                _resumeClubMatchAfterSignIn = false;
                SetPrivateModalStatus(CarromLocalization.T("toast_cloud_requires_signin"), isError: true);
                OpenSocialConnectModal();
                return;
            }
            if (_ws == null || !_ws.IsConnected)
            {
                _pendingPrivateAction = 1;
                _pendingPrivateStartedAt = Time.unscaledTime;
                SetPrivateModalStatus("CONNECTING TO CLUB LOUNGE · AUTO-HOSTING...", isError: false);
                RecoverSessionAndReconnectWs(forceTokenRefresh: _aws != null && _aws.IsOnlineAuthenticated && (_ws == null || !_ws.IsConnecting));
                return;
            }
            _pendingPrivateAction = 0;
            _pendingPrivateStartedAt = -1f;
            int wireCount = ResolvePrivateWirePlayerCount(_privatePlayerPreset);
            SetPrivateModalStatus($"CREATING {DescribePrivatePresetLabel(_privatePlayerPreset)}...", isError: false);
            _ws.SendJson($"{{\"type\":\"CREATE_ROOM\",\"mode\":\"{ResolvePrivateModeWire()}\",\"playerCount\":{wireCount}}}");
        }

        private void JoinPrivateRoomAction()
        {
            _sound?.PlayTap();
            string raw = _joinCodeInput != null ? _joinCodeInput.text : "";
            string code = BuildCanonicalPrivateRoomCode(raw);
            if (string.IsNullOrEmpty(code))
            {
                SetPrivateModalStatus("ENTER 4 CHARACTERS AFTER CAR- (E.G. 7K9P)", isError: true);
                _sound?.PlayFoul();
                return;
            }
            if (_cloudAccountRequiresSignIn && (_aws == null || !_aws.IsOnlineAuthenticated))
            {
                _resumePrivateModalAfterSignIn = true;
                _resumeClubMatchAfterSignIn = false;
                SetPrivateModalStatus(CarromLocalization.T("toast_cloud_requires_signin"), isError: true);
                OpenSocialConnectModal();
                return;
            }
            if (_ws == null || !_ws.IsConnected)
            {
                _pendingPrivateAction = 2;
                _pendingPrivateJoinCode = code;
                _pendingPrivateStartedAt = Time.unscaledTime;
                SetPrivateModalStatus($"CONNECTING TO JOIN {code}...", isError: false);
                RecoverSessionAndReconnectWs(forceTokenRefresh: _aws != null && _aws.IsOnlineAuthenticated && (_ws == null || !_ws.IsConnecting));
                return;
            }
            _pendingPrivateAction = 0;
            _pendingPrivateStartedAt = -1f;
            SetPrivateModalStatus($"JOINING {code}...", isError: false);
            _ws.SendJson($"{{\"type\":\"JOIN_ROOM\",\"roomCode\":\"{code}\"}}");
        }

        private void StartTrickShotLevel(int levelId)
        {
            _sound?.PlayTap();
            TrickShotDefinition def = CarromTrickShotCatalog.GetById(levelId);
            if (def == null) return;
            _isOnlineMatch = false;
            _isPassAndPlay = false;
            _localSeat = 0;
            _matchState = CarromEngine.CreateTrickShotMatch(def);
            string trickBoard = def.Chapter >= 3 ? "board_delhi_durbar" : def.Chapter == 2 ? "board_kolkata_parlour" : "board_kyoto_bamboo";
            StartGameplayView(_save.displayName, $"PAR {def.ParShots} · BOARD {def.Id}", trickBoard);
        }

        private void StartGameplayView(string p1Name, string p2Name, string boardOverrideId, bool runIntroCountdown = true, bool preservePendingFinish = false)
        {
            ShowScreen("play");
            _matchStartedAtRealtime = Time.realtimeSinceStartup;
            StopMatchIntroCountdown();
            if (_matchFinishTransitionCo != null) { StopCoroutine(_matchFinishTransitionCo); _matchFinishTransitionCo = null; }
            if (!preservePendingFinish) _pendingMatchFinishedDto = null;
            _localShotAnimDoneAt = -1f;
            _lastPillClockSec = -1;
            _lastPillStateTier = -1;
            _lastPillClockActive = false;
            _lastPillActiveSeat = -1;
            _opponentLeftVictory = false;
            SetModalVisible(_rematchInviteModal, false);
            if (_vicRematchBtnTitle != null) _vicRematchBtnTitle.text = "RE-RACK & REMATCH";
            _hudRivalDisplayName = string.IsNullOrEmpty(p2Name) ? "Rival" : p2Name;
            _hudP1Name.text = _isOnlineMatch ? _save.displayName : p1Name;
            _hudP2Name.text = _hudRivalDisplayName;
            _turnClockSec = _serverTurnDurationSec;
            _lastDisplayedClockSec = Mathf.CeilToInt(_turnClockSec);
            if (_hudClockText != null) _hudClockText.text = $"{CarromLocalization.T("hud_your_turn")}  00:{_lastDisplayedClockSec:00}";
            if (_hudClockPillGo != null) _hudClockPillGo.SetActive(!_isPassAndPlay && _matchState != null && _matchState.Mode != CarromMode.TrickShot);
            if (_hudPotBadgeText != null)
            {
                _hudPotBadgeText.text = _isOnlineMatch
                    ? (_activeMatchIsPrivateFree ? "FREE" : $"{CityClubs[_activeMatchClubIndex].PrizeCoins:N0}")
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

            int pCount = _matchState != null ? _matchState.PlayerCount : 2;
            bool is3PView = pCount == 3;
            bool is4PView = pCount == 4;
            ComputeHudRow2Anchors(pCount, out Vector2 p3Min, out Vector2 p3Max, out Vector2 clockMin, out Vector2 clockMax, out Vector2 p4Min, out Vector2 p4Max);

            if (_hudP3CardGo != null) _hudP3CardGo.SetActive(is3PView || is4PView);
            if (_hudP3CardRect != null && (is3PView || is4PView))
            {
                _hudP3CardRect.anchorMin = p3Min;
                _hudP3CardRect.anchorMax = p3Max;
                _hudP3CardRect.offsetMin = Vector2.zero;
                _hudP3CardRect.offsetMax = Vector2.zero;
            }
            if (_hudP4CardGo != null) _hudP4CardGo.SetActive(is4PView);
            if (_hudP4CardRect != null && is4PView)
            {
                _hudP4CardRect.anchorMin = p4Min;
                _hudP4CardRect.anchorMax = p4Max;
                _hudP4CardRect.offsetMin = Vector2.zero;
                _hudP4CardRect.offsetMax = Vector2.zero;
            }
            if (_hudClockPillRect != null)
            {
                _hudClockPillRect.anchorMin = clockMin;
                _hudClockPillRect.anchorMax = clockMax;
                _hudClockPillRect.offsetMin = Vector2.zero;
                _hudClockPillRect.offsetMax = Vector2.zero;
            }
            if (_hudP3NameRect != null)
            {
                _hudP3NameRect.anchorMin = is4PView ? new Vector2(0.285f, 0.10f) : new Vector2(0.24f, 0.14f);
                _hudP3NameRect.anchorMax = is4PView ? new Vector2(0.830f, 0.90f) : new Vector2(0.68f, 0.88f);
                _hudP3NameRect.offsetMin = Vector2.zero;
                _hudP3NameRect.offsetMax = Vector2.zero;
            }
            if (_hudP3Name != null)
            {
                _hudP3Name.fontSizeMin = is4PView ? 10.5f : 10f;
                _hudP3Name.fontSizeMax = is4PView ? 16.5f : 15f;
            }
            if (_hudP3ScoreText != null) _hudP3ScoreText.gameObject.SetActive(is3PView);
            if (_hudP3CoinBadge != null) _hudP3CoinBadge.gameObject.SetActive(is4PView && _matchState.Mode != CarromMode.TrickShot);
            if (_hudP4CoinBadge != null) _hudP4CoinBadge.gameObject.SetActive(is4PView && _matchState.Mode != CarromMode.TrickShot);
            if (_hudP3CardSurface != null && (is3PView || is4PView))
            {
                _hudP3CardSurface.Configure(
                    ColCardTop, ColCardBot,
                    is4PView ? ColBorderBrass : ColBorderBrass,
                    ColBgDeep, 0.34f, 0.012f, 0.04f, 0.16f, 0f);
            }
            if (_matchState != null && _isOnlineMatch)
            {
                RefreshAllMatchAvatarsForCurrentMode();
            }
            else if (_matchState != null && _isPassAndPlay)
            {
                RefreshAllMatchAvatarsForCurrentMode();
            }

            string boardToUse = !string.IsNullOrEmpty(boardOverrideId) ? boardOverrideId : _save.equippedBoardId;
            _tabletop3D.ApplyEquippedCosmetics(boardToUse, _save.equippedStrikerId, _save.equippedPuckId, _save.equippedTrailId);

            // P0 ONLINE PERSPECTIVE GUARANTEE:
            // In Online 1v1 & 2v2, ALWAYS rotate camera to _localSeat so YOUR striker is ALWAYS at the BOTTOM rail!
            float initialYaw = _isOnlineMatch
                ? CarromTabletop3D.ComputeCameraYawForSeat(_localSeat, _matchState.PlayerCount)
                : (_isPassAndPlay && _save.passPlayRotateBoard
                    ? CarromTabletop3D.ComputeCameraYawForSeat(_matchState.ActiveSeat, _matchState.PlayerCount)
                    : 0f);
            _tabletop3D.SetBoardCameraYaw(initialYaw, instant: true);

            bool myTurn = _matchState.ActiveSeat == _localSeat;
            bool useIntroCountdown = runIntroCountdown && !_isQaCaptureActive && _matchState != null && _matchState.Mode != CarromMode.TrickShot;
            _tabletop3D.BindMatchState(_matchState, _localSeat, myTurn && !useIntroCountdown, _save.equippedStrikerId);
            HandleStrikerSlideSynced(_tabletop3D.CurrentSlideNormalized);
            _socialHud?.ConfigureMatchContext(string.IsNullOrEmpty(_activeRoomCode) ? "carrom_table" : _activeRoomCode, _save.displayName, _hudRivalDisplayName, _save.isUnder13QuickChatOnly);
            if (_passPlayModeToggleGo != null) _passPlayModeToggleGo.SetActive(_isPassAndPlay);
            if (_hudClockText != null) _hudClockText.gameObject.SetActive(!_isPassAndPlay);
            RefreshPassAndPlayRails();
            UpdateGameplayHud();
            if (!_isQaCaptureActive && _matchState != null)
            {
                int clubIdx = Mathf.Clamp(_activeMatchClubIndex, 0, CityClubs.Length - 1);
                CarromAnalytics.LogMatchStart(
                    _matchState.Mode.ToString(),
                    _matchState.PlayerCount,
                    ResolveMatchAnalyticsType(),
                    CityClubs[clubIdx].Id,
                    _activeMatchIsPrivateFree);
            }

            if (useIntroCountdown)
            {
                if (_firstBreakCoachCard != null) _firstBreakCoachCard.SetActive(false);
                string activeBreakerName = _matchState.PlayerCount >= 3
                    ? FormatSeatHudLabel(_matchState.ActiveSeat, _localSeat, _isPassAndPlay ? null : _save.displayName, _matchSeatNames, 16)
                    : _hudRivalDisplayName;
                string breakerSub = _isPassAndPlay
                    ? CarromLocalization.Tf("hud_rival_breaks_fmt", _matchState.PlayerCount == 4 ? activeBreakerName.ToUpperInvariant() : $"P{_matchState.ActiveSeat + 1}")
                    : (myTurn ? CarromLocalization.T("hud_you_break_first") : CarromLocalization.Tf("hud_rival_breaks_fmt", activeBreakerName.ToUpperInvariant()));
                BeginMatchIntroCountdown(breakerSub, OnMatchIntroCountdownFinished);
                return;
            }

            if (!_save.completedFirstBreak && !_isQaCaptureActive && _matchState != null && _matchState.Mode != CarromMode.TrickShot)
            {
                ShowFirstBreakCoachStep(0);
            }
            else if (_firstBreakCoachCard != null)
            {
                _firstBreakCoachCard.SetActive(false);
            }
        }

        private void OnMatchIntroCountdownFinished()
        {
            if (_matchState == null || _matchState.IsFinished || _playScreen == null || !_playScreen.activeSelf) return;
            if (_isOnlineMatch && _pendingAuthoritativeState != null)
            {
                WsStateDto syncState = _pendingAuthoritativeState;
                _pendingAuthoritativeState = null;
                ApplyAuthoritativeServerState(syncState);
            }
            bool myTurnNow = _matchState.ActiveSeat == _localSeat;
            _turnClockSec = _serverTurnDurationSec;
            _lastDisplayedClockSec = Mathf.CeilToInt(_turnClockSec);
            _lastUrgentHalfTick = -1;
            _tabletop3D.SetCanShoot(_isPassAndPlay || myTurnNow);
            HandleStrikerSlideSynced(_tabletop3D.CurrentSlideNormalized);

            if (!_save.completedFirstBreak && _matchState.Mode != CarromMode.TrickShot && (_isPassAndPlay || myTurnNow))
            {
                ShowFirstBreakCoachStep(0);
            }

            while (_isOnlineMatch && _pendingRemoteShots.Count > 0 && !_tabletop3D.IsAnimating)
            {
                if (StartQueuedRemoteShot(_pendingRemoteShots.Dequeue())) break;
            }
            if (!_isOnlineMatch && _isVsBotOffline && !myTurnNow && _pendingRemoteShots.Count == 0 && !_tabletop3D.IsAnimating)
            {
                ScheduleOfflineBotTurn(0.55f);
            }
        }

        private void BeginMatchIntroCountdown(string breakerSubtitle, Action onComplete)
        {
            StopMatchIntroCountdown();
            if (_matchCountdownRoot == null)
            {
                onComplete?.Invoke();
                return;
            }
            _matchCountdownCo = StartCoroutine(MatchIntroCountdownRoutine(breakerSubtitle, onComplete));
        }

        private void StopMatchIntroCountdown()
        {
            if (_matchCountdownCo != null)
            {
                StopCoroutine(_matchCountdownCo);
                _matchCountdownCo = null;
            }
            _isMatchIntroCountdownActive = false;
            if (_matchCountdownRoot != null) _matchCountdownRoot.SetActive(false);
        }

        /// <summary>
        /// Faded translucent stopwatch over the live 3D board: 3 -> 2 -> 1 -> BREAK! with a sweeping gold-to-emerald ring.
        /// Shooting, the striker slider and the turn clock stay locked until BREAK! fades out.
        /// </summary>
        private IEnumerator MatchIntroCountdownRoutine(string breakerSubtitle, Action onComplete)
        {
            _isMatchIntroCountdownActive = true;
            _tabletop3D?.SetCanShoot(false);
            _matchCountdownRoot.SetActive(true);
            _matchCountdownRoot.transform.SetAsLastSibling();
            if (_countdownSubText != null) _countdownSubText.text = breakerSubtitle ?? "";
            if (_countdownGroup != null) _countdownGroup.alpha = 0f;

            const float totalSec = MatchIntroBeatSec * 3f;
            for (int n = 3; n >= 1; n--)
            {
                if (_countdownDigitText != null) _countdownDigitText.text = n.ToString();
                if (_hudClockText != null) _hudClockText.text = $"{CarromLocalization.T("hud_starting")}  00:0{n}";
                _sound?.PlayTimerHeartbeat(n, urgentSubTick: false);
                float t = 0f;
                while (t < MatchIntroBeatSec)
                {
                    t += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(t / MatchIntroBeatSec);
                    float elapsedTotal = (3 - n) * MatchIntroBeatSec + t;
                    float progress = Mathf.Clamp01(elapsedTotal / totalSec);
                    if (_countdownGroup != null) _countdownGroup.alpha = Mathf.Min(1f, elapsedTotal / 0.22f);
                    if (_countdownDigitRect != null)
                    {
                        float pop = Mathf.Lerp(1.18f, 0.96f, 1f - Mathf.Pow(1f - u, 3f));
                        _countdownDigitRect.localScale = new Vector3(pop, pop, 1f);
                    }
                    if (_countdownDigitText != null)
                    {
                        Color dc = ColInk;
                        dc.a = Mathf.Lerp(0.88f, 0.34f, u);
                        _countdownDigitText.color = dc;
                    }
                    if (_countdownRingFillImg != null)
                    {
                        _countdownRingFillImg.fillAmount = 1f - progress;
                        Color rc = Color.Lerp(ColGold, ColEmeraldBright, progress);
                        rc.a = 0.78f;
                        _countdownRingFillImg.color = rc;
                    }
                    yield return null;
                }
            }

            if (_countdownDigitText != null)
            {
                _countdownDigitText.text = "BREAK!";
                _countdownDigitText.color = ColGold;
            }
            if (_countdownRingFillImg != null) _countdownRingFillImg.fillAmount = 0f;
            _sound?.PlayMatchLocked();
            float f = 0f;
            const float breakFadeSec = 0.45f;
            while (f < breakFadeSec)
            {
                f += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(f / breakFadeSec);
                if (_countdownGroup != null) _countdownGroup.alpha = 1f - u * u;
                if (_countdownDigitRect != null)
                {
                    float s = Mathf.Lerp(0.92f, 1.14f, u);
                    _countdownDigitRect.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }

            _matchCountdownRoot.SetActive(false);
            if (_countdownDigitRect != null) _countdownDigitRect.localScale = Vector3.one;
            _isMatchIntroCountdownActive = false;
            _matchCountdownCo = null;
            onComplete?.Invoke();
        }

        private void BeginOnlineFinishTransition(WsMatchFinishedDto dto, bool won, int serverCoins, int serverElo, bool strikerFouledFinish = false)
        {
            if (!_isQaCaptureActive && _activeScreenId != "play" && _activeScreenId != "vs") return;
            bool boardCleared = _matchState != null && _matchState.IsFinished;
            string title = strikerFouledFinish
                ? CarromLocalization.T("hud_foul_striker")
                : (boardCleared ? CarromLocalization.T("hud_board_cleared") : (won ? CarromLocalization.T("hud_rival_left") : CarromLocalization.T("hud_match_over")));
            string sub = strikerFouledFinish
                ? (won ? CarromLocalization.T("vic_victory") : "STRIKER FOUL · OPPONENT WINS THE BOARD")
                : (won ? CarromLocalization.T("vic_victory") : CarromLocalization.T("vic_match_complete"));
            BeginBoardClearedTransition(won, title, sub, () => ShowVictoryPodium(won, dto.team0Score, dto.team1Score, serverElo, serverCoins));
        }

        private void BeginBoardClearedTransition(bool won, string title, string sub, Action showPodium)
        {
            if (!_isQaCaptureActive && _activeScreenId != "play" && _activeScreenId != "vs") return;
            StopMatchIntroCountdown();
            CancelOfflineBotTurn();
            _tabletop3D?.SetCanShoot(false);
            if (_firstBreakCoachCard != null) _firstBreakCoachCard.SetActive(false);
            UpdateGameplayHud();
            if (_hudToastText != null) _hudToastText.text = "";
            ShowMatchCalloutBanner(title, sub, won ? CalloutStyle.EmeraldSuccess : CalloutStyle.CrimsonFoul, BoardClearedHoldSec + 0.4f);
            if (_matchFinishTransitionCo != null) StopCoroutine(_matchFinishTransitionCo);
            _matchFinishTransitionCo = StartCoroutine(BoardClearedHoldRoutine(showPodium));
        }

        private IEnumerator BoardClearedHoldRoutine(Action showPodium)
        {
            yield return new WaitForSecondsRealtime(BoardClearedHoldSec);
            _matchFinishTransitionCo = null;
            if (_queenCelebrationBanner != null) _queenCelebrationBanner.SetActive(false);
            if (_activeScreenId != "play") yield break;
            showPodium?.Invoke();
        }

        private static Sprite _countdownRingSprite;

        private static Sprite GetCountdownRingSprite()
        {
            if (_countdownRingSprite != null) return _countdownRingSprite;
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var cols = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            const float inner = 0.905f;
            const float edge = 0.022f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float aOuter = Mathf.Clamp01((1f - r) / edge);
                    float aInner = Mathf.Clamp01((r - inner) / edge);
                    byte a = (byte)Mathf.RoundToInt(255f * Mathf.Min(aOuter, aInner));
                    cols[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, true);
            _countdownRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _countdownRingSprite;
        }

        private void BuildMatchIntroCountdownOverlay(Transform root)
        {
            _matchCountdownRoot = new GameObject("MatchIntroCountdown", typeof(RectTransform), typeof(CanvasGroup));
            _matchCountdownRoot.transform.SetParent(root, false);
            var rt = _matchCountdownRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.14f, 0.305f);
            rt.anchorMax = new Vector2(0.86f, 0.665f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _countdownGroup = _matchCountdownRoot.GetComponent<CanvasGroup>();
            _countdownGroup.blocksRaycasts = false;
            _countdownGroup.interactable = false;

            Image MakeLayer(string name, Sprite sprite, Color color, Vector2 aMin, Vector2 aMax)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_matchCountdownRoot.transform, false);
                var lrt = go.GetComponent<RectTransform>();
                lrt.anchorMin = aMin; lrt.anchorMax = aMax;
                lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
                var img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.color = color;
                img.preserveAspect = true;
                img.raycastTarget = false;
                return img;
            }

            // Center dial squarely over the board center (y = 0.50 in screen space)
            Vector2 dialMin = new Vector2(0.10f, 0.22f);
            Vector2 dialMax = new Vector2(0.90f, 0.92f);
            MakeLayer("CountdownDialFaded", _circleSprite, new Color(0.032f, 0.075f, 0.205f, 0.48f), dialMin, dialMax);
            Sprite ring = GetCountdownRingSprite();
            MakeLayer("CountdownRingTrack", ring, new Color(1f, 1f, 1f, 0.20f), dialMin, dialMax);
            _countdownRingFillImg = MakeLayer("CountdownRingFill", ring, new Color(ColGold.r, ColGold.g, ColGold.b, 0.78f), dialMin, dialMax);
            _countdownRingFillImg.type = Image.Type.Filled;
            _countdownRingFillImg.fillMethod = Image.FillMethod.Radial360;
            _countdownRingFillImg.fillOrigin = (int)Image.Origin360.Top;
            _countdownRingFillImg.fillClockwise = false;
            _countdownRingFillImg.fillAmount = 1f;

            _countdownDigitText = CreateText("CountdownDigit", _matchCountdownRoot.transform, "3", _fontDisplay, 148, ColInk, TextAlignmentOptions.Center, new Vector2(0.14f, 0.27f), new Vector2(0.86f, 0.87f));
            _countdownDigitText.enableAutoSizing = true;
            _countdownDigitText.fontSizeMin = 48f;
            _countdownDigitText.fontSizeMax = 148f;
            _countdownDigitText.raycastTarget = false;
            _countdownDigitRect = _countdownDigitText.rectTransform;

            var subPill = CreateStudioCard("CountdownSubPill", _matchCountdownRoot.transform, new Vector2(0.12f, 0.02f), new Vector2(0.88f, 0.145f), ColCardTop, ColCardBot, ColBorderBrass, 0.48f);
            subPill.GetComponent<Image>().raycastTarget = false;
            _countdownSubText = CreateText("CountdownSub", subPill.transform, "YOU BREAK FIRST", _fontDisplay, 19, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            _countdownSubText.enableAutoSizing = true;
            _countdownSubText.fontSizeMin = 13f;
            _countdownSubText.fontSizeMax = 19f;
            _countdownSubText.raycastTarget = false;

            _matchCountdownRoot.SetActive(false);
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
                    ? CarromLocalization.T("hud_rotate_mode")
                    : CarromLocalization.T("hud_face_to_face");
            }
        }

        private void RefreshPassAndPlayRails()
        {
            if (_passPlayModeToggleLabel != null)
            {
                _passPlayModeToggleLabel.text = _save.passPlayRotateBoard ? "180 DEG ON" : "FLIP 180";
            }
            if (_bottomBaselineRailCard == null || _topBaselineRailCard == null) return;

            bool faceToFaceTopTurn = _isPassAndPlay && !_save.passPlayRotateBoard && _matchState != null &&
                ((_matchState.PlayerCount == 2 && _matchState.ActiveSeat == 1) ||
                 (_matchState.PlayerCount == 4 && _matchState.ActiveSeat == 2));

            _bottomBaselineRailCard.SetActive(!faceToFaceTopTurn && !_isAimCancelHudActive);
            _topBaselineRailCard.SetActive(faceToFaceTopTurn && !_isAimCancelHudActive);

            if (_cancelShotButtonRect != null)
            {
                if (faceToFaceTopTurn)
                {
                    _cancelShotButtonRect.anchorMin = new Vector2(0.24f, 0.806f);
                    _cancelShotButtonRect.anchorMax = new Vector2(0.76f, 0.884f);
                    _cancelShotButtonRect.localRotation = Quaternion.Euler(0f, 0f, 180f);
                }
                else
                {
                    _cancelShotButtonRect.anchorMin = new Vector2(0.24f, 0.038f);
                    _cancelShotButtonRect.anchorMax = new Vector2(0.76f, 0.116f);
                    _cancelShotButtonRect.localRotation = Quaternion.identity;
                }
            }
        }

        private void HandleAimInteractionChanged(bool isAiming, bool hoveringCancel)
        {
            _isAimCancelHudActive = isAiming;
            if (_cancelShotButtonGo != null)
            {
                _cancelShotButtonGo.SetActive(isAiming);
            }
            if (isAiming && _cancelShotButtonLabel != null)
            {
                _cancelShotButtonLabel.text = hoveringCancel ? CarromLocalization.T("hud_release_cancel") : CarromLocalization.T("hud_cancel_shot");
            }
            if (isAiming && _cancelShotButtonSurface != null)
            {
                Color top = hoveringCancel ? new Color(1.00f, 0.24f, 0.38f, 1f) : ColCrimson;
                Color bot = hoveringCancel ? new Color(0.72f, 0.08f, 0.18f, 1f) : new Color(0.50f, 0.06f, 0.14f, 1f);
                Color rim = hoveringCancel ? ColGold : ColCrimsonSoftText;
                _cancelShotButtonSurface.Configure(top, bot, rim, new Color(0.28f, 0.03f, 0.08f, 1f), 0.36f, 0.015f, 0.08f, 0.20f, 0f);
            }
            RefreshPassAndPlayRails();
        }

        private void HandleAimCanceled()
        {
            _sound?.PlayTap();
            if (_hudToastText != null)
            {
                _hudToastText.text = CarromLocalization.T("hud_shot_canceled");
                _hudToastText.color = ColGold;
            }
        }

        private enum CalloutStyle
        {
            ObsidianGold,
            GoldHighlight,
            CrimsonFoul,
            EmeraldSuccess
        }

        private void HandleQueenPocketedLive()
        {
            ShowMatchCalloutBanner(
                CarromLocalization.T("hud_queen_pocketed"),
                CarromLocalization.T("hud_queen_pocketed_sub"),
                CalloutStyle.GoldHighlight,
                2.5f);
        }

        private void HandlePiecePocketedLive(PieceKind kind, Vector3 pocketWorldPos)
        {
            if (_coinFlyVfx == null || _matchState == null || Camera.main == null) return;
            Sprite pieceSp = kind == PieceKind.White
                ? ProceduralCarromPieces3D.GetWhiteCoinSprite()
                : kind == PieceKind.Black
                    ? ProceduralCarromPieces3D.GetBlackCoinSprite()
                    : ProceduralCarromPieces3D.GetQueenSprite();

            RectTransform targetCard;
            if (_matchState.PlayerCount == 3)
            {
                int shooter = _matchState.ActiveSeat;
                if (shooter == _localSeat) targetCard = _hudP1CardRect;
                else if (shooter == (_localSeat + 1) % 3) targetCard = _hudP2CardRect;
                else targetCard = _hudP3CardRect != null ? _hudP3CardRect : _hudP2CardRect;
            }
            else
            {
                int localTeam = _isOnlineMatch
                    ? CarromEngine.GetTeamForSeat(_localSeat, _matchState.PlayerCount)
                    : 0;
                bool toP1;
                if (kind == PieceKind.White) toP1 = (localTeam == 0);
                else if (kind == PieceKind.Black) toP1 = (localTeam == 1);
                else toP1 = (_matchState.ActiveSeat == _localSeat);
                targetCard = toP1 ? _hudP1CardRect : _hudP2CardRect;
            }
            Vector3 screenPos = Camera.main.WorldToScreenPoint(pocketWorldPos);
            _coinFlyVfx.PlaySingleTokenFly(screenPos, targetCard, pieceSp);
        }

        private void ShowMatchCalloutBanner(string title, string sub, CalloutStyle style, float durationSec = 2.3f)
        {
            if (_queenCelebrationBanner == null) return;
            // Never collide opening coin-toss callout with the First-Break Coach card occupying the upper gutter
            if (_firstBreakCoachCard != null && _firstBreakCoachCard.activeSelf && title != null && title.Contains("BREAK")) return;
            // Clear any floating chat toast so match callouts NEVER collide with chat notifications!
            _socialHud?.DismissFloatingToast();
            if (_queenBannerCo != null) StopCoroutine(_queenBannerCo);
            _queenBannerCo = StartCoroutine(ShowMatchCalloutBannerRoutine(title, sub, style, durationSec));
        }

        private IEnumerator ShowMatchCalloutBannerRoutine(string title, string sub, CalloutStyle style, float durationSec)
        {
            if (_queenCelebrationBanner == null) yield break;

            Color topCol, botCol, borderCol, titleCol, subCol;
            switch (style)
            {
                case CalloutStyle.CrimsonFoul:
                    topCol = new Color(0.56f, 0.10f, 0.18f, 0.98f);
                    botCol = new Color(0.32f, 0.05f, 0.10f, 0.99f);
                    borderCol = new Color(0.95f, 0.56f, 0.62f, 0.65f);
                    titleCol = ColInk;
                    subCol = ColCrimsonSoftText;
                    break;
                case CalloutStyle.EmeraldSuccess:
                    topCol = ColEmeraldTop;
                    botCol = ColEmeraldBot;
                    borderCol = ColBorderBrass;
                    titleCol = ColInk;
                    subCol = new Color(0.86f, 0.99f, 0.92f, 0.94f);
                    break;
                case CalloutStyle.GoldHighlight:
                    topCol = ColSaffronTop;
                    botCol = ColSaffronBot;
                    borderCol = new Color(1f, 0.92f, 0.68f, 0.72f);
                    titleCol = ColDarkText;
                    subCol = new Color(0.18f, 0.10f, 0.02f, 0.92f);
                    break;
                default:
                    topCol = ColCardWarmTop;
                    botCol = ColCardBot;
                    borderCol = ColBorderBrass;
                    titleCol = ColGold;
                    subCol = ColInkSub;
                    break;
            }

            if (_queenBannerSurface != null)
            {
                _queenBannerSurface.Configure(topCol, botCol, borderCol, borderCol, 0.44f, 0.008f, 0f, 0.08f, 0f);
            }
            if (_queenCelebrationTitleText != null) { _queenCelebrationTitleText.text = title; _queenCelebrationTitleText.color = titleCol; }
            if (_queenCelebrationSubText != null) { _queenCelebrationSubText.text = sub; _queenCelebrationSubText.color = subCol; }

            _queenCelebrationBanner.SetActive(true);
            var rt = _queenCelebrationBanner.GetComponent<RectTransform>();
            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.22f);
                float pop = Mathf.LerpUnclamped(0.68f, 1.03f, 1f - Mathf.Pow(1f - u, 3f));
                rt.localScale = new Vector3(pop, pop, 1f);
                yield return null;
            }
            rt.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(durationSec);
            _queenCelebrationBanner.SetActive(false);
        }

        private void HandleLocalAimPreviewChanged(long slideMicro, long dirXMicro, long dirYMicro, long powerMicro)
        {
            if (!_isOnlineMatch || _ws == null || !_ws.IsConnected || _matchState == null || _matchState.IsFinished) return;
            if (_localShotInFlight || _matchState.ActiveSeat != _localSeat) return;
            _ws.SendJson(
                $"{{\"type\":\"AIM_PREVIEW\",\"strikerSlideMicro\":{slideMicro},\"aimDirXMicro\":{dirXMicro},\"aimDirYMicro\":{dirYMicro},\"powerMicro\":{powerMicro}}}",
                isCoalescedPreview: true);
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
            CancelOfflineBotTurn();
            _lastUrgentHalfTick = -1;
            if (_hudToastText != null && (_hudToastText.text.StartsWith("HURRY", StringComparison.Ordinal) || _hudToastText.text.StartsWith("SHOOT NOW", StringComparison.Ordinal)))
            {
                _hudToastText.text = "";
                _hudToastText.color = ColGold;
            }
            if (_firstBreakCoachCard != null && _firstBreakCoachCard.activeSelf)
            {
                CompleteFirstBreakCoach();
            }
            _uiArmedPowder = false;
            _uiArmedPowerShot = false;
            _uiArmedProSight = false;
            if (_isOnlineMatch)
            {
                if (_ws == null || !_ws.IsConnected || _ws.IsReconnecting)
                {
                    _shotTelemetry.MarkDisconnectedBlock();
                    _tabletop3D.SetCanShoot(false);
                    _tabletop3D.ClearArmedTactics();
                    _tabletop3D.RestoreStrikerToPreferredBaseline(usePreferredSeatCorner: true);
                    if (_hudToastText != null)
                    {
                        _hudToastText.text = "RECONNECTING TO TABLE · HOLD SHOT";
                        _hudToastText.color = ColGold;
                    }
                    if (_ws != null && !_ws.IsConnecting && !_ws.IsReconnecting)
                    {
                        RecoverSessionAndReconnectWs(forceTokenRefresh: false);
                    }
                    RefreshTacticalDock();
                    return;
                }

                ShotRejectReason precheckReject = CarromEngine.ValidateShot(_matchState, cmd);
                if (precheckReject != ShotRejectReason.None)
                {
                    _tabletop3D.SetCanShoot(true);
                    if (_hudToastText != null)
                    {
                        _hudToastText.text = $"ADJUST STRIKER POSITION ({precheckReject})";
                        _hudToastText.color = ColGold;
                    }
                    return;
                }

                CarromMatchState preShotSnapshot = _matchState.Clone();
                int nextSeq = _clientShotSeq + 1;
                long sentTsMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                string bPow = cmd.UseBoricPowder ? "true" : "false";
                string bPwr = cmd.UsePowerShot ? "true" : "false";
                string bSgh = cmd.UseProSight ? "true" : "false";
                string shotJson = $"{{\"type\":\"SUBMIT_SHOT\",\"strikerSlideMicro\":{cmd.StrikerSlideMicro},\"aimDirXMicro\":{cmd.AimDirXMicro},\"aimDirYMicro\":{cmd.AimDirYMicro},\"powerMicro\":{cmd.PowerMicro},\"useBoricPowder\":{bPow},\"usePowerShot\":{bPwr},\"useProSight\":{bSgh},\"clientShotSeq\":{nextSeq},\"clientSentAtMs\":{sentTsMs}}}";

                if (!_ws.SendJson(shotJson, isCoalescedPreview: false))
                {
                    _shotTelemetry.MarkDisconnectedBlock();
                    _tabletop3D.SetCanShoot(false);
                    _tabletop3D.ClearArmedTactics();
                    _tabletop3D.RestoreStrikerToPreferredBaseline(usePreferredSeatCorner: true);
                    if (_hudToastText != null)
                    {
                        _hudToastText.text = "RECONNECTING TO TABLE · HOLD SHOT";
                        _hudToastText.color = ColGold;
                    }
                    RefreshTacticalDock();
                    return;
                }

                _clientShotSeq = nextSeq;
                _inFlightShotSeq = nextSeq;
                _inFlightShotTurn = _matchState.TurnNumber;
                _inFlightShotJson = shotJson;
                _preShotRollbackState = preShotSnapshot;
                _localShotAckRetrySent = false;
                _pendingFocusResync = false;
                _localShotInFlight = true;
                _localShotSentAt = Time.unscaledTime;
                _localShotAnimDoneAt = -1f;
                _shotTelemetry.BeginShot(_activeRoomCode, _save.userId, nextSeq, _inFlightShotTurn, sentTsMs, _ws.LastRttMs);

                _tabletop3D.SetCanShoot(false);
                _tabletop3D.ClearArmedTactics();
                // Instant Frame-0 local prediction (0ms release lag!) + authoritative server reconciliation on settle
                ShotRejectReason localRej = _tabletop3D.StartLiveShot(_matchState, cmd);
                if (localRej != ShotRejectReason.None)
                {
                    _localShotInFlight = false;
                    _preShotRollbackState = null;
                    _inFlightShotJson = null;
                    _tabletop3D.SetCanShoot(true);
                    if (_hudToastText != null) _hudToastText.text = $"ADJUST STRIKER POSITION ({localRej})";
                    return;
                }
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
            if (_matchState == null || _activeScreenId != "play") return;
            CancelOfflineBotTurn();
            if (_isOnlineMatch && _pendingAuthoritativeState != null)
            {
                WsStateDto syncState = _pendingAuthoritativeState;
                _pendingAuthoritativeState = null;
                ApplyAuthoritativeServerState(syncState);
            }
            while (_isOnlineMatch && _pendingRemoteShots.Count > 0)
            {
                if (StartQueuedRemoteShot(_pendingRemoteShots.Dequeue())) return;
            }

            // Server already confirmed the match result while the winning shot was still rolling -> celebrate now.
            if (_isOnlineMatch && _pendingMatchFinishedDto != null)
            {
                WsMatchFinishedDto fin = _pendingMatchFinishedDto;
                _pendingMatchFinishedDto = null;
                _localShotInFlight = false;
                _localShotAnimDoneAt = -1f;
                bool foulEnd = outcome != null && outcome.StrikerFouled;
                if (foulEnd) _sound?.PlayFoul();
                BeginOnlineFinishTransition(fin, _pendingFinishWon, _pendingFinishCoins, _pendingFinishElo, strikerFouledFinish: foulEnd);
                return;
            }

            // Fast-tap protection: if a short local shot finished animating before AWS RTT delivered SHOT_RESULT,
            // keep striker locked until SHOT_RESULT arrives so Shot #2 can NEVER collide with Shot #1!
            if (_isOnlineMatch && _localShotInFlight)
            {
                _localShotAnimDoneAt = Time.unscaledTime;
                _shotTelemetry.MarkAnimCompleted(Mathf.RoundToInt((_localShotAnimDoneAt - _localShotSentAt) * 1000f));
                _tabletop3D.SetCanShoot(false);
                UpdateGameplayHud();
                return;
            }

            if (_isOnlineMatch && _pendingFocusResync && _ws != null && _ws.IsConnected)
            {
                _pendingFocusResync = false;
                _ws.SendJson("{\"type\":\"SYNC_ROOM_STATE\"}");
            }

            if (_isOnlineMatch && (_pendingTurnDurationMs > 0 || _pendingTurnRemainingMs > 0))
            {
                ApplyPendingTurnTimingIfPresent(fallbackMidTurn: true);
            }
            else
            {
                _turnClockSec = _serverTurnDurationSec;
                _lastDisplayedClockSec = Mathf.CeilToInt(_serverTurnDurationSec);
                _lastUrgentHalfTick = -1;
                if (_hudClockText != null) _hudClockText.text = $"00:{_lastDisplayedClockSec:00}";
            }
            if (_hudToastText != null && (_hudToastText.text.StartsWith("HURRY", StringComparison.Ordinal) || _hudToastText.text.StartsWith("SHOOT NOW", StringComparison.Ordinal)))
            {
                _hudToastText.text = "";
                _hudToastText.color = ColGold;
            }
            UpdateGameplayHud();

            if (_matchState.IsFinished)
            {
                if (_matchState.Mode == CarromMode.TrickShot)
                {
                    bool won = _matchState.WinnerTeam == 0;
                    bool fouledOnLastShot = !won && outcome != null && outcome.StrikerFouled;
                    TrickShotDefinition def = CarromTrickShotCatalog.GetById(_matchState.TrickShotId);
                    int reward = won && def != null ? def.CoinReward : 0;
                    int finalScore = _matchState.Team0Score;
                    int parShots = _matchState.TrickParShots;
                    int starsEarned = _matchState.TrickStarsEarned;
                    if (won)
                    {
                        CarromSaveStore.UpsertSagaProgress(_save, _matchState.TrickShotId, starsEarned, _matchState.ShotCount);
                        _save.coins += reward;
                        CarromSaveStore.Save(_save);
                        _aws?.SyncTrickShotCompletion(_matchState.TrickShotId, starsEarned, _matchState.ShotCount, ApplyServerPlayerDto, _ => { });
                    }
                    else if (fouledOnLastShot)
                    {
                        _sound?.PlayFoul();
                    }
                    string trickTitle = won
                        ? "TRICK SHOT CLEARED!"
                        : (fouledOnLastShot ? CarromLocalization.T("hud_foul_striker") : "OUT OF SHOTS!");
                    string trickSub = won
                        ? $"PAR {parShots} · {starsEarned} STAR{(starsEarned == 1 ? "" : "S")} EARNED"
                        : (fouledOnLastShot ? "LAST COIN RETURNED TO CENTER · OUT OF SHOTS" : "TRY AGAIN TO CLEAR THE BOARD");
                    BeginBoardClearedTransition(won, trickTitle, trickSub, () =>
                    {
                        ShowVictoryPodium(won, finalScore, parShots, 0, reward);
                    });
                }
                else if (!_isOnlineMatch)
                {
                    bool won = _matchState.WinnerTeam == 0;
                    bool foulEnd = outcome != null && outcome.StrikerFouled;
                    if (foulEnd) _sound?.PlayFoul();
                    // Offline vs. Online Anti-Cheat Economy Split: Pass & Play & vs Bot grant Practice XP ONLY (0 coins, 0 ELO, 0 Keys)
                    EssOfflinePracticeResult practice = _dailyHooks != null
                        ? _dailyHooks.RecordOfflinePracticeMatch(DateTime.UtcNow, won ? 45 : 25)
                        : new EssOfflinePracticeResult { AwardedXp = 30, DailyCapXp = 300 };
                    _save.playerXp += practice.AwardedXp;
                    _save.totalMatches++;
                    CarromSaveStore.Save(_save);
                    if (_aws != null && _aws.IsOnlineAuthenticated)
                    {
                        _aws.SyncOfflinePracticeXp(_isPassAndPlay ? "pass_and_play" : "vs_bot", 1);
                    }
                    string offlineBadge = $"OFFLINE PRACTICE · +{practice.AwardedXp} XP ({practice.DailyUsedXp}/{practice.DailyCapXp} TODAY · COINS ONLINE)";
                    int finalScore0 = _matchState.Team0Score;
                    int finalScore1 = _matchState.Team1Score;
                    string winnerLabel = _matchState.PlayerCount == 4
                        ? (_matchState.WinnerTeam == 0 ? "TEAM A" : "TEAM B")
                        : (_matchState.WinnerTeam == 0 ? "PLAYER 1" : "PLAYER 2");
                    string finishTitle = foulEnd ? CarromLocalization.T("hud_foul_striker") : "BOARD CLEARED!";
                    string finishSub = _isPassAndPlay
                        ? $"{winnerLabel} WINS THE BOARD"
                        : (foulEnd ? "STRIKER FOUL · OPPONENT WINS THE BOARD" : (won ? "VICTORY!" : "BETTER LUCK NEXT RACK"));
                    BeginBoardClearedTransition(won || _isPassAndPlay, finishTitle, finishSub, () =>
                    {
                        ShowVictoryPodium(won, finalScore0, finalScore1, 0, 0);
                        if (_vicQueenBadgeText != null) _vicQueenBadgeText.text = offlineBadge;
                    });
                }
                return;
            }

            if (outcome != null)
            {
                if (outcome.StrikerFouled)
                {
                    _sound?.PlayFoul();
                    string penaltySub = outcome.PenaltyPiecesReturned > 0
                        ? (_matchState.Mode == CarromMode.TrickShot
                            ? "COIN RETURNED TO CENTER · RE-STRIKE"
                            : "COIN RETURNED TO CENTER · TURN PASSED")
                        : CarromLocalization.T("hud_foul_striker_sub");
                    ShowMatchCalloutBanner(CarromLocalization.T("hud_foul_striker"), penaltySub, CalloutStyle.CrimsonFoul, 2.4f);
                }
                else if (outcome.QueenReturnedToCenter)
                {
                    _sound?.PlayFoul();
                    ShowMatchCalloutBanner("NO COVER · QUEEN RETURNED!", "RED QUEEN PLACED BACK AT CENTER", CalloutStyle.CrimsonFoul, 2.5f);
                }
                else if (outcome.PenaltyPiecesReturned > 0)
                {
                    _sound?.PlayFoul();
                    ShowMatchCalloutBanner("FOUL · COVER QUEEN FIRST!", "LAST COIN RETURNED TO CENTER · POCKET QUEEN TO WIN", CalloutStyle.CrimsonFoul, 2.6f);
                }
                else if (outcome.QueenCoveredThisShot)
                {
                    ShowMatchCalloutBanner("QUEEN COVERED! +3 BONUS", "RED QUEEN SECURED IN YOUR SCORE", CalloutStyle.EmeraldSuccess, 2.4f);
                    if (!_isQaCaptureActive)
                    {
                        int qClubIdx = Mathf.Clamp(_activeMatchClubIndex, 0, CityClubs.Length - 1);
                        CarromAnalytics.LogQueenCovered(CityClubs[qClubIdx].Id, ResolveMatchAnalyticsType());
                    }
                }
                else if (outcome.QueenPocketedThisShot)
                {
                    ShowMatchCalloutBanner("QUEEN POCKETED · NEED COVER!", "POCKET YOUR OWN COIN NEXT SHOT (+3)", CalloutStyle.GoldHighlight, 2.5f);
                }
            }

            if (_isPassAndPlay)
            {
                _localSeat = _matchState.ActiveSeat;
                _tabletop3D.SetLocalSeatForPassAndPlay(_localSeat, rotateCameraToSeat: _save.passPlayRotateBoard);
                _tabletop3D.SetCanShoot(true);
                HandleStrikerSlideSynced(_tabletop3D.CurrentSlideNormalized);
                RefreshPassAndPlayRails();
                RefreshAllMatchAvatarsForCurrentMode();
                UpdateGameplayHud();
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
                ScheduleOfflineBotTurn(0.55f);
            }
        }

        private void SyncClockFromServerTiming(int turnDurationMs, int turnRemainingMs, bool isMidTurnSync)
        {
            if (turnDurationMs > 0)
            {
                _serverTurnDurationSec = Mathf.Clamp(turnDurationMs / 1000f, 5f, 60f);
            }
            float targetSec = (isMidTurnSync && turnRemainingMs > 0)
                ? Mathf.Clamp(turnRemainingMs / 1000f, 1f, _serverTurnDurationSec)
                : _serverTurnDurationSec;
            _turnClockSec = targetSec;
            _lastDisplayedClockSec = Mathf.CeilToInt(targetSec);
            _lastUrgentHalfTick = -1;
            if (_hudClockText != null) _hudClockText.text = $"00:{_lastDisplayedClockSec:00}";
        }

        private void CancelOfflineBotTurn()
        {
            if (_offlineBotTurnCo != null)
            {
                StopCoroutine(_offlineBotTurnCo);
                _offlineBotTurnCo = null;
            }
            _isOfflineBotTelegraphing = false;
        }

        private void ScheduleOfflineBotTurn(float delaySec)
        {
            CancelOfflineBotTurn();
            _offlineBotTurnCo = StartCoroutine(RunOfflineBotTurnRoutine(delaySec));
        }

        private void HandleStrikerSlideSynced(float slideNorm)
        {
            float clamped = Mathf.Clamp(slideNorm, -1f, 1f);
            if (_baselineSlider != null) _baselineSlider.SetValueWithoutNotify(clamped);
            if (_topBaselineSlider != null) _topBaselineSlider.SetValueWithoutNotify(clamped);
            if (_firstBreakCoachCard != null && _firstBreakCoachCard.activeSelf && _firstBreakStep == 0 && Mathf.Abs(clamped) > 0.12f)
            {
                ShowFirstBreakCoachStep(1);
            }
        }

        private IEnumerator RunOfflineBotTurnRoutine(float initialDelaySec)
        {
            _isOfflineBotTelegraphing = true;
            try
            {
                yield return new WaitForSecondsRealtime(initialDelaySec);
                if (_matchState == null || _matchState.IsFinished || _matchState.ActiveSeat == _localSeat || _tabletop3D == null) yield break;

                int botSeat = _matchState.ActiveSeat;
                int expectedTurn = _matchState.TurnNumber;
                ShotCommand cmd = CarromBotBrain.ComputeShot(_matchState, _offlineBotTier);

                // 1. Visibly glide opponent striker along North baseline toward target spot (0.42s)
                long startSlide = 0L;
                float slideT = 0f;
                while (slideT < 0.42f)
                {
                    if (_matchState == null || _matchState.IsFinished || _matchState.ActiveSeat != botSeat || _matchState.TurnNumber != expectedTurn) yield break;
                    slideT += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(slideT / 0.42f);
                    long curSlide = (long)Mathf.Lerp(startSlide, cmd.StrikerSlideMicro, 1f - Mathf.Pow(1f - u, 3f));
                    _tabletop3D.ShowOpponentAimPreview(botSeat, curSlide, 0L, 0L, 0L);
                    yield return null;
                }

                // 2. Show realistic opponent aim pullback ring & directional sight hint (0.48s)
                float aimT = 0f;
                while (aimT < 0.48f)
                {
                    if (_matchState == null || _matchState.IsFinished || _matchState.ActiveSeat != botSeat || _matchState.TurnNumber != expectedTurn) yield break;
                    aimT += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(aimT / 0.48f);
                    long pwrNow = (long)(cmd.PowerMicro * (0.25f + 0.75f * u));
                    _tabletop3D.ShowOpponentAimPreview(botSeat, cmd.StrikerSlideMicro, cmd.AimDirXMicro, cmd.AimDirYMicro, pwrNow);
                    yield return null;
                }

                if (_matchState == null || _matchState.IsFinished || _matchState.ActiveSeat != botSeat || _matchState.TurnNumber != expectedTurn) yield break;
                _tabletop3D.ClearOpponentAimPreview();
                float pwr = Mathf.Clamp01((float)cmd.PowerMicro / CarromFixedMath.SCALE);
                _sound?.PlayStrikerFlick(pwr);

                ShotRejectReason rej = _tabletop3D.StartLiveShot(_matchState, cmd);
                if (rej != ShotRejectReason.None)
                {
                    // Guaranteed-safe fallback shot so an offline bot NEVER stalls 25s on a blocked baseline!
                    long safeSlide = CarromEngine.FindNearestValidStrikerSlide(_matchState, botSeat, 0L);
                    Vec2Micro safePos = CarromEngine.GetStrikerBaselinePosition(botSeat, _matchState.PlayerCount, safeSlide);
                    var fallback = new ShotCommand
                    {
                        Seat = botSeat,
                        StrikerSlideMicro = safeSlide,
                        AimDirXMicro = (safePos.X == 0L && safePos.Y == 0L) ? 0L : -safePos.X,
                        AimDirYMicro = (safePos.X == 0L && safePos.Y == 0L) ? 1_000_000L : -safePos.Y,
                        PowerMicro = 620_000L
                    };
                    rej = _tabletop3D.StartLiveShot(_matchState, fallback);
                    if (rej != ShotRejectReason.None)
                    {
                        // Ultimate safety net: pass turn cleanly to human player rather than stalling!
                        _matchState.ActiveSeat = _localSeat;
                        _matchState.TurnNumber++;
                        _turnClockSec = _serverTurnDurationSec;
                        _lastDisplayedClockSec = Mathf.CeilToInt(_turnClockSec);
                        _tabletop3D.RestoreStrikerToPreferredBaseline(usePreferredSeatCorner: true);
                        _tabletop3D.SetCanShoot(true);
                        UpdateGameplayHud();
                    }
                }
            }
            finally
            {
                _isOfflineBotTelegraphing = false;
                _offlineBotTurnCo = null;
            }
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
                : (_isPassAndPlay ? CarromEngine.GetTeamForSeat(_localSeat, _matchState.PlayerCount) : 0);

            if (_matchState.PlayerCount == 3)
            {
                UpdateGameplayHud3Player();
                return;
            }

            bool is4P = _matchState.PlayerCount == 4;
            int s1 = _localSeat;
            int s2 = is4P ? ((_localSeat + 1) % 4) : 1;
            int sPartner = is4P ? ((_localSeat + 2) % 4) : -1;
            int sRival2 = is4P ? ((_localSeat + 3) % 4) : -1;
            if (is4P)
            {
                ResolveFourPlayerHudSeats(_localSeat, out s1, out s2, out sPartner, out sRival2);
            }

            int myPocketed = localTeam == 0 ? whitePocketed : blackPocketed;
            int rivalPocketed = localTeam == 0 ? blackPocketed : whitePocketed;

            // Classic Queen: a side must pocket & cover the Red Queen AND clear ALL 9 own coins (0 left).
            bool isClassicQueen = _matchState.Mode == CarromMode.ClassicQueen;
            bool myCoveredQueen = isClassicQueen && ((localTeam == 0 && _matchState.QueenState == QueenState.CoveredTeam0)
                || (localTeam == 1 && _matchState.QueenState == QueenState.CoveredTeam1));
            bool rivalCoveredQueen = isClassicQueen && ((localTeam == 0 && _matchState.QueenState == QueenState.CoveredTeam1)
                || (localTeam == 1 && _matchState.QueenState == QueenState.CoveredTeam0));
            string myProgress = myCoveredQueen ? $"{myPocketed}/9 + Q" : $"{myPocketed}/9";
            string rivalProgress = rivalCoveredQueen ? $"{rivalPocketed}/9 + Q" : $"{rivalPocketed}/9";

            Sprite myTeamCoin = localTeam == 0
                ? ProceduralCarromPieces3D.GetWhiteCoinSprite()
                : ProceduralCarromPieces3D.GetBlackCoinSprite();
            Sprite rivalTeamCoin = localTeam == 0
                ? ProceduralCarromPieces3D.GetBlackCoinSprite()
                : ProceduralCarromPieces3D.GetWhiteCoinSprite();

            if (_hudP1CoinTypeImg != null)
            {
                bool showCoinBadge = _matchState.Mode != CarromMode.TrickShot;
                _hudP1CoinTypeImg.gameObject.SetActive(showCoinBadge);
                if (showCoinBadge) _hudP1CoinTypeImg.sprite = myTeamCoin;
            }
            if (_hudP2CoinTypeImg != null)
            {
                bool showCoinBadge = _matchState.Mode != CarromMode.TrickShot;
                _hudP2CoinTypeImg.gameObject.SetActive(showCoinBadge);
                if (showCoinBadge) _hudP2CoinTypeImg.sprite = rivalTeamCoin;
            }
            if (is4P)
            {
                bool show4PCoins = _matchState.Mode != CarromMode.TrickShot;
                if (_hudP3CoinBadge != null)
                {
                    _hudP3CoinBadge.gameObject.SetActive(show4PCoins);
                    if (show4PCoins) _hudP3CoinBadge.sprite = myTeamCoin;
                }
                if (_hudP4CoinBadge != null)
                {
                    _hudP4CoinBadge.gameObject.SetActive(show4PCoins);
                    if (show4PCoins) _hudP4CoinBadge.sprite = rivalTeamCoin;
                }
                if (_hudP3Name != null)
                {
                    _hudP3Name.text = FormatSeatHudLabel(sPartner, _localSeat, null, _matchSeatNames, 13);
                }
                if (_hudP4Name != null)
                {
                    _hudP4Name.text = FormatSeatHudLabel(sRival2, _localSeat, null, _matchSeatNames, 13);
                }
            }

            if (_hudP1Name != null)
            {
                string baseN = is4P
                    ? FormatSeatHudLabel(s1, _localSeat, _isPassAndPlay ? null : _save.displayName, _matchSeatNames, 12)
                    : (string.IsNullOrWhiteSpace(_save.displayName) ? CarromLocalization.T("hud_you") : _save.displayName.Trim());
                if (baseN.Length > 12) baseN = baseN.Substring(0, 12);
                _hudP1Name.text = _matchState.Mode == CarromMode.TrickShot
                    ? $"{baseN} · {_matchState.Team0Score}"
                    : $"{baseN}  {myProgress}";
            }
            if (_hudP2Name != null)
            {
                if (_matchState.Mode == CarromMode.TrickShot)
                {
                    _hudP2Name.text = $"SHOT {_matchState.ShotCount}/{_matchState.TrickMaxShots}";
                }
                else
                {
                    string rivN = is4P
                        ? FormatSeatHudLabel(s2, _localSeat, null, _matchSeatNames, 12)
                        : (string.IsNullOrEmpty(_hudRivalDisplayName) ? CarromLocalization.T("hud_rival") : _hudRivalDisplayName.Trim());
                    if (rivN.Length > 12) rivN = rivN.Substring(0, 12);
                    _hudP2Name.text = $"{rivN}  {rivalProgress}";
                }
            }

            Color myPipOn = localTeam == 0 ? ColInk : ColGold;
            Color rivalPipOn = localTeam == 0 ? ColGold : ColInk;
            Color pipOff = new Color(1f, 1f, 1f, 0.24f);
            for (int i = 0; i < 9; i++)
            {
                if (_hudP1Pips[i] != null)
                {
                    _hudP1Pips[i].color = i < myPocketed ? myPipOn : pipOff;
                }
                if (_hudP2Pips[i] != null)
                {
                    _hudP2Pips[i].color = i < rivalPocketed ? rivalPipOn : pipOff;
                }
            }

            if (!_matchState.IsFinished && _hudToastText != null && string.IsNullOrEmpty(_hudToastText.text))
            {
                if (isClassicQueen && myPocketed == 8 && _matchState.QueenState == QueenState.OnBoard)
                {
                    _hudToastText.text = "POCKET QUEEN BEFORE LAST COIN!";
                    _hudToastText.color = ColCrimsonSoftText;
                }
                else if (myPocketed == 8 && (!isClassicQueen || myCoveredQueen))
                {
                    _hudToastText.text = "LAST COIN TO WIN!";
                    _hudToastText.color = ColGold;
                }
            }

            // Dedicated 10th Red Queen Medallion Pip State (OnBoard -> subtle ruby, PendingCover -> gold glow, Covered -> vibrant ruby)
            bool showQueenSlot = _matchState.Mode == CarromMode.ClassicQueen;
            if (_hudP1QueenPip != null)
            {
                _hudP1QueenPip.gameObject.SetActive(showQueenSlot);
                if (showQueenSlot)
                {
                    bool p1Covered = (localTeam == 0 && _matchState.QueenState == QueenState.CoveredTeam0)
                        || (localTeam == 1 && _matchState.QueenState == QueenState.CoveredTeam1);
                    bool p1Pending = (localTeam == 0 && _matchState.QueenState == QueenState.PendingCoverTeam0)
                        || (localTeam == 1 && _matchState.QueenState == QueenState.PendingCoverTeam1);
                    bool rivalCovered = (localTeam == 0 && _matchState.QueenState == QueenState.CoveredTeam1)
                        || (localTeam == 1 && _matchState.QueenState == QueenState.CoveredTeam0);
                    _hudP1QueenPip.color = p1Covered
                        ? Color.white
                        : p1Pending
                            ? new Color(1f, 0.88f, 0.45f, 0.98f)
                            : rivalCovered
                                ? new Color(0.45f, 0.16f, 0.22f, 0.14f)
                                : new Color(0.85f, 0.35f, 0.44f, 0.30f);
                }
            }
            if (_hudP2QueenPip != null)
            {
                _hudP2QueenPip.gameObject.SetActive(showQueenSlot);
                if (showQueenSlot)
                {
                    bool p2Covered = (localTeam == 0 && _matchState.QueenState == QueenState.CoveredTeam1)
                        || (localTeam == 1 && _matchState.QueenState == QueenState.CoveredTeam0);
                    bool p2Pending = (localTeam == 0 && _matchState.QueenState == QueenState.PendingCoverTeam1)
                        || (localTeam == 1 && _matchState.QueenState == QueenState.PendingCoverTeam0);
                    bool myCovered = (localTeam == 0 && _matchState.QueenState == QueenState.CoveredTeam0)
                        || (localTeam == 1 && _matchState.QueenState == QueenState.CoveredTeam1);
                    _hudP2QueenPip.color = p2Covered
                        ? Color.white
                        : p2Pending
                            ? new Color(1f, 0.88f, 0.45f, 0.98f)
                            : myCovered
                                ? new Color(0.45f, 0.16f, 0.22f, 0.14f)
                                : new Color(0.85f, 0.35f, 0.44f, 0.30f);
                }
            }

            bool myTurn = _matchState.ActiveSeat == _localSeat;
            Color offBarCol = new Color(1f, 1f, 1f, 0f);
            if (is4P)
            {
                bool p2Turn = _matchState.ActiveSeat == s2;
                bool p3Turn = _matchState.ActiveSeat == sPartner;
                bool p4Turn = _matchState.ActiveSeat == sRival2;
                if (_hudP1TurnBar != null) _hudP1TurnBar.color = myTurn ? ColEmeraldBright : offBarCol;
                if (_hudP2TurnBar != null) _hudP2TurnBar.color = p2Turn ? ColGold : offBarCol;
                if (_hudP3TurnBar != null) _hudP3TurnBar.color = p3Turn ? ColEmeraldBright : offBarCol;
                if (_hudP4TurnBar != null) _hudP4TurnBar.color = p4Turn ? ColGold : offBarCol;
            }
            else
            {
                if (_hudP1TurnBar != null) _hudP1TurnBar.color = myTurn ? ColEmeraldBright : offBarCol;
                if (_hudP2TurnBar != null) _hudP2TurnBar.color = !myTurn ? ColGold : offBarCol;
                if (_hudP3TurnBar != null) _hudP3TurnBar.color = offBarCol;
                if (_hudP4TurnBar != null) _hudP4TurnBar.color = offBarCol;
            }
            if (_hudTurnLabel != null) _hudTurnLabel.text = myTurn ? "YOUR TURN" : $"SEAT {_matchState.ActiveSeat + 1}";

            if (_hudQueenPillText != null)
            {
                bool myPendingQueen = (localTeam == 0 && _matchState.QueenState == QueenState.PendingCoverTeam0)
                    || (localTeam == 1 && _matchState.QueenState == QueenState.PendingCoverTeam1);
                bool rivalPendingQueen = (localTeam == 0 && _matchState.QueenState == QueenState.PendingCoverTeam1)
                    || (localTeam == 1 && _matchState.QueenState == QueenState.PendingCoverTeam0);
                _hudQueenPillText.text = myPendingQueen ? "COVER THE QUEEN (+3)"
                    : rivalPendingQueen ? "RIVAL TO COVER QUEEN"
                    : myCoveredQueen ? "QUEEN COVERED · CLEAR ALL 9"
                    : rivalCoveredQueen ? "RIVAL COVERED QUEEN"
                    : "";
            }

            RefreshTacticalDock();
        }

        private int GetScoreForSeat(int seat)
        {
            if (_matchState == null) return 0;
            int t = CarromEngine.GetTeamForSeat(seat, _matchState.PlayerCount);
            return t == 0 ? _matchState.Team0Score : t == 1 ? _matchState.Team1Score : _matchState.Team2Score;
        }

        private string ShortUpperSeatName(int seat)
        {
            int idx = Mathf.Clamp(seat, 0, 3);
            string raw = idx == _localSeat ? _save.displayName : _matchSeatNames[idx];
            if (string.IsNullOrWhiteSpace(raw)) raw = $"P{idx + 1}";
            raw = raw.Trim().ToUpperInvariant();
            return raw.Length > 7 ? raw.Substring(0, 7) : raw;
        }

        private static bool IsQueenCoveredByTeam(QueenState q, int team)
            => (team == 0 && q == QueenState.CoveredTeam0)
            || (team == 1 && q == QueenState.CoveredTeam1)
            || (team == 2 && q == QueenState.CoveredTeam2);

        private static bool IsQueenPendingByTeam(QueenState q, int team)
            => (team == 0 && q == QueenState.PendingCoverTeam0)
            || (team == 1 && q == QueenState.PendingCoverTeam1)
            || (team == 2 && q == QueenState.PendingCoverTeam2);

        private void UpdateGameplayHud3Player()
        {
            if (_matchState == null) return;
            int s0 = _localSeat;
            int sRight = (_localSeat + 1) % 3;
            int sThird = (_localSeat + 2) % 3;

            int sc0 = GetScoreForSeat(s0);
            int scRight = GetScoreForSeat(sRight);
            int scThird = GetScoreForSeat(sThird);

            bool q0 = IsQueenCoveredByTeam(_matchState.QueenState, s0);
            bool qRight = IsQueenCoveredByTeam(_matchState.QueenState, sRight);
            bool qThird = IsQueenCoveredByTeam(_matchState.QueenState, sThird);
            bool isFreestyle = _matchState.Mode == CarromMode.Freestyle;
            string unit = isFreestyle ? " PTS" : "";

            if (_hudP1CoinTypeImg != null) _hudP1CoinTypeImg.gameObject.SetActive(false);
            if (_hudP2CoinTypeImg != null) _hudP2CoinTypeImg.gameObject.SetActive(false);

            string p1Base = string.IsNullOrWhiteSpace(_save.displayName) ? CarromLocalization.T("hud_you") : _save.displayName.Trim();
            if (p1Base.Length > 9) p1Base = p1Base.Substring(0, 9);
            if (_hudP1Name != null) _hudP1Name.text = q0 ? $"{p1Base}  {sc0}{unit}+Q" : $"{p1Base}  {sc0}{unit}";

            string p2Base = !string.IsNullOrEmpty(_matchSeatNames[sRight]) ? _matchSeatNames[sRight].Trim() : $"P{sRight + 1}";
            if (p2Base.Length > 9) p2Base = p2Base.Substring(0, 9);
            bool p2Left = (_matchState.EliminatedMask & (1 << sRight)) != 0;
            if (_hudP2Name != null) _hudP2Name.text = p2Left ? $"{p2Base} · LEFT" : (qRight ? $"{p2Base}  {scRight}{unit}+Q" : $"{p2Base}  {scRight}{unit}");

            if (_hudP3Name != null)
            {
                string p3Base = !string.IsNullOrEmpty(_matchSeatNames[sThird]) ? _matchSeatNames[sThird].Trim() : $"P{sThird + 1}";
                if (p3Base.Length > 7) p3Base = p3Base.Substring(0, 7);
                _hudP3Name.text = p3Base;
            }
            if (_hudP3ScoreText != null)
            {
                bool p3Left = (_matchState.EliminatedMask & (1 << sThird)) != 0;
                _hudP3ScoreText.text = p3Left ? "LEFT" : (qThird ? $"{scThird}+Q" : $"{scThird}");
                _hudP3ScoreText.color = p3Left ? ColCrimsonSoftText : (qThird ? ColGold : ColInk);
            }
            if (_hudP3QueenBadge != null)
            {
                bool showQ3 = _matchState.Mode == CarromMode.ClassicQueen && (qThird || IsQueenPendingByTeam(_matchState.QueenState, sThird));
                _hudP3QueenBadge.gameObject.SetActive(showQ3);
            }

            Color pipOff = new Color(1f, 1f, 1f, 0.24f);
            int p1Fill = isFreestyle ? Mathf.Clamp(sc0 / 15, 0, 9) : Mathf.Clamp(sc0, 0, 9);
            int p2Fill = isFreestyle ? Mathf.Clamp(scRight / 15, 0, 9) : Mathf.Clamp(scRight, 0, 9);
            for (int i = 0; i < 9; i++)
            {
                if (_hudP1Pips[i] != null) _hudP1Pips[i].color = i < p1Fill ? ColEmeraldBright : pipOff;
                if (_hudP2Pips[i] != null) _hudP2Pips[i].color = i < p2Fill ? ColGold : pipOff;
            }

            bool showQueenSlot = _matchState.Mode == CarromMode.ClassicQueen;
            if (_hudP1QueenPip != null)
            {
                _hudP1QueenPip.gameObject.SetActive(showQueenSlot);
                if (showQueenSlot)
                {
                    _hudP1QueenPip.color = q0 ? Color.white : IsQueenPendingByTeam(_matchState.QueenState, s0) ? new Color(1f, 0.88f, 0.45f, 0.98f) : new Color(0.85f, 0.35f, 0.44f, 0.30f);
                }
            }
            if (_hudP2QueenPip != null)
            {
                _hudP2QueenPip.gameObject.SetActive(showQueenSlot);
                if (showQueenSlot)
                {
                    _hudP2QueenPip.color = qRight ? Color.white : IsQueenPendingByTeam(_matchState.QueenState, sRight) ? new Color(1f, 0.88f, 0.45f, 0.98f) : new Color(0.85f, 0.35f, 0.44f, 0.30f);
                }
            }

            bool myTurn = _matchState.ActiveSeat == s0;
            bool rightTurn = _matchState.ActiveSeat == sRight;
            bool thirdTurn = _matchState.ActiveSeat == sThird;
            if (_hudP1TurnBar != null) _hudP1TurnBar.color = myTurn ? ColEmeraldBright : new Color(1f, 1f, 1f, 0f);
            if (_hudP2TurnBar != null) _hudP2TurnBar.color = rightTurn ? ColGold : new Color(1f, 1f, 1f, 0f);
            if (_hudP3TurnBar != null) _hudP3TurnBar.color = thirdTurn ? new Color(0.45f, 0.88f, 1f, 1f) : new Color(1f, 1f, 1f, 0f);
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

        public static void ResolveFourPlayerHudSeats(
            int localSeat,
            out int p1Seat,
            out int p2Seat,
            out int partnerSeat,
            out int rival2Seat)
        {
            int safe = ((localSeat % 4) + 4) % 4;
            p1Seat = safe;
            p2Seat = (safe + 1) % 4;
            partnerSeat = (safe + 2) % 4;
            rival2Seat = (safe + 3) % 4;
        }

        public static string FormatSeatHudLabel(
            int seatIndex,
            int localSeat,
            string localDisplayName,
            string[] seatNames,
            int maxLen = 12)
        {
            int idx = Mathf.Clamp(seatIndex, 0, 3);
            string raw = (idx == localSeat && !string.IsNullOrWhiteSpace(localDisplayName))
                ? localDisplayName.Trim()
                : (seatNames != null && idx < seatNames.Length ? seatNames[idx] : null);
            if (string.IsNullOrWhiteSpace(raw)) raw = $"Player {idx + 1}";
            raw = raw.Trim();
            return (maxLen > 0 && raw.Length > maxLen) ? raw.Substring(0, maxLen) : raw;
        }

        public static void ComputeHudRow2Anchors(
            int playerCount,
            out Vector2 p3Min,
            out Vector2 p3Max,
            out Vector2 clockMin,
            out Vector2 clockMax,
            out Vector2 p4Min,
            out Vector2 p4Max)
        {
            if (playerCount == 4)
            {
                p3Min = new Vector2(0.025f, 0.854f);
                p3Max = new Vector2(0.322f, 0.902f);
                clockMin = new Vector2(0.330f, 0.860f);
                clockMax = new Vector2(0.670f, 0.898f);
                p4Min = new Vector2(0.678f, 0.854f);
                p4Max = new Vector2(0.975f, 0.902f);
                return;
            }
            if (playerCount == 3)
            {
                p3Min = new Vector2(0.025f, 0.858f);
                p3Max = new Vector2(0.334f, 0.902f);
                clockMin = new Vector2(0.346f, 0.862f);
                clockMax = new Vector2(0.680f, 0.898f);
                p4Min = clockMax;
                p4Max = clockMax;
                return;
            }
            p3Min = Vector2.zero;
            p3Max = Vector2.zero;
            clockMin = new Vector2(0.320f, 0.862f);
            clockMax = new Vector2(0.680f, 0.898f);
            p4Min = Vector2.zero;
            p4Max = Vector2.zero;
        }

        private void RefreshAllMatchAvatarsForCurrentMode()
        {
            if (_matchState == null) return;
            int pCount = _matchState.PlayerCount;
            if (pCount == 4)
            {
                ResolveFourPlayerHudSeats(_localSeat, out int s1, out int s2, out int s3, out int s4);
                string n1 = FormatSeatHudLabel(s1, _localSeat, _isPassAndPlay ? null : _save.displayName, _matchSeatNames, 16);
                string n2 = FormatSeatHudLabel(s2, _localSeat, null, _matchSeatNames, 16);
                string n3 = FormatSeatHudLabel(s3, _localSeat, null, _matchSeatNames, 16);
                string n4 = FormatSeatHudLabel(s4, _localSeat, null, _matchSeatNames, 16);
                string a1 = _isPassAndPlay ? "" : (!string.IsNullOrEmpty(_matchSeatAvatarUrls[s1]) ? _matchSeatAvatarUrls[s1] : _save.avatarUrl);
                RefreshMatchAvatars(a1, _matchSeatAvatarUrls[s2], n1, n2, s2 + 1);
                RefreshAuxiliarySeatAvatar(_hudP3AvatarImg, _hudP3AvatarInit, _matchSeatAvatarUrls[s3], n3, s3);
                RefreshAuxiliarySeatAvatar(_hudP4AvatarImg, _hudP4AvatarInit, _matchSeatAvatarUrls[s4], n4, s4);
            }
            else if (pCount == 3)
            {
                int sRight = (_localSeat + 1) % 3;
                int sThird = (_localSeat + 2) % 3;
                string n3 = FormatSeatHudLabel(sThird, _localSeat, null, _matchSeatNames, 16);
                RefreshMatchAvatars(_save.avatarUrl, _matchSeatAvatarUrls[sRight], _save.displayName, _matchSeatNames[sRight], sRight + 1);
                RefreshAuxiliarySeatAvatar(_hudP3AvatarImg, _hudP3AvatarInit, _matchSeatAvatarUrls[sThird], n3, sThird);
            }
            else
            {
                int sOpp = (_localSeat + 1) % 2;
                string oppUrl = _isOnlineMatch ? _matchSeatAvatarUrls[sOpp] : "";
                string oppName = _isOnlineMatch ? _matchSeatNames[sOpp] : _hudRivalDisplayName;
                RefreshMatchAvatars(_isPassAndPlay ? "" : _save.avatarUrl, oppUrl, _isPassAndPlay ? "Player 1" : _save.displayName, oppName, sOpp + 1);
            }
        }

        private void RefreshAuxiliarySeatAvatar(Image img, TMP_Text initText, string avatarUrl, string seatName, int seatSeed)
        {
            Sprite fallback = LoadCharacterPortrait(1 + (Mathf.Abs(seatSeed) % 3)) ?? CarromAvatarLoader.GetDefaultCircularCrest(Mathf.Abs(seatSeed));
            if (initText != null)
            {
                string trimmed = string.IsNullOrWhiteSpace(seatName) ? $"P{seatSeed + 1}" : seatName.Trim();
                initText.text = trimmed.Substring(0, Math.Min(2, trimmed.Length)).ToUpperInvariant();
                initText.gameObject.SetActive(fallback == null);
            }
            if (img == null) return;
            if (CarromAvatarLoader.IsTrustedAvatarUrl(avatarUrl))
            {
                StartCoroutine(CarromAvatarLoader.LoadCircularAvatarRoutine(avatarUrl, img, Mathf.Abs(seatSeed), loadedRemote =>
                {
                    if (!loadedRemote && fallback != null) img.sprite = fallback;
                    if (initText != null) initText.gameObject.SetActive(!loadedRemote && fallback == null);
                }));
            }
            else
            {
                img.sprite = fallback;
                img.color = Color.white;
            }
        }

        private void RefreshMatchAvatars(string p1AvatarUrl, string p2AvatarUrl, string p1Name, string p2Name, int p2Seed = 1)
        {
            Sprite p1Fallback = LoadCharacterPortrait(0);
            Sprite p2Fallback = LoadCharacterPortrait(1 + (Mathf.Abs(p2Seed) % 3));
            if (_hudP1AvatarInit != null)
            {
                string init1 = string.IsNullOrWhiteSpace(p1Name) ? "P1" : p1Name.Trim().Substring(0, Math.Min(2, p1Name.Trim().Length)).ToUpperInvariant();
                _hudP1AvatarInit.text = init1;
                _hudP1AvatarInit.gameObject.SetActive(p1Fallback == null);
            }
            if (_hudP2AvatarInit != null)
            {
                string init2 = string.IsNullOrWhiteSpace(p2Name) ? "P2" : p2Name.Trim().Substring(0, Math.Min(2, p2Name.Trim().Length)).ToUpperInvariant();
                _hudP2AvatarInit.text = init2;
                _hudP2AvatarInit.gameObject.SetActive(p2Fallback == null);
            }
            if (_hudP1AvatarImg != null)
            {
                if (CarromAvatarLoader.IsTrustedAvatarUrl(p1AvatarUrl))
                {
                    StartCoroutine(CarromAvatarLoader.LoadCircularAvatarRoutine(p1AvatarUrl, _hudP1AvatarImg, 2, loadedRemote =>
                    {
                        if (!loadedRemote && p1Fallback != null) _hudP1AvatarImg.sprite = p1Fallback;
                        if (_hudP1AvatarInit != null) _hudP1AvatarInit.gameObject.SetActive(!loadedRemote && p1Fallback == null);
                    }));
                }
                else
                {
                    _hudP1AvatarImg.sprite = p1Fallback ?? CarromAvatarLoader.GetDefaultCircularCrest(2);
                    _hudP1AvatarImg.color = Color.white;
                }
            }
            if (_hudP2AvatarImg != null)
            {
                if (CarromAvatarLoader.IsTrustedAvatarUrl(p2AvatarUrl))
                {
                    StartCoroutine(CarromAvatarLoader.LoadCircularAvatarRoutine(p2AvatarUrl, _hudP2AvatarImg, p2Seed, loadedRemote =>
                    {
                        if (!loadedRemote && p2Fallback != null) _hudP2AvatarImg.sprite = p2Fallback;
                        if (_hudP2AvatarInit != null) _hudP2AvatarInit.gameObject.SetActive(!loadedRemote && p2Fallback == null);
                    }));
                }
                else
                {
                    _hudP2AvatarImg.sprite = p2Fallback ?? CarromAvatarLoader.GetDefaultCircularCrest(p2Seed);
                    _hudP2AvatarImg.color = Color.white;
                }
            }
        }

        private void ShowVictoryPodium(bool won, int score0, int score1, int eloDelta, int coinsWon)
        {
            if (!_isQaCaptureActive && _activeScreenId != "play" && _activeScreenId != "vs") return;
            StopMatchIntroCountdown();
            _doubleCoinsClaimed = false;
            _lastMatchWon = won;
            _lastMatchCoinsWon = coinsWon;
            _lastMatchEloDelta = eloDelta;
            _lastMatchQueenCovered = _matchState != null &&
                (_matchState.QueenState == QueenState.CoveredTeam0
                 || _matchState.QueenState == QueenState.CoveredTeam1
                 || _matchState.QueenState == QueenState.CoveredTeam2);

            CityClubDef club = CityClubs[Math.Max(0, Math.Min(CityClubs.Length - 1, _activeMatchClubIndex))];
            string locClubName = CarromLocalization.GetClubName(club.Id, club.Name);
            _vicTitleText.text = won ? CarromLocalization.T("vic_victory") : CarromLocalization.T("vic_match_complete");
            _vicTitleText.color = won ? ColGold : ColInk;
            _vicSubtitleText.text = _matchState != null && _matchState.Mode == CarromMode.TrickShot
                ? $"{CarromLocalization.Tf("tricks_board_fmt", _matchState.TrickShotId, _matchState.TrickMaxShots)} · {_matchState.TrickStarsEarned}"
                : (_activeMatchIsPrivateFree
                    ? $"{locClubName} · {CarromLocalization.T("lobby_private_table")}"
                    : CarromLocalization.Tf("vic_club_shots_fmt", locClubName, _matchState?.ShotCount ?? 0));
            if (_matchState != null && _matchState.PlayerCount == 3)
            {
                _vicScoreText.text = $"{score0}  ·  {score1}  ·  {_matchState.Team2Score}";
                _vicScoreText.enableAutoSizing = true;
                _vicScoreText.fontSizeMin = 28f;
                _vicScoreText.fontSizeMax = 54f;
                if (!won && _matchState.WinnerTeam >= 0 && _matchState.WinnerTeam < 3)
                {
                    string wName = _matchSeatNames[_matchState.WinnerTeam].ToUpperInvariant();
                    _vicSubtitleText.text = $"{wName} WON · 3 PLAYERS";
                }
            }
            else
            {
                _vicScoreText.text = $"{score0}  —  {score1}";
            }
            _vicEloText.text = eloDelta >= 0 ? $"+{eloDelta}" : eloDelta.ToString();
            _vicEloText.color = eloDelta >= 0 ? ColEmeraldBright : ColCrimsonSoftText;
            _vicCoinsText.text = $"+{coinsWon:N0}";
            _vicQueenBadgeText.text = _lastMatchQueenCovered ? CarromLocalization.T("vic_queen_covered") : CarromLocalization.T("vic_clean_finish");
            if (_vicRematchBtnTitle != null)
                _vicRematchBtnTitle.text = CarromLocalization.T("vic_rematch");
            if (_vicDoubleCoinsBtnTitle != null)
                _vicDoubleCoinsBtnTitle.text = (won && coinsWon > 0) ? CarromLocalization.T("vic_double_coins") : CarromLocalization.T("vic_consolation");
            if (_vicDoubleCoinsBtnSub != null)
                _vicDoubleCoinsBtnSub.text = (won && coinsWon > 0) ? CarromLocalization.T("vic_double_coins_sub") : CarromLocalization.T("vic_consolation_sub");

            RefreshAllHudLabels();
            ShowScreen("victory");
            if (!_isQaCaptureActive && _matchState != null)
            {
                CarromAnalytics.LogMatchComplete(
                    _matchState.Mode.ToString(),
                    _matchState.PlayerCount,
                    ResolveMatchAnalyticsType(),
                    club.Id,
                    _activeMatchIsPrivateFree,
                    won,
                    score0,
                    score1,
                    eloDelta,
                    coinsWon,
                    _lastMatchQueenCovered,
                    _matchState.ShotCount);
            }
            if (_vicCoinsRollCo != null)
            {
                StopCoroutine(_vicCoinsRollCo);
                _vicCoinsRollCo = null;
            }
            // Show 1 post-match ad when the match finishes; Go Home (CLUB LOUNGE) then redirects directly to Lobby with zero ad.
            _pendingPostMatchInterstitial = false;
            Action playVictoryCelebration = () =>
            {
                if (_activeScreenId != "victory") return;
                if (won) _sound?.PlayVictory(); else _sound?.PlayFoul();
                if (!_isQaCaptureActive && coinsWon > 0 && isActiveAndEnabled)
                {
                    if (_vicCoinsRollCo != null) StopCoroutine(_vicCoinsRollCo);
                    _vicCoinsRollCo = StartCoroutine(AnimateVictoryPotRollUpRoutine(coinsWon));
                }
            };
            if (!_isQaCaptureActive && _adMob != null)
            {
                _adMob.RecordCompletedMatchAndShowInterstitialThen(playVictoryCelebration, "post_match_interstitial");
            }
            else
            {
                playVictoryCelebration();
            }
        }

        private IEnumerator AnimateVictoryPotRollUpRoutine(int targetCoins)
        {
            const float dur = 0.60f;
            float t = 0f;
            int lastClinkBand = -1;
            while (t < dur)
            {
                if (_doubleCoinsClaimed || _vicCoinsText == null || _victoryScreen == null || !_victoryScreen.activeSelf)
                {
                    _vicCoinsRollCo = null;
                    yield break;
                }
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                int cur = Mathf.RoundToInt(Mathf.Lerp(0f, targetCoins, ease));
                _vicCoinsText.text = $"+{cur:N0}";
                int band = Mathf.FloorToInt(u * 4f);
                if (band > lastClinkBand && band < 4)
                {
                    lastClinkBand = band;
                    _sound?.PlayCoinClink(0.96f + band * 0.045f);
                }
                yield return null;
            }
            if (!_doubleCoinsClaimed && _vicCoinsText != null)
            {
                _vicCoinsText.text = $"+{targetCoins:N0}";
            }
            _vicCoinsRollCo = null;
        }

        private string ResolveMatchAnalyticsType()
        {
            if (_matchState != null && _matchState.Mode == CarromMode.TrickShot) return "trick_shot";
            if (_isOnlineMatch) return _activeMatchIsPrivateFree ? "private_online" : "online_club";
            return _isPassAndPlay ? "pass_and_play" : "vs_bot";
        }

        public static bool ShouldAcceptOnlineMatchFinished(
            string activeScreenId,
            bool isOnlineMatch,
            bool hasMatchState,
            string incomingMatchId,
            string lastDismissedMatchId)
        {
            if (!isOnlineMatch || !hasMatchState) return false;
            if (activeScreenId != "play" && activeScreenId != "vs") return false;
            if (!string.IsNullOrEmpty(incomingMatchId) &&
                !string.IsNullOrEmpty(lastDismissedMatchId) &&
                string.Equals(incomingMatchId, lastDismissedMatchId, StringComparison.Ordinal))
            {
                return false;
            }
            return true;
        }

        public static bool ShouldAutoRejoinFromRoomStateSync(
            string activeScreenId,
            bool hasMatchState,
            bool stateIsFinished)
        {
            if (hasMatchState || stateIsFinished) return false;
            return true;
        }

        private void ClearExitedMatchState(bool sendLeaveRoomIfOnline)
        {
            if (sendLeaveRoomIfOnline && _isOnlineMatch && _ws != null && _ws.IsConnected)
            {
                _ws.SendJson("{\"type\":\"LEAVE_ROOM\"}");
            }
            if (!string.IsNullOrEmpty(_lastOnlineMatchId))
            {
                _lastDismissedOnlineMatchId = _lastOnlineMatchId;
            }
            if (_matchFinishTransitionCo != null)
            {
                StopCoroutine(_matchFinishTransitionCo);
                _matchFinishTransitionCo = null;
            }
            if (_vicCoinsRollCo != null)
            {
                StopCoroutine(_vicCoinsRollCo);
                _vicCoinsRollCo = null;
            }
            CancelOfflineBotTurn();
            StopMatchIntroCountdown();
            _tabletop3D?.CancelLiveAnimationForSync();
            _isOnlineMatch = false;
            _isPassAndPlay = false;
            _isVsBotOffline = false;
            _matchState = null;
            _pendingMatchFinishedDto = null;
            _pendingAuthoritativeState = null;
            _pendingRemoteShots.Clear();
            _localShotInFlight = false;
            _localShotAnimDoneAt = -1f;
            _pendingFocusResync = false;
            _activeRoomCode = "";
            _opponentLeftVictory = false;
        }

        private void AcknowledgeMatchResultAndMaybeShowInterstitial(Action onAfterAd = null)
        {
            if (!_pendingPostMatchInterstitial)
            {
                onAfterAd?.Invoke();
                return;
            }
            _pendingPostMatchInterstitial = false;
            if (_adMob == null)
            {
                onAfterAd?.Invoke();
                return;
            }
            if (onAfterAd != null)
            {
                _adMob.RecordCompletedMatchAndShowInterstitialThen(onAfterAd);
            }
            else
            {
                _adMob.RecordCompletedMatchAndTryShowInterstitial();
            }
        }

        private void TryShowActionNativeAd(string placementId)
        {
            if (_adMob == null) return;
            _adMob.ShowStrictNativeAdThen(placementId, null, countdownSec: 3);
        }

        // ==================== SCREEN NAVIGATION & MODAL BANNER GUARD ====================

        private string _activeScreenId = "lobby";

        private bool IsAnyModalOpen()
        {
            return (_offlinePickerModal != null && _offlinePickerModal.activeSelf)
                || (_spinnerModal != null && _spinnerModal.activeSelf)
                || (_bucketModal != null && _bucketModal.activeSelf)
                || (_chestsModal != null && _chestsModal.activeSelf)
                || (_socialConnectModal != null && _socialConnectModal.activeSelf)
                || (_settingsModal != null && _settingsModal.activeSelf)
                || (_adSmokeModal != null && _adSmokeModal.activeSelf)
                || (_languageModal != null && _languageModal.activeSelf)
                || (_leaveConfirmModal != null && _leaveConfirmModal.activeSelf)
                || (_privateRoomModal != null && _privateRoomModal.activeSelf)
                || (_rematchInviteModal != null && _rematchInviteModal.activeSelf)
                || (_forceUpdateModal != null && _forceUpdateModal.activeSelf)
                || (_maintenanceModal != null && _maintenanceModal.activeSelf)
                || (_deleteAccountModal != null && _deleteAccountModal.activeSelf)
                || (_dailyStreakModal != null && _dailyStreakModal.activeSelf)
                || (_dailyMissionsModal != null && _dailyMissionsModal.activeSelf)
                || (_coinRescueModal != null && _coinRescueModal.activeSelf);
        }

        private void SetModalVisible(GameObject modal, bool visible)
        {
            if (modal != null)
            {
                if (_modalAnimCoroutines.TryGetValue(modal, out Coroutine prevCo) && prevCo != null)
                {
                    StopCoroutine(prevCo);
                    _modalAnimCoroutines.Remove(modal);
                }

                modal.SetActive(visible);
                if (visible)
                {
                    var cg = modal.GetComponent<CanvasGroup>();
                    if (cg == null) cg = modal.AddComponent<CanvasGroup>();
                    Transform cardTr = modal.transform.childCount > 0 ? modal.transform.GetChild(0) : null;

                    if (_isQaCaptureActive || !isActiveAndEnabled)
                    {
                        cg.alpha = 1f;
                        if (cardTr != null) cardTr.localScale = Vector3.one;
                    }
                    else
                    {
                        _modalAnimCoroutines[modal] = StartCoroutine(AnimateModalPopInRoutine(modal, cg, cardTr));
                    }
                }
            }
            SyncBannerVisibilityForCurrentView();
            UpdateScreenWakeLock();
        }

        private IEnumerator AnimateModalPopInRoutine(GameObject modal, CanvasGroup cg, Transform cardTr)
        {
            const float dur = 0.18f;
            float t = 0f;
            while (t < dur)
            {
                if (modal == null || !modal.activeSelf) break;
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                if (cg != null) cg.alpha = ease;
                if (cardTr != null)
                {
                    float s = Mathf.Lerp(0.91f, 1.00f, ease);
                    cardTr.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }
            if (cg != null) cg.alpha = 1f;
            if (cardTr != null) cardTr.localScale = Vector3.one;
            if (modal != null) _modalAnimCoroutines.Remove(modal);
        }

        public static bool ShouldReserveFixedTopBannerDock(string screenId, bool isOnlineMatch = false)
        {
            // Never reserve empty banner space when no banner is loaded (collapses cleanly to 0px).
            return false;
        }

        public static int ComputeReservedTopBannerPx(int screenHeightPx, float screenDpi)
        {
            return 0;
        }

        public static int ComputeEffectiveBannerInsetPx(int reportedBannerPx, float screenDpi, int screenHeightPx)
        {
            if (reportedBannerPx <= 0 || screenHeightPx <= 0) return 0;
            float density = screenDpi >= 160f ? (screenDpi / 160f) : (Application.isMobilePlatform ? 2.5f : 1.0f);
            int minCompactPx = Mathf.RoundToInt(50f * density);
            int maxCompactPx = Mathf.RoundToInt(56f * density);
            int clampedBannerPx = Mathf.Clamp(reportedBannerPx, minCompactPx, maxCompactPx);
            int hairlineGuardPx = Mathf.RoundToInt(4f * density);
            return clampedBannerPx + hairlineGuardPx;
        }

        public static bool ShouldBannerBeAtTopForScreen(string screenId, bool isOnlineMatch = false)
        {
            return screenId == "play";
        }

        public static bool ShouldShowCarromBannerForScreen(string screenId, bool anyModalOpen, bool isOnlineMatch = false)
        {
            if (anyModalOpen || string.IsNullOrEmpty(screenId)) return false;
            return screenId == "lobby" || screenId == "tricks" || screenId == "kitbag" || screenId == "ranks" || screenId == "play";
        }

        private void SyncBannerVisibilityForCurrentView()
        {
            if (_adMob != null)
            {
                bool isPlay = _activeScreenId == "play";
                bool atTop = ShouldBannerBeAtTopForScreen(_activeScreenId, _isOnlineMatch);
                bool isBannerAllowedScreen = ShouldShowCarromBannerForScreen(_activeScreenId, IsAnyModalOpen(), _isOnlineMatch);
                _adMob.ApplyScreenBannerState(isPlay, atTop, allowTopInGameplay: isPlay, modalOpen: !isBannerAllowedScreen);
            }
            RefreshBannerDockLayout();
        }

        private void ShowScreen(string id)
        {
            _activeScreenId = id;
            bool isPlay = id == "play";
            if (!isPlay)
            {
                CancelOfflineBotTurn();
                StopMatchIntroCountdown();
                if (_matchFinishTransitionCo != null)
                {
                    StopCoroutine(_matchFinishTransitionCo);
                    _matchFinishTransitionCo = null;
                }
                if (id != "vs")
                {
                    _pendingMatchFinishedDto = null;
                }
            }
            if (id != "vs")
            {
                if (_vsLockLaunchCo != null) { StopCoroutine(_vsLockLaunchCo); _vsLockLaunchCo = null; }
                _vsMatchLocked = false;
                _vsIsPublicSearch = false;
                _pendingAutoQueueOnConnect = false;
                _pendingQueueConnectStartedAt = -1f;
                _vsQueueAcked = false;
            }
            if (id != "tour" && _tourStatusBanner != null)
            {
                _tourStatusBanner.SetActive(false);
                _tourStatusHideAtUnscaledTime = -1f;
            }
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
                    Sprite bgSp = LoadArt(id == "victory" ? "Backdrops/bg_victory_sunburst" : "Backdrops/bg_royal_lobby");
                    if (bgSp == null) bgSp = ProceduralCarromPieces3D.GetRoyalSapphireBackdropSprite();
                    if (bgSp != null) _loungeBackdropImg.sprite = bgSp;
                }
            }
            if (_loungeVignetteImg != null)
            {
                _loungeVignetteImg.enabled = !isPlay;
                _loungeVignetteImg.color = id == "victory"
                    ? new Color(0.02f, 0.05f, 0.14f, 0.14f)
                    : new Color(0.02f, 0.05f, 0.14f, 0.24f);
            }

            _tabletop3D?.SetTableVisible(isPlay);
            _sound?.SetInMatch(isPlay);

            _isSpinnerSpinning = false;
            _pendingPrivateAction = 0;
            _pendingPrivateStartedAt = -1f;
            if (!isPlay && id != "vs")
            {
                ClearPrivateWaitingRoomState();
            }
            if (_offlinePickerModal != null) _offlinePickerModal.SetActive(false);
            if (_spinnerModal != null) _spinnerModal.SetActive(false);
            if (_bucketModal != null) _bucketModal.SetActive(false);
            if (_chestsModal != null) _chestsModal.SetActive(false);
            if (_socialConnectModal != null) _socialConnectModal.SetActive(false);
            if (_settingsModal != null) _settingsModal.SetActive(false);
            if (_leaveConfirmModal != null) _leaveConfirmModal.SetActive(false);
            if (_privateRoomModal != null) _privateRoomModal.SetActive(false);
            if (_rematchInviteModal != null) _rematchInviteModal.SetActive(false);
            if (_deleteAccountModal != null) _deleteAccountModal.SetActive(false);
            if (_dailyStreakModal != null) _dailyStreakModal.SetActive(false);
            if (_dailyMissionsModal != null) _dailyMissionsModal.SetActive(false);
            if (_coinRescueModal != null) _coinRescueModal.SetActive(false);
            if (_queenCelebrationBanner != null) _queenCelebrationBanner.SetActive(false);

            SyncBannerVisibilityForCurrentView();
            if (id == "lobby")
            {
                _adMob?.WarmUpNativeAdIfEligible();
                _adMob?.WarmUpInterstitialIfEligible();
            }
            UpdateScreenWakeLock();

            bool showTabBar = id == "lobby" || id == "tricks" || id == "kitbag" || id == "ranks";
            _tabBar.SetActive(showTabBar);
            UpdateTabBarHighlight(id);

            if (id == "tour")
            {
                if (_citySwipeCarousel != null) _citySwipeCarousel.SnapTo(_selectedClubIndex, instant: true);
                RefreshTourCards();
                RefreshClubLiveCountsFromServer();
            }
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
                bool active = ids[i] == activeId;
                Color c = active ? ColGold : ColInkSub;
                if (_tabLabels[i] != null) _tabLabels[i].color = c;
                if (_tabIcons[i] != null) _tabIcons[i].color = c;
                if (_tabSurfaces[i] != null)
                {
                    _tabSurfaces[i].Configure(
                        active ? ColCardWarmTop : ColCardBot,
                        active ? ColCardTop : ColBgDeep,
                        active ? ColBorderBrass : ColBorderWarm,
                        active ? ColBgDeep : ColBgDeep,
                        0.24f, active ? 0.015f : 0.008f, active ? 0.06f : 0f, active ? 0.22f : 0.08f, 0f);
                }
            }
        }

        private void RefreshAllHudLabels()
        {
            if (_lobbyPlayerName != null) _lobbyPlayerName.text = _save.displayName;
            if (_lobbyEloText != null) _lobbyEloText.text = CarromLocalization.Tf("lv_elo_fmt", _save.playerLevel, _save.eloRating.ToString("N0"));
            bool isLinked = (_save.linkedProviders != null && _save.linkedProviders.Count > 0)
                || (!string.IsNullOrEmpty(_save.provider) && _save.provider != "guest");
            if (_lobbySocialTagText != null)
            {
                _lobbySocialTagText.text = isLinked
                    ? CarromLocalization.T("profile_cloud_safe")
                    : (_cloudAccountRequiresSignIn ? CarromLocalization.T("profile_sign_in") : CarromLocalization.T("profile_link_bonus"));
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
                    if (_lobbyAvatarInit != null) _lobbyAvatarInit.gameObject.SetActive(false);
                }));
            }
            else
            {
                if (_lobbyAvatarImg != null) _lobbyAvatarImg.gameObject.SetActive(false);
                if (_lobbyAvatarInit != null) _lobbyAvatarInit.gameObject.SetActive(false);
            }
            if (_lobbyHeroBoardImg != null)
            {
                int safeLobbyClub = ResolveSafeOfflineClubIndex(_selectedClubIndex, _save.playerLevel, _save.coins);
                string bId = !string.IsNullOrEmpty(_save.equippedBoardId) ? _save.equippedBoardId : CityClubs[safeLobbyClub].BoardId;
                _lobbyHeroBoardImg.sprite = ProceduralCarromBoardBuilder.GetOrCreateArenaPreviewSprite(bId, includeMiniRack: true, resolution: 512);
            }
            if (_lobbyCoinsText != null) _lobbyCoinsText.text = _save.coins.ToString("N0");
            if (_tourCoinsText != null) _tourCoinsText.text = _save.coins.ToString("N0");
            if (_kitBagCoinsHeader != null) _kitBagCoinsHeader.text = _save.coins.ToString("N0");
            if (_tricksStarsHeader != null) _tricksStarsHeader.text = CarromLocalization.Tf("tricks_stars_fmt", CarromSaveStore.GetTotalSagaStars(_save));
            if (_lobbyHeroClubBadge != null)
            {
                _lobbyHeroClubBadge.text = ResolveHeroClubBadgeLabel(_selectedClubIndex, _save.playerLevel, _save.coins);
            }
            RefreshDailyHooksUi();
            RefreshTourCards();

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
                        "silver" => CarromLocalization.T("chests_box_silver"),
                        "gold" => CarromLocalization.T("chests_box_gold"),
                        "emperor" => CarromLocalization.T("chests_box_emperor"),
                        _ => CarromLocalization.T("chests_box_bronze")
                    } : CarromLocalization.T("chests_slot_empty");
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
            if (!string.IsNullOrEmpty(msg) && _tourScreen != null && _tourScreen.activeSelf)
            {
                ShowTourStatus(msg, isError: false);
            }
        }

        private void ShowTourStatus(string msg, bool isError = false, float durationSec = 3.5f)
        {
            if (_tourStatusBanner == null || _tourStatusText == null) return;
            if (string.IsNullOrWhiteSpace(msg))
            {
                _tourStatusBanner.SetActive(false);
                _tourStatusHideAtUnscaledTime = -1f;
                return;
            }
            _tourStatusText.text = msg;
            _tourStatusText.color = isError ? ColCrimsonSoftText : ColGold;
            if (_tourStatusSurface != null)
            {
                Color top = isError ? new Color(0.45f, 0.08f, 0.16f, 0.96f) : ColCardWarmTop;
                Color bot = isError ? new Color(0.24f, 0.04f, 0.09f, 0.98f) : ColBgDeep;
                Color border = isError ? ColCrimson : ColBorderBrass;
                _tourStatusSurface.Configure(top, bot, border, border, 0.36f, 0.011f, 0f, 0.14f, 0f);
            }
            _tourStatusBanner.SetActive(true);
            _tourStatusBanner.transform.SetAsLastSibling();
            _tourStatusHideAtUnscaledTime = Time.unscaledTime + Mathf.Max(1.2f, durationSec);
        }

        // ==================== UI BUILDER (DARK WARM HERITAGE CLUB LOUNGE) ====================

        private void BuildAllScreens()
        {
            // Full-bleed Dark Espresso Walnut Base (disabled during live play so 3D camera renders unobstructed!)
            _rootBgImg = gameObject.GetComponent<Image>();
            if (_rootBgImg == null) _rootBgImg = gameObject.AddComponent<Image>();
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
            _loungeBackdropImg.sprite = LoadArt("Backdrops/bg_royal_lobby") ?? ProceduralCarromPieces3D.GetRoyalSapphireBackdropSprite();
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
            _loungeVignetteImg.color = new Color(0.02f, 0.05f, 0.14f, 0.12f);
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

            // Non-clickable fixed top safety dock behind the AdMob Banner (zero overlap with Play Online headers & match HUD!)
            _bannerGuardStrip = new GameObject("TopAdSafetyGuard", typeof(RectTransform), typeof(Image));
            _bannerGuardStrip.transform.SetParent(transform, false);
            var guardRt = _bannerGuardStrip.GetComponent<RectTransform>();
            guardRt.anchorMin = new Vector2(0f, 0.90f);
            guardRt.anchorMax = Vector2.one;
            guardRt.offsetMin = Vector2.zero;
            guardRt.offsetMax = Vector2.zero;
            var guardImg = _bannerGuardStrip.GetComponent<Image>();
            guardImg.color = ColBgDeep;
            guardImg.raycastTarget = true;
            var guardDivider = new GameObject("TopAdSafetyDivider", typeof(RectTransform), typeof(Image));
            guardDivider.transform.SetParent(_bannerGuardStrip.transform, false);
            var divRt = guardDivider.GetComponent<RectTransform>();
            _bannerGuardDividerRt = divRt;
            divRt.anchorMin = new Vector2(0f, 0f);
            divRt.anchorMax = new Vector2(1f, 0f);
            divRt.pivot = new Vector2(0.5f, 0f);
            divRt.offsetMin = Vector2.zero;
            divRt.offsetMax = new Vector2(0f, 2f);
            var divImg = guardDivider.GetComponent<Image>();
            divImg.color = new Color(ColBorderBrass.r, ColBorderBrass.g, ColBorderBrass.b, 0.55f);
            divImg.raycastTarget = false;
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
            BuildAdSmokeDiagnosticsModal();
            BuildLanguagePickerModal();
            BuildDeleteAccountModal();
            BuildDailyStreakModal();
            BuildDailyMissionsModal();
            BuildLeaveConfirmModal();
            BuildCoinRescueModal();
            BuildForceUpdateModal();
            BuildMaintenanceModal();
            Emperor.CarromClash.Push.ESSGamePushBootstrap.OnPushTokenCaptured += HandlePushTokenCaptured;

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

            // 1. ULTRA-CLEAN LUXURY TOP HEADER BAR (Profile + Daily Streak Pill + Coin Pill + Settings Gear)
            var header = CreateRect("Header", root, new Vector2(0f, 0.916f), new Vector2(1f, 0.980f), new Vector2(28f, 0f), new Vector2(-28f, 0f));

            var leftCluster = CreateStudioCard("ProfileCluster", header, new Vector2(0f, 0.06f), new Vector2(0.475f, 0.94f), ColCardTop, ColCardBot, ColBorderWarm, 0.46f);
            var profBtn = leftCluster.AddComponent<Button>();
            profBtn.targetGraphic = leftCluster.GetComponent<Image>();
            leftCluster.AddComponent<TactileBevelButton>();
            profBtn.onClick.AddListener(OpenSocialConnectModal);

            var avBadgeGo = new GameObject("AvatarCrest", typeof(RectTransform), typeof(Image));
            avBadgeGo.transform.SetParent(leftCluster.transform, false);
            var avBadgeRt = avBadgeGo.GetComponent<RectTransform>();
            avBadgeRt.anchorMin = new Vector2(0.03f, 0.10f);
            avBadgeRt.anchorMax = new Vector2(0.24f, 0.90f);
            avBadgeRt.offsetMin = Vector2.zero;
            avBadgeRt.offsetMax = Vector2.zero;
            var avCrestBg = avBadgeGo.GetComponent<Image>();
            avCrestBg.sprite = LoadArt("Characters/char_01_arjun_striker") ?? CarromAvatarLoader.GetDefaultCircularCrest(3);
            avCrestBg.preserveAspect = true;
            avCrestBg.raycastTarget = false;
            _lobbyAvatarInit = CreateText("AvInit", avBadgeGo.transform, "", _fontDisplay, 26, ColInk, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            _lobbyAvatarInit.gameObject.SetActive(false);
            var avPhotoGo = new GameObject("AvatarPhoto", typeof(RectTransform), typeof(Image));
            avPhotoGo.transform.SetParent(avBadgeGo.transform, false);
            var avPhotoRt = avPhotoGo.GetComponent<RectTransform>();
            avPhotoRt.anchorMin = Vector2.zero;
            avPhotoRt.anchorMax = Vector2.one;
            avPhotoRt.offsetMin = Vector2.zero;
            avPhotoRt.offsetMax = Vector2.zero;
            _lobbyAvatarImg = avPhotoGo.GetComponent<Image>();
            _lobbyAvatarImg.preserveAspect = true;
            _lobbyAvatarImg.raycastTarget = false;
            avPhotoGo.SetActive(false);
            _lobbyPlayerName = CreateText("PlayerName", leftCluster.transform, _save.displayName, _fontDisplay, 24, ColInk, TextAlignmentOptions.Left, new Vector2(0.26f, 0.48f), new Vector2(0.96f, 0.92f));
            _lobbyPlayerName.enableAutoSizing = true;
            _lobbyPlayerName.fontSizeMin = 16f;
            _lobbyPlayerName.fontSizeMax = 24f;
            _lobbyPlayerName.overflowMode = TextOverflowModes.Ellipsis;
            _lobbyEloText = CreateText("PlayerElo", leftCluster.transform, "LV 1 · 1,200", _fontBody, 15, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.26f, 0.10f), new Vector2(0.64f, 0.48f));
            _lobbyEloText.enableAutoSizing = true;
            _lobbyEloText.fontSizeMin = 12f;
            _lobbyEloText.fontSizeMax = 15f;
            _lobbySocialTagText = CreateText("SocialLinkTag", leftCluster.transform, "LINK +500", _fontDisplay, 14, ColGold, TextAlignmentOptions.Right, new Vector2(0.64f, 0.10f), new Vector2(0.96f, 0.48f));
            _lobbySocialTagText.enableAutoSizing = true;
            _lobbySocialTagText.fontSizeMin = 11f;
            _lobbySocialTagText.fontSizeMax = 14f;

            // Clickable Daily Login Streak Pill (Opens 7-Day Daily Streak Calendar!)
            var streakPill = CreateStudioCard("StreakPill", header, new Vector2(0.490f, 0.10f), new Vector2(0.640f, 0.90f), ColCardWarmTop, ColCardBot, ColBorderBrass, 0.46f);
            var streakBtn = streakPill.AddComponent<Button>();
            streakBtn.targetGraphic = streakPill.GetComponent<Image>();
            streakPill.AddComponent<TactileBevelButton>();
            streakBtn.onClick.AddListener(OpenDailyStreakModal);
            CreateArtImage("StreakFlame3D", streakPill.transform, "Icons3D/icon_flame_streak", new Vector2(0.06f, 0.14f), new Vector2(0.42f, 0.86f));
            _lobbyStreakPillText = CreateText("StreakVal", streakPill.transform, "D1", _fontDisplay, 22, ColGold, TextAlignmentOptions.Center, new Vector2(0.40f, 0f), new Vector2(0.94f, 1f));
            _lobbyStreakPillText.enableAutoSizing = true;
            _lobbyStreakPillText.fontSizeMin = 14f;
            _lobbyStreakPillText.fontSizeMax = 22f;
            var sDotGo = new GameObject("StreakRedDot", typeof(RectTransform), typeof(Image));
            sDotGo.transform.SetParent(streakPill.transform, false);
            var sdrt = sDotGo.GetComponent<RectTransform>();
            sdrt.anchorMin = new Vector2(0.78f, 0.68f); sdrt.anchorMax = new Vector2(0.98f, 0.98f);
            sdrt.offsetMin = Vector2.zero; sdrt.offsetMax = Vector2.zero;
            var sdImg = sDotGo.GetComponent<Image>();
            sdImg.sprite = _circleSprite; sdImg.preserveAspect = true; sdImg.color = ColCrimson; sdImg.raycastTarget = false;
            _streakRedDot = sDotGo;

            var coinCard = CreateStudioCard("CoinPill", header, new Vector2(0.654f, 0.10f), new Vector2(0.872f, 0.90f), ColCardBot, ColBgDeep, ColBorderBrass, 0.46f);
            _lobbyCoinPillRect = coinCard.GetComponent<RectTransform>();
            CreateArtImage("ClubCoin3D", coinCard.transform, "Icons3D/icon_coin_gold", new Vector2(0.07f, 0.14f), new Vector2(0.36f, 0.86f));
            _lobbyCoinsText = CreateText("CoinsVal", coinCard.transform, "500", _fontDisplay, 25, ColGold, TextAlignmentOptions.Center, new Vector2(0.35f, 0f), new Vector2(0.96f, 1f));
            _lobbyCoinsText.enableAutoSizing = true;
            _lobbyCoinsText.fontSizeMin = 17f;
            _lobbyCoinsText.fontSizeMax = 25f;

            var gearBtn = CreateTactileButton("SettingsGearBtn", header, "", "", new Vector2(0.886f, 0.10f), new Vector2(1f, 0.90f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 19, 0.05f, 0f, () => OpenSettingsModal(inMatch: false));
            CreateUtilityIconImage("GearIcon", gearBtn.transform, CarromUtilityIconKind.Gear, ColGold, new Vector2(0.20f, 0.18f), new Vector2(0.80f, 0.82f));

            // 2. SYMMETRICAL 4-TILE ROYAL ARCADE EVENT STRIP (SPIN · BUCKET · QUESTS · CHESTS)
            BuildQuickStripTile(root, "DailySpinnerIcon", "Icons3D/icon_lucky_spinner", "strip_spin", new Vector2(0.040f, 0.836f), new Vector2(0.261f, 0.902f), OpenDailySpinnerModal, out _lobbySpinBadgeText, out _spinRedDot);
            BuildQuickStripTile(root, "CoinBucketIcon", "Icons3D/icon_coin_bucket", "strip_bucket", new Vector2(0.273f, 0.836f), new Vector2(0.494f, 0.902f), OpenCoinBucketModal, out _lobbyBucketBadgeText, out _bucketRedDot);
            BuildQuickStripTile(root, "DailyMissionsIcon", "Icons3D/icon_star_gold_3d", "strip_quests", new Vector2(0.506f, 0.836f), new Vector2(0.727f, 0.902f), OpenDailyMissionsModal, out _lobbyMissionsBadgeText, out _missionsRedDot);
            BuildQuickStripTile(root, "KitVaultIcon", "Icons3D/icon_chest_gold", "strip_chests", new Vector2(0.739f, 0.836f), new Vector2(0.960f, 0.902f), OpenChestsVaultModal, out _lobbyKeysBadgeText, out _chestsRedDot);

            // 3. ILLUMINATED ROYAL HERO STAGE WITH RADIANT GOLDEN HALO + PROCEDURAL CARROM BOARD
            CreateText("HeroBrand", root, "CARROM CLASH", _fontDisplay, 58, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0.754f), new Vector2(0.96f, 0.824f));
            var clubChipGo = CreateStudioCard("HeroClubChip", root, new Vector2(0.18f, 0.714f), new Vector2(0.82f, 0.750f), ColCardBot, ColBgDeep, ColBorderBrass, 0.48f);
            clubChipGo.GetComponent<Image>().raycastTarget = false;
            _lobbyClubChipObj = clubChipGo;
            _lobbyHeroClubBadge = CreateText("HeroClubBadge", clubChipGo.transform, ResolveHeroClubBadgeLabel(_selectedClubIndex, _save.playerLevel, _save.coins), _fontDisplay, 19, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));

            _lobbyAnnouncementBar = CreateStudioCard("LobbyAnnouncementBar", root, new Vector2(0.06f, 0.712f), new Vector2(0.94f, 0.752f), ColCardWarmTop, ColCardBot, ColGold, 0.45f);
            _lobbyAnnouncementBar.GetComponent<Image>().raycastTarget = false;
            _lobbyAnnouncementText = CreateText("LobbyAnnouncementText", _lobbyAnnouncementBar.transform, "", _fontDisplay, 17, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
            _lobbyAnnouncementText.enableAutoSizing = true;
            _lobbyAnnouncementText.fontSizeMin = 12f;
            _lobbyAnnouncementText.fontSizeMax = 18f;
            _lobbyAnnouncementText.overflowMode = TextOverflowModes.Ellipsis;
            _lobbyAnnouncementBar.SetActive(false);

            var spotGo = new GameObject("HeroStageSpotlight", typeof(RectTransform), typeof(Image));
            spotGo.transform.SetParent(root, false);
            var spotRt = spotGo.GetComponent<RectTransform>();
            spotRt.anchorMin = new Vector2(0.04f, 0.402f);
            spotRt.anchorMax = new Vector2(0.96f, 0.746f);
            spotRt.offsetMin = Vector2.zero;
            spotRt.offsetMax = Vector2.zero;
            var spotImg = spotGo.GetComponent<Image>();
            spotImg.sprite = GetRadialGlowSprite();
            spotImg.color = new Color(1.00f, 0.84f, 0.35f, 0.34f);
            spotImg.raycastTarget = false;

            var shadowGo = new GameObject("HeroBoardShadowPlatter", typeof(RectTransform), typeof(Image));
            shadowGo.transform.SetParent(root, false);
            var shadowRt = shadowGo.GetComponent<RectTransform>();
            shadowRt.anchorMin = new Vector2(0.11f, 0.410f);
            shadowRt.anchorMax = new Vector2(0.89f, 0.692f);
            shadowRt.offsetMin = Vector2.zero;
            shadowRt.offsetMax = Vector2.zero;
            var shadowImg = shadowGo.GetComponent<Image>();
            shadowImg.sprite = GetRadialGlowSprite();
            shadowImg.color = new Color(0.01f, 0.03f, 0.10f, 0.64f);
            shadowImg.raycastTarget = false;

            var heroImgGo = new GameObject("HeroProceduralCarromBoard", typeof(RectTransform), typeof(Image));
            heroImgGo.transform.SetParent(root, false);
            var hrt = heroImgGo.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.14f, 0.422f);
            hrt.anchorMax = new Vector2(0.86f, 0.706f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            _heroTableBreathRect = hrt;
            var heroImg = heroImgGo.GetComponent<Image>();
            _lobbyHeroBoardImg = heroImg;
            int initialSafeClub = ResolveSafeOfflineClubIndex(_selectedClubIndex, _save.playerLevel, _save.coins);
            heroImg.sprite = ProceduralCarromBoardBuilder.GetOrCreateArenaPreviewSprite(CityClubs[initialSafeClub].BoardId, includeMiniRack: true, resolution: 512);
            heroImg.preserveAspect = true;
            heroImg.color = Color.white;
            heroImg.raycastTarget = false;

            // 4. JUICY 3D ROYAL ARCADE ACTION DECK (3D Sculpted Badges — ZERO flat wireframe icons!)
            // PLAY ONLINE is 100% ad-free -> direct entry to World Club Tour.
            var onlineBtn = CreateIconTactileButton("PlayOnlineHeroBtn", root, CarromLocalization.T("lobby_play_online"), CarromLocalization.T("lobby_play_online_sub"),
                new Vector2(0.045f, 0.310f), new Vector2(0.955f, 0.410f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 38, 0.12f, 0.75f,
                "Icons3D/icon_play_online_3d", () =>
                {
                    _sound?.PlayTap();
                    ShowScreen("tour");
                });
            BindBtnLoc(onlineBtn, "lobby_play_online", "lobby_play_online_sub");

            // Dedicated 1-Tap Offline vs Computer Bot Card directly below PLAY ONLINE
            Color cpuTop = new Color(0.098f, 0.455f, 0.905f, 1f);
            Color cpuBot = new Color(0.047f, 0.243f, 0.635f, 1f);
            Color cpuLip = new Color(0.031f, 0.165f, 0.440f, 1f);
            var vsCpuBtn = CreateIconTactileButton("PlayVsComputerBtn", root, CarromLocalization.T("lobby_vs_computer"), CarromLocalization.T("lobby_vs_computer_sub"),
                new Vector2(0.045f, 0.218f), new Vector2(0.955f, 0.300f), cpuTop, cpuBot, cpuLip, Color.white, 30, 0.10f, 0.25f,
                "Icons3D/icon_vs_clash_emblem", LaunchOfflineVsBotWithInterstitial);
            BindBtnLoc(vsCpuBtn, "lobby_vs_computer", "lobby_vs_computer_sub");
            var vsCpuSubTmp = vsCpuBtn.transform.Find("Sub")?.GetComponent<TMP_Text>();
            if (vsCpuSubTmp != null)
            {
                vsCpuSubTmp.color = new Color(0.90f, 0.95f, 1f, 0.96f);
            }

            var offBtn = CreateIconTactileButton("PlayOfflineBtn", root, CarromLocalization.T("lobby_pass_play"), CarromLocalization.T("lobby_pass_play_sub"),
                new Vector2(0.045f, 0.130f), new Vector2(0.488f, 0.208f), ColCardWarmTop, ColCardWarmBot, ColBorderBrass, ColInk, 24, 0.10f, 0f,
                "Icons3D/icon_offline_passplay", () =>
                {
                    LaunchLobbyPlayActionWithStrictNativeAd("interstitial_lobby_play_offline", OpenOfflinePickerModal);
                });
            BindBtnLoc(offBtn, "lobby_pass_play", "lobby_pass_play_sub");

            var privBtn = CreateIconTactileButton("ModePrivate", root, CarromLocalization.T("lobby_private_table"), CarromLocalization.T("lobby_private_table_sub"),
                new Vector2(0.512f, 0.130f), new Vector2(0.955f, 0.208f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 24, 0.10f, 0f,
                "Icons3D/icon_friends_club_3d", () =>
                {
                    LaunchLobbyPlayActionWithStrictNativeAd("interstitial_lobby_private_table", OpenPrivateRoomModal);
                });
            BindBtnLoc(privBtn, "lobby_private_table", "lobby_private_table_sub");

            _lobbyStatusToast = CreateText("LobbyToast", root, "", _fontDisplay, 18, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.090f), new Vector2(0.95f, 0.124f));
        }

        private void BuildQuickStripTile(
            Transform parent,
            string name,
            string iconRel,
            string titleKey,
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

            CreateArtImage("Icon3D", cardGo.transform, iconRel, new Vector2(0.06f, 0.16f), new Vector2(0.38f, 0.84f));
            var tLbl = CreateText("Lbl", cardGo.transform, CarromLocalization.T(titleKey), _fontDisplay, 18, ColInk, TextAlignmentOptions.Left, new Vector2(0.40f, 0.50f), new Vector2(0.94f, 0.90f));
            tLbl.enableAutoSizing = true; tLbl.fontSizeMin = 12f; tLbl.fontSizeMax = 18f;
            BindLoc(tLbl, titleKey);
            subOut = CreateText("Sub", cardGo.transform, CarromLocalization.T("strip_free"), _fontDisplay, 16, ColGold, TextAlignmentOptions.Left, new Vector2(0.40f, 0.08f), new Vector2(0.94f, 0.50f));
            subOut.enableAutoSizing = true; subOut.fontSizeMin = 11f; subOut.fontSizeMax = 16f;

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
            bool useServerSpins = _aws != null && _aws.IsOnlineAuthenticated && _serverFreeSpinsLeft >= 0;
            bool freeReady = useServerSpins ? _serverFreeSpinsLeft > 0 : _dailyHooks.CanSpinFreeToday(now);
            int adLeft = useServerSpins ? Mathf.Max(0, _serverAdSpinsLeft) : _dailyHooks.RemainingRewardedSpinsToday(now);

            if (_lobbySpinBadgeText != null)
            {
                _lobbySpinBadgeText.text = freeReady ? CarromLocalization.T("strip_free") : adLeft > 0 ? $"{adLeft}" : CarromLocalization.T("common_done");
                _lobbySpinBadgeText.color = freeReady ? ColEmeraldBright : ColGold;
            }
            if (_spinRedDot != null) _spinRedDot.SetActive(freeReady);
            if (_adSpinBtnLabel != null)
            {
                _adSpinBtnLabel.text = adLeft > 0 ? CarromLocalization.Tf("spin_extra_btn_fmt", adLeft) : CarromLocalization.T("spin_all_claimed");
            }

            EssCoinBucketSnapshot bucket = _dailyHooks.GetCoinBucketSnapshot(now);
            if (_serverBucket != null && _aws != null && _aws.IsOnlineAuthenticated && _serverBucket.maxCapacityCoins > 0)
            {
                bucket = new EssCoinBucketSnapshot
                {
                    AccumulatedCoins = _serverBucket.accumulatedCoins,
                    MaxCapacityCoins = _serverBucket.maxCapacityCoins,
                    FillRatio = _serverBucket.fillRatio,
                    IsFull = _serverBucket.isFull,
                    SecondsUntilFull = _serverBucket.secondsUntilFull
                };
            }
            bool bucketReady = bucket.AccumulatedCoins >= 25;
            if (_lobbyBucketBadgeText != null)
            {
                _lobbyBucketBadgeText.text = bucketReady ? $"+{bucket.AccumulatedCoins}" : $"{Mathf.RoundToInt(bucket.FillRatio * 100f)}%";
                _lobbyBucketBadgeText.color = bucketReady ? ColGold : ColInkSub;
            }
            if (_bucketRedDot != null) _bucketRedDot.SetActive(bucketReady);

            if (_bucketStatusText != null)
            {
                _bucketStatusText.text = bucket.IsFull
                    ? CarromLocalization.Tf("bucket_ready_fmt", bucket.AccumulatedCoins, bucket.MaxCapacityCoins)
                    : CarromLocalization.Tf("bucket_status_fmt", bucket.AccumulatedCoins, bucket.MaxCapacityCoins, EssDailyHooksController.FormatCountdown(bucket.SecondsUntilFull));
            }
            if (_bucketFillImg != null)
            {
                float ratio = Mathf.Clamp01(bucket.FillRatio);
                bool showFill = ratio > 0.0005f;
                _bucketFillImg.gameObject.SetActive(showFill);
                if (showFill)
                {
                    var rt = _bucketFillImg.rectTransform;
                    // Guarantee clean capsule pill proportion even at 5/600 (0.8%) so fill never pokes outside track!
                    rt.anchorMax = new Vector2(Mathf.Max(0.068f, ratio), 1f);
                }
            }

            // Daily Missions quick-tile badge & claimable dot
            CarromDailyMissionDto[] activeMissions = GetActiveDailyMissions();
            int claimableMissions = 0;
            int completedMissions = 0;
            for (int i = 0; i < activeMissions.Length; i++)
            {
                if (activeMissions[i].claimed) completedMissions++;
                else if (activeMissions[i].progress >= activeMissions[i].target) claimableMissions++;
            }
            if (_lobbyMissionsBadgeText != null)
            {
                _lobbyMissionsBadgeText.text = claimableMissions > 0 ? CarromLocalization.T("strip_claim") : $"{completedMissions}/{activeMissions.Length}";
                _lobbyMissionsBadgeText.color = claimableMissions > 0 ? ColEmeraldBright : ColGold;
            }
            if (_missionsRedDot != null) _missionsRedDot.SetActive(claimableMissions > 0);

            // Daily Streak Pill in top header
            bool streakClaimable = CanClaimDailyStreakToday();
            if (_lobbyStreakPillText != null && _save != null)
            {
                int dispDay = Mathf.Clamp(_save.dailyStreakDay > 0 ? _save.dailyStreakDay : 1, 1, 7);
                _lobbyStreakPillText.text = streakClaimable ? $"D{dispDay}!" : $"D{dispDay}";
                _lobbyStreakPillText.color = streakClaimable ? ColEmeraldBright : ColGold;
            }
            if (_streakRedDot != null) _streakRedDot.SetActive(streakClaimable);

            int keys = _dailyHooks.State.goldenKeys;
            int req = EssDailyHooksController.GoldenKeysPerVaultChest;
            bool vaultOrChestReady = keys >= req || (_save != null && _save.winChests != null && _save.winChests.Count > 0);
            if (_lobbyKeysBadgeText != null)
            {
                _lobbyKeysBadgeText.text = keys >= req ? CarromLocalization.T("strip_open") : $"{keys}/{req}";
                _lobbyKeysBadgeText.color = vaultOrChestReady ? ColEmeraldBright : ColGold;
            }
            if (_chestsRedDot != null) _chestsRedDot.SetActive(vaultOrChestReady);

            if (_lobbySocialTagText != null && _save != null)
            {
                bool linked = _save.linkedProviders != null && _save.linkedProviders.Count > 0;
                _lobbySocialTagText.text = linked
                    ? _save.linkedProviders[0].ToUpperInvariant()
                    : (_cloudAccountRequiresSignIn ? CarromLocalization.T("profile_sign_in") : CarromLocalization.T("profile_link_bonus"));
                _lobbySocialTagText.color = linked ? ColGold : ColEmeraldBright;
            }
        }

        private void OpenOfflinePickerModal()
        {
            _sound?.PlayTap();
            SetModalVisible(_offlinePickerModal, true);
        }

        private void OpenDailySpinnerModal()
        {
            _sound?.PlayTap();
            RefreshDailyHooksUi();
            SetModalVisible(_spinnerModal, true);
        }

        private void OpenCoinBucketModal()
        {
            _sound?.PlayTap();
            RefreshDailyHooksUi();
            SetModalVisible(_bucketModal, true);
        }

        private void OpenChestsVaultModal()
        {
            _sound?.PlayTap();
            RefreshAllHudLabels();
            SetModalVisible(_chestsModal, true);
        }

        private void OpenSocialConnectModal()
        {
            _sound?.PlayTap();
            if (_socialModalTitleText != null) _socialModalTitleText.text = CarromLocalization.T("social_title");
            if (_socialModalCloseBtnText != null) _socialModalCloseBtnText.text = CarromLocalization.T("social_close");
            RefreshSocialConnectUi();
            SetModalVisible(_socialConnectModal, true);
        }

        private const string PrefFirstLaunchRegisterSeen = "ESS_Carrom_FirstLaunchRegisterSeen_V1";
        private bool _firstLaunchRegisterEvaluated = false;

        public static bool ShouldShowFirstLaunchRegisterPrompt(
            CarromSaveData save,
            bool prefAlreadySeen,
            bool isQaRun,
            bool forceUpdateActive)
        {
            if (isQaRun || forceUpdateActive || save == null) return false;
            if (prefAlreadySeen || save.hasSeenFirstLaunchRegisterPrompt) return false;
            bool alreadyRegistered =
                (save.linkedProviders != null && save.linkedProviders.Count > 0) ||
                (!string.IsNullOrEmpty(save.provider) && !string.Equals(save.provider, "guest", StringComparison.OrdinalIgnoreCase)) ||
                save.socialLinkBonusClaimed;
            if (alreadyRegistered) return false;
            return true;
        }

        private void MarkFirstLaunchRegisterPromptSeen()
        {
            if (_save != null && !_save.hasSeenFirstLaunchRegisterPrompt)
            {
                _save.hasSeenFirstLaunchRegisterPrompt = true;
                CarromSaveStore.Save(_save);
            }
            if (PlayerPrefs.GetInt(PrefFirstLaunchRegisterSeen, 0) == 0)
            {
                PlayerPrefs.SetInt(PrefFirstLaunchRegisterSeen, 1);
                PlayerPrefs.Save();
            }
        }

        private System.Collections.IEnumerator FirstLaunchRegisterPromptRoutine()
        {
            // Brief grace period so silent auth can restore any already-registered cloud profile before showing once.
            float elapsed = 0f;
            while (elapsed < 0.6f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            while (_isAuthenticatingSilently && elapsed < 1.5f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            MaybeOpenFirstLaunchRegisterPrompt();
        }

        private void MaybeOpenFirstLaunchRegisterPrompt()
        {
            if (_firstLaunchRegisterEvaluated) return;
            _firstLaunchRegisterEvaluated = true;

            bool prefSeen = PlayerPrefs.GetInt(PrefFirstLaunchRegisterSeen, 0) != 0;
            bool forceUpdateActive = (_forceUpdateModal != null && _forceUpdateModal.activeSelf)
                || (_maintenanceModal != null && _maintenanceModal.activeSelf);
            if (!ShouldShowFirstLaunchRegisterPrompt(_save, prefSeen, _isQaCaptureActive, forceUpdateActive))
            {
                MarkFirstLaunchRegisterPromptSeen();
                return;
            }

            if (_activeScreenId != "lobby" || IsAnyModalOpen() || _socialConnectModal == null)
            {
                return;
            }

            // Do NOT mark seen on open: tapping X dismisses for this session and allows showing again on next app launch;
            // registering (Google/Apple/Social) or tapping CONTINUE AS GUEST permanently marks it done!
            RefreshSocialConnectUi();
            if (_socialModalTitleText != null) _socialModalTitleText.text = "WELCOME · REGISTER";
            if (_socialModalCloseBtnText != null) _socialModalCloseBtnText.text = "CONTINUE AS GUEST";
            SetModalVisible(_socialConnectModal, true);
        }

        private void TryOpenGoldenKeyVaultAction()
        {
            if (_dailyHooks == null) return;
            if (_aws != null && _aws.IsOnlineAuthenticated)
            {
                if (_dailyHooks.State.goldenKeys < EssDailyHooksController.GoldenKeysPerVaultChest)
                {
                    _sound?.PlayTap();
                    ShowLobbyToast($"WIN ONLINE MATCHES FOR GOLDEN KEYS ({_dailyHooks.State.goldenKeys}/{EssDailyHooksController.GoldenKeysPerVaultChest})");
                    return;
                }
                int prevCoinsOnline = _save.coins;
                _aws.OpenGoldenKeyVault(res =>
                {
                    _sound?.PlayVictory();
                    if (res?.player != null) ApplyServerPlayerDto(res.player);
                    _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevCoinsOnline, _save.coins, 18);
                    ShowLobbyToast($"GOLDEN KEY VAULT OPENED: +{res.coinsAwarded} COINS, +{res.xpAwarded} XP!");
                    TryShowActionNativeAd("interstitial_golden_key_vault");
                }, err =>
                {
                    _sound?.PlayTap();
                    ShowLobbyToast("WIN ONLINE MATCHES TO COLLECT 10 GOLDEN KEYS!");
                });
                return;
            }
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
            TryShowActionNativeAd("interstitial_golden_key_vault");
        }

        private void BuildOfflinePickerModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _offlinePickerModal = CreateStudioCard("OfflinePickerModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.01f, 0.005f, 0.84f), new Color(0.02f, 0.01f, 0.005f, 0.90f), Color.clear, 0f);
            var card = CreateStudioCard("OfflineCard", _offlinePickerModal.transform, new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.81f), ColCardTop, ColCardBot, ColBorderBrass, 0.10f);

            CreateArtImage("OffIcon", card.transform, "Icons3D/icon_offline_passplay", new Vector2(0.36f, 0.78f), new Vector2(0.64f, 0.96f));
            var offTitle = CreateText("OffTitle", card.transform, CarromLocalization.T("offline_picker_title"), _fontDisplay, 38, ColInk, TextAlignmentOptions.Center, new Vector2(0.05f, 0.69f), new Vector2(0.95f, 0.78f));
            offTitle.enableAutoSizing = true; offTitle.fontSizeMin = 22f; offTitle.fontSizeMax = 38f;
            BindLoc(offTitle, "offline_picker_title");

            var offSub = CreateText("OffSub", card.transform, CarromLocalization.T("offline_picker_sub"), _fontMono, 15, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0.63f), new Vector2(0.96f, 0.69f));
            offSub.enableAutoSizing = true; offSub.fontSizeMin = 11f; offSub.fontSizeMax = 15f;
            BindLoc(offSub, "offline_picker_sub");

            BindBtnLoc(CreateTactileButton("PassPlay1v1Btn", card.transform, CarromLocalization.T("offline_pass_play_1v1"), CarromLocalization.T("offline_pass_play_1v1_sub"), new Vector2(0.06f, 0.49f), new Vector2(0.94f, 0.605f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 26, 0.10f, 0f, () => StartOfflinePassAndPlay(2)), "offline_pass_play_1v1", "offline_pass_play_1v1_sub");
            BindBtnLoc(CreateTactileButton("PassPlay2v2Btn", card.transform, CarromLocalization.T("offline_pass_play_2v2"), CarromLocalization.T("offline_pass_play_2v2_sub"), new Vector2(0.06f, 0.355f), new Vector2(0.94f, 0.470f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 25, 0.10f, 0f, () => StartOfflinePassAndPlay(4)), "offline_pass_play_2v2", "offline_pass_play_2v2_sub");
            BindBtnLoc(CreateTactileButton("OfflineBotBtn", card.transform, CarromLocalization.T("offline_vs_bot"), CarromLocalization.T("offline_vs_bot_sub"), new Vector2(0.06f, 0.220f), new Vector2(0.68f, 0.335f), ColCardWarmTop, ColCardWarmBot, ColBorderBrass, ColInk, 23, 0.08f, 0f, LaunchOfflineVsBotWithInterstitial), "offline_vs_bot", "offline_vs_bot_sub");
            var botTierBtn = CreateTactileButton("OfflineBotTierBtn", card.transform, CarromLocalization.T(BotDifficultyLocKey(_offlineBotTier)), CarromLocalization.T("offline_bot_level_kicker"), new Vector2(0.70f, 0.220f), new Vector2(0.94f, 0.335f), ColBaizeTop, ColBaizeBot, ColEmeraldBright, Color.white, 21, 0.08f, 0f, CycleOfflineBotDifficulty);
            _offlineBotTierLabel = botTierBtn.transform.Find("Title")?.GetComponent<TMP_Text>();
            if (_offlineBotTierLabel != null)
            {
                _offlineBotTierLabel.enableAutoSizing = true; _offlineBotTierLabel.fontSizeMin = 13f; _offlineBotTierLabel.fontSizeMax = 21f;
            }
            _offlineBotTierSubLabel = botTierBtn.transform.Find("Sub")?.GetComponent<TMP_Text>();
            if (_offlineBotTierSubLabel != null) BindLoc(_offlineBotTierSubLabel, "offline_bot_level_kicker");
            BindBtnLoc(CreateTactileButton("OfflineTricksBtn", card.transform, CarromLocalization.T("offline_trick_shots"), CarromLocalization.T("offline_trick_shots_sub"), new Vector2(0.06f, 0.105f), new Vector2(0.62f, 0.195f), ColCardBot, ColBgDeep, ColBorderWarm, ColGold, 20, 0.06f, 0f, () => { SetModalVisible(_offlinePickerModal, false); ShowScreen("tricks"); }), "offline_trick_shots", "offline_trick_shots_sub");
            BindBtnLoc(CreateTactileButton("OfflineCloseBtn", card.transform, CarromLocalization.T("common_close"), "", new Vector2(0.65f, 0.105f), new Vector2(0.94f, 0.195f), ColCrimson, ColCardBot, ColBorderBrass, Color.white, 20, 0.06f, 0f, () => SetModalVisible(_offlinePickerModal, false)), "common_close");
            CreateModalCloseButton("OfflineCloseXBtn", card.transform, () => SetModalVisible(_offlinePickerModal, false));
            _offlinePickerModal.SetActive(false);
        }

        private void BuildDailySpinnerModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _spinnerModal = CreateStudioCard("DailySpinnerModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.02f, 0.025f, 0.90f), new Color(0.01f, 0.01f, 0.015f, 0.96f), Color.clear, 0f);
            var card = CreateStudioCard("SpinnerCard", _spinnerModal.transform, new Vector2(0.05f, 0.11f), new Vector2(0.95f, 0.89f), ColCardTop, ColCardBot, ColBorderBrass, 0.08f);

            var spinTitle = CreateText("SpinTitle", card.transform, CarromLocalization.T("spin_title"), _fontDisplay, 38, ColGold, TextAlignmentOptions.Center, new Vector2(0.14f, 0.89f), new Vector2(0.86f, 0.965f));
            spinTitle.enableAutoSizing = true; spinTitle.fontSizeMin = 22f; spinTitle.fontSizeMax = 38f;
            BindLoc(spinTitle, "spin_title");
            CreateModalCloseButton("CloseSpinBtn", card.transform, () => { if (!_isSpinnerSpinning) SetModalVisible(_spinnerModal, false); });
            _spinnerStatusText = CreateText("SpinStatus", card.transform, CarromLocalization.T("spin_hint"), _fontBody, 20, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.04f, 0.835f), new Vector2(0.96f, 0.892f));
            _spinnerStatusText.enableAutoSizing = true; _spinnerStatusText.fontSizeMin = 13f; _spinnerStatusText.fontSizeMax = 20f;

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
            _luckyWheelView.ApplyLocalization(
                CarromLocalization.T("spin_center_word"),
                CarromLocalization.T("spin_jackpot_word"),
                CarromLocalization.T("spin_chest_word"),
                CarromLocalization.T("coins_word"),
                CarromLocalization.T("spin_one_key"),
                CarromLocalization.T("spin_keys_fmt"),
                CarromScriptShaper.Shared);
            _luckyWheelView.OnSpinRequested += () =>
            {
                bool useAd = _dailyHooks != null && !_dailyHooks.CanSpinFreeToday(DateTime.UtcNow);
                TriggerLuckySpin(viaRewardedAd: useAd);
            };

            var spinHint = CreateText("SpinHint", card.transform, CarromLocalization.T("spin_hint"), _fontBody, 18, ColGold, TextAlignmentOptions.Center, new Vector2(0.08f, 0.242f), new Vector2(0.92f, 0.288f));
            spinHint.enableAutoSizing = true; spinHint.fontSizeMin = 12f; spinHint.fontSizeMax = 18f;
            BindLoc(spinHint, "spin_hint");

            BindBtnLoc(CreateTactileButton("FreeSpinBtn", card.transform, CarromLocalization.T("spin_free_btn"), "", new Vector2(0.06f, 0.132f), new Vector2(0.94f, 0.232f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 34, 0.11f, 0.65f, () => TriggerLuckySpin(viaRewardedAd: false)), "spin_free_btn");
            var adSpinBtn = CreateTactileButton("AdSpinBtn", card.transform, CarromLocalization.Tf("spin_extra_btn_fmt", 2), "", new Vector2(0.06f, 0.036f), new Vector2(0.94f, 0.118f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 24, 0.09f, 0f, () => TriggerLuckySpin(viaRewardedAd: true));
            _adSpinBtnLabel = adSpinBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (_adSpinBtnLabel != null)
            {
                _adSpinBtnLabel.enableAutoSizing = true; _adSpinBtnLabel.fontSizeMin = 14f; _adSpinBtnLabel.fontSizeMax = 24f;
            }
            _spinnerModal.SetActive(false);
        }

        private void TriggerLuckySpin(bool viaRewardedAd)
        {
            if (_isSpinnerSpinning || _dailyHooks == null || _luckyWheelView == null) return;
            bool useServer = _aws != null && _aws.IsOnlineAuthenticated && _serverFreeSpinsLeft >= 0;
            int adLeft = useServer ? Mathf.Max(0, _serverAdSpinsLeft) : _dailyHooks.RemainingRewardedSpinsToday(DateTime.UtcNow);
            if (viaRewardedAd)
            {
                if (adLeft <= 0)
                {
                    _sound?.PlayFoul();
                    if (_spinnerStatusText != null) _spinnerStatusText.text = CarromLocalization.T("spin_all_claimed");
                    return;
                }
                if (_adMob != null)
                {
                    if (_spinnerStatusText != null) _spinnerStatusText.text = CarromLocalization.T("spin_loading_ad");
                    _adMob.ShowRewardedPlacement("rewarded_daily_spin", _save?.userId, earned =>
                    {
                        if (!earned)
                        {
                            if (_spinnerStatusText != null) _spinnerStatusText.text = CarromLocalization.T("spin_ad_incomplete");
                            return;
                        }
                        ExecuteLuckySpinCore(viaRewardedAd: true);
                    }, "lucky_spin");
                    return;
                }
            }
            ExecuteLuckySpinCore(viaRewardedAd);
        }

        private void ExecuteLuckySpinCore(bool viaRewardedAd)
        {
            if (_isSpinnerSpinning || _dailyHooks == null || _luckyWheelView == null) return;

            if (_aws != null && _aws.IsOnlineAuthenticated)
            {
                _isSpinnerSpinning = true;
                if (_spinnerStatusText != null) _spinnerStatusText.text = CarromLocalization.T("spin_spinning");
                int prevCoinsOnline = _save.coins;
                _aws.SpinLuckyWheel(viaRewardedAd, res =>
                {
                    if (_spinnerModal == null || !_spinnerModal.activeInHierarchy)
                    {
                        _isSpinnerSpinning = false;
                        return;
                    }
                    var outcome = new EssSpinnerOutcome
                    {
                        Spun = true,
                        SegmentIndex = res.segmentIndex,
                        SegmentLabel = res.segmentLabel,
                        CoinsAwarded = res.coinsAwarded,
                        GoldenKeysAwarded = res.keysAwarded,
                        UsedRewardedAd = res.usedRewardedAd
                    };
                    _serverFreeSpinsLeft = res.freeSpinsRemaining;
                    _serverAdSpinsLeft = res.rewardedSpinsRemaining;
                    _luckyWheelView.SpinToOutcome(outcome, (won, wheelCenterPos) =>
                    {
                        _isSpinnerSpinning = false;
                        if (res.player != null) ApplyServerPlayerDto(res.player);
                        if (won.CoinsAwarded >= 1000) _sound?.PlayVictory();
                        else _sound?.PlayChestSparkle();
                        if (_spinnerStatusText != null) _spinnerStatusText.text = CarromLocalization.Tf("spin_won_fmt", won.SegmentLabel, res.freeSpinsRemaining, res.rewardedSpinsRemaining);
                        ShowLobbyToast(CarromLocalization.Tf("spin_toast_fmt", won.SegmentLabel));
                        RefreshDailyHooksUi();
                        if (won.CoinsAwarded > 0 && _coinFlyVfx != null && _lobbyCoinPillRect != null)
                        {
                            _coinFlyVfx.PlayCoinBurst(wheelCenterPos, _lobbyCoinPillRect, _lobbyCoinsText, prevCoinsOnline, _save.coins, won.CoinsAwarded >= 500 ? 18 : 12);
                        }
                        if (!viaRewardedAd) TryShowActionNativeAd("interstitial_lucky_wheel_free");
                    });
                }, err =>
                {
                    _isSpinnerSpinning = false;
                    _sound?.PlayFoul();
                    bool freeUsed = !string.IsNullOrEmpty(err) && err.IndexOf("FREE_SPIN", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (_spinnerStatusText != null) _spinnerStatusText.text = freeUsed
                        ? CarromLocalization.T("spin_free_used")
                        : CarromLocalization.T("spin_all_claimed");
                    RefreshDailyHooksUi();
                });
                return;
            }

            var localOutcome = _dailyHooks.SpinLuckyWheel(DateTime.UtcNow, viaRewardedAd);
            if (!localOutcome.Spun)
            {
                _sound?.PlayFoul();
                if (_spinnerStatusText != null) _spinnerStatusText.text = localOutcome.RejectReason == "FREE_SPIN_ALREADY_USED_TODAY"
                    ? CarromLocalization.T("spin_free_used")
                    : CarromLocalization.T("spin_all_claimed");
                return;
            }

            _isSpinnerSpinning = true;
            if (_spinnerStatusText != null) _spinnerStatusText.text = CarromLocalization.T("spin_spinning");
            _luckyWheelView.SpinToOutcome(localOutcome, (won, wheelCenterPos) =>
            {
                _isSpinnerSpinning = false;
                int prevCoins = _save.coins;
                _save.coins += won.CoinsAwarded;
                CarromSaveStore.Save(_save);
                if (won.CoinsAwarded >= 1000) _sound?.PlayVictory();
                else _sound?.PlayChestSparkle();

                int freeLeft = _dailyHooks.CanSpinFreeToday(DateTime.UtcNow) ? 1 : 0;
                int adLeft = _dailyHooks.RemainingRewardedSpinsToday(DateTime.UtcNow);
                if (_spinnerStatusText != null) _spinnerStatusText.text = CarromLocalization.Tf("spin_won_fmt", won.SegmentLabel, freeLeft, adLeft);
                ShowLobbyToast(CarromLocalization.Tf("spin_toast_fmt", won.SegmentLabel));
                RefreshDailyHooksUi();

                if (won.CoinsAwarded > 0 && _coinFlyVfx != null && _lobbyCoinPillRect != null)
                {
                    _coinFlyVfx.PlayCoinBurst(wheelCenterPos, _lobbyCoinPillRect, _lobbyCoinsText, prevCoins, _save.coins, won.CoinsAwarded >= 500 ? 18 : 12);
                }
                else
                {
                    RefreshAllHudLabels();
                }
                if (!viaRewardedAd) TryShowActionNativeAd("interstitial_lucky_wheel_free");
            });
        }

        private void BuildCoinBucketModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _bucketModal = CreateStudioCard("CoinBucketModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.015f, 0.012f, 0.90f), new Color(0.01f, 0.01f, 0.012f, 0.96f), Color.clear, 0f);
            var card = CreateStudioCard("BucketCard", _bucketModal.transform, new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.82f), ColCardTop, ColCardBot, ColBorderBrass, 0.08f);

            var bktTitle = CreateText("BktTitle", card.transform, CarromLocalization.T("bucket_title"), _fontDisplay, 38, ColGold, TextAlignmentOptions.Center, new Vector2(0.14f, 0.87f), new Vector2(0.86f, 0.955f));
            bktTitle.enableAutoSizing = true; bktTitle.fontSizeMin = 22f; bktTitle.fontSizeMax = 38f;
            BindLoc(bktTitle, "bucket_title");
            CreateModalCloseButton("CloseBucketXBtn", card.transform, () => SetModalVisible(_bucketModal, false));
            CreateArtImage("BktIcon3D", card.transform, "Icons3D/icon_coin_bucket_walnut", new Vector2(0.24f, 0.455f), new Vector2(0.76f, 0.845f));

            // Recessed pill progress groove + strictly inset pill emerald capsule fill (ZERO corner bleed at 1%!)
            var barTrack = CreateStudioCard("BktTrack", card.transform, new Vector2(0.08f, 0.372f), new Vector2(0.92f, 0.428f), ColBgDeep, ColBgDeep, ColBorderBrass, 0.48f);
            var fillInset = CreateRect("BktFillInset", barTrack.transform, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
            var fillGo = CreateStudioCard("BktFill", fillInset, Vector2.zero, new Vector2(0.65f, 1f), ColEmeraldBright, ColEmeraldTop, Color.clear, 0.48f, 0f, 0.25f);
            _bucketFillImg = fillGo.GetComponent<Image>();
            _bucketFillImg.raycastTarget = false;

            _bucketStatusText = CreateText("BktStatus", card.transform, CarromLocalization.Tf("bucket_status_fmt", 273, 600, "03:28:01"), _fontMono, 18, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.04f, 0.305f), new Vector2(0.96f, 0.365f));
            _bucketStatusText.enableAutoSizing = true; _bucketStatusText.fontSizeMin = 12f; _bucketStatusText.fontSizeMax = 18f;

            BindBtnLoc(CreateTactileButton("CollectBucketBtn", card.transform, CarromLocalization.T("bucket_collect"), CarromLocalization.T("bucket_collect_sub"), new Vector2(0.06f, 0.185f), new Vector2(0.94f, 0.290f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 26, 0.10f, 0f, () => ClaimCoinBucketAction(false)), "bucket_collect", "bucket_collect_sub");
            BindBtnLoc(CreateTactileButton("DoubleBucketBtn", card.transform, CarromLocalization.T("bucket_double"), CarromLocalization.T("bucket_double_sub"), new Vector2(0.06f, 0.068f), new Vector2(0.66f, 0.165f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 20, 0.08f, 0f, () => ClaimCoinBucketAction(true)), "bucket_double", "bucket_double_sub");
            BindBtnLoc(CreateTactileButton("CloseBucketBtn", card.transform, CarromLocalization.T("common_close"), "", new Vector2(0.69f, 0.068f), new Vector2(0.94f, 0.165f), ColCardWarmTop, ColCardBot, ColBorderWarm, ColInk, 20, 0.06f, 0f, () => SetModalVisible(_bucketModal, false)), "common_close");
            _bucketModal.SetActive(false);
        }

        private void ClaimCoinBucketAction(bool doubled)
        {
            if (_dailyHooks == null) return;
            if (doubled && _adMob != null)
            {
                if (_bucketStatusText != null) _bucketStatusText.text = CarromLocalization.T("bucket_loading");
                _adMob.ShowRewardedPlacement("rewarded_bucket_2x", _save?.userId, earned =>
                {
                    if (!earned)
                    {
                        if (_bucketStatusText != null) _bucketStatusText.text = CarromLocalization.T("bucket_ad_incomplete");
                        return;
                    }
                    ExecuteCoinBucketClaim(doubled: true);
                }, "coin_bucket_2x");
                return;
            }
            ExecuteCoinBucketClaim(doubled);
        }

        private void ExecuteCoinBucketClaim(bool doubled)
        {
            if (_dailyHooks == null) return;
            if (_aws != null && _aws.IsOnlineAuthenticated)
            {
                int prevOnline = _save.coins;
                _aws.ClaimCoinBucket(doubled, res =>
                {
                    _sound?.PlayChestSparkle();
                    if (res?.player != null) ApplyServerPlayerDto(res.player);
                    if (_bucketStatusText != null) _bucketStatusText.text = res.doubled
                        ? CarromLocalization.Tf("bucket_collected_2x_fmt", res.coinsAwarded)
                        : CarromLocalization.Tf("bucket_collected_fmt", res.coinsAwarded);
                    ShowLobbyToast(CarromLocalization.Tf("bucket_collected_fmt", res.coinsAwarded));
                    _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.55f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevOnline, _save.coins, 14);
                    if (!doubled) TryShowActionNativeAd("interstitial_coin_bucket_collect");
                }, err =>
                {
                    _sound?.PlayTap();
                    if (_bucketStatusText != null) _bucketStatusText.text = CarromLocalization.T("bucket_filling");
                });
                return;
            }

            var localRes = _dailyHooks.ClaimCoinBucket(DateTime.UtcNow, doubled);
            if (!localRes.Claimed)
            {
                _sound?.PlayTap();
                if (_bucketStatusText != null) _bucketStatusText.text = CarromLocalization.T("bucket_filling");
                return;
            }
            _sound?.PlayChestSparkle();
            int prevCoins = _save.coins;
            _save.coins += localRes.CoinsAwarded;
            CarromSaveStore.Save(_save);
            RefreshDailyHooksUi();
            if (_bucketStatusText != null) _bucketStatusText.text = doubled
                ? CarromLocalization.Tf("bucket_collected_2x_fmt", localRes.CoinsAwarded)
                : CarromLocalization.Tf("bucket_collected_fmt", localRes.CoinsAwarded);
            ShowLobbyToast(CarromLocalization.Tf("bucket_collected_fmt", localRes.CoinsAwarded));
            _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.55f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevCoins, _save.coins, 14);
            if (!doubled) TryShowActionNativeAd("interstitial_coin_bucket_collect");
        }

        private void BuildChestsVaultModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _chestsModal = CreateStudioCard("ChestsVaultModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.01f, 0.005f, 0.86f), new Color(0.02f, 0.01f, 0.005f, 0.92f), Color.clear, 0f);
            var card = CreateStudioCard("ChestsCard", _chestsModal.transform, new Vector2(0.05f, 0.19f), new Vector2(0.95f, 0.82f), ColCardTop, ColCardBot, ColBorderBrass, 0.10f);

            var chestsTitle = CreateText("ChestsTitle", card.transform, CarromLocalization.T("chests_title"), _fontDisplay, 34, ColGold, TextAlignmentOptions.Center, new Vector2(0.14f, 0.87f), new Vector2(0.86f, 0.96f));
            chestsTitle.enableAutoSizing = true; chestsTitle.fontSizeMin = 20f; chestsTitle.fontSizeMax = 34f;
            BindLoc(chestsTitle, "chests_title");
            CreateModalCloseButton("CloseChestsXBtn", card.transform, () => SetModalVisible(_chestsModal, false));
            _chestsStatusText = CreateText("ChestsSub", card.transform, CarromLocalization.T("chests_sub"), _fontMono, 15, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.87f));
            _chestsStatusText.enableAutoSizing = true; _chestsStatusText.fontSizeMin = 11f; _chestsStatusText.fontSizeMax = 15f;
            BindLoc(_chestsStatusText, "chests_sub");

            for (int slot = 0; slot < 4; slot++)
            {
                float x0 = 0.04f + slot * 0.235f;
                var slotGo = CreateStudioCard($"KitBoxSlot_{slot}", card.transform, new Vector2(x0, 0.50f), new Vector2(x0 + 0.215f, 0.78f), ColCardWarmTop, ColCardWarmBot, slot == 2 ? ColBorderBrass : ColBorderWarm, 0.18f);
                var btn = slotGo.AddComponent<Button>();
                btn.targetGraphic = slotGo.GetComponent<Image>();
                slotGo.AddComponent<TactileBevelButton>();
                _kitBoxIcons[slot] = CreateArtImage("KitBoxIcon3D", slotGo.transform, "Icons3D/icon_chest_bronze", new Vector2(0.12f, 0.34f), new Vector2(0.88f, 0.94f));
                _kitBoxLabels[slot] = CreateText("KitBoxLbl", slotGo.transform, CarromLocalization.T("chests_slot_empty"), _fontMono, 17, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.36f));
                _kitBoxLabels[slot].enableAutoSizing = true; _kitBoxLabels[slot].fontSizeMin = 11f; _kitBoxLabels[slot].fontSizeMax = 17f;
                _kitBoxButtons[slot] = btn;
            }

            BindBtnLoc(CreateTactileButton("OpenKeyVaultBtn", card.transform, CarromLocalization.T("chests_key_vault_btn"), CarromLocalization.T("chests_key_vault_sub"), new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.46f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 22, 0.10f, 0f, TryOpenGoldenKeyVaultAction), "chests_key_vault_btn", "chests_key_vault_sub");
            BindBtnLoc(CreateIconTactileButton("BonusVaultAdBtn", card.transform, CarromLocalization.T("chests_bonus_ad_btn"), CarromLocalization.T("chests_bonus_ad_sub"), new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.31f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 21, 0.10f, 0.45f,
                CarromUtilityIconKind.RewardVideo, Color.white, ClaimBonusVaultRewardedAction), "chests_bonus_ad_btn", "chests_bonus_ad_sub");
            BindBtnLoc(CreateTactileButton("CloseChestsBtn", card.transform, CarromLocalization.T("common_close"), "", new Vector2(0.28f, 0.05f), new Vector2(0.72f, 0.16f), ColCardWarmTop, ColCardBot, ColBorderWarm, ColInk, 21, 0.06f, 0f, () => SetModalVisible(_chestsModal, false)), "common_close");
            _chestsModal.SetActive(false);
        }

        private int GetDailyRewardedUsage(string key)
        {
            string fullKey = $"ESS_Carrom_Rwd_{key}_{DateTime.UtcNow:yyyyMMdd}";
            return PlayerPrefs.GetInt(fullKey, 0);
        }

        private void IncrementDailyRewardedUsage(string key)
        {
            string fullKey = $"ESS_Carrom_Rwd_{key}_{DateTime.UtcNow:yyyyMMdd}";
            PlayerPrefs.SetInt(fullKey, PlayerPrefs.GetInt(fullKey, 0) + 1);
            PlayerPrefs.Save();
        }

        private void ClaimBonusVaultRewardedAction()
        {
            _sound?.PlayTap();
            const int dailyCap = 3;
            int used = GetDailyRewardedUsage("chest_boost");
            if (used >= dailyCap || (_adMob != null && !_adMob.IsPlacementEnabled("rewarded_chest_boost")))
            {
                if (_chestsStatusText != null) _chestsStatusText.text = CarromLocalization.T("chests_daily_limit");
                return;
            }
            Action grantBonus = () =>
            {
                IncrementDailyRewardedUsage("chest_boost");
                int prevCoins = _save.coins;
                _save.coins += 250;
                if (_dailyHooks != null) _dailyHooks.State.goldenKeys += 1;
                CarromSaveStore.Save(_save);
                _sound?.PlayChestSparkle();
                RefreshAllHudLabels();
                RefreshDailyHooksUi();
                int left = Mathf.Max(0, dailyCap - GetDailyRewardedUsage("chest_boost"));
                if (_chestsStatusText != null) _chestsStatusText.text = CarromLocalization.Tf("chests_claimed_fmt", left);
                _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.42f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevCoins, _save.coins, 12);
                if (_aws != null && _aws.IsOnlineAuthenticated)
                {
                    _aws.ClaimRewardedBonus("chest_boost", Guid.NewGuid().ToString("N"), res =>
                    {
                        if (res?.player != null) ApplyServerPlayerDto(res.player);
                    }, _ => { });
                }
            };
            if (_adMob != null)
            {
                if (_chestsStatusText != null) _chestsStatusText.text = CarromLocalization.T("chests_loading_ad");
                _adMob.ShowRewardedPlacement("rewarded_chest_boost", _save?.userId, earned =>
                {
                    if (earned) grantBonus();
                    else if (_chestsStatusText != null) _chestsStatusText.text = CarromLocalization.T("chests_ad_retry");
                }, "chest_boost");
            }
            else grantBonus();
        }

        private void BuildCoinRescueModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _coinRescueModal = CreateStudioCard("CoinRescueModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.01f, 0.005f, 0.86f), new Color(0.02f, 0.01f, 0.005f, 0.92f), Color.clear, 0f);
            var card = CreateStudioCard("CoinRescueCard", _coinRescueModal.transform, new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.72f), ColCardTop, ColCardBot, ColGold, 0.12f);

            CreateArtImage("RescueCoinIcon", card.transform, "Icons3D/icon_coin_gold", new Vector2(0.39f, 0.72f), new Vector2(0.61f, 0.94f));
            CreateModalCloseButton("CloseRescueXBtn", card.transform, () => SetModalVisible(_coinRescueModal, false));
            var rescueTitle = CreateText("RescueTitle", card.transform, CarromLocalization.T("rescue_title"), _fontDisplay, 34, ColGold, TextAlignmentOptions.Center, new Vector2(0.08f, 0.58f), new Vector2(0.92f, 0.72f));
            rescueTitle.enableAutoSizing = true; rescueTitle.fontSizeMin = 20f; rescueTitle.fontSizeMax = 34f;
            BindLoc(rescueTitle, "rescue_title");
            _coinRescueBodyText = CreateText("RescueBody", card.transform, CarromLocalization.T("rescue_default_body"), _fontBody, 20, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.58f));
            _coinRescueBodyText.textWrappingMode = TextWrappingModes.Normal;
            _coinRescueBodyText.enableAutoSizing = true; _coinRescueBodyText.fontSizeMin = 13f; _coinRescueBodyText.fontSizeMax = 20f;
            _coinRescueStatusText = CreateText("RescueStatus", card.transform, CarromLocalization.Tf("rescue_status_fmt", 3), _fontMono, 16, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.06f, 0.35f), new Vector2(0.94f, 0.44f));
            _coinRescueStatusText.enableAutoSizing = true; _coinRescueStatusText.fontSizeMin = 11f; _coinRescueStatusText.fontSizeMax = 16f;

            BindBtnLoc(CreateIconTactileButton("ClaimCoinRescueBtn", card.transform, CarromLocalization.T("rescue_btn"), CarromLocalization.T("rescue_btn_sub"), new Vector2(0.07f, 0.18f), new Vector2(0.93f, 0.33f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 23, 0.10f, 0.65f,
                CarromUtilityIconKind.RewardVideo, Color.white, ClaimCoinRescueRewardedAction), "rescue_btn", "rescue_btn_sub");
            BindBtnLoc(CreateTactileButton("CloseRescueBtn", card.transform, CarromLocalization.T("rescue_later"), "", new Vector2(0.24f, 0.05f), new Vector2(0.76f, 0.15f), ColCardWarmTop, ColCardBot, ColBorderWarm, ColInk, 20, 0.06f, 0f, () => SetModalVisible(_coinRescueModal, false)), "rescue_later");
            _coinRescueModal.SetActive(false);
        }

        private void OpenCoinRescueModal(string reason)
        {
            if (_coinRescueBodyText != null) _coinRescueBodyText.text = string.IsNullOrEmpty(reason) ? CarromLocalization.T("rescue_default_body") : reason;
            int left = Mathf.Max(0, 3 - GetDailyRewardedUsage("coin_rescue"));
            if (_coinRescueStatusText != null)
            {
                _coinRescueStatusText.text = left > 0
                    ? CarromLocalization.Tf("rescue_status_fmt", left)
                    : CarromLocalization.T("rescue_status_exhausted");
            }
            SetModalVisible(_coinRescueModal, true);
        }

        private void ClaimCoinRescueRewardedAction()
        {
            _sound?.PlayTap();
            const int dailyCap = 3;
            int used = GetDailyRewardedUsage("coin_rescue");
            if (used >= dailyCap || (_adMob != null && !_adMob.IsPlacementEnabled("interstitial_bonus_coin_rescue")))
            {
                if (_coinRescueStatusText != null) _coinRescueStatusText.text = CarromLocalization.T("rescue_status_exhausted");
                return;
            }
            Action grantRescue = () =>
            {
                IncrementDailyRewardedUsage("coin_rescue");
                int prevCoins = _save.coins;
                _save.coins += 300;
                CarromSaveStore.Save(_save);
                _sound?.PlayChestSparkle();
                RefreshAllHudLabels();
                SetModalVisible(_coinRescueModal, false);
                ShowLobbyToast(CarromLocalization.T("rescue_added_toast"));
                _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.45f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevCoins, _save.coins, 14);
                if (_aws != null && _aws.IsOnlineAuthenticated)
                {
                    _aws.ClaimRewardedBonus("coin_rescue", Guid.NewGuid().ToString("N"), res =>
                    {
                        if (res?.player != null) ApplyServerPlayerDto(res.player);
                    }, _ => { });
                }
            };
            if (_adMob != null)
            {
                if (_coinRescueStatusText != null) _coinRescueStatusText.text = CarromLocalization.T("rescue_loading");
                _adMob.ShowBonusInterstitialPlacement("interstitial_bonus_coin_rescue", earned =>
                {
                    if (earned) grantRescue();
                    else if (_coinRescueStatusText != null) _coinRescueStatusText.text = CarromLocalization.T("chests_ad_retry");
                });
            }
            else grantRescue();
        }

        // ==================== OPTION 7A: GOOGLE · APPLE · FACEBOOK · SNAPCHAT SOCIAL CONNECT ====================

        private TMP_Text _profileStatsSummaryText;
        private TMP_Text _socialModalTitleText;
        private TMP_Text _socialModalCloseBtnText;

        private void BuildSocialConnectModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _socialConnectModal = CreateStudioCard("SocialConnectModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.01f, 0.005f, 0.88f), new Color(0.02f, 0.01f, 0.005f, 0.94f), Color.clear, 0f);
            var card = CreateStudioCard("SocialCard", _socialConnectModal.transform, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.88f), ColCardTop, ColCardBot, ColBorderBrass, 0.10f);

            CreateArtImage("SocTrophy", card.transform, "Icons3D/icon_club_crest", new Vector2(0.06f, 0.83f), new Vector2(0.21f, 0.96f));
            var socTitle = CreateText("SocTitle", card.transform, CarromLocalization.T("social_title"), _fontDisplay, 30, ColGold, TextAlignmentOptions.Left, new Vector2(0.23f, 0.88f), new Vector2(0.82f, 0.96f));
            socTitle.enableAutoSizing = true; socTitle.fontSizeMin = 18f; socTitle.fontSizeMax = 30f;
            _socialModalTitleText = socTitle;
            BindLoc(socTitle, "social_title");
            CreateModalCloseButton("CloseSocialXBtn", card.transform, () => SetModalVisible(_socialConnectModal, false));
            _profileStatsSummaryText = CreateText("ProfStats", card.transform, "ELO 1,200 · WINS 0 · COINS 1,000", _fontDisplay, 20, ColInk, TextAlignmentOptions.Left, new Vector2(0.23f, 0.82f), new Vector2(0.94f, 0.88f));
            _profileStatsSummaryText.enableAutoSizing = true; _profileStatsSummaryText.fontSizeMin = 13f; _profileStatsSummaryText.fontSizeMax = 20f;

            var copyIdBtn = CreateTactileButton("CopyPlayerIdBtn", card.transform, CarromLocalization.T("social_copy_id"), "", new Vector2(0.07f, 0.725f), new Vector2(0.93f, 0.795f), ColCardWarmTop, ColCardWarmBot, ColBorderBrass, ColGold, 22, 0.06f, 0f, () =>
            {
                string pid = string.IsNullOrEmpty(_save?.userId) ? "ESS-GUEST" : $"ESS-{_save.userId.Substring(0, Math.Min(8, _save.userId.Length)).ToUpperInvariant()}";
                GUIUtility.systemCopyBuffer = pid;
                _sound?.PlayTap();
                if (_socialConnectStatusText != null) _socialConnectStatusText.text = CarromLocalization.Tf("social_copied_id_fmt", pid);
            });
            BindBtnLoc(copyIdBtn, "social_copy_id");

            _socialConnectStatusText = CreateText("SocSub", card.transform, CarromLocalization.T("social_guest_status"), _fontDisplay, 18, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.05f, 0.655f), new Vector2(0.95f, 0.715f));
            _socialConnectStatusText.enableAutoSizing = true; _socialConnectStatusText.fontSizeMin = 12f; _socialConnectStatusText.fontSizeMax = 18f;

#if UNITY_IOS
            string googleSubKey = "social_google_sub_ios";
#else
            string googleSubKey = "social_google_sub_play";
#endif
            BindBtnLoc(CreateTactileButton("LinkGoogleBtn", card.transform, CarromLocalization.T("social_google"), CarromLocalization.T(googleSubKey), new Vector2(0.07f, 0.535f), new Vector2(0.93f, 0.635f), new Color(0.97f, 0.96f, 0.94f), new Color(0.86f, 0.84f, 0.80f), new Color(0.26f, 0.52f, 0.96f), new Color(0.11f, 0.11f, 0.14f), 25, 0.09f, 0f, () => LinkSocialProviderAction("google")), "social_google", googleSubKey);
            BindBtnLoc(CreateTactileButton("LinkFacebookBtn", card.transform, CarromLocalization.T("social_facebook"), CarromLocalization.T("social_facebook_sub"), new Vector2(0.07f, 0.420f), new Vector2(0.93f, 0.520f), new Color(0.12f, 0.50f, 0.98f), new Color(0.07f, 0.36f, 0.78f), new Color(0.05f, 0.24f, 0.56f), Color.white, 25, 0.09f, 0f, () => LinkSocialProviderAction("facebook")), "social_facebook", "social_facebook_sub");
            BindBtnLoc(CreateTactileButton("LinkSnapchatBtn", card.transform, CarromLocalization.T("social_snapchat"), CarromLocalization.T("social_snapchat_sub"), new Vector2(0.07f, 0.305f), new Vector2(0.93f, 0.405f), new Color(1.00f, 0.98f, 0.12f), new Color(0.92f, 0.84f, 0.02f), new Color(0.68f, 0.58f, 0.00f), new Color(0.09f, 0.08f, 0.05f), 25, 0.09f, 0f, () => LinkSocialProviderAction("snapchat")), "social_snapchat", "social_snapchat_sub");
#if UNITY_IOS || UNITY_EDITOR
            BindBtnLoc(CreateTactileButton("LinkAppleBtn", card.transform, CarromLocalization.T("social_apple"), CarromLocalization.T("social_apple_sub"), new Vector2(0.07f, 0.190f), new Vector2(0.93f, 0.290f), new Color(0.18f, 0.18f, 0.20f), new Color(0.08f, 0.08f, 0.10f), ColBorderBrass, Color.white, 25, 0.09f, 0f, () => LinkSocialProviderAction("apple")), "social_apple", "social_apple_sub");
#endif

            var closeSocialBtn = CreateTactileButton("CloseSocialBtn", card.transform, CarromLocalization.T("social_close"), "", new Vector2(0.18f, 0.065f), new Vector2(0.82f, 0.155f), ColCardWarmTop, ColCardBot, ColBorderWarm, ColInk, 24, 0.06f, 0f, () => { MarkFirstLaunchRegisterPromptSeen(); SetModalVisible(_socialConnectModal, false); });
            _socialModalCloseBtnText = closeSocialBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (_socialModalCloseBtnText != null) { _socialModalCloseBtnText.enableAutoSizing = true; _socialModalCloseBtnText.fontSizeMin = 14f; _socialModalCloseBtnText.fontSizeMax = 24f; }
            BindBtnLoc(closeSocialBtn, "social_close");
            _socialConnectModal.SetActive(false);
        }

        private void BuildForceUpdateModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _forceUpdateModal = CreateStudioCard("ForceUpdateBlockingModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.03f, 0.07f, 0.96f), new Color(0.01f, 0.01f, 0.03f, 0.99f), Color.clear, 0f);
            var blockerImg = _forceUpdateModal.GetComponent<Image>();
            if (blockerImg != null) blockerImg.raycastTarget = true;

            var card = CreateStudioCard("ForceUpdateCard", _forceUpdateModal.transform, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.76f), ColCardTop, ColCardBot, ColGold, 0.12f);
            CreateArtImage("ForceUpdCrest", card.transform, "Icons3D/icon_club_crest", new Vector2(0.37f, 0.73f), new Vector2(0.63f, 0.93f));
            var forceTitle = CreateText("ForceUpdTitle", card.transform, CarromLocalization.T("force_upd_title"), _fontDisplay, 38, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.72f));
            forceTitle.enableAutoSizing = true; forceTitle.fontSizeMin = 22f; forceTitle.fontSizeMax = 38f;
            BindLoc(forceTitle, "force_upd_title");
#if UNITY_IOS
            string forceBodyKey = "force_upd_body_ios";
            string forceBtnKey = "force_upd_btn_ios";
#else
            string forceBodyKey = "force_upd_body_play";
            string forceBtnKey = "force_upd_btn_play";
#endif
            _forceUpdateBodyText = CreateText("ForceUpdBody", card.transform, CarromLocalization.T(forceBodyKey), _fontDisplay, 22, ColInk, TextAlignmentOptions.Center, new Vector2(0.07f, 0.34f), new Vector2(0.93f, 0.57f));
            _forceUpdateBodyText.textWrappingMode = TextWrappingModes.Normal;
            _forceUpdateBodyText.enableAutoSizing = true; _forceUpdateBodyText.fontSizeMin = 14f; _forceUpdateBodyText.fontSizeMax = 22f;
            BindLoc(_forceUpdateBodyText, forceBodyKey);

            BindBtnLoc(CreateTactileButton("ForceUpdCancelBtn", card.transform, CarromLocalization.T("common_cancel"), "", new Vector2(0.06f, 0.15f), new Vector2(0.43f, 0.30f), ColCardWarmTop, ColCardBot, ColBorderWarm, ColInk, 22, 0.08f, 0f, ExitAppFromForceUpdate), "common_cancel");
            BindBtnLoc(CreateTactileButton("ForceUpdPlayBtn", card.transform, CarromLocalization.T(forceBtnKey), "", new Vector2(0.46f, 0.15f), new Vector2(0.94f, 0.30f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 22, 0.10f, 0.65f, StartMandatoryStoreUpdate), forceBtnKey);

            var subLbl = CreateText("ForceUpdSub", card.transform, CarromLocalization.T("force_upd_sub"), _fontDisplay, 14, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.13f));
            subLbl.enableAutoSizing = true; subLbl.fontSizeMin = 11f; subLbl.fontSizeMax = 15f;
            BindLoc(subLbl, "force_upd_sub");
            _forceUpdateModal.SetActive(false);
        }

        private void BuildMaintenanceModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _maintenanceModal = CreateStudioCard("MaintenanceBlockingModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.03f, 0.07f, 0.96f), new Color(0.01f, 0.01f, 0.03f, 0.99f), Color.clear, 0f);
            var blockerImg = _maintenanceModal.GetComponent<Image>();
            if (blockerImg != null) blockerImg.raycastTarget = true;

            var card = CreateStudioCard("MaintenanceCard", _maintenanceModal.transform, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.76f), ColCardTop, ColCardBot, ColGold, 0.12f);
            CreateArtImage("MaintCrest", card.transform, "Icons3D/icon_club_crest", new Vector2(0.37f, 0.73f), new Vector2(0.63f, 0.93f));
            var maintTitle = CreateText("MaintTitle", card.transform, "SCHEDULED MAINTENANCE", _fontDisplay, 34, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.72f));
            maintTitle.enableAutoSizing = true; maintTitle.fontSizeMin = 20f; maintTitle.fontSizeMax = 34f;

            _maintenanceBodyText = CreateText("MaintBody", card.transform, "Carrom Clash servers are undergoing quick maintenance. Back in a few minutes.", _fontDisplay, 22, ColInk, TextAlignmentOptions.Center, new Vector2(0.07f, 0.34f), new Vector2(0.93f, 0.57f));
            _maintenanceBodyText.textWrappingMode = TextWrappingModes.Normal;
            _maintenanceBodyText.enableAutoSizing = true; _maintenanceBodyText.fontSizeMin = 14f; _maintenanceBodyText.fontSizeMax = 22f;

            CreateTactileButton("MaintExitBtn", card.transform, "EXIT", "", new Vector2(0.06f, 0.15f), new Vector2(0.40f, 0.30f), ColCardWarmTop, ColCardBot, ColBorderWarm, ColInk, 22, 0.08f, 0f, ExitAppFromForceUpdate);
            CreateTactileButton("MaintRetryBtn", card.transform, "RETRY CONNECTION", "", new Vector2(0.43f, 0.15f), new Vector2(0.94f, 0.30f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 22, 0.10f, 0.65f, RetryMaintenanceConnection);

            var subLbl = CreateText("MaintSub", card.transform, "Your coins, trophies and progress are completely safe.", _fontDisplay, 14, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.13f));
            subLbl.enableAutoSizing = true; subLbl.fontSizeMin = 11f; subLbl.fontSizeMax = 15f;
            _maintenanceModal.SetActive(false);
        }

        public static bool ShouldShowMaintenanceOverlay(bool maintenanceMode) => maintenanceMode;

        private void ApplyMaintenanceModeState(bool enabled, string message)
        {
            _maintenanceModeActive = ShouldShowMaintenanceOverlay(enabled);
            if (!string.IsNullOrWhiteSpace(message))
            {
                _maintenanceMessage = message.Trim();
            }
            else if (string.IsNullOrWhiteSpace(_maintenanceMessage))
            {
                _maintenanceMessage = "Carrom Clash servers are undergoing quick maintenance. Back in a few minutes.";
            }

            if (_maintenanceBodyText != null)
            {
                _maintenanceBodyText.text = _maintenanceMessage;
            }

            if (_maintenanceModal == null) return;

            if (_maintenanceModeActive)
            {
                _pendingAutoQueueOnConnect = false;
                _pendingQueueConnectStartedAt = -1f;
                _vsIsPublicSearch = false;
                _pendingPrivateAction = 0;
                _maintenanceModal.transform.SetAsLastSibling();
                if (!_maintenanceModal.activeSelf)
                {
                    SetModalVisible(_maintenanceModal, true);
                }
                _adMob?.SetModalOverlayOpen(true);
            }
            else if (_maintenanceModal.activeSelf)
            {
                SetModalVisible(_maintenanceModal, false);
                _adMob?.SetModalOverlayOpen(IsAnyModalOpen());
                ShowLobbyToast("SERVERS BACK ONLINE · WELCOME BACK!");
            }
        }

        private void ApplyLobbyAnnouncementBanner(string bannerText)
        {
            string trimmed = bannerText != null ? bannerText.Trim() : "";
            bool hasBanner = !string.IsNullOrEmpty(trimmed);
            if (_lobbyAnnouncementText != null) _lobbyAnnouncementText.text = trimmed;
            if (_lobbyAnnouncementBar != null) _lobbyAnnouncementBar.SetActive(hasBanner);
            if (_lobbyClubChipObj != null) _lobbyClubChipObj.SetActive(!hasBanner);
        }

        private void RetryMaintenanceConnection()
        {
            _sound?.PlayTap();
            if (_maintenanceBodyText != null)
            {
                _maintenanceBodyText.text = "Checking server status...";
            }
            TriggerMandatoryUpdateCheck(includePlayStoreNative: false);
        }

        private void HandlePushTokenCaptured(string token)
        {
            TrySyncPushTokenToCarromApi(token);
        }

        private void TrySyncPushTokenToCarromApi(string explicitToken = null)
        {
            string tok = !string.IsNullOrWhiteSpace(explicitToken)
                ? explicitToken.Trim()
                : Emperor.CarromClash.Push.ESSGamePushBootstrap.LatestPushToken;
            if (string.IsNullOrWhiteSpace(tok) || tok == _lastSyncedPushToken) return;
            if (_aws == null || !_aws.IsOnlineAuthenticated) return;
            _lastSyncedPushToken = tok;
            string cc = _save != null && !string.IsNullOrWhiteSpace(_save.countryCode) ? _save.countryCode : "IN";
            _aws.RegisterPushToken(tok, cc, Application.version);
        }

        public const string CanonicalIosAppStoreUrl = "https://apps.apple.com/app/id6843290784";

        public static string ResolveIosAppStoreUrl(string serverAppStoreUrl)
        {
            if (!string.IsNullOrWhiteSpace(serverAppStoreUrl) &&
                (serverAppStoreUrl.IndexOf("apps.apple.com", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 serverAppStoreUrl.StartsWith("itms-apps:", StringComparison.OrdinalIgnoreCase)))
            {
                return serverAppStoreUrl.Trim();
            }
            return CanonicalIosAppStoreUrl;
        }

        public static int CompareSemanticVersions(string a, string b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return 0;
            string[] pa = a.Trim().Split('.');
            string[] pb = b.Trim().Split('.');
            int maxLen = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < maxLen; i++)
            {
                int va = 0;
                int vb = 0;
                if (i < pa.Length && !int.TryParse(pa[i].Trim(), out va)) return 0;
                if (i < pb.Length && !int.TryParse(pb[i].Trim(), out vb)) return 0;
                if (va > vb) return 1;
                if (va < vb) return -1;
            }
            return 0;
        }

        public static bool ShouldForceMandatoryUpdate(
            int currentVersionCode,
            int currentIosBuildNumber,
            int minSupportedVersionCode,
            int minSupportedIosBuildNumber,
            bool playStoreUpdateAvailable,
            int playStoreAvailableVersionCode,
            bool isIos,
            bool iosAppStoreUpdateAvailable = false)
        {
            if (isIos)
            {
                return minSupportedIosBuildNumber > currentIosBuildNumber || iosAppStoreUpdateAvailable;
            }
            if (minSupportedVersionCode > currentVersionCode)
            {
                return true;
            }
            return playStoreUpdateAvailable && (playStoreAvailableVersionCode <= 0 || playStoreAvailableVersionCode > currentVersionCode);
        }

        private void TriggerMandatoryUpdateCheck(bool includePlayStoreNative)
        {
            if (!_isCheckingForceUpdate)
            {
                StartCoroutine(CheckForceUpdateGateRoutine());
            }
            if (includePlayStoreNative)
            {
                CheckPlayStoreNativeUpdate();
                CheckIosAppStoreUpdate();
            }
        }

        private void CheckIosAppStoreUpdate()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (!_isCheckingIosStore)
            {
                StartCoroutine(CheckIosAppStoreLookupRoutine());
            }
#endif
        }

        private System.Collections.IEnumerator CheckIosAppStoreLookupRoutine()
        {
            if (_isCheckingIosStore) yield break;
            _isCheckingIosStore = true;
            try
            {
                using (var req = UnityEngine.Networking.UnityWebRequest.Get("https://itunes.apple.com/lookup?id=6843290784"))
                {
                    req.timeout = 5;
                    yield return req.SendWebRequest();
                    if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success) yield break;
                    var lookup = JsonUtility.FromJson<ItunesLookupResponseDto>(req.downloadHandler.text);
                    if (lookup == null || lookup.results == null || lookup.results.Length == 0) yield break;
                    var entry = lookup.results[0];
                    if (entry == null) yield break;
                    if (!string.IsNullOrEmpty(entry.trackViewUrl))
                    {
                        _forceUpdateStoreUrl = ResolveIosAppStoreUrl(entry.trackViewUrl);
                    }
                    _iosAppStoreUpdateAvailable = CompareSemanticVersions(entry.version, Application.version) > 0;
                    EvaluateAndApplyMandatoryUpdateModal();
                }
            }
            finally
            {
                _isCheckingIosStore = false;
            }
        }

        private void CheckPlayStoreNativeUpdate()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carrom.CarromAppUpdateBridge"))
                {
                    bridge.CallStatic("checkForPlayUpdate", gameObject.name);
                }
            }
            catch
            {
                // Non-Play or test runtimes safely rely on server /v1/config/version.
            }
#endif
        }

        public void OnPlayUpdateAvailabilityResult(string payload)
        {
            bool available = false;
            int availVer = 0;
            if (!string.IsNullOrEmpty(payload) && payload.StartsWith("AVAILABLE:", StringComparison.Ordinal))
            {
                string[] parts = payload.Split(':');
                if (parts.Length >= 2) int.TryParse(parts[1], out availVer);
                available = true;
            }
            else if (string.Equals(payload, "NONE", StringComparison.Ordinal))
            {
                available = false;
                availVer = 0;
            }
            else
            {
                // Ignore transient Play Core errors cleanly while retaining existing evaluation.
                EvaluateAndApplyMandatoryUpdateModal();
                return;
            }

            _playStoreUpdateAvailable = available;
            _playStoreAvailableVersionCode = availVer;
            EvaluateAndApplyMandatoryUpdateModal();
        }

        public void OnPlayUpdateStoreFallback(string storeUrl)
        {
            string url = !string.IsNullOrEmpty(storeUrl) ? storeUrl : _forceUpdateStoreUrl;
            Application.OpenURL(url);
        }

        private void StartMandatoryStoreUpdate()
        {
            _sound?.PlayTap();
            _mandatoryUpdateFlowLaunched = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carrom.CarromAppUpdateBridge"))
                {
                    bridge.CallStatic("startImmediateUpdateOrOpenPlayStore", gameObject.name, _forceUpdateStoreUrl);
                    return;
                }
            }
            catch
            {
                // Fall back to direct URL open below.
            }
#endif
            Application.OpenURL(_forceUpdateStoreUrl);
        }

        private void ExitAppFromForceUpdate()
        {
            _sound?.PlayTap();
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carrom.CarromAppUpdateBridge"))
                {
                    bridge.CallStatic("exitApplicationCleanly");
                }
            }
            catch
            {
                // Ignore bridge exception and let Application.Quit close cleanly.
            }
#endif
            Application.Quit(0);
        }

        private void EvaluateAndApplyMandatoryUpdateModal()
        {
#if UNITY_IOS
            const bool isIos = true;
#else
            const bool isIos = false;
#endif
            bool requiresUpdate = ShouldForceMandatoryUpdate(
                CarromBuildConfig.CurrentAndroidVersionCode,
                CarromBuildConfig.CurrentIosBuildNumber,
                _serverMinVersionCode,
                _serverMinIosBuild,
                _playStoreUpdateAvailable,
                _playStoreAvailableVersionCode,
                isIos,
                _iosAppStoreUpdateAvailable);

            if (!requiresUpdate || _forceUpdateModal == null) return;

            bool triggeredByServer = isIos
                ? (_serverMinIosBuild > CarromBuildConfig.CurrentIosBuildNumber)
                : (_serverMinVersionCode > CarromBuildConfig.CurrentAndroidVersionCode);
            if (_forceUpdateBodyText != null && !string.IsNullOrEmpty(_serverForceUpdateMessage) && triggeredByServer)
            {
                _forceUpdateBodyText.text = _serverForceUpdateMessage;
            }
            _pendingAutoQueueOnConnect = false;
            _forceUpdateModal.transform.SetAsLastSibling();
            if (!_forceUpdateModal.activeSelf)
            {
                SetModalVisible(_forceUpdateModal, true);
            }
            _adMob?.SetModalOverlayOpen(true);
        }

        private System.Collections.IEnumerator CheckForceUpdateGateRoutine()
        {
            if (_isCheckingForceUpdate) yield break;
            _isCheckingForceUpdate = true;
            try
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
#if UNITY_IOS
                    _forceUpdateStoreUrl = ResolveIosAppStoreUrl(dto.appStoreUrl);
#else
                    if (!string.IsNullOrEmpty(dto.playStoreUrl)) _forceUpdateStoreUrl = dto.playStoreUrl;
#endif
                    _serverMinVersionCode = dto.minSupportedVersionCode;
                    _serverMinIosBuild = dto.minSupportedIosBuildNumber;
                    if (!string.IsNullOrEmpty(dto.message)) _serverForceUpdateMessage = dto.message;
                    string maintMsg = !string.IsNullOrWhiteSpace(dto.maintenanceMessage) ? dto.maintenanceMessage : dto.message;
                    ApplyMaintenanceModeState(dto.maintenanceMode, maintMsg);
                    ApplyLobbyAnnouncementBanner(dto.lobbyAnnouncementBanner);
                    if (!dto.maintenanceMode)
                    {
                        EvaluateAndApplyMandatoryUpdateModal();
                    }
                    TrySyncPushTokenToCarromApi();
                }
            }
            finally
            {
                _isCheckingForceUpdate = false;
            }
        }

        private void RefreshSocialConnectUi()
        {
            if (_profileStatsSummaryText != null && _save != null)
            {
                _profileStatsSummaryText.text = CarromLocalization.Tf("social_stats_fmt", _save.displayName, _save.eloRating.ToString("N0"), _save.totalWins, _save.totalMatches, _save.queensCovered);
            }
            if (_socialConnectStatusText == null || _save == null) return;
            if (_save.linkedProviders != null && _save.linkedProviders.Count > 0)
            {
                _socialConnectStatusText.text = CarromLocalization.Tf("social_connected_fmt", string.Join(" · ", _save.linkedProviders).ToUpperInvariant());
                _socialConnectStatusText.color = ColGold;
            }
            else
            {
                _socialConnectStatusText.text = CarromLocalization.T("social_guest_status");
                _socialConnectStatusText.color = ColEmeraldBright;
            }
        }

        public static bool ShouldUseUnauthenticatedOAuthSignIn(bool isOnlineAuthenticated)
        {
            return !isOnlineAuthenticated;
        }

        public static bool ShouldReconnectWebSocketAfterSocialAuth(
            string previousUserId,
            string newUserId,
            bool wsConnected,
            bool wsConnecting)
        {
            bool userChanged = !string.IsNullOrEmpty(newUserId) &&
                               !string.Equals(previousUserId, newUserId, StringComparison.Ordinal);
            return userChanged || (!wsConnected && !wsConnecting);
        }

        private void FinalizeVerifiedSocialLink(
            string cleanProv,
            CarromPlayerDto serverPlayer = null,
            string newAccessToken = null,
            string newRefreshToken = null)
        {
            if (_save.linkedProviders == null) _save.linkedProviders = new List<string>();
            string prevUserId = _save.userId;
            bool wasBonusAlreadyClaimed = _save.socialLinkBonusClaimed;
            int prevCoins = _save.coins;
            if (!string.IsNullOrEmpty(newAccessToken)) _save.accessToken = newAccessToken;
            if (!string.IsNullOrEmpty(newRefreshToken)) _save.refreshToken = newRefreshToken;
            if (_aws != null && (!string.IsNullOrEmpty(_save.accessToken) || !string.IsNullOrEmpty(_save.refreshToken)))
            {
                _aws.SetStoredSessionTokens(_save.accessToken, _save.refreshToken);
            }
            if (serverPlayer != null) ApplyServerPlayerDto(serverPlayer);
            if (!_save.linkedProviders.Contains(cleanProv)) _save.linkedProviders.Add(cleanProv);
            _save.provider = cleanProv;
            _cloudAccountRequiresSignIn = false;
            MarkFirstLaunchRegisterPromptSeen();

            int bonus = 0;
            if (!wasBonusAlreadyClaimed)
            {
                _save.socialLinkBonusClaimed = true;
                if (serverPlayer == null)
                {
                    bonus = 500;
                    _save.coins += bonus;
                }
                else if (_save.coins > prevCoins)
                {
                    bonus = _save.coins - prevCoins;
                }
            }
            CarromSaveStore.Save(_save);
            RefreshAllHudLabels();
            RefreshSocialConnectUi();
            RefreshSettingsModalUi();
            SetModalVisible(_socialConnectModal, false);
            if (_vicSocialCtaGo != null) _vicSocialCtaGo.SetActive(false);
            _sound?.PlayChestSparkle();

            // Reconnect WebSocket immediately when signing in from an unauthenticated / ACCOUNT_REQUIRES_OAUTH state
            // or when switching from a local guest identity into an existing cloud OAuth userId!
            if (_aws != null && _aws.IsOnlineAuthenticated)
            {
                bool userChanged = !string.IsNullOrEmpty(_save.userId) &&
                                   !string.Equals(prevUserId, _save.userId, StringComparison.Ordinal);
                if (_ws != null && ShouldReconnectWebSocketAfterSocialAuth(prevUserId, _save.userId, _ws.IsConnected, _ws.IsConnecting))
                {
                    if (userChanged && (_ws.IsConnected || _ws.IsConnecting))
                    {
                        _ws.Disconnect();
                    }
                    _ws.Connect(_aws.GetWebSocketUrl());
                }
                RefreshClubLiveCountsFromServer();
                if (_oauthConfig == null)
                {
                    _aws.FetchOAuthConfig(cfg => { if (cfg != null) _oauthConfig = cfg; });
                }
            }

            _coreClient?.TrackTelemetryEvent("carrom_clash_021", "SOCIAL_LOGIN", _save.deviceKey, _save.countryCode, $"{{\"provider\":\"{cleanProv}\"}}");
            CarromAnalytics.LogSocialLogin(cleanProv);

            string bitmojiNote = cleanProv == "snapchat" && !string.IsNullOrEmpty(_save.avatarUrl) ? " · BITMOJI SYNCED" : "";
            if (bonus > 0)
            {
                _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevCoins, _save.coins, 14);
                ShowLobbyToast($"CONNECTED {cleanProv.ToUpperInvariant()}{bitmojiNote} · +{bonus} COINS!");
            }
            else
            {
                ShowLobbyToast(CarromLocalization.Tf("toast_welcome_fmt", $"{_save.displayName.ToUpperInvariant()}{bitmojiNote}"));
            }

            if (_resumeClubMatchAfterSignIn)
            {
                _resumeClubMatchAfterSignIn = false;
                if (_tourScreen != null && _tourScreen.activeSelf && _aws != null && _aws.IsOnlineAuthenticated)
                {
                    StartSelectedCityClubMatch();
                }
            }
            else if (_resumePrivateModalAfterSignIn)
            {
                _resumePrivateModalAfterSignIn = false;
                if (_privateRoomModal != null && _privateRoomModal.activeSelf)
                {
                    SetPrivateModalStatus(CarromLocalization.T("priv_status_hint"), isError: false);
                }
            }
        }

        private void TryStartNativeAndroidGoogleSignIn()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            string webClientId = (_oauthConfig != null && !string.IsNullOrWhiteSpace(_oauthConfig.googleWebClientId))
                ? _oauthConfig.googleWebClientId
                : "186676048596-cjr8b1a61ggrdtn7fhi0511a2lteaelj.apps.googleusercontent.com";
            if (string.IsNullOrWhiteSpace(webClientId))
            {
                StartBrowserOAuthFlow("google");
                return;
            }
            _lastGoogleRequestWasExplicit = true;
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var bridge = new AndroidJavaClass("com.emperorsmartsolutions.carromclash.CarromGoogleAuthBridge"))
                {
                    bridge.CallStatic("signInExplicit", activity, webClientId, gameObject.name);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CarromClash] Native Google CredentialManager fallback: {ex.Message}");
                StartBrowserOAuthFlow("google");
            }
#else
            StartBrowserOAuthFlow("google");
#endif
        }

        // Invoked from CarromGoogleAuthBridge.java via UnitySendMessage
        public void OnNativeGoogleIdToken(string idToken)
        {
            if (string.IsNullOrWhiteSpace(idToken) || _aws == null) return;
            Action<CarromAuthResponseDto> onSuccess = res =>
            {
                FinalizeVerifiedSocialLink("google", res?.player, res?.accessToken, res?.refreshToken);
            };
            Action<string> onError = err =>
            {
                RefreshSocialConnectUi();
                if (_lastGoogleRequestWasExplicit)
                {
                    ShowLobbyToast("GOOGLE VERIFICATION FAILED · TRY AGAIN");
                }
            };
            if (ShouldUseUnauthenticatedOAuthSignIn(_aws.IsOnlineAuthenticated))
            {
                _aws.SignInWithSocialProvider("google", idToken, _save?.countryCode, onSuccess, onError);
            }
            else
            {
                _aws.LinkSocialProvider("google", idToken, onSuccess, onError);
            }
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

        // Invoked from CarromIosAuthBridge.mm via UnitySendMessage (Sign in with Apple)
        public void OnNativeAppleSignInToken(string idToken)
        {
            if (string.IsNullOrWhiteSpace(idToken) || _aws == null)
            {
                RefreshSocialConnectUi();
                ShowLobbyToast("CONNECTION LOST · PLEASE TRY APPLE SIGN-IN AGAIN");
                return;
            }
            Action<CarromAuthResponseDto> onSuccess = res =>
            {
                FinalizeVerifiedSocialLink("apple", res?.player, res?.accessToken, res?.refreshToken);
            };
            Action<string> onError = err =>
            {
                RefreshSocialConnectUi();
                ShowLobbyToast("APPLE VERIFICATION FAILED · TRY AGAIN");
            };
            if (ShouldUseUnauthenticatedOAuthSignIn(_aws.IsOnlineAuthenticated))
            {
                _aws.SignInWithSocialProvider("apple", idToken, _save?.countryCode, onSuccess, onError);
            }
            else
            {
                _aws.LinkSocialProvider("apple", idToken, onSuccess, onError);
            }
        }

        // Invoked from CarromIosAuthBridge.mm via UnitySendMessage
        public void OnNativeAppleSignInError(string reason)
        {
            RefreshSocialConnectUi();
            ShowLobbyToast("APPLE SIGN-IN CANCELLED");
        }

        // Invoked from CarromIosAuthBridge.mm (ASWebAuthenticationSession callback)
        public void OnNativeWebOAuthCallback(string callbackUrl)
        {
            if (string.IsNullOrWhiteSpace(callbackUrl) || callbackUrl.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
            {
                RefreshSocialConnectUi();
                ShowLobbyToast("SIGN-IN CANCELLED");
                return;
            }
            HandleDeepLinkActivated(callbackUrl);
        }

        private void StartBrowserOAuthFlow(string cleanProv)
        {
            if (_aws == null)
            {
                ShowLobbyToast("CONNECTING TO SERVER · TAP AGAIN IN A MOMENT");
                return;
            }

            _pendingOAuthProvider = cleanProv;
            if (_socialConnectStatusText != null)
            {
                _socialConnectStatusText.text = $"PREPARING SECURE {cleanProv.ToUpperInvariant()} SIGN-IN...";
                _socialConnectStatusText.color = ColGold;
            }
            ShowLobbyToast($"OPENING {cleanProv.ToUpperInvariant()} LOGIN...");

            // Request single-use 60s opaque OAuth launch ticket + PoP pollSecret (works BOTH authenticated & unauthenticated!)
            _aws.RequestOAuthTicket(cleanProv, tk =>
            {
                if (tk != null && !string.IsNullOrEmpty(tk.startUrl) && !string.IsNullOrEmpty(tk.sessionId))
                {
                    _pendingOAuthSessionId = tk.sessionId;
                    _pendingOAuthPollSecret = tk.pollSecret ?? "";
                    if (_socialConnectStatusText != null)
                    {
                        _socialConnectStatusText.text = $"COMPLETING {cleanProv.ToUpperInvariant()} SIGN-IN...";
                        _socialConnectStatusText.color = ColGold;
                    }
#if UNITY_IOS && !UNITY_EDITOR
                    CarromIos_StartWebOAuth(gameObject.name, tk.startUrl, "carromclash");
#else
                    Application.OpenURL(tk.startUrl);
#endif
                }
                else
                {
                    ShowLobbyToast($"UNABLE TO START {cleanProv.ToUpperInvariant()} LOGIN");
                    RefreshSocialConnectUi();
                }
            }, err =>
            {
                ShowLobbyToast($"UNABLE TO START {cleanProv.ToUpperInvariant()} LOGIN");
                RefreshSocialConnectUi();
            });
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
            string pollSecret = _pendingOAuthPollSecret;
            try
            {
                for (int attempt = 0; attempt < 6; attempt++)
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
                            _pendingOAuthPollSecret = "";
                            FinalizeVerifiedSocialLink(
                                string.IsNullOrEmpty(res.provider) ? _pendingOAuthProvider : res.provider.ToLowerInvariant(),
                                res.player,
                                res.accessToken,
                                res.refreshToken);
                        }
                        else
                        {
                            _pendingOAuthSessionId = "";
                            _pendingOAuthPollSecret = "";
                            RefreshSocialConnectUi();
                            ShowLobbyToast(string.IsNullOrEmpty(res.message) ? "SIGN-IN NOT COMPLETED" : res.message.ToUpperInvariant());
                        }
                        finished = true;
                    }, err =>
                    {
                        // Only abort immediately on explicit 401 unauthorized; allow brief retries on transient network blips.
                        bool hardUnauthorized = !string.IsNullOrEmpty(err) && err.StartsWith("HTTP 401:", StringComparison.Ordinal);
                        if (hardUnauthorized)
                        {
                            _pendingOAuthSessionId = "";
                            _pendingOAuthPollSecret = "";
                        }
                        else
                        {
                            keepTrying = true;
                        }
                        finished = true;
                    }, pollSecret: pollSecret);

                    while (!finished) yield return null;
                    if (string.IsNullOrEmpty(_pendingOAuthSessionId) || !keepTrying) break;
                    yield return new WaitForSeconds(1.0f);
                }

                if (_pendingOAuthSessionId == sid)
                {
                    // Keep sessionId/pollSecret intact if browser deep link arrives slightly later, just reset modal text cleanly.
                    RefreshSocialConnectUi();
                }
            }
            finally
            {
                _isPollingOAuth = false;
            }
        }

        private void LinkSocialProviderAction(string provider)
        {
            _sound?.PlayTap();
            string cleanProv = provider.ToLowerInvariant();
            if (_save.linkedProviders == null) _save.linkedProviders = new List<string>();

            if (_aws == null)
            {
                ShowLobbyToast("CONNECTING TO SERVER · PLEASE TRY AGAIN");
                return;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            bool realConfigured = _oauthConfig != null && (
                (cleanProv == "google" && _oauthConfig.googleConfigured) ||
                (cleanProv == "snapchat" && _oauthConfig.snapchatConfigured) ||
                (cleanProv == "facebook" && _oauthConfig.facebookConfigured));
            if (!realConfigured)
            {
                string devToken = $"dev:{_save.deviceKey}:{cleanProv}@club.local:{_save.displayName}";
                Action<CarromAuthResponseDto> onDevOk = res => FinalizeVerifiedSocialLink(cleanProv, res?.player, res?.accessToken, res?.refreshToken);
                Action<string> onDevFallback = _ => FinalizeVerifiedSocialLink(cleanProv);
                if (ShouldUseUnauthenticatedOAuthSignIn(_aws.IsOnlineAuthenticated))
                {
                    _aws.SignInWithSocialProvider(cleanProv, devToken, _save?.countryCode, onDevOk, onDevFallback);
                }
                else
                {
                    _aws.LinkSocialProvider(cleanProv, devToken, onDevOk, onDevFallback);
                }
                return;
            }
#endif
            // Allow direct OAuth sign-in EVEN WHEN unauthenticated (e.g. device hit 403 ACCOUNT_REQUIRES_OAUTH on guest auth!).
            if (cleanProv == "apple")
            {
#if UNITY_IOS && !UNITY_EDITOR
                if (_socialConnectStatusText != null)
                {
                    _socialConnectStatusText.text = "SIGNING IN WITH APPLE...";
                    _socialConnectStatusText.color = ColGold;
                }
                CarromIos_StartSignInWithApple(gameObject.name);
#else
                StartBrowserOAuthFlow(cleanProv);
#endif
            }
            else if (cleanProv == "google")
            {
                TryStartNativeAndroidGoogleSignIn();
            }
            else
            {
                StartBrowserOAuthFlow(cleanProv);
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
            var tKicker = CreateText("TourKicker", root, CarromLocalization.T("tour_kicker"), _fontMono, 18, ColGold, TextAlignmentOptions.Center, new Vector2(0.24f, 0.948f), new Vector2(0.74f, 0.978f));
            tKicker.enableAutoSizing = true; tKicker.fontSizeMin = 12f; tKicker.fontSizeMax = 18f;
            BindLoc(tKicker, "tour_kicker");
            var tTitle = CreateText("TourTitle", root, CarromLocalization.T("tour_title"), _fontDisplay, 38, ColInk, TextAlignmentOptions.Center, new Vector2(0.20f, 0.908f), new Vector2(0.76f, 0.952f));
            tTitle.enableAutoSizing = true; tTitle.fontSizeMin = 22f; tTitle.fontSizeMax = 38f;
            BindLoc(tTitle, "tour_title");

            var coinPill = CreateStudioCard("TourCoins", root, new Vector2(0.76f, 0.918f), new Vector2(0.96f, 0.970f), ColCardTop, ColCardBot, ColBorderBrass, 0.42f);
            _tourCoinPillRect = coinPill.GetComponent<RectTransform>();
            CreateArtImage("TCoin", coinPill.transform, "Icons3D/icon_coin_gold", new Vector2(0.08f, 0.14f), new Vector2(0.36f, 0.86f));
            _tourCoinsText = CreateText("TCoinVal", coinPill.transform, "500", _fontMono, 24, ColGold, TextAlignmentOptions.Center, new Vector2(0.36f, 0f), new Vector2(0.96f, 1f));

            // 4-Mode Royal Arcade Segmented Control (Radiant Gold active tab!)
            var seg = CreateStudioCard("TourModeSeg", root, new Vector2(0.04f, 0.835f), new Vector2(0.96f, 0.895f), ColCardBot, ColBgDeep, ColBorderWarm, 0.26f);
            string[] modeKeys = { "mode_classic", "mode_disc_pool", "mode_freestyle", "mode_2v2" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var btn = CreateTactileButton($"TourMode_{i}", seg.transform, CarromLocalization.T(modeKeys[i]), "",
                    new Vector2(0.015f + i * 0.244f, 0.10f), new Vector2(0.252f + i * 0.244f, 0.90f),
                    i == 0 ? ColSaffronTop : new Color(0, 0, 0, 0),
                    i == 0 ? ColSaffronBot : new Color(0, 0, 0, 0),
                    i == 0 ? ColSaffronLip : Color.clear,
                    i == 0 ? ColDarkText : ColInkSub, 22, i == 0 ? 0.08f : 0f, 0f, () => SelectTourMode(idx));
                BindBtnLoc(btn, modeKeys[i]);
                _tourModeSurfaces[i] = btn.GetComponent<StudioCardSurface>();
                _tourModeLabels[i] = btn.transform.Find("Label")?.GetComponent<TMP_Text>();
            }

            // FULL-WIDTH HORIZONTAL SWIPE VIEWPORT (Illustrated City Postcard Banners + Miniature Board Badge!)
            var viewportGo = new GameObject("CitySwipeViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(CarromSwipeCarousel));
            viewportGo.transform.SetParent(root, false);
            var vpRt = viewportGo.GetComponent<RectTransform>();
            vpRt.anchorMin = new Vector2(0f, 0.185f);
            vpRt.anchorMax = new Vector2(1f, 0.818f);
            vpRt.offsetMin = Vector2.zero; vpRt.offsetMax = Vector2.zero;
            var vpImg = viewportGo.GetComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.001f);
            vpImg.raycastTarget = true;

            _citySwipeCarousel = viewportGo.GetComponent<CarromSwipeCarousel>();
            _citySwipeCarousel.Initialize(vpRt);
            _citySwipeCarousel.OnSelectedIndexChanged += idx =>
            {
                _sound?.PlayTap();
                _selectedClubIndex = idx;
                if (_lobbyHeroClubBadge != null) _lobbyHeroClubBadge.text = ResolveHeroClubBadgeLabel(idx, _save.playerLevel, _save.coins);
            };
            _citySwipeCarousel.OnCenteredCardClicked += idx =>
            {
                _selectedClubIndex = idx;
                StartSelectedCityClubMatch();
            };

            for (int i = 0; i < CityClubs.Length; i++)
            {
                int capturedIdx = i;
                CityClubDef c = CityClubs[i];
                var cardGo = CreateStudioCard($"SwipeClubCard_{i}", viewportGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ColCardWarmTop, ColCardBot, ColBorderBrass, 0.09f);
                var cardBtn = cardGo.AddComponent<Button>();
                cardBtn.transition = Selectable.Transition.None;
                cardBtn.targetGraphic = cardGo.GetComponent<Image>();
                cardBtn.onClick.AddListener(() => _citySwipeCarousel.NotifyCardTapped(capturedIdx));

                // Top Illustrated City Landmark Postcard Banner clipped cleanly to smooth rounded corners!
                var bannerFrame = new GameObject("ArenaBannerFrame", typeof(RectTransform), typeof(Image), typeof(Mask));
                bannerFrame.transform.SetParent(cardGo.transform, false);
                var bRt = bannerFrame.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.042f, 0.530f);
                bRt.anchorMax = new Vector2(0.958f, 0.962f);
                bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
                var maskImg = bannerFrame.GetComponent<Image>();
                maskImg.sprite = _roundedSprite;
                maskImg.type = Image.Type.Sliced;
                maskImg.color = Color.white;
                maskImg.raycastTarget = false;
                var maskComp = bannerFrame.GetComponent<Mask>();
                maskComp.showMaskGraphic = false;

                var artGo = new GameObject("ArenaBannerArt", typeof(RectTransform), typeof(Image));
                artGo.transform.SetParent(bannerFrame.transform, false);
                var artRt = artGo.GetComponent<RectTransform>();
                artRt.anchorMin = Vector2.zero; artRt.anchorMax = Vector2.one;
                artRt.offsetMin = Vector2.zero; artRt.offsetMax = Vector2.zero;
                var bImg = artGo.GetComponent<Image>();
                Sprite bannerSp = LoadArt(c.ArenaBannerPath);
                if (bannerSp != null) { bImg.sprite = bannerSp; bImg.color = Color.white; bImg.preserveAspect = false; }
                else { bImg.color = ColCardTop; }
                bImg.raycastTarget = false;

                // Floating Arena Index & Open Badges atop Postcard
                var idxChip = CreateStudioCard("ArenaIdxChip", bannerFrame.transform, new Vector2(0.04f, 0.82f), new Vector2(0.46f, 0.94f), ColCardBot, ColBgDeep, ColBorderWarm, 0.42f);
                idxChip.GetComponent<Image>().raycastTarget = false;
                var idxTxt = CreateText("ClubIdx", idxChip.transform, c.UnlockLevel > 1 ? CarromLocalization.Tf("arena_idx_lv_fmt", i + 1, c.UnlockLevel) : CarromLocalization.Tf("arena_idx_fmt", i + 1, CityClubs.Length), _fontMono, 16, c.UnlockLevel > 1 ? ColGold : ColInk, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                idxTxt.enableAutoSizing = true; idxTxt.fontSizeMin = 11f; idxTxt.fontSizeMax = 16f;
                if (i < _clubIdxTexts.Length) _clubIdxTexts[i] = idxTxt;

                var popChip = CreateStudioCard("PlayerCountChip", bannerFrame.transform, new Vector2(0.68f, 0.82f), new Vector2(0.96f, 0.94f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, 0.42f);
                popChip.GetComponent<Image>().raycastTarget = false;
                _clubPopChipSurfaces[i] = popChip.GetComponent<StudioCardSurface>();
                _clubPopTexts[i] = CreateText("ClubOn", popChip.transform, CarromLocalization.T("common_open"), _fontDisplay, 17, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                _clubPopTexts[i].enableAutoSizing = true; _clubPopTexts[i].fontSizeMin = 11f; _clubPopTexts[i].fontSizeMax = 17f;

                // Overlapping Crisp Miniature Procedural City Board Badge + City Title & Subtitle
                var miniBoardFrame = CreateStudioCard("MiniBoardFrame", cardGo.transform, new Vector2(0.055f, 0.355f), new Vector2(0.325f, 0.580f), ColCardWarmTop, ColBgDeep, ColGold, 0.14f);
                miniBoardFrame.GetComponent<Image>().raycastTarget = false;
                CreateArtImage("ClubBoard3D", miniBoardFrame.transform, $"Boards3D/{c.BoardId}", new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));

                var nmTxt = CreateText("ClubName", cardGo.transform, CarromLocalization.GetClubName(c.Id, c.Name), _fontDisplay, 34, ColInk, TextAlignmentOptions.Left, new Vector2(0.355f, 0.435f), new Vector2(0.955f, 0.540f));
                nmTxt.enableAutoSizing = true; nmTxt.fontSizeMin = 20f; nmTxt.fontSizeMax = 34f;
                if (i < _clubNameTexts.Length) _clubNameTexts[i] = nmTxt;
                var subTxt = CreateText("ClubSub", cardGo.transform, CarromLocalization.GetClubSubtitle(c.Id, c.Subtitle), _fontBody, 17, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.355f, 0.358f), new Vector2(0.955f, 0.438f));
                subTxt.enableAutoSizing = true; subTxt.fontSizeMin = 12f; subTxt.fontSizeMax = 17f;
                if (i < _clubSubTexts.Length) _clubSubTexts[i] = subTxt;

                // Radiant Royal Navy & Gold Entry / Prize Pot Ribbon
                var stakesCard = CreateStudioCard("StakesBar", cardGo.transform, new Vector2(0.055f, 0.188f), new Vector2(0.945f, 0.328f), ColCardBot, ColBgDeep, ColBorderBrass, 0.22f);
                stakesCard.GetComponent<Image>().raycastTarget = false;
                var entryK = CreateText("EntryK", stakesCard.transform, CarromLocalization.T("entry_fee"), _fontMono, 15, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.02f, 0.58f), new Vector2(0.48f, 0.92f));
                entryK.enableAutoSizing = true; entryK.fontSizeMin = 11f; entryK.fontSizeMax = 15f;
                BindLoc(entryK, "entry_fee");
                CreateArtImage("EntryCoin3D", stakesCard.transform, "Icons3D/icon_coin_gold", new Vector2(0.10f, 0.12f), new Vector2(0.21f, 0.54f));
                CreateText("EntryV", stakesCard.transform, c.EntryCoins.ToString("N0"), _fontMono, 30, ColInk, TextAlignmentOptions.Left, new Vector2(0.22f, 0.08f), new Vector2(0.48f, 0.58f));
                var prizeK = CreateText("PrizeK", stakesCard.transform, CarromLocalization.T("winner_prize"), _fontMono, 15, ColGold, TextAlignmentOptions.Center, new Vector2(0.52f, 0.58f), new Vector2(0.98f, 0.92f));
                prizeK.enableAutoSizing = true; prizeK.fontSizeMin = 11f; prizeK.fontSizeMax = 15f;
                BindLoc(prizeK, "winner_prize");
                CreateArtImage("PrizeCoin3D", stakesCard.transform, "Icons3D/icon_coin_gold", new Vector2(0.58f, 0.12f), new Vector2(0.69f, 0.54f));
                CreateText("PrizeV", stakesCard.transform, c.PrizeCoins.ToString("N0"), _fontMono, 30, ColGold, TextAlignmentOptions.Left, new Vector2(0.70f, 0.08f), new Vector2(0.96f, 0.58f));

                var playClubBtn = CreateTactileButton($"PlayClubBtn_{i}", cardGo.transform, CarromLocalization.Tf("play_club_fmt", CarromLocalization.GetClubShortName(c.Id, c.ShortName).ToUpperInvariant()), "",
                    new Vector2(0.055f, 0.036f), new Vector2(0.945f, 0.164f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 34, 0.12f, 0.72f, () =>
                    {
                        if (_citySwipeCarousel != null && _citySwipeCarousel.ShouldIgnoreTap()) return;
                        _selectedClubIndex = capturedIdx;
                        _citySwipeCarousel?.SnapTo(capturedIdx, instant: true);
                        StartSelectedCityClubMatch();
                    });
                _clubPlayBtnSurfaces[i] = playClubBtn.GetComponent<StudioCardSurface>();
                _clubPlayBtnTitles[i] = playClubBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
                if (_clubPlayBtnTitles[i] != null)
                {
                    _clubPlayBtnTitles[i].enableAutoSizing = true;
                    _clubPlayBtnTitles[i].fontSizeMin = 18f;
                    _clubPlayBtnTitles[i].fontSizeMax = 34f;
                }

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
            RefreshTourCards();

            // Radiant Champion Gold Private Cross-Play Bar with 3D Friends Crest
            BindBtnLoc(CreateIconTactileButton("TourPrivateBar", root, CarromLocalization.T("tour_private_bar"), CarromLocalization.T("tour_private_bar_sub"),
                new Vector2(0.04f, 0.026f), new Vector2(0.96f, 0.114f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 23, 0.10f, 0f,
                "Icons3D/icon_friends_club_3d", OpenPrivateRoomModal), "tour_private_bar", "tour_private_bar_sub");

            // Non-blocking floating status pill for Tour (locked levels, connecting, auth prompts — never silent!)
            _tourStatusBanner = CreateStudioCard("TourStatusBanner", root, new Vector2(0.06f, 0.774f), new Vector2(0.94f, 0.826f), ColCardWarmTop, ColBgDeep, ColBorderBrass, 0.36f);
            _tourStatusSurface = _tourStatusBanner.GetComponent<StudioCardSurface>();
            var tourBannerImg = _tourStatusBanner.GetComponent<Image>();
            if (tourBannerImg != null) tourBannerImg.raycastTarget = false;
            _tourStatusText = CreateText("TourStatusText", _tourStatusBanner.transform, "", _fontDisplay, 18, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));
            _tourStatusText.enableAutoSizing = true; _tourStatusText.fontSizeMin = 12f; _tourStatusText.fontSizeMax = 18f;
            _tourStatusBanner.SetActive(false);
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
                    active ? ColSaffronTop : new Color(0, 0, 0, 0),
                    active ? ColSaffronBot : new Color(0, 0, 0, 0),
                    active ? ColSaffronLip : Color.clear,
                    active ? ColSaffronLip : Color.clear, 0.22f, active ? 0.012f : 0f, active ? 0.08f : 0f, active ? 0.22f : 0f, 0f);
                var lbl = _tourModeSurfaces[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.color = active ? ColDarkText : ColInkSub;
            }
        }

        private void RefreshTourCards()
        {
            if (_save == null) return;
            for (int i = 0; i < CityClubs.Length; i++)
            {
                CityClubDef c = CityClubs[i];
                if (i < _clubIdxTexts.Length && _clubIdxTexts[i] != null)
                {
                    _clubIdxTexts[i].text = c.UnlockLevel > 1
                        ? CarromLocalization.Tf("arena_idx_lv_fmt", i + 1, c.UnlockLevel)
                        : CarromLocalization.Tf("arena_idx_fmt", i + 1, CityClubs.Length);
                }
                if (i < _clubNameTexts.Length && _clubNameTexts[i] != null)
                {
                    _clubNameTexts[i].text = CarromLocalization.GetClubName(c.Id, c.Name);
                    ApplyDirectionalAlignment(_clubNameTexts[i], TextAlignmentOptions.Left);
                }
                if (i < _clubSubTexts.Length && _clubSubTexts[i] != null)
                {
                    _clubSubTexts[i].text = CarromLocalization.GetClubSubtitle(c.Id, c.Subtitle);
                    ApplyDirectionalAlignment(_clubSubTexts[i], TextAlignmentOptions.Left);
                }

                ClubGateStatus gate = EvaluateClubEligibility(i, _save.playerLevel, _save.coins, out int reqLvl, out int reqCoins);
                StudioCardSurface chipSurf = i < _clubPopChipSurfaces.Length ? _clubPopChipSurfaces[i] : null;
                TMP_Text popTxt = i < _clubPopTexts.Length ? _clubPopTexts[i] : null;
                StudioCardSurface btnSurf = i < _clubPlayBtnSurfaces.Length ? _clubPlayBtnSurfaces[i] : null;
                TMP_Text btnTitle = i < _clubPlayBtnTitles.Length ? _clubPlayBtnTitles[i] : null;
                int liveCount = i < _clubLiveCountsCache.Length ? _clubLiveCountsCache[i] : 0;

                if (gate == ClubGateStatus.LockedLevel)
                {
                    if (chipSurf != null)
                        chipSurf.Configure(new Color(0.28f, 0.08f, 0.11f, 0.96f), new Color(0.18f, 0.04f, 0.07f, 0.96f), ColCrimson, ColCrimson, 0.42f, 0.009f, 0f, 0.14f, 0f);
                    if (popTxt != null) { popTxt.text = CarromLocalization.Tf("lv_lock_chip_fmt", reqLvl); popTxt.color = ColGold; }
                    if (btnSurf != null)
                    {
                        Color darkLip = new Color(ColCardBot.r * 0.48f, ColCardBot.g * 0.48f, ColCardBot.b * 0.48f, 1f);
                        btnSurf.Configure(ColCardTop, ColCardBot, ColBorderWarm, darkLip, 0.22f, 0.011f, 0.12f, 0.14f, 0f);
                    }
                    if (btnTitle != null) { btnTitle.text = CarromLocalization.Tf("unlocks_lv_fmt", reqLvl); btnTitle.color = ColGold; }
                }
                else if (gate == ClubGateStatus.InsufficientCoins)
                {
                    if (chipSurf != null)
                        chipSurf.Configure(ColCardWarmTop, ColCardBot, ColGold, ColSaffronLip, 0.42f, 0.009f, 0f, 0.14f, 0f);
                    if (popTxt != null) { popTxt.text = CarromLocalization.Tf("need_coins_chip_fmt", reqCoins.ToString("N0")); popTxt.color = ColGold; }
                    if (btnSurf != null)
                    {
                        Color darkLip = new Color(ColCardWarmBot.r * 0.48f, ColCardWarmBot.g * 0.48f, ColCardWarmBot.b * 0.48f, 1f);
                        btnSurf.Configure(ColCardWarmTop, ColCardWarmBot, ColGold, darkLip, 0.22f, 0.011f, 0.12f, 0.16f, 0f);
                    }
                    if (btnTitle != null) { btnTitle.text = CarromLocalization.Tf("need_coins_btn_fmt", reqCoins.ToString("N0")); btnTitle.color = ColGold; }
                }
                else
                {
                    if (chipSurf != null)
                        chipSurf.Configure(ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, ColEmeraldLip, 0.42f, 0.009f, 0f, 0.14f, 0f);
                    if (popTxt != null)
                    {
                        popTxt.text = liveCount > 0 ? CarromLocalization.Tf("common_live", liveCount.ToString("N0")) : CarromLocalization.T("common_open");
                        popTxt.color = liveCount > 0 ? ColEmeraldBright : Color.white;
                    }
                    if (btnSurf != null)
                        btnSurf.Configure(ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, ColEmeraldLip, 0.22f, 0.011f, 0.12f, 0.24f, 0.72f);
                    if (btnTitle != null) { btnTitle.text = CarromLocalization.Tf("play_club_fmt", CarromLocalization.GetClubShortName(c.Id, c.ShortName).ToUpperInvariant()); btnTitle.color = Color.white; }
                }
            }
        }

        // ==================== SCREEN 02b: HIGH-PULSE LIVE VS MATCHMAKING STAGE ====================

        private void BuildVsScreen()
        {
            var root = _vsScreen.transform;
            var backBtn = CreateTactileButton("VsBackBtn", root, "", "", new Vector2(0.04f, 0.912f), new Vector2(0.16f, 0.968f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 22, 0.05f, 0f, () =>
            {
                _sound?.PlayTap();
                if (_vsLockLaunchCo != null) { StopCoroutine(_vsLockLaunchCo); _vsLockLaunchCo = null; }
                _vsMatchLocked = false;
                _vsIsPublicSearch = false;
                _pendingAutoQueueOnConnect = false;
                _pendingQueueConnectStartedAt = -1f;
                _vsQueueAcked = false;
                _ws?.SendJson("{\"type\":\"LEAVE_QUEUE\"}");
                ShowScreen("tour");
            });
            CreateUtilityIconImage("VsBackIco", backBtn.transform, CarromUtilityIconKind.BackArrow, ColInk, new Vector2(0.22f, 0.20f), new Vector2(0.78f, 0.80f));

            _vsHeaderText = CreateText("VsHeader", root, CarromLocalization.T("vs_header_default"), _fontDisplay, 32, ColInk, TextAlignmentOptions.Center, new Vector2(0.18f, 0.912f), new Vector2(0.95f, 0.968f));
            _vsHeaderText.enableAutoSizing = true; _vsHeaderText.fontSizeMin = 18f; _vsHeaderText.fontSizeMax = 32f;

            // Concentric Hollow Pulsing Champagne Radar Rings behind the VS Arena Stage (Zero foggy solid circles!)
            Sprite hollowRing = CarromAvatarLoader.GetHollowRingSprite(256, 0.036f);
            var r1Go = new GameObject("VsRadarRing1", typeof(RectTransform), typeof(Image));
            r1Go.transform.SetParent(root, false);
            _vsRadarRing1 = r1Go.GetComponent<RectTransform>();
            _vsRadarRing1.anchorMin = new Vector2(0.14f, 0.34f); _vsRadarRing1.anchorMax = new Vector2(0.86f, 0.74f);
            _vsRadarRing1.offsetMin = Vector2.zero; _vsRadarRing1.offsetMax = Vector2.zero;
            var r1Img = r1Go.GetComponent<Image>();
            r1Img.sprite = hollowRing; r1Img.preserveAspect = true; r1Img.color = new Color(ColGold.r, ColGold.g, ColGold.b, 0.42f); r1Img.raycastTarget = false;
            _vsRadarImg1 = r1Img;

            var r2Go = new GameObject("VsRadarRing2", typeof(RectTransform), typeof(Image));
            r2Go.transform.SetParent(root, false);
            _vsRadarRing2 = r2Go.GetComponent<RectTransform>();
            _vsRadarRing2.anchorMin = new Vector2(0.14f, 0.34f); _vsRadarRing2.anchorMax = new Vector2(0.86f, 0.74f);
            _vsRadarRing2.offsetMin = Vector2.zero; _vsRadarRing2.offsetMax = Vector2.zero;
            var r2Img = r2Go.GetComponent<Image>();
            r2Img.sprite = hollowRing; r2Img.preserveAspect = true; r2Img.color = new Color(ColEmeraldBright.r, ColEmeraldBright.g, ColEmeraldBright.b, 0.36f); r2Img.raycastTarget = false;
            _vsRadarImg2 = r2Img;

            // Player 1 Royal Showdown Card — Sculpted 3D Champion Portrait!
            var p1Card = CreateStudioCard("P1Card", root, new Vector2(0.055f, 0.692f), new Vector2(0.945f, 0.836f), ColCardWarmTop, ColCardBot, ColEmeraldBright, 0.18f);
            var p1Frame = CreateStudioCard("P1PortraitFrame", p1Card.transform, new Vector2(0.035f, 0.10f), new Vector2(0.245f, 0.90f), ColCardTop, ColBgDeep, ColEmeraldBright, 0.22f);
            var p1AvGo = new GameObject("P1LuxuryCrest", typeof(RectTransform), typeof(Image));
            p1AvGo.transform.SetParent(p1Frame.transform, false);
            var p1AvRt = p1AvGo.GetComponent<RectTransform>();
            p1AvRt.anchorMin = new Vector2(0.06f, 0.06f); p1AvRt.anchorMax = new Vector2(0.94f, 0.94f);
            p1AvRt.offsetMin = Vector2.zero; p1AvRt.offsetMax = Vector2.zero;
            _vsP1AvatarImg = p1AvGo.GetComponent<Image>();
            _vsP1AvatarImg.sprite = LoadArt("Characters/char_01_arjun_striker") ?? CarromAvatarLoader.GetDefaultCircularCrest(1);
            _vsP1AvatarImg.preserveAspect = true;
            _vsP1AvatarImg.raycastTarget = false;
            _vsP1Init = CreateText("P1Monogram", p1AvGo.transform, "", _fontDisplay, 32, ColInk, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            _vsP1Init.gameObject.SetActive(false);

            _vsPlayer1Text = CreateText("P1Label", p1Card.transform, _save.displayName, _fontDisplay, 34, ColInk, TextAlignmentOptions.Left, new Vector2(0.27f, 0.46f), new Vector2(0.94f, 0.90f));
            _vsPlayer1Text.enableAutoSizing = true; _vsPlayer1Text.fontSizeMin = 22f; _vsPlayer1Text.fontSizeMax = 34f;
            _vsP1MetaText = CreateText("P1Meta", p1Card.transform, CarromLocalization.Tf("vs_p1_meta_fmt", _save.playerLevel, _save.eloRating.ToString("N0")), _fontMono, 18, ColEmeraldBright, TextAlignmentOptions.Left, new Vector2(0.27f, 0.12f), new Vector2(0.94f, 0.46f));

            // Center 3D Forged Gold & Cobalt Clash Shield + Golden Prize Pot Pill
            var potCard = CreateStudioCard("VsPotCard", root, new Vector2(0.16f, 0.478f), new Vector2(0.84f, 0.618f), ColCardWarmTop, ColBgDeep, ColBorderBrass, 0.24f);
            CreateArtImage("VsPotCoin3D", potCard.transform, "Icons3D/icon_coin_gold", new Vector2(0.08f, 0.16f), new Vector2(0.30f, 0.84f));
            var potKicker = CreateText("VsPotKicker", potCard.transform, CarromLocalization.T("vs_pot_kicker"), _fontMono, 17, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.34f, 0.56f), new Vector2(0.95f, 0.88f));
            potKicker.enableAutoSizing = true; potKicker.fontSizeMin = 12f; potKicker.fontSizeMax = 17f;
            BindLoc(potKicker, "vs_pot_kicker");
            _vsPotAmountText = CreateText("VsPotAmt", potCard.transform, "200", _fontDisplay, 46, ColGold, TextAlignmentOptions.Left, new Vector2(0.34f, 0.08f), new Vector2(0.95f, 0.60f));

            CreateArtImage("VsClashEmblem3D", root, "Icons3D/icon_vs_clash_emblem", new Vector2(0.39f, 0.612f), new Vector2(0.61f, 0.708f));

            // Challenger Slot-Reel Card — Symmetric Mirror with Sculpted Rival Portrait
            var p2Card = CreateStudioCard("P2Card", root, new Vector2(0.055f, 0.304f), new Vector2(0.945f, 0.448f), ColCardWarmTop, ColCardBot, ColCrimson, 0.18f);
            var p2Frame = CreateStudioCard("P2PortraitFrame", p2Card.transform, new Vector2(0.755f, 0.10f), new Vector2(0.965f, 0.90f), ColCardTop, ColBgDeep, ColCrimson, 0.22f);
            var p2ReelGo = new GameObject("P2AvatarReel", typeof(RectTransform), typeof(Image));
            p2ReelGo.transform.SetParent(p2Frame.transform, false);
            var p2ReelRt = p2ReelGo.GetComponent<RectTransform>();
            p2ReelRt.anchorMin = new Vector2(0.06f, 0.06f); p2ReelRt.anchorMax = new Vector2(0.94f, 0.94f);
            p2ReelRt.offsetMin = Vector2.zero; p2ReelRt.offsetMax = Vector2.zero;
            _vsP2ReelImg = p2ReelGo.GetComponent<Image>();
            _vsP2ReelImg.sprite = LoadArt("Characters/char_02_meera_queen") ?? CarromAvatarLoader.GetDefaultCircularCrest(0);
            _vsP2ReelImg.preserveAspect = true;
            _vsP2ReelImg.raycastTarget = false;
            _vsP2Init = CreateText("P2Monogram", p2ReelGo.transform, "", _fontDisplay, 32, ColInk, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            _vsP2Init.gameObject.SetActive(false);

            _vsPlayer2Text = CreateText("P2Label", p2Card.transform, CarromLocalization.T("vs_scanning"), _fontDisplay, 34, ColInk, TextAlignmentOptions.Right, new Vector2(0.06f, 0.46f), new Vector2(0.73f, 0.90f));
            _vsPlayer2Text.enableAutoSizing = true; _vsPlayer2Text.fontSizeMin = 22f; _vsPlayer2Text.fontSizeMax = 34f;
            _vsP2MetaText = CreateText("P2Meta", p2Card.transform, CarromLocalization.T("vs_rival_meta"), _fontMono, 18, ColCrimsonSoftText, TextAlignmentOptions.Right, new Vector2(0.06f, 0.12f), new Vector2(0.73f, 0.46f));

            _vsSearchTimerText = CreateText("VsSearchTimer", root, CarromLocalization.Tf("vs_searching_fmt", "0.0"), _fontMono, 22, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.215f), new Vector2(0.95f, 0.275f));
            _vsSearchTimerText.enableAutoSizing = true; _vsSearchTimerText.fontSizeMin = 14f; _vsSearchTimerText.fontSizeMax = 22f;
            _vsStatusText = CreateText("VsStatus", root, CarromLocalization.T("vs_fair_rules"), _fontBody, 20, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.05f, 0.155f), new Vector2(0.95f, 0.205f));
            _vsStatusText.enableAutoSizing = true; _vsStatusText.fontSizeMin = 13f; _vsStatusText.fontSizeMax = 20f;
            BindLoc(_vsStatusText, "vs_fair_rules");

            BindBtnLoc(CreateIconTactileButton("VsCancelBtn", root, CarromLocalization.T("vs_cancel"), "", new Vector2(0.20f, 0.055f), new Vector2(0.80f, 0.130f), ColCardBot, ColBgDeep, ColBorderWarm, ColInkSub, 22, 0.06f, 0f,
                CarromUtilityIconKind.CloseX, ColInkSub, () =>
                {
                    _sound?.PlayTap();
                    if (_vsLockLaunchCo != null) { StopCoroutine(_vsLockLaunchCo); _vsLockLaunchCo = null; }
                    _vsMatchLocked = false;
                    _vsIsPublicSearch = false;
                    _pendingAutoQueueOnConnect = false;
                    _pendingQueueConnectStartedAt = -1f;
                    _vsQueueAcked = false;
                    _ws?.SendJson("{\"type\":\"LEAVE_QUEUE\"}");
                    ShowScreen("tour");
                }), "vs_cancel");
        }

        private void BuildPrivateRoomModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _privateRoomModal = CreateStudioCard("PrivateRoomModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.02f, 0.025f, 0.90f), new Color(0.01f, 0.01f, 0.015f, 0.96f), Color.clear, 0f);
            var card = CreateStudioCard("PrivateCard", _privateRoomModal.transform, new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.82f), ColCardTop, ColCardBot, ColBorderBrass, 0.08f);
            _privateModalCardRect = card.GetComponent<RectTransform>();

            // ==================== SUB-VIEW A: CLEAN MAIN PRIVATE SCREEN ====================
            _privMainView = CreateRect("PrivMainView", card.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            var codeBox = CreateStudioCard("PrivCodeBox", _privMainView.transform, new Vector2(0.06f, 0.59f), new Vector2(0.94f, 0.84f), ColCardBot, ColBgDeep, ColBorderBrass, 0.16f);
            var privKicker = CreateText("PrivCodeKicker", codeBox.transform, CarromLocalization.T("priv_code_kicker"), _fontBody, 18, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.92f));
            privKicker.enableAutoSizing = true; privKicker.fontSizeMin = 12f; privKicker.fontSizeMax = 18f;
            BindLoc(privKicker, "priv_code_kicker");
            _vsRoomCodeText = CreateText("CodeValue", codeBox.transform, "CAR-XXXX", _fontMono, 46, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.68f));
            _privConfigSummaryText = CreateText("PrivConfigSummary", codeBox.transform, "2 PLAYERS (1V1 DUEL) · CLASSIC", _fontMono, 14, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.22f));
            _privConfigSummaryText.enableAutoSizing = true; _privConfigSummaryText.fontSizeMin = 10f; _privConfigSummaryText.fontSizeMax = 14f;

            // Tapping HOST TABLE opens Step 2 (_privCreateSetupView) to pick 2 / 3 / 4 Players + Mode -> CREATE!
            var hostBtn = CreateTactileButton("CreateRoomBtn", _privMainView.transform, CarromLocalization.T("priv_host"), "", new Vector2(0.06f, 0.45f), new Vector2(0.49f, 0.56f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 24, 0.09f, 0f, OpenPrivateCreateSetup);
            BindBtnLoc(hostBtn, "priv_host");
            _privCreateRoomBtnGo = hostBtn.gameObject;

            var startBotBtn = CreateTactileButton("StartPrivateBotsBtn", _privMainView.transform, CarromLocalization.Tf("priv_start_bot_fmt", 1, 4), "", new Vector2(0.06f, 0.45f), new Vector2(0.49f, 0.56f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 19, 0.09f, 0f, StartPrivateRoomWithBotsAction);
            _privStartBotsBtnGo = startBotBtn.gameObject;
            _privStartBotsLabel = startBotBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
            _privStartBotsBtnGo.SetActive(false);

            BindBtnLoc(CreateIconTactileButton("CopyCodeBtn", _privMainView.transform, CarromLocalization.T("priv_copy"), "", new Vector2(0.51f, 0.45f), new Vector2(0.73f, 0.56f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 20, 0.09f, 0f,
                CarromUtilityIconKind.Copy, ColDarkText, CopyActivePrivateRoomCode), "priv_copy");

            BindBtnLoc(CreateIconTactileButton("ShareCodeBtn", _privMainView.transform, CarromLocalization.T("priv_invite"), "", new Vector2(0.75f, 0.45f), new Vector2(0.94f, 0.56f), ColBaizeTop, ColBaizeBot, ColCobaltLip, Color.white, 19, 0.09f, 0f,
                CarromUtilityIconKind.Share, Color.white, ShareActivePrivateRoomCode), "priv_invite");

            var joinKicker = CreateText("JoinKicker", _privMainView.transform, CarromLocalization.T("priv_join_kicker"), _fontBody, 18, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.42f));
            joinKicker.enableAutoSizing = true; joinKicker.fontSizeMin = 12f; joinKicker.fontSizeMax = 18f;
            BindLoc(joinKicker, "priv_join_kicker");

            // Unified Join Code Field: Preserves exact y=0.21..0.33 lift floor above Android soft keyboard!
            var joinCard = CreateStudioCard("JoinInputCard", _privMainView.transform, new Vector2(0.06f, 0.21f), new Vector2(0.64f, 0.33f), ColCardBot, ColBgDeep, ColBorderBrass, 0.22f);
            var joinCardImg = joinCard.GetComponent<Image>();
            if (joinCardImg != null) joinCardImg.raycastTarget = false;
            var prefixBadge = CreateStudioCard("CarPrefixBadge", joinCard.transform, new Vector2(0.02f, 0.10f), new Vector2(0.41f, 0.90f), ColCardWarmTop, ColCardTop, ColBorderBrass, 0.22f);
            prefixBadge.GetComponent<Image>().raycastTarget = false;
            CreateText("CarPrefixText", prefixBadge.transform, "CAR-", _fontMono, 30, ColGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            var inputHost = CreateRect("JoinCodeSuffixHost", joinCard.transform, new Vector2(0.43f, 0.04f), new Vector2(0.98f, 0.96f), Vector2.zero, Vector2.zero);
            _joinCodeInput = CreateInputField("JoinCodeInput", inputHost, "7K9P");
            _joinCodeInput.lineType = TMP_InputField.LineType.SingleLine;
            _joinCodeInput.contentType = TMP_InputField.ContentType.Custom;
            _joinCodeInput.inputType = TMP_InputField.InputType.Standard;
            _joinCodeInput.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            _joinCodeInput.characterValidation = TMP_InputField.CharacterValidation.None;
            _joinCodeInput.characterLimit = 0;
            _joinCodeInput.shouldHideMobileInput = true;
            _joinCodeInput.onValidateInput = ValidatePrivateCodeChar;
            _joinCodeInput.onValueChanged.AddListener(val =>
            {
                if (_isSanitizingJoinInput) return;
                if (IsCleanUpperAlnumMax4(val)) return;

                string upper = string.IsNullOrEmpty(val) ? "" : val.ToUpperInvariant();
                if (string.Equals(upper, "CAR-", StringComparison.Ordinal))
                {
                    _isSanitizingJoinInput = true;
                    _joinCodeInput.SetTextWithoutNotify("");
                    _joinCodeInput.caretPosition = 0;
                    _isSanitizingJoinInput = false;
                    SetPrivateModalStatus("CAR- ALREADY PREFILLED · TYPE 4 CHARS", isError: false);
                    return;
                }

                bool pureUpperAlnum = true;
                for (int i = 0; i < upper.Length; i++)
                {
                    char c = upper[i];
                    if (!((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) { pureUpperAlnum = false; break; }
                }
                if (pureUpperAlnum && upper.Length <= 6 && upper.StartsWith("CAR", StringComparison.Ordinal) && string.Equals(upper, val, StringComparison.Ordinal))
                {
                    return;
                }

                string clean = ExtractPrivateCodeSuffix(val);
                if (!string.Equals(clean, val, StringComparison.Ordinal))
                {
                    _isSanitizingJoinInput = true;
                    _joinCodeInput.SetTextWithoutNotify(clean);
                    _joinCodeInput.MoveTextEnd(false);
                    _isSanitizingJoinInput = false;
                }
            });
            _joinCodeInput.onSubmit.AddListener(_ => JoinPrivateRoomAction());

            BindBtnLoc(CreateTactileButton("JoinCodeBtn", _privMainView.transform, CarromLocalization.T("priv_join"), "", new Vector2(0.66f, 0.21f), new Vector2(0.94f, 0.33f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 24, 0.09f, 0f, JoinPrivateRoomAction), "priv_join");

            _privateModalStatusText = CreateText("PrivStatusTxt", _privMainView.transform, CarromLocalization.T("priv_status_hint"), _fontBody, 17, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.05f, 0.11f), new Vector2(0.95f, 0.19f));
            _privateModalStatusText.enableAutoSizing = true;
            _privateModalStatusText.fontSizeMin = 13f;
            _privateModalStatusText.fontSizeMax = 17f;
            BindLoc(_privateModalStatusText, "priv_status_hint");

            CreateText("PrivFoot", _privMainView.transform, "ANDROID · iOS · WEB CROSS-PLAY · EQUAL STRIKER PHYSICS", _fontMono, 14, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.10f));

            // ==================== SUB-VIEW B: HOST SETUP STEP (2 / 3 / 4 PLAYERS + MODE -> CREATE) ====================
            _privCreateSetupView = CreateRect("PrivCreateSetupView", card.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            var pKick = CreateText("PrivPlayersKicker", _privCreateSetupView.transform, CarromLocalization.T("priv_players_kicker"), _fontBody, 18, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.06f, 0.77f), new Vector2(0.94f, 0.84f));
            pKick.enableAutoSizing = true; pKick.fontSizeMin = 13f; pKick.fontSizeMax = 18f;
            BindLoc(pKick, "priv_players_kicker");

            var pSeg = CreateStudioCard("PrivPlayersSeg", _privCreateSetupView.transform, new Vector2(0.06f, 0.60f), new Vector2(0.94f, 0.76f), ColCardBot, ColBgDeep, ColBorderWarm, 0.22f);
            string[] pKeys = { "priv_2p", "priv_3p", "priv_4p" };
            int[] pPresets = { 2, 3, 4 };
            for (int i = 0; i < 3; i++)
            {
                int preset = pPresets[i];
                var btn = CreateTactileButton($"PrivPlayer_{preset}p", pSeg.transform, CarromLocalization.T(pKeys[i]), "",
                    new Vector2(0.015f + i * 0.326f, 0.10f), new Vector2(0.333f + i * 0.326f, 0.90f),
                    i == 0 ? ColSaffronTop : new Color(0f, 0f, 0f, 0f),
                    i == 0 ? ColSaffronBot : new Color(0f, 0f, 0f, 0f),
                    i == 0 ? ColSaffronLip : Color.clear,
                    i == 0 ? ColDarkText : ColInkSub, 20, i == 0 ? 0.08f : 0f, 0f, () => SelectPrivatePlayerPreset(preset));
                BindBtnLoc(btn, pKeys[i]);
                _privPlayerSurfaces[i] = btn.GetComponent<StudioCardSurface>();
                _privPlayerLabels[i] = btn.transform.Find("Label")?.GetComponent<TMP_Text>();
            }

            var mKick = CreateText("PrivModeKicker", _privCreateSetupView.transform, CarromLocalization.T("priv_mode_kicker"), _fontBody, 18, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.06f, 0.50f), new Vector2(0.94f, 0.57f));
            mKick.enableAutoSizing = true; mKick.fontSizeMin = 13f; mKick.fontSizeMax = 18f;
            BindLoc(mKick, "priv_mode_kicker");

            var mSeg = CreateStudioCard("PrivModeSeg", _privCreateSetupView.transform, new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.49f), ColCardBot, ColBgDeep, ColBorderWarm, 0.24f);
            string[] mKeys = { "mode_classic", "mode_disc_pool", "mode_freestyle" };
            CarromMode[] mModes = { CarromMode.ClassicQueen, CarromMode.DiscPool, CarromMode.Freestyle };
            for (int i = 0; i < 3; i++)
            {
                CarromMode mode = mModes[i];
                var btn = CreateTactileButton($"PrivMode_{i}", mSeg.transform, CarromLocalization.T(mKeys[i]), "",
                    new Vector2(0.015f + i * 0.326f, 0.10f), new Vector2(0.333f + i * 0.326f, 0.90f),
                    i == 0 ? ColEmeraldTop : new Color(0f, 0f, 0f, 0f),
                    i == 0 ? ColEmeraldBot : new Color(0f, 0f, 0f, 0f),
                    i == 0 ? ColEmeraldLip : Color.clear,
                    i == 0 ? Color.white : ColInkSub, 19, i == 0 ? 0.08f : 0f, 0f, () => SelectPrivateMode(mode));
                BindBtnLoc(btn, mKeys[i]);
                _privModeSurfaces[i] = btn.GetComponent<StudioCardSurface>();
                _privModeLabels[i] = btn.transform.Find("Label")?.GetComponent<TMP_Text>();
            }

            var ruleBox = CreateStudioCard("PrivSetupRuleBox", _privCreateSetupView.transform, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.33f), ColCardWarmTop, ColBgDeep, ColBorderBrass, 0.22f);
            _privSetupRuleNote = CreateText("PrivSetupRuleNote", ruleBox.transform, "1V1 DUEL · CLASSIC", _fontMono, 15, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
            _privSetupRuleNote.enableAutoSizing = true; _privSetupRuleNote.fontSizeMin = 11f; _privSetupRuleNote.fontSizeMax = 15f;

            BindBtnLoc(CreateTactileButton("PrivBackBtn", _privCreateSetupView.transform, CarromLocalization.T("common_back"), "", new Vector2(0.06f, 0.06f), new Vector2(0.38f, 0.19f), ColCardWarmTop, ColCardBot, ColBorderWarm, ColInkSub, 21, 0.06f, 0f, () => { _pendingPrivateAction = 0; _pendingPrivateStartedAt = -1f; SetPrivateModalView("main"); }), "common_back");
            BindBtnLoc(CreateTactileButton("PrivConfirmCreateBtn", _privCreateSetupView.transform, CarromLocalization.T("priv_create_confirm"), "", new Vector2(0.41f, 0.06f), new Vector2(0.94f, 0.19f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 24, 0.10f, 0.45f, ConfirmCreatePrivateRoom), "priv_create_confirm");

            _privCreateSetupView.SetActive(false);

            // ==================== SUB-VIEW C: MULTIPLAYER WAITING ROOM (2 / 3 / 4 SEAT CARDS) ====================
            _privWaitingRoomView = CreateRect("PrivWaitingRoomView", card.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            var waitHdr = CreateStudioCard("PrivWaitCodeBox", _privWaitingRoomView.transform, new Vector2(0.06f, 0.685f), new Vector2(0.94f, 0.855f), ColCardBot, ColBgDeep, ColBorderBrass, 0.16f);
            _privWaitMetaText = CreateText("PrivWaitMeta", waitHdr.transform, "3P MULTIPLAYER · CLASSIC", _fontMono, 14, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.04f, 0.62f), new Vector2(0.55f, 0.90f));
            _privWaitMetaText.enableAutoSizing = true; _privWaitMetaText.fontSizeMin = 10f; _privWaitMetaText.fontSizeMax = 14f;
            _privWaitCodeText = CreateText("PrivWaitCode", waitHdr.transform, "CAR-XXXX", _fontMono, 38, ColGold, TextAlignmentOptions.Left, new Vector2(0.04f, 0.10f), new Vector2(0.55f, 0.62f));
            _privWaitCodeText.enableAutoSizing = true; _privWaitCodeText.fontSizeMin = 22f; _privWaitCodeText.fontSizeMax = 38f;

            var countBadge = CreateStudioCard("PrivWaitCountBadge", waitHdr.transform, new Vector2(0.57f, 0.59f), new Vector2(0.97f, 0.90f), ColCardWarmTop, ColCardTop, ColBorderBrass, 0.28f);
            _privWaitCountPillText = CreateText("PrivWaitCountTxt", countBadge.transform, "1/3 READY", _fontMono, 15, ColSaffronTop, TextAlignmentOptions.Center, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));
            _privWaitCountPillText.enableAutoSizing = true; _privWaitCountPillText.fontSizeMin = 11f; _privWaitCountPillText.fontSizeMax = 15f;

            BindBtnLoc(CreateIconTactileButton("PrivWaitCopyBtn", waitHdr.transform, CarromLocalization.T("priv_copy"), "", new Vector2(0.57f, 0.10f), new Vector2(0.76f, 0.52f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 16, 0.09f, 0f,
                CarromUtilityIconKind.Copy, ColDarkText, CopyActivePrivateRoomCode), "priv_copy");
            BindBtnLoc(CreateIconTactileButton("PrivWaitInviteBtn", waitHdr.transform, CarromLocalization.T("priv_invite"), "", new Vector2(0.78f, 0.10f), new Vector2(0.97f, 0.52f), ColBaizeTop, ColBaizeBot, ColCobaltLip, Color.white, 15, 0.09f, 0f,
                CarromUtilityIconKind.Share, Color.white, ShareActivePrivateRoomCode), "priv_invite");

            var seatsGrid = CreateRect("PrivWaitSeatsGrid", _privWaitingRoomView.transform, new Vector2(0.06f, 0.215f), new Vector2(0.94f, 0.665f), Vector2.zero, Vector2.zero);

            var teamHdrRow = CreateRect("PrivWaitTeamHeaders", seatsGrid, new Vector2(0.00f, 0.895f), new Vector2(1.00f, 1.00f), Vector2.zero, Vector2.zero);
            _privWaitTeamHeaderRowGo = teamHdrRow.gameObject;
            var teamABadge = CreateStudioCard("PrivTeamABadge", teamHdrRow, new Vector2(0.00f, 0.00f), new Vector2(0.485f, 1.00f), ColEmeraldBot, ColBgDeep, ColEmeraldBright, 0.28f, 0.04f);
            _privWaitTeamAHdrText = CreateText("PrivTeamAHdrTxt", teamABadge.transform, CarromLocalization.T("priv_wait_team_a"), _fontMono, 13, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            _privWaitTeamAHdrText.enableAutoSizing = true; _privWaitTeamAHdrText.fontSizeMin = 9f; _privWaitTeamAHdrText.fontSizeMax = 13f;
            var teamBBadge = CreateStudioCard("PrivTeamBBadge", teamHdrRow, new Vector2(0.515f, 0.00f), new Vector2(1.00f, 1.00f), new Color(0.52f, 0.34f, 0.03f, 0.92f), new Color(0.22f, 0.14f, 0.02f, 0.96f), ColGold, 0.28f, 0.04f);
            _privWaitTeamBHdrText = CreateText("PrivTeamBHdrTxt", teamBBadge.transform, CarromLocalization.T("priv_wait_team_b"), _fontMono, 13, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            _privWaitTeamBHdrText.enableAutoSizing = true; _privWaitTeamBHdrText.fontSizeMin = 9f; _privWaitTeamBHdrText.fontSizeMax = 13f;
            _privWaitTeamHeaderRowGo.SetActive(false);

            for (int i = 0; i < 4; i++)
            {
                var seatCard = CreateStudioCard($"PrivSeatCard_{i}", seatsGrid, Vector2.zero, Vector2.one, ColCardBot, ColBgDeep, ColBorderBrass, 0.18f);
                var seatCardImg = seatCard.GetComponent<Image>();
                if (seatCardImg != null) seatCardImg.raycastTarget = true;
                _privWaitSeatRects[i] = seatCard.GetComponent<RectTransform>();
                _privWaitSeatSurfaces[i] = seatCard.GetComponent<StudioCardSurface>();
                _privWaitSeatCanvasGroups[i] = seatCard.AddComponent<CanvasGroup>();
                var dragger = seatCard.AddComponent<CarromWaitSeatDragHandler>();
                dragger.SeatIndex = i;
                dragger.OnDragBegan = HandlePrivSeatDragBegan;
                dragger.OnDragMoved = HandlePrivSeatDragMoved;
                dragger.OnDragEnded = HandlePrivSeatDragEnded;
                dragger.OnSeatClicked = HandlePrivSeatClicked;
                _privWaitSeatDraggers[i] = dragger;

                var badgeGo = CreateStudioCard($"SeatBadge_{i}", seatCard.transform, new Vector2(0.03f, 0.16f), new Vector2(0.15f, 0.84f), ColCardWarmTop, ColBgDeep, ColBorderBrass, 0.32f);
                var badgeBgImg = badgeGo.GetComponent<Image>(); if (badgeBgImg != null) badgeBgImg.raycastTarget = false;
                _privWaitSeatBadgeRects[i] = badgeGo.GetComponent<RectTransform>();
                _privWaitSeatBadgeSurfaces[i] = badgeGo.GetComponent<StudioCardSurface>();
                _privWaitSeatBadges[i] = CreateText($"SeatBadgeTxt_{i}", badgeGo.transform, "?", _fontDisplay, 24, ColGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                _privWaitSeatBadges[i].enableAutoSizing = true; _privWaitSeatBadges[i].fontSizeMin = 14f; _privWaitSeatBadges[i].fontSizeMax = 24f;
                _privWaitSeatBadges[i].raycastTarget = false;

                _privWaitSeatNames[i] = CreateText($"SeatName_{i}", seatCard.transform, $"SEAT {i + 1} · WAITING", _fontBody, 20, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.18f, 0.46f), new Vector2(0.70f, 0.88f));
                _privWaitSeatNames[i].enableAutoSizing = true; _privWaitSeatNames[i].fontSizeMin = 12f; _privWaitSeatNames[i].fontSizeMax = 20f;
                _privWaitSeatNames[i].raycastTarget = false;
                _privWaitSeatNameRects[i] = _privWaitSeatNames[i].GetComponent<RectTransform>();

                _privWaitSeatRoles[i] = CreateText($"SeatRole_{i}", seatCard.transform, "WAITING FOR PLAYER...", _fontMono, 13, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.18f, 0.12f), new Vector2(0.70f, 0.46f));
                _privWaitSeatRoles[i].enableAutoSizing = true; _privWaitSeatRoles[i].fontSizeMin = 9f; _privWaitSeatRoles[i].fontSizeMax = 13f;
                _privWaitSeatRoles[i].raycastTarget = false;
                _privWaitSeatRoleRects[i] = _privWaitSeatRoles[i].GetComponent<RectTransform>();

                var tagBox = CreateStudioCard($"SeatTag_{i}", seatCard.transform, new Vector2(0.72f, 0.24f), new Vector2(0.97f, 0.76f), ColCardWarmTop, ColCardBot, ColBorderWarm, 0.28f);
                var tagBgImg = tagBox.GetComponent<Image>(); if (tagBgImg != null) tagBgImg.raycastTarget = false;
                _privWaitSeatTagRects[i] = tagBox.GetComponent<RectTransform>();
                _privWaitSeatTags[i] = CreateText($"SeatTagTxt_{i}", tagBox.transform, "OPEN", _fontMono, 13, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));
                _privWaitSeatTags[i].enableAutoSizing = true; _privWaitSeatTags[i].fontSizeMin = 9f; _privWaitSeatTags[i].fontSizeMax = 13f;
                _privWaitSeatTags[i].raycastTarget = false;

                var gripImg = CreateUtilityIconImage($"SeatGrip_{i}", seatCard.transform, CarromUtilityIconKind.DragGrip, ColGold, new Vector2(0.81f, 0.56f), new Vector2(0.95f, 0.86f));
                gripImg.raycastTarget = false;
                _privWaitSeatGripGos[i] = gripImg.gameObject;
                _privWaitSeatGripGos[i].SetActive(false);
            }

            _privWaitStatusText = CreateText("PrivWaitStatusTxt", _privWaitingRoomView.transform, "WAITING FOR FRIENDS...", _fontBody, 16, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.06f, 0.145f), new Vector2(0.94f, 0.208f));
            _privWaitStatusText.enableAutoSizing = true; _privWaitStatusText.fontSizeMin = 11f; _privWaitStatusText.fontSizeMax = 16f;

            var waitLeaveBtn = CreateTactileButton("PrivWaitLeaveBtn", _privWaitingRoomView.transform, "LEAVE TABLE", "", new Vector2(0.18f, 0.04f), new Vector2(0.82f, 0.13f), ColCardWarmTop, ColCardBot, ColBorderWarm, ColInkSub, 20, 0.08f, 0f, LeaveWaitingPrivateRoomAction);
            _privWaitLeaveBtnRect = waitLeaveBtn.GetComponent<RectTransform>();

            var waitStartBotsBtn = CreateTactileButton("PrivWaitStartBotsBtn", _privWaitingRoomView.transform, CarromLocalization.Tf("priv_start_bot_fmt", 1, 4), "", new Vector2(0.41f, 0.04f), new Vector2(0.94f, 0.13f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 19, 0.09f, 0f, StartPrivateRoomWithBotsAction);
            _privWaitStartBotsBtnGo = waitStartBotsBtn.gameObject;
            _privWaitStartBotsLabel = waitStartBotsBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
            _privWaitStartBotsBtnGo.SetActive(false);

            var dragGhost = CreateStudioCard("PrivDragGhost", _privWaitingRoomView.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ColCardWarmTop, ColCardTop, ColGold, 0.22f, 0.08f);
            _privWaitDragGhostRect = dragGhost.GetComponent<RectTransform>();
            _privWaitDragGhostRect.sizeDelta = new Vector2(260f, 108f);
            _privWaitDragGhostRect.localScale = new Vector3(1.04f, 1.04f, 1f);
            _privWaitDragGhostSurface = dragGhost.GetComponent<StudioCardSurface>();
            var ghostCg = dragGhost.AddComponent<CanvasGroup>();
            ghostCg.blocksRaycasts = false;
            ghostCg.interactable = false;
            ghostCg.alpha = 0.94f;
            var ghostBgImg = dragGhost.GetComponent<Image>(); if (ghostBgImg != null) ghostBgImg.raycastTarget = false;
            var gBadge = CreateStudioCard("GhostBadge", dragGhost.transform, new Vector2(0.05f, 0.20f), new Vector2(0.24f, 0.80f), ColSaffronTop, ColSaffronBot, ColGold, 0.34f);
            if (gBadge.GetComponent<Image>() != null) gBadge.GetComponent<Image>().raycastTarget = false;
            _privWaitDragGhostBadge = CreateText("GhostBadgeTxt", gBadge.transform, "H", _fontDisplay, 22, ColDarkText, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            _privWaitDragGhostBadge.raycastTarget = false;
            _privWaitDragGhostName = CreateText("GhostNameTxt", dragGhost.transform, "PLAYER", _fontBody, 18, Color.white, TextAlignmentOptions.Left, new Vector2(0.28f, 0.42f), new Vector2(0.95f, 0.86f));
            _privWaitDragGhostName.enableAutoSizing = true; _privWaitDragGhostName.fontSizeMin = 12f; _privWaitDragGhostName.fontSizeMax = 18f;
            _privWaitDragGhostName.raycastTarget = false;
            _privWaitDragGhostTag = CreateText("GhostTagTxt", dragGhost.transform, "TEAM A", _fontMono, 12, ColGold, TextAlignmentOptions.Left, new Vector2(0.28f, 0.14f), new Vector2(0.95f, 0.42f));
            _privWaitDragGhostTag.raycastTarget = false;
            dragGhost.SetActive(false);

            _privWaitingRoomView.SetActive(false);

            // Top shared modal header siblings kept above both sub-views
            _privModalTitle = CreateText("PrivTitle", card.transform, CarromLocalization.T("priv_title"), _fontDisplay, 33, ColGold, TextAlignmentOptions.Center, new Vector2(0.14f, 0.87f), new Vector2(0.86f, 0.96f));
            _privModalTitle.enableAutoSizing = true; _privModalTitle.fontSizeMin = 18f; _privModalTitle.fontSizeMax = 33f;
            CreateModalCloseButton("PrivCloseBtn", card.transform, ClosePrivateRoomModal);

            _privateRoomModal.SetActive(false);
        }

        private void BuildSettingsModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _settingsModal = CreateStudioCard("SettingsModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.02f, 0.025f, 0.90f), new Color(0.01f, 0.01f, 0.015f, 0.96f), Color.clear, 0f);
            var card = CreateStudioCard("SettingsCard", _settingsModal.transform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f), ColCardTop, ColCardBot, ColBorderBrass, 0.08f);

            CreateUtilityIconImage("SetTitleGear", card.transform, CarromUtilityIconKind.Gear, ColGold, new Vector2(0.06f, 0.908f), new Vector2(0.145f, 0.970f));
            var setTitle = CreateText("SetTitle", card.transform, CarromLocalization.T("settings_title"), _fontDisplay, 33, ColGold, TextAlignmentOptions.Left, new Vector2(0.165f, 0.904f), new Vector2(0.82f, 0.974f));
            setTitle.enableAutoSizing = true; setTitle.fontSizeMin = 20f; setTitle.fontSizeMax = 33f;
            setTitle.raycastTarget = true;
            var titleTapBtn = setTitle.gameObject.AddComponent<Button>();
            titleTapBtn.transition = Selectable.Transition.None;
            titleTapBtn.onClick.AddListener(HandleSettingsHiddenDiagnosticTap);
            BindLoc(setTitle, "settings_title");
            CreateModalCloseButton("SetCloseBtn", card.transform, () => SetModalVisible(_settingsModal, false));

            // 1. Sound Effects (SFX) Toggle Row
            BuildSettingsToggleRow(card.transform, "RowSfx", "settings_sfx", "settings_sfx_sub", 0.790f, 0.884f, CarromUtilityIconKind.SoundOn, out _setSfxIcon, out _setSfxState, () =>
            {
                _save.soundMuted = !_save.soundMuted;
                _sound?.SetAudioSettings(_save.soundMuted, _save.musicMuted, _save.vibrationMuted);
                CarromSaveStore.Save(_save);
                if (!_save.soundMuted) _sound?.PlayTap();
                RefreshSettingsModalUi();
            });

            // 2. Club Music (BGM) Toggle Row
            BuildSettingsToggleRow(card.transform, "RowMusic", "settings_music", "settings_music_sub", 0.684f, 0.778f, CarromUtilityIconKind.MusicOn, out _setMusicIcon, out _setMusicState, () =>
            {
                _save.musicMuted = !_save.musicMuted;
                _sound?.SetAudioSettings(_save.soundMuted, _save.musicMuted, _save.vibrationMuted);
                CarromSaveStore.Save(_save);
                _sound?.PlayTap();
                RefreshSettingsModalUi();
            });

            // 3. Vibration / Haptics Toggle Row
            BuildSettingsToggleRow(card.transform, "RowVib", "settings_vibration", "settings_vibration_sub", 0.578f, 0.672f, CarromUtilityIconKind.VibrateOn, out _setVibIcon, out _setVibState, () =>
            {
                _save.vibrationMuted = !_save.vibrationMuted;
                _sound?.SetAudioSettings(_save.soundMuted, _save.musicMuted, _save.vibrationMuted);
                CarromSaveStore.Save(_save);
                _sound?.PlayTap();
                if (!_save.vibrationMuted) _sound?.TriggerHaptic(1);
                RefreshSettingsModalUi();
            });

            // 4. Striker Aim Sensitivity Selector (LOW / NORMAL / HIGH)
            BuildSettingsToggleRow(card.transform, "RowAimSens", "settings_aim_sens", "settings_aim_sens_sub", 0.472f, 0.566f, CarromUtilityIconKind.TargetCrosshair, out _setAimSensIcon, out _setAimSensState, () =>
            {
                CarromAimSensitivity cur = CarromTabletop3D.ParseAimSensitivity(_save.aimSensitivity);
                CarromAimSensitivity next = cur == CarromAimSensitivity.Normal
                    ? CarromAimSensitivity.Low
                    : (cur == CarromAimSensitivity.Low ? CarromAimSensitivity.High : CarromAimSensitivity.Normal);
                _save.aimSensitivity = CarromTabletop3D.AimSensitivityToWire(next);
                _tabletop3D?.SetAimSensitivity(next);
                CarromSaveStore.Save(_save);
                _sound?.PlayTap();
                RefreshSettingsModalUi();
            });

            // 5. Language Selector Row (Opens 2x4 Language Picker Modal)
            BuildSettingsToggleRow(card.transform, "RowLanguage", "settings_language", "settings_language_sub", 0.366f, 0.460f, CarromUtilityIconKind.OnlineGlobe, out _setLanguageIcon, out _setLanguageState, OpenLanguagePickerModal, pillMinX: 0.62f);

            // Account, UMP Ad Privacy & In-App Account Deletion Controls
            var accBtn = CreateTactileButton("SetAccountBtn", card.transform, CarromLocalization.T("settings_account_signin"), "", new Vector2(0.06f, 0.274f), new Vector2(0.94f, 0.350f), ColBaizeTop, ColBaizeBot, ColCobaltLip, Color.white, 20, 0.08f, 0f, () =>
            {
                SetModalVisible(_settingsModal, false);
                OpenSocialConnectModal();
            });
            _setAccountBtnLabel = accBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (_setAccountBtnLabel != null)
            {
                _setAccountBtnLabel.enableAutoSizing = true;
                _setAccountBtnLabel.fontSizeMin = 13f;
                _setAccountBtnLabel.fontSizeMax = 20f;
            }

            var privBtn = CreateTactileButton("SetPrivacyBtn", card.transform, CarromLocalization.T("settings_privacy"), "", new Vector2(0.06f, 0.198f), new Vector2(0.485f, 0.260f), ColCardBot, ColBgDeep, ColBorderWarm, ColInkSub, 16, 0.04f, 0f, () => Application.OpenURL("https://carrom.emperorsmartsolutions.com/privacy"));
            BindBtnLoc(privBtn, "settings_privacy");
            var adPrivBtn = CreateTactileButton("SetAdPrivacyBtn", card.transform, CarromLocalization.T("settings_ad_privacy"), "", new Vector2(0.515f, 0.198f), new Vector2(0.94f, 0.260f), ColCardBot, ColBgDeep, ColBorderWarm, ColGold, 16, 0.04f, 0f, () =>
            {
                _sound?.PlayTap();
                _adMob?.OpenPrivacyOptionsForm(() => ShowLobbyToast(CarromLocalization.T("settings_ad_privacy_updated")));
            });
            BindBtnLoc(adPrivBtn, "settings_ad_privacy");

            var delBtn = CreateTactileButton("SetDeleteBtn", card.transform, CarromLocalization.T("settings_delete"), "", new Vector2(0.06f, 0.124f), new Vector2(0.94f, 0.184f), ColCrimsonTint, ColBgDeep, ColCrimson, ColCrimsonSoftText, 16, 0.04f, 0f, () =>
            {
                SetModalVisible(_settingsModal, false);
                OpenDeleteAccountModal();
            });
            BindBtnLoc(delBtn, "settings_delete");

            // Contextual In-Match Leave Button (shown only when opened during active match!)
            var leaveBtn = CreateIconTactileButton("SetLeaveMatchBtn", card.transform, CarromLocalization.T("settings_leave_match"), "", new Vector2(0.06f, 0.026f), new Vector2(0.94f, 0.106f), ColCrimson, new Color(0.52f, 0.06f, 0.16f, 1f), ColBorderBrass, Color.white, 20, 0.07f, 0f,
                CarromUtilityIconKind.ExitDoor, Color.white, () =>
                {
                    SetModalVisible(_settingsModal, false);
                    OpenLeaveConfirmModal();
                });
            BindBtnLoc(leaveBtn, "settings_leave_match");
            _setLeaveMatchBtnGo = leaveBtn.gameObject;
            _setLeaveMatchBtnGo.SetActive(false);

            var verFooter = CreateText("SetVersionFooter", card.transform, $"Version {Application.version}", _fontMono, 14, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.18f, 0.034f), new Vector2(0.82f, 0.092f));
            verFooter.raycastTarget = true;
            var verBtn = verFooter.gameObject.AddComponent<Button>();
            verBtn.transition = Selectable.Transition.None;
            verBtn.onClick.AddListener(HandleSettingsHiddenDiagnosticTap);
            _setVersionFooterGo = verFooter.gameObject;

            _settingsModal.SetActive(false);
        }

        private void HandleSettingsHiddenDiagnosticTap()
        {
            float now = Time.unscaledTime;
            if ((now - _settingsSmokeLastTapAt) > 2.5f)
            {
                _settingsSmokeTapCount = 0;
            }
            _settingsSmokeLastTapAt = now;
            _settingsSmokeTapCount++;
            if (_settingsSmokeTapCount >= 5)
            {
                _settingsSmokeTapCount = 0;
                _sound?.PlayTap();
                SetModalVisible(_settingsModal, false);
                OpenAdSmokeDiagnosticsModal();
            }
        }

        private void BuildAdSmokeDiagnosticsModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _adSmokeModal = CreateStudioCard("AdSmokeModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.02f, 0.025f, 0.92f), new Color(0.01f, 0.01f, 0.015f, 0.97f), Color.clear, 0f);
            var card = CreateStudioCard("AdSmokeCard", _adSmokeModal.transform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), ColCardTop, ColCardBot, ColBorderBrass, 0.08f);

            var title = CreateText("AdSmokeTitle", card.transform, "AD SMOKE DIAGNOSTICS", _fontDisplay, 26, ColGold, TextAlignmentOptions.Left, new Vector2(0.06f, 0.90f), new Vector2(0.82f, 0.965f));
            title.enableAutoSizing = true; title.fontSizeMin = 16f; title.fontSizeMax = 26f;
            CreateModalCloseButton("AdSmokeCloseBtn", card.transform, () => SetModalVisible(_adSmokeModal, false));

            var box = CreateStudioCard("AdSmokeBox", card.transform, new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.88f), ColBgDeep, ColCardBot, ColBorderWarm, 0.06f);
            _adSmokeBodyText = CreateText("AdSmokeBody", box.transform, "Loading ad diagnostics...", _fontMono, 13, ColInk, TextAlignmentOptions.TopLeft, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.97f));
            _adSmokeBodyText.enableWordWrapping = true;
            _adSmokeBodyText.enableAutoSizing = true;
            _adSmokeBodyText.fontSizeMin = 9f;
            _adSmokeBodyText.fontSizeMax = 13f;
            _adSmokeBodyText.overflowMode = TextOverflowModes.Truncate;

            _adSmokeActionStatusText = CreateText("AdSmokeActionStatus", card.transform, "Ready for section smoke test.", _fontBody, 15, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.23f), new Vector2(0.95f, 0.285f));
            _adSmokeActionStatusText.enableAutoSizing = true;
            _adSmokeActionStatusText.fontSizeMin = 11f;
            _adSmokeActionStatusText.fontSizeMax = 15f;

            CreateTactileButton("SmokeWarmBtn", card.transform, "WARM ALL", "", new Vector2(0.05f, 0.13f), new Vector2(0.34f, 0.215f), ColBaizeTop, ColBaizeBot, ColCobaltLip, Color.white, 14, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                _adMob?.WarmUpAllEligibleAds();
                if (_adSmokeActionStatusText != null) _adSmokeActionStatusText.text = "Warmup triggered for all 5 formats...";
                StartCoroutine(RefreshAdSmokeAfterDelayRoutine(0.9f));
            });

            CreateTactileButton("SmokeRewardedBtn", card.transform, "REWARDED", "", new Vector2(0.355f, 0.13f), new Vector2(0.645f, 0.215f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 14, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                if (_adMob == null) return;
                if (_adSmokeActionStatusText != null) _adSmokeActionStatusText.text = "Waiting up to 6s for Rewarded...";
                _adMob.ShowRewardedPlacement("rewarded_smoke_test", _save?.userId ?? "smoke_tester", earned =>
                {
                    if (_adSmokeActionStatusText != null)
                        _adSmokeActionStatusText.text = earned ? "Rewarded complete (EARNED)" : $"Rewarded incomplete ({_adMob.LastRewardedSkipReason})";
                    RefreshAdSmokeDiagnosticsUi();
                }, "smoke_test");
            });

            CreateTactileButton("SmokeInterBtn", card.transform, "INTERSTITIAL", "", new Vector2(0.66f, 0.13f), new Vector2(0.95f, 0.215f), ColCardTop, ColCardBot, ColBorderBrass, ColGold, 13, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                if (_adMob == null) return;
                if (!_adMob.EvaluateInterstitialReadiness("interstitial_lobby_play_computer"))
                {
                    if (_adSmokeActionStatusText != null)
                        _adSmokeActionStatusText.text = $"Interstitial blocked: {_adMob.LastInterstitialSkipReason}";
                    _adMob.WarmUpInterstitialIfEligible();
                    RefreshAdSmokeDiagnosticsUi();
                    return;
                }
                if (_adSmokeActionStatusText != null) _adSmokeActionStatusText.text = "Launching Interstitial...";
                _adMob.ShowInterstitialThen("interstitial_lobby_play_computer", () =>
                {
                    if (_adSmokeActionStatusText != null) _adSmokeActionStatusText.text = "Interstitial dismissed.";
                    RefreshAdSmokeDiagnosticsUi();
                });
            });

            CreateTactileButton("SmokeNativeBtn", card.transform, "NATIVE AD", "", new Vector2(0.05f, 0.03f), new Vector2(0.34f, 0.115f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 14, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                if (_adMob == null) return;
                if (!_adMob.IsNativeAdReady())
                {
                    _adMob.WarmUpNativeAdIfEligible();
                    if (_adSmokeActionStatusText != null) _adSmokeActionStatusText.text = "Native Ad not ready yet (warming up)...";
                    StartCoroutine(RefreshAdSmokeAfterDelayRoutine(0.9f));
                    return;
                }
                if (_adSmokeActionStatusText != null) _adSmokeActionStatusText.text = "Launching Native Advanced (3-2-1 -> X)...";
                _adMob.ShowNativeAdOverlayThen("native_smoke_test", () =>
                {
                    if (_adSmokeActionStatusText != null)
                        _adSmokeActionStatusText.text = $"Native Ad closed ({_adMob.LastNativeOverlayCloseReason}).";
                    RefreshAdSmokeDiagnosticsUi();
                }, countdownSec: 3);
            });

            CreateTactileButton("SmokeAppOpenBtn", card.transform, "APP OPEN", "", new Vector2(0.355f, 0.03f), new Vector2(0.645f, 0.115f), ColCardWarmTop, ColCardWarmBot, ColCobaltLip, ColInk, 14, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                if (_adMob == null) return;
                _adMob.TryShowSmokeAppOpenDiagnostic(out string appOpenStatus);
                if (_adSmokeActionStatusText != null)
                    _adSmokeActionStatusText.text = $"App Open: {appOpenStatus}";
                StartCoroutine(RefreshAdSmokeAfterDelayRoutine(0.9f));
            });

            CreateTactileButton("SmokeCopyBtn", card.transform, "COPY REPORT", "", new Vector2(0.66f, 0.03f), new Vector2(0.95f, 0.115f), ColCardBot, ColBgDeep, ColBorderWarm, ColInk, 13, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                RefreshAdSmokeDiagnosticsUi();
                string report = _adMob != null ? _adMob.GetDiagnosticSnapshot() : "AdMobManager not available";
                GUIUtility.systemCopyBuffer = report;
                if (_adSmokeActionStatusText != null) _adSmokeActionStatusText.text = "Diagnostics & IDFA copied to clipboard.";
            });

            _adSmokeModal.SetActive(false);
        }

        private IEnumerator RefreshAdSmokeAfterDelayRoutine(float delaySec)
        {
            yield return new WaitForSecondsRealtime(delaySec);
            RefreshAdSmokeDiagnosticsUi();
        }

        private void OpenAdSmokeDiagnosticsModal()
        {
            _settingsSmokeTapCount = 0;
            if (_adSmokeActionStatusText != null) _adSmokeActionStatusText.text = "Ready for section smoke test.";
            RefreshAdSmokeDiagnosticsUi();
            SetModalVisible(_adSmokeModal, true);
        }

        private void RefreshAdSmokeDiagnosticsUi()
        {
            if (_adSmokeBodyText == null) return;
            _adSmokeBodyText.text = _adMob != null
                ? _adMob.GetDiagnosticSnapshot("interstitial_lobby_play_computer")
                : "AdMobManager not initialized.";
        }

        private void BuildSettingsToggleRow(Transform parent, string name, string titleKey, string subKey, float yMin, float yMax, CarromUtilityIconKind iconKind, out Image iconOut, out TMP_Text stateOut, Action onClick, float pillMinX = 0.74f)
        {
            var row = CreateStudioCard(name, parent, new Vector2(0.06f, yMin), new Vector2(0.94f, yMax), ColCardBot, ColBgDeep, ColBorderWarm, 0.18f);
            var btn = row.AddComponent<Button>();
            btn.targetGraphic = row.GetComponent<Image>();
            row.AddComponent<TactileBevelButton>();
            btn.onClick.AddListener(() => onClick());

            float textMaxX = pillMinX - 0.02f;
            iconOut = CreateUtilityIconImage("Ico", row.transform, iconKind, ColGold, new Vector2(0.04f, 0.20f), new Vector2(0.16f, 0.80f));
            var lbl = CreateText("Lbl", row.transform, CarromLocalization.T(titleKey), _fontDisplay, 23, ColInk, TextAlignmentOptions.Left, new Vector2(0.19f, 0.48f), new Vector2(textMaxX, 0.90f));
            lbl.enableAutoSizing = true;
            lbl.fontSizeMin = 15f;
            lbl.fontSizeMax = 23f;
            BindLoc(lbl, titleKey);

            var sub = CreateText("Sub", row.transform, CarromLocalization.T(subKey), _fontBody, 15, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.19f, 0.10f), new Vector2(textMaxX, 0.48f));
            sub.enableAutoSizing = true;
            sub.fontSizeMin = 11f;
            sub.fontSizeMax = 15f;
            BindLoc(sub, subKey);

            var pill = CreateStudioCard("StatePill", row.transform, new Vector2(pillMinX, 0.20f), new Vector2(0.95f, 0.80f), ColCardTop, ColCardBot, ColBorderBrass, 0.42f);
            stateOut = CreateText("StateTxt", pill.transform, CarromLocalization.T("settings_on"), _fontDisplay, 20, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            stateOut.enableAutoSizing = true;
            stateOut.fontSizeMin = 12f;
            stateOut.fontSizeMax = 20f;
        }

        private void OpenSettingsModal(bool inMatch)
        {
            _sound?.PlayTap();
            _settingsSmokeTapCount = 0;
            if (_setLeaveMatchBtnGo != null) _setLeaveMatchBtnGo.SetActive(inMatch);
            if (_setVersionFooterGo != null) _setVersionFooterGo.SetActive(!inMatch);
            RefreshSettingsModalUi();
            SetModalVisible(_settingsModal, true);
        }

        private void RefreshSettingsModalUi()
        {
            string onWord = CarromLocalization.T("settings_on");
            string offWord = CarromLocalization.T("settings_off");

            if (_setSfxIcon != null)
            {
                _setSfxIcon.sprite = CarromUtilityIcons.Get(_save.soundMuted ? CarromUtilityIconKind.SoundOff : CarromUtilityIconKind.SoundOn);
                _setSfxIcon.color = _save.soundMuted ? ColCrimsonSoftText : ColEmeraldBright;
            }
            if (_setSfxState != null) { _setSfxState.text = _save.soundMuted ? offWord : onWord; _setSfxState.color = _save.soundMuted ? ColCrimsonSoftText : ColEmeraldBright; }

            if (_setMusicIcon != null)
            {
                _setMusicIcon.sprite = CarromUtilityIcons.Get(_save.musicMuted ? CarromUtilityIconKind.MusicOff : CarromUtilityIconKind.MusicOn);
                _setMusicIcon.color = _save.musicMuted ? ColCrimsonSoftText : ColEmeraldBright;
            }
            if (_setMusicState != null) { _setMusicState.text = _save.musicMuted ? offWord : onWord; _setMusicState.color = _save.musicMuted ? ColCrimsonSoftText : ColEmeraldBright; }

            if (_setVibIcon != null)
            {
                _setVibIcon.sprite = CarromUtilityIcons.Get(_save.vibrationMuted ? CarromUtilityIconKind.VibrateOff : CarromUtilityIconKind.VibrateOn);
                _setVibIcon.color = _save.vibrationMuted ? ColCrimsonSoftText : ColEmeraldBright;
            }
            if (_setVibState != null) { _setVibState.text = _save.vibrationMuted ? offWord : onWord; _setVibState.color = _save.vibrationMuted ? ColCrimsonSoftText : ColEmeraldBright; }

            CarromAimSensitivity sens = CarromTabletop3D.ParseAimSensitivity(_save.aimSensitivity);
            if (_setAimSensIcon != null)
            {
                _setAimSensIcon.color = sens == CarromAimSensitivity.Low ? ColEmeraldBright : (sens == CarromAimSensitivity.High ? ColSaffronTop : ColGold);
            }
            if (_setAimSensState != null)
            {
                _setAimSensState.enableAutoSizing = true;
                _setAimSensState.fontSizeMin = 13f;
                _setAimSensState.fontSizeMax = 20f;
                _setAimSensState.text = sens == CarromAimSensitivity.Low
                    ? CarromLocalization.T("settings_aim_low")
                    : (sens == CarromAimSensitivity.High ? CarromLocalization.T("settings_aim_high") : CarromLocalization.T("settings_aim_normal"));
                _setAimSensState.color = sens == CarromAimSensitivity.Low ? ColEmeraldBright : (sens == CarromAimSensitivity.High ? ColSaffronTop : ColGold);
            }

            CarromLanguageOption langOpt = CarromLocalization.GetLanguageInfo();
            if (_setLanguageIcon != null) _setLanguageIcon.color = ColGold;
            if (_setLanguageState != null)
            {
                _setLanguageState.text = $"{langOpt.Tag} · {langOpt.NativeName}";
                _setLanguageState.color = ColGold;
            }

            if (_setAccountBtnLabel != null)
            {
                bool isLinked = (_save.linkedProviders != null && _save.linkedProviders.Count > 0)
                    || (!string.IsNullOrEmpty(_save.provider) && _save.provider != "guest");
                _setAccountBtnLabel.text = isLinked
                    ? CarromLocalization.Tf("settings_account_manage_fmt", _save.displayName)
                    : CarromLocalization.T("settings_account_signin");
            }
        }

        private void BuildLanguagePickerModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _languageModal = CreateStudioCard("LanguageModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.02f, 0.025f, 0.90f), new Color(0.01f, 0.01f, 0.015f, 0.96f), Color.clear, 0f);
            var card = CreateStudioCard("LanguageCard", _languageModal.transform, new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.86f), ColCardTop, ColCardBot, ColBorderBrass, 0.08f);

            CreateUtilityIconImage("LangGlobe", card.transform, CarromUtilityIconKind.OnlineGlobe, ColGold, new Vector2(0.055f, 0.892f), new Vector2(0.135f, 0.956f));
            var titleTmp = CreateText("LangTitle", card.transform, CarromLocalization.T("lang_picker_title"), _fontDisplay, 32, ColGold, TextAlignmentOptions.Left, new Vector2(0.155f, 0.906f), new Vector2(0.84f, 0.962f));
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 20f;
            titleTmp.fontSizeMax = 32f;
            BindLoc(titleTmp, "lang_picker_title");

            var subTmp = CreateText("LangSub", card.transform, CarromLocalization.T("lang_picker_sub"), _fontBody, 16, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.155f, 0.858f), new Vector2(0.84f, 0.904f));
            subTmp.enableAutoSizing = true;
            subTmp.fontSizeMin = 12f;
            subTmp.fontSizeMax = 16f;
            BindLoc(subTmp, "lang_picker_sub");

            CreateModalCloseButton("LangCloseBtn", card.transform, () => SetModalVisible(_languageModal, false));

            IReadOnlyList<CarromLanguageOption> langs = CarromLocalization.SupportedLanguages;
            for (int i = 0; i < langs.Count && i < 8; i++)
            {
                CarromLanguageOption opt = langs[i];
                int col = i % 2;
                int row = i / 2;
                float xMin = col == 0 ? 0.055f : 0.515f;
                float xMax = col == 0 ? 0.485f : 0.945f;
                float yMax = 0.822f - row * 0.172f;
                float yMin = yMax - 0.146f;

                var tile = CreateStudioCard($"LangItem_{opt.Code}", card.transform, new Vector2(xMin, yMin), new Vector2(xMax, yMax), ColCardBot, ColBgDeep, ColBorderWarm, 0.16f);
                _languageCardSurfaces[i] = tile.GetComponent<StudioCardSurface>();
                var btn = tile.AddComponent<Button>();
                btn.targetGraphic = tile.GetComponent<Image>();
                tile.AddComponent<TactileBevelButton>();
                string capturedCode = opt.Code;
                string capturedNative = opt.NativeName;
                btn.onClick.AddListener(() =>
                {
                    _sound?.PlayTap();
                    ApplyLanguageToEntireUi(capturedCode);
                    SetModalVisible(_languageModal, false);
                    ShowLobbyToast(CarromLocalization.Tf("toast_lang_changed_fmt", capturedNative));
                });

                var tagChip = CreateStudioCard("TagChip", tile.transform, new Vector2(0.05f, 0.22f), new Vector2(0.30f, 0.78f), ColCardTop, ColBgDeep, ColBorderWarm, 0.28f);
                CreateText("Tag", tagChip.transform, opt.Tag, _fontMono, 19, ColGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

                var natTmp = CreateText("Native", tile.transform, opt.NativeName, _fontDisplay, 22, ColInk, TextAlignmentOptions.Left, new Vector2(0.34f, 0.46f), new Vector2(0.94f, 0.88f));
                natTmp.enableAutoSizing = true;
                natTmp.fontSizeMin = 14f;
                natTmp.fontSizeMax = 22f;

                var engTmp = CreateText("English", tile.transform, opt.EnglishName, _fontBody, 14, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.34f, 0.12f), new Vector2(0.74f, 0.46f));
                engTmp.enableAutoSizing = true;
                engTmp.fontSizeMin = 11f;
                engTmp.fontSizeMax = 14f;

                var chk = CreateText("ActiveChk", tile.transform, "", _fontDisplay, 14, ColEmeraldBright, TextAlignmentOptions.Right, new Vector2(0.74f, 0.12f), new Vector2(0.94f, 0.46f));
                chk.enableAutoSizing = true;
                chk.fontSizeMin = 11f;
                chk.fontSizeMax = 14f;
                _languageCardCheckLabels[i] = chk;
            }

            var closeBtn = CreateTactileButton("LangDoneBtn", card.transform, CarromLocalization.T("common_close"), "", new Vector2(0.24f, 0.036f), new Vector2(0.76f, 0.114f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 19, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                SetModalVisible(_languageModal, false);
            });
            BindBtnLoc(closeBtn, "common_close");

            _languageModal.SetActive(false);
        }

        private void OpenLanguagePickerModal()
        {
            _sound?.PlayTap();
            RefreshLanguagePickerUi();
            SetModalVisible(_languageModal, true);
        }

        private void RefreshLanguagePickerUi()
        {
            IReadOnlyList<CarromLanguageOption> langs = CarromLocalization.SupportedLanguages;
            string activeWord = CarromLocalization.T("settings_on");
            for (int i = 0; i < langs.Count && i < 8; i++)
            {
                bool active = string.Equals(langs[i].Code, CarromLocalization.CurrentCode, StringComparison.OrdinalIgnoreCase);
                if (_languageCardSurfaces[i] != null)
                {
                    _languageCardSurfaces[i].Configure(
                        active ? ColBaizeTop : ColCardBot,
                        active ? ColCardTop : ColBgDeep,
                        active ? ColBorderBrass : ColBorderWarm,
                        Color.clear, 0.16f, active ? 0.015f : 0.008f, 0f, active ? 0.18f : 0.04f, 0f);
                }
                if (_languageCardCheckLabels[i] != null)
                {
                    _languageCardCheckLabels[i].text = active ? activeWord : "";
                }
            }
        }

        private void ApplyLanguageToEntireUi(string code)
        {
            CarromLocalization.SetLanguage(code);
            if (CarromLocalization.CurrentCode == "hi") CarromScriptShaper.EnsureDevanagariLoaded();
            _save.languageCode = CarromLocalization.CurrentCode;
            CarromSaveStore.Save(_save);
            if (_lobbyStatusToast != null) _lobbyStatusToast.text = "";

            for (int i = 0; i < _locBindings.Count; i++)
            {
                LocBindingEntry entry = _locBindings[i];
                if (entry.Text == null) continue;
                entry.Text.text = CarromLocalization.T(entry.Key);
                ApplyDirectionalAlignment(entry.Text, entry.LtrAlign);
            }

            RefreshOfflineBotTierUi();

            if (_luckyWheelView != null)
            {
                _luckyWheelView.ApplyLocalization(
                    CarromLocalization.T("spin_center_word"),
                    CarromLocalization.T("spin_jackpot_word"),
                    CarromLocalization.T("spin_chest_word"),
                    CarromLocalization.T("coins_word"),
                    CarromLocalization.T("spin_one_key"),
                    CarromLocalization.T("spin_keys_fmt"),
                    CarromScriptShaper.Shared);
            }

            if (_socialHud != null)
            {
                _socialHud.ApplyLocalization(CarromLocalization.BuildSocialHudLocalization(), CarromScriptShaper.Shared);
            }

            RefreshAllHudLabels();
            RefreshSettingsModalUi();
            RefreshLanguagePickerUi();
            RefreshSocialConnectUi();
            RefreshDailyStreakUi();
            RebuildDailyMissionsList();
            RefreshTourCards();
            RebuildTricksList();
            RebuildKitBagGrid();
            RefreshRanksList();
            UpdateGameplayHud();
        }

        private static string BotDifficultyLocKey(CarromBotTier tier)
        {
            if (tier == CarromBotTier.Casual) return "offline_bot_easy";
            if (tier == CarromBotTier.Grandmaster) return "offline_bot_pro";
            return "offline_bot_medium";
        }

        // ==================== PHASE 5: DELETE ACCOUNT, 7-DAY STREAK, DAILY MISSIONS & FIRST-BREAK COACH ====================

        private void BuildDeleteAccountModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _deleteAccountModal = CreateStudioCard("DeleteAccountModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.01f, 0.015f, 0.92f), new Color(0.01f, 0.005f, 0.01f, 0.97f), Color.clear, 0f);
            var card = CreateStudioCard("DeleteAccountCard", _deleteAccountModal.transform, new Vector2(0.07f, 0.27f), new Vector2(0.93f, 0.73f), ColCardTop, ColCardBot, ColCrimson, 0.10f);

            CreateUtilityIconImage("DelIcon", card.transform, CarromUtilityIconKind.ExitDoor, ColCrimsonSoftText, new Vector2(0.42f, 0.77f), new Vector2(0.58f, 0.93f));
            CreateModalCloseButton("DelCloseX", card.transform, () => SetModalVisible(_deleteAccountModal, false));
            var delTitle = CreateText("DelTitle", card.transform, CarromLocalization.T("del_title"), _fontDisplay, 34, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.63f), new Vector2(0.94f, 0.76f));
            delTitle.enableAutoSizing = true; delTitle.fontSizeMin = 20f; delTitle.fontSizeMax = 34f;
            BindLoc(delTitle, "del_title");

            var body = CreateText("DelBody", card.transform,
                CarromLocalization.T("del_body"),
                _fontBody, 20, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.07f, 0.36f), new Vector2(0.93f, 0.62f));
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true; body.fontSizeMin = 13f; body.fontSizeMax = 20f;
            BindLoc(body, "del_body");

            _deleteAccountStatusText = CreateText("DelStatus", card.transform, CarromLocalization.T("del_status_default"), _fontMono, 14, ColCrimsonSoftText, TextAlignmentOptions.Center, new Vector2(0.06f, 0.26f), new Vector2(0.94f, 0.35f));
            _deleteAccountStatusText.enableAutoSizing = true; _deleteAccountStatusText.fontSizeMin = 11f; _deleteAccountStatusText.fontSizeMax = 14f;

            BindBtnLoc(CreateTactileButton("DelCancelBtn", card.transform, CarromLocalization.T("del_keep"), "", new Vector2(0.06f, 0.07f), new Vector2(0.48f, 0.23f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 21, 0.09f, 0f, () =>
            {
                _sound?.PlayTap();
                SetModalVisible(_deleteAccountModal, false);
            }), "del_keep");
            BindBtnLoc(CreateTactileButton("DelConfirmBtn", card.transform, CarromLocalization.T("del_confirm"), "", new Vector2(0.52f, 0.07f), new Vector2(0.94f, 0.23f), ColCrimson, new Color(0.44f, 0.05f, 0.12f, 1f), new Color(0.28f, 0.03f, 0.08f, 1f), Color.white, 20, 0.09f, 0f, ConfirmEraseAccountAction), "del_confirm");
            _deleteAccountModal.SetActive(false);
        }

        private void OpenDeleteAccountModal()
        {
            _sound?.PlayTap();
            if (_deleteAccountStatusText != null) _deleteAccountStatusText.text = CarromLocalization.T("del_status_default");
            SetModalVisible(_deleteAccountModal, true);
        }

        private void ConfirmEraseAccountAction()
        {
            _sound?.PlayTap();
            if (_deleteAccountStatusText != null) _deleteAccountStatusText.text = CarromLocalization.T("del_status_erasing");

            Action finalizeLocalReset = () =>
            {
                _ws?.Disconnect();
                _aws?.ClearSessionTokens();
                string preservedLang = _save != null ? _save.languageCode : "";
                _save = CarromSaveStore.CreateFresh();
                _save.languageCode = preservedLang;
                _cloudAccountRequiresSignIn = false;
                _dailyHooks = new EssDailyHooksController(_save.dailyHooks, DateTime.UtcNow);
                _serverMissions = null;
                _serverBucket = null;
                _serverFreeSpinsLeft = -1;
                _serverAdSpinsLeft = -1;
                _autoPoppedStreakThisSession = true;
                CarromSaveStore.Save(_save);
                SetModalVisible(_deleteAccountModal, false);
                RefreshAllHudLabels();
                ShowScreen("lobby");
                ShowLobbyToast(CarromLocalization.T("del_done_toast"));
                AuthenticateSilently();
            };

            if (_aws != null && _aws.IsOnlineAuthenticated)
            {
                _aws.EraseAccount(ok =>
                {
                    if (ok)
                    {
                        finalizeLocalReset();
                    }
                    else if (_deleteAccountStatusText != null)
                    {
                        _deleteAccountStatusText.text = CarromLocalization.T("del_status_err");
                    }
                });
            }
            else
            {
                finalizeLocalReset();
            }
        }

        private bool CanClaimDailyStreakToday()
        {
            if (_save == null) return false;
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            return !string.Equals(_save.lastDailyClaimUtc, today, StringComparison.Ordinal);
        }

        private void MaybeAutoOpenDailyStreakCalendar()
        {
            // Disabled by product requirement: never auto-pop the 7-Day Club Streak reward modal on game launch.
            // Players can open it manually anytime via the top Lobby Streak pill (which still displays the ready dot).
            _autoPoppedStreakThisSession = true;
        }

        private void BuildDailyStreakModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _dailyStreakModal = CreateStudioCard("DailyStreakModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.015f, 0.012f, 0.90f), new Color(0.01f, 0.01f, 0.012f, 0.96f), Color.clear, 0f);
            var card = CreateStudioCard("StreakCard", _dailyStreakModal.transform, new Vector2(0.045f, 0.105f), new Vector2(0.955f, 0.895f), ColCardTop, ColCardBot, ColBorderBrass, 0.08f);

            CreateArtImage("StreakTitleIcon", card.transform, "Icons3D/icon_flame_streak", new Vector2(0.05f, 0.875f), new Vector2(0.165f, 0.965f));
            var strTitle = CreateText("StreakTitle", card.transform, CarromLocalization.T("streak_title"), _fontDisplay, 34, ColGold, TextAlignmentOptions.Left, new Vector2(0.18f, 0.902f), new Vector2(0.82f, 0.965f));
            strTitle.enableAutoSizing = true; strTitle.fontSizeMin = 20f; strTitle.fontSizeMax = 34f;
            BindLoc(strTitle, "streak_title");
            CreateModalCloseButton("CloseStreakXBtn", card.transform, () => SetModalVisible(_dailyStreakModal, false));
            _streakHeaderSubText = CreateText("StreakSub", card.transform, CarromLocalization.Tf("streak_sub_ready_fmt", 1, 140), _fontBody, 18, ColEmeraldBright, TextAlignmentOptions.Left, new Vector2(0.18f, 0.860f), new Vector2(0.84f, 0.904f));
            _streakHeaderSubText.enableAutoSizing = true; _streakHeaderSubText.fontSizeMin = 12f; _streakHeaderSubText.fontSizeMax = 18f;

            // Streak Freeze Shield Banner
            var freezeBar = CreateStudioCard("StreakFreezeBar", card.transform, new Vector2(0.055f, 0.790f), new Vector2(0.945f, 0.846f), ColCardWarmTop, ColBgDeep, ColBorderBrass, 0.30f);
            CreateArtImage("FreezeCrest", freezeBar.transform, "Icons3D/icon_club_crest", new Vector2(0.03f, 0.12f), new Vector2(0.12f, 0.88f));
            _streakFreezeCountText = CreateText("FreezeTxt", freezeBar.transform, CarromLocalization.Tf("streak_shields_fmt", 1), _fontMono, 15, ColGold, TextAlignmentOptions.Left, new Vector2(0.13f, 0f), new Vector2(0.96f, 1f));
            _streakFreezeCountText.enableAutoSizing = true; _streakFreezeCountText.fontSizeMin = 11f; _streakFreezeCountText.fontSizeMax = 15f;

            // Days 1..6 in 3x2 Luxury Grid
            for (int d = 1; d <= 6; d++)
            {
                int idx = d - 1;
                int col = idx % 3;
                int row = idx / 3;
                float x0 = 0.055f + col * 0.302f;
                float x1 = x0 + 0.286f;
                float y1 = row == 0 ? 0.772f : 0.602f;
                float y0 = y1 - 0.156f;

                var cell = CreateStudioCard($"StreakDay_{d}", card.transform, new Vector2(x0, y0), new Vector2(x1, y1), ColCardBot, ColBgDeep, ColBorderWarm, 0.16f);
                _streakDayCards[idx] = cell.GetComponent<StudioCardSurface>();
                var dNumTmp = CreateText("DayNum", cell.transform, CarromLocalization.Tf("streak_day_fmt", d), _fontMono, 16, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.95f));
                dNumTmp.enableAutoSizing = true; dNumTmp.fontSizeMin = 11f; dNumTmp.fontSizeMax = 16f;
                _streakDayNumTexts[idx] = dNumTmp;
                CreateArtImage("DayCoin3D", cell.transform, "Icons3D/icon_coin_gold", new Vector2(0.24f, 0.36f), new Vector2(0.76f, 0.76f));
                CreateText("DayAmt", cell.transform, $"+{100 + d * 40}", _fontDisplay, 22, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.39f));
                _streakDayStatusTexts[idx] = CreateText("DayState", cell.transform, CarromLocalization.T("common_ready"), _fontMono, 13, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.05f, 0.02f), new Vector2(0.95f, 0.20f));
                _streakDayStatusTexts[idx].enableAutoSizing = true; _streakDayStatusTexts[idx].fontSizeMin = 10f; _streakDayStatusTexts[idx].fontSizeMax = 13f;
            }

            // Day 7 Grand Vault Wide Banner
            var day7 = CreateStudioCard("StreakDay_7", card.transform, new Vector2(0.055f, 0.296f), new Vector2(0.945f, 0.428f), ColCardWarmTop, ColCardWarmBot, ColGold, 0.16f);
            _streakDayCards[6] = day7.GetComponent<StudioCardSurface>();
            CreateArtImage("Day7Chest3D", day7.transform, "Icons3D/icon_chest_emperor", new Vector2(0.04f, 0.10f), new Vector2(0.23f, 0.90f));
            var d7Title = CreateText("Day7Title", day7.transform, CarromLocalization.T("streak_day7_title"), _fontDisplay, 24, ColGold, TextAlignmentOptions.Left, new Vector2(0.25f, 0.52f), new Vector2(0.75f, 0.90f));
            d7Title.enableAutoSizing = true; d7Title.fontSizeMin = 15f; d7Title.fontSizeMax = 24f;
            BindLoc(d7Title, "streak_day7_title");
            var d7Amt = CreateText("Day7Amt", day7.transform, CarromLocalization.T("streak_day7_amt"), _fontMono, 16, ColInk, TextAlignmentOptions.Left, new Vector2(0.25f, 0.14f), new Vector2(0.75f, 0.52f));
            d7Amt.enableAutoSizing = true; d7Amt.fontSizeMin = 11f; d7Amt.fontSizeMax = 16f;
            BindLoc(d7Amt, "streak_day7_amt");
            _streakDayStatusTexts[6] = CreateText("Day7State", day7.transform, CarromLocalization.Tf("streak_day_fmt", 7), _fontDisplay, 18, ColGold, TextAlignmentOptions.Center, new Vector2(0.76f, 0.18f), new Vector2(0.96f, 0.82f));
            _streakDayStatusTexts[6].enableAutoSizing = true; _streakDayStatusTexts[6].fontSizeMin = 11f; _streakDayStatusTexts[6].fontSizeMax = 18f;

            _streakClaimFreeBtn = CreateTactileButton("StreakClaimFreeBtn", card.transform, CarromLocalization.T("streak_claim_free"), "", new Vector2(0.055f, 0.164f), new Vector2(0.945f, 0.268f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 28, 0.10f, 0.65f, () => ClaimDailyStreakAction(false));
            BindBtnLoc(_streakClaimFreeBtn, "streak_claim_free");
            _streakClaim2xBtn = CreateIconTactileButton("StreakClaim2xBtn", card.transform, CarromLocalization.T("streak_claim_2x"), CarromLocalization.T("streak_claim_2x_sub"), new Vector2(0.055f, 0.042f), new Vector2(0.945f, 0.146f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 22, 0.09f, 0f,
                CarromUtilityIconKind.RewardVideo, ColDarkText, () => ClaimDailyStreakAction(true));
            BindBtnLoc(_streakClaim2xBtn, "streak_claim_2x", "streak_claim_2x_sub");
            _dailyStreakModal.SetActive(false);
        }

        private void OpenDailyStreakModal()
        {
            _sound?.PlayTap();
            RefreshDailyStreakUi();
            SetModalVisible(_dailyStreakModal, true);
        }

        private void RefreshDailyStreakUi()
        {
            if (_save == null) return;
            bool claimable = CanClaimDailyStreakToday();
            int currentDay = Mathf.Clamp(_save.dailyStreakDay, 0, 7);
            int targetDay = claimable ? ((currentDay % 7) + 1) : Mathf.Max(1, currentDay);
            int baseReward = 100 + targetDay * 40;

            if (_streakHeaderSubText != null)
            {
                _streakHeaderSubText.text = claimable
                    ? CarromLocalization.Tf("streak_sub_ready_fmt", targetDay, baseReward)
                    : CarromLocalization.Tf("streak_sub_claimed_fmt", targetDay);
                _streakHeaderSubText.color = claimable ? ColEmeraldBright : ColGold;
                ApplyDirectionalAlignment(_streakHeaderSubText, TextAlignmentOptions.Left);
            }
            if (_streakFreezeCountText != null)
            {
                _streakFreezeCountText.text = CarromLocalization.Tf("streak_shields_fmt", _save.freezes);
                ApplyDirectionalAlignment(_streakFreezeCountText, TextAlignmentOptions.Left);
            }

            for (int d = 1; d <= 7; d++)
            {
                int idx = d - 1;
                bool isPast = claimable ? (d < targetDay) : (d <= currentDay);
                bool isActive = claimable && d == targetDay;
                if (idx < _streakDayNumTexts.Length && _streakDayNumTexts[idx] != null)
                {
                    _streakDayNumTexts[idx].text = CarromLocalization.Tf("streak_day_fmt", d);
                }
                if (_streakDayCards[idx] != null)
                {
                    Color top = isActive ? ColCardWarmTop : isPast ? ColBaizeTop : ColCardBot;
                    Color bot = isActive ? ColCardWarmBot : isPast ? ColBaizeBot : ColBgDeep;
                    Color border = isActive ? ColEmeraldBright : isPast ? ColBorderBrass : ColBorderWarm;
                    _streakDayCards[idx].Configure(top, bot, border, Color.clear, 0.16f, isActive ? 0.018f : 0.008f, 0f, 0.10f, 0f);
                }
                if (_streakDayStatusTexts[idx] != null)
                {
                    _streakDayStatusTexts[idx].text = isPast
                        ? CarromLocalization.T("streak_state_claimed")
                        : isActive ? CarromLocalization.T("common_claim") : CarromLocalization.Tf("streak_day_fmt", d);
                    _streakDayStatusTexts[idx].color = isPast ? ColGold : isActive ? ColEmeraldBright : ColInkMuted;
                }
            }

            if (_streakClaimFreeBtn != null) _streakClaimFreeBtn.interactable = claimable;
            if (_streakClaim2xBtn != null) _streakClaim2xBtn.interactable = claimable;
        }

        private void ClaimDailyStreakAction(bool doubled)
        {
            if (!CanClaimDailyStreakToday())
            {
                _sound?.PlayTap();
                if (_streakHeaderSubText != null) _streakHeaderSubText.text = CarromLocalization.Tf("streak_sub_claimed_fmt", Mathf.Max(1, _save.dailyStreakDay));
                return;
            }
            if (doubled && _adMob != null)
            {
                if (_streakHeaderSubText != null) _streakHeaderSubText.text = CarromLocalization.T("spin_loading_ad");
                _adMob.ShowRewardedPlacement("rewarded_daily_2x", _save?.userId, earned =>
                {
                    if (!earned)
                    {
                        if (_streakHeaderSubText != null) _streakHeaderSubText.text = CarromLocalization.T("spin_ad_incomplete");
                        return;
                    }
                    ExecuteDailyStreakClaim(doubled: true);
                }, "daily_2x");
                return;
            }
            ExecuteDailyStreakClaim(doubled);
        }

        private void ExecuteDailyStreakClaim(bool doubled)
        {
            int prevCoins = _save.coins;
            if (_aws != null && _aws.IsOnlineAuthenticated)
            {
                _aws.ClaimDailyReward(doubled, res =>
                {
                    _sound?.PlayVictory();
                    if (res?.player != null) ApplyServerPlayerDto(res.player);
                    RefreshDailyStreakUi();
                    string shieldNote = res.freezeShieldUsed ? " (SHIELD SAVED STREAK!)" : res.freezesAwarded > 0 ? " + 1 SHIELD!" : "";
                    ShowLobbyToast($"DAY {res.streakDay} STREAK: +{res.coinsAwarded} COINS{shieldNote}");
                    _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevCoins, _save.coins, 16);
                    if (!doubled) TryShowActionNativeAd("interstitial_daily_streak_claim");
                }, err =>
                {
                    _sound?.PlayFoul();
                    RefreshDailyStreakUi();
                });
                return;
            }

            // Offline fallback
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            int nextDay = (_save.dailyStreakDay % 7) + 1;
            int coins = (100 + nextDay * 40) * (doubled ? 2 : 1);
            _save.coins += coins;
            if (nextDay == 7) _save.freezes += 1;
            _save.dailyStreakDay = nextDay;
            _save.lastDailyClaimUtc = today;
            CarromSaveStore.Save(_save);
            _sound?.PlayVictory();
            RefreshAllHudLabels();
            RefreshDailyStreakUi();
            ShowLobbyToast($"DAY {nextDay} STREAK: +{coins} COINS!");
            _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevCoins, _save.coins, 16);
            if (!doubled) TryShowActionNativeAd("interstitial_daily_streak_claim");
        }

        private CarromDailyMissionDto[] GetActiveDailyMissions()
        {
            if (_serverMissions != null && _serverMissions.Length > 0) return _serverMissions;
            return new[]
            {
                new CarromDailyMissionDto { id = "m_pocket_10", title = "Pocket 10 Coins", target = 10, progress = 0, rewardCoins = 150, claimed = false },
                new CarromDailyMissionDto { id = "m_cover_queen", title = "Cover the Red Queen", target = 1, progress = 0, rewardCoins = 250, claimed = false },
                new CarromDailyMissionDto { id = "m_win_2", title = "Win 2 Club Matches", target = 2, progress = 0, rewardCoins = 300, claimed = false }
            };
        }

        private void BuildDailyMissionsModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _dailyMissionsModal = CreateStudioCard("DailyMissionsModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.015f, 0.012f, 0.90f), new Color(0.01f, 0.01f, 0.012f, 0.96f), Color.clear, 0f);
            var card = CreateStudioCard("MissionsCard", _dailyMissionsModal.transform, new Vector2(0.045f, 0.16f), new Vector2(0.955f, 0.85f), ColCardTop, ColCardBot, ColBorderBrass, 0.08f);

            CreateArtImage("MissionsStar3D", card.transform, "Icons3D/icon_star_gold_3d", new Vector2(0.05f, 0.855f), new Vector2(0.17f, 0.960f));
            var mTitle = CreateText("MissionsTitle", card.transform, CarromLocalization.T("quests_title"), _fontDisplay, 34, ColGold, TextAlignmentOptions.Left, new Vector2(0.19f, 0.892f), new Vector2(0.82f, 0.962f));
            mTitle.enableAutoSizing = true; mTitle.fontSizeMin = 20f; mTitle.fontSizeMax = 34f;
            BindLoc(mTitle, "quests_title");
            CreateModalCloseButton("CloseMissionsXBtn", card.transform, () => SetModalVisible(_dailyMissionsModal, false));
            _missionsHeaderSubText = CreateText("MissionsSub", card.transform, CarromLocalization.T("quests_sub"), _fontBody, 17, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.19f, 0.838f), new Vector2(0.86f, 0.892f));
            _missionsHeaderSubText.enableAutoSizing = true; _missionsHeaderSubText.fontSizeMin = 12f; _missionsHeaderSubText.fontSizeMax = 17f;
            BindLoc(_missionsHeaderSubText, "quests_sub");

            _missionsListRoot = CreateVerticalScroll("MissionsScroll", card.transform, new Vector2(0.05f, 0.155f), new Vector2(0.95f, 0.820f));
            BindBtnLoc(CreateTactileButton("CloseMissionsBtn", card.transform, CarromLocalization.T("quests_close"), "", new Vector2(0.24f, 0.042f), new Vector2(0.76f, 0.132f), ColCardWarmTop, ColCardBot, ColBorderWarm, ColInk, 22, 0.06f, 0f, () => SetModalVisible(_dailyMissionsModal, false)), "quests_close");
            _dailyMissionsModal.SetActive(false);
        }

        private void OpenDailyMissionsModal()
        {
            _sound?.PlayTap();
            RebuildDailyMissionsList();
            SetModalVisible(_dailyMissionsModal, true);
            if (_aws != null && _aws.IsOnlineAuthenticated)
            {
                _aws.FetchCurrentPlayer(player =>
                {
                    if (player != null) ApplyServerPlayerDto(player);
                });
            }
        }

        private void RebuildDailyMissionsList()
        {
            if (_missionsListRoot == null) return;
            for (int i = _missionsListRoot.childCount - 1; i >= 0; i--) Destroy(_missionsListRoot.GetChild(i).gameObject);

            CarromDailyMissionDto[] missions = GetActiveDailyMissions();
            for (int i = 0; i < missions.Length; i++)
            {
                CarromDailyMissionDto m = missions[i];
                bool ready = !m.claimed && m.progress >= m.target;
                float ratio = Mathf.Clamp01((float)m.progress / Mathf.Max(1, m.target));

                var row = new GameObject($"Mission_{m.id}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                row.transform.SetParent(_missionsListRoot, false);
                var surf = row.AddComponent<StudioCardSurface>();
                surf.Configure(ready ? ColCardWarmTop : ColCardBot, ColBgDeep, ready ? ColEmeraldBright : ColBorderWarm, Color.clear, 0.16f, ready ? 0.016f : 0.008f, 0f, 0.10f, 0f);
                row.GetComponent<LayoutElement>().preferredHeight = 166f;

                string icoPath = m.id.Contains("queen") ? "Icons3D/icon_crown_queen" : m.id.Contains("win") ? "Icons3D/icon_trophy_arena" : "Icons3D/icon_coin_gold";
                CreateArtImage("MissionIco3D", row.transform, icoPath, new Vector2(0.03f, 0.18f), new Vector2(0.17f, 0.82f));

                string mLocTitle = CarromLocalization.TryGetRaw(CarromLocalization.CurrentCode, "mission_" + m.id, out string rawM)
                    ? rawM
                    : m.title.ToUpperInvariant();
                var titleTxt = CreateText("MTitle", row.transform, mLocTitle, _fontDisplay, 22, ColInk, TextAlignmentOptions.Left, new Vector2(0.19f, 0.60f), new Vector2(0.68f, 0.92f));
                titleTxt.enableAutoSizing = true; titleTxt.fontSizeMin = 15f; titleTxt.fontSizeMax = 22f;
                ApplyDirectionalAlignment(titleTxt, TextAlignmentOptions.Left);
                var rwTxt = CreateText("MReward", row.transform, CarromLocalization.Tf("quests_reward_fmt", m.rewardCoins.ToString("N0"), Mathf.Min(m.progress, m.target), m.target), _fontMono, 16, ColGold, TextAlignmentOptions.Left, new Vector2(0.19f, 0.36f), new Vector2(0.68f, 0.62f));
                ApplyDirectionalAlignment(rwTxt, TextAlignmentOptions.Left);

                // Strictly inset pill progress track (zero corner bleed!)
                var track = CreateStudioCard("MTrack", row.transform, new Vector2(0.19f, 0.12f), new Vector2(0.67f, 0.32f), ColBgDeep, ColBgDeep, ColBorderBrass, 0.48f);
                if (ratio > 0.001f)
                {
                    var inset = CreateRect("MFillInset", track.transform, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
                    CreateStudioCard("MFill", inset, Vector2.zero, new Vector2(Mathf.Max(0.08f, ratio), 1f), m.claimed ? ColGold : ColEmeraldBright, m.claimed ? ColSaffronBot : ColEmeraldTop, Color.clear, 0.48f);
                }

                string mid = m.id;
                string mTitle = mLocTitle;
                if (m.claimed)
                {
                    CreateTactileButton($"MClaimed_{mid}", row.transform, CarromLocalization.T("common_done"), "", new Vector2(0.70f, 0.22f), new Vector2(0.96f, 0.78f), ColBaizeTop, ColBaizeBot, ColBorderWarm, ColGold, 20, 0f, 0f, null);
                }
                else if (ready)
                {
                    CreateTactileButton($"MClaim_{mid}", row.transform, CarromLocalization.T("common_claim"), "", new Vector2(0.70f, 0.22f), new Vector2(0.96f, 0.78f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 22, 0.09f, 0.5f, () => ClaimDailyMissionAction(mid, mTitle));
                }
                else
                {
                    CreateTactileButton($"MGo_{mid}", row.transform, CarromLocalization.T("common_play"), "", new Vector2(0.70f, 0.22f), new Vector2(0.96f, 0.78f), ColCardWarmTop, ColCardBot, ColBorderBrass, ColGold, 21, 0.07f, 0f, () =>
                    {
                        _sound?.PlayTap();
                        SetModalVisible(_dailyMissionsModal, false);
                        ShowScreen("tour");
                    });
                }
            }
        }

        private void ClaimDailyMissionAction(string missionId, string missionTitle)
        {
            _sound?.PlayTap();
            int prevCoins = _save.coins;
            if (_aws != null && _aws.IsOnlineAuthenticated)
            {
                _aws.ClaimDailyMission(missionId, res =>
                {
                    _sound?.PlayChestSparkle();
                    if (res?.player != null) ApplyServerPlayerDto(res.player);
                    RebuildDailyMissionsList();
                    ShowLobbyToast(CarromLocalization.Tf("quests_toast_done_fmt", res.coinsAwarded));
                    _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevCoins, _save.coins, 14);
                }, err =>
                {
                    _sound?.PlayFoul();
                    ShowLobbyToast(CarromLocalization.T("quests_toast_not_ready"));
                });
            }
            else if (_serverMissions != null)
            {
                for (int i = 0; i < _serverMissions.Length; i++)
                {
                    if (_serverMissions[i].id == missionId && !_serverMissions[i].claimed && _serverMissions[i].progress >= _serverMissions[i].target)
                    {
                        _serverMissions[i].claimed = true;
                        _save.coins += _serverMissions[i].rewardCoins;
                        CarromSaveStore.Save(_save);
                        _sound?.PlayChestSparkle();
                        RefreshAllHudLabels();
                        RebuildDailyMissionsList();
                        ShowLobbyToast(CarromLocalization.Tf("quests_toast_done_fmt", _serverMissions[i].rewardCoins));
                        break;
                    }
                }
            }
        }

        private void BuildFirstBreakCoach(Transform playRoot)
        {
            // Non-blocking top-floating luxury coaching card (leaves the 3D board & bottom slider 100% playable!)
            _firstBreakCoachCard = CreateStudioCard("FirstBreakCoachCard", playRoot, new Vector2(0.055f, 0.772f), new Vector2(0.945f, 0.892f), ColCardWarmTop, ColCardBot, ColGold, 0.16f);
            _firstBreakStepBadgeText = CreateText("CoachStep", _firstBreakCoachCard.transform, CarromLocalization.T("coach_step1_badge"), _fontMono, 15, ColGold, TextAlignmentOptions.Left, new Vector2(0.04f, 0.72f), new Vector2(0.68f, 0.94f));
            _firstBreakStepBadgeText.enableAutoSizing = true; _firstBreakStepBadgeText.fontSizeMin = 11f; _firstBreakStepBadgeText.fontSizeMax = 15f;
            _firstBreakTitleText = CreateText("CoachTitle", _firstBreakCoachCard.transform, CarromLocalization.T("coach_step1_title"), _fontDisplay, 23, ColInk, TextAlignmentOptions.Left, new Vector2(0.04f, 0.42f), new Vector2(0.68f, 0.74f));
            _firstBreakTitleText.enableAutoSizing = true; _firstBreakTitleText.fontSizeMin = 16f; _firstBreakTitleText.fontSizeMax = 23f;
            _firstBreakBodyText = CreateText("CoachBody", _firstBreakCoachCard.transform, CarromLocalization.T("coach_step1_body"), _fontBody, 16, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.04f, 0.08f), new Vector2(0.68f, 0.44f));
            _firstBreakBodyText.textWrappingMode = TextWrappingModes.Normal;
            _firstBreakBodyText.enableAutoSizing = true; _firstBreakBodyText.fontSizeMin = 11f; _firstBreakBodyText.fontSizeMax = 16f;

            var nextBtn = CreateTactileButton("CoachNextBtn", _firstBreakCoachCard.transform, CarromLocalization.T("common_next"), "", new Vector2(0.71f, 0.48f), new Vector2(0.96f, 0.88f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 19, 0.08f, 0f, () =>
            {
                _sound?.PlayTap();
                if (_firstBreakStep < 2) ShowFirstBreakCoachStep(_firstBreakStep + 1);
                else CompleteFirstBreakCoach();
            });
            _firstBreakNextLabel = nextBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (_firstBreakNextLabel != null)
            {
                _firstBreakNextLabel.enableAutoSizing = true; _firstBreakNextLabel.fontSizeMin = 12f; _firstBreakNextLabel.fontSizeMax = 19f;
            }

            BindBtnLoc(CreateTactileButton("CoachSkipBtn", _firstBreakCoachCard.transform, CarromLocalization.T("common_skip"), "", new Vector2(0.71f, 0.10f), new Vector2(0.96f, 0.42f), ColCardBot, ColBgDeep, ColBorderWarm, ColInkMuted, 16, 0f, 0f, () =>
            {
                _sound?.PlayTap();
                CompleteFirstBreakCoach();
            }), "common_skip");

            _firstBreakCoachCard.SetActive(false);
        }

        private void ShowFirstBreakCoachStep(int step)
        {
            if (_firstBreakCoachCard == null) return;
            _firstBreakStep = Mathf.Clamp(step, 0, 2);
            _firstBreakCoachCard.SetActive(true);
            ApplyDirectionalAlignment(_firstBreakStepBadgeText, TextAlignmentOptions.Left);
            ApplyDirectionalAlignment(_firstBreakTitleText, TextAlignmentOptions.Left);
            ApplyDirectionalAlignment(_firstBreakBodyText, TextAlignmentOptions.Left);
            if (_firstBreakStep == 0)
            {
                if (_firstBreakStepBadgeText != null) _firstBreakStepBadgeText.text = CarromLocalization.T("coach_step1_badge");
                if (_firstBreakTitleText != null) _firstBreakTitleText.text = CarromLocalization.T("coach_step1_title");
                if (_firstBreakBodyText != null) _firstBreakBodyText.text = CarromLocalization.T("coach_step1_body");
                if (_firstBreakNextLabel != null) _firstBreakNextLabel.text = CarromLocalization.T("common_next");
            }
            else if (_firstBreakStep == 1)
            {
                if (_firstBreakStepBadgeText != null) _firstBreakStepBadgeText.text = CarromLocalization.T("coach_step2_badge");
                if (_firstBreakTitleText != null) _firstBreakTitleText.text = CarromLocalization.T("coach_step2_title");
                if (_firstBreakBodyText != null) _firstBreakBodyText.text = CarromLocalization.T("coach_step2_body");
                if (_firstBreakNextLabel != null) _firstBreakNextLabel.text = CarromLocalization.T("common_next");
            }
            else
            {
                if (_firstBreakStepBadgeText != null) _firstBreakStepBadgeText.text = CarromLocalization.T("coach_step3_badge");
                if (_firstBreakTitleText != null) _firstBreakTitleText.text = CarromLocalization.T("coach_step3_title");
                if (_firstBreakBodyText != null) _firstBreakBodyText.text = CarromLocalization.T("coach_step3_body");
                if (_firstBreakNextLabel != null) _firstBreakNextLabel.text = CarromLocalization.T("coach_got_it");
            }
        }

        private void HandleFirstBreakAimStarted()
        {
            if (_firstBreakCoachCard != null && _firstBreakCoachCard.activeSelf && _firstBreakStep < 2)
            {
                ShowFirstBreakCoachStep(2);
            }
        }

        private void CompleteFirstBreakCoach()
        {
            if (_firstBreakCoachCard != null) _firstBreakCoachCard.SetActive(false);
            if (_save != null && !_save.completedFirstBreak)
            {
                _save.completedFirstBreak = true;
                CarromSaveStore.Save(_save);
            }
        }

        private void BuildLeaveConfirmModal()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _leaveConfirmModal = CreateStudioCard("LeaveConfirmModal", uiRoot, Vector2.zero, Vector2.one, new Color(0.02f, 0.02f, 0.025f, 0.90f), new Color(0.01f, 0.01f, 0.015f, 0.96f), Color.clear, 0f);
            var card = CreateStudioCard("LeaveCard", _leaveConfirmModal.transform, new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.66f), ColCardTop, ColCardBot, ColCrimson, 0.10f);

            CreateUtilityIconImage("LeaveIco", card.transform, CarromUtilityIconKind.ExitDoor, ColCrimsonSoftText, new Vector2(0.42f, 0.72f), new Vector2(0.58f, 0.94f));
            var lTitle = CreateText("LeaveTitle", card.transform, CarromLocalization.T("leave_title"), _fontDisplay, 34, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.72f));
            lTitle.enableAutoSizing = true; lTitle.fontSizeMin = 20f; lTitle.fontSizeMax = 34f;
            BindLoc(lTitle, "leave_title");
            _leaveConfirmBodyText = CreateText("LeaveBody", card.transform, CarromLocalization.T("leave_body_default"), _fontBody, 20, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.56f));
            _leaveConfirmBodyText.textWrappingMode = TextWrappingModes.Normal;
            _leaveConfirmBodyText.enableAutoSizing = true; _leaveConfirmBodyText.fontSizeMin = 13f; _leaveConfirmBodyText.fontSizeMax = 20f;

            BindBtnLoc(CreateTactileButton("ResumeMatchBtn", card.transform, CarromLocalization.T("leave_resume"), "", new Vector2(0.06f, 0.09f), new Vector2(0.48f, 0.28f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 24, 0.09f, 0f, () =>
            {
                _sound?.PlayTap();
                SetModalVisible(_leaveConfirmModal, false);
            }), "leave_resume");
            BindBtnLoc(CreateTactileButton("ConfirmLeaveBtn", card.transform, CarromLocalization.T("leave_forfeit"), "", new Vector2(0.52f, 0.09f), new Vector2(0.94f, 0.28f), ColCrimson, new Color(0.45f, 0.06f, 0.14f, 1f), new Color(0.30f, 0.03f, 0.09f, 1f), Color.white, 24, 0.09f, 0f, () =>
            {
                _sound?.PlayTap();
                bool matchWasStarted = _matchStartedAtRealtime > 0f;
                SetModalVisible(_leaveConfirmModal, false);
                if (_isOnlineMatch && _ws != null && _ws.IsConnected) _ws.SendJson("{\"type\":\"FORFEIT\"}");
                ClearExitedMatchState(sendLeaveRoomIfOnline: false);
                ShowScreen("lobby");
                if (matchWasStarted && !_isQaCaptureActive)
                {
                    _adMob?.ShowInterstitialThen("post_match_interstitial", () =>
                    {
                        if (_activeScreenId != "lobby") ShowScreen("lobby");
                    });
                }
            }), "leave_forfeit");
            _leaveConfirmModal.SetActive(false);
        }

        private void OpenLeaveConfirmModal()
        {
            _sound?.PlayTap();
            if (!_isOnlineMatch)
            {
                bool matchWasStarted = _matchStartedAtRealtime > 0f;
                // Offline practice / Trick shots exit cleanly without penalty
                ClearExitedMatchState(sendLeaveRoomIfOnline: false);
                ShowScreen("lobby");
                if (matchWasStarted && !_isQaCaptureActive)
                {
                    _adMob?.ShowInterstitialThen("post_match_interstitial", () =>
                    {
                        if (_activeScreenId != "lobby") ShowScreen("lobby");
                    });
                }
                return;
            }
            if (_leaveConfirmBodyText != null)
            {
                if (_activeMatchIsPrivateFree)
                {
                    _leaveConfirmBodyText.text = CarromLocalization.T("leave_body_friendly");
                }
                else
                {
                    int entry = CityClubs[Math.Max(0, Math.Min(CityClubs.Length - 1, _activeMatchClubIndex))].EntryCoins;
                    _leaveConfirmBodyText.text = CarromLocalization.Tf("leave_body_stake_fmt", entry.ToString("N0"));
                }
            }
            SetModalVisible(_leaveConfirmModal, true);
        }

        // ==================== SCREEN 03: LIVE 3D TABLETOP HUD (REV 2 — 1-ROW CLEAN HUD + BRUSHED METALLIC RAIL!) ====================

        private void BuildGameplayHudScreen()
        {
            var root = _playScreen.transform;

            // ONE ULTRA-CLEAN TOP HUD ROW + RADIAL AVATAR RING TIMERS + VISUAL COIN BADGES + QUEEN SLOT + ACTIVE TURN BAR!
            var p1Card = CreateStudioCard("HudP1", root, new Vector2(0.025f, 0.908f), new Vector2(0.418f, 0.978f), ColCardTop, ColCardBot, ColBorderBrass, 0.28f);
            p1Card.GetComponent<Image>().raycastTarget = false;
            _hudP1CardRect = p1Card.GetComponent<RectTransform>();
            var p1RingGo = new GameObject("HudP1TimerRing", typeof(RectTransform), typeof(Image));
            p1RingGo.transform.SetParent(p1Card.transform, false);
            var p1RingRt = p1RingGo.GetComponent<RectTransform>();
            p1RingRt.anchorMin = new Vector2(0f, 0.5f); p1RingRt.anchorMax = new Vector2(0f, 0.5f);
            p1RingRt.sizeDelta = new Vector2(88f, 88f); p1RingRt.anchoredPosition = new Vector2(46f, 0f);
            _hudP1TimerRing = p1RingGo.GetComponent<Image>();
            _hudP1TimerRing.sprite = _circleSprite;
            _hudP1TimerRing.type = Image.Type.Filled;
            _hudP1TimerRing.fillMethod = Image.FillMethod.Radial360;
            _hudP1TimerRing.fillOrigin = (int)Image.Origin360.Top;
            _hudP1TimerRing.fillClockwise = false;
            _hudP1TimerRing.color = ColEmeraldBright;
            _hudP1TimerRing.raycastTarget = false;

            var p1Av = CreateStudioCard("HudP1Avatar", p1Card.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), ColBaizeTop, ColBaizeBot, ColBorderBrass, 0.50f);
            var p1AvRt = p1Av.GetComponent<RectTransform>();
            p1AvRt.sizeDelta = new Vector2(74f, 74f);
            p1AvRt.anchoredPosition = new Vector2(46f, 0f);
            var p1PhotoGo = new GameObject("HudP1Photo", typeof(RectTransform), typeof(Image));
            p1PhotoGo.transform.SetParent(p1Av.transform, false);
            var p1PhotoRt = p1PhotoGo.GetComponent<RectTransform>();
            p1PhotoRt.anchorMin = new Vector2(0.06f, 0.06f); p1PhotoRt.anchorMax = new Vector2(0.94f, 0.94f);
            p1PhotoRt.offsetMin = Vector2.zero; p1PhotoRt.offsetMax = Vector2.zero;
            _hudP1AvatarImg = p1PhotoGo.GetComponent<Image>();
            _hudP1AvatarImg.sprite = LoadCharacterPortrait(0) ?? CarromAvatarLoader.GetDefaultCircularCrest(2);
            _hudP1AvatarImg.preserveAspect = true;
            _hudP1AvatarImg.raycastTarget = false;
            _hudP1AvatarInit = CreateText("P1Init", p1Av.transform, "P1", _fontDisplay, 23, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            _hudP1AvatarInit.gameObject.SetActive(false);

            _hudP1CoinTypeImg = CreateBadgeImage("HudP1CoinBadge", p1Card.transform, ProceduralCarromPieces3D.GetWhiteCoinSprite(), new Vector2(0.235f, 0.50f), new Vector2(0.315f, 0.88f));
            _hudP1Name = CreateText("P1Name", p1Card.transform, "You  0/9", _fontDisplay, 20, ColInk, TextAlignmentOptions.Left, new Vector2(0.325f, 0.48f), new Vector2(0.965f, 0.92f));
            _hudP1Name.enableAutoSizing = true;
            _hudP1Name.fontSizeMin = 14f;
            _hudP1Name.fontSizeMax = 21f;
            _hudP1Name.overflowMode = TextOverflowModes.Ellipsis;
            BuildCoinPipRow(p1Card.transform, _hudP1Pips, out _hudP1QueenPip, 0.235f, 0.965f, queenOnRight: true);
            _hudP1TurnBar = CreateTurnIndicatorBar("HudP1TurnBar", p1Card.transform, ColEmeraldBright);

            // Compact Center Utility Stack: Top = Settings Gear + Safe Exit Door icons, Bottom = Radiant Gold Prize Pot Pill
            var hudGearBtn = CreateTactileButton("HudSettingsBtn", root, "", "", new Vector2(0.428f, 0.946f), new Vector2(0.496f, 0.978f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 16, 0.04f, 0f, () => OpenSettingsModal(inMatch: true));
            CreateUtilityIconImage("HudGearIco", hudGearBtn.transform, CarromUtilityIconKind.Gear, ColGold, new Vector2(0.20f, 0.16f), new Vector2(0.80f, 0.84f));

            var hudExitBtn = CreateTactileButton("ExitMatchBtn", root, "", "", new Vector2(0.504f, 0.946f), new Vector2(0.572f, 0.978f), ColCardTop, ColCardBot, ColBorderWarm, ColInk, 16, 0.04f, 0f, OpenLeaveConfirmModal);
            CreateUtilityIconImage("HudExitIco", hudExitBtn.transform, CarromUtilityIconKind.ExitDoor, ColCrimsonSoftText, new Vector2(0.20f, 0.16f), new Vector2(0.80f, 0.84f));

            var potPill = CreateStudioCard("HudPotPill", root, new Vector2(0.428f, 0.908f), new Vector2(0.572f, 0.942f), ColSaffronTop, ColSaffronBot, ColSaffronLip, 0.44f, 0.06f);
            CreateArtImage("HudPotCoin3D", potPill.transform, "Icons3D/icon_coin_gold", new Vector2(0.06f, 0.12f), new Vector2(0.32f, 0.88f));
            _hudPotBadgeText = CreateText("HudPotTxt", potPill.transform, "200", _fontMono, 18, ColDarkText, TextAlignmentOptions.Center, new Vector2(0.32f, 0f), new Vector2(0.96f, 1f));

            // Compact 3rd Player / Team A Partner HUD Card (Row 2 left alongside Shot Clock)
            var p3Card = CreateStudioCard("HudP3", root, new Vector2(0.025f, 0.858f), new Vector2(0.334f, 0.902f), ColCardTop, ColCardBot, ColBorderBrass, 0.34f, 0.04f);
            p3Card.GetComponent<Image>().raycastTarget = false;
            _hudP3CardGo = p3Card;
            _hudP3CardRect = p3Card.GetComponent<RectTransform>();
            _hudP3CardSurface = p3Card.GetComponent<StudioCardSurface>();
            var p3RingGo = new GameObject("HudP3TimerRing", typeof(RectTransform), typeof(Image));
            p3RingGo.transform.SetParent(p3Card.transform, false);
            var p3RingRt = p3RingGo.GetComponent<RectTransform>();
            p3RingRt.anchorMin = new Vector2(0f, 0.5f); p3RingRt.anchorMax = new Vector2(0f, 0.5f);
            p3RingRt.sizeDelta = new Vector2(44f, 44f); p3RingRt.anchoredPosition = new Vector2(24f, 0f);
            _hudP3TimerRing = p3RingGo.GetComponent<Image>();
            _hudP3TimerRing.sprite = _circleSprite;
            _hudP3TimerRing.type = Image.Type.Filled;
            _hudP3TimerRing.fillMethod = Image.FillMethod.Radial360;
            _hudP3TimerRing.fillOrigin = (int)Image.Origin360.Top;
            _hudP3TimerRing.fillClockwise = false;
            _hudP3TimerRing.color = new Color(0.45f, 0.88f, 1f, 1f);
            _hudP3TimerRing.fillAmount = 0f;
            _hudP3TimerRing.raycastTarget = false;

            var p3Av = CreateStudioCard("HudP3Avatar", p3Card.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), ColBaizeTop, ColBaizeBot, ColBorderBrass, 0.50f);
            var p3AvRt = p3Av.GetComponent<RectTransform>();
            p3AvRt.sizeDelta = new Vector2(36f, 36f); p3AvRt.anchoredPosition = new Vector2(24f, 0f);
            var p3PhotoGo = new GameObject("HudP3Photo", typeof(RectTransform), typeof(Image));
            p3PhotoGo.transform.SetParent(p3Av.transform, false);
            var p3PhotoRt = p3PhotoGo.GetComponent<RectTransform>();
            p3PhotoRt.anchorMin = new Vector2(0.06f, 0.06f); p3PhotoRt.anchorMax = new Vector2(0.94f, 0.94f);
            p3PhotoRt.offsetMin = Vector2.zero; p3PhotoRt.offsetMax = Vector2.zero;
            _hudP3AvatarImg = p3PhotoGo.GetComponent<Image>();
            _hudP3AvatarImg.sprite = LoadCharacterPortrait(2) ?? CarromAvatarLoader.GetDefaultCircularCrest(0);
            _hudP3AvatarImg.preserveAspect = true;
            _hudP3AvatarImg.raycastTarget = false;
            _hudP3AvatarInit = CreateText("P3Init", p3Av.transform, "P3", _fontDisplay, 14, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            _hudP3AvatarInit.gameObject.SetActive(false);

            _hudP3Name = CreateText("P3Name", p3Card.transform, "Friend 3", _fontDisplay, 15, ColInk, TextAlignmentOptions.Left, new Vector2(0.24f, 0.14f), new Vector2(0.68f, 0.88f));
            _hudP3Name.enableAutoSizing = true; _hudP3Name.fontSizeMin = 10f; _hudP3Name.fontSizeMax = 15f;
            _hudP3Name.overflowMode = TextOverflowModes.Ellipsis;
            _hudP3NameRect = _hudP3Name.GetComponent<RectTransform>();
            _hudP3ScoreText = CreateText("P3Score", p3Card.transform, "0", _fontMono, 16, ColGold, TextAlignmentOptions.Right, new Vector2(0.67f, 0.12f), new Vector2(0.86f, 0.88f));
            _hudP3QueenBadge = CreateBadgeImage("HudP3QueenBadge", p3Card.transform, ProceduralCarromPieces3D.GetQueenSprite(), new Vector2(0.86f, 0.16f), new Vector2(0.97f, 0.84f));
            _hudP3QueenBadge.gameObject.SetActive(false);
            _hudP3CoinBadge = CreateBadgeImage("HudP3CoinBadge", p3Card.transform, ProceduralCarromPieces3D.GetWhiteCoinSprite(), new Vector2(0.845f, 0.16f), new Vector2(0.965f, 0.84f));
            _hudP3CoinBadge.gameObject.SetActive(false);
            _hudP3TurnBar = CreateTurnIndicatorBar("HudP3TurnBar", p3Card.transform, new Color(1f, 1f, 1f, 0f));
            p3Card.SetActive(false);

            // Compact 4th Player (Team B Rival 2) HUD Card mirrored on Row 2 Right exclusively during 4-Player 2v2 matches
            var p4Card = CreateStudioCard("HudP4", root, new Vector2(0.678f, 0.858f), new Vector2(0.975f, 0.902f), ColCardTop, ColCardBot, ColBorderWarm, 0.34f, 0.04f);
            p4Card.GetComponent<Image>().raycastTarget = false;
            _hudP4CardGo = p4Card;
            _hudP4CardRect = p4Card.GetComponent<RectTransform>();
            _hudP4CardSurface = p4Card.GetComponent<StudioCardSurface>();
            var p4RingGo = new GameObject("HudP4TimerRing", typeof(RectTransform), typeof(Image));
            p4RingGo.transform.SetParent(p4Card.transform, false);
            var p4RingRt = p4RingGo.GetComponent<RectTransform>();
            p4RingRt.anchorMin = new Vector2(1f, 0.5f); p4RingRt.anchorMax = new Vector2(1f, 0.5f);
            p4RingRt.sizeDelta = new Vector2(44f, 44f); p4RingRt.anchoredPosition = new Vector2(-24f, 0f);
            _hudP4TimerRing = p4RingGo.GetComponent<Image>();
            _hudP4TimerRing.sprite = _circleSprite;
            _hudP4TimerRing.type = Image.Type.Filled;
            _hudP4TimerRing.fillMethod = Image.FillMethod.Radial360;
            _hudP4TimerRing.fillOrigin = (int)Image.Origin360.Top;
            _hudP4TimerRing.fillClockwise = false;
            _hudP4TimerRing.color = ColGold;
            _hudP4TimerRing.fillAmount = 0f;
            _hudP4TimerRing.raycastTarget = false;

            var p4Av = CreateStudioCard("HudP4Avatar", p4Card.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), ColCrimson, new Color(0.53f, 0.07f, 0.21f, 1f), ColBorderBrass, 0.50f);
            var p4AvRt = p4Av.GetComponent<RectTransform>();
            p4AvRt.sizeDelta = new Vector2(36f, 36f); p4AvRt.anchoredPosition = new Vector2(-24f, 0f);
            var p4PhotoGo = new GameObject("HudP4Photo", typeof(RectTransform), typeof(Image));
            p4PhotoGo.transform.SetParent(p4Av.transform, false);
            var p4PhotoRt = p4PhotoGo.GetComponent<RectTransform>();
            p4PhotoRt.anchorMin = new Vector2(0.06f, 0.06f); p4PhotoRt.anchorMax = new Vector2(0.94f, 0.94f);
            p4PhotoRt.offsetMin = Vector2.zero; p4PhotoRt.offsetMax = Vector2.zero;
            _hudP4AvatarImg = p4PhotoGo.GetComponent<Image>();
            _hudP4AvatarImg.sprite = LoadCharacterPortrait(3) ?? CarromAvatarLoader.GetDefaultCircularCrest(3);
            _hudP4AvatarImg.preserveAspect = true;
            _hudP4AvatarImg.raycastTarget = false;
            _hudP4AvatarInit = CreateText("P4Init", p4Av.transform, "P4", _fontDisplay, 14, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            _hudP4AvatarInit.gameObject.SetActive(false);

            _hudP4CoinBadge = CreateBadgeImage("HudP4CoinBadge", p4Card.transform, ProceduralCarromPieces3D.GetBlackCoinSprite(), new Vector2(0.035f, 0.16f), new Vector2(0.155f, 0.84f));
            _hudP4Name = CreateText("P4Name", p4Card.transform, "Friend 4", _fontDisplay, 16, ColInk, TextAlignmentOptions.Right, new Vector2(0.170f, 0.10f), new Vector2(0.715f, 0.90f));
            _hudP4Name.enableAutoSizing = true; _hudP4Name.fontSizeMin = 10.5f; _hudP4Name.fontSizeMax = 16.5f;
            _hudP4Name.overflowMode = TextOverflowModes.Ellipsis;
            _hudP4TurnBar = CreateTurnIndicatorBar("HudP4TurnBar", p4Card.transform, new Color(1f, 1f, 1f, 0f));
            p4Card.SetActive(false);

            // Always-Visible Authoritative Numeric Shot-Clock Pill cleanly centered above the board (Emerald -> Gold -> Pulsing Crimson)
            _hudClockPillGo = CreateStudioCard("HudShotClockPill", root, new Vector2(0.320f, 0.862f), new Vector2(0.680f, 0.898f), ColCardTop, ColCardBot, ColEmeraldBright, 0.48f, 0.05f);
            _hudClockPillGo.GetComponent<Image>().raycastTarget = false;
            _hudClockPillRect = _hudClockPillGo.GetComponent<RectTransform>();
            _hudClockPillSurface = _hudClockPillGo.GetComponent<StudioCardSurface>();
            _hudClockText = CreateText("HudClockTxt", _hudClockPillGo.transform, $"{CarromLocalization.T("hud_your_turn")}  00:25", _fontMono, 21, ColInk, TextAlignmentOptions.Center, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.96f));
            _hudClockText.enableAutoSizing = true;
            _hudClockText.fontSizeMin = 13f;
            _hudClockText.fontSizeMax = 21f;
            _hudTurnLabel = null;
            _hudQueenPillText = null;

            var flipBtn = CreateTactileButton("PassPlayFlipBtn", root, "", "", new Vector2(0.428f, 0.908f), new Vector2(0.572f, 0.942f), ColCardWarmTop, ColCardWarmBot, ColGold, ColGold, 15, 0.04f, 0f, TogglePassPlayCameraMode);
            CreateUtilityIconImage("RotateIco", flipBtn.transform, CarromUtilityIconKind.Rotate180, ColGold, new Vector2(0.10f, 0.16f), new Vector2(0.34f, 0.84f));
            _passPlayModeToggleLabel = CreateText("FlipLbl", flipBtn.transform, CarromLocalization.T("hud_flip"), _fontDisplay, 15, ColGold, TextAlignmentOptions.Center, new Vector2(0.34f, 0f), new Vector2(0.95f, 1f));
            _passPlayModeToggleLabel.enableAutoSizing = true; _passPlayModeToggleLabel.fontSizeMin = 10f; _passPlayModeToggleLabel.fontSizeMax = 15f;
            BindLoc(_passPlayModeToggleLabel, "hud_flip");
            _passPlayModeToggleGo = flipBtn.gameObject;
            _passPlayModeToggleGo.SetActive(false);

            var p2Card = CreateStudioCard("HudP2", root, new Vector2(0.582f, 0.908f), new Vector2(0.975f, 0.978f), ColCardTop, ColCardBot, ColBorderWarm, 0.28f);
            p2Card.GetComponent<Image>().raycastTarget = false;
            _hudP2CardRect = p2Card.GetComponent<RectTransform>();
            var p2RingGo = new GameObject("HudP2TimerRing", typeof(RectTransform), typeof(Image));
            p2RingGo.transform.SetParent(p2Card.transform, false);
            var p2RingRt = p2RingGo.GetComponent<RectTransform>();
            p2RingRt.anchorMin = new Vector2(1f, 0.5f); p2RingRt.anchorMax = new Vector2(1f, 0.5f);
            p2RingRt.sizeDelta = new Vector2(88f, 88f); p2RingRt.anchoredPosition = new Vector2(-46f, 0f);
            _hudP2TimerRing = p2RingGo.GetComponent<Image>();
            _hudP2TimerRing.sprite = _circleSprite;
            _hudP2TimerRing.type = Image.Type.Filled;
            _hudP2TimerRing.fillMethod = Image.FillMethod.Radial360;
            _hudP2TimerRing.fillOrigin = (int)Image.Origin360.Top;
            _hudP2TimerRing.fillClockwise = false;
            _hudP2TimerRing.color = ColGold;
            _hudP2TimerRing.fillAmount = 0f;
            _hudP2TimerRing.raycastTarget = false;

            var p2Av = CreateStudioCard("HudP2Avatar", p2Card.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), ColCrimson, new Color(0.53f, 0.07f, 0.21f, 1f), ColBorderBrass, 0.50f);
            var p2AvRt = p2Av.GetComponent<RectTransform>();
            p2AvRt.sizeDelta = new Vector2(74f, 74f);
            p2AvRt.anchoredPosition = new Vector2(-46f, 0f);
            var p2PhotoGo = new GameObject("HudP2Photo", typeof(RectTransform), typeof(Image));
            p2PhotoGo.transform.SetParent(p2Av.transform, false);
            var p2PhotoRt = p2PhotoGo.GetComponent<RectTransform>();
            p2PhotoRt.anchorMin = new Vector2(0.06f, 0.06f); p2PhotoRt.anchorMax = new Vector2(0.94f, 0.94f);
            p2PhotoRt.offsetMin = Vector2.zero; p2PhotoRt.offsetMax = Vector2.zero;
            _hudP2AvatarImg = p2PhotoGo.GetComponent<Image>();
            _hudP2AvatarImg.sprite = LoadCharacterPortrait(1) ?? CarromAvatarLoader.GetDefaultCircularCrest(1);
            _hudP2AvatarImg.preserveAspect = true;
            _hudP2AvatarImg.raycastTarget = false;
            _hudP2AvatarInit = CreateText("P2Init", p2Av.transform, "P2", _fontDisplay, 23, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            _hudP2AvatarInit.gameObject.SetActive(false);

            _hudP2CoinTypeImg = CreateBadgeImage("HudP2CoinBadge", p2Card.transform, ProceduralCarromPieces3D.GetBlackCoinSprite(), new Vector2(0.685f, 0.50f), new Vector2(0.765f, 0.88f));
            _hudP2Name = CreateText("P2Name", p2Card.transform, "Rival  0/9", _fontDisplay, 20, ColInk, TextAlignmentOptions.Right, new Vector2(0.035f, 0.48f), new Vector2(0.675f, 0.92f));
            _hudP2Name.enableAutoSizing = true;
            _hudP2Name.fontSizeMin = 14f;
            _hudP2Name.fontSizeMax = 21f;
            _hudP2Name.overflowMode = TextOverflowModes.Ellipsis;
            BuildCoinPipRow(p2Card.transform, _hudP2Pips, out _hudP2QueenPip, 0.035f, 0.765f, queenOnRight: false);
            _hudP2TurnBar = CreateTurnIndicatorBar("HudP2TurnBar", p2Card.transform, new Color(1f, 1f, 1f, 0f));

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

            // Brushed-Steel Metallic Bottom (South) Carrom Pool Slider Rail flush at very bottom of safe area (Zero dev text, zero neon halo!)
            _bottomBaselineRailCard = new GameObject("BaselineRailCard", typeof(RectTransform));
            _bottomBaselineRailCard.transform.SetParent(root, false);
            var botRt = _bottomBaselineRailCard.GetComponent<RectTransform>();
            botRt.anchorMin = new Vector2(0.055f, 0.000f);
            botRt.anchorMax = new Vector2(0.945f, 0.082f);
            botRt.offsetMin = Vector2.zero; botRt.offsetMax = Vector2.zero;
            _hudRailClearanceText = null;
            _baselineSlider = CreateBaselineSlider(_bottomBaselineRailCard.transform, out _hudRailGlowImg, out _sliderStrikerKnob);
            _baselineSlider.onValueChanged.AddListener(v => _tabletop3D.SetStrikerSlideNormalized(v));

            // Live CANCEL SHOT Button (replaces idle striker slider during aim: tap with 2nd thumb OR drag finger onto button!)
            var cancelCard = CreateStudioCard("CancelShotBtn", root, new Vector2(0.24f, 0.002f), new Vector2(0.76f, 0.080f), ColCrimson, new Color(0.50f, 0.06f, 0.14f, 1f), ColCrimsonSoftText, 0.36f, 0.08f);
            _cancelShotButtonGo = cancelCard;
            _cancelShotButtonRect = cancelCard.GetComponent<RectTransform>();
            _cancelShotButtonSurface = cancelCard.GetComponent<StudioCardSurface>();
            CreateUtilityIconImage("CancelShotIco", cancelCard.transform, CarromUtilityIconKind.CloseX, Color.white, new Vector2(0.08f, 0.22f), new Vector2(0.22f, 0.78f));
            _cancelShotButtonLabel = CreateText("CancelShotLbl", cancelCard.transform, CarromLocalization.T("hud_cancel_shot"), _fontDisplay, 24, Color.white, TextAlignmentOptions.Center, new Vector2(0.22f, 0.10f), new Vector2(0.92f, 0.90f));
            _cancelShotButtonLabel.enableAutoSizing = true;
            _cancelShotButtonLabel.fontSizeMin = 14f;
            _cancelShotButtonLabel.fontSizeMax = 24f;
            BindLoc(_cancelShotButtonLabel, "hud_cancel_shot");
            var cancelDownTrigger = cancelCard.AddComponent<CarromPointerDownTrigger>();
            cancelDownTrigger.OnDown = () => _tabletop3D?.CancelCurrentAim();
            var cancelBtn = cancelCard.AddComponent<Button>();
            cancelBtn.targetGraphic = cancelCard.GetComponent<Image>();
            cancelBtn.onClick.AddListener(() => _tabletop3D?.CancelCurrentAim());
            cancelCard.SetActive(false);

            Canvas rootCanvas = GetComponentInParent<Canvas>();
            Camera uiCam = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;
            _tabletop3D?.SetCancelShotHitRect(_cancelShotButtonRect, uiCam);

            // Pure Carrom Pool Clean Tabletop: POWDER / POWER / SIGHT booster buttons removed!
            _tacPowderBtn = null;
            _tacPowerShotBtn = null;
            _tacProSightBtn = null;
            _tacPowderLabel = null;
            _tacPowerShotLabel = null;
            _tacProSightLabel = null;

            _hudToastText = CreateText("HudToast", root, "", _fontDisplay, 22, ColGold, TextAlignmentOptions.Left, new Vector2(0.055f, 0.092f), new Vector2(0.730f, 0.146f));

            // Unified Luxury Tabletop Event Callout Pill (Foul · Queen Cover · Queen Returned · Coin Toss)
            _queenCelebrationBanner = CreateStudioCard("MatchCalloutBanner", root, new Vector2(0.08f, 0.822f), new Vector2(0.92f, 0.900f), ColCardWarmTop, ColCardBot, ColBorderBrass, 0.44f);
            _queenCelebrationBanner.GetComponent<Image>().raycastTarget = false;
            _queenBannerSurface = _queenCelebrationBanner.GetComponent<StudioCardSurface>();
            _queenCelebrationTitleText = CreateText("CalloutTitle", _queenCelebrationBanner.transform, "QUEEN POCKETED · NEED COVER!", _fontDisplay, 24, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.94f));
            _queenCelebrationSubText = CreateText("CalloutSub", _queenCelebrationBanner.transform, "POCKET YOUR OWN COIN NEXT SHOT (+3)", _fontBody, 15, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.44f));
            _queenCelebrationBanner.SetActive(false);

            // Faded 3-2-1 Stopwatch Match Intro centered over the live 3D board (non-blocking, input locked via SetCanShoot)
            BuildMatchIntroCountdownOverlay(root);

            // Royal Arcade Navy & Gold Social Soundboard & Chat HUD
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
                    PanelBg = new Color(0.055f, 0.122f, 0.302f, 0.97f),
                    HeaderBg = new Color(0.102f, 0.216f, 0.490f, 0.98f),
                    Accent = ColGold,
                    AccentSecondary = ColEmeraldTop,
                    TextPrimary = ColInk,
                    TextMuted = ColInkSub,
                    ButtonBg = new Color(0.118f, 0.251f, 0.541f, 0.96f),
                    Danger = ColCrimson,
                    GiftIconResourcePath = "Art/Icons3D/icon_gift_chai",
                    ToggleIconResourcePath = "Art/Icons3D/icon_social_chat_brass"
                },
                _fontDisplay,
                _fontBody,
                _fontMono,
                new Vector2(0.775f, 0.092f),
                new Vector2(0.955f, 0.146f));
            _socialHud.ApplyLocalization(CarromLocalization.BuildSocialHudLocalization(), CarromScriptShaper.Shared);
            _socialHud.OnSendChatRequested += (txt, isQuick) =>
            {
                _sound?.PlayTap();
                if (_hudToastText != null) _hudToastText.text = $"YOU: {txt.ToUpperInvariant()}";
                string esc = txt.Replace("\\", "\\\\").Replace("\"", "\\\"");
                string kindWire = isQuick ? "quick" : "text";
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                    _ws.SendJson($"{{\"type\":\"CHAT_SEND\",\"kind\":\"{kindWire}\",\"body\":\"{esc}\"}}");
            };
            _socialHud.OnSendAudioMemeRequested += clipId =>
            {
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                    _ws.SendJson($"{{\"type\":\"AUDIO_MEME\",\"clipId\":\"{clipId}\",\"caption\":\"Club Voice\"}}");
            };
            _socialHud.OnPlayLocalAudioClip += clipId =>
            {
                _sound?.PlayVoiceMeme(clipId);
                if (clipId == "meme_rani_to_pappa_ni")
                {
                    ShowMatchCalloutBanner("CLUB VOICE PLAYED", "RANI TO PAPPA NI!", CalloutStyle.ObsidianGold, 1.8f);
                }
            };
            _socialHud.OnSendGiftRequested += giftId =>
            {
                _sound?.PlayChestSparkle();
                int targetSeat = _matchState != null ? ((_localSeat + 1) % _matchState.PlayerCount) : 1;
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                    _ws.SendJson($"{{\"type\":\"GIFT_THROW\",\"giftId\":\"{giftId}\",\"targetSeat\":{targetSeat}}}");
            };
            _socialHud.OnReportSubmitted += payload =>
            {
                if (payload == null) return;
                if (_aws != null && _aws.IsOnlineAuthenticated)
                {
                    var sb = new System.Text.StringBuilder("[");
                    if (payload.last15Messages != null)
                    {
                        for (int i = 0; i < payload.last15Messages.Count; i++)
                        {
                            var m = payload.last15Messages[i];
                            if (i > 0) sb.Append(",");
                            string sName = (m.senderName ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
                            string sTxt = (m.text ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
                            sb.Append($"{{\"senderName\":\"{sName}\",\"text\":\"{sTxt}\",\"timestampMs\":{m.timestampMs}}}");
                        }
                    }
                    sb.Append("]");
                    _aws.SubmitSocialReport(payload.reportedPlayerId ?? _hudRivalDisplayName, payload.reason ?? "inappropriate_chat", payload.roomId ?? _activeRoomCode, sb.ToString());
                }
                else
                {
                    _coreClient?.SubmitSocialReport("carrom_clash_021", _save.accessToken, payload);
                }
            };

            BuildFirstBreakCoach(root);
        }

        private Image CreateBadgeImage(string name, Transform parent, Sprite sprite, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private Image CreateTurnIndicatorBar(string name, Transform parent, Color initialColor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, 0.02f);
            rt.anchorMax = new Vector2(0.92f, 0.085f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = initialColor;
            img.raycastTarget = false;
            return img;
        }

        private void BuildCoinPipRow(Transform parent, Image[] dest, out Image queenPip, float xStart, float xEnd, bool queenOnRight)
        {
            float span = xEnd - xStart;
            // 9 coin pips + 1 slightly wider Red Queen medallion slot (total weight = 10.4)
            float step = span / 10.4f;
            float qWidth = step * 1.35f;
            float pipsStart = queenOnRight ? xStart : xStart + qWidth + 0.008f;

            for (int i = 0; i < 9; i++)
            {
                var go = new GameObject($"Pip_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(pipsStart + i * step + 0.004f, 0.16f);
                rt.anchorMax = new Vector2(pipsStart + (i + 1) * step - 0.006f, 0.41f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                var img = go.GetComponent<Image>();
                img.sprite = _circleSprite;
                img.preserveAspect = true;
                img.color = new Color(1f, 1f, 1f, 0.24f);
                img.raycastTarget = false;
                dest[i] = img;
            }

            float qMinX = queenOnRight ? xEnd - qWidth : xStart;
            float qMaxX = queenOnRight ? xEnd : xStart + qWidth;
            var qGo = new GameObject("QueenPipSlot", typeof(RectTransform), typeof(Image));
            qGo.transform.SetParent(parent, false);
            var qrt = qGo.GetComponent<RectTransform>();
            qrt.anchorMin = new Vector2(qMinX, 0.12f);
            qrt.anchorMax = new Vector2(qMaxX, 0.45f);
            qrt.offsetMin = Vector2.zero;
            qrt.offsetMax = Vector2.zero;
            queenPip = qGo.GetComponent<Image>();
            queenPip.sprite = ProceduralCarromPieces3D.GetQueenSprite();
            queenPip.preserveAspect = true;
            queenPip.color = new Color(0.85f, 0.35f, 0.44f, 0.30f);
            queenPip.raycastTarget = false;
        }

        // ==================== SCREEN 04: BOARD CLEARED & REMATCH ====================

        private void BuildVictoryScreen()
        {
            var root = _victoryScreen.transform;

            CreateArtImage("VictoryTrophy3D", root, "Icons3D/icon_trophy_arena", new Vector2(0.28f, 0.788f), new Vector2(0.72f, 0.968f));
            var titleRibbon = CreateStudioCard("VicTitleRibbon", root, new Vector2(0.08f, 0.658f), new Vector2(0.92f, 0.784f), new Color(0.06f, 0.14f, 0.34f, 0.90f), new Color(0.03f, 0.08f, 0.22f, 0.94f), ColBorderBrass, 0.32f, 0.06f);
            titleRibbon.GetComponent<Image>().raycastTarget = false;
            _vicTitleText = CreateText("VicTitle", titleRibbon.transform, "VICTORY!", _fontDisplay, 60, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0.36f), new Vector2(0.96f, 0.95f));
            _vicSubtitleText = CreateText("VicSub", titleRibbon.transform, "JAIPUR HAVELI · CLASSIC QUEEN 1v1", _fontBody, 20, ColInk, TextAlignmentOptions.Center, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.38f));

            var statsCard = CreateStudioCard("VicStatsCard", root, new Vector2(0.05f, 0.435f), new Vector2(0.95f, 0.648f), ColCardTop, ColCardBot, ColBorderBrass, 0.14f);
            _vicScoreText = CreateText("VicScore", statsCard.transform, "24  —  11", _fontMono, 54, ColInk, TextAlignmentOptions.Center, new Vector2(0.05f, 0.64f), new Vector2(0.95f, 0.92f));
            CreateArtImage("VicQueenIcon", statsCard.transform, "Icons3D/icon_crown_queen", new Vector2(0.10f, 0.45f), new Vector2(0.19f, 0.61f));
            _vicQueenBadgeText = CreateText("VicQueen", statsCard.transform, "RED QUEEN COVERED (+3 BONUS)", _fontBody, 21, ColGold, TextAlignmentOptions.Center, new Vector2(0.18f, 0.46f), new Vector2(0.92f, 0.60f));

            var eloTile = CreateStudioCard("EloTile", statsCard.transform, new Vector2(0.05f, 0.08f), new Vector2(0.47f, 0.42f), ColCardWarmTop, ColBgDeep, ColBorderWarm, 0.18f);
            var eloK = CreateText("EloK", eloTile.transform, CarromLocalization.T("vic_rating"), _fontBody, 20, ColInkSub, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.92f));
            eloK.enableAutoSizing = true; eloK.fontSizeMin = 12f; eloK.fontSizeMax = 20f;
            BindLoc(eloK, "vic_rating");
            _vicEloText = CreateText("EloV", eloTile.transform, "+24", _fontMono, 36, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0f, 0.08f), new Vector2(1f, 0.56f));

            var coinTile = CreateStudioCard("CoinTile", statsCard.transform, new Vector2(0.53f, 0.08f), new Vector2(0.95f, 0.42f), ColCardWarmTop, ColBgDeep, ColBorderBrass, 0.18f);
            CreateArtImage("VicCoin3D", coinTile.transform, "Icons3D/icon_coin_gold", new Vector2(0.10f, 0.12f), new Vector2(0.32f, 0.54f));
            var coinK = CreateText("CoinK", coinTile.transform, CarromLocalization.T("vic_pot"), _fontBody, 20, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.92f));
            coinK.enableAutoSizing = true; coinK.fontSizeMin = 12f; coinK.fontSizeMax = 20f;
            BindLoc(coinK, "vic_pot");
            _vicCoinsText = CreateText("CoinV", coinTile.transform, "+1,000", _fontMono, 34, ColGold, TextAlignmentOptions.Center, new Vector2(0.28f, 0.08f), new Vector2(0.96f, 0.56f));

            var rematchBtn = CreateTactileButton("RematchBtn", root, CarromLocalization.T("vic_rematch"), CarromLocalization.T("vic_rematch_sub"), new Vector2(0.05f, 0.288f), new Vector2(0.95f, 0.405f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 36, 0.11f, 0.65f, () =>
            {
                _sound?.PlayTap();
                if (_opponentLeftVictory)
                {
                    ClearExitedMatchState(sendLeaveRoomIfOnline: true);
                    AcknowledgeMatchResultAndMaybeShowInterstitial(() => StartSelectedCityClubMatch());
                    return;
                }
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                {
                    if (!_activeMatchIsPrivateFree)
                    {
                        ClubGateStatus rGate = EvaluateClubEligibility(_activeMatchClubIndex, _save.playerLevel, _save.coins, out int rLvl, out int rCoins);
                        if (rGate == ClubGateStatus.LockedLevel)
                        {
                            _sound?.PlayFoul();
                            ShowLobbyToast($"UNLOCKS AT LEVEL {rLvl}");
                            return;
                        }
                        if (rGate == ClubGateStatus.InsufficientCoins)
                        {
                            _sound?.PlayFoul();
                            string cShort = CityClubs[Math.Max(0, Math.Min(CityClubs.Length - 1, _activeMatchClubIndex))].ShortName.ToUpperInvariant();
                            OpenCoinRescueModal($"NEED {rCoins:N0} COINS TO REMATCH IN {cShort}");
                            return;
                        }
                    }
                    // Online 15s rematch: do NOT stall rival with an interstitial while waiting on accept;
                    // record acknowledgement cleanly without blocking the live invite.
                    _pendingPostMatchInterstitial = false;
                    _ws.SendJson("{\"type\":\"REMATCH\"}");
                    _vicSubtitleText.text = CarromLocalization.T("vic_rematch_sent");
                }
                else
                {
                    bool wasTrick = _matchState != null && _matchState.Mode == CarromMode.TrickShot;
                    int trickId = wasTrick ? _matchState.TrickShotId : 0;
                    bool wasPass = _isPassAndPlay;
                    bool wasBot = _isVsBotOffline;
                    int passPlayers = _selectedPlayerCount;
                    ClearExitedMatchState(sendLeaveRoomIfOnline: false);
                    AcknowledgeMatchResultAndMaybeShowInterstitial(() =>
                    {
                        if (wasTrick) StartTrickShotLevel(trickId);
                        else if (wasPass) StartOfflinePassAndPlay(passPlayers);
                        else if (wasBot) StartOfflineVsBot();
                        else StartSelectedCityClubMatch();
                    });
                }
            });
            BindBtnLoc(rematchBtn, "vic_rematch", "vic_rematch_sub");
            _vicRematchBtnTitle = rematchBtn.transform.Find("Title")?.GetComponent<TMP_Text>();

            var doubleBtn = CreateIconTactileButton("DoubleCoinsBtn", root, CarromLocalization.T("vic_double_coins"), CarromLocalization.T("vic_double_coins_sub"), new Vector2(0.05f, 0.195f), new Vector2(0.95f, 0.278f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 26, 0.10f, 0f,
                CarromUtilityIconKind.RewardVideo, ColDarkText, () =>
                {
                    if (_doubleCoinsClaimed) return;
                    bool isWinDouble = _lastMatchWon && _lastMatchCoinsWon > 0;
                    _sound?.PlayTap();
                    Action grantMatchReward = () =>
                    {
                        if (_doubleCoinsClaimed) return;
                        if (isWinDouble && _isOnlineMatch && _aws != null && _aws.IsOnlineAuthenticated && !string.IsNullOrEmpty(_lastOnlineMatchId))
                        {
                            int prevOnline = _save.coins;
                            _aws.DoubleMatchReward(_lastOnlineMatchId, res =>
                            {
                                _doubleCoinsClaimed = true;
                                _sound?.PlayChestSparkle();
                                if (res?.player != null) ApplyServerPlayerDto(res.player);
                                _vicCoinsText.text = $"+{_lastMatchCoinsWon + res.coinsAwarded:N0} (2X)";
                                _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.35f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prevOnline, _save.coins, 14);
                            }, err =>
                            {
                                if (_vicSubtitleText != null) _vicSubtitleText.text = "2X BONUS ALREADY CLAIMED OR EXPIRED";
                            });
                            return;
                        }

                        _doubleCoinsClaimed = true;
                        _sound?.PlayChestSparkle();
                        int prev = _save.coins;
                        int bonusCoins = isWinDouble ? _lastMatchCoinsWon : 150;
                        _save.coins += bonusCoins;
                        CarromSaveStore.Save(_save);
                        _vicCoinsText.text = isWinDouble ? $"+{_lastMatchCoinsWon * 2:N0} (2X)" : $"+{bonusCoins:N0} REBATE";
                        RefreshAllHudLabels();
                        _coinFlyVfx?.PlayCoinBurst(new Vector3(Screen.width * 0.5f, Screen.height * 0.35f, 0f), _lobbyCoinPillRect, _lobbyCoinsText, prev, _save.coins, 14);
                        if (!isWinDouble && _isOnlineMatch && _aws != null && _aws.IsOnlineAuthenticated)
                        {
                            _aws.ClaimRewardedBonus("match_consolation", Guid.NewGuid().ToString("N"), res =>
                            {
                                if (res?.player != null) ApplyServerPlayerDto(res.player);
                            }, _ => { });
                        }
                    };
                    if (_adMob != null)
                    {
                        if (_vicSubtitleText != null) _vicSubtitleText.text = isWinDouble ? "LOADING 2X REWARDED AD..." : "LOADING REBATE REWARDED AD...";
                        _adMob.ShowRewardedPlacement("rewarded_double_coins", _save?.userId, earned =>
                        {
                            if (earned) grantMatchReward();
                            else if (_vicSubtitleText != null) _vicSubtitleText.text = "AD PREPARING · TAP AGAIN IN A MOMENT";
                        }, isWinDouble ? "match_2x" : "match_consolation");
                    }
                    else grantMatchReward();
                });
            _vicDoubleCoinsBtnTitle = doubleBtn.transform.Find("Title")?.GetComponent<TMP_Text>();
            _vicDoubleCoinsBtnSub = doubleBtn.transform.Find("Sub")?.GetComponent<TMP_Text>();

            var vicSoc = CreateTactileButton("VicSocialLinkBtn", root, CarromLocalization.T("vic_save_progress"), CarromLocalization.T("social_subtitle"), new Vector2(0.05f, 0.118f), new Vector2(0.95f, 0.184f), ColBaizeTop, ColBaizeBot, ColCobaltLip, Color.white, 21, 0.06f, 0f, OpenSocialConnectModal);
            BindBtnLoc(vicSoc, "vic_save_progress", "social_subtitle");
            _vicSocialCtaGo = vicSoc.gameObject;

            BindBtnLoc(CreateIconTactileButton("ShareCardBtn", root, CarromLocalization.T("vic_share_card"), "", new Vector2(0.05f, 0.032f), new Vector2(0.48f, 0.108f), ColBaizeTop, ColBaizeBot, ColCobaltLip, Color.white, 22, 0.08f, 0f,
                CarromUtilityIconKind.Share, Color.white, () =>
                {
                    _sound?.PlayTap();
                    _share?.ExportAndShare(_save.displayName, _selectedMode.ToString(), _matchState?.Team0Score ?? 0, _matchState?.Team1Score ?? 0, _lastMatchEloDelta, _lastMatchQueenCovered);
                    _vicSubtitleText.text = CarromLocalization.T("vic_card_exported");
                }), "vic_share_card");

            BindBtnLoc(CreateIconTactileButton("VicHomeBtn", root, CarromLocalization.T("vic_club_lounge"), "", new Vector2(0.52f, 0.032f), new Vector2(0.95f, 0.108f), ColCardWarmTop, ColCardBot, ColBorderBrass, ColGold, 22, 0.08f, 0f,
                CarromUtilityIconKind.ClubHome, ColGold, () =>
                {
                    _sound?.PlayTap();
                    _pendingPostMatchInterstitial = false;
                    ClearExitedMatchState(sendLeaveRoomIfOnline: true);
                    ShowScreen("lobby");
                }), "vic_club_lounge");

            // 15-Second Rematch Invitation Popup Modal (Shown to Player 2 when Player 1 requests Rematch!)
            _rematchInviteModal = CreateStudioCard("RematchInviteModal", root, Vector2.zero, Vector2.one, new Color(0.02f, 0.02f, 0.05f, 0.80f), new Color(0.02f, 0.02f, 0.05f, 0.86f), Color.clear, 0f);
            var invCard = CreateStudioCard("RematchInviteCard", _rematchInviteModal.transform, new Vector2(0.07f, 0.34f), new Vector2(0.93f, 0.66f), ColCardTop, ColCardBot, ColGold, 0.12f);
            var invBadge = CreateText("InvBadge", invCard.transform, CarromLocalization.T("vic_invite_badge"), _fontMono, 20, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.92f));
            invBadge.enableAutoSizing = true; invBadge.fontSizeMin = 12f; invBadge.fontSizeMax = 20f;
            BindLoc(invBadge, "vic_invite_badge");
            _rematchInviteTitle = CreateText("InvTitle", invCard.transform, CarromLocalization.T("vic_invite_title"), _fontDisplay, 34, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.54f), new Vector2(0.95f, 0.78f));
            _rematchInviteTitle.enableAutoSizing = true; _rematchInviteTitle.fontSizeMin = 20f; _rematchInviteTitle.fontSizeMax = 34f;
            var invSub = CreateText("InvSub", invCard.transform, CarromLocalization.T("vic_rematch_sub"), _fontBody, 20, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.05f, 0.38f), new Vector2(0.95f, 0.54f));
            invSub.enableAutoSizing = true; invSub.fontSizeMin = 12f; invSub.fontSizeMax = 20f;
            BindLoc(invSub, "vic_rematch_sub");
            BindBtnLoc(CreateTactileButton("InvDeclineBtn", invCard.transform, CarromLocalization.T("vic_invite_decline"), "", new Vector2(0.06f, 0.10f), new Vector2(0.47f, 0.32f), ColCrimson, ColCardBot, ColBorderBrass, Color.white, 26, 0.08f, 0f, () =>
            {
                _sound?.PlayTap();
                _rematchInviteModal.SetActive(false);
                if (_ws != null && _ws.IsConnected) _ws.SendJson("{\"type\":\"REMATCH_DECLINE\"}");
            }), "vic_invite_decline");
            BindBtnLoc(CreateTactileButton("InvAcceptBtn", invCard.transform, CarromLocalization.T("vic_invite_accept"), "", new Vector2(0.53f, 0.10f), new Vector2(0.94f, 0.32f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 26, 0.08f, 0f, () =>
            {
                _sound?.PlayTap();
                if (_isOnlineMatch && !_activeMatchIsPrivateFree)
                {
                    ClubGateStatus aGate = EvaluateClubEligibility(_activeMatchClubIndex, _save.playerLevel, _save.coins, out _, out int aCoins);
                    if (aGate == ClubGateStatus.InsufficientCoins)
                    {
                        _rematchInviteModal.SetActive(false);
                        _sound?.PlayFoul();
                        OpenCoinRescueModal(CarromLocalization.Tf("rescue_need_coins_fmt", aCoins.ToString("N0"), CarromLocalization.T("vic_invite_accept")));
                        return;
                    }
                    if (aGate == ClubGateStatus.LockedLevel)
                    {
                        _rematchInviteModal.SetActive(false);
                        _sound?.PlayFoul();
                        return;
                    }
                }
                _rematchInviteModal.SetActive(false);
                if (_ws != null && _ws.IsConnected) _ws.SendJson("{\"type\":\"REMATCH\"}");
            }), "vic_invite_accept");
            _rematchInviteModal.SetActive(false);
        }

        // ==================== SCREEN 05: OFFLINE TRICK SHOTS ====================

        private void BuildTricksScreen()
        {
            var root = _tricksScreen.transform;
            // Adult Luxury Club Crown Medallion (replaces cartoonish standing figurine!)
            var crest = CreateStudioCard("TricksCrownEmblem", root, new Vector2(0.04f, 0.882f), new Vector2(0.172f, 0.968f), ColCardWarmTop, ColBgDeep, ColBorderBrass, 0.50f);
            CreateArtImage("TricksCrown3D", crest.transform, "Icons3D/icon_crown_queen", new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.86f));
            var tTitle = CreateText("TricksTitle", root, CarromLocalization.T("tricks_title"), _fontDisplay, 44, ColInk, TextAlignmentOptions.Left, new Vector2(0.195f, 0.916f), new Vector2(0.68f, 0.970f));
            tTitle.enableAutoSizing = true; tTitle.fontSizeMin = 24f; tTitle.fontSizeMax = 44f;
            BindLoc(tTitle, "tricks_title");
            _tricksStarsHeader = CreateText("TricksStars", root, CarromLocalization.Tf("tricks_stars_fmt", 0), _fontMono, 24, ColGold, TextAlignmentOptions.Right, new Vector2(0.66f, 0.918f), new Vector2(0.95f, 0.966f));
            _tricksStarsHeader.enableAutoSizing = true; _tricksStarsHeader.fontSizeMin = 15f; _tricksStarsHeader.fontSizeMax = 24f;
            var tSub = CreateText("TricksSub", root, CarromLocalization.T("tricks_sub"), _fontBody, 19, ColEmeraldBright, TextAlignmentOptions.Left, new Vector2(0.195f, 0.880f), new Vector2(0.95f, 0.914f));
            tSub.enableAutoSizing = true; tSub.fontSizeMin = 12f; tSub.fontSizeMax = 19f;
            BindLoc(tSub, "tricks_sub");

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
                var lvNum = CreateText("LvNum", row.transform, CarromLocalization.Tf("tricks_board_fmt", def.Id.ToString("00"), def.ParShots), _fontMono, 19, earnedStars > 0 ? ColEmeraldBright : ColGold, TextAlignmentOptions.Left, new Vector2(0.15f, 0.62f), new Vector2(0.56f, 0.92f));
                ApplyDirectionalAlignment(lvNum, TextAlignmentOptions.Left);
                var lvTit = CreateText("LvTitle", row.transform, CarromLocalization.GetTrickTitle(def.Id, def.Title), _fontDisplay, 27, ColInk, TextAlignmentOptions.Left, new Vector2(0.15f, 0.30f), new Vector2(0.72f, 0.64f));
                lvTit.enableAutoSizing = true; lvTit.fontSizeMin = 17f; lvTit.fontSizeMax = 27f;
                ApplyDirectionalAlignment(lvTit, TextAlignmentOptions.Left);

                // 3 Visual 3D Gold Stars + 3D Coin Reward Badge
                for (int st = 0; st < 3; st++)
                {
                    var stImg = CreateArtImage($"Star3D_{st}", row.transform, "Icons3D/icon_star_gold_3d", new Vector2(0.15f + st * 0.055f, 0.06f), new Vector2(0.20f + st * 0.055f, 0.30f));
                    stImg.color = st < earnedStars ? Color.white : new Color(0.28f, 0.34f, 0.46f, 0.45f);
                }
                CreateArtImage("RwCoin3D", row.transform, "Icons3D/icon_coin_gold", new Vector2(0.35f, 0.07f), new Vector2(0.40f, 0.29f));
                CreateText("LvMeta", row.transform, $"+{def.CoinReward}", _fontMono, 18, ColGold, TextAlignmentOptions.Left, new Vector2(0.41f, 0.06f), new Vector2(0.70f, 0.30f));

                int capturedId = def.Id;
                var strikeBtn = CreateTactileButton($"PlayBoard_{def.Id}", row.transform, CarromLocalization.T("tricks_strike"), "", new Vector2(0.74f, 0.18f), new Vector2(0.96f, 0.82f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 23, 0.10f, 0f, () => StartTrickShotLevel(capturedId));
                var sbLbl = strikeBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
                if (sbLbl != null) { sbLbl.enableAutoSizing = true; sbLbl.fontSizeMin = 14f; sbLbl.fontSizeMax = 23f; }
            }
        }

        // ==================== SCREEN 06: SHOWCASE ARMORY (HERO STAGE + 2-COLUMN RARITY GRID + SHARED BOTTOM BANNER) ====================

        private void BuildKitBagScreen()
        {
            var root = _kitBagScreen.transform;
            var armTitle = CreateText("KitBagTitle", root, CarromLocalization.T("armory_title"), _fontDisplay, 46, ColGold, TextAlignmentOptions.Left, new Vector2(0.05f, 0.912f), new Vector2(0.55f, 0.970f));
            armTitle.enableAutoSizing = true; armTitle.fontSizeMin = 24f; armTitle.fontSizeMax = 46f;
            BindLoc(armTitle, "armory_title");
            var cPill = CreateStudioCard("KitCoinPill", root, new Vector2(0.68f, 0.916f), new Vector2(0.96f, 0.968f), ColCardTop, ColCardBot, ColBorderBrass, 0.42f);
            CreateArtImage("KitBagCoin3D", cPill.transform, "Icons3D/icon_coin_gold", new Vector2(0.08f, 0.14f), new Vector2(0.36f, 0.86f));
            _kitBagCoinsHeader = CreateText("KitBagCoins", cPill.transform, "500", _fontMono, 26, ColGold, TextAlignmentOptions.Center, new Vector2(0.36f, 0f), new Vector2(0.96f, 1f));
            var armSub = CreateText("KitBagGuarantee", root, CarromLocalization.T("armory_sub"), _fontBody, 17, ColEmeraldBright, TextAlignmentOptions.Left, new Vector2(0.05f, 0.880f), new Vector2(0.95f, 0.912f));
            armSub.enableAutoSizing = true; armSub.fontSizeMin = 12f; armSub.fontSizeMax = 17f;
            BindLoc(armSub, "armory_sub");

            // 5 Category Filter Tabs (ALL · STRIKERS · BOARDS · PUCKS · TRAILS)
            string[] catKeys = { "armory_tab_all", "armory_tab_strikers", "armory_tab_boards", "armory_tab_pucks", "armory_tab_trails" };
            string[] catIds = { "all", "striker", "board", "puck", "trail" };
            var filterStrip = CreateStudioCard("KitFilterStrip", root, new Vector2(0.04f, 0.822f), new Vector2(0.96f, 0.874f), ColCardBot, ColBgDeep, ColBorderWarm, 0.24f);
            for (int i = 0; i < 5; i++)
            {
                string cat = catIds[i];
                int idx = i;
                var tabGo = CreateStudioCard($"KitTab_{cat}", filterStrip.transform, new Vector2(0.01f + i * 0.196f, 0.10f), new Vector2(0.20f + i * 0.196f, 0.90f),
                    i == 0 ? ColSaffronTop : new Color(0, 0, 0, 0), i == 0 ? ColSaffronBot : new Color(0, 0, 0, 0), i == 0 ? ColSaffronLip : Color.clear, 0.24f, i == 0 ? 0.08f : 0f);
                var btn = tabGo.AddComponent<Button>();
                btn.targetGraphic = tabGo.GetComponent<Image>();
                btn.onClick.AddListener(() => SelectKitCategory(cat, idx));
                var tabLbl = CreateText("Lbl", tabGo.transform, CarromLocalization.T(catKeys[i]), _fontDisplay, 16, i == 0 ? ColDarkText : ColInkSub, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
                tabLbl.enableAutoSizing = true; tabLbl.fontSizeMin = 10f; tabLbl.fontSizeMax = 16f;
                BindLoc(tabLbl, catKeys[i]);
                _kitFilterSurfaces[i] = tabGo.GetComponent<StudioCardSurface>();
            }

            // Carrom Pool-Style Top Hero Preview Stage (Large 3D Showcase + Rarity + Direct EQUIP/BUY/24H TRIAL)
            _armoryStageHost = CreateRect("ArmoryHeroStageHost", root, new Vector2(0.04f, 0.626f), new Vector2(0.96f, 0.812f), Vector2.zero, Vector2.zero);

            // Responsive 2-Column Rarity Card Grid below Hero Preview Stage
            _kitBagGridRoot = CreateVerticalScroll("KitBagScroll", root, new Vector2(0.04f, 0.098f), new Vector2(0.96f, 0.614f));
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
                    active ? ColSaffronTop : new Color(0, 0, 0, 0),
                    active ? ColSaffronBot : new Color(0, 0, 0, 0),
                    active ? ColSaffronLip : Color.clear,
                    active ? ColSaffronLip : Color.clear, 0.24f, active ? 0.012f : 0f, active ? 0.08f : 0f, active ? 0.22f : 0f, 0f);
                var lbl = _kitFilterSurfaces[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.color = active ? ColDarkText : ColInkSub;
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

        private void EquipCosmeticLocalAndServer(string cid, string cat)
        {
            _sound?.PlayTap();
            if (cat == "striker") _save.equippedStrikerId = cid;
            else if (cat == "board") _save.equippedBoardId = cid;
            else if (cat == "puck") _save.equippedPuckId = cid;
            else _save.equippedTrailId = cid;
            CarromSaveStore.Save(_save);
            _tabletop3D?.ApplyEquippedCosmetics(_save.equippedBoardId, _save.equippedStrikerId, _save.equippedPuckId, _save.equippedTrailId);
            _aws?.EquipCosmetic(cid, ApplyServerPlayerDto, _ => { });
            RefreshAllHudLabels();
            RebuildKitBagGrid();
        }

        private void RebuildArmoryHeroStage(CosmeticItemDto item)
        {
            if (_armoryStageHost == null) return;
            for (int i = _armoryStageHost.childCount - 1; i >= 0; i--) Destroy(_armoryStageHost.GetChild(i).gameObject);
            if (item == null) return;

            GetCosmeticRarityStyle(item, out string rarityLbl, out Color rarityCol);
            bool owned = _save.ownedCosmetics.Contains(item.id);
            bool equipped = _save.equippedStrikerId == item.id || _save.equippedBoardId == item.id ||
                            _save.equippedPuckId == item.id || _save.equippedTrailId == item.id;

            var stageCard = CreateStudioCard("ArmoryHeroCard", _armoryStageHost, Vector2.zero, Vector2.one, ColCardWarmTop, ColBgDeep, rarityCol, 0.14f, 0.06f);

            // Left Pedestal + Glowing Rarity Spotlight + Large 3D Item Render
            var ped = CreateStudioCard("HeroPedestal", stageCard.transform, new Vector2(0.025f, 0.09f), new Vector2(0.365f, 0.91f), ColCardBot, ColBgDeep, rarityCol, 0.18f);
            var glowGo = new GameObject("RarityGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(ped.transform, false);
            var grt = glowGo.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.04f, 0.04f); grt.anchorMax = new Vector2(0.96f, 0.96f);
            grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
            var gImg = glowGo.GetComponent<Image>();
            gImg.sprite = GetRadialGlowSprite();
            gImg.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, 0.36f);
            gImg.raycastTarget = false;
            CreateArtImage("HeroPreview3D", ped.transform, ResolveCosmeticArtPath(item), new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));

            // Right Header: Rarity Pill + Category/Level
            Color rarityTextCol = rarityCol == ColRarityLegendary ? ColDarkText : Color.white;
            var rarChip = CreateStudioCard("HeroRarityChip", stageCard.transform, new Vector2(0.39f, 0.74f), new Vector2(0.64f, 0.91f), rarityCol, rarityCol * 0.78f, Color.clear, 0.44f);
            var rarTxt = CreateText("RarLbl", rarChip.transform, rarityLbl, _fontDisplay, 15, rarityTextCol, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            rarTxt.enableAutoSizing = true; rarTxt.fontSizeMin = 10f; rarTxt.fontSizeMax = 15f;
            CreateText("HeroMetaTag", stageCard.transform, $"{item.category.ToUpperInvariant()} · {CarromLocalization.T("lv_short")} {item.requiredLevel}", _fontMono, 15, ColInkSub, TextAlignmentOptions.Right, new Vector2(0.65f, 0.74f), new Vector2(0.97f, 0.91f));

            // Item Title & Subtitle
            var hName = CreateText("HeroItemName", stageCard.transform, CarromLocalization.GetCosmeticName(item.id, item.name), _fontDisplay, 29, ColInk, TextAlignmentOptions.Left, new Vector2(0.39f, 0.50f), new Vector2(0.97f, 0.73f));
            hName.enableAutoSizing = true; hName.fontSizeMin = 20f; hName.fontSizeMax = 29f; hName.overflowMode = TextOverflowModes.Ellipsis;
            ApplyDirectionalAlignment(hName, TextAlignmentOptions.Left);
            string subLine = CarromLocalization.GetCosmeticSubtitle(item.id, !string.IsNullOrEmpty(item.subtitle) ? item.subtitle : CarromLocalization.T("armory_sub"));
            var hSub = CreateText("HeroItemSub", stageCard.transform, subLine, _fontBody, 15, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.39f, 0.34f), new Vector2(0.97f, 0.50f));
            hSub.enableAutoSizing = true; hSub.fontSizeMin = 12f; hSub.fontSizeMax = 15f; hSub.overflowMode = TextOverflowModes.Ellipsis;
            ApplyDirectionalAlignment(hSub, TextAlignmentOptions.Left);

            string cid = item.id;
            string cat = item.category;
            int itemCost = item.coinCost;
            int itemReqLv = item.requiredLevel;
            string itemName = item.name;

            if (owned || equipped)
            {
                string btnLbl = equipped ? CarromLocalization.T("armory_equipped_play") : CarromLocalization.T("armory_equip_now");
                Color topC = equipped ? ColBaizeTop : ColEmeraldTop;
                Color botC = equipped ? ColBaizeBot : ColEmeraldBot;
                Color lipC = equipped ? ColCobaltLip : ColEmeraldLip;
                var hActBtn = CreateTactileButton($"HeroAct_{cid}", stageCard.transform, btnLbl, "", new Vector2(0.39f, 0.08f), new Vector2(0.97f, 0.31f), topC, botC, lipC, Color.white, 21, equipped ? 0.06f : 0.10f, equipped ? 0f : 0.45f, () =>
                {
                    EquipCosmeticLocalAndServer(cid, cat);
                });
                var hActLbl = hActBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
                if (hActLbl != null) { hActLbl.enableAutoSizing = true; hActLbl.fontSizeMin = 13f; hActLbl.fontSizeMax = 21f; }
            }
            else
            {
                bool levelMet = _save.playerLevel >= itemReqLv;
                bool canAfford = _save.coins >= itemCost;
                string buyLbl = !levelMet ? CarromLocalization.Tf("armory_unlock_lv_fmt", itemReqLv) : CarromLocalization.Tf("armory_buy_fmt", itemCost.ToString("N0"));
                Color buyTop = levelMet && canAfford ? ColEmeraldTop : ColCardTop;
                Color buyBot = levelMet && canAfford ? ColEmeraldBot : ColCardBot;
                Color buyLip = levelMet && canAfford ? ColEmeraldLip : ColBorderWarm;
                Color buyFg = levelMet && canAfford ? Color.white : ColInkSub;

                var buyBtn = CreateTactileButton($"HeroBuy_{cid}", stageCard.transform, buyLbl, "", new Vector2(0.39f, 0.08f), new Vector2(0.675f, 0.31f), buyTop, buyBot, buyLip, buyFg, 18, levelMet && canAfford ? 0.09f : 0.04f, 0f, () =>
                {
                    if (!levelMet)
                    {
                        _sound?.PlayFoul();
                        ShowLobbyToast($"{itemName.ToUpperInvariant()} UNLOCKS AT LEVEL {itemReqLv}");
                        return;
                    }
                    if (!canAfford)
                    {
                        _sound?.PlayFoul();
                        OpenCoinRescueModal($"NEED {itemCost:N0} COINS TO UNLOCK {itemName.ToUpperInvariant()}");
                        return;
                    }
                    _sound?.PlayChestSparkle();
                    if (_aws != null && _aws.IsOnlineAuthenticated)
                    {
                        _aws.UnlockCosmetic(cid, player =>
                        {
                            if (player != null) ApplyServerPlayerDto(player);
                            _aws.EquipCosmetic(cid, ApplyServerPlayerDto, _ => { });
                            ShowLobbyToast($"UNLOCKED & EQUIPPED {itemName.ToUpperInvariant()}!");
                        }, err =>
                        {
                            _sound?.PlayFoul();
                            ShowLobbyToast("COULD NOT UNLOCK ITEM · CHECK COINS & LEVEL");
                        });
                    }
                    else
                    {
                        _save.coins = Mathf.Max(0, _save.coins - itemCost);
                        if (!_save.ownedCosmetics.Contains(cid)) _save.ownedCosmetics.Add(cid);
                        EquipCosmeticLocalAndServer(cid, cat);
                        ShowLobbyToast($"UNLOCKED {itemName.ToUpperInvariant()}!");
                    }
                });

                var buyLblTxt = buyBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
                if (buyLblTxt != null) { buyLblTxt.enableAutoSizing = true; buyLblTxt.fontSizeMin = 12f; buyLblTxt.fontSizeMax = 18f; }

                Action activateTrial = () =>
                {
                    if (cat == "striker") _save.equippedStrikerId = cid;
                    else if (cat == "board") _save.equippedBoardId = cid;
                    else if (cat == "puck") _save.equippedPuckId = cid;
                    else _save.equippedTrailId = cid;
                    CarromSaveStore.Save(_save);
                    _tabletop3D?.ApplyEquippedCosmetics(_save.equippedBoardId, _save.equippedStrikerId, _save.equippedPuckId, _save.equippedTrailId);
                    _aws?.StartCosmeticTrial(cid, ApplyServerPlayerDto, _ => { });
                    _sound?.PlayChestSparkle();
                    RefreshAllHudLabels();
                    RebuildKitBagGrid();
                    ShowLobbyToast($"24H TRIAL ACTIVE: {itemName.ToUpperInvariant()}!");
                };
                CreateIconTactileButton($"HeroTrial_{cid}", stageCard.transform, CarromLocalization.T("armory_trial_24h"), "", new Vector2(0.69f, 0.08f), new Vector2(0.97f, 0.31f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 17, 0.09f, 0f,
                    CarromUtilityIconKind.RewardVideo, ColDarkText, () =>
                    {
                        _sound?.PlayTap();
                        if (_adMob != null)
                        {
                            _adMob.ShowRewardedPlacement("rewarded_armory_trial", _save?.userId, earned =>
                            {
                                if (earned) activateTrial();
                                else ShowLobbyToast("AD PREPARING · PLEASE TRY AGAIN");
                            }, "armory_trial");
                        }
                        else activateTrial();
                    });
            }
        }

        private void RebuildKitBagGrid()
        {
            if (_kitBagGridRoot == null || _catalog == null || _catalog.items == null) return;
            for (int i = _kitBagGridRoot.childCount - 1; i >= 0; i--) Destroy(_kitBagGridRoot.GetChild(i).gameObject);

            var visible = new List<CosmeticItemDto>();
            for (int i = 0; i < _catalog.items.Length; i++)
            {
                CosmeticItemDto it = _catalog.items[i];
                if (_kitCategoryFilter != "all" && !string.Equals(it.category, _kitCategoryFilter, StringComparison.OrdinalIgnoreCase))
                    continue;
                visible.Add(it);
            }

            if (visible.Count == 0)
            {
                RebuildArmoryHeroStage(null);
                return;
            }

            CosmeticItemDto selectedItem = null;
            for (int i = 0; i < visible.Count; i++)
            {
                if (visible[i].id == _selectedArmoryItemId) { selectedItem = visible[i]; break; }
            }
            if (selectedItem == null)
            {
                for (int i = 0; i < visible.Count; i++)
                {
                    var v = visible[i];
                    if (v.id == _save.equippedStrikerId || v.id == _save.equippedBoardId || v.id == _save.equippedPuckId || v.id == _save.equippedTrailId)
                    {
                        selectedItem = v;
                        break;
                    }
                }
            }
            if (selectedItem == null) selectedItem = visible[0];
            _selectedArmoryItemId = selectedItem.id;
            RebuildArmoryHeroStage(selectedItem);

            // Responsive 2-Column Rarity Card Rows (Works seamlessly across all portrait phone/tablet aspect ratios!)
            for (int rowIdx = 0; rowIdx < visible.Count; rowIdx += 2)
            {
                var rowGo = new GameObject($"ArmoryRow_{rowIdx / 2}", typeof(RectTransform), typeof(LayoutElement));
                rowGo.transform.SetParent(_kitBagGridRoot, false);
                rowGo.GetComponent<LayoutElement>().preferredHeight = 286f;

                for (int col = 0; col < 2; col++)
                {
                    int idx = rowIdx + col;
                    if (idx >= visible.Count) break;
                    CosmeticItemDto item = visible[idx];
                    GetCosmeticRarityStyle(item, out string rarityLbl, out Color rarityCol);
                    bool owned = _save.ownedCosmetics.Contains(item.id);
                    bool equipped = _save.equippedStrikerId == item.id || _save.equippedBoardId == item.id ||
                                    _save.equippedPuckId == item.id || _save.equippedTrailId == item.id;
                    bool isSelected = item.id == _selectedArmoryItemId;

                    Vector2 aMin = col == 0 ? new Vector2(0.00f, 0.00f) : new Vector2(0.512f, 0.00f);
                    Vector2 aMax = col == 0 ? new Vector2(0.488f, 1.00f) : new Vector2(1.00f, 1.00f);
                    Color topC = isSelected ? ColCardWarmTop : ColCardTop;
                    Color botC = isSelected ? ColCardTop : ColCardBot;
                    Color borderC = equipped ? ColEmeraldBright : isSelected ? ColGold : rarityCol;

                    var cardGo = CreateStudioCard($"Kit_{item.id}", rowGo.transform, aMin, aMax, topC, botC, borderC, 0.14f, isSelected ? 0.07f : 0.04f);
                    var cardBtn = cardGo.AddComponent<Button>();
                    cardBtn.targetGraphic = cardGo.GetComponent<Image>();
                    cardGo.AddComponent<TactileBevelButton>();

                    string cid = item.id;
                    string cat = item.category;
                    bool isOwnedNow = owned || equipped;
                    bool isSelectedNow = isSelected;
                    cardBtn.onClick.AddListener(() =>
                    {
                        if (isSelectedNow && isOwnedNow && !equipped)
                        {
                            EquipCosmeticLocalAndServer(cid, cat);
                            return;
                        }
                        _sound?.PlayTap();
                        _selectedArmoryItemId = cid;
                        RebuildKitBagGrid();
                    });

                    // Top Left Rarity Tag + Top Right Status Pill
                    Color rFg = rarityCol == ColRarityLegendary ? ColDarkText : Color.white;
                    var rPill = CreateStudioCard("RarBadge", cardGo.transform, new Vector2(0.05f, 0.83f), new Vector2(0.54f, 0.94f), rarityCol, rarityCol * 0.78f, Color.clear, 0.44f);
                    rPill.GetComponent<Image>().raycastTarget = false;
                    var rLbl = CreateText("RLbl", rPill.transform, rarityLbl, _fontDisplay, 13, rFg, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                    rLbl.enableAutoSizing = true; rLbl.fontSizeMin = 9f; rLbl.fontSizeMax = 13f;

                    string statusTxt = equipped ? CarromLocalization.T("armory_in_play") : owned ? CarromLocalization.T("armory_owned") : $"{CarromLocalization.T("lv_short")} {item.requiredLevel}";
                    Color statusCol = equipped ? ColEmeraldBright : owned ? ColBaizeTop : ColInkSub;
                    var stLbl = CreateText("StLbl", cardGo.transform, statusTxt, _fontMono, 13, statusCol, TextAlignmentOptions.Right, new Vector2(0.56f, 0.83f), new Vector2(0.95f, 0.94f));
                    stLbl.enableAutoSizing = true; stLbl.fontSizeMin = 9f; stLbl.fontSizeMax = 13f;

                    // Center Glowing 3D Art Showcase
                    var glowGo = new GameObject("CardGlow", typeof(RectTransform), typeof(Image));
                    glowGo.transform.SetParent(cardGo.transform, false);
                    var grt = glowGo.GetComponent<RectTransform>();
                    grt.anchorMin = new Vector2(0.14f, 0.34f); grt.anchorMax = new Vector2(0.86f, 0.81f);
                    grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
                    var gImg = glowGo.GetComponent<Image>();
                    gImg.sprite = GetRadialGlowSprite();
                    gImg.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, isSelected ? 0.38f : 0.22f);
                    gImg.raycastTarget = false;
                    CreateArtImage("Preview3D", cardGo.transform, ResolveCosmeticArtPath(item), new Vector2(0.16f, 0.36f), new Vector2(0.84f, 0.79f));

                    // Item Name
                    var nmTxt = CreateText("Name", cardGo.transform, CarromLocalization.GetCosmeticName(item.id, item.name), _fontDisplay, 21, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.35f));
                    nmTxt.enableAutoSizing = true; nmTxt.fontSizeMin = 14f; nmTxt.fontSizeMax = 21f; nmTxt.overflowMode = TextOverflowModes.Ellipsis;

                    // Bottom Action / Price Ribbon
                    if (equipped)
                    {
                        var eqRibbon = CreateStudioCard("EqRibbon", cardGo.transform, new Vector2(0.10f, 0.05f), new Vector2(0.90f, 0.18f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, 0.44f);
                        eqRibbon.GetComponent<Image>().raycastTarget = false;
                        var eqTxt = CreateText("EqTxt", eqRibbon.transform, CarromLocalization.T("armory_equipped"), _fontDisplay, 14, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                        eqTxt.enableAutoSizing = true; eqTxt.fontSizeMin = 10f; eqTxt.fontSizeMax = 14f;
                    }
                    else if (owned)
                    {
                        var owRibbon = CreateStudioCard("OwRibbon", cardGo.transform, new Vector2(0.10f, 0.05f), new Vector2(0.90f, 0.18f), ColBaizeTop, ColBaizeBot, ColCobaltLip, 0.44f);
                        owRibbon.GetComponent<Image>().raycastTarget = false;
                        var owTxt = CreateText("OwTxt", owRibbon.transform, isSelected ? CarromLocalization.T("armory_tap_equip") : CarromLocalization.T("armory_owned"), _fontDisplay, 14, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                        owTxt.enableAutoSizing = true; owTxt.fontSizeMin = 10f; owTxt.fontSizeMax = 14f;
                    }
                    else
                    {
                        var prRibbon = CreateStudioCard("PrRibbon", cardGo.transform, new Vector2(0.10f, 0.05f), new Vector2(0.90f, 0.18f), ColBgDeep, ColBgDeep, ColBorderBrass, 0.44f);
                        prRibbon.GetComponent<Image>().raycastTarget = false;
                        CreateArtImage("PrCoin", prRibbon.transform, "Icons3D/icon_coin_gold", new Vector2(0.14f, 0.12f), new Vector2(0.32f, 0.88f));
                        var prTxt = CreateText("PrTxt", prRibbon.transform, CarromLocalization.Tf("req_coins_fmt", item.coinCost.ToString("N0")), _fontMono, 15, ColGold, TextAlignmentOptions.Center, new Vector2(0.30f, 0f), new Vector2(0.92f, 1f));
                        prTxt.enableAutoSizing = true; prTxt.fontSizeMin = 10f; prTxt.fontSizeMax = 15f;
                    }
                }
            }
        }

        // ==================== SCREEN 07: CLUB RANKS ====================

        private void BuildRanksScreen()
        {
            var root = _ranksScreen.transform;
            CreateArtImage("RanksTrophy", root, "Icons3D/icon_trophy_arena", new Vector2(0.04f, 0.888f), new Vector2(0.16f, 0.972f));
            var rkTitle = CreateText("RanksTitle", root, CarromLocalization.T("ranks_title"), _fontDisplay, 44, ColInk, TextAlignmentOptions.Left, new Vector2(0.18f, 0.918f), new Vector2(0.95f, 0.972f));
            rkTitle.enableAutoSizing = true; rkTitle.fontSizeMin = 24f; rkTitle.fontSizeMax = 44f;
            BindLoc(rkTitle, "ranks_title");
            var rkSub = CreateText("RanksSub", root, CarromLocalization.T("ranks_sub"), _fontBody, 17, ColGold, TextAlignmentOptions.Left, new Vector2(0.18f, 0.884f), new Vector2(0.95f, 0.916f));
            rkSub.enableAutoSizing = true; rkSub.fontSizeMin = 12f; rkSub.fontSizeMax = 17f;
            BindLoc(rkSub, "ranks_sub");

            // 3 Clickable Scope Tabs (GLOBAL · INDIA · REGIONAL)
            string[] scopeKeys = { "ranks_tab_global", "ranks_tab_india", "ranks_tab_club" };
            string[] scopeIds = { "global", "in", "club" };
            var scopeStrip = CreateStudioCard("RanksScopeStrip", root, new Vector2(0.04f, 0.824f), new Vector2(0.96f, 0.876f), ColCardBot, ColBgDeep, ColBorderWarm, 0.24f);
            for (int i = 0; i < 3; i++)
            {
                string sc = scopeIds[i];
                int idx = i;
                var tabGo = CreateStudioCard($"RankScope_{sc}", scopeStrip.transform, new Vector2(0.015f + i * 0.325f, 0.10f), new Vector2(0.335f + i * 0.325f, 0.90f),
                    i == 0 ? ColSaffronTop : new Color(0, 0, 0, 0), i == 0 ? ColSaffronBot : new Color(0, 0, 0, 0), i == 0 ? ColSaffronLip : Color.clear, 0.24f, i == 0 ? 0.08f : 0f);
                var btn = tabGo.AddComponent<Button>();
                btn.targetGraphic = tabGo.GetComponent<Image>();
                btn.onClick.AddListener(() => SelectRanksScope(sc, idx));
                var scLbl = CreateText("Lbl", tabGo.transform, CarromLocalization.T(scopeKeys[i]), _fontDisplay, 19, i == 0 ? ColDarkText : ColInkSub, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
                scLbl.enableAutoSizing = true; scLbl.fontSizeMin = 12f; scLbl.fontSizeMax = 19f;
                BindLoc(scLbl, scopeKeys[i]);
                _ranksScopeSurfaces[i] = tabGo.GetComponent<StudioCardSurface>();
            }

            // Top-3 Champions Podium Stage (#2 Silver · #1 Gold · #3 Bronze) — Luxury Club Medallions, ZERO toy figurines!
            var podiumStage = CreateRect("RanksTop3Podium", root, new Vector2(0.04f, 0.592f), new Vector2(0.96f, 0.814f), Vector2.zero, Vector2.zero);
            BuildPodiumPedestal(podiumStage, 1, "#2", "Icons3D/icon_medal_silver_3d",
                new Vector2(0.00f, 0.00f), new Vector2(0.315f, 0.85f),
                ColCardTop, ColCardBot, new Color(0.76f, 0.80f, 0.86f, 0.45f), new Color(0.84f, 0.88f, 0.94f, 1f), 2);
            BuildPodiumPedestal(podiumStage, 0, "#1", "Icons3D/icon_trophy_arena",
                new Vector2(0.335f, 0.04f), new Vector2(0.665f, 1.00f),
                ColCardWarmTop, ColCardWarmBot, ColGold, ColGold, 3);
            BuildPodiumPedestal(podiumStage, 2, "#3", "Icons3D/icon_medal_bronze_3d",
                new Vector2(0.685f, 0.00f), new Vector2(1.00f, 0.79f),
                ColCardTop, ColCardBot, new Color(0.78f, 0.52f, 0.30f, 0.48f), new Color(0.88f, 0.64f, 0.42f, 1f), 6);

            _ranksListRoot = CreateVerticalScroll("RanksScroll", root, new Vector2(0.04f, 0.172f), new Vector2(0.96f, 0.580f));

            // Pinned Sticky "Your Rank & ELO" Bar cleanly above Bottom Tab Bar
            var selfBar = CreateStudioCard("YourRankStickyBar", root, new Vector2(0.04f, 0.098f), new Vector2(0.96f, 0.162f), ColCardWarmTop, ColCardWarmBot, ColGold, 0.20f);
            CreateArtImage("SelfBarCrest", selfBar.transform, "Icons3D/icon_club_crest", new Vector2(0.03f, 0.12f), new Vector2(0.11f, 0.88f));
            _ranksSelfBarText = CreateText("SelfBarTxt", selfBar.transform, "YOUR STANDING  ·  1,200 ELO  ·  LV 1", _fontDisplay, 21, ColGold, TextAlignmentOptions.Left, new Vector2(0.13f, 0.08f), new Vector2(0.96f, 0.92f));
        }

        private void BuildPodiumPedestal(
            Transform parent,
            int slotIdx,
            string rankTag,
            string medalArtPath,
            Vector2 aMin,
            Vector2 aMax,
            Color topCol,
            Color botCol,
            Color borderCol,
            Color accentCol,
            int defaultCrestSeed)
        {
            var card = CreateStudioCard($"PodiumSlot_{slotIdx + 1}", parent, aMin, aMax, topCol, botCol, borderCol, 0.16f);
            if (slotIdx == 0)
            {
                var glowGo = new GameObject("ChampionGlow", typeof(RectTransform), typeof(Image));
                glowGo.transform.SetParent(card.transform, false);
                var grt = glowGo.GetComponent<RectTransform>();
                grt.anchorMin = new Vector2(0.06f, 0.30f); grt.anchorMax = new Vector2(0.94f, 0.96f);
                grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
                var gImg = glowGo.GetComponent<Image>();
                gImg.sprite = GetRadialGlowSprite();
                gImg.color = new Color(0.88f, 0.70f, 0.36f, 0.20f);
                gImg.raycastTarget = false;
            }

            CreateText("RankTag", card.transform, rankTag, _fontMono, 16, accentCol, TextAlignmentOptions.Left, new Vector2(0.08f, 0.82f), new Vector2(0.36f, 0.96f));
            CreateArtImage("Medal3D", card.transform, medalArtPath, new Vector2(0.68f, 0.76f), new Vector2(0.95f, 0.97f));

            var crestGo = new GameObject("PodiumCrest", typeof(RectTransform), typeof(Image));
            crestGo.transform.SetParent(card.transform, false);
            var crt = crestGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.24f, 0.36f); crt.anchorMax = new Vector2(0.76f, 0.73f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var cImg = crestGo.GetComponent<Image>();
            cImg.sprite = CarromAvatarLoader.GetDefaultCircularCrest(defaultCrestSeed);
            cImg.preserveAspect = true;
            cImg.raycastTarget = false;
            _podiumCrestImgs[slotIdx] = cImg;
            _podiumInits[slotIdx] = CreateText("PodiumInit", crestGo.transform, "—", _fontDisplay, 24, ColInk, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            var nm = CreateText("PodiumName", card.transform, "OPEN SEAT", _fontDisplay, 19, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.37f));
            nm.enableAutoSizing = true; nm.fontSizeMin = 13f; nm.fontSizeMax = 19f; nm.overflowMode = TextOverflowModes.Ellipsis;
            _podiumNames[slotIdx] = nm;

            var el = CreateText("PodiumElo", card.transform, "— ELO", _fontMono, 16, accentCol, TextAlignmentOptions.Center, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.20f));
            el.enableAutoSizing = true; el.fontSizeMin = 12f; el.fontSizeMax = 16f;
            _podiumElos[slotIdx] = el;
        }

        private void ResetPodiumSlots()
        {
            string openSeat = CarromLocalization.T("ranks_open_seat");
            string eloZero = $"— {CarromLocalization.T("elo_short")}";
            for (int i = 0; i < 3; i++)
            {
                if (_podiumInits[i] != null) _podiumInits[i].text = "—";
                if (_podiumNames[i] != null) _podiumNames[i].text = openSeat;
                if (_podiumElos[i] != null) _podiumElos[i].text = eloZero;
            }
        }

        private void SetPodiumSlot(int slotIdx, string name, string cc, int elo, int lv)
        {
            if (slotIdx < 0 || slotIdx >= 3) return;
            if (_podiumCrestImgs[slotIdx] != null)
                _podiumCrestImgs[slotIdx].sprite = CarromAvatarLoader.GetDefaultCircularCrest(slotIdx == 0 ? 3 : slotIdx == 1 ? 2 : 6);
            if (_podiumInits[slotIdx] != null) _podiumInits[slotIdx].text = ExtractMonogram(name, $"#{slotIdx + 1}");
            if (_podiumNames[slotIdx] != null) _podiumNames[slotIdx].text = name;
            if (_podiumElos[slotIdx] != null) _podiumElos[slotIdx].text = $"{elo:N0} · {cc}";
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
                    active ? ColSaffronTop : new Color(0, 0, 0, 0),
                    active ? ColSaffronBot : new Color(0, 0, 0, 0),
                    active ? ColSaffronLip : Color.clear,
                    active ? ColSaffronLip : Color.clear, 0.24f, active ? 0.012f : 0f, active ? 0.08f : 0f, active ? 0.22f : 0f, 0f);
                var lbl = _ranksScopeSurfaces[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.color = active ? ColDarkText : ColInkSub;
            }
            RefreshRanksList();
        }

        private void RefreshRanksList()
        {
            if (_ranksListRoot == null) return;
            for (int i = _ranksListRoot.childCount - 1; i >= 0; i--) Destroy(_ranksListRoot.GetChild(i).gameObject);
            ResetPodiumSlots();
            if (_ranksSelfBarText != null && _save != null)
            {
                _ranksSelfBarText.text = CarromLocalization.Tf("ranks_you_fmt", _save.displayName, _save.eloRating.ToString("N0"), _save.playerLevel);
                ApplyDirectionalAlignment(_ranksSelfBarText, TextAlignmentOptions.Left);
            }

            if (_aws != null)
            {
                _aws.FetchGlobalLeaderboard(25, res =>
                {
                    if (res?.entries == null) return;
                    for (int i = _ranksListRoot.childCount - 1; i >= 0; i--) Destroy(_ranksListRoot.GetChild(i).gameObject);
                    ResetPodiumSlots();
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
            // Ranks 1..3 elevate cleanly into the dedicated Top-3 Champions Podium Stage!
            if (rank >= 1 && rank <= 3)
            {
                SetPodiumSlot(rank - 1, name, cc, elo, lv);
                return;
            }

            var row = new GameObject($"Lb_{rank}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(_ranksListRoot, false);
            var surf = row.AddComponent<StudioCardSurface>();
            surf.Configure(ColCardTop, ColCardBot, ColBorderWarm, Color.clear, 0.18f, 0.008f, 0f, 0.08f, 0f);
            row.GetComponent<LayoutElement>().preferredHeight = 104f;

            CreateText("Rk", row.transform, $"#{rank}", _fontMono, 24, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.02f, 0.10f), new Vector2(0.13f, 0.90f));

            // Luxury circular monogram medallion (zero standing toy figurines!)
            var avGo = new GameObject("CrestAv", typeof(RectTransform), typeof(Image));
            avGo.transform.SetParent(row.transform, false);
            var avRt = avGo.GetComponent<RectTransform>();
            avRt.anchorMin = new Vector2(0.135f, 0.12f); avRt.anchorMax = new Vector2(0.235f, 0.88f);
            avRt.offsetMin = Vector2.zero; avRt.offsetMax = Vector2.zero;
            var avImg = avGo.GetComponent<Image>();
            avImg.sprite = CarromAvatarLoader.GetDefaultCircularCrest(rank);
            avImg.preserveAspect = true;
            avImg.raycastTarget = false;
            CreateText("AvInit", avGo.transform, ExtractMonogram(name, "PL"), _fontDisplay, 20, ColInk, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            var nm = CreateText("Nm", row.transform, $"{name} ({cc})", _fontDisplay, 24, ColInk, TextAlignmentOptions.Left, new Vector2(0.255f, 0.10f), new Vector2(0.68f, 0.90f));
            nm.enableAutoSizing = true; nm.fontSizeMin = 17f; nm.fontSizeMax = 24f; nm.overflowMode = TextOverflowModes.Ellipsis;
            CreateText("El", row.transform, $"LV {lv} · {elo:N0}", _fontMono, 21, ColEmeraldBright, TextAlignmentOptions.Right, new Vector2(0.68f, 0.10f), new Vector2(0.95f, 0.90f));
        }

        // ==================== DARK ROSEWOOD & BRASS BOTTOM NAV (WITH CRISP UTILITY ICONS!) ====================

        private void BuildBottomTabBar()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _tabBar = CreateStudioCard("BottomTabBar", uiRoot, new Vector2(0f, 0f), new Vector2(1f, 0.086f), ColCardTop, ColBgDeep, ColBorderBrass, 0.04f);
            string[] tabKeys = { "tab_lounge", "tab_tricks", "tab_armory", "tab_ranks" };
            string[] ids = { "lobby", "tricks", "kitbag", "ranks" };
            CarromUtilityIconKind[] icons = { CarromUtilityIconKind.ClubHome, CarromUtilityIconKind.TargetCrosshair, CarromUtilityIconKind.KitBriefcase, CarromUtilityIconKind.RankPodium };
            for (int i = 0; i < 4; i++)
            {
                string target = ids[i];
                var btn = CreateTactileButton($"Tab_{ids[i]}", _tabBar.transform, "", "",
                    new Vector2(0.02f + i * 0.245f, 0.10f), new Vector2(0.255f + i * 0.245f, 0.90f),
                    i == 0 ? ColCardWarmTop : ColCardBot, i == 0 ? ColCardTop : ColBgDeep, i == 0 ? ColBorderBrass : ColBorderWarm,
                    i == 0 ? ColGold : ColInkSub, 18, i == 0 ? 0.06f : 0f, 0f, () => { _sound?.PlayTap(); ShowScreen(target); });
                _tabSurfaces[i] = btn.GetComponent<StudioCardSurface>();
                _tabIcons[i] = CreateUtilityIconImage($"TabIco_{i}", btn.transform, icons[i], i == 0 ? ColGold : ColInkSub, new Vector2(0.32f, 0.44f), new Vector2(0.68f, 0.90f));
                _tabLabels[i] = CreateText($"TabLbl_{i}", btn.transform, CarromLocalization.T(tabKeys[i]), _fontDisplay, 16, i == 0 ? ColGold : ColInkSub, TextAlignmentOptions.Center, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.42f));
                _tabLabels[i].enableAutoSizing = true; _tabLabels[i].fontSizeMin = 10f; _tabLabels[i].fontSizeMax = 16f;
                BindLoc(_tabLabels[i], tabKeys[i]);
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
            // Never allow semi-transparent sky/gold hairlines to bleed as solid bright bottom bevel lips!
            Color safeLip = border.a < 0.90f
                ? new Color(bottom.r * 0.48f, bottom.g * 0.48f, bottom.b * 0.48f, 1f)
                : border;
            // Juicy Royal Arcade Tournament jewel border + glossy candy-glass upper specular dome!
            float spec = lipHeight > 0.01f ? 0.24f : 0.14f;
            float bw = border.a > 0.01f ? (lipHeight > 0.01f ? 0.011f : 0.009f) : 0f;
            surf.Configure(top, bottom, border, safeLip, cornerRadius, bw, lipHeight, spec, sheenSpeed);
            return go;
        }

        /// <summary>
        /// Standardized 1:1 circular Obsidian & Brushed-Champagne modal close button with centered vector CloseX icon.
        /// Eliminates rectangular/misaligned "X" close boxes across every modal in the app.
        /// </summary>
        private Button CreateModalCloseButton(string name, Transform cardParent, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(cardParent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(68f, 68f);
            rt.anchoredPosition = new Vector2(-24f, -24f);

            var surf = go.AddComponent<StudioCardSurface>();
            surf.Configure(ColCardWarmTop, ColBgDeep, ColBorderBrass, ColBgDeep, 0.50f, 0.016f, 0f, 0.08f, 0f);
            go.AddComponent<TactileBevelButton>();

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            if (onClick != null) btn.onClick.AddListener(() => { _sound?.PlayTap(); onClick(); });

            CreateUtilityIconImage("CloseXVector", go.transform, CarromUtilityIconKind.CloseX, ColInk, new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.72f));
            return btn;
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
            tmp.textPreprocessor = CarromScriptShaper.Shared;
            tmp.isRightToLeftText = false;
            tmp.text = text;
            tmp.font = font;
            tmp.fontSize = size;
            tmp.enableAutoSizing = false;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private TMP_Text BindLoc(TMP_Text tmp, string key)
        {
            if (tmp == null) return null;
            TextAlignmentOptions origAlign = tmp.alignment;
            _locBindings.Add(new LocBindingEntry { Text = tmp, Key = key, LtrAlign = origAlign });
            tmp.text = CarromLocalization.T(key);
            ApplyDirectionalAlignment(tmp, origAlign);
            return tmp;
        }

        private void BindBtnLoc(Button btn, string titleKey, string subKey = null)
        {
            if (btn == null) return;
            if (!string.IsNullOrEmpty(titleKey))
            {
                var lbl = btn.transform.Find("Label")?.GetComponent<TMP_Text>() ?? btn.transform.Find("Title")?.GetComponent<TMP_Text>();
                if (lbl != null)
                {
                    if (!lbl.enableAutoSizing)
                    {
                        lbl.enableAutoSizing = true;
                        lbl.fontSizeMin = Mathf.Max(12f, lbl.fontSize * 0.62f);
                        lbl.fontSizeMax = lbl.fontSize;
                    }
                    BindLoc(lbl, titleKey);
                }
            }
            if (!string.IsNullOrEmpty(subKey))
            {
                var sub = btn.transform.Find("Sub")?.GetComponent<TMP_Text>();
                if (sub != null)
                {
                    if (!sub.enableAutoSizing)
                    {
                        sub.enableAutoSizing = true;
                        sub.fontSizeMin = Mathf.Max(10f, sub.fontSize * 0.66f);
                        sub.fontSizeMax = sub.fontSize;
                    }
                    BindLoc(sub, subKey);
                }
            }
        }

        private static void ApplyDirectionalAlignment(TMP_Text tmp, TextAlignmentOptions ltrAlign)
        {
            if (tmp == null) return;
            if (!CarromLocalization.IsRtl)
            {
                tmp.alignment = ltrAlign;
                return;
            }
            switch (ltrAlign)
            {
                case TextAlignmentOptions.Left: tmp.alignment = TextAlignmentOptions.Right; break;
                case TextAlignmentOptions.MidlineLeft: tmp.alignment = TextAlignmentOptions.MidlineRight; break;
                case TextAlignmentOptions.TopLeft: tmp.alignment = TextAlignmentOptions.TopRight; break;
                case TextAlignmentOptions.BottomLeft: tmp.alignment = TextAlignmentOptions.BottomRight; break;
                case TextAlignmentOptions.Right: tmp.alignment = TextAlignmentOptions.Left; break;
                case TextAlignmentOptions.MidlineRight: tmp.alignment = TextAlignmentOptions.MidlineLeft; break;
                default: tmp.alignment = ltrAlign; break;
            }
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

        private static string ExtractMonogram(string name, string fallback)
        {
            if (string.IsNullOrWhiteSpace(name)) return fallback;
            string t = name.Trim();
            int len = Math.Min(2, t.Length);
            return t.Substring(0, len).ToUpperInvariant();
        }

        private Sprite GetRadialGlowSprite()
        {
            if (_radialGlowSprite != null) return _radialGlowSprite;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float alpha = Mathf.Pow(1f - r, 2.2f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _radialGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _radialGlowSprite;
        }

        /// <summary>
        /// Anchored Icon + Text Tactile Button (utility vector icon) with zero manual leading-space hacks.
        /// </summary>
        private Button CreateIconTactileButton(
            string name,
            Transform parent,
            string title,
            string subtitle,
            Vector2 aMin,
            Vector2 aMax,
            Color topCol,
            Color botCol,
            Color lipOrBorderCol,
            Color fg,
            float fontSize,
            float lipHeight,
            float sheenSpeed,
            CarromUtilityIconKind iconKind,
            Color iconTint,
            Action onClick)
        {
            var go = CreateStudioCard(name, parent, aMin, aMax, topCol, botCol, lipOrBorderCol, 0.22f, lipHeight, sheenSpeed);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            go.AddComponent<TactileBevelButton>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            float w = aMax.x - aMin.x;
            float iconMaxX = w < 0.30f ? 0.30f : w < 0.55f ? 0.23f : 0.165f;
            float textMinX = iconMaxX + 0.02f;
            float textMaxX = w < 0.55f ? 0.94f : 0.90f;

            CreateUtilityIconImage("BtnIcon", go.transform, iconKind, iconTint, new Vector2(0.06f, 0.22f), new Vector2(iconMaxX, 0.78f));
            PopulateButtonTexts(go.transform, title, subtitle, fg, fontSize, textMinX, textMaxX);
            return btn;
        }

        /// <summary>
        /// Anchored 3D Art Icon + Text Tactile Button with zero manual leading-space hacks.
        /// </summary>
        private Button CreateIconTactileButton(
            string name,
            Transform parent,
            string title,
            string subtitle,
            Vector2 aMin,
            Vector2 aMax,
            Color topCol,
            Color botCol,
            Color lipOrBorderCol,
            Color fg,
            float fontSize,
            float lipHeight,
            float sheenSpeed,
            string artRelPath,
            Action onClick)
        {
            var go = CreateStudioCard(name, parent, aMin, aMax, topCol, botCol, lipOrBorderCol, 0.22f, lipHeight, sheenSpeed);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            go.AddComponent<TactileBevelButton>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            float w = aMax.x - aMin.x;
            float iconMaxX = w < 0.55f ? 0.245f : 0.175f;
            float textMinX = iconMaxX + 0.015f;
            float textMaxX = w < 0.55f ? 0.95f : 0.90f;

            CreateArtImage("BtnArtIcon", go.transform, artRelPath, new Vector2(0.055f, 0.16f), new Vector2(iconMaxX, 0.84f));
            PopulateButtonTexts(go.transform, title, subtitle, fg, fontSize, textMinX, textMaxX);
            return btn;
        }

        private void PopulateButtonTexts(Transform btnRoot, string title, string subtitle, Color fg, float fontSize, float textMinX, float textMaxX)
        {
            if (string.IsNullOrEmpty(subtitle))
            {
                var lbl = CreateText("Label", btnRoot, title, _fontDisplay, fontSize, fg, TextAlignmentOptions.Center, new Vector2(textMinX, 0.10f), new Vector2(textMaxX, 0.92f));
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = Mathf.Max(14f, fontSize * 0.68f);
                lbl.fontSizeMax = fontSize;
            }
            else
            {
                var t = CreateText("Title", btnRoot, title, _fontDisplay, fontSize, fg, TextAlignmentOptions.Center, new Vector2(textMinX, 0.44f), new Vector2(textMaxX, 0.92f));
                t.enableAutoSizing = true;
                t.fontSizeMin = Mathf.Max(16f, fontSize * 0.72f);
                t.fontSizeMax = fontSize;
                float subSize = Mathf.Max(15f, fontSize * 0.46f);
                var s = CreateText("Sub", btnRoot, subtitle, _fontMono, subSize, new Color(fg.r, fg.g, fg.b, 0.90f), TextAlignmentOptions.Center, new Vector2(textMinX, 0.10f), new Vector2(textMaxX, 0.46f));
                s.enableAutoSizing = true;
                s.fontSizeMin = 12f;
                s.fontSizeMax = subSize;
            }
        }

        private TMP_InputField CreateInputField(string name, Transform parent, string placeholder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var hitImg = go.GetComponent<Image>();
            hitImg.color = new Color(0f, 0f, 0f, 0f);
            hitImg.raycastTarget = true;

            var textArea = CreateRect("TextArea", go.transform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), Vector2.zero, Vector2.zero);
            textArea.gameObject.AddComponent<RectMask2D>();
            var ph = CreateText("Placeholder", textArea, placeholder, _fontMono, 30, new Color(ColInkMuted.r, ColInkMuted.g, ColInkMuted.b, 0.42f), TextAlignmentOptions.Left, Vector2.zero, Vector2.one);
            var txt = CreateText("Text", textArea, "", _fontMono, 34, ColGold, TextAlignmentOptions.Left, Vector2.zero, Vector2.one);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 20f;
            txt.fontSizeMax = 34f;

            var inp = go.GetComponent<TMP_InputField>();
            inp.targetGraphic = hitImg;
            inp.textViewport = textArea;
            inp.textComponent = txt;
            inp.placeholder = ph;
            inp.caretColor = ColGold;
            inp.customCaretColor = true;
            inp.selectionColor = new Color(ColGold.r, ColGold.g, ColGold.b, 0.28f);
            inp.lineType = TMP_InputField.LineType.SingleLine;
            inp.contentType = TMP_InputField.ContentType.Custom;
            inp.inputType = TMP_InputField.InputType.Standard;
            inp.characterValidation = TMP_InputField.CharacterValidation.None;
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

            // Sculpted Royal Navy & Champion Gold Arcade Slider Frame around Brushed-Steel Rail
            var railBezel = CreateStudioCard("RoyalRailBezel", go.transform, new Vector2(-0.015f, 0.06f), new Vector2(1.015f, 0.94f), ColCardWarmTop, ColBgDeep, ColBorderBrass, 0.48f, 0.08f);
            railBezel.GetComponent<Image>().raycastTarget = false;

            // Brushed-Steel Metallic Carrom Pool Slider Rail
            var trackGo = new GameObject("BrushedMetallicTrack", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(go.transform, false);
            var trt = trackGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.01f, 0.16f);
            trt.anchorMax = new Vector2(0.99f, 0.84f);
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
