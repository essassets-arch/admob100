using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Emperor.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emperor.BlockGridZen
{
    [Serializable]
    public class ThemeTrialEntry
    {
        public string themeId;
        public string expiresUtcIso;
    }

    [Serializable]
    public class BlockGridProfileSave
    {
        public int sagaLevel = 1;
        public int bestEndlessScore = 0;
        public int bestBlitzScore = 0;
        public int totalLinesCleared = 0;
        public int totalStonesCleared = 0;
        public int totalGemsCollected = 0;
        public int totalBoardClears = 0;
        public int totalMultiCombos = 0;
        public int gamesCompleted = 0;
        public int rotateCharges = 2;
        public int blastCharges = 2;
        public int swapCharges = 2;
        public int[] levelStars = new int[25];
        public List<string> completedDailyDates = new List<string>();
        public List<string> claimedTrophyIds = new List<string>();
        public List<ThemeTrialEntry> activeThemeTrials = new List<ThemeTrialEntry>();
        public string deviceKey = "";
        public string retentionJson = "";
        public EssDailyHooksSaveData dailyHooks = new EssDailyHooksSaveData();
    }

    /// <summary>
    /// Flagship Apple Arcade Kyoto Tactile Craft Studio runtime for Block Grid Zen v1.1.0 (#011).
    /// - 4-Tab Navigation Architecture (HOME / JOURNEY / DAILY / STUDIO) with safe-area AdMob Banner dock.
    /// - 5-Chapter / 25-Level Multi-Objective Journey (Score, Cracked Stones, Golden Amber Gems, Combos, Grandmaster) + 1-3 Stars.
    /// - Daily Zen Calendar Puzzle + Visual 7-Day Streak Strip + Interactive Spinning Lucky Wheel + 3h Coin Bucket.
    /// - 3 Play Modes (Zen Journey, Endless Zen, Zen Blitz 90s) + 3 In-Game Power-Ups (Rotate, Blast 3x3, Swap) + 1x Revive.
    /// - 6 Sculpted Material Themes with 24H Free Trials + 8-Trophy Mastery Shelf + Live AWS Super Admin & UX-Safe AdMob.
    /// </summary>
    public class BlockGridZenApp : MonoBehaviour
    {
        private const int GridSize = 9;
        private const float CellSize = 86f;
        private const float CellGap = 6f;
        private const float DragFingerLiftPx = 152f;
        private const float BlitzDurationSec = 90f;

        private enum GameMode
        {
            SoloSaga = 0,
            EndlessZen = 1,
            DailyPuzzle = 2,
            ZenBlitz = 3
        }

        private enum HubTab
        {
            Home = 0,
            Journey = 1,
            Daily = 2,
            Studio = 3
        }

        private enum BoosterKind
        {
            Rotate = 0,
            Blast3x3 = 1,
            Swap = 2
        }

        private struct TrophyDef
        {
            public string Id;
            public string Title;
            public string Desc;
            public int Goal;
            public int RewardCoins;
            public Func<BlockGridZenApp, int> ProgressGetter;
        }

        private static readonly TrophyDef[] Trophies =
        {
            new TrophyDef { Id = "first_harmony", Title = "First Harmony", Desc = "Clear 15 total lines or 3x3 grids", Goal = 15, RewardCoins = 80, ProgressGetter = a => a._profile.totalLinesCleared },
            new TrophyDef { Id = "stone_breaker", Title = "Stone Breaker", Desc = "Shatter 12 cracked stones", Goal = 12, RewardCoins = 120, ProgressGetter = a => a._profile.totalStonesCleared },
            new TrophyDef { Id = "amber_hunter", Title = "Amber Hunter", Desc = "Collect 12 golden amber gems", Goal = 12, RewardCoins = 140, ProgressGetter = a => a._profile.totalGemsCollected },
            new TrophyDef { Id = "combo_virtuoso", Title = "Combo Virtuoso", Desc = "Land 10 multi-line Zen combos", Goal = 10, RewardCoins = 130, ProgressGetter = a => a._profile.totalMultiCombos },
            new TrophyDef { Id = "board_purist", Title = "Board Purist", Desc = "Achieve a full Board Clear", Goal = 1, RewardCoins = 200, ProgressGetter = a => a._profile.totalBoardClears },
            new TrophyDef { Id = "blitz_master", Title = "Blitz Runner", Desc = "Score 800+ in Zen Blitz 90s", Goal = 800, RewardCoins = 150, ProgressGetter = a => a._profile.bestBlitzScore },
            new TrophyDef { Id = "star_collector", Title = "Star Collector", Desc = "Earn 25 stars in Zen Journey", Goal = 25, RewardCoins = 180, ProgressGetter = a => a.GetTotalJourneyStars() },
            new TrophyDef { Id = "artisan_collector", Title = "Artisan Collector", Desc = "Own 3 studio tile materials", Goal = 3, RewardCoins = 220, ProgressGetter = a => a._retention != null ? a._retention.Data.unlockedCosmeticIds.Count : 1 }
        };

        // Core Systems
        private BlockGridProfileSave _profile;
        private RetentionManager _retention;
        private EssDailyHooksController _dailyHooks;
        private BlockGridEngine _engine;
        private AdMobManager _adMob;
        private EssPlatformCoreClient _coreClient;
        private BlockGridMandatoryUpdateController _mandatoryUpdate;
        private BlockGridSoundStudio _sound;
        private BlockGridSafeAreaFitter _safeAreaFitter;

        // Active Session State
        private HubTab _activeTab = HubTab.Home;
        private GameMode _activeMode = GameMode.SoloSaga;
        private int _activeJourneyLevel = 1;
        private string _activeDailyDateKey = "";
        private float _blitzTimeRemaining = BlitzDurationSec;
        private readonly BlockPiece[] _trayPieces = new BlockPiece[3];
        private int _trayDealCounter;
        private int _sessionCoinsEarned;
        private bool _roundEnded;
        private bool _reviveUsedThisRun;
        private bool _doubledResultCoins;
        private bool _blastTargetingArmed;
        private BoosterKind _pendingRefillBooster;
        private int _resetConfirmStep;
        private float _resetConfirmExpiry;
        private bool _inGameplay;

        // Fonts & Visual Resources
        private TMP_FontAsset _fontDisplay;
        private TMP_FontAsset _fontUi;
        private TMP_FontAsset _fontMono;
        private Sprite _bgAtelier;
        private Sprite _roundedSprite;
        private Sprite _circleSprite;
        private readonly Dictionary<string, Sprite> _tileSprites = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite> _iconSprites = new Dictionary<string, Sprite>();

        // Root Canvas & Major Containers
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private GameObject _hubScreen;
        private GameObject _gameplayScreen;
        private readonly GameObject[] _tabViews = new GameObject[4];
        private readonly BlockGridCardSurface[] _navSurfaces = new BlockGridCardSurface[4];
        private readonly Image[] _navIcons = new Image[4];
        private readonly TMP_Text[] _navLabels = new TMP_Text[4];
        private GameObject _navDailyDot;
        private GameObject _navStudioDot;

        // Hub Persistent Header Refs
        private TMP_Text _headerRankText;
        private TMP_Text _headerStarsText;
        private TMP_Text _headerCoinsText;

        // HOME Tab Refs
        private TMP_Text _homeChapterBadgeText;
        private TMP_Text _homeHeroSubText;
        private TMP_Text _homeBestScoreText;
        private TMP_Text _homeStreakText;
        private TMP_Text _homeTrophiesText;
        private TMP_Text _homeDailyStatusText;
        private readonly List<Image> _homeMosaicTiles = new List<Image>();
        private BlockGridCardSurface _homeMosaicFrame;

        // JOURNEY / DAILY / STUDIO Dynamic Roots
        private Transform _journeyContentRoot;
        private Transform _dailyCalendarGridRoot;
        private TMP_Text _dailyPuzzleSubText;
        private TMP_Text _dailyPuzzleBtnText;
        private TMP_Text _dailyMonthProgressText;
        private Image _dailyMonthProgressFill;
        private readonly BlockGridCardSurface[] _streakDayCards = new BlockGridCardSurface[7];
        private readonly TMP_Text[] _streakDayLabels = new TMP_Text[7];
        private TMP_Text _dailyStreakHeaderText;
        private Button _dailyClaimBtn;
        private TMP_Text _dailyClaimBtnText;
        private Button _dailyDoubleAdBtn;
        private BlockGridLuckyWheelView _luckyWheelView;
        private TMP_Text _wheelStatusText;
        private Button _wheelSpinBtn;
        private TMP_Text _wheelSpinBtnText;
        private Button _wheelAdSpinBtn;
        private TMP_Text _bucketStatusText;
        private Image _bucketProgressFill;
        private Button _bucketClaimBtn;
        private TMP_Text _bucketClaimBtnText;
        private Button _bucketAdDoubleBtn;
        private Transform _studioThemesRoot;
        private Transform _studioTrophiesRoot;

        // Gameplay HUD & Board Refs
        private TMP_Text _hudModeText;
        private TMP_Text _hudScoreText;
        private TMP_Text _hudGoalLabelText;
        private TMP_Text _hudGoalValueText;
        private TMP_Text _hudComboText;
        private Image _hudProgressFill;
        private BlockGridCardSurface _boardOuterSurface;
        private RectTransform _boardGridRect;
        private readonly Image[,] _cellBgImages = new Image[GridSize, GridSize];
        private readonly Image[,] _cellTileImages = new Image[GridSize, GridSize];
        private readonly Image[,] _cellOverlayImages = new Image[GridSize, GridSize];
        private readonly Image[,] _cellPreviewImages = new Image[GridSize, GridSize];
        private readonly RectTransform[] _trayWellRects = new RectTransform[3];
        private readonly Transform[] _trayPieceHolders = new Transform[3];
        private readonly CanvasGroup[] _trayCanvasGroups = new CanvasGroup[3];
        private RectTransform _dragGhostRoot;
        private readonly List<Image> _dragGhostTiles = new List<Image>();

        // Gameplay 3-Booster Power-Up Dock Refs
        private BlockGridCardSurface _boostBlastSurface;
        private TMP_Text _boostRotateCountText;
        private TMP_Text _boostBlastCountText;
        private TMP_Text _boostSwapCountText;
        private GameObject _blastHintPill;

        // Juice: Combo Banner + Pooled Particle Bursts
        private GameObject _comboBannerObj;
        private CanvasGroup _comboBannerGroup;
        private TMP_Text _comboBannerText;
        private Coroutine _comboBannerRoutine;
        private readonly List<Image> _particlePool = new List<Image>(28);

        // Modals
        private GameObject _modalBackdrop;
        private GameObject _resultModal;
        private Image _resultIconImage;
        private readonly Image[] _resultStarIcons = new Image[3];
        private GameObject _resultStarsRow;
        private TMP_Text _resultTitleText;
        private TMP_Text _resultSubText;
        private TMP_Text _resultStatsText;
        private Button _resultReviveBtn;
        private Button _resultDoubleBtn;
        private TMP_Text _resultDoubleBtnText;
        private Button _resultPrimaryBtn;
        private TMP_Text _resultPrimaryBtnText;

        private GameObject _refillModal;
        private Image _refillIconImage;
        private TMP_Text _refillTitleText;
        private TMP_Text _refillSubText;
        private Button _refillCoinBtn;
        private Button _refillAdBtn;

        private GameObject _settingsModal;
        private TMP_Text _settingsSfxBtnText;
        private TMP_Text _settingsHapticsBtnText;
        private TMP_Text _settingsResetBtnText;
        private BlockGridCardSurface _settingsResetSurface;

        private GameObject _mandatoryUpdateBackdrop;
        private GameObject _mandatoryUpdateModal;
        private TMP_Text _mandatoryUpdateSubText;

        // Active Drag State
        private int _draggingSlot = -1;
        private int _hoverRow = -1;
        private int _hoverCol = -1;
        private bool _hoverValid;
        private readonly HashSet<int> _previewClearCells = new HashSet<int>();

        private string SavePath => Path.Combine(Application.persistentDataPath, "blockgrid_zen_profile_v2.json");
        private string LegacySavePath => Path.Combine(Application.persistentDataPath, "blockgrid_zen_profile_v1.json");

        // Palette Constants (Warm Kyoto Hinoki & Porcelain Atelier)
        private static readonly Color ColInkDark = new Color(0.075f, 0.114f, 0.180f, 1f);
        private static readonly Color ColInkSub = new Color(0.376f, 0.431f, 0.502f, 1f);
        private static readonly Color ColEmeraldTop = new Color(0.118f, 0.678f, 0.400f, 1f);
        private static readonly Color ColEmeraldBot = new Color(0.055f, 0.494f, 0.282f, 1f);
        private static readonly Color ColGoldTop = new Color(0.961f, 0.663f, 0.110f, 1f);
        private static readonly Color ColGoldBot = new Color(0.835f, 0.486f, 0.035f, 1f);
        private static readonly Color ColCobaltTop = new Color(0.200f, 0.510f, 0.945f, 1f);
        private static readonly Color ColCobaltBot = new Color(0.114f, 0.369f, 0.780f, 1f);
        private static readonly Color ColCardBorder = new Color(0.835f, 0.792f, 0.718f, 1f);

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            _sound = gameObject.GetComponent<BlockGridSoundStudio>();
            if (_sound == null) _sound = gameObject.AddComponent<BlockGridSoundStudio>();

            InitAdMobAndSuperAdmin();
            InitMandatoryUpdateGate();
            LoadResources();
            LoadProfile();
            BuildCanvasUi();
            ShowHubTab(HubTab.Home);
            if (_mandatoryUpdate != null && _mandatoryUpdate.IsMandatoryUpdateRequired)
            {
                ShowMandatoryUpdatePopup(_mandatoryUpdate.RequiredVersionLabel);
            }
        }

        private void Start()
        {
            _coreClient?.TrackTelemetryEvent(BlockGridBuildConfig.PlatformGameId, "SESSION_START", _profile.deviceKey, "IN");
            string qaDir = ParseCommandLineArg("-qaCaptureDir=");
            if (!string.IsNullOrEmpty(qaDir))
            {
                StartCoroutine(RunAutomatedQaCaptureRoutine(qaDir));
            }
        }

        private void OnDestroy()
        {
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) return;
            UpdateScreenWakeLock();
            if (_mandatoryUpdate != null)
            {
                if (_mandatoryUpdate.IsMandatoryUpdateRequired)
                {
                    ShowMandatoryUpdatePopup(_mandatoryUpdate.RequiredVersionLabel);
                }
                _mandatoryUpdate.CheckForMandatoryUpdate(force: _mandatoryUpdate.IsMandatoryUpdateRequired);
            }
            // 4-hour cooldown App Open Ad strictly on non-gameplay return (never interrupts active play or mandatory update!)
            if (!_inGameplay && !IsAnyModalOpen())
            {
                _adMob?.TryShowAppOpen("app_open_resume");
            }
        }

        private void Update()
        {
            if (_mandatoryUpdate != null && _mandatoryUpdate.IsMandatoryUpdateRequired)
            {
                // Keep mandatory update popup strictly locked; ignore Android hardware Back so old version cannot be used.
                if (_mandatoryUpdateModal != null && !_mandatoryUpdateModal.activeSelf)
                {
                    ShowMandatoryUpdatePopup(_mandatoryUpdate.RequiredVersionLabel);
                }
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    _sound?.PlayWoodReject();
                }
                return;
            }

            if (_resetConfirmStep > 0 && Time.unscaledTime > _resetConfirmExpiry)
            {
                _resetConfirmStep = 0;
                RefreshSettingsModalUi();
            }

            if (_inGameplay && _activeMode == GameMode.ZenBlitz && !_roundEnded && !IsAnyModalOpen())
            {
                _blitzTimeRemaining -= Time.deltaTime;
                if (_blitzTimeRemaining <= 0f)
                {
                    _blitzTimeRemaining = 0f;
                    RefreshGameplayHud();
                    HandleBlitzTimeUp();
                }
                else if (Time.frameCount % 6 == 0)
                {
                    RefreshGameplayHud();
                }
            }

            if (!_inGameplay && _activeTab == HubTab.Daily && Time.frameCount % 30 == 0)
            {
                RefreshDailyTabUi();
            }
        }

        private void InitAdMobAndSuperAdmin()
        {
            _coreClient = FindFirstObjectByType<EssPlatformCoreClient>();
            if (_coreClient == null)
            {
                var coreGo = new GameObject("EssPlatformCoreRuntime", typeof(EssPlatformCoreClient));
                _coreClient = coreGo.GetComponent<EssPlatformCoreClient>();
            }

            _adMob = FindFirstObjectByType<AdMobManager>();
            if (_adMob == null)
            {
                var adGo = new GameObject("AdMobManager");
                _adMob = adGo.AddComponent<AdMobManager>();
            }

            _adMob.ConfigureProductionUnitIds(
                BlockGridBuildConfig.AndroidBannerUnitId,
                BlockGridBuildConfig.AndroidInterstitialUnitId,
                BlockGridBuildConfig.AndroidRewardedUnitId,
                BlockGridBuildConfig.AndroidAppOpenUnitId
            );
            _adMob.ConfigureUnityAdsFallback(
                BlockGridBuildConfig.AndroidUnityAdsGameId,
                BlockGridBuildConfig.AndroidUnityAdsBannerPlacement,
                BlockGridBuildConfig.AndroidUnityAdsInterstitialPlacement,
                BlockGridBuildConfig.AndroidUnityAdsRewardedPlacement
            );
            _adMob.SetAllowBottomBannerInGameplay(false);
            _adMob.SetMasterAdsEnabled(BlockGridBuildConfig.AdsEnabledInRelease);
            _adMob.OnBannerHeightPxChanged += HandleBannerHeightChanged;
            _adMob.OnAdTelemetryEvent += (evType, fmt) =>
            {
                _coreClient?.TrackTelemetryEvent(BlockGridBuildConfig.PlatformGameId, evType, _profile?.deviceKey, "IN", $"{{\"format\":\"{fmt}\"}}");
            };
            if (BlockGridBuildConfig.AdsEnabledInRelease)
            {
                _adMob.InitializeConsentAndPreload();
            }

            // Connect live to ONE AWS Master Super Admin (works 100% offline gracefully if unreachable)
            _coreClient.FetchGameBootstrap(BlockGridBuildConfig.PlatformGameId, (boot, _) =>
            {
                if (boot != null && boot.remoteConfig != null && boot.remoteConfig.minSupportedVersionCode > BlockGridBuildConfig.CurrentAndroidVersionCode)
                {
                    _mandatoryUpdate?.NotifyServerUpdateRequired(boot.remoteConfig.minSupportedVersionCode);
                }
                if (boot != null && boot.admob != null && BlockGridBuildConfig.AdsEnabledInRelease && (!boot.admob.enabled || boot.bibleVersion >= 2))
                {
                    _adMob?.ApplyRemotePolicy(boot.admob);
                }
            });
        }

        private void InitMandatoryUpdateGate()
        {
            _mandatoryUpdate = FindFirstObjectByType<BlockGridMandatoryUpdateController>();
            if (_mandatoryUpdate == null)
            {
                var updGo = new GameObject(BlockGridMandatoryUpdateController.DefaultGameObjectName);
                DontDestroyOnLoad(updGo);
                _mandatoryUpdate = updGo.AddComponent<BlockGridMandatoryUpdateController>();
            }
            _mandatoryUpdate.OnMandatoryUpdateRequired -= ShowMandatoryUpdatePopup;
            _mandatoryUpdate.OnMandatoryUpdateRequired += ShowMandatoryUpdatePopup;
        }

        private void HandleBannerHeightChanged(int bannerPx)
        {
            float density = Screen.dpi > 0f ? (Screen.dpi / 160f) : 2.5f;
            int liftPx = bannerPx > 0 ? Mathf.Max(bannerPx, Mathf.RoundToInt(58f * density)) + Mathf.RoundToInt(8f * density) : 0;
            _safeAreaFitter?.SetExtraBottomPx(_inGameplay ? 0 : liftPx);
        }

        private void UpdateScreenWakeLock()
        {
            Screen.sleepTimeout = _inGameplay ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }

        // =========================================================================
        // RESOURCES & PERSISTENCE
        // =========================================================================

        private void LoadResources()
        {
            _fontDisplay = Resources.Load<TMP_FontAsset>("Fonts/Outfit-Black SDF");
            _fontUi = Resources.Load<TMP_FontAsset>("Fonts/PlusJakartaSans-Bold SDF");
            _fontMono = Resources.Load<TMP_FontAsset>("Fonts/JetBrainsMono-Bold SDF");
            if (_fontUi == null) _fontUi = _fontDisplay;
            if (_fontMono == null) _fontMono = _fontUi;

            _bgAtelier = LoadSpriteDirect("Art/bg_zen_atelier");
            _roundedSprite = Resources.Load<Sprite>("Art/UI/RoundedCard");
            _circleSprite = Resources.Load<Sprite>("Art/UI/CircleDot");

            LoadSpriteInto(_tileSprites, "hinoki_alabaster", "Art/Tiles/Tile_Hinoki");
            LoadSpriteInto(_tileSprites, "kyoto_jade", "Art/Tiles/Tile_KyotoJade");
            LoadSpriteInto(_tileSprites, "gold_kintsugi", "Art/Tiles/Tile_GoldKintsugi");
            LoadSpriteInto(_tileSprites, "obsidian_gem", "Art/Tiles/Tile_ObsidianGem");
            LoadSpriteInto(_tileSprites, "sakura_porcelain", "Art/Tiles/Tile_SakuraPorcelain");
            LoadSpriteInto(_tileSprites, "walnut_brass", "Art/Tiles/Tile_WalnutBrass");
            LoadSpriteInto(_tileSprites, "cracked_stone", "Art/Tiles/Tile_CrackedStone");

            LoadSpriteInto(_iconSprites, "coin", "Art/Icons/icon_coin_gold");
            LoadSpriteInto(_iconSprites, "trophy", "Art/Icons/icon_trophy_arena");
            LoadSpriteInto(_iconSprites, "flame", "Art/Icons/icon_flame_aura");
            LoadSpriteInto(_iconSprites, "gift", "Art/Icons/icon_daily_gift");
            LoadSpriteInto(_iconSprites, "spinner", "Art/Icons/icon_lucky_spinner");
            LoadSpriteInto(_iconSprites, "bucket", "Art/Icons/icon_coin_bucket");
            LoadSpriteInto(_iconSprites, "crown", "Art/Icons/icon_crown_kintsugi");
            LoadSpriteInto(_iconSprites, "chest", "Art/Icons/icon_chest_bronze");
            LoadSpriteInto(_iconSprites, "key", "Art/Icons/icon_golden_key");
            LoadSpriteInto(_iconSprites, "gem_amber", "Art/Icons/icon_gem_amber");
            LoadSpriteInto(_iconSprites, "boost_rotate", "Art/Icons/icon_boost_rotate");
            LoadSpriteInto(_iconSprites, "boost_blast", "Art/Icons/icon_boost_blast");
            LoadSpriteInto(_iconSprites, "boost_swap", "Art/Icons/icon_boost_swap");
        }

        private static Sprite LoadSpriteDirect(string resourcePath)
        {
            Sprite s = Resources.Load<Sprite>(resourcePath);
            if (s != null) return s;
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            return tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f) : null;
        }

        private static void LoadSpriteInto(Dictionary<string, Sprite> map, string key, string resourcePath)
        {
            Sprite s = LoadSpriteDirect(resourcePath);
            if (s != null) map[key] = s;
        }

        private void LoadProfile()
        {
            _profile = new BlockGridProfileSave();
            string sourcePath = File.Exists(SavePath) ? SavePath : (File.Exists(LegacySavePath) ? LegacySavePath : null);
            if (!string.IsNullOrEmpty(sourcePath))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<BlockGridProfileSave>(File.ReadAllText(sourcePath));
                    if (loaded != null) _profile = loaded;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[BlockGridZen] Profile load fallback: {ex.Message}");
                }
            }

            if (_profile.levelStars == null || _profile.levelStars.Length < 25)
            {
                var resized = new int[25];
                if (_profile.levelStars != null) Array.Copy(_profile.levelStars, resized, Math.Min(_profile.levelStars.Length, 25));
                _profile.levelStars = resized;
            }
            if (_profile.completedDailyDates == null) _profile.completedDailyDates = new List<string>();
            if (_profile.claimedTrophyIds == null) _profile.claimedTrophyIds = new List<string>();
            if (_profile.activeThemeTrials == null) _profile.activeThemeTrials = new List<ThemeTrialEntry>();
            if (string.IsNullOrEmpty(_profile.deviceKey))
            {
                _profile.deviceKey = "bgz-" + Guid.NewGuid().ToString("N").Substring(0, 14);
                _coreClient?.TrackTelemetryEvent(BlockGridBuildConfig.PlatformGameId, "APP_INSTALL", _profile.deviceKey, "IN");
            }
            if (_profile.sagaLevel < 1) _profile.sagaLevel = 1;
            if (_profile.sagaLevel > 25) _profile.sagaLevel = 25;

            _retention = new RetentionManager(BlockGridBuildConfig.GameId, "hinoki_alabaster", DateTime.Now);
            if (!string.IsNullOrEmpty(_profile.retentionJson))
            {
                try { _retention.LoadFromJson(_profile.retentionJson, DateTime.Now); }
                catch { /* keep fresh */ }
            }
            if (!_retention.Data.unlockedCosmeticIds.Contains("hinoki_alabaster"))
                _retention.Data.unlockedCosmeticIds.Add("hinoki_alabaster");

            // Check if equipped theme was an expired 24H trial
            if (!IsThemeOwnedOrTrialActive(_retention.Data.equippedThemeId))
            {
                _retention.Data.equippedThemeId = "hinoki_alabaster";
            }

            _dailyHooks = new EssDailyHooksController(_profile.dailyHooks, DateTime.UtcNow);
            SaveProfile();
        }

        private void SaveProfile()
        {
            try
            {
                _profile.retentionJson = _retention.ToJson();
                _profile.dailyHooks = _dailyHooks.State;
                File.WriteAllText(SavePath, JsonUtility.ToJson(_profile, true));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BlockGridZen] Save skipped: {ex.Message}");
            }
        }

        private bool IsThemeTrialActive(string themeId, out int hoursLeft)
        {
            hoursLeft = 0;
            if (_profile?.activeThemeTrials == null) return false;
            DateTime now = DateTime.UtcNow;
            for (int i = 0; i < _profile.activeThemeTrials.Count; i++)
            {
                var entry = _profile.activeThemeTrials[i];
                if (entry != null && entry.themeId == themeId && DateTime.TryParse(entry.expiresUtcIso, out DateTime exp) && exp.ToUniversalTime() > now)
                {
                    hoursLeft = Mathf.Max(1, Mathf.CeilToInt((float)(exp.ToUniversalTime() - now).TotalHours));
                    return true;
                }
            }
            return false;
        }

        private bool IsThemeOwnedOrTrialActive(string themeId)
        {
            if (string.IsNullOrEmpty(themeId)) return false;
            if (_retention != null && _retention.Data.unlockedCosmeticIds.Contains(themeId)) return true;
            return IsThemeTrialActive(themeId, out _);
        }

        private void Activate24HourThemeTrial(string themeId)
        {
            string iso = DateTime.UtcNow.AddHours(24).ToString("o");
            bool updated = false;
            for (int i = 0; i < _profile.activeThemeTrials.Count; i++)
            {
                if (_profile.activeThemeTrials[i].themeId == themeId)
                {
                    _profile.activeThemeTrials[i].expiresUtcIso = iso;
                    updated = true;
                    break;
                }
            }
            if (!updated) _profile.activeThemeTrials.Add(new ThemeTrialEntry { themeId = themeId, expiresUtcIso = iso });
            _retention.Data.equippedThemeId = themeId;
            SaveProfile();
            ApplyActiveThemeVisuals();
            RefreshAllHubViews();
        }

        private ZenThemeSpec GetActiveTheme() => ZenThemeCatalog.FindById(_retention.Data.equippedThemeId);

        private Sprite GetTileSprite(string themeId)
        {
            if (_tileSprites.TryGetValue(themeId, out var sprite)) return sprite;
            return _tileSprites.TryGetValue("hinoki_alabaster", out var fb) ? fb : _roundedSprite;
        }

        public int GetTotalJourneyStars()
        {
            int sum = 0;
            if (_profile?.levelStars == null) return 0;
            for (int i = 0; i < _profile.levelStars.Length; i++) sum += Mathf.Clamp(_profile.levelStars[i], 0, 3);
            return sum;
        }

        private int GetClaimableTrophyCount()
        {
            int count = 0;
            for (int i = 0; i < Trophies.Length; i++)
            {
                if (!_profile.claimedTrophyIds.Contains(Trophies[i].Id) && Trophies[i].ProgressGetter(this) >= Trophies[i].Goal)
                    count++;
            }
            return count;
        }

        private string GetTodayDateKey() => DateTime.Now.ToString("yyyy-MM-dd");

        private int GetCompletedDaysThisMonth()
        {
            string prefix = DateTime.Now.ToString("yyyy-MM-");
            int cnt = 0;
            for (int i = 0; i < _profile.completedDailyDates.Count; i++)
            {
                if (_profile.completedDailyDates[i].StartsWith(prefix, StringComparison.Ordinal)) cnt++;
            }
            return cnt;
        }

        // =========================================================================
        // CANVAS & 4-TAB ARCHITECTURE CONSTRUCTION
        // =========================================================================

        private void BuildCanvasUi()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.955f, 0.935f, 0.898f, 1f);
            cam.orthographic = true;

            var canvasGo = new GameObject("BlockGridCanvas");
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // Full-bleed architectural Kyoto Hinoki & Shoji Atelier Backdrop
            var bgGo = CreateUiObject("Backdrop", canvasGo.transform);
            StretchFull(bgGo);
            var bgImg = bgGo.AddComponent<Image>();
            if (_bgAtelier != null)
            {
                bgImg.sprite = _bgAtelier;
                bgImg.preserveAspect = false;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.color = new Color(0.955f, 0.935f, 0.898f, 1f);
            }
            bgImg.raycastTarget = false;

            var safeGo = CreateUiObject("SafeAreaRoot", canvasGo.transform);
            StretchFull(safeGo);
            _safeAreaFitter = safeGo.AddComponent<BlockGridSafeAreaFitter>();
            _safeRoot = safeGo.GetComponent<RectTransform>();

            BuildHubShell();
            BuildGameplayScreen();
            BuildModals();
        }

        private void BuildHubShell()
        {
            _hubScreen = CreateUiObject("HubScreen", _safeRoot);
            StretchFull(_hubScreen);

            // 1. Persistent Studio Top Bar (Max 2 header clusters: Left = Chapter/Stars, Right = Coins + Gear)
            var topBar = CreateUiObject("HubTopBar", _hubScreen.transform);
            var topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = new Vector2(0f, -20f);
            topRt.sizeDelta = new Vector2(-72f, 92f);

            // Left: Chapter Rank & Stars Pill
            var rankPill = CreateCard("RankPill", topBar.transform,
                new Color(0.106f, 0.369f, 0.220f, 1f), new Color(0.068f, 0.260f, 0.155f, 1f),
                new Color(0.22f, 0.54f, 0.35f, 0.65f), 0.46f, 0.012f, 0.07f, 0.14f);
            var rRt = rankPill.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 0.5f); rRt.anchorMax = new Vector2(0f, 0.5f);
            rRt.pivot = new Vector2(0f, 0.5f);
            rRt.sizeDelta = new Vector2(438f, 74f);
            rRt.anchoredPosition = Vector2.zero;

            var starIcoGo = CreateUiObject("StarIco", rankPill.transform);
            AnchorBox(starIcoGo, 0f, 0.5f, 0f, 0.5f, 40f, 0f, 34f, 34f);
            var starIcoImg = starIcoGo.AddComponent<Image>();
            starIcoImg.sprite = BlockGridUtilityIcons.Get(BlockGridIconKind.StarFilled);
            starIcoImg.color = new Color(1f, 0.82f, 0.28f, 1f);
            starIcoImg.raycastTarget = false;

            _headerStarsText = CreateTmp("StarsVal", rankPill.transform, "0/75", _fontMono, 24f, new Color(1f, 0.87f, 0.42f, 1f), TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(_headerStarsText.gameObject, 0f, 0.5f, 0f, 0.5f, 114f, 0f, 100f, 42f);

            _headerRankText = CreateTmp("RankLbl", rankPill.transform, "KYOTO GROVE", _fontUi, 21f, Color.white, TextAlignmentOptions.MidlineRight, false);
            AnchorBox(_headerRankText.gameObject, 1f, 0.5f, 1f, 0.5f, -142f, 0f, 244f, 42f);

            // Right: Settings Gear Icon Button
            var gearBtn = CreateTactileButton("SettingsGearBtn", topBar.transform,
                Color.white, new Color(0.94f, 0.92f, 0.88f, 1f), ColCardBorder, 0.38f, 0.11f, OpenSettingsModal);
            var gRt = gearBtn.GetComponent<RectTransform>();
            gRt.anchorMin = new Vector2(1f, 0.5f); gRt.anchorMax = new Vector2(1f, 0.5f);
            gRt.pivot = new Vector2(1f, 0.5f);
            gRt.sizeDelta = new Vector2(74f, 74f);
            gRt.anchoredPosition = Vector2.zero;
            var gearIcoGo = CreateUiObject("GearIco", gearBtn.transform);
            AnchorBox(gearIcoGo, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 2f, 38f, 38f);
            var gearImg = gearIcoGo.AddComponent<Image>();
            gearImg.sprite = BlockGridUtilityIcons.Get(BlockGridIconKind.Gear);
            gearImg.color = ColInkDark;
            gearImg.raycastTarget = false;

            // Right: Coin Pill beside Gear
            var coinPill = CreateCard("CoinPill", topBar.transform,
                Color.white, new Color(0.96f, 0.94f, 0.89f, 1f), new Color(0.86f, 0.78f, 0.62f, 1f),
                0.46f, 0.014f, 0.07f, 0.14f);
            var cpRt = coinPill.GetComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(1f, 0.5f); cpRt.anchorMax = new Vector2(1f, 0.5f);
            cpRt.pivot = new Vector2(1f, 0.5f);
            cpRt.sizeDelta = new Vector2(218f, 74f);
            cpRt.anchoredPosition = new Vector2(-88f, 0f);
            CreateIcon("CoinIco", coinPill.transform, "coin", new Vector2(48f, 48f), new Vector2(-66f, 0f));
            _headerCoinsText = CreateTmp("CoinsVal", coinPill.transform, "0", _fontMono, 28f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(_headerCoinsText.gameObject, 0.5f, 0.5f, 0.5f, 0.5f, 30f, 0f, 128f, 48f);

            // 2. Tab Content Viewport (cleanly framed between TopBar and BottomNavBar)
            var viewport = CreateUiObject("TabViewport", _hubScreen.transform);
            var vRt = viewport.GetComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero; vRt.anchorMax = Vector2.one;
            vRt.offsetMin = new Vector2(0f, 146f);
            vRt.offsetMax = new Vector2(0f, -124f);

            BuildHomeTab(viewport.transform);
            BuildJourneyTab(viewport.transform);
            BuildDailyTab(viewport.transform);
            BuildStudioTab(viewport.transform);

            // 3. Persistent 4-Tab Bottom Navigation Bar
            BuildBottomNavBar(_hubScreen.transform);
        }

        private void BuildBottomNavBar(Transform parent)
        {
            var navBar = CreateCard("BottomNavBar", parent,
                new Color(1f, 0.995f, 0.985f, 0.98f), new Color(0.955f, 0.942f, 0.912f, 0.99f),
                ColCardBorder, 0.24f, 0.012f, 0.04f, 0.12f);
            var nRt = navBar.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0f, 0f); nRt.anchorMax = new Vector2(1f, 0f);
            nRt.pivot = new Vector2(0.5f, 0f);
            nRt.anchoredPosition = new Vector2(0f, 16f);
            nRt.sizeDelta = new Vector2(-48f, 118f);

            var hlg = navBar.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 10, 10);
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            string[] names = { "HOME", "JOURNEY", "DAILY", "STUDIO" };
            BlockGridIconKind[] icons = { BlockGridIconKind.Home, BlockGridIconKind.Journey, BlockGridIconKind.Calendar, BlockGridIconKind.Studio };

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var tabGo = CreateCard($"NavTab_{names[i]}", navBar.transform,
                    Color.clear, Color.clear, Color.clear, 0.28f, 0f, 0f, 0f);
                _navSurfaces[i] = tabGo.GetComponent<BlockGridCardSurface>();
                var btn = tabGo.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { _sound.PlayUiTap(); ShowHubTab((HubTab)idx); });

                var icoGo = CreateUiObject("Ico", tabGo.transform);
                AnchorBox(icoGo, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 15f, 42f, 42f);
                var icoImg = icoGo.AddComponent<Image>();
                icoImg.sprite = BlockGridUtilityIcons.Get(icons[i]);
                icoImg.raycastTarget = false;
                _navIcons[i] = icoImg;

                var lbl = CreateTmp("Lbl", tabGo.transform, names[i], _fontUi, 20f, ColInkSub, TextAlignmentOptions.Center, false);
                AnchorBox(lbl.gameObject, 0f, 0f, 1f, 0f, 0f, 22f, 0f, 30f);
                _navLabels[i] = lbl;

                if (i == 2 || i == 3)
                {
                    var dot = CreateUiObject("RedDot", tabGo.transform);
                    AnchorBox(dot, 1f, 1f, 1f, 1f, -26f, -18f, 18f, 18f);
                    var dImg = dot.AddComponent<Image>();
                    dImg.sprite = _circleSprite;
                    dImg.color = new Color(0.91f, 0.26f, 0.16f, 1f);
                    dImg.raycastTarget = false;
                    if (i == 2) _navDailyDot = dot;
                    else _navStudioDot = dot;
                }
            }
        }

        // -------------------- TAB 0: HOME --------------------

        private void BuildHomeTab(Transform parent)
        {
            var tab = CreateUiObject("HomeTab", parent);
            StretchFull(tab);
            _tabViews[0] = tab;

            var stack = CreateUiObject("HomeStack", tab.transform);
            var srt = stack.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(40f, 14f);
            srt.offsetMax = new Vector2(-40f, -8f);

            var vlg = stack.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 22f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childAlignment = TextAnchor.MiddleCenter;

            // 1. Tactile Kyoto Atelier Showcase Hero Card
            var heroCard = CreateCard("HomeHeroCard", stack.transform,
                new Color(1f, 0.996f, 0.986f, 0.96f), new Color(0.965f, 0.952f, 0.922f, 0.97f),
                ColCardBorder, 0.07f, 0.008f, 0.025f, 0.14f);
            var heroLe = heroCard.AddComponent<LayoutElement>();
            heroLe.preferredHeight = 610f;

            var kicker = CreateTmp("Kicker", heroCard.transform, "KYOTO TACTILE WOODOKU STUDIO", _fontUi, 21f, new Color(0.08f, 0.44f, 0.25f, 1f), TextAlignmentOptions.Center, false);
            AnchorBox(kicker.gameObject, 0f, 1f, 1f, 1f, 0f, -40f, 0f, 34f);

            var title = CreateTmp("Title", heroCard.transform, "Block Grid Zen", _fontDisplay, 64f, ColInkDark, TextAlignmentOptions.Center, false);
            AnchorBox(title.gameObject, 0f, 1f, 1f, 1f, 0f, -104f, 0f, 78f);

            // Sculpted 3x3 Live Material Preview Board
            var mosaicGo = CreateCard("MosaicFrame", heroCard.transform,
                new Color(0.914f, 0.878f, 0.816f, 1f), new Color(0.855f, 0.808f, 0.725f, 1f),
                new Color(0.75f, 0.69f, 0.59f, 1f), 0.10f, 0.014f, 0.04f, 0.08f);
            AnchorBox(mosaicGo, 0.5f, 1f, 0.5f, 1f, 0f, -276f, 246f, 246f);
            _homeMosaicFrame = mosaicGo.GetComponent<BlockGridCardSurface>();
            _homeMosaicTiles.Clear();

            int[] pattern = { 1, 1, 0, 1, 3, 1, 0, 1, 2 }; // Live blocks + Amber Gem center + Cracked Stone preview!
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    var cell = CreateUiObject($"M_{r}_{c}", mosaicGo.transform);
                    AnchorBox(cell, 0.5f, 0.5f, 0.5f, 0.5f, (c - 1) * 74f, (1 - r) * 74f, 66f, 66f);
                    var img = cell.AddComponent<Image>();
                    img.raycastTarget = false;
                    int kind = pattern[r * 3 + c];
                    if (kind == 1)
                    {
                        img.sprite = GetTileSprite("hinoki_alabaster");
                        _homeMosaicTiles.Add(img);
                    }
                    else if (kind == 2)
                    {
                        img.sprite = _tileSprites.TryGetValue("cracked_stone", out var st) ? st : _roundedSprite;
                    }
                    else if (kind == 3)
                    {
                        img.sprite = _roundedSprite;
                        img.type = Image.Type.Sliced;
                        img.color = new Color(0.99f, 0.90f, 0.66f, 1f);
                        var gem = CreateUiObject("GemPreview", cell.transform);
                        StretchFull(gem, 4f);
                        var gImg = gem.AddComponent<Image>();
                        if (_iconSprites.TryGetValue("gem_amber", out var gSp)) gImg.sprite = gSp;
                        gImg.preserveAspect = true;
                        gImg.raycastTarget = false;
                    }
                    else
                    {
                        img.sprite = _roundedSprite;
                        img.type = Image.Type.Sliced;
                        img.color = new Color(0.79f, 0.75f, 0.68f, 0.68f);
                    }
                }
            }

            // Active Chapter & Objective Pill
            var chapPill = CreateCard("ChapterPill", heroCard.transform,
                new Color(0.91f, 0.97f, 0.93f, 1f), new Color(0.84f, 0.94f, 0.88f, 1f),
                new Color(0.18f, 0.56f, 0.34f, 0.45f), 0.45f, 0.012f, 0.02f, 0.08f);
            AnchorBox(chapPill, 0.5f, 1f, 0.5f, 1f, 0f, -438f, 760f, 54f);
            _homeChapterBadgeText = CreateTmp("ChapTxt", chapPill.transform, "CH 1: KYOTO BAMBOO GROVE  -  LEVEL 1", _fontUi, 21f, new Color(0.06f, 0.39f, 0.21f, 1f), TextAlignmentOptions.Center, true);

            // 3 Studio Telemetry Mini-Cards inside Hero Card
            var statRow = CreateUiObject("HomeStatRow", heroCard.transform);
            AnchorBox(statRow, 0f, 0f, 1f, 0f, 0f, 76f, -56f, 114f);
            var shlg = statRow.AddComponent<HorizontalLayoutGroup>();
            shlg.spacing = 16f;
            shlg.childControlWidth = true; shlg.childControlHeight = true;
            shlg.childForceExpandWidth = true; shlg.childForceExpandHeight = true;
            _homeBestScoreText = BuildHomeStatMiniCard(statRow.transform, "trophy", "BEST SCORE", "0");
            _homeStreakText = BuildHomeStatMiniCard(statRow.transform, "flame", "DAY STREAK", "1");
            _homeTrophiesText = BuildHomeStatMiniCard(statRow.transform, "crown", "TROPHIES", "0 / 8");

            // 2. Dominant Emerald Hero CTA — PLAY JOURNEY
            var heroPlayBtn = CreateTactileButton("PlayJourneyCta", stack.transform,
                ColEmeraldTop, ColEmeraldBot, new Color(0.45f, 0.95f, 0.68f, 0.55f), 0.22f, 0.11f, () =>
                {
                    _sound.PlayUiTap();
                    StartJourneyLevel(_profile.sagaLevel);
                }, sheenSpeed: 0.42f);
            heroPlayBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 148f;
            var hpMain = CreateTmp("PlayMain", heroPlayBtn.transform, "PLAY ZEN JOURNEY", _fontDisplay, 40f, Color.white, TextAlignmentOptions.Center, false);
            AnchorBox(hpMain.gameObject, 0f, 0.5f, 1f, 0.5f, 0f, 20f, 0f, 52f);
            _homeHeroSubText = CreateTmp("PlaySub", heroPlayBtn.transform, "LEVEL 1  -  REACH 360 PTS", _fontUi, 22f, new Color(0.87f, 0.99f, 0.92f, 1f), TextAlignmentOptions.Center, false);
            AnchorBox(_homeHeroSubText.gameObject, 0f, 0.5f, 1f, 0.5f, 0f, -26f, 0f, 34f);

            // 3. Dual Mode Row: ENDLESS ZEN + ZEN BLITZ 90s
            var modeRow = CreateUiObject("ModeRow", stack.transform);
            var modeLe = modeRow.AddComponent<LayoutElement>();
            modeLe.preferredHeight = 148f;
            modeLe.flexibleHeight = 0f;
            var mhlg = modeRow.AddComponent<HorizontalLayoutGroup>();
            mhlg.spacing = 18f;
            mhlg.childControlWidth = true; mhlg.childControlHeight = true;
            mhlg.childForceExpandWidth = true; mhlg.childForceExpandHeight = true;

            var endlessBtn = CreateTactileButton("EndlessBtn", modeRow.transform,
                new Color(0.965f, 0.902f, 0.784f, 1f), new Color(0.878f, 0.776f, 0.608f, 1f),
                new Color(0.76f, 0.63f, 0.43f, 0.65f), 0.18f, 0.10f, () => { _sound.PlayUiTap(); StartGame(GameMode.EndlessZen); });
            var eTitle = CreateTmp("ET", endlessBtn.transform, "ENDLESS ZEN", _fontDisplay, 30f, new Color(0.24f, 0.15f, 0.05f, 1f), TextAlignmentOptions.Center, false);
            AnchorBox(eTitle.gameObject, 0f, 0.5f, 1f, 0.5f, 0f, 18f, 0f, 38f);
            var eSub = CreateTmp("ES", endlessBtn.transform, "RELAXED HIGH SCORE", _fontUi, 17f, new Color(0.42f, 0.29f, 0.12f, 1f), TextAlignmentOptions.Center, false);
            AnchorBox(eSub.gameObject, 0f, 0.5f, 1f, 0.5f, 0f, -18f, 0f, 26f);

            var blitzBtn = CreateTactileButton("BlitzBtn", modeRow.transform,
                ColCobaltTop, ColCobaltBot, new Color(0.55f, 0.80f, 1f, 0.55f), 0.18f, 0.10f, () => { _sound.PlayUiTap(); StartGame(GameMode.ZenBlitz); });
            var bTitle = CreateTmp("BT", blitzBtn.transform, "ZEN BLITZ 90s", _fontDisplay, 30f, Color.white, TextAlignmentOptions.Center, false);
            AnchorBox(bTitle.gameObject, 0f, 0.5f, 1f, 0.5f, 0f, 18f, 0f, 38f);
            var bSub = CreateTmp("BS", blitzBtn.transform, "COMBOS ADD +5s TIME", _fontUi, 17f, new Color(0.86f, 0.94f, 1f, 1f), TextAlignmentOptions.Center, false);
            AnchorBox(bSub.gameObject, 0f, 0.5f, 1f, 0.5f, 0f, -18f, 0f, 26f);

            // 4. Today's Daily Puzzle Quick Banner Card
            var dailyQuickBtn = CreateTactileButton("DailyQuickCard", stack.transform,
                Color.white, new Color(0.96f, 0.945f, 0.91f, 1f), new Color(0.87f, 0.75f, 0.45f, 0.9f), 0.20f, 0.09f, () =>
                {
                    _sound.PlayUiTap();
                    StartDailyPuzzle();
                });
            var dqLe = dailyQuickBtn.gameObject.AddComponent<LayoutElement>();
            dqLe.preferredHeight = 122f;
            dqLe.flexibleHeight = 0f;
            CreateIcon("DailyGemIco", dailyQuickBtn.transform, "gem_amber", new Vector2(74f, 74f), new Vector2(-416f, 0f));
            var dqTitle = CreateTmp("DqTitle", dailyQuickBtn.transform, "TODAY'S DAILY ZEN PUZZLE", _fontDisplay, 27f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(dqTitle.gameObject, 0f, 0.5f, 1f, 0.5f, -34f, 18f, -356f, 36f);
            _homeDailyStatusText = CreateTmp("DqSub", dailyQuickBtn.transform, "EARN TODAY'S CALENDAR TROPHY SEAL", _fontUi, 18f, new Color(0.68f, 0.42f, 0.04f, 1f), TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(_homeDailyStatusText.gameObject, 0f, 0.5f, 1f, 0.5f, -34f, -18f, -356f, 28f);
            var playPill = CreateCard("DqPill", dailyQuickBtn.transform, ColGoldTop, ColGoldBot, Color.clear, 0.36f, 0f, 0.08f, 0.14f);
            AnchorBox(playPill, 1f, 0.5f, 1f, 0.5f, -104f, 0f, 166f, 66f);
            CreateTmp("DqPillTxt", playPill.transform, "PLAY", _fontDisplay, 24f, Color.white, TextAlignmentOptions.Center, true);

            // 5. Studio Daily Hooks Shortcut Row (Lucky Wheel + Coin Bucket + Craft Themes)
            var hooksRow = CreateUiObject("HomeHooksRow", stack.transform);
            var hooksLe = hooksRow.AddComponent<LayoutElement>();
            hooksLe.preferredHeight = 148f;
            hooksLe.flexibleHeight = 0f;
            var hhlg = hooksRow.AddComponent<HorizontalLayoutGroup>();
            hhlg.spacing = 16f;
            hhlg.childControlWidth = true; hhlg.childControlHeight = true;
            hhlg.childForceExpandWidth = true; hhlg.childForceExpandHeight = true;

            BuildHomeShortcutCard(hooksRow.transform, "spinner", "LUCKY WHEEL", "FREE DAILY SPIN", () => ShowHubTab(HubTab.Daily));
            BuildHomeShortcutCard(hooksRow.transform, "bucket", "COIN BUCKET", "3-HR STUDIO VAULT", () => ShowHubTab(HubTab.Daily));
            BuildHomeShortcutCard(hooksRow.transform, "boost_blast", "6 THEMES", "CRAFT STUDIO", () => ShowHubTab(HubTab.Studio));
        }

        private void BuildHomeShortcutCard(Transform parent, string iconKey, string title, string sub, Action onClick)
        {
            var btn = CreateTactileButton($"HomeShort_{title}", parent,
                Color.white, new Color(0.958f, 0.946f, 0.916f, 1f), ColCardBorder, 0.18f, 0.08f, () =>
                {
                    _sound.PlayUiTap();
                    onClick?.Invoke();
                });
            CreateIcon("Ico", btn.transform, iconKey, new Vector2(62f, 62f), new Vector2(0f, 28f));
            var t = CreateTmp("T", btn.transform, title, _fontDisplay, 20f, ColInkDark, TextAlignmentOptions.Center, false);
            AnchorBox(t.gameObject, 0f, 0f, 1f, 0f, 0f, 44f, -12f, 26f);
            var s = CreateTmp("S", btn.transform, sub, _fontUi, 13f, ColInkSub, TextAlignmentOptions.Center, false);
            AnchorBox(s.gameObject, 0f, 0f, 1f, 0f, 0f, 20f, -12f, 20f);
        }

        private TMP_Text BuildHomeStatMiniCard(Transform parent, string iconKey, string label, string value)
        {
            var card = CreateCard($"Stat_{label}", parent,
                Color.white, new Color(0.955f, 0.945f, 0.920f, 1f), new Color(0.86f, 0.83f, 0.77f, 1f),
                0.18f, 0.014f, 0.04f, 0.08f);
            CreateIcon("Ico", card.transform, iconKey, new Vector2(40f, 40f), new Vector2(0f, 30f));
            var val = CreateTmp("Val", card.transform, value, _fontMono, 27f, ColInkDark, TextAlignmentOptions.Center, false);
            AnchorBox(val.gameObject, 0f, 0.5f, 1f, 0.5f, 0f, -6f, 0f, 34f);
            var lbl = CreateTmp("Lbl", card.transform, label, _fontUi, 14f, ColInkSub, TextAlignmentOptions.Center, false);
            AnchorBox(lbl.gameObject, 0f, 0f, 1f, 0f, 0f, 16f, 0f, 22f);
            return val;
        }

        // -------------------- TAB 1: JOURNEY (5 CHAPTERS · 25 LEVELS) --------------------

        private void BuildJourneyTab(Transform parent)
        {
            var tab = CreateUiObject("JourneyTab", parent);
            StretchFull(tab);
            _tabViews[1] = tab;

            var hdr = CreateTmp("JourneyHdr", tab.transform, "ZEN JOURNEY  -  5 KYOTO CHAPTERS", _fontDisplay, 32f, ColInkDark, TextAlignmentOptions.Center, false);
            AnchorBox(hdr.gameObject, 0f, 1f, 1f, 1f, 0f, -26f, 0f, 44f);

            _journeyContentRoot = CreateScrollContainer("JourneyScroll", tab.transform, 32f, 32f, 10f, 62f, 22f);
        }

        private void RebuildJourneyTab()
        {
            ClearChildren(_journeyContentRoot);
            int totalUnlocked = _profile.sagaLevel;

            for (int ch = 0; ch < BlockGridEngine.Chapters.Length; ch++)
            {
                var chap = BlockGridEngine.Chapters[ch];
                int chStars = 0;
                for (int lv = chap.StartLevel; lv <= chap.EndLevel; lv++)
                    chStars += Mathf.Clamp(_profile.levelStars[lv - 1], 0, 3);
                bool chUnlocked = totalUnlocked >= chap.StartLevel;

                var card = CreateCard($"Chapter_{ch}", _journeyContentRoot,
                    chUnlocked ? Color.white : new Color(0.94f, 0.93f, 0.90f, 0.88f),
                    chUnlocked ? new Color(0.965f, 0.952f, 0.922f, 1f) : new Color(0.89f, 0.87f, 0.84f, 0.88f),
                    chUnlocked ? ColCardBorder : new Color(0.80f, 0.77f, 0.72f, 0.7f),
                    0.09f, 0.012f, 0.03f, 0.10f);
                card.AddComponent<LayoutElement>().preferredHeight = 292f;

                var cNum = CreateTmp("ChNum", card.transform, $"CHAPTER {ch + 1}  -  {chap.Name.ToUpperInvariant()}", _fontDisplay, 25f, chUnlocked ? new Color(0.06f, 0.39f, 0.21f, 1f) : ColInkSub, TextAlignmentOptions.MidlineLeft, false);
                AnchorBox(cNum.gameObject, 0f, 1f, 1f, 1f, -34f, -38f, -210f, 36f);

                var cSub = CreateTmp("ChSub", card.transform, chap.Subtitle, _fontUi, 18f, ColInkSub, TextAlignmentOptions.MidlineLeft, false);
                AnchorBox(cSub.gameObject, 0f, 1f, 1f, 1f, -34f, -72f, -210f, 28f);

                var stBadge = CreateCard("ChStars", card.transform, new Color(0.99f, 0.95f, 0.83f, 1f), new Color(0.96f, 0.89f, 0.68f, 1f), new Color(0.86f, 0.68f, 0.22f, 0.65f), 0.42f, 0.014f, 0.03f, 0.08f);
                AnchorBox(stBadge, 1f, 1f, 1f, 1f, -92f, -50f, 134f, 48f);
                CreateTmp("StTxt", stBadge.transform, $"{chStars} / 15", _fontMono, 21f, new Color(0.55f, 0.34f, 0.02f, 1f), TextAlignmentOptions.Center, true);

                // 5 Level Nodes Row
                var row = CreateUiObject("LevelRow", card.transform);
                AnchorBox(row, 0f, 0f, 1f, 0f, 0f, 102f, -52f, 162f);
                var hlg = row.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 12f;
                hlg.childControlWidth = true; hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

                for (int lv = chap.StartLevel; lv <= chap.EndLevel; lv++)
                {
                    int capturedLv = lv;
                    var def = BlockGridEngine.GetLevelDef(lv);
                    int earnedStars = Mathf.Clamp(_profile.levelStars[lv - 1], 0, 3);
                    bool unlocked = lv <= totalUnlocked;
                    bool isFrontier = lv == totalUnlocked;

                    Color nTop = isFrontier ? ColEmeraldTop : (unlocked ? Color.white : new Color(0.89f, 0.87f, 0.84f, 1f));
                    Color nBot = isFrontier ? ColEmeraldBot : (unlocked ? new Color(0.94f, 0.93f, 0.89f, 1f) : new Color(0.83f, 0.81f, 0.78f, 1f));
                    Color nBorder = isFrontier ? new Color(0.42f, 0.94f, 0.66f, 0.7f) : (unlocked ? ColCardBorder : new Color(0.75f, 0.73f, 0.69f, 0.6f));

                    var btn = CreateTactileButton($"Lv_{lv}", row.transform, nTop, nBot, nBorder, 0.18f, 0.08f, () =>
                    {
                        if (unlocked)
                        {
                            _sound.PlayUiTap();
                            StartJourneyLevel(capturedLv);
                        }
                        else
                        {
                            _sound.PlayWoodReject();
                        }
                    });

                    var lvNum = CreateTmp("Num", btn.transform, $"{lv}", _fontDisplay, 38f, isFrontier ? Color.white : (unlocked ? ColInkDark : ColInkSub), TextAlignmentOptions.Center, false);
                    AnchorBox(lvNum.gameObject, 0f, 1f, 1f, 1f, 0f, -40f, 0f, 44f);

                    string objShort = def.ObjectiveType switch
                    {
                        ZenLevelObjectiveType.ShatterStones => "STONES",
                        ZenLevelObjectiveType.CollectGems => "GEMS",
                        ZenLevelObjectiveType.ComboMastery => "COMBO",
                        ZenLevelObjectiveType.GrandmasterMix => "TRIAL",
                        _ => "SCORE"
                    };
                    var tag = CreateTmp("Tag", btn.transform, unlocked ? objShort : "LOCKED", _fontUi, 14f, isFrontier ? new Color(0.88f, 0.99f, 0.92f, 1f) : ColInkSub, TextAlignmentOptions.Center, false);
                    AnchorBox(tag.gameObject, 0f, 0.5f, 1f, 0.5f, 0f, -4f, 0f, 22f);

                    // 3 Mini Star Icons at bottom of tile
                    for (int s = 0; s < 3; s++)
                    {
                        var stGo = CreateUiObject($"S_{s}", btn.transform);
                        AnchorBox(stGo, 0.5f, 0f, 0.5f, 0f, (s - 1) * 32f, 30f, 26f, 26f);
                        var stImg = stGo.AddComponent<Image>();
                        bool filled = s < earnedStars;
                        stImg.sprite = BlockGridUtilityIcons.Get(filled ? BlockGridIconKind.StarFilled : BlockGridIconKind.StarOutline);
                        stImg.color = filled ? new Color(0.98f, 0.72f, 0.08f, 1f) : (isFrontier ? new Color(1f, 1f, 1f, 0.45f) : new Color(0.68f, 0.64f, 0.58f, 0.65f));
                        stImg.raycastTarget = false;
                    }
                }
            }
        }

        // -------------------- TAB 2: DAILY (CALENDAR + 7-DAY STREAK + SPINNING WHEEL + BUCKET) --------------------

        private void BuildDailyTab(Transform parent)
        {
            var tab = CreateUiObject("DailyTab", parent);
            StretchFull(tab);
            _tabViews[2] = tab;

            var root = CreateScrollContainer("DailyScroll", tab.transform, 32f, 32f, 10f, 14f, 22f);

            // 1. Daily Zen Calendar Puzzle Card
            var calCard = CreateCard("DailyCalendarCard", root, Color.white, new Color(0.965f, 0.952f, 0.922f, 1f), ColCardBorder, 0.07f, 0.012f, 0.03f, 0.10f);
            calCard.AddComponent<LayoutElement>().preferredHeight = 470f;

            var calTitle = CreateTmp("CalTitle", calCard.transform, $"DAILY ZEN PUZZLE  -  {DateTime.Now:MMMM yyyy}".ToUpperInvariant(), _fontDisplay, 26f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(calTitle.gameObject, 0f, 1f, 1f, 1f, -34f, -38f, -240f, 36f);
            _dailyPuzzleSubText = CreateTmp("CalSub", calCard.transform, "Fresh seeded Stones & Amber Gems puzzle every day!", _fontUi, 18f, ColInkSub, TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(_dailyPuzzleSubText.gameObject, 0f, 1f, 1f, 1f, -34f, -72f, -240f, 28f);

            var playDailyBtn = CreateTactileButton("PlayDailyBtn", calCard.transform, ColEmeraldTop, ColEmeraldBot, new Color(0.45f, 0.94f, 0.66f, 0.5f), 0.30f, 0.12f, () => { _sound.PlayUiTap(); StartDailyPuzzle(); });
            AnchorBox(playDailyBtn.gameObject, 1f, 1f, 1f, 1f, -124f, -54f, 200f, 70f);
            _dailyPuzzleBtnText = CreateTmp("PDBtnTxt", playDailyBtn.transform, "PLAY TODAY", _fontDisplay, 21f, Color.white, TextAlignmentOptions.Center, true);

            // Visual Monthly Calendar Grid
            var gridGo = CreateUiObject("CalendarGrid", calCard.transform);
            AnchorBox(gridGo, 0f, 1f, 1f, 1f, 0f, -238f, -56f, 250f);
            var glg = gridGo.AddComponent<GridLayoutGroup>();
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 7;
            glg.cellSize = new Vector2(124f, 44f);
            glg.spacing = new Vector2(8f, 6f);
            glg.childAlignment = TextAnchor.UpperCenter;
            _dailyCalendarGridRoot = gridGo.transform;

            // Monthly Trophy Progress Bar
            _dailyMonthProgressText = CreateTmp("MonthProgTxt", calCard.transform, "MONTHLY TROPHY: 0 / 12 DAYS STAMPED", _fontMono, 18f, new Color(0.55f, 0.34f, 0.02f, 1f), TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(_dailyMonthProgressText.gameObject, 0f, 0f, 1f, 0f, 0f, 64f, -56f, 26f);

            var mpTrack = CreateUiObject("MonthTrack", calCard.transform);
            AnchorBox(mpTrack, 0f, 0f, 1f, 0f, 0f, 32f, -56f, 18f);
            var mpTImg = mpTrack.AddComponent<Image>();
            mpTImg.sprite = _roundedSprite; mpTImg.type = Image.Type.Sliced;
            mpTImg.color = new Color(0.87f, 0.84f, 0.78f, 1f);
            var mpFill = CreateUiObject("MonthFill", mpTrack.transform);
            StretchFull(mpFill);
            _dailyMonthProgressFill = mpFill.AddComponent<Image>();
            _dailyMonthProgressFill.sprite = _roundedSprite;
            _dailyMonthProgressFill.type = Image.Type.Filled;
            _dailyMonthProgressFill.fillMethod = Image.FillMethod.Horizontal;
            _dailyMonthProgressFill.color = ColGoldTop;

            // 2. Visual 7-Day Streak Strip Card
            var strCard = CreateCard("StreakStripCard", root, Color.white, new Color(0.965f, 0.952f, 0.922f, 1f), ColCardBorder, 0.08f, 0.012f, 0.03f, 0.10f);
            strCard.AddComponent<LayoutElement>().preferredHeight = 286f;
            _dailyStreakHeaderText = CreateTmp("StrHdr", strCard.transform, "7-DAY ZEN STREAK REWARDS", _fontDisplay, 26f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(_dailyStreakHeaderText.gameObject, 0f, 1f, 1f, 1f, 0f, -38f, -56f, 34f);

            var dayRow = CreateUiObject("DayRow", strCard.transform);
            AnchorBox(dayRow, 0f, 1f, 1f, 1f, 0f, -118f, -52f, 102f);
            var dhlg = dayRow.AddComponent<HorizontalLayoutGroup>();
            dhlg.spacing = 10f;
            dhlg.childControlWidth = true; dhlg.childControlHeight = true;
            dhlg.childForceExpandWidth = true; dhlg.childForceExpandHeight = true;
            for (int d = 0; d < 7; d++)
            {
                var tier = RetentionManager.DailyCalendar[d];
                var dc = CreateCard($"Day_{d + 1}", dayRow.transform,
                    new Color(0.96f, 0.95f, 0.91f, 1f), new Color(0.92f, 0.90f, 0.85f, 1f), ColCardBorder, 0.20f, 0.016f, 0.04f, 0.08f);
                _streakDayCards[d] = dc.GetComponent<BlockGridCardSurface>();
                var dNum = CreateTmp("D", dc.transform, $"D{d + 1}", _fontUi, 16f, ColInkSub, TextAlignmentOptions.Center, false);
                AnchorBox(dNum.gameObject, 0f, 1f, 1f, 1f, 0f, -24f, 0f, 24f);
                _streakDayLabels[d] = CreateTmp("C", dc.transform, $"+{tier.coins}", _fontMono, 20f, ColInkDark, TextAlignmentOptions.Center, false);
                AnchorBox(_streakDayLabels[d].gameObject, 0f, 0f, 1f, 0f, 0f, 30f, 0f, 30f);
            }

            _dailyClaimBtn = CreateTactileButton("DailyClaimBtn", strCard.transform, ColEmeraldTop, ColEmeraldBot, new Color(0.45f, 0.95f, 0.66f, 0.5f), 0.28f, 0.11f, () => HandleClaimDailyGift(false));
            AnchorBox(_dailyClaimBtn.gameObject, 0f, 0f, 0.5f, 0f, -8f, 54f, -72f, 72f);
            _dailyClaimBtnText = CreateTmp("DCTxt", _dailyClaimBtn.transform, "CLAIM GIFT", _fontDisplay, 23f, Color.white, TextAlignmentOptions.Center, true);

            _dailyDoubleAdBtn = CreateTactileButton("Daily2xAdBtn", strCard.transform, ColGoldTop, ColGoldBot, new Color(1f, 0.88f, 0.55f, 0.5f), 0.28f, 0.11f, () => HandleClaimDailyGift(true));
            AnchorBox(_dailyDoubleAdBtn.gameObject, 0.5f, 0f, 1f, 0f, 8f, 54f, -72f, 72f);
            CreateTmp("D2xTxt", _dailyDoubleAdBtn.transform, "2X GIFT (WATCH AD)", _fontDisplay, 21f, Color.white, TextAlignmentOptions.Center, true);

            // 3. Interactive Spinning Lucky Zen Wheel Card
            var wheelCard = CreateCard("LuckyWheelCard", root, Color.white, new Color(0.965f, 0.952f, 0.922f, 1f), ColCardBorder, 0.08f, 0.012f, 0.03f, 0.10f);
            wheelCard.AddComponent<LayoutElement>().preferredHeight = 356f;

            var wheelHost = CreateUiObject("WheelHost", wheelCard.transform);
            AnchorBox(wheelHost, 0f, 0.5f, 0f, 0.5f, 180f, 0f, 296f, 296f);
            _luckyWheelView = wheelHost.AddComponent<BlockGridLuckyWheelView>();
            _luckyWheelView.Build(_fontDisplay, _circleSprite, () => HandleWheelSpinRequest(viaAd: false));

            var wHdr = CreateTmp("WHdr", wheelCard.transform, "LUCKY ZEN WHEEL", _fontDisplay, 30f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(wHdr.gameObject, 0f, 1f, 1f, 1f, 168f, -54f, -388f, 40f);
            _wheelStatusText = CreateTmp("WSub", wheelCard.transform, "1 Free Spin daily - win up to 1,500 Coins!", _fontUi, 20f, ColInkSub, TextAlignmentOptions.TopLeft, false);
            _wheelStatusText.textWrappingMode = TextWrappingModes.Normal;
            AnchorBox(_wheelStatusText.gameObject, 0f, 1f, 1f, 1f, 168f, -122f, -388f, 76f);

            _wheelSpinBtn = CreateTactileButton("FreeSpinBtn", wheelCard.transform, ColEmeraldTop, ColEmeraldBot, new Color(0.45f, 0.94f, 0.66f, 0.5f), 0.28f, 0.11f, () => HandleWheelSpinRequest(viaAd: false));
            AnchorBox(_wheelSpinBtn.gameObject, 0f, 0f, 1f, 0f, 168f, 128f, -388f, 70f);
            _wheelSpinBtnText = CreateTmp("WSTxt", _wheelSpinBtn.transform, "FREE SPIN", _fontDisplay, 23f, Color.white, TextAlignmentOptions.Center, true);

            _wheelAdSpinBtn = CreateTactileButton("AdSpinBtn", wheelCard.transform, ColGoldTop, ColGoldBot, new Color(1f, 0.88f, 0.55f, 0.5f), 0.28f, 0.11f, () => HandleWheelSpinRequest(viaAd: true));
            AnchorBox(_wheelAdSpinBtn.gameObject, 0f, 0f, 1f, 0f, 168f, 48f, -388f, 66f);
            CreateTmp("WAdTxt", _wheelAdSpinBtn.transform, "EXTRA SPIN (WATCH AD)", _fontDisplay, 20f, Color.white, TextAlignmentOptions.Center, true);

            // 4. 3-Hour Studio Coin Bucket Card
            var bCard = CreateCard("CoinBucketCard", root, Color.white, new Color(0.965f, 0.952f, 0.922f, 1f), ColCardBorder, 0.08f, 0.012f, 0.03f, 0.10f);
            bCard.AddComponent<LayoutElement>().preferredHeight = 236f;
            CreateIcon("BucketIco", bCard.transform, "bucket", new Vector2(104f, 104f), new Vector2(-396f, 22f));
            var bHdr = CreateTmp("BHdr", bCard.transform, "STUDIO COIN BUCKET", _fontDisplay, 28f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(bHdr.gameObject, 0f, 1f, 1f, 1f, 82f, -42f, -236f, 36f);
            _bucketStatusText = CreateTmp("BSub", bCard.transform, "0 / 600 Coins ready", _fontUi, 20f, ColInkSub, TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(_bucketStatusText.gameObject, 0f, 1f, 1f, 1f, 82f, -78f, -236f, 28f);

            var bpTrack = CreateUiObject("BucketTrack", bCard.transform);
            AnchorBox(bpTrack, 0f, 1f, 1f, 1f, 82f, -116f, -236f, 20f);
            var bpTImg = bpTrack.AddComponent<Image>();
            bpTImg.sprite = _roundedSprite; bpTImg.type = Image.Type.Sliced;
            bpTImg.color = new Color(0.86f, 0.83f, 0.77f, 1f);
            var bpFill = CreateUiObject("BucketFill", bpTrack.transform);
            StretchFull(bpFill);
            _bucketProgressFill = bpFill.AddComponent<Image>();
            _bucketProgressFill.sprite = _roundedSprite; _bucketProgressFill.type = Image.Type.Filled;
            _bucketProgressFill.fillMethod = Image.FillMethod.Horizontal;
            _bucketProgressFill.color = ColGoldTop;

            _bucketClaimBtn = CreateTactileButton("BucketCollectBtn", bCard.transform, ColCobaltTop, ColCobaltBot, new Color(0.55f, 0.80f, 1f, 0.5f), 0.28f, 0.11f, () => HandleCollectCoinBucket(false));
            AnchorBox(_bucketClaimBtn.gameObject, 0f, 0f, 0.5f, 0f, -8f, 48f, -72f, 68f);
            _bucketClaimBtnText = CreateTmp("BCTxt", _bucketClaimBtn.transform, "COLLECT", _fontDisplay, 22f, Color.white, TextAlignmentOptions.Center, true);

            _bucketAdDoubleBtn = CreateTactileButton("Bucket2xAdBtn", bCard.transform, ColGoldTop, ColGoldBot, new Color(1f, 0.88f, 0.55f, 0.5f), 0.28f, 0.11f, () => HandleCollectCoinBucket(true));
            AnchorBox(_bucketAdDoubleBtn.gameObject, 0.5f, 0f, 1f, 0f, 8f, 48f, -72f, 68f);
            CreateTmp("B2xTxt", _bucketAdDoubleBtn.transform, "2X COINS (WATCH AD)", _fontDisplay, 20f, Color.white, TextAlignmentOptions.Center, true);
        }

        // -------------------- TAB 3: STUDIO (6 THEMES + 24H TRIALS + 8 TROPHIES) --------------------

        private void BuildStudioTab(Transform parent)
        {
            var tab = CreateUiObject("StudioTab", parent);
            StretchFull(tab);
            _tabViews[3] = tab;

            var scrollContent = CreateScrollContainer("StudioScroll", tab.transform, 32f, 32f, 10f, 14f, 22f);

            var thHdr = CreateTmp("StudioThHdr", scrollContent, "CRAFT MATERIALS  (6 TACTILE THEMES)", _fontDisplay, 28f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
            thHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;

            var themesBox = CreateUiObject("StudioThemesList", scrollContent);
            var tvlg = themesBox.AddComponent<VerticalLayoutGroup>();
            tvlg.spacing = 18f;
            tvlg.childControlWidth = true; tvlg.childControlHeight = true;
            tvlg.childForceExpandWidth = true; tvlg.childForceExpandHeight = false;
            themesBox.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _studioThemesRoot = themesBox.transform;

            var trHdr = CreateTmp("StudioTrHdr", scrollContent, "MASTERY TROPHY SHELF  (8 STUDIO AWARDS)", _fontDisplay, 28f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
            trHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;

            var trophiesBox = CreateUiObject("StudioTrophiesList", scrollContent);
            var trvlg = trophiesBox.AddComponent<VerticalLayoutGroup>();
            trvlg.spacing = 16f;
            trvlg.childControlWidth = true; trvlg.childControlHeight = true;
            trvlg.childForceExpandWidth = true; trvlg.childForceExpandHeight = false;
            trophiesBox.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _studioTrophiesRoot = trophiesBox.transform;
        }

        private void RebuildStudioTab()
        {
            ClearChildren(_studioThemesRoot);
            string equippedId = _retention.Data.equippedThemeId;

            for (int i = 0; i < ZenThemeCatalog.Themes.Length; i++)
            {
                var theme = ZenThemeCatalog.Themes[i];
                bool owned = _retention.Data.unlockedCosmeticIds.Contains(theme.Id) || theme.CostCoins == 0;
                int trialHours = 0;
                bool trialActive = !owned && IsThemeTrialActive(theme.Id, out trialHours);
                bool usable = owned || trialActive;
                bool equipped = theme.Id == equippedId;

                var row = CreateCard($"StudioTheme_{theme.Id}", _studioThemesRoot,
                    equipped ? new Color(0.92f, 0.98f, 0.94f, 1f) : Color.white,
                    equipped ? new Color(0.86f, 0.95f, 0.90f, 1f) : new Color(0.96f, 0.95f, 0.92f, 1f),
                    equipped ? ColEmeraldTop : ColCardBorder, 0.10f, 0.014f, 0.03f, 0.10f);
                row.AddComponent<LayoutElement>().preferredHeight = usable ? 154f : 178f;

                var sw = CreateUiObject("Swatch", row.transform);
                AnchorBox(sw, 0f, 0.5f, 0f, 0.5f, 84f, 0f, 114f, 114f);
                var swImg = sw.AddComponent<Image>();
                swImg.sprite = GetTileSprite(theme.Id);
                swImg.raycastTarget = false;

                string titleSuffix = trialActive ? $"  ({trialHours}H TRIAL)" : "";
                var nTxt = CreateTmp("Name", row.transform, theme.DisplayName + titleSuffix, _fontDisplay, 27f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
                AnchorBox(nTxt.gameObject, 0f, 1f, 1f, 1f, -44f, -40f, -430f, 36f);

                var dTxt = CreateTmp("Desc", row.transform, $"{theme.SfxProfile}  -  {theme.Subtitle}", _fontUi, 18f, ColInkSub, TextAlignmentOptions.TopLeft, false);
                dTxt.textWrappingMode = TextWrappingModes.Normal;
                AnchorBox(dTxt.gameObject, 0f, 1f, 1f, 1f, -44f, -94f, -430f, 66f);

                string capId = theme.Id;
                int capCost = theme.CostCoins;

                if (usable)
                {
                    var eqBtn = CreateTactileButton("EquipBtn", row.transform,
                        equipped ? new Color(0.83f, 0.87f, 0.84f, 1f) : ColEmeraldTop,
                        equipped ? new Color(0.75f, 0.81f, 0.77f, 1f) : ColEmeraldBot,
                        Color.clear, 0.28f, 0.11f, () =>
                        {
                            _retention.Data.equippedThemeId = capId;
                            _sound.PlayCoinClink();
                            SaveProfile();
                            ApplyActiveThemeVisuals();
                            RefreshAllHubViews();
                        });
                    AnchorBox(eqBtn.gameObject, 1f, 0.5f, 1f, 0.5f, -132f, 0f, 214f, 78f);
                    CreateTmp("EqLbl", eqBtn.transform, equipped ? "EQUIPPED" : "EQUIP", _fontDisplay, 22f, equipped ? ColInkDark : Color.white, TextAlignmentOptions.Center, true);
                }
                else
                {
                    bool canAfford = _retention.Data.coins >= capCost;
                    var buyBtn = CreateTactileButton("BuyBtn", row.transform,
                        canAfford ? ColGoldTop : new Color(0.85f, 0.86f, 0.88f, 1f),
                        canAfford ? ColGoldBot : new Color(0.77f, 0.79f, 0.82f, 1f),
                        Color.clear, 0.28f, 0.10f, () =>
                        {
                            if (_retention.UnlockAndEquipTheme(capId, capCost))
                            {
                                _sound.PlayVictory();
                                SaveProfile();
                                ApplyActiveThemeVisuals();
                                RefreshAllHubViews();
                            }
                            else _sound.PlayWoodReject();
                        });
                    AnchorBox(buyBtn.gameObject, 1f, 1f, 1f, 1f, -132f, -48f, 214f, 64f);
                    CreateTmp("BuyLbl", buyBtn.transform, $"{capCost} COINS", _fontDisplay, 20f, canAfford ? Color.white : ColInkDark, TextAlignmentOptions.Center, true);

                    var trialBtn = CreateTactileButton("TrialBtn", row.transform,
                        ColCobaltTop, ColCobaltBot, Color.clear, 0.28f, 0.10f, () =>
                        {
                            RequestRewardedAd("rewarded_theme_trial", () =>
                            {
                                _sound.PlayVictory();
                                Activate24HourThemeTrial(capId);
                            });
                        });
                    AnchorBox(trialBtn.gameObject, 1f, 0f, 1f, 0f, -132f, 48f, 214f, 60f);
                    CreateTmp("TrLbl", trialBtn.transform, "24H TRIAL (AD)", _fontUi, 18f, Color.white, TextAlignmentOptions.Center, true);
                }
            }

            // 8 Mastery Trophies
            ClearChildren(_studioTrophiesRoot);
            for (int i = 0; i < Trophies.Length; i++)
            {
                var tr = Trophies[i];
                int cur = Mathf.Min(tr.Goal, tr.ProgressGetter(this));
                bool reached = cur >= tr.Goal;
                bool claimed = _profile.claimedTrophyIds.Contains(tr.Id);

                var card = CreateCard($"Trophy_{tr.Id}", _studioTrophiesRoot,
                    claimed ? new Color(0.94f, 0.97f, 0.95f, 1f) : Color.white,
                    claimed ? new Color(0.89f, 0.94f, 0.91f, 1f) : new Color(0.96f, 0.95f, 0.92f, 1f),
                    reached && !claimed ? ColGoldTop : ColCardBorder, 0.12f, 0.014f, 0.03f, 0.08f);
                card.AddComponent<LayoutElement>().preferredHeight = 132f;

                CreateIcon("TIco", card.transform, claimed ? "crown" : "trophy", new Vector2(78f, 78f), new Vector2(-410f, 0f));
                var tt = CreateTmp("TTitle", card.transform, tr.Title, _fontDisplay, 25f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
                AnchorBox(tt.gameObject, 0f, 1f, 1f, 1f, -38f, -36f, -412f, 34f);
                var td = CreateTmp("TDesc", card.transform, $"{tr.Desc}  ({cur}/{tr.Goal})", _fontUi, 18f, ColInkSub, TextAlignmentOptions.MidlineLeft, false);
                AnchorBox(td.gameObject, 0f, 0f, 1f, 0f, -38f, 40f, -412f, 28f);

                string capTrId = tr.Id;
                int capReward = tr.RewardCoins;
                string btnTxt = claimed ? "CLAIMED" : (reached ? $"CLAIM +{capReward}" : $"{cur}/{tr.Goal}");
                Color bTop = claimed ? new Color(0.83f, 0.87f, 0.84f, 1f) : (reached ? ColGoldTop : new Color(0.88f, 0.87f, 0.84f, 1f));
                Color bBot = claimed ? new Color(0.76f, 0.81f, 0.77f, 1f) : (reached ? ColGoldBot : new Color(0.82f, 0.80f, 0.77f, 1f));

                var btn = CreateTactileButton("TrophyClaimBtn", card.transform, bTop, bBot, Color.clear, 0.28f, 0.10f, () =>
                {
                    if (reached && !claimed)
                    {
                        _profile.claimedTrophyIds.Add(capTrId);
                        _retention.AwardGameplayProgress(capReward, 30, 20);
                        _sound.PlayVictory();
                        SaveProfile();
                        RefreshAllHubViews();
                    }
                });
                AnchorBox(btn.gameObject, 1f, 0.5f, 1f, 0.5f, -124f, 0f, 200f, 68f);
                CreateTmp("TCLbl", btn.transform, btnTxt, _fontDisplay, 20f, (reached && !claimed) ? Color.white : ColInkDark, TextAlignmentOptions.Center, true);
            }
        }

        // =========================================================================
        // GAMEPLAY SCREEN (ZERO BANNER ADS + 9x9 BOARD + 3 POWER-UPS + PARTICLES)
        // =========================================================================

        private void BuildGameplayScreen()
        {
            _gameplayScreen = CreateUiObject("GameplayScreen", _safeRoot);
            StretchFull(_gameplayScreen);

            // Top Nav Row
            var topRow = CreateUiObject("HudTopRow", _gameplayScreen.transform);
            AnchorBox(topRow, 0f, 1f, 1f, 1f, 0f, -52f, -72f, 76f);

            var backBtn = CreateTactileButton("BackBtn", topRow.transform,
                Color.white, new Color(0.94f, 0.93f, 0.90f, 1f), ColCardBorder, 0.38f, 0.10f, () =>
                {
                    _sound.PlayUiTap();
                    ShowHubTab(HubTab.Home);
                });
            AnchorBox(backBtn.gameObject, 0f, 0.5f, 0f, 0.5f, 94f, 0f, 188f, 68f);
            CreateTmp("BackLbl", backBtn.transform, "< HOME", _fontUi, 23f, ColInkDark, TextAlignmentOptions.Center, true);

            var modeBadge = CreateCard("ModePill", topRow.transform,
                new Color(0.106f, 0.369f, 0.220f, 1f), new Color(0.068f, 0.260f, 0.155f, 1f),
                new Color(0.22f, 0.54f, 0.35f, 0.5f), 0.45f, 0.012f, 0.06f, 0.14f);
            AnchorBox(modeBadge, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 360f, 68f);
            _hudModeText = CreateTmp("ModeTxt", modeBadge.transform, "JOURNEY LV 1", _fontDisplay, 24f, Color.white, TextAlignmentOptions.Center, true);

            var restartBtn = CreateTactileButton("RestartBtn", topRow.transform,
                Color.white, new Color(0.94f, 0.93f, 0.90f, 1f), ColCardBorder, 0.38f, 0.10f, () =>
                {
                    _sound.PlayUiTap();
                    RestartCurrentMode();
                });
            AnchorBox(restartBtn.gameObject, 1f, 0.5f, 1f, 0.5f, -94f, 0f, 188f, 68f);
            CreateTmp("RestLbl", restartBtn.transform, "RESTART", _fontUi, 22f, ColInkDark, TextAlignmentOptions.Center, true);

            // Score / Objective / Streak HUD Telemetry Card
            var hudCard = CreateCard("ScoreHudCard", _gameplayScreen.transform,
                Color.white, new Color(0.968f, 0.958f, 0.932f, 1f), ColCardBorder, 0.16f, 0.012f, 0.04f, 0.12f);
            AnchorBox(hudCard, 0f, 1f, 1f, 1f, 0f, -172f, -72f, 134f);

            var sLbl = CreateTmp("SL", hudCard.transform, "SCORE", _fontUi, 17f, ColInkSub, TextAlignmentOptions.Center, false);
            AnchorBox(sLbl.gameObject, 0.16f, 1f, 0.16f, 1f, 0f, -26f, 200f, 24f);
            _hudScoreText = CreateTmp("SV", hudCard.transform, "0", _fontMono, 42f, ColInkDark, TextAlignmentOptions.Center, false);
            AnchorBox(_hudScoreText.gameObject, 0.16f, 1f, 0.16f, 1f, 0f, -68f, 240f, 48f);

            _hudGoalLabelText = CreateTmp("GL", hudCard.transform, "GOAL", _fontUi, 17f, new Color(0.06f, 0.46f, 0.25f, 1f), TextAlignmentOptions.Center, false);
            AnchorBox(_hudGoalLabelText.gameObject, 0.50f, 1f, 0.50f, 1f, 0f, -26f, 280f, 24f);
            _hudGoalValueText = CreateTmp("GV", hudCard.transform, "360", _fontMono, 38f, new Color(0.06f, 0.46f, 0.25f, 1f), TextAlignmentOptions.Center, false);
            AnchorBox(_hudGoalValueText.gameObject, 0.50f, 1f, 0.50f, 1f, 0f, -68f, 310f, 48f);

            var cLbl = CreateTmp("CL", hudCard.transform, "COMBO", _fontUi, 17f, new Color(0.75f, 0.44f, 0.04f, 1f), TextAlignmentOptions.Center, false);
            AnchorBox(cLbl.gameObject, 0.84f, 1f, 0.84f, 1f, 0f, -26f, 200f, 24f);
            _hudComboText = CreateTmp("CV", hudCard.transform, "x1", _fontMono, 42f, new Color(0.84f, 0.48f, 0.03f, 1f), TextAlignmentOptions.Center, false);
            AnchorBox(_hudComboText.gameObject, 0.84f, 1f, 0.84f, 1f, 0f, -68f, 200f, 48f);

            var pTrack = CreateUiObject("ProgTrack", hudCard.transform);
            AnchorBox(pTrack, 0f, 0f, 1f, 0f, 0f, 16f, -52f, 14f);
            var ptImg = pTrack.AddComponent<Image>();
            ptImg.sprite = _roundedSprite; ptImg.type = Image.Type.Sliced;
            ptImg.color = new Color(0.87f, 0.84f, 0.78f, 1f);
            var pFill = CreateUiObject("ProgFill", pTrack.transform);
            StretchFull(pFill);
            _hudProgressFill = pFill.AddComponent<Image>();
            _hudProgressFill.sprite = _roundedSprite; _hudProgressFill.type = Image.Type.Filled;
            _hudProgressFill.fillMethod = Image.FillMethod.Horizontal;
            _hudProgressFill.color = ColEmeraldTop;

            // Blast Mode Instruction Pill (hidden unless 3x3 Blast is armed!)
            _blastHintPill = CreateCard("BlastHintPill", _gameplayScreen.transform, ColGoldTop, ColGoldBot, Color.white, 0.45f, 0.015f, 0.05f, 0.14f);
            AnchorBox(_blastHintPill, 0.5f, 1f, 0.5f, 1f, 0f, -268f, 640f, 52f);
            CreateTmp("BHTxt", _blastHintPill.transform, "TAP ANY BOARD CELL TO DETONATE 3x3 ZEN BLAST!", _fontDisplay, 21f, Color.white, TextAlignmentOptions.Center, true);
            _blastHintPill.SetActive(false);

            // Sculpted 9x9 Woodoku Board Frame
            var boardFrame = CreateCard("BoardOuterFrame", _gameplayScreen.transform,
                new Color(0.914f, 0.878f, 0.816f, 1f), new Color(0.855f, 0.808f, 0.725f, 1f),
                new Color(0.745f, 0.686f, 0.588f, 1f), 0.045f, 0.010f, 0.022f, 0.08f);
            AnchorBox(boardFrame, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 108f, 896f, 896f);
            _boardOuterSurface = boardFrame.GetComponent<BlockGridCardSurface>();

            var gridGo = CreateUiObject("BoardGridRoot", boardFrame.transform);
            AnchorBox(gridGo, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 4f, 830f, 830f);
            _boardGridRect = gridGo.GetComponent<RectTransform>();
            Build9x9GridCells();

            // Pooled Particle Burst Layer over Board
            var pLayer = CreateUiObject("ParticleLayer", boardFrame.transform);
            StretchFull(pLayer);
            for (int i = 0; i < 28; i++)
            {
                var pGo = CreateUiObject($"Spark_{i}", pLayer.transform);
                var prt = pGo.GetComponent<RectTransform>();
                prt.sizeDelta = new Vector2(28f, 28f);
                var pImg = pGo.AddComponent<Image>();
                pImg.sprite = _circleSprite;
                pImg.raycastTarget = false;
                pGo.SetActive(false);
                _particlePool.Add(pImg);
            }

            // Floating Combo / Bonus Callout Banner
            _comboBannerObj = CreateCard("ComboBanner", _gameplayScreen.transform,
                ColGoldTop, ColGoldBot, new Color(1f, 0.90f, 0.55f, 0.7f), 0.44f, 0.014f, 0.06f, 0.22f);
            AnchorBox(_comboBannerObj, 0.5f, 1f, 0.5f, 1f, 0f, -268f, 560f, 62f);
            _comboBannerGroup = _comboBannerObj.AddComponent<CanvasGroup>();
            _comboBannerText = CreateTmp("ComboTxt", _comboBannerObj.transform, "COMBO x2  +288", _fontDisplay, 30f, Color.white, TextAlignmentOptions.Center, true);
            _comboBannerObj.SetActive(false);

            // 3-Piece Sculpted Drag Tray
            var trayRow = CreateUiObject("PieceTrayRow", _gameplayScreen.transform);
            AnchorBox(trayRow, 0f, 0f, 1f, 0f, 0f, 274f, -72f, 232f);
            var thlg = trayRow.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 20f;
            thlg.childControlWidth = true; thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true; thlg.childForceExpandHeight = true;

            for (int slot = 0; slot < 3; slot++)
            {
                int capturedSlot = slot;
                var well = CreateCard($"TraySlot_{slot}", trayRow.transform,
                    Color.white, new Color(0.955f, 0.945f, 0.915f, 1f), ColCardBorder, 0.14f, 0.012f, 0.04f, 0.10f);
                _trayWellRects[slot] = well.GetComponent<RectTransform>();
                _trayCanvasGroups[slot] = well.AddComponent<CanvasGroup>();

                var holder = CreateUiObject("PieceHolder", well.transform);
                StretchFull(holder);
                _trayPieceHolders[slot] = holder.transform;

                var drag = well.AddComponent<TrayPieceDragHandler>();
                drag.SlotIndex = capturedSlot;
                drag.OnBeginDragSlot += HandleBeginDrag;
                drag.OnDragSlot += HandleDrag;
                drag.OnEndDragSlot += HandleEndDrag;
            }

            // 3-Booster Tactile Power-Up Dock (Cleanly beneath tray!)
            var boostRow = CreateUiObject("BoosterDock", _gameplayScreen.transform);
            AnchorBox(boostRow, 0f, 0f, 1f, 0f, 0f, 84f, -72f, 118f);
            var bhlg = boostRow.AddComponent<HorizontalLayoutGroup>();
            bhlg.spacing = 18f;
            bhlg.childControlWidth = true; bhlg.childControlHeight = true;
            bhlg.childForceExpandWidth = true; bhlg.childForceExpandHeight = true;

            BuildBoosterButton(boostRow.transform, "ROTATE", "boost_rotate", out _, out _boostRotateCountText, () => HandleBoosterClick(BoosterKind.Rotate));
            BuildBoosterButton(boostRow.transform, "BLAST 3x3", "boost_blast", out _boostBlastSurface, out _boostBlastCountText, () => HandleBoosterClick(BoosterKind.Blast3x3));
            BuildBoosterButton(boostRow.transform, "SWAP TRAY", "boost_swap", out _, out _boostSwapCountText, () => HandleBoosterClick(BoosterKind.Swap));

            // Drag Ghost Root (renders lifted above finger)
            var ghostGo = CreateUiObject("DragGhostRoot", _gameplayScreen.transform);
            _dragGhostRoot = ghostGo.GetComponent<RectTransform>();
            _dragGhostRoot.sizeDelta = new Vector2(CellSize * 4f, CellSize * 4f);
            _dragGhostTiles.Clear();
            for (int i = 0; i < 9; i++)
            {
                var gt = CreateUiObject($"Ghost_{i}", ghostGo.transform);
                var grt = gt.GetComponent<RectTransform>();
                grt.sizeDelta = new Vector2(CellSize, CellSize);
                var gImg = gt.AddComponent<Image>();
                gImg.raycastTarget = false;
                gt.SetActive(false);
                _dragGhostTiles.Add(gImg);
            }
            ghostGo.SetActive(false);
            _gameplayScreen.SetActive(false);
        }

        private void BuildBoosterButton(Transform parent, string label, string iconKey, out BlockGridCardSurface surfOut, out TMP_Text countOut, Action onClick)
        {
            var btn = CreateTactileButton($"Boost_{label}", parent,
                Color.white, new Color(0.955f, 0.942f, 0.908f, 1f), ColCardBorder, 0.22f, 0.09f, onClick);
            surfOut = btn.GetComponent<BlockGridCardSurface>();
            CreateIcon("BIco", btn.transform, iconKey, new Vector2(68f, 68f), new Vector2(-94f, 2f));
            var lbl = CreateTmp("BLbl", btn.transform, label, _fontDisplay, 21f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(lbl.gameObject, 0f, 0.5f, 1f, 0.5f, 44f, 12f, -124f, 30f);

            var badge = CreateCard("CountBadge", btn.transform, ColEmeraldTop, ColEmeraldBot, Color.clear, 0.44f, 0f, 0.05f, 0.10f);
            AnchorBox(badge, 0f, 0.5f, 0f, 0.5f, 152f, -20f, 88f, 34f);
            countOut = CreateTmp("Cnt", badge.transform, "x2", _fontMono, 19f, Color.white, TextAlignmentOptions.Center, true);
        }

        private void Build9x9GridCells()
        {
            float pitch = CellSize + CellGap;
            float totalSpan = GridSize * CellSize + (GridSize - 1) * CellGap;
            float startX = -totalSpan * 0.5f + CellSize * 0.5f;
            float startY = totalSpan * 0.5f - CellSize * 0.5f;

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    int cr = r, cc = c;
                    var cellGo = CreateUiObject($"Cell_{r}_{c}", _boardGridRect);
                    var crt = cellGo.GetComponent<RectTransform>();
                    crt.anchorMin = new Vector2(0.5f, 0.5f); crt.anchorMax = new Vector2(0.5f, 0.5f);
                    crt.sizeDelta = new Vector2(CellSize, CellSize);
                    crt.anchoredPosition = new Vector2(startX + c * pitch, startY - r * pitch);

                    var bg = cellGo.AddComponent<Image>();
                    bg.sprite = _roundedSprite;
                    bg.type = Image.Type.Sliced;
                    bg.raycastTarget = true; // Supports tap-to-detonate when Blast 3x3 is armed!
                    _cellBgImages[r, c] = bg;

                    var cellBtn = cellGo.AddComponent<Button>();
                    cellBtn.transition = Selectable.Transition.None;
                    cellBtn.onClick.AddListener(() => HandleBoardCellTapped(cr, cc));

                    var tileGo = CreateUiObject("Tile", cellGo.transform);
                    StretchFull(tileGo, 2f);
                    var tileImg = tileGo.AddComponent<Image>();
                    tileImg.raycastTarget = false;
                    tileImg.enabled = false;
                    _cellTileImages[r, c] = tileImg;

                    // Golden Amber Gem overlay sprite (for CellAmberGem)
                    var ovGo = CreateUiObject("GemOverlay", cellGo.transform);
                    StretchFull(ovGo, 6f);
                    var ovImg = ovGo.AddComponent<Image>();
                    ovImg.preserveAspect = true;
                    ovImg.raycastTarget = false;
                    ovImg.enabled = false;
                    _cellOverlayImages[r, c] = ovImg;

                    var prevGo = CreateUiObject("Preview", cellGo.transform);
                    StretchFull(prevGo, 3f);
                    var prevImg = prevGo.AddComponent<Image>();
                    prevImg.sprite = _roundedSprite;
                    prevImg.type = Image.Type.Sliced;
                    prevImg.raycastTarget = false;
                    prevImg.enabled = false;
                    _cellPreviewImages[r, c] = prevImg;
                }
            }
        }

        // =========================================================================
        // MODALS (RESULT + REVIVE / BOOSTER REFILL / SETTINGS WITH AD PRIVACY)
        // =========================================================================

        private void BuildModals()
        {
            _modalBackdrop = CreateUiObject("ModalBackdrop", _safeRoot);
            StretchFull(_modalBackdrop);
            var mbImg = _modalBackdrop.AddComponent<Image>();
            mbImg.color = new Color(0.059f, 0.090f, 0.145f, 0.64f);
            var mbBtn = _modalBackdrop.AddComponent<Button>();
            mbBtn.onClick.AddListener(CloseAllModals);
            _modalBackdrop.SetActive(false);

            BuildResultModal();
            BuildRefillModal();
            BuildSettingsModal();
            BuildMandatoryUpdateModal();
        }

        private GameObject CreateModalShell(string name, float width, float height, string title, Action onClose)
        {
            var card = CreateCard(name, _safeRoot,
                Color.white, new Color(0.976f, 0.968f, 0.945f, 1f), ColCardBorder,
                0.055f, 0.008f, 0.02f, 0.12f);
            var rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = Vector2.zero;

            var titleTmp = CreateTmp("ModalTitle", card.transform, title, _fontDisplay, 38f, ColInkDark, TextAlignmentOptions.MidlineLeft, false);
            AnchorBox(titleTmp.gameObject, 0f, 1f, 1f, 1f, -44f, -60f, -156f, 52f);

            // Corner-anchored Close X button (explicit sizeDelta, zero AspectRatioFitter!)
            var closeBtn = CreateTactileButton("CloseBtn", card.transform,
                new Color(0.95f, 0.94f, 0.91f, 1f), new Color(0.89f, 0.87f, 0.82f, 1f),
                new Color(0.79f, 0.75f, 0.68f, 1f), 0.38f, 0.10f, onClose);
            var crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 1f); crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 1f);
            crt.sizeDelta = new Vector2(72f, 72f);
            crt.anchoredPosition = new Vector2(-30f, -26f);
            CreateTmp("X", closeBtn.transform, "X", _fontDisplay, 30f, ColInkDark, TextAlignmentOptions.Center, true);

            card.SetActive(false);
            return card;
        }

        private void BuildResultModal()
        {
            _resultModal = CreateModalShell("ResultModal", 920f, 1020f, "Stage Summary", CloseAllModals);

            var iconGo = CreateUiObject("ResIcon", _resultModal.transform);
            AnchorBox(iconGo, 0.5f, 1f, 0.5f, 1f, 0f, -196f, 152f, 152f);
            _resultIconImage = iconGo.AddComponent<Image>();
            _resultIconImage.preserveAspect = true;
            _resultIconImage.raycastTarget = false;

            // 1-3 Stars Row
            _resultStarsRow = CreateUiObject("ResStarsRow", _resultModal.transform);
            AnchorBox(_resultStarsRow, 0.5f, 1f, 0.5f, 1f, 0f, -310f, 280f, 68f);
            for (int s = 0; s < 3; s++)
            {
                var sg = CreateUiObject($"RStar_{s}", _resultStarsRow.transform);
                AnchorBox(sg, 0.5f, 0.5f, 0.5f, 0.5f, (s - 1) * 86f, s == 1 ? 8f : 0f, 64f, 64f);
                var si = sg.AddComponent<Image>();
                si.sprite = BlockGridUtilityIcons.Get(BlockGridIconKind.StarFilled);
                si.raycastTarget = false;
                _resultStarIcons[s] = si;
            }

            _resultTitleText = CreateTmp("ResHeadline", _resultModal.transform, "STAGE CLEARED!", _fontDisplay, 42f, new Color(0.06f, 0.45f, 0.25f, 1f), TextAlignmentOptions.Center, false);
            AnchorBox(_resultTitleText.gameObject, 0f, 1f, 1f, 1f, 0f, -386f, -64f, 52f);

            _resultSubText = CreateTmp("ResSub", _resultModal.transform, "Calm focus and crisp woodoku harmony.", _fontUi, 23f, ColInkSub, TextAlignmentOptions.Center, false);
            AnchorBox(_resultSubText.gameObject, 0f, 1f, 1f, 1f, 0f, -438f, -80f, 36f);

            var statCard = CreateCard("ResStatCard", _resultModal.transform,
                new Color(0.968f, 0.960f, 0.937f, 1f), new Color(0.937f, 0.925f, 0.894f, 1f), ColCardBorder, 0.14f, 0.014f, 0f, 0.08f);
            AnchorBox(statCard, 0.5f, 1f, 0.5f, 1f, 0f, -534f, 780f, 114f);
            _resultStatsText = CreateTmp("ResStats", statCard.transform, "SCORE 820  |  CLEARS 9  |  +140 COINS", _fontMono, 26f, ColInkDark, TextAlignmentOptions.Center, true);

            // Opt-in Rewarded Revive Button (visible on No Moves Game Over, 1x/run!)
            _resultReviveBtn = CreateTactileButton("ResReviveBtn", _resultModal.transform,
                ColCobaltTop, ColCobaltBot, new Color(0.55f, 0.82f, 1f, 0.5f), 0.26f, 0.12f, HandleReviveWithAd);
            AnchorBox(_resultReviveBtn.gameObject, 0.5f, 0f, 0.5f, 0f, 0f, 344f, 780f, 92f);
            CreateTmp("RevLbl", _resultReviveBtn.transform, "REVIVE: 3x3 ZEN BLAST (WATCH AD)", _fontDisplay, 26f, Color.white, TextAlignmentOptions.Center, true);

            // Opt-in Rewarded 2X Coins Button
            _resultDoubleBtn = CreateTactileButton("ResDoubleBtn", _resultModal.transform,
                ColGoldTop, ColGoldBot, new Color(1f, 0.88f, 0.55f, 0.5f), 0.26f, 0.12f, HandleDoubleResultCoinsWithAd);
            AnchorBox(_resultDoubleBtn.gameObject, 0.5f, 0f, 0.5f, 0f, 0f, 344f, 780f, 92f);
            _resultDoubleBtnText = CreateTmp("DblLbl", _resultDoubleBtn.transform, "CLAIM 2X COINS (WATCH AD)", _fontDisplay, 26f, Color.white, TextAlignmentOptions.Center, true);

            // Primary Next / Play Again Button (triggers cooldown interstitial AFTER acknowledgment!)
            _resultPrimaryBtn = CreateTactileButton("ResPrimaryBtn", _resultModal.transform,
                ColEmeraldTop, ColEmeraldBot, new Color(0.45f, 0.94f, 0.66f, 0.5f), 0.26f, 0.13f, () =>
                {
                    CloseAllModals();
                    _adMob?.SetGameplayActive(false);
                    _adMob?.OnMatchResultAcknowledged("post_match_interstitial");
                    if (_activeMode == GameMode.SoloSaga) StartJourneyLevel(_profile.sagaLevel);
                    else if (_activeMode == GameMode.DailyPuzzle) ShowHubTab(HubTab.Daily);
                    else StartGame(_activeMode);
                });
            AnchorBox(_resultPrimaryBtn.gameObject, 0.5f, 0f, 0.5f, 0f, 0f, 224f, 780f, 102f);
            _resultPrimaryBtnText = CreateTmp("ResPrimLbl", _resultPrimaryBtn.transform, "NEXT LEVEL", _fontDisplay, 32f, Color.white, TextAlignmentOptions.Center, true);

            var homeBtn = CreateTactileButton("ResHomeBtn", _resultModal.transform,
                Color.white, new Color(0.94f, 0.93f, 0.90f, 1f), ColCardBorder, 0.30f, 0.10f, () =>
                {
                    CloseAllModals();
                    _adMob?.SetGameplayActive(false);
                    _adMob?.OnMatchResultAcknowledged("post_match_interstitial");
                    ShowHubTab(HubTab.Home);
                });
            AnchorBox(homeBtn.gameObject, 0.5f, 0f, 0.5f, 0f, 0f, 104f, 780f, 82f);
            CreateTmp("ResHomeLbl", homeBtn.transform, "RETURN TO STUDIO HOME", _fontUi, 25f, ColInkDark, TextAlignmentOptions.Center, true);
        }

        private void BuildRefillModal()
        {
            _refillModal = CreateModalShell("RefillModal", 860f, 640f, "Refill Zen Booster", CloseAllModals);

            var icGo = CreateUiObject("RefillIco", _refillModal.transform);
            AnchorBox(icGo, 0.5f, 1f, 0.5f, 1f, 0f, -196f, 140f, 140f);
            _refillIconImage = icGo.AddComponent<Image>();
            _refillIconImage.preserveAspect = true;
            _refillIconImage.raycastTarget = false;

            _refillTitleText = CreateTmp("RTitle", _refillModal.transform, "ROTATE BOOSTER (+2)", _fontDisplay, 34f, ColInkDark, TextAlignmentOptions.Center, false);
            AnchorBox(_refillTitleText.gameObject, 0f, 1f, 1f, 1f, 0f, -304f, -64f, 44f);
            _refillSubText = CreateTmp("RSub", _refillModal.transform, "Restock 2 charges to keep your combo alive.", _fontUi, 22f, ColInkSub, TextAlignmentOptions.Center, false);
            AnchorBox(_refillSubText.gameObject, 0f, 1f, 1f, 1f, 0f, -352f, -80f, 34f);

            _refillAdBtn = CreateTactileButton("RefillAdBtn", _refillModal.transform, ColEmeraldTop, ColEmeraldBot, Color.clear, 0.28f, 0.12f, () =>
            {
                RequestRewardedAd("rewarded_booster_refill", () =>
                {
                    GrantBoosterCharges(_pendingRefillBooster, 2);
                    _sound.PlayVictory();
                    CloseAllModals();
                });
            });
            AnchorBox(_refillAdBtn.gameObject, 0.5f, 0f, 0.5f, 0f, 0f, 174f, 720f, 92f);
            CreateTmp("RAdLbl", _refillAdBtn.transform, "FREE +2 CHARGES (WATCH AD)", _fontDisplay, 25f, Color.white, TextAlignmentOptions.Center, true);

            _refillCoinBtn = CreateTactileButton("RefillCoinBtn", _refillModal.transform, ColGoldTop, ColGoldBot, Color.clear, 0.28f, 0.12f, () =>
            {
                if (_retention.Data.coins >= 120)
                {
                    _retention.Data.coins -= 120;
                    GrantBoosterCharges(_pendingRefillBooster, 2);
                    _sound.PlayCoinClink();
                    CloseAllModals();
                }
                else _sound.PlayWoodReject();
            });
            AnchorBox(_refillCoinBtn.gameObject, 0.5f, 0f, 0.5f, 0f, 0f, 64f, 720f, 84f);
            CreateTmp("RCoinLbl", _refillCoinBtn.transform, "BUY +2 CHARGES (120 COINS)", _fontDisplay, 24f, Color.white, TextAlignmentOptions.Center, true);
        }

        private void BuildSettingsModal()
        {
            _settingsModal = CreateModalShell("SettingsModal", 900f, 960f, "Studio Settings", CloseAllModals);

            var stack = CreateUiObject("SettingsStack", _settingsModal.transform);
            var srt = stack.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(44f, 44f);
            srt.offsetMax = new Vector2(-44f, -138f);

            var vlg = stack.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 20f;
            vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            var sfxBtn = CreateTactileButton("SfxToggle", stack.transform, Color.white, new Color(0.95f, 0.94f, 0.91f, 1f), ColCardBorder, 0.20f, 0.10f, () =>
            {
                _sound.SetSfxEnabled(!_sound.SfxEnabled);
                RefreshSettingsModalUi();
            });
            sfxBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 96f;
            _settingsSfxBtnText = CreateTmp("SfxLbl", sfxBtn.transform, "WOOD & MARIMBA SOUND: ON", _fontUi, 26f, ColInkDark, TextAlignmentOptions.Center, true);

            var hapBtn = CreateTactileButton("HapticsToggle", stack.transform, Color.white, new Color(0.95f, 0.94f, 0.91f, 1f), ColCardBorder, 0.20f, 0.10f, () =>
            {
                _sound.SetHapticsEnabled(!_sound.HapticsEnabled);
                RefreshSettingsModalUi();
            });
            hapBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 96f;
            _settingsHapticsBtnText = CreateTmp("HapLbl", hapBtn.transform, "TACTILE HAPTICS: ON", _fontUi, 26f, ColInkDark, TextAlignmentOptions.Center, true);

            // Privacy Policy + Mandatory Google UMP Ad Privacy Row
            var privRow = CreateUiObject("PrivacyRow", stack.transform);
            var privLe = privRow.AddComponent<LayoutElement>();
            privLe.preferredHeight = 96f;
            privLe.flexibleHeight = 0f;
            var phlg = privRow.AddComponent<HorizontalLayoutGroup>();
            phlg.spacing = 16f;
            phlg.childControlWidth = true; phlg.childControlHeight = true;
            phlg.childForceExpandWidth = true; phlg.childForceExpandHeight = true;

            var privBtn = CreateTactileButton("PrivacyBtn", privRow.transform,
                new Color(0.935f, 0.965f, 0.995f, 1f), new Color(0.885f, 0.935f, 0.985f, 1f), new Color(0.68f, 0.80f, 0.93f, 1f), 0.20f, 0.10f,
                () => Application.OpenURL(BlockGridBuildConfig.PrivacyPolicyUrl));
            CreateTmp("PrivLbl", privBtn.transform, "PRIVACY POLICY", _fontUi, 23f, new Color(0.09f, 0.30f, 0.62f, 1f), TextAlignmentOptions.Center, true);

            var adPrivBtn = CreateTactileButton("AdPrivacyBtn", privRow.transform,
                new Color(0.995f, 0.970f, 0.905f, 1f), new Color(0.965f, 0.920f, 0.815f, 1f), new Color(0.86f, 0.72f, 0.34f, 1f), 0.20f, 0.10f,
                () => { _sound.PlayUiTap(); _adMob?.OpenPrivacyOptionsForm(); });
            CreateTmp("AdPrivLbl", adPrivBtn.transform, "AD PRIVACY", _fontUi, 23f, new Color(0.55f, 0.34f, 0.02f, 1f), TextAlignmentOptions.Center, true);

            var resetBtn = CreateTactileButton("ResetDataBtn", stack.transform,
                new Color(0.992f, 0.937f, 0.937f, 1f), new Color(0.965f, 0.875f, 0.875f, 1f), new Color(0.89f, 0.64f, 0.64f, 1f), 0.20f, 0.10f, HandleResetLocalProgressClick);
            resetBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 96f;
            _settingsResetSurface = resetBtn.GetComponent<BlockGridCardSurface>();
            _settingsResetBtnText = CreateTmp("ResetLbl", resetBtn.transform, "RESET LOCAL PROGRESS", _fontUi, 25f, new Color(0.72f, 0.14f, 0.14f, 1f), TextAlignmentOptions.Center, true);

            var verTmp = CreateTmp("VerInfo", stack.transform, $"Block Grid Zen  v{BlockGridBuildConfig.AndroidVersionName}  -  Kyoto Tactile Craft Studio", _fontUi, 20f, ColInkSub, TextAlignmentOptions.Center, false);
            verTmp.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
        }

        private void BuildMandatoryUpdateModal()
        {
            // Full-bleed edge-to-edge non-dismissible backdrop (no click listener, no Close X, blocks all taps beneath)
            _mandatoryUpdateBackdrop = CreateUiObject("MandatoryUpdateBackdrop", _canvas.transform);
            StretchFull(_mandatoryUpdateBackdrop);
            var bgImg = _mandatoryUpdateBackdrop.AddComponent<Image>();
            bgImg.color = new Color(0.059f, 0.090f, 0.145f, 0.84f);
            bgImg.raycastTarget = true;
            _mandatoryUpdateBackdrop.SetActive(false);

            _mandatoryUpdateModal = CreateCard("MandatoryUpdateModal", _mandatoryUpdateBackdrop.transform,
                Color.white, new Color(0.976f, 0.968f, 0.945f, 1f), ColCardBorder,
                0.055f, 0.008f, 0.02f, 0.12f);
            var rt = _mandatoryUpdateModal.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(880f, 680f);
            rt.anchoredPosition = Vector2.zero;

            var iconGo = CreateUiObject("UpdateIcon", _mandatoryUpdateModal.transform);
            var irt = iconGo.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.5f, 1f);
            irt.anchorMax = new Vector2(0.5f, 1f);
            irt.pivot = new Vector2(0.5f, 1f);
            irt.sizeDelta = new Vector2(148f, 148f);
            irt.anchoredPosition = new Vector2(0f, -52f);
            var iImg = iconGo.AddComponent<Image>();
            iImg.preserveAspect = true;
            iImg.raycastTarget = false;
            var crown = Resources.Load<Sprite>("Art/Icons/icon_crown_kintsugi") ?? Resources.Load<Sprite>("Art/Icons/icon_daily_gift");
            if (crown != null) iImg.sprite = crown;

            var titleTmp = CreateTmp("UpdateTitle", _mandatoryUpdateModal.transform, "Update Required", _fontDisplay, 46f, ColInkDark, TextAlignmentOptions.Center, false);
            AnchorBox(titleTmp.gameObject, 0f, 1f, 1f, 1f, 0f, -252f, -96f, 68f);

            _mandatoryUpdateSubText = CreateTmp("UpdateDesc", _mandatoryUpdateModal.transform,
                "A newer version of Block Grid Zen is available on Google Play. Please update to keep playing.",
                _fontUi, 28f, ColInkSub, TextAlignmentOptions.Center, false);
            _mandatoryUpdateSubText.textWrappingMode = TextWrappingModes.Normal;
            AnchorBox(_mandatoryUpdateSubText.gameObject, 0f, 1f, 1f, 1f, 0f, -384f, -120f, 148f);

            var btnRow = CreateUiObject("UpdateBtnRow", _mandatoryUpdateModal.transform);
            AnchorBox(btnRow, 0f, 0f, 1f, 0f, 0f, 114f, -96f, 118f);
            var hlg = btnRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 22f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var exitBtn = CreateTactileButton("UpdateCancelExitBtn", btnRow.transform,
                new Color(0.992f, 0.937f, 0.937f, 1f), new Color(0.960f, 0.870f, 0.870f, 1f),
                new Color(0.875f, 0.610f, 0.610f, 1f), 0.22f, 0.12f,
                () =>
                {
                    _sound?.PlayUiTap();
                    _mandatoryUpdate?.CancelAndExitApp();
                });
            CreateTmp("ExitLbl", exitBtn.transform, "CANCEL / EXIT", _fontDisplay, 26f, new Color(0.68f, 0.12f, 0.12f, 1f), TextAlignmentOptions.Center, true);

            var updateNowBtn = CreateTactileButton("UpdateNowBtn", btnRow.transform,
                ColEmeraldTop, ColEmeraldBot, new Color(0.035f, 0.365f, 0.205f, 1f), 0.22f, 0.12f,
                () =>
                {
                    _sound?.PlayUiTap();
                    _mandatoryUpdate?.TriggerStoreUpdate();
                });
            CreateTmp("UpdLbl", updateNowBtn.transform, "UPDATE NOW", _fontDisplay, 28f, Color.white, TextAlignmentOptions.Center, true);

            _mandatoryUpdateModal.SetActive(false);
        }

        private void ShowMandatoryUpdatePopup(string requiredVersionLabel)
        {
            if (_mandatoryUpdateBackdrop == null || _mandatoryUpdateModal == null) return;
            if (_mandatoryUpdateSubText != null)
            {
                _mandatoryUpdateSubText.text = string.IsNullOrWhiteSpace(requiredVersionLabel)
                    ? "A newer version of Block Grid Zen is available on Google Play. Please update to keep playing."
                    : $"A newer version of Block Grid Zen ({requiredVersionLabel}) is available on Google Play. Please update to keep playing.";
            }
            _mandatoryUpdateBackdrop.transform.SetAsLastSibling();
            _mandatoryUpdateBackdrop.SetActive(true);
            _mandatoryUpdateModal.SetActive(true);
            _adMob?.SetModalOverlayOpen(true);
        }

        // =========================================================================
        // NAVIGATION & HUB VIEW REFRESH
        // =========================================================================

        private void ShowHubTab(HubTab tab)
        {
            CloseAllModals();
            _inGameplay = false;
            _activeTab = tab;
            _hubScreen.SetActive(true);
            _gameplayScreen.SetActive(false);

            for (int i = 0; i < 4; i++)
            {
                bool active = i == (int)tab;
                _tabViews[i].SetActive(active);
                _navSurfaces[i].Configure(
                    active ? new Color(0.90f, 0.97f, 0.93f, 1f) : Color.clear,
                    active ? new Color(0.83f, 0.94f, 0.88f, 1f) : Color.clear,
                    active ? new Color(0.14f, 0.58f, 0.34f, 0.6f) : Color.clear,
                    0.28f, active ? 0.014f : 0f, active ? 0.03f : 0f, null, 0.08f);
                Color col = active ? new Color(0.06f, 0.44f, 0.24f, 1f) : ColInkSub;
                _navIcons[i].color = col;
                _navLabels[i].color = col;
            }

            // Adaptive Banner allowed strictly on non-gameplay hub tabs (auto-hidden when any modal opens!)
            EssAdScreen adScreen = tab == HubTab.Studio ? EssAdScreen.Shop : (tab == HubTab.Daily ? EssAdScreen.Leagues : EssAdScreen.Lobby);
            _adMob?.SetScreenContext(adScreen);
            _adMob?.SetModalOverlayOpen(false);
            UpdateScreenWakeLock();

            ApplyActiveThemeVisuals();
            RefreshAllHubViews();
        }

        private void RefreshAllHubViews()
        {
            var curLv = BlockGridEngine.GetLevelDef(_profile.sagaLevel);
            var chap = BlockGridEngine.Chapters[curLv.ChapterIndex];

            _headerCoinsText.text = _retention.Data.coins.ToString("N0");
            _headerStarsText.text = $"{GetTotalJourneyStars()}/75";
            _headerRankText.text = chap.Name.ToUpperInvariant();

            _homeChapterBadgeText.text = $"CH {chap.ChapterIndex + 1}: {chap.Name.ToUpperInvariant()}  -  LEVEL {curLv.LevelNumber}";
            _homeHeroSubText.text = $"LEVEL {curLv.LevelNumber}  -  {curLv.GetObjectiveSummary()}";
            _homeBestScoreText.text = _profile.bestEndlessScore.ToString("N0");
            _homeStreakText.text = _retention.Data.streakCount.ToString();
            _homeTrophiesText.text = $"{_profile.claimedTrophyIds.Count} / {Trophies.Length}";

            bool dailyDone = _profile.completedDailyDates.Contains(GetTodayDateKey());
            _homeDailyStatusText.text = dailyDone ? "TODAY'S SEAL EARNED  -  REPLAY FOR FUN" : "EARN TODAY'S CALENDAR TROPHY SEAL";

            bool canDaily = _retention.CanClaimDailyReward(DateTime.Now);
            bool canSpin = _dailyHooks.CanSpinFreeToday(DateTime.UtcNow);
            bool canBucket = _dailyHooks.GetCoinBucketSnapshot(DateTime.UtcNow).AccumulatedCoins >= 25;
            if (_navDailyDot != null) _navDailyDot.SetActive(!dailyDone || canDaily || canSpin || canBucket);
            if (_navStudioDot != null) _navStudioDot.SetActive(GetClaimableTrophyCount() > 0);

            if (_activeTab == HubTab.Journey) RebuildJourneyTab();
            else if (_activeTab == HubTab.Daily) RefreshDailyTabUi();
            else if (_activeTab == HubTab.Studio) RebuildStudioTab();
        }

        private void RefreshDailyTabUi()
        {
            string todayKey = GetTodayDateKey();
            bool dailyDone = _profile.completedDailyDates.Contains(todayKey);
            _dailyPuzzleBtnText.text = dailyDone ? "REPLAY" : "PLAY TODAY";

            // Rebuild Monthly Calendar Grid
            ClearChildren(_dailyCalendarGridRoot);
            DateTime now = DateTime.Now;
            int daysInMonth = DateTime.DaysInMonth(now.Year, now.Month);
            for (int d = 1; d <= daysInMonth; d++)
            {
                string key = $"{now.Year:0000}-{now.Month:00}-{d:00}";
                bool stamped = _profile.completedDailyDates.Contains(key);
                bool isToday = d == now.Day;
                var cell = CreateCard($"Day_{d}", _dailyCalendarGridRoot,
                    stamped ? ColEmeraldTop : (isToday ? new Color(0.99f, 0.94f, 0.80f, 1f) : new Color(0.95f, 0.94f, 0.91f, 1f)),
                    stamped ? ColEmeraldBot : (isToday ? new Color(0.96f, 0.88f, 0.65f, 1f) : new Color(0.92f, 0.90f, 0.86f, 1f)),
                    isToday ? ColGoldTop : Color.clear, 0.28f, isToday ? 0.035f : 0f, 0.04f, 0.06f);
                CreateTmp("N", cell.transform, d.ToString(), _fontMono, 18f, stamped ? Color.white : ColInkDark, TextAlignmentOptions.Center, true);
            }

            int monthDone = GetCompletedDaysThisMonth();
            _dailyMonthProgressText.text = $"MONTHLY TROPHY: {monthDone} / 12 DAYS STAMPED";
            _dailyMonthProgressFill.fillAmount = Mathf.Clamp01(monthDone / 12f);

            // 7-Day Streak Strip
            int cycleDay = Mathf.Clamp(_retention.Data.cycleDay, 1, 7);
            bool canClaim = _retention.CanClaimDailyReward(DateTime.Now);
            _dailyStreakHeaderText.text = $"7-DAY ZEN STREAK  (CURRENT STREAK: {_retention.Data.streakCount} DAYS)";
            for (int d = 0; d < 7; d++)
            {
                bool past = (d + 1) < cycleDay || ((d + 1) == cycleDay && !canClaim);
                bool activeToday = (d + 1) == cycleDay && canClaim;
                _streakDayCards[d].Configure(
                    past ? new Color(0.87f, 0.96f, 0.90f, 1f) : (activeToday ? new Color(0.99f, 0.94f, 0.80f, 1f) : new Color(0.96f, 0.95f, 0.92f, 1f)),
                    past ? new Color(0.80f, 0.92f, 0.85f, 1f) : (activeToday ? new Color(0.96f, 0.86f, 0.60f, 1f) : new Color(0.92f, 0.90f, 0.86f, 1f)),
                    activeToday ? ColGoldTop : (past ? ColEmeraldTop : ColCardBorder),
                    0.20f, activeToday ? 0.025f : 0.014f, 0.04f, null, 0.08f);
            }
            var tier = RetentionManager.DailyCalendar[cycleDay - 1];
            _dailyClaimBtn.interactable = canClaim;
            _dailyDoubleAdBtn.interactable = canClaim;
            _dailyClaimBtnText.text = canClaim ? $"CLAIM +{tier.coins}" : "CLAIMED TODAY";

            // Spinning Wheel
            bool canFreeSpin = _dailyHooks.CanSpinFreeToday(DateTime.UtcNow);
            _wheelSpinBtn.interactable = canFreeSpin && !_luckyWheelView.IsSpinning;
            _wheelSpinBtnText.text = canFreeSpin ? "FREE SPIN" : "FREE USED";
            _wheelAdSpinBtn.interactable = !_luckyWheelView.IsSpinning;

            // Coin Bucket
            var snap = _dailyHooks.GetCoinBucketSnapshot(DateTime.UtcNow);
            _bucketStatusText.text = $"{snap.AccumulatedCoins} / {snap.MaxCapacityCoins} Coins ready to collect";
            _bucketProgressFill.fillAmount = Mathf.Max(0.06f, snap.FillRatio);
            bool canCollect = snap.AccumulatedCoins >= 25;
            _bucketClaimBtn.interactable = canCollect;
            _bucketAdDoubleBtn.interactable = canCollect;
            _bucketClaimBtnText.text = canCollect ? $"COLLECT +{snap.AccumulatedCoins}" : "FILLING...";
        }

        // =========================================================================
        // GAMEPLAY LAUNCH, MODES, POWER-UPS & DRAG-AND-DROP
        // =========================================================================

        private void StartJourneyLevel(int levelNumber)
        {
            _activeJourneyLevel = Mathf.Clamp(levelNumber, 1, 25);
            StartGame(GameMode.SoloSaga);
        }

        private void StartDailyPuzzle()
        {
            _activeDailyDateKey = GetTodayDateKey();
            StartGame(GameMode.DailyPuzzle);
        }

        private void RestartCurrentMode()
        {
            if (_activeMode == GameMode.SoloSaga) StartJourneyLevel(_activeJourneyLevel);
            else if (_activeMode == GameMode.DailyPuzzle) StartDailyPuzzle();
            else StartGame(_activeMode);
        }

        private void StartGame(GameMode mode)
        {
            CloseAllModals();
            _inGameplay = true;
            _activeMode = mode;
            _roundEnded = false;
            _reviveUsedThisRun = false;
            _doubledResultCoins = false;
            _blastTargetingArmed = false;
            _sessionCoinsEarned = 0;
            _trayDealCounter = 0;
            _blitzTimeRemaining = BlitzDurationSec;
            if (_blastHintPill != null) _blastHintPill.SetActive(false);

            _engine = new BlockGridEngine(GridSize, 0);
            if (mode == GameMode.SoloSaga)
            {
                var def = BlockGridEngine.GetLevelDef(_activeJourneyLevel);
                _engine.ApplyLevelSetup(def);
            }
            else if (mode == GameMode.DailyPuzzle)
            {
                if (string.IsNullOrEmpty(_activeDailyDateKey)) _activeDailyDateKey = GetTodayDateKey();
                _engine.ApplyDailyPuzzleSetup(_activeDailyDateKey, out _, out _, out _);
            }

            _hubScreen.SetActive(false);
            _gameplayScreen.SetActive(true);
            _adMob?.SetScreenContext(EssAdScreen.Gameplay); // Hard-locked ZERO banner in Gameplay!
            _safeAreaFitter?.SetExtraBottomPx(0);
            UpdateScreenWakeLock();

            ApplyActiveThemeVisuals();
            DealFreshTray();
            RefreshBoardVisuals();
            RefreshGameplayHud();
            RefreshBoosterDockUi();
        }

        private void ApplyActiveThemeVisuals()
        {
            var theme = GetActiveTheme();
            Sprite activeTile = GetTileSprite(theme.Id);

            foreach (var img in _homeMosaicTiles)
                if (img != null) img.sprite = activeTile;

            bool darkBoard = theme.Id == "obsidian_gem" || theme.Id == "walnut_brass";
            Color frameTop = theme.Id == "obsidian_gem" ? new Color(0.14f, 0.19f, 0.28f, 1f)
                : theme.Id == "walnut_brass" ? new Color(0.28f, 0.18f, 0.11f, 1f)
                : theme.Id == "sakura_porcelain" ? new Color(0.96f, 0.90f, 0.92f, 1f)
                : new Color(0.914f, 0.878f, 0.816f, 1f);
            Color frameBot = theme.Id == "obsidian_gem" ? new Color(0.09f, 0.13f, 0.20f, 1f)
                : theme.Id == "walnut_brass" ? new Color(0.19f, 0.12f, 0.07f, 1f)
                : theme.Id == "sakura_porcelain" ? new Color(0.91f, 0.84f, 0.87f, 1f)
                : new Color(0.855f, 0.808f, 0.725f, 1f);
            Color frameBorder = theme.Id == "walnut_brass" ? new Color(0.80f, 0.62f, 0.26f, 0.85f)
                : darkBoard ? new Color(0.28f, 0.36f, 0.50f, 1f)
                : new Color(0.75f, 0.69f, 0.59f, 1f);

            _homeMosaicFrame?.Configure(frameTop, frameBot, frameBorder, 0.10f, 0.014f, 0.04f, null, 0.08f);
            _boardOuterSurface?.Configure(frameTop, frameBot, frameBorder, 0.045f, 0.010f, 0.022f, null, 0.08f);

            Color subA = theme.Id == "obsidian_gem" ? new Color(0.19f, 0.25f, 0.36f, 1f)
                : theme.Id == "walnut_brass" ? new Color(0.36f, 0.25f, 0.17f, 1f)
                : theme.Id == "sakura_porcelain" ? new Color(0.99f, 0.96f, 0.97f, 1f)
                : new Color(0.960f, 0.942f, 0.908f, 1f);
            Color subB = theme.Id == "obsidian_gem" ? new Color(0.14f, 0.19f, 0.29f, 1f)
                : theme.Id == "walnut_brass" ? new Color(0.29f, 0.20f, 0.13f, 1f)
                : theme.Id == "sakura_porcelain" ? new Color(0.94f, 0.88f, 0.90f, 1f)
                : new Color(0.898f, 0.865f, 0.804f, 1f);

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (_cellBgImages[r, c] != null)
                    {
                        bool alt = (((r / 3) + (c / 3)) % 2) == 1;
                        _cellBgImages[r, c].color = alt ? subB : subA;
                    }
                }
            }

            if (_engine != null)
            {
                RefreshBoardVisuals();
                RenderAllTraySlots();
            }
        }

        private void RefreshGameplayHud()
        {
            if (_engine == null) return;
            _hudScoreText.text = _engine.Score.ToString("N0");
            _hudComboText.text = $"x{Mathf.Max(1, _engine.ComboStreak + 1)}";

            if (_activeMode == GameMode.SoloSaga)
            {
                var def = BlockGridEngine.GetLevelDef(_activeJourneyLevel);
                _hudModeText.text = $"JOURNEY LV {def.LevelNumber}";
                if (def.ObjectiveType == ZenLevelObjectiveType.ShatterStones)
                {
                    _hudGoalLabelText.text = "STONES";
                    _hudGoalValueText.text = $"{_engine.TotalStonesCleared} / {def.TargetStones}";
                    _hudProgressFill.fillAmount = Mathf.Clamp01(_engine.TotalStonesCleared / (float)Mathf.Max(1, def.TargetStones));
                }
                else if (def.ObjectiveType == ZenLevelObjectiveType.CollectGems)
                {
                    _hudGoalLabelText.text = "AMBER GEMS";
                    _hudGoalValueText.text = $"{_engine.TotalGemsCollected} / {def.TargetGems}";
                    _hudProgressFill.fillAmount = Mathf.Clamp01(_engine.TotalGemsCollected / (float)Mathf.Max(1, def.TargetGems));
                }
                else if (def.ObjectiveType == ZenLevelObjectiveType.GrandmasterMix)
                {
                    _hudGoalLabelText.text = "GEMS + STONES";
                    int cur = _engine.TotalGemsCollected + _engine.TotalStonesCleared;
                    int tot = def.TargetGems + def.TargetStones;
                    _hudGoalValueText.text = $"{cur} / {tot}";
                    _hudProgressFill.fillAmount = Mathf.Clamp01(cur / (float)Mathf.Max(1, tot));
                }
                else
                {
                    _hudGoalLabelText.text = def.TargetCombos > 0 ? $"GOAL ({_engine.MultiClearCount}/{def.TargetCombos} CMB)" : "GOAL";
                    _hudGoalValueText.text = def.TargetScore.ToString("N0");
                    _hudProgressFill.fillAmount = Mathf.Clamp01(_engine.Score / (float)Mathf.Max(1, def.TargetScore));
                }
            }
            else if (_activeMode == GameMode.DailyPuzzle)
            {
                _hudModeText.text = $"DAILY {DateTime.Now:MMM dd}".ToUpperInvariant();
                _hudGoalLabelText.text = "GEMS + STONES";
                int cur = _engine.TotalGemsCollected + _engine.TotalStonesCleared;
                int tot = Mathf.Max(1, _engine.TargetGems + _engine.TargetStones);
                _hudGoalValueText.text = $"{cur} / {tot}";
                _hudProgressFill.fillAmount = Mathf.Clamp01(cur / (float)tot);
            }
            else if (_activeMode == GameMode.ZenBlitz)
            {
                _hudModeText.text = "ZEN BLITZ 90s";
                _hudGoalLabelText.text = "TIME LEFT";
                int secs = Mathf.CeilToInt(_blitzTimeRemaining);
                _hudGoalValueText.text = $"{secs / 60:00}:{secs % 60:00}";
                _hudGoalValueText.color = secs <= 15 ? new Color(0.85f, 0.14f, 0.18f, 1f) : new Color(0.06f, 0.46f, 0.25f, 1f);
                _hudProgressFill.fillAmount = Mathf.Clamp01(_blitzTimeRemaining / BlitzDurationSec);
            }
            else
            {
                _hudModeText.text = "ENDLESS ZEN";
                int best = Mathf.Max(_profile.bestEndlessScore, _engine.Score);
                _hudGoalLabelText.text = "BEST";
                _hudGoalValueText.text = best.ToString("N0");
                _hudGoalValueText.color = new Color(0.06f, 0.46f, 0.25f, 1f);
                _hudProgressFill.fillAmount = best > 0 ? Mathf.Clamp01(_engine.Score / (float)best) : 0f;
            }
        }

        private void RefreshBoosterDockUi()
        {
            if (_boostRotateCountText != null) _boostRotateCountText.text = _profile.rotateCharges > 0 ? $"x{_profile.rotateCharges}" : "+GET";
            if (_boostBlastCountText != null) _boostBlastCountText.text = _profile.blastCharges > 0 ? $"x{_profile.blastCharges}" : "+GET";
            if (_boostSwapCountText != null) _boostSwapCountText.text = _profile.swapCharges > 0 ? $"x{_profile.swapCharges}" : "+GET";
            if (_boostBlastSurface != null)
            {
                _boostBlastSurface.Configure(
                    _blastTargetingArmed ? new Color(1f, 0.92f, 0.72f, 1f) : Color.white,
                    _blastTargetingArmed ? new Color(0.98f, 0.82f, 0.44f, 1f) : new Color(0.955f, 0.942f, 0.908f, 1f),
                    _blastTargetingArmed ? ColGoldTop : ColCardBorder, 0.22f, _blastTargetingArmed ? 0.025f : 0.014f, 0.09f, null, 0.14f);
            }
        }

        private void HandleBoosterClick(BoosterKind kind)
        {
            if (_roundEnded || _engine == null) return;
            _sound.PlayUiTap();

            int charges = kind == BoosterKind.Rotate ? _profile.rotateCharges
                : kind == BoosterKind.Blast3x3 ? _profile.blastCharges : _profile.swapCharges;

            if (charges <= 0)
            {
                OpenRefillModal(kind);
                return;
            }

            if (kind == BoosterKind.Rotate)
            {
                if (BlockGridEngine.RotateTrayPieces(_trayPieces))
                {
                    _profile.rotateCharges--;
                    _sound.PlayWoodPickup();
                    SaveProfile();
                    RenderAllTraySlots();
                    RefreshBoosterDockUi();
                    ShowComboBannerText("TRAY ROTATED 90 DEG!");
                }
            }
            else if (kind == BoosterKind.Swap)
            {
                _profile.swapCharges--;
                _blastTargetingArmed = false;
                if (_blastHintPill != null) _blastHintPill.SetActive(false);
                DealFreshTray();
                _sound.PlayClear(1, 1);
                SaveProfile();
                RefreshBoosterDockUi();
                ShowComboBannerText("FRESH TRAY DEALT!");
            }
            else if (kind == BoosterKind.Blast3x3)
            {
                _blastTargetingArmed = !_blastTargetingArmed;
                if (_blastHintPill != null) _blastHintPill.SetActive(_blastTargetingArmed);
                RefreshBoosterDockUi();
            }
        }

        private void HandleBoardCellTapped(int row, int col)
        {
            if (!_blastTargetingArmed || _roundEnded || _engine == null) return;
            if (_profile.blastCharges <= 0) { _blastTargetingArmed = false; return; }

            var cleared = _engine.ApplyZenBlast3x3(row, col, out int stones, out int gems);
            if (cleared.Count == 0)
            {
                _sound.PlayWoodReject();
                return;
            }

            _profile.blastCharges--;
            _profile.totalStonesCleared += stones;
            _profile.totalGemsCollected += gems;
            _blastTargetingArmed = false;
            if (_blastHintPill != null) _blastHintPill.SetActive(false);

            _sound.PlayClear(3, 2);
            SpawnParticleBurstAtCell(row, col, ColGoldTop);
            SaveProfile();
            RefreshBoardVisuals();
            RefreshGameplayHud();
            RefreshBoosterDockUi();
            RenderAllTraySlots();
            ShowComboBannerText($"ZEN BLAST 3x3!  -{cleared.Count} TILES");

            if ((_activeMode == GameMode.SoloSaga || _activeMode == GameMode.DailyPuzzle) && _engine.IsObjectiveComplete())
            {
                HandleObjectiveVictory();
            }
        }

        private void OpenRefillModal(BoosterKind kind)
        {
            _pendingRefillBooster = kind;
            CloseAllModals();
            _modalBackdrop.SetActive(true);
            _refillModal.SetActive(true);
            _adMob?.SetModalOverlayOpen(true);

            string iconKey = kind == BoosterKind.Rotate ? "boost_rotate" : kind == BoosterKind.Blast3x3 ? "boost_blast" : "boost_swap";
            string title = kind == BoosterKind.Rotate ? "ROTATE BOOSTER (+2)" : kind == BoosterKind.Blast3x3 ? "ZEN BLAST 3x3 (+2)" : "SWAP TRAY (+2)";
            _refillIconImage.sprite = _iconSprites.TryGetValue(iconKey, out var sp) ? sp : null;
            _refillTitleText.text = title;
            _refillSubText.text = $"You have {_retention.Data.coins:N0} Coins. Watch a short ad for 2 FREE charges!";
        }

        private void GrantBoosterCharges(BoosterKind kind, int amount)
        {
            if (kind == BoosterKind.Rotate) _profile.rotateCharges += amount;
            else if (kind == BoosterKind.Blast3x3) _profile.blastCharges += amount;
            else _profile.swapCharges += amount;
            SaveProfile();
            RefreshBoosterDockUi();
            RefreshAllHubViews();
        }

        private void DealFreshTray()
        {
            _trayDealCounter++;
            string seed = $"zen_{_activeMode}_{_activeJourneyLevel}_{DateTime.UtcNow.Ticks}_{_trayDealCounter}";
            var dealt = _engine.GenerateFittingTray(seed, _trayDealCounter);
            for (int i = 0; i < 3; i++)
            {
                _trayPieces[i] = dealt[i];
            }
            RenderAllTraySlots();
        }

        private bool CanPieceFitAnywhere(BlockPiece piece)
        {
            if (piece == null || _engine == null) return false;
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    if (_engine.CanPlace(piece, r, c)) return true;
            return false;
        }

        private void RenderAllTraySlots()
        {
            Sprite activeTile = GetTileSprite(_retention.Data.equippedThemeId);
            for (int slot = 0; slot < 3; slot++)
            {
                ClearChildren(_trayPieceHolders[slot]);
                BlockPiece piece = _trayPieces[slot];
                if (piece == null) { _trayCanvasGroups[slot].alpha = 0.22f; continue; }

                bool fits = CanPieceFitAnywhere(piece);
                _trayCanvasGroups[slot].alpha = fits ? 1f : 0.42f;
                GetPieceBounds(piece, out int rows, out int cols);
                float miniSize = (rows >= 4 || cols >= 4) ? 40f : 48f;
                float miniGap = 4f;
                float pitch = miniSize + miniGap;
                float spanW = cols * miniSize + (cols - 1) * miniGap;
                float spanH = rows * miniSize + (rows - 1) * miniGap;

                foreach (var cell in piece.Cells)
                {
                    var tileGo = CreateUiObject($"Mini_{cell.Row}_{cell.Col}", _trayPieceHolders[slot]);
                    var trt = tileGo.GetComponent<RectTransform>();
                    trt.sizeDelta = new Vector2(miniSize, miniSize);
                    trt.anchoredPosition = new Vector2(-spanW * 0.5f + miniSize * 0.5f + cell.Col * pitch, spanH * 0.5f - miniSize * 0.5f - cell.Row * pitch);
                    var img = tileGo.AddComponent<Image>();
                    img.sprite = activeTile;
                    img.raycastTarget = false;
                }
            }
        }

        private void HandleBeginDrag(int slot, PointerEventData eventData)
        {
            if (_roundEnded || _trayPieces[slot] == null) return;
            if (_blastTargetingArmed) { _blastTargetingArmed = false; if (_blastHintPill != null) _blastHintPill.SetActive(false); RefreshBoosterDockUi(); }
            _draggingSlot = slot;
            _hoverValid = false;
            _trayCanvasGroups[slot].alpha = 0.20f;
            _sound.PlayWoodPickup();
            PopulateDragGhost(_trayPieces[slot]);
            _dragGhostRoot.gameObject.SetActive(true);
            UpdateDragPosition(eventData.position);
        }

        private void HandleDrag(int slot, PointerEventData eventData)
        {
            if (_draggingSlot != slot) return;
            UpdateDragPosition(eventData.position);
        }

        private void HandleEndDrag(int slot, PointerEventData eventData)
        {
            if (_draggingSlot != slot) return;
            UpdateDragPosition(eventData.position);

            BlockPiece piece = _trayPieces[slot];
            bool placed = false;

            if (_hoverValid && piece != null)
            {
                var outcome = _engine.PlacePiece(piece, _hoverRow, _hoverCol);
                if (outcome.Placed)
                {
                    placed = true;
                    _trayPieces[slot] = null;

                    if (outcome.TotalClears > 0)
                    {
                        _sound.PlayClear(outcome.TotalClears, outcome.ComboStreak);
                        _profile.totalLinesCleared += outcome.TotalClears;
                        _profile.totalStonesCleared += outcome.CrackedStonesCleared;
                        _profile.totalGemsCollected += outcome.GemsCollected;
                        if (outcome.BoardClearedBonus) _profile.totalBoardClears += 1;
                        if (outcome.TotalClears >= 2 || outcome.ComboStreak >= 2) _profile.totalMultiCombos += 1;

                        int bonusCoins = outcome.TotalClears * 8 + Mathf.Max(0, outcome.ComboStreak - 1) * 6 + outcome.GemsCollected * 5;
                        _sessionCoinsEarned += bonusCoins;
                        _retention.AwardGameplayProgress(bonusCoins, outcome.TotalClears * 10, outcome.PointsEarned / 4);

                        if (_activeMode == GameMode.ZenBlitz && (outcome.TotalClears >= 2 || outcome.ComboStreak >= 2))
                        {
                            _blitzTimeRemaining = Mathf.Min(BlitzDurationSec, _blitzTimeRemaining + 5f);
                            ShowComboBannerText($"COMBO x{outcome.ComboStreak}  +5s BONUS!");
                        }
                        else
                        {
                            ShowComboBanner(outcome);
                        }
                        SpawnParticleBurstAtCell(_hoverRow, _hoverCol, outcome.GemsCollected > 0 ? ColGoldTop : ColEmeraldTop);
                    }
                    else
                    {
                        _sound.PlayWoodPlace();
                    }

                    if (_activeMode == GameMode.EndlessZen && _engine.Score > _profile.bestEndlessScore)
                        _profile.bestEndlessScore = _engine.Score;
                    if (_activeMode == GameMode.ZenBlitz && _engine.Score > _profile.bestBlitzScore)
                        _profile.bestBlitzScore = _engine.Score;

                    SaveProfile();
                    RefreshBoardVisuals();
                    RefreshGameplayHud();

                    if (outcome.SagaGoalReached && (_activeMode == GameMode.SoloSaga || _activeMode == GameMode.DailyPuzzle))
                    {
                        HandleObjectiveVictory();
                    }
                    else
                    {
                        bool trayEmpty = _trayPieces[0] == null && _trayPieces[1] == null && _trayPieces[2] == null;
                        if (trayEmpty) DealFreshTray();
                        else RenderAllTraySlots();

                        if (!_engine.HasAnyValidMove(_trayPieces))
                        {
                            HandleNoMovesGameOver();
                        }
                    }
                }
            }

            if (!placed)
            {
                _sound.PlayWoodReject();
                RenderAllTraySlots();
            }

            _draggingSlot = -1;
            _hoverValid = false;
            _dragGhostRoot.gameObject.SetActive(false);
            ClearAllPreviews();
        }

        private void PopulateDragGhost(BlockPiece piece)
        {
            Sprite activeTile = GetTileSprite(_retention.Data.equippedThemeId);
            GetPieceBounds(piece, out int rows, out int cols);
            float pitch = CellSize + CellGap;
            float spanW = cols * CellSize + (cols - 1) * CellGap;
            float spanH = rows * CellSize + (rows - 1) * CellGap;

            for (int i = 0; i < _dragGhostTiles.Count; i++)
            {
                if (i < piece.Cells.Length)
                {
                    var c = piece.Cells[i];
                    var img = _dragGhostTiles[i];
                    img.sprite = activeTile;
                    img.color = new Color(1f, 1f, 1f, 0.94f);
                    img.GetComponent<RectTransform>().anchoredPosition = new Vector2(
                        -spanW * 0.5f + CellSize * 0.5f + c.Col * pitch,
                        spanH * 0.5f - CellSize * 0.5f - c.Row * pitch);
                    img.gameObject.SetActive(true);
                }
                else _dragGhostTiles[i].gameObject.SetActive(false);
            }
        }

        private void UpdateDragPosition(Vector2 screenPos)
        {
            if (_draggingSlot < 0 || _trayPieces[_draggingSlot] == null) return;
            BlockPiece piece = _trayPieces[_draggingSlot];

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_gameplayScreen.GetComponent<RectTransform>(), screenPos, null, out Vector2 localInGp);
            _dragGhostRoot.anchoredPosition = localInGp + new Vector2(0f, DragFingerLiftPx);

            Vector3 ghostWorld = _dragGhostRoot.TransformPoint(Vector3.zero);
            Vector2 boardLocal = _boardGridRect.InverseTransformPoint(ghostWorld);

            GetPieceBounds(piece, out int rows, out int cols);
            float pitch = CellSize + CellGap;
            float totalSpan = GridSize * CellSize + (GridSize - 1) * CellGap;
            float origin0X = -totalSpan * 0.5f + CellSize * 0.5f;
            float origin0Y = totalSpan * 0.5f - CellSize * 0.5f;

            float pieceTopLeftX = boardLocal.x - ((cols - 1) * pitch) * 0.5f;
            float pieceTopLeftY = boardLocal.y + ((rows - 1) * pitch) * 0.5f;

            int bestCol = Mathf.RoundToInt((pieceTopLeftX - origin0X) / pitch);
            int bestRow = Mathf.RoundToInt((origin0Y - pieceTopLeftY) / pitch);

            ClearAllPreviews();
            if (_engine.CanPlace(piece, bestRow, bestCol))
            {
                _hoverRow = bestRow;
                _hoverCol = bestCol;
                _hoverValid = true;
                RenderHoverPreview(piece, bestRow, bestCol);
            }
            else _hoverValid = false;
        }

        private void RenderHoverPreview(BlockPiece piece, int originRow, int originCol)
        {
            _previewClearCells.Clear();
            var temp = new int[GridSize, GridSize];
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    temp[r, c] = _engine.GetCell(r, c);

            foreach (var cell in piece.Cells)
                temp[originRow + cell.Row, originCol + cell.Col] = BlockGridEngine.CellBlock;

            for (int r = 0; r < GridSize; r++)
            {
                bool full = true;
                for (int c = 0; c < GridSize; c++) if (temp[r, c] == 0) { full = false; break; }
                if (full) for (int c = 0; c < GridSize; c++) _previewClearCells.Add(r * GridSize + c);
            }
            for (int c = 0; c < GridSize; c++)
            {
                bool full = true;
                for (int r = 0; r < GridSize; r++) if (temp[r, c] == 0) { full = false; break; }
                if (full) for (int r = 0; r < GridSize; r++) _previewClearCells.Add(r * GridSize + c);
            }
            for (int br = 0; br < 9; br += 3)
            {
                for (int bc = 0; bc < 9; bc += 3)
                {
                    bool full = true;
                    for (int r = br; r < br + 3 && full; r++)
                        for (int c = bc; c < bc + 3; c++)
                            if (temp[r, c] == 0) { full = false; break; }
                    if (full)
                        for (int r = br; r < br + 3; r++)
                            for (int c = bc; c < bc + 3; c++)
                                _previewClearCells.Add(r * GridSize + c);
                }
            }

            foreach (int flat in _previewClearCells)
            {
                var p = _cellPreviewImages[flat / GridSize, flat % GridSize];
                p.color = new Color(0.961f, 0.620f, 0.043f, 0.56f);
                p.enabled = true;
            }
            foreach (var cell in piece.Cells)
            {
                int r = originRow + cell.Row, c = originCol + cell.Col;
                var p = _cellPreviewImages[r, c];
                p.color = _previewClearCells.Contains(r * GridSize + c)
                    ? new Color(0.980f, 0.749f, 0.141f, 0.75f)
                    : new Color(0.118f, 0.678f, 0.400f, 0.52f);
                p.enabled = true;
            }
        }

        private void ClearAllPreviews()
        {
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    _cellPreviewImages[r, c].enabled = false;
        }

        private void RefreshBoardVisuals()
        {
            if (_engine == null) return;
            Sprite blockSprite = GetTileSprite(_retention.Data.equippedThemeId);
            Sprite stoneSprite = _tileSprites.TryGetValue("cracked_stone", out var st) ? st : blockSprite;
            Sprite gemSprite = _iconSprites.TryGetValue("gem_amber", out var gm) ? gm : null;

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    int val = _engine.GetCell(r, c);
                    var img = _cellTileImages[r, c];
                    var ov = _cellOverlayImages[r, c];
                    if (val == BlockGridEngine.CellEmpty)
                    {
                        img.enabled = false;
                        ov.enabled = false;
                    }
                    else if (val == BlockGridEngine.CellAmberGem)
                    {
                        img.sprite = _roundedSprite;
                        img.type = Image.Type.Sliced;
                        img.color = new Color(0.99f, 0.90f, 0.62f, 1f);
                        img.enabled = true;
                        ov.sprite = gemSprite;
                        ov.color = Color.white;
                        ov.enabled = gemSprite != null;
                    }
                    else
                    {
                        img.type = Image.Type.Simple;
                        img.sprite = val == BlockGridEngine.CellCrackedStone ? stoneSprite : blockSprite;
                        img.color = Color.white;
                        img.enabled = true;
                        ov.enabled = false;
                    }
                }
            }
        }

        private void SpawnParticleBurstAtCell(int row, int col, Color colTint)
        {
            if (_particlePool.Count == 0 || _boardGridRect == null) return;
            float pitch = CellSize + CellGap;
            float totalSpan = GridSize * CellSize + (GridSize - 1) * CellGap;
            Vector2 origin = new Vector2(-totalSpan * 0.5f + CellSize * 0.5f + col * pitch, totalSpan * 0.5f - CellSize * 0.5f - row * pitch);
            StartCoroutine(AnimateParticlesRoutine(origin, colTint));
        }

        private IEnumerator AnimateParticlesRoutine(Vector2 origin, Color tint)
        {
            int count = Mathf.Min(16, _particlePool.Count);
            Vector2[] vels = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                var p = _particlePool[i];
                p.gameObject.SetActive(true);
                p.color = tint;
                p.GetComponent<RectTransform>().anchoredPosition = origin;
                float ang = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.2f, 0.2f);
                float spd = UnityEngine.Random.Range(140f, 340f);
                vels[i] = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
            }
            float t = 0f;
            while (t < 0.48f)
            {
                t += Time.unscaledDeltaTime;
                float u = t / 0.48f;
                for (int i = 0; i < count; i++)
                {
                    var p = _particlePool[i];
                    var rt = p.GetComponent<RectTransform>();
                    rt.anchoredPosition += vels[i] * Time.unscaledDeltaTime;
                    vels[i].y -= 420f * Time.unscaledDeltaTime;
                    rt.localScale = Vector3.one * (1f - u * 0.7f);
                    p.color = new Color(tint.r, tint.g, tint.b, 1f - u);
                }
                yield return null;
            }
            for (int i = 0; i < count; i++) _particlePool[i].gameObject.SetActive(false);
        }

        private void ShowComboBanner(PlacementOutcome outcome)
        {
            string label = outcome.BoardClearedBonus
                ? $"BOARD CLEAR!  +{outcome.PointsEarned}"
                : outcome.GemsCollected > 0
                    ? $"AMBER GEM COLLECTED!  +{outcome.PointsEarned}"
                    : outcome.TotalClears >= 3
                        ? $"TRIPLE ZEN CLEAR  +{outcome.PointsEarned}"
                        : outcome.ComboStreak >= 2
                            ? $"COMBO x{outcome.ComboStreak}  +{outcome.PointsEarned}"
                            : $"ZEN CLEAR  +{outcome.PointsEarned}";
            ShowComboBannerText(label);
        }

        private void ShowComboBannerText(string text)
        {
            if (_comboBannerRoutine != null) StopCoroutine(_comboBannerRoutine);
            _comboBannerText.text = text;
            _comboBannerObj.SetActive(true);
            _comboBannerGroup.alpha = 1f;
            _comboBannerRoutine = StartCoroutine(FadeComboBannerRoutine());
        }

        private IEnumerator FadeComboBannerRoutine()
        {
            yield return new WaitForSecondsRealtime(1.1f);
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                _comboBannerGroup.alpha = 1f - Mathf.Clamp01(t / 0.35f);
                yield return null;
            }
            _comboBannerObj.SetActive(false);
            _comboBannerRoutine = null;
        }

        // =========================================================================
        // END OF ROUND, REVIVE, REWARDED ADS & DAILY HOOKS
        // =========================================================================

        private void HandleObjectiveVictory()
        {
            _roundEnded = true;
            _profile.gamesCompleted += 1;

            if (_activeMode == GameMode.DailyPuzzle)
            {
                bool firstClearToday = !_profile.completedDailyDates.Contains(_activeDailyDateKey);
                if (firstClearToday) _profile.completedDailyDates.Add(_activeDailyDateKey);
                int rewardCoins = firstClearToday ? 140 : 45;
                _sessionCoinsEarned += rewardCoins;
                _retention.AwardGameplayProgress(rewardCoins, 90, 50, stars: 3);
                SaveProfile();
                _sound.PlayVictory();

                OpenResultModal(true, 3, "DAILY PUZZLE COMPLETE!", "Today's golden calendar seal has been stamped.",
                    $"SCORE {_engine.Score:N0}   |   CLEARS {_engine.TotalClears}   |   +{_sessionCoinsEarned} COINS",
                    "VIEW CALENDAR", offerRevive: false);
                return;
            }

            var def = BlockGridEngine.GetLevelDef(_activeJourneyLevel);
            int stars = def.ComputeStars(_engine.Score, true);
            if (stars > _profile.levelStars[def.LevelNumber - 1])
                _profile.levelStars[def.LevelNumber - 1] = stars;
            if (def.LevelNumber >= _profile.sagaLevel && _profile.sagaLevel < 25)
                _profile.sagaLevel = def.LevelNumber + 1;

            int winCoins = 60 + def.LevelNumber * 6 + stars * 15;
            _sessionCoinsEarned += winCoins;
            _retention.AwardGameplayProgress(winCoins, 75, 45, stars: stars);
            SaveProfile();
            _sound.PlayVictory();

            OpenResultModal(true, stars, $"LEVEL {def.LevelNumber} CLEARED!", def.Title.ToUpperInvariant(),
                $"SCORE {_engine.Score:N0}   |   STARS {stars}/3   |   +{_sessionCoinsEarned} COINS",
                _profile.sagaLevel > def.LevelNumber ? $"PLAY LEVEL {_profile.sagaLevel}" : "REPLAY LEVEL",
                offerRevive: false);
        }

        private void HandleBlitzTimeUp()
        {
            _roundEnded = true;
            _profile.gamesCompleted += 1;
            if (_engine.Score > _profile.bestBlitzScore) _profile.bestBlitzScore = _engine.Score;
            int coins = Mathf.Clamp(_engine.Score / 30, 15, 110);
            _sessionCoinsEarned += coins;
            _retention.AwardGameplayProgress(coins, 60, 35);
            SaveProfile();
            _sound.PlayVictory();

            OpenResultModal(true, _engine.Score >= 800 ? 3 : _engine.Score >= 450 ? 2 : 1,
                "ZEN BLITZ COMPLETE!", "Fast combos and crisp rhythmic placement.",
                $"SCORE {_engine.Score:N0}   |   BEST {_profile.bestBlitzScore:N0}   |   +{_sessionCoinsEarned} COINS",
                "PLAY BLITZ AGAIN", offerRevive: false);
        }

        private void HandleNoMovesGameOver()
        {
            _roundEnded = true;
            _profile.gamesCompleted += 1;
            int bonusCoins = Mathf.Clamp(_engine.Score / 45, 8, 45);
            _sessionCoinsEarned += bonusCoins;
            _retention.AwardGameplayProgress(bonusCoins, 25, 15);
            if (_activeMode == GameMode.EndlessZen && _engine.Score > _profile.bestEndlessScore)
                _profile.bestEndlessScore = _engine.Score;
            SaveProfile();
            _sound.PlayGameOver();

            OpenResultModal(false, 0,
                _activeMode == GameMode.EndlessZen ? "ZEN SESSION COMPLETE" : "NO MOVES REMAINING",
                _reviveUsedThisRun ? "Keep rows and 3x3 blocks open early for longer streaks." : "Blast the center 3x3 to revive and continue your run!",
                $"SCORE {_engine.Score:N0}   |   CLEARS {_engine.TotalClears}   |   +{_sessionCoinsEarned} COINS",
                "PLAY AGAIN", offerRevive: !_reviveUsedThisRun);
        }

        private void OpenResultModal(bool isVictory, int stars, string headline, string subtitle, string stats, string primaryLabel, bool offerRevive)
        {
            CloseAllModals();
            _modalBackdrop.SetActive(true);
            _resultModal.SetActive(true);
            _adMob?.SetModalOverlayOpen(true);

            _resultIconImage.sprite = _iconSprites.TryGetValue(isVictory ? "trophy" : "crown", out var ic) ? ic : null;
            _resultStarsRow.SetActive(isVictory && stars > 0);
            for (int s = 0; s < 3; s++)
            {
                bool lit = s < stars;
                _resultStarIcons[s].sprite = BlockGridUtilityIcons.Get(lit ? BlockGridIconKind.StarFilled : BlockGridIconKind.StarOutline);
                _resultStarIcons[s].color = lit ? new Color(0.98f, 0.72f, 0.08f, 1f) : new Color(0.75f, 0.72f, 0.66f, 0.7f);
            }

            _resultTitleText.text = headline;
            _resultTitleText.color = isVictory ? new Color(0.06f, 0.45f, 0.25f, 1f) : ColInkDark;
            _resultSubText.text = subtitle;
            _resultStatsText.text = stats;
            _resultPrimaryBtnText.text = primaryLabel;

            _resultReviveBtn.gameObject.SetActive(offerRevive);
            _resultDoubleBtn.gameObject.SetActive(!offerRevive && _sessionCoinsEarned > 0 && !_doubledResultCoins);
            _resultDoubleBtn.interactable = true;
            _resultDoubleBtnText.text = $"CLAIM 2X COINS (+{_sessionCoinsEarned} BONUS - AD)";
        }

        private void HandleReviveWithAd()
        {
            RequestRewardedAd("rewarded_revive_blast", () =>
            {
                _reviveUsedThisRun = true;
                _roundEnded = false;
                _engine.TriggerCenterReviveBlast();
                DealFreshTray();
                CloseAllModals();
                _sound.PlayVictory();
                SpawnParticleBurstAtCell(4, 4, ColGoldTop);
                RefreshBoardVisuals();
                RefreshGameplayHud();
                ShowComboBannerText("REVIVED!  3x3 CENTER BLAST!");
            });
        }

        private void HandleDoubleResultCoinsWithAd()
        {
            if (_doubledResultCoins || _sessionCoinsEarned <= 0) return;
            RequestRewardedAd("rewarded_double_coins", () =>
            {
                _doubledResultCoins = true;
                _retention.AwardGameplayProgress(_sessionCoinsEarned, 0, 0);
                _sessionCoinsEarned *= 2;
                SaveProfile();
                _sound.PlayCoinClink();
                _resultDoubleBtn.interactable = false;
                _resultDoubleBtnText.text = $"DOUBLED! (+{_sessionCoinsEarned} COINS)";
                _resultStatsText.text = $"SCORE {_engine.Score:N0}   |   CLEARS {_engine.TotalClears}   |   +{_sessionCoinsEarned} COINS";
            });
        }

        private void HandleClaimDailyGift(bool viaAd)
        {
            if (!_retention.CanClaimDailyReward(DateTime.Now)) return;
            Action grant = () =>
            {
                var res = _retention.ClaimDailyReward(DateTime.Now, doubledByRewardedAd: viaAd);
                if (res.claimed)
                {
                    _sound.PlayVictory();
                    SaveProfile();
                    RefreshAllHubViews();
                }
            };
            if (viaAd) RequestRewardedAd("rewarded_daily_double", grant);
            else grant();
        }

        private void HandleWheelSpinRequest(bool viaAd)
        {
            if (_luckyWheelView.IsSpinning) return;
            if (!viaAd && !_dailyHooks.CanSpinFreeToday(DateTime.UtcNow)) return;

            Action executeSpin = () =>
            {
                var outcome = _dailyHooks.SpinLuckyWheel(DateTime.UtcNow, viaRewardedAd: viaAd);
                if (!outcome.Spun) return;
                _wheelSpinBtn.interactable = false;
                _wheelAdSpinBtn.interactable = false;
                _wheelStatusText.text = "Spinning the Kyoto Zen Wheel...";
                _luckyWheelView.SpinToSegment(outcome.SegmentIndex, () => _sound.PlayUiTap(), () =>
                {
                    _retention.AwardGameplayProgress(outcome.CoinsAwarded, 15, 10);
                    _wheelStatusText.text = $"Won {outcome.SegmentLabel} (+{outcome.CoinsAwarded} Coins)!";
                    _sound.PlayVictory();
                    SaveProfile();
                    RefreshAllHubViews();
                });
            };
            if (viaAd) RequestRewardedAd("rewarded_lucky_spin", executeSpin);
            else executeSpin();
        }

        private void HandleCollectCoinBucket(bool viaAd)
        {
            var snap = _dailyHooks.GetCoinBucketSnapshot(DateTime.UtcNow);
            if (snap.AccumulatedCoins < 25) return;
            Action collect = () =>
            {
                var res = _dailyHooks.ClaimCoinBucket(DateTime.UtcNow, doubledViaRewardedAd: viaAd);
                if (res.Claimed)
                {
                    _retention.AwardGameplayProgress(res.CoinsAwarded, 10, 5);
                    _sound.PlayCoinClink();
                    SaveProfile();
                    RefreshAllHubViews();
                }
            };
            if (viaAd) RequestRewardedAd("rewarded_bucket_double", collect);
            else collect();
        }

        private void RequestRewardedAd(string placementId, Action onEarned)
        {
            if (_adMob != null && _adMob.AdsEnabled)
            {
                _adMob.ShowRewardedPlacement(placementId, _profile?.deviceKey ?? "local", granted =>
                {
                    if (granted) onEarned?.Invoke();
                });
            }
            else
            {
                onEarned?.Invoke();
            }
        }

        private void OpenSettingsModal()
        {
            CloseAllModals();
            _resetConfirmStep = 0;
            RefreshSettingsModalUi();
            _modalBackdrop.SetActive(true);
            _settingsModal.SetActive(true);
            _adMob?.SetModalOverlayOpen(true);
        }

        private void RefreshSettingsModalUi()
        {
            _settingsSfxBtnText.text = $"WOOD & MARIMBA SOUND: {(_sound.SfxEnabled ? "ON" : "OFF")}";
            _settingsHapticsBtnText.text = $"TACTILE HAPTICS: {(_sound.HapticsEnabled ? "ON" : "OFF")}";
            if (_resetConfirmStep == 1)
            {
                _settingsResetBtnText.text = "TAP AGAIN TO CONFIRM RESET";
                _settingsResetBtnText.color = Color.white;
                _settingsResetSurface.Configure(new Color(0.86f, 0.16f, 0.16f, 1f), new Color(0.70f, 0.11f, 0.11f, 1f), new Color(0.95f, 0.45f, 0.45f, 1f), 0.20f, 0.014f, 0.10f);
            }
            else
            {
                _settingsResetBtnText.text = "RESET LOCAL PROGRESS";
                _settingsResetBtnText.color = new Color(0.72f, 0.14f, 0.14f, 1f);
                _settingsResetSurface.Configure(new Color(0.992f, 0.937f, 0.937f, 1f), new Color(0.965f, 0.875f, 0.875f, 1f), new Color(0.89f, 0.64f, 0.64f, 1f), 0.20f, 0.014f, 0.10f);
            }
        }

        private void HandleResetLocalProgressClick()
        {
            if (_resetConfirmStep == 0)
            {
                _resetConfirmStep = 1;
                _resetConfirmExpiry = Time.unscaledTime + 4.5f;
                RefreshSettingsModalUi();
                return;
            }
            _resetConfirmStep = 0;
            try { if (File.Exists(SavePath)) File.Delete(SavePath); } catch { }
            LoadProfile();
            CloseAllModals();
            ShowHubTab(HubTab.Home);
        }

        private bool IsAnyModalOpen() =>
            (_mandatoryUpdateModal != null && _mandatoryUpdateModal.activeSelf) ||
            (_resultModal != null && _resultModal.activeSelf) ||
            (_refillModal != null && _refillModal.activeSelf) ||
            (_settingsModal != null && _settingsModal.activeSelf);

        private void CloseAllModals()
        {
            if (_modalBackdrop != null) _modalBackdrop.SetActive(false);
            if (_resultModal != null) _resultModal.SetActive(false);
            if (_refillModal != null) _refillModal.SetActive(false);
            if (_settingsModal != null) _settingsModal.SetActive(false);
            bool keepLockedForUpdate = _mandatoryUpdate != null && _mandatoryUpdate.IsMandatoryUpdateRequired;
            if (!_inGameplay && !keepLockedForUpdate) _adMob?.SetModalOverlayOpen(false);
        }

        // =========================================================================
        // AUTOMATED WIN64 GPU VISUAL QA & PLAY STORE SCREENSHOT CAPTURE (8 FRAMES)
        // =========================================================================

        private IEnumerator RunAutomatedQaCaptureRoutine(string outDir)
        {
            Directory.CreateDirectory(outDir);
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            // Seed rich realistic mid-progression player profile for authentic showcase captures
            _retention.Data.coins = 1280;
            _retention.Data.streakCount = 6;
            _profile.bestEndlessScore = 2480;
            _profile.bestBlitzScore = 920;
            _profile.totalLinesCleared = 68;
            _profile.totalStonesCleared = 16;
            _profile.totalGemsCollected = 14;
            _profile.totalMultiCombos = 12;
            _profile.totalBoardClears = 1;
            _profile.sagaLevel = 12;
            for (int i = 0; i < 11; i++) _profile.levelStars[i] = (i % 3 == 0) ? 2 : 3;
            _profile.claimedTrophyIds = new List<string> { "first_harmony", "stone_breaker", "board_purist" };
            DateTime now = DateTime.Now;
            _profile.completedDailyDates.Clear();
            for (int d = 1; d < now.Day; d++) _profile.completedDailyDates.Add($"{now.Year:0000}-{now.Month:00}-{d:00}");

            // 1. HOME Tab (Architectural Kyoto Backdrop + 4-Tab Nav)
            ShowHubTab(HubTab.Home);
            yield return CaptureFrame(Path.Combine(outDir, "01_home_atelier.png"));

            // 2. JOURNEY Tab (5 Kyoto Chapters + 1-3 Stars)
            ShowHubTab(HubTab.Journey);
            yield return CaptureFrame(Path.Combine(outDir, "02_journey_chapters.png"));

            // 3. DAILY Tab (Monthly Calendar + 7-Day Streak + Interactive Spinning Wheel)
            ShowHubTab(HubTab.Daily);
            yield return CaptureFrame(Path.Combine(outDir, "03_daily_calendar_wheel.png"));

            // 4. STUDIO Tab (6 Tactile Materials + 24H Trials + Trophy Shelf)
            ShowHubTab(HubTab.Studio);
            yield return CaptureFrame(Path.Combine(outDir, "04_studio_themes_trophies.png"));

            // 5. Gameplay Mid-Match (Hinoki Timber + Golden Amber Gems + Cracked Stones + 3 Power-Ups Dock)
            StartJourneyLevel(12);
            SeedShowcaseBoard();
            _trayPieces[0] = BlockGridEngine.PieceLibrary[8];
            _trayPieces[1] = BlockGridEngine.PieceLibrary[5];
            _trayPieces[2] = BlockGridEngine.PieceLibrary[7];
            RefreshBoardVisuals();
            RenderAllTraySlots();
            RefreshGameplayHud();
            RefreshBoosterDockUi();
            yield return CaptureFrame(Path.Combine(outDir, "05_gameplay_gems_boosters.png"));

            // 6. Gameplay Walnut & Brass / Kyoto Jade Combo Callout
            _retention.UnlockAndEquipTheme("kyoto_jade", 0);
            ApplyActiveThemeVisuals();
            ShowComboBannerText("AMBER GEM COLLECTED!  +288");
            if (_comboBannerRoutine != null) { StopCoroutine(_comboBannerRoutine); _comboBannerRoutine = null; }
            _comboBannerGroup.alpha = 1f;
            yield return CaptureFrame(Path.Combine(outDir, "06_gameplay_jade_combo.png"));

            // 7. 3-Star Victory Modal with 2X Rewarded Coins CTA
            _comboBannerObj.SetActive(false);
            _sessionCoinsEarned = 145;
            OpenResultModal(true, 3, "LEVEL 12 CLEARED!", "AMBER HARVEST 2",
                "SCORE 1,380   |   STARS 3/3   |   +145 COINS", "PLAY LEVEL 13", offerRevive: false);
            yield return CaptureFrame(Path.Combine(outDir, "07_victory_stars_modal.png"));

            // 8. Settings Modal with Ad Privacy (UMP)
            OpenSettingsModal();
            yield return CaptureFrame(Path.Combine(outDir, "08_settings_privacy.png"));

            Application.Quit(0);
        }

        private void SeedShowcaseBoard()
        {
            var bar3 = BlockGridEngine.PieceLibrary[2];
            _engine.PlacePiece(bar3, 0, 0);
            _engine.PlacePiece(bar3, 1, 0);
            _engine.PlacePiece(bar3, 2, 0);
            int[] layout = new int[81];
            int[] blocks = { 0, 1, 2, 9, 10, 18, 5, 6, 7, 14, 15, 27, 28, 36, 37, 38, 31, 32, 40, 41, 54, 55, 56, 63, 64, 60, 61, 69, 70, 71 };
            foreach (int idx in blocks) layout[idx] = BlockGridEngine.CellBlock;
            layout[20] = BlockGridEngine.CellAmberGem;
            layout[39] = BlockGridEngine.CellAmberGem;
            layout[58] = BlockGridEngine.CellAmberGem;
            layout[24] = BlockGridEngine.CellCrackedStone;
            layout[50] = BlockGridEngine.CellCrackedStone;
            _engine.LoadCells(layout);
        }

        private static IEnumerator CaptureFrame(string fullPath)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            int superSize = Screen.width < 900 ? 2 : 1;
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture(superSize);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Destroy(tex);
        }

        // =========================================================================
        // UI FACTORY HELPERS
        // =========================================================================

        private Transform CreateScrollContainer(string name, Transform parent, float padL, float padR, float padB, float padT, float spacing)
        {
            var svGo = CreateUiObject(name, parent);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.anchorMin = Vector2.zero; svRt.anchorMax = Vector2.one;
            svRt.offsetMin = new Vector2(padL, padB);
            svRt.offsetMax = new Vector2(-padR, -padT);
            svGo.AddComponent<RectMask2D>();
            var sr = svGo.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true;
            sr.scrollSensitivity = 36f;
            sr.viewport = svRt;

            var content = CreateUiObject("Content", svGo.transform);
            var crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;

            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(0, 0, 8, 28);
            vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = crt;
            return content.transform;
        }

        private static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--) Destroy(parent.GetChild(i).gameObject);
        }

        private static void GetPieceBounds(BlockPiece piece, out int rows, out int cols)
        {
            int maxR = 0, maxC = 0;
            foreach (var c in piece.Cells)
            {
                if (c.Row > maxR) maxR = c.Row;
                if (c.Col > maxC) maxC = c.Col;
            }
            rows = maxR + 1;
            cols = maxC + 1;
        }

        private static string ParseCommandLineArg(string prefix)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return args[i].Substring(prefix.Length).Trim('"');
            return null;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(GameObject go, float inset = 0f)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        private static void AnchorBox(GameObject go, float minX, float minY, float maxX, float maxY, float posX, float posY, float sizeX, float sizeY)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(minX, minY); rt.anchorMax = new Vector2(maxX, maxY);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(posX, posY);
            rt.sizeDelta = new Vector2(sizeX, sizeY);
        }

        private GameObject CreateCard(string name, Transform parent, Color top, Color bot, Color border, float radius, float borderW, float lipH, float specular, float sheen = 0f)
        {
            var go = CreateUiObject(name, parent);
            go.AddComponent<Image>();
            var surf = go.AddComponent<BlockGridCardSurface>();
            surf.Configure(top, bot, border, radius, borderW, lipH, null, specular, sheen);
            return go;
        }

        private Button CreateTactileButton(string name, Transform parent, Color top, Color bot, Color border, float radius, float lipH, Action onClick, float sheenSpeed = 0f)
        {
            var go = CreateCard(name, parent, top, bot, border, radius, 0.014f, lipH, 0.16f, sheenSpeed);
            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            go.AddComponent<BlockGridBevelButton>();
            return btn;
        }

        private TMP_Text CreateTmp(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, bool stretch)
        {
            var go = CreateUiObject(name, parent);
            if (stretch) StretchFull(go, 8f);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private Image CreateIcon(string name, Transform parent, string iconKey, Vector2 size, Vector2 pos)
        {
            var go = CreateUiObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.AddComponent<Image>();
            if (_iconSprites.TryGetValue(iconKey, out var sp)) img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }
    }
}
