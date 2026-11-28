using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Emperor.CarromClash.Core;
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
    public class WsShotCmdDto { public int strikerSlideMicro; public int aimDirXMicro; public int aimDirYMicro; public int powerMicro; }

    [Serializable]
    public class WsShotResultDto { public int seat; public WsShotCmdDto cmd; }

    [Serializable]
    public class WsMatchFinishedDto { public int winnerTeam; public bool antiFarmSuppressed; public int team0Score; public int team1Score; }

    [Serializable]
    public class WsEmoteDto { public int seat; public string emote; }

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

        // Dark Warm Heritage Club Lounge Palette (100% matched to Phase 0 v2.0 Sign-Off Board)
        private static readonly Color ColBgDeep = new Color(0.071f, 0.039f, 0.024f, 1f);            // #120A06 Espresso Walnut
        private static readonly Color ColCardTop = new Color(0.188f, 0.106f, 0.063f, 0.94f);        // #301B10 Smoked Rosewood
        private static readonly Color ColCardBot = new Color(0.098f, 0.051f, 0.031f, 0.97f);        // #190D08 Deep Mahogany
        private static readonly Color ColCardWarmTop = new Color(0.286f, 0.165f, 0.075f, 0.95f);    // Warm Brass-lit Vault Card
        private static readonly Color ColCardWarmBot = new Color(0.133f, 0.071f, 0.031f, 0.98f);
        private static readonly Color ColBaizeTop = new Color(0.110f, 0.400f, 0.267f, 0.94f);       // #1C6644 Club Wool Baize
        private static readonly Color ColBaizeBot = new Color(0.047f, 0.200f, 0.129f, 0.97f);       // #0C3321
        private static readonly Color ColBorderWarm = new Color(0.560f, 0.388f, 0.255f, 0.48f);
        private static readonly Color ColBorderBrass = new Color(0.831f, 0.647f, 0.290f, 0.72f);    // #D4A54A Antique Brass
        private static readonly Color ColInk = new Color(0.980f, 0.953f, 0.902f, 1f);               // #FAF3E6 Boric Ivory Ink
        private static readonly Color ColInkSub = new Color(0.847f, 0.780f, 0.682f, 1f);            // #D8C7AE
        private static readonly Color ColInkMuted = new Color(0.647f, 0.561f, 0.463f, 1f);          // #A58F76
        private static readonly Color ColGold = new Color(0.961f, 0.780f, 0.357f, 1f);              // #F5C75B Antique Gold
        private static readonly Color ColEmeraldTop = new Color(0.122f, 0.659f, 0.384f, 1f);        // #1FA862 Primary CTA
        private static readonly Color ColEmeraldBot = new Color(0.059f, 0.392f, 0.227f, 1f);        // #0F643A
        private static readonly Color ColEmeraldLip = new Color(0.024f, 0.220f, 0.122f, 1f);        // #06381F
        private static readonly Color ColEmeraldBright = new Color(0.404f, 0.925f, 0.651f, 1f);     // #67ECA6
        private static readonly Color ColSaffronTop = new Color(0.961f, 0.647f, 0.141f, 1f);        // #F5A524 Opt-In Reward
        private static readonly Color ColSaffronBot = new Color(0.780f, 0.408f, 0.039f, 1f);        // #C7680A
        private static readonly Color ColSaffronLip = new Color(0.486f, 0.227f, 0.024f, 1f);        // #7C3A06
        private static readonly Color ColCrimson = new Color(0.839f, 0.157f, 0.263f, 1f);           // #D62843 Crimson Queen
        private static readonly Color ColCrimsonTint = new Color(0.240f, 0.060f, 0.095f, 0.92f);
        private static readonly Color ColCrimsonSoftText = new Color(1.0f, 0.702f, 0.757f, 1f);     // #FFB3C1
        private static readonly Color ColDarkText = new Color(0.102f, 0.051f, 0.020f, 1f);

        private CarromSoundStudio _sound;
        private CarromTabletop3D _tabletop3D;
        private CarromAwsClient _aws;
        private CarromDuelSocket _ws;
        private CarromShareCardRenderer _share;

        private TMP_FontAsset _fontDisplay;
        private TMP_FontAsset _fontBody;
        private TMP_FontAsset _fontMono;
        private Sprite _roundedSprite;
        private Sprite _circleSprite;
        private readonly Dictionary<string, Sprite> _artCache = new Dictionary<string, Sprite>();

        private CarromSaveData _save;
        private CosmeticsCatalogFile _catalog;

        // Background & Safe Area
        private Image _rootBgImg;
        private Image _loungeBackdropImg;
        private Image _loungeVignetteImg;
        private RectTransform _safeAreaRoot;

        // 8 Screens (ZERO banner docks anywhere!)
        private GameObject _lobbyScreen;
        private GameObject _tourScreen;
        private GameObject _vsScreen;
        private GameObject _playScreen;
        private GameObject _victoryScreen;
        private GameObject _tricksScreen;
        private GameObject _kitBagScreen;
        private GameObject _ranksScreen;
        private GameObject _tabBar;
        private readonly TMP_Text[] _tabLabels = new TMP_Text[4];

        // Home Lounge Refs
        private TMP_Text _lobbyPlayerName;
        private TMP_Text _lobbyEloText;
        private TMP_Text _lobbyCoinsText;
        private TMP_Text _lobbyHeroClubBadge;
        private TMP_Text _lobbyStatusToast;
        private readonly TMP_Text[] _kitBoxLabels = new TMP_Text[4];
        private readonly Image[] _kitBoxIcons = new Image[4];
        private readonly Button[] _kitBoxButtons = new Button[4];

        // City Club Tour Refs
        private int _selectedClubIndex = 0;
        private TMP_Text _tourCoinsText;
        private TMP_Text _tourBadgeText;
        private TMP_Text _tourOnlineText;
        private TMP_Text _tourClubNameText;
        private TMP_Text _tourClubSubText;
        private Image _tourBoardPreviewImg;
        private TMP_Text _tourEntryText;
        private TMP_Text _tourPrizeText;
        private TMP_Text _tourPlayBtnTitle;
        private readonly StudioCardSurface[] _tourModeSurfaces = new StudioCardSurface[4];
        private readonly StudioCardSurface[] _tourStripSurfaces = new StudioCardSurface[6];

        // Private Table / VS Refs
        private TMP_Text _vsHeaderText;
        private TMP_Text _vsRoomCodeText;
        private TMP_Text _vsPlayer1Text;
        private TMP_Text _vsPlayer2Text;
        private TMP_Text _vsStatusText;
        private TMP_InputField _joinCodeInput;

        // Live 3D Tabletop HUD Refs
        private TMP_Text _hudP1Name;
        private TMP_Text _hudP2Name;
        private readonly Image[] _hudP1Pips = new Image[9];
        private readonly Image[] _hudP2Pips = new Image[9];
        private TMP_Text _hudTurnLabel;
        private TMP_Text _hudClockText;
        private TMP_Text _hudQueenPillText;
        private TMP_Text _hudToastText;
        private TMP_Text _hudRailClearanceText;
        private Image _hudRailGlowImg;
        private Slider _baselineSlider;
        private Image _sliderStrikerKnob;

        // Victory Refs
        private TMP_Text _vicTitleText;
        private TMP_Text _vicSubtitleText;
        private TMP_Text _vicScoreText;
        private TMP_Text _vicEloText;
        private TMP_Text _vicCoinsText;
        private TMP_Text _vicQueenBadgeText;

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

            _fontDisplay = Resources.Load<TMP_FontAsset>("Fonts/Outfit-Black SDF") ?? TMP_Settings.defaultFontAsset;
            _fontBody = Resources.Load<TMP_FontAsset>("Fonts/PlusJakartaSans-Bold SDF") ?? TMP_Settings.defaultFontAsset;
            _fontMono = Resources.Load<TMP_FontAsset>("Fonts/JetBrainsMono-Bold SDF") ?? TMP_Settings.defaultFontAsset;
            _roundedSprite = Resources.Load<Sprite>("Art/UI/RoundedCard");
            _circleSprite = Resources.Load<Sprite>("Art/UI/CircleDot");

            _save = CarromSaveStore.Load();
            _sound?.SetMuted(_save.soundMuted);
            LoadCosmeticsCatalog();

            // Initialize True 3D Beveled Tabletop World Camera
            _tabletop3D.Initialize(Camera.main, _sound);
            _tabletop3D.OnLocalShotCommitted += HandleLocalShotCommitted;
            _tabletop3D.OnShotAnimationCompleted += HandleShotAnimationCompleted;
            _tabletop3D.OnStrikerClearanceChanged += HandleStrikerClearanceChanged;

            BuildAllScreens();
            WireWebSocketHandlers();
            RefreshAllHudLabels();
            RefreshCityClubCard();
            ShowScreen("lobby");

            AuthenticateSilently();
        }

        private Sprite LoadArt(string relPath)
        {
            if (_artCache.TryGetValue(relPath, out Sprite cached)) return cached;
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
                _vsRoomCodeText.text = dto.roomCode;
                _vsStatusText.text = $"SHARE TABLE CODE {dto.roomCode} · WAITING FOR CHALLENGER";
                ShowScreen("vs");
            }
            else if (type == "MATCH_STARTED")
            {
                var dto = JsonUtility.FromJson<WsMatchStartedDto>(rawJson);
                _isOnlineMatch = true;
                _activeRoomCode = dto.roomCode ?? "";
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
                StartGameplayView(p1, p2, CityClubs[_selectedClubIndex].BoardId);
            }
            else if (type == "SHOT_RESULT")
            {
                var dto = JsonUtility.FromJson<WsShotResultDto>(rawJson);
                if (_matchState == null || dto == null || dto.cmd == null) return;
                var cmd = new ShotCommand
                {
                    Seat = dto.seat,
                    StrikerSlideMicro = dto.cmd.strikerSlideMicro,
                    AimDirXMicro = dto.cmd.aimDirXMicro,
                    AimDirYMicro = dto.cmd.aimDirYMicro,
                    PowerMicro = dto.cmd.powerMicro
                };
                ShotOutcome outcome = CarromEngine.ExecuteShot(_matchState, cmd, recordTrajectory: true);
                _tabletop3D.PlayTrajectory(outcome);
            }
            else if (type == "EMOTE")
            {
                var dto = JsonUtility.FromJson<WsEmoteDto>(rawJson);
                if (_hudToastText != null && dto != null) _hudToastText.text = $"SEAT {dto.seat + 1}: {dto.emote.ToUpperInvariant()}";
            }
            else if (type == "MATCH_FINISHED")
            {
                var dto = JsonUtility.FromJson<WsMatchFinishedDto>(rawJson);
                if (_matchState != null && dto != null)
                {
                    int localTeam = CarromEngine.GetTeamForSeat(_localSeat, _matchState.PlayerCount);
                    bool won = dto.winnerTeam == localTeam;
                    int prize = CityClubs[_selectedClubIndex].PrizeCoins;
                    ShowVictoryPodium(won, dto.team0Score, dto.team1Score, dto.antiFarmSuppressed ? 0 : (won ? 24 : -18), won && !dto.antiFarmSuppressed ? prize : 0);
                }
            }
        }

        // ==================== MODE & CITY CLUB LAUNCHERS ====================

        private void StartSelectedCityClubMatch()
        {
            _sound?.PlayTap();
            CityClubDef club = CityClubs[_selectedClubIndex];
            string modeWire = _selectedMode == CarromMode.DiscPool ? "disc_pool" : _selectedMode == CarromMode.Freestyle ? "freestyle" : "classic_queen";

            if (_ws != null && _ws.IsConnected)
            {
                _vsHeaderText.text = $"{club.Name} · {(_selectedPlayerCount == 4 ? "2v2 PAIRS" : modeWire.Replace("_", " ").ToUpperInvariant())}";
                _vsRoomCodeText.text = "RACKING 3D TABLE";
                _vsPlayer1Text.text = $"{_save.displayName} ({_save.eloRating} ELO)";
                _vsPlayer2Text.text = "MATCHING CLUB CHALLENGER...";
                _vsStatusText.text = $"WINNER POT {club.PrizeCoins:N0} COINS · EQUAL STRIKER WEIGHT";
                ShowScreen("vs");
                _ws.SendJson($"{{\"type\":\"JOIN_QUEUE\",\"mode\":\"{modeWire}\",\"playerCount\":{_selectedPlayerCount},\"allowBotFallback\":true}}");
            }
            else
            {
                _isOnlineMatch = false;
                _matchState = CarromEngine.CreateStandardMatch(_selectedMode, _selectedPlayerCount);
                _localSeat = 0;
                StartGameplayView(_save.displayName, "Ananya_Club", club.BoardId);
            }
        }

        private void OpenPrivateRoomModal()
        {
            _sound?.PlayTap();
            _vsHeaderText.text = "PRIVATE CLUB TABLE";
            _vsPlayer1Text.text = $"{_save.displayName} (BREAK)";
            _vsPlayer2Text.text = "SHARE CODE OR JOIN FRIEND TABLE";
            _vsRoomCodeText.text = string.IsNullOrEmpty(_activeRoomCode) ? "CAR-XXXX" : _activeRoomCode;
            _vsStatusText.text = "ANDROID · iOS · WEB CROSS-PLAY · EQUAL STRIKERS";
            ShowScreen("vs");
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
            _hudP1Name.text = p1Name;
            _hudP2Name.text = p2Name;
            _turnClockSec = 25f;
            _lastDisplayedClockSec = 25;
            if (_hudClockText != null) _hudClockText.text = "00:25";
            if (_hudToastText != null) _hudToastText.text = "";
            if (_baselineSlider != null) _baselineSlider.SetValueWithoutNotify(0f);

            if (_sliderStrikerKnob != null)
            {
                Sprite knobSprite = LoadArt($"Pieces3D/{_save.equippedStrikerId}") ?? LoadArt("Pieces3D/striker_cobalt_comet");
                if (knobSprite != null)
                {
                    _sliderStrikerKnob.sprite = knobSprite;
                    _sliderStrikerKnob.color = Color.white;
                }
            }

            string boardToUse = !string.IsNullOrEmpty(boardOverrideId) ? boardOverrideId : _save.equippedBoardId;
            _tabletop3D.ApplyBoardTheme(boardToUse, _save.equippedStrikerId);
            bool myTurn = _matchState.ActiveSeat == _localSeat;
            _tabletop3D.BindMatchState(_matchState, _localSeat, myTurn, _save.equippedStrikerId);
            UpdateGameplayHud();
        }

        private void HandleStrikerClearanceChanged(bool clear)
        {
            if (_hudRailClearanceText != null)
            {
                _hudRailClearanceText.text = clear ? "CLEAR · PULL BACK ON STRIKER" : "ADJUSTING PAST COIN";
                _hudRailClearanceText.color = clear ? ColEmeraldBright : ColGold;
            }
            if (_hudRailGlowImg != null)
            {
                _hudRailGlowImg.color = clear ? new Color(0.165f, 0.776f, 0.455f, 0.48f) : new Color(0.961f, 0.780f, 0.357f, 0.45f);
            }
        }

        private void HandleLocalShotCommitted(ShotCommand cmd)
        {
            if (_matchState == null || _matchState.IsFinished) return;
            if (_isOnlineMatch && _ws != null && _ws.IsConnected)
            {
                _tabletop3D.SetCanShoot(false);
                _ws.SendJson(
                    $"{{\"type\":\"SUBMIT_SHOT\",\"strikerSlideMicro\":{cmd.StrikerSlideMicro},\"aimDirXMicro\":{cmd.AimDirXMicro},\"aimDirYMicro\":{cmd.AimDirYMicro},\"powerMicro\":{cmd.PowerMicro}}}");
                return;
            }

            ShotOutcome outcome = CarromEngine.ExecuteShot(_matchState, cmd, recordTrajectory: true);
            if (!outcome.Accepted)
            {
                _hudToastText.text = $"SHOT REJECTED: {outcome.RejectReason}";
                return;
            }
            _tabletop3D.PlayTrajectory(outcome);
        }

        private void HandleShotAnimationCompleted(ShotOutcome outcome)
        {
            if (_matchState == null) return;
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
                    int delta = won ? 24 : -14;
                    int coins = won ? CityClubs[_selectedClubIndex].PrizeCoins : 0;
                    _save.eloRating = Mathf.Max(400, _save.eloRating + delta);
                    _save.coins += coins;
                    _save.totalMatches++;
                    if (won) { _save.totalWins++; _save.winStreak++; } else { _save.winStreak = 0; }
                    CarromSaveStore.Save(_save);
                    ShowVictoryPodium(won, _matchState.Team0Score, _matchState.Team1Score, delta, coins);
                }
                return;
            }

            bool myTurn = _matchState.ActiveSeat == _localSeat;
            _tabletop3D.SetCanShoot(myTurn);

            if (!_isOnlineMatch && !myTurn && _matchState.Mode != CarromMode.TrickShot)
            {
                Invoke(nameof(ExecuteOfflineBotTurn), 0.65f);
            }
        }

        private void ExecuteOfflineBotTurn()
        {
            if (_matchState == null || _matchState.IsFinished || _matchState.ActiveSeat == _localSeat) return;
            long slide = CarromEngine.FindNearestValidStrikerSlide(_matchState, _matchState.ActiveSeat, 0L);
            Vec2Micro sp = CarromEngine.GetStrikerBaselinePosition(_matchState.ActiveSeat, _matchState.PlayerCount, slide);
            PieceState target = null;
            for (int i = 0; i < _matchState.Pieces.Count; i++)
            {
                var p = _matchState.Pieces[i];
                if (!p.Pocketed && p.Kind != PieceKind.Striker)
                {
                    target = p;
                    if (p.Kind == PieceKind.Black) break;
                }
            }
            long dx = target != null ? target.X - sp.X : 0L;
            long dy = target != null ? target.Y - sp.Y : -CarromFixedMath.SCALE;
            if (dx == 0L && dy == 0L) dy = -CarromFixedMath.SCALE;

            var cmd = new ShotCommand
            {
                Seat = _matchState.ActiveSeat,
                StrikerSlideMicro = slide,
                AimDirXMicro = dx,
                AimDirYMicro = dy,
                PowerMicro = 580_000L
            };
            _sound?.PlayStrikerFlick(0.58f);
            ShotOutcome outcome = CarromEngine.ExecuteShot(_matchState, cmd, recordTrajectory: true);
            _tabletop3D.PlayTrajectory(outcome);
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

            if (_hudP1Name != null)
            {
                string baseN = _save.displayName.Length > 10 ? _save.displayName.Substring(0, 10) : _save.displayName;
                _hudP1Name.text = _matchState.Mode == CarromMode.TrickShot ? $"{baseN} · {_matchState.Team0Score}" : $"{baseN}  {whitePocketed}/9";
            }
            if (_hudP2Name != null && _matchState.Mode == CarromMode.TrickShot)
            {
                _hudP2Name.text = $"SHOT {_matchState.ShotCount}/{_matchState.TrickMaxShots}";
            }

            for (int i = 0; i < 9; i++)
            {
                if (_hudP1Pips[i] != null)
                {
                    _hudP1Pips[i].color = i < whitePocketed ? ColInk : new Color(1f, 1f, 1f, 0.14f);
                }
                if (_hudP2Pips[i] != null)
                {
                    _hudP2Pips[i].color = i < blackPocketed ? ColGold : new Color(1f, 1f, 1f, 0.14f);
                }
            }

            bool myTurn = _matchState.ActiveSeat == _localSeat;
            _hudTurnLabel.text = myTurn ? "YOUR STRIKE" : $"SEAT {_matchState.ActiveSeat + 1} TURN";

            _hudQueenPillText.text = _matchState.QueenState switch
            {
                QueenState.OnBoard => "RED QUEEN LIVE · POCKET & COVER +3",
                QueenState.PendingCoverTeam0 => "COVER THE QUEEN NOW!",
                QueenState.PendingCoverTeam1 => "RIVAL TO COVER QUEEN",
                QueenState.CoveredTeam0 => "QUEEN COVERED (+3 BONUS)",
                QueenState.CoveredTeam1 => "RIVAL COVERED QUEEN (+3)",
                _ => _matchState.Mode == CarromMode.TrickShot ? $"TRICK BOARD {_matchState.TrickShotId} · PAR {_matchState.TrickParShots}" : "DISC POOL · FIRST TO CLEAR 9"
            };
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

            bool showTabBar = id == "lobby" || id == "tricks" || id == "kitbag" || id == "ranks";
            _tabBar.SetActive(showTabBar);
            UpdateTabBarHighlight(id);

            if (id == "tour") RefreshCityClubCard();
            if (id == "tricks") RebuildTricksList();
            if (id == "kitbag") RebuildKitBagGrid();
            if (id == "ranks") RefreshRanksList();
        }

        private void UpdateTabBarHighlight(string activeId)
        {
            string[] ids = { "lobby", "tricks", "kitbag", "ranks" };
            for (int i = 0; i < 4; i++)
            {
                if (_tabLabels[i] != null)
                {
                    _tabLabels[i].color = ids[i] == activeId ? ColGold : ColInkMuted;
                }
            }
        }

        private void RefreshAllHudLabels()
        {
            if (_lobbyPlayerName != null) _lobbyPlayerName.text = _save.displayName;
            if (_lobbyEloText != null) _lobbyEloText.text = $"LV {_save.playerLevel} · {_save.eloRating:N0} ELO · STREAK {_save.winStreak}";
            if (_lobbyCoinsText != null) _lobbyCoinsText.text = _save.coins.ToString("N0");
            if (_tourCoinsText != null) _tourCoinsText.text = _save.coins.ToString("N0");
            if (_kitBagCoinsHeader != null) _kitBagCoinsHeader.text = _save.coins.ToString("N0");
            if (_tricksStarsHeader != null) _tricksStarsHeader.text = $"{CarromSaveStore.GetTotalSagaStars(_save)} / 60 STARS";
            if (_lobbyHeroClubBadge != null) _lobbyHeroClubBadge.text = $"{CityClubs[_selectedClubIndex].Name} READY";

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
            _loungeBackdropImg.sprite = LoadArt("Lounge3D/bg_club_walnut_lounge");
            _loungeBackdropImg.color = new Color(0.88f, 0.84f, 0.80f, 1f);
            _loungeBackdropImg.raycastTarget = false;

            var vigGo = new GameObject("LoungeVignette", typeof(RectTransform), typeof(Image));
            vigGo.transform.SetParent(transform, false);
            var vigRt = vigGo.GetComponent<RectTransform>();
            vigRt.anchorMin = Vector2.zero;
            vigRt.anchorMax = Vector2.one;
            vigRt.offsetMin = Vector2.zero;
            vigRt.offsetMax = Vector2.zero;
            _loungeVignetteImg = vigGo.GetComponent<Image>();
            _loungeVignetteImg.color = new Color(0.05f, 0.025f, 0.015f, 0.44f);
            _loungeVignetteImg.raycastTarget = false;

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(CarromSafeAreaFitter));
            safeGo.transform.SetParent(transform, false);
            _safeAreaRoot = safeGo.GetComponent<RectTransform>();
            _safeAreaRoot.anchorMin = Vector2.zero;
            _safeAreaRoot.anchorMax = Vector2.one;
            _safeAreaRoot.offsetMin = Vector2.zero;
            _safeAreaRoot.offsetMax = Vector2.zero;
            safeGo.GetComponent<CarromSafeAreaFitter>().ApplySafeArea(force: true);

            _lobbyScreen = CreateScreenRoot("01_Dark_Club_Home_Lounge");
            _tourScreen = CreateScreenRoot("02_City_Club_Arena_Tour");
            _vsScreen = CreateScreenRoot("02b_Private_Table_VS");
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
        }

        private void BuildLobbyScreen()
        {
            var root = _lobbyScreen.transform;

            // Max 2 Header Clusters (Left: Profile + Streak; Right: Club Coins + SFX)
            var header = CreateRect("Header", root, new Vector2(0f, 0.905f), new Vector2(1f, 0.980f), new Vector2(36f, 0f), new Vector2(-36f, 0f));

            var leftCluster = CreateStudioCard("ProfileCluster", header, new Vector2(0f, 0.06f), new Vector2(0.61f, 0.94f), ColCardTop, ColCardBot, ColBorderBrass, 0.24f);
            CreateArtImage("AvatarFigurine", leftCluster.transform, "Characters/char_01_arjun_striker", new Vector2(0.02f, 0.08f), new Vector2(0.22f, 0.92f));
            CreateArtImage("StreakStriker", leftCluster.transform, "Icons3D/icon_flame_streak", new Vector2(0.15f, 0.04f), new Vector2(0.27f, 0.46f));
            _lobbyPlayerName = CreateText("PlayerName", leftCluster.transform, _save.displayName, _fontDisplay, 31, ColInk, TextAlignmentOptions.Left, new Vector2(0.27f, 0.48f), new Vector2(0.96f, 0.92f));
            _lobbyEloText = CreateText("PlayerElo", leftCluster.transform, "LV 1 · 1,200 ELO", _fontMono, 19, ColGold, TextAlignmentOptions.Left, new Vector2(0.27f, 0.08f), new Vector2(0.96f, 0.46f));

            var coinCard = CreateStudioCard("CoinPill", header, new Vector2(0.63f, 0.12f), new Vector2(0.87f, 0.88f), ColCardTop, ColCardBot, ColBorderBrass, 0.42f);
            CreateArtImage("ClubCoin3D", coinCard.transform, "Icons3D/icon_coin_gold", new Vector2(0.08f, 0.14f), new Vector2(0.38f, 0.86f));
            _lobbyCoinsText = CreateText("CoinsVal", coinCard.transform, "500", _fontMono, 27, ColGold, TextAlignmentOptions.Center, new Vector2(0.36f, 0f), new Vector2(0.96f, 1f));

            CreateTactileButton("MuteBtn", header, "SFX", "", new Vector2(0.89f, 0.12f), new Vector2(1f, 0.88f), ColCardTop, ColCardBot, ColBorderBrass, ColGold, 20, 0.06f, 0f, () =>
            {
                _save.soundMuted = !_save.soundMuted;
                _sound?.SetMuted(_save.soundMuted);
                CarromSaveStore.Save(_save);
                ShowLobbyToast(_save.soundMuted ? "CLUB AUDIO MUTED" : "HERITAGE CARROM AUDIO ON");
            });

            // Dramatic Angled 3D Heritage Carrom Table Hero Showcase
            var heroCard = CreateStudioCard("Hero3DTableCard", root, new Vector2(0.04f, 0.615f), new Vector2(0.96f, 0.890f), ColCardTop, ColCardBot, ColBorderBrass, 0.10f);
            var heroImgGo = new GameObject("HeroAngled3DTable", typeof(RectTransform), typeof(Image));
            heroImgGo.transform.SetParent(heroCard.transform, false);
            var hrt = heroImgGo.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.015f, 0.025f);
            hrt.anchorMax = new Vector2(0.985f, 0.975f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            var heroImg = heroImgGo.GetComponent<Image>();
            heroImg.sprite = LoadArt("Lounge3D/hero_carrom_club_angled");
            heroImg.color = Color.white;
            heroImg.raycastTarget = false;

            // Subtle dark espresso text scrims so CARROM CLASH & club badge read with studio contrast over sunlit maple
            var topScrim = new GameObject("HeroTopScrim", typeof(RectTransform), typeof(Image));
            topScrim.transform.SetParent(heroCard.transform, false);
            var tsRt = topScrim.GetComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(0.015f, 0.68f);
            tsRt.anchorMax = new Vector2(0.985f, 0.975f);
            tsRt.offsetMin = Vector2.zero;
            tsRt.offsetMax = Vector2.zero;
            var tsImg = topScrim.GetComponent<Image>();
            tsImg.color = new Color(0.06f, 0.03f, 0.015f, 0.52f);
            tsImg.raycastTarget = false;

            var botScrim = new GameObject("HeroBotScrim", typeof(RectTransform), typeof(Image));
            botScrim.transform.SetParent(heroCard.transform, false);
            var bsRt = botScrim.GetComponent<RectTransform>();
            bsRt.anchorMin = new Vector2(0.015f, 0.025f);
            bsRt.anchorMax = new Vector2(0.985f, 0.34f);
            bsRt.offsetMin = Vector2.zero;
            bsRt.offsetMax = Vector2.zero;
            var bsImg = botScrim.GetComponent<Image>();
            bsImg.color = new Color(0.06f, 0.03f, 0.015f, 0.56f);
            bsImg.raycastTarget = false;

            CreateText("HeroKicker", heroCard.transform, "HERITAGE CARROM CLUB", _fontBody, 20, ColGold, TextAlignmentOptions.Left, new Vector2(0.04f, 0.84f), new Vector2(0.68f, 0.95f));
            CreateText("HeroBrand", heroCard.transform, "CARROM CLASH", _fontDisplay, 48, ColInk, TextAlignmentOptions.Left, new Vector2(0.04f, 0.70f), new Vector2(0.85f, 0.86f));
            var fairPill = CreateStudioCard("FairPill", heroCard.transform, new Vector2(0.67f, 0.81f), new Vector2(0.96f, 0.94f), ColBaizeTop, ColBaizeBot, ColEmeraldBright, 0.44f);
            CreateText("FairTxt", fairPill.transform, "EQUAL STRIKERS", _fontMono, 17, ColEmeraldBright, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            CreateArtImage("HeroTrophy", heroCard.transform, "Icons3D/icon_trophy_arena", new Vector2(0.03f, 0.05f), new Vector2(0.17f, 0.34f));
            _lobbyHeroClubBadge = CreateText("HeroClubBadge", heroCard.transform, "MUMBAI GYMKHANA READY", _fontMono, 20, ColGold, TextAlignmentOptions.Left, new Vector2(0.19f, 0.16f), new Vector2(0.95f, 0.30f));
            CreateText("HeroClubSub", heroCard.transform, "6 City Clubs · Classic Queen & Disc Pool", _fontBody, 19, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.19f, 0.05f), new Vector2(0.95f, 0.18f));

            // Bold Emerald 3D CTA -> City Club Arena Tour
            CreateTactileButton("PlayCityClubsBtn", root, "PLAY CITY CLUBS", "CLASSIC QUEEN · DISC POOL · FREESTYLE · 6 ARENAS",
                new Vector2(0.04f, 0.505f), new Vector2(0.96f, 0.598f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 38, 0.12f, 0.65f, () =>
                {
                    _sound?.PlayTap();
                    ShowScreen("tour");
                });

            // Spacious 2x2 Mode Cards with real 3D Carrom icons
            BuildModeTile(root, "ModePairs2v2", "Icons3D/icon_pairs_2v2", "2v2 PAIRS", "4-Player Teams", new Vector2(0.04f, 0.392f), new Vector2(0.485f, 0.488f), () =>
            {
                _sound?.PlayTap();
                SelectTourMode(3);
                ShowScreen("tour");
            });
            BuildModeTile(root, "ModePrivate", "Icons3D/icon_emote_gg", "PRIVATE TABLE", "CAR-XXXX Friends", new Vector2(0.515f, 0.392f), new Vector2(0.96f, 0.488f), OpenPrivateRoomModal);
            BuildModeTile(root, "ModeTricks", "Icons3D/icon_emote_clutch", "TRICK SHOTS", "20 Offline Boards", new Vector2(0.04f, 0.282f), new Vector2(0.485f, 0.378f), () =>
            {
                _sound?.PlayTap();
                ShowScreen("tricks");
            });
            BuildModeTile(root, "ModePurse", "Icons3D/icon_club_crest", "CLUB PURSE", "Opt-In +300 Coins", new Vector2(0.515f, 0.282f), new Vector2(0.96f, 0.378f), ClaimDailyClubPurse);

            // 4-Slot Club Kit Boxes (ZERO Lobby Ad Banner — spacious flagship room!)
            CreateText("KitBoxKicker", root, "CLUB KIT BOXES", _fontBody, 21, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.05f, 0.244f), new Vector2(0.60f, 0.274f));
            for (int slot = 0; slot < 4; slot++)
            {
                float x0 = 0.04f + slot * 0.235f;
                var cardGo = CreateStudioCard($"KitBoxSlot_{slot}", root, new Vector2(x0, 0.128f), new Vector2(x0 + 0.215f, 0.240f), ColCardTop, ColCardBot, slot == 2 ? ColBorderBrass : ColBorderWarm, 0.18f);
                var btn = cardGo.AddComponent<Button>();
                btn.targetGraphic = cardGo.GetComponent<Image>();
                cardGo.AddComponent<TactileBevelButton>();

                _kitBoxIcons[slot] = CreateArtImage("KitBoxIcon3D", cardGo.transform, "Icons3D/icon_chest_bronze", new Vector2(0.12f, 0.34f), new Vector2(0.88f, 0.94f));
                _kitBoxLabels[slot] = CreateText("KitBoxLbl", cardGo.transform, "WIN 1v1", _fontMono, 18, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.36f));
                _kitBoxButtons[slot] = btn;
            }

            _lobbyStatusToast = CreateText("LobbyToast", root, "100% COSMETIC KIT BAG · ZERO BANNER ADS · EQUAL STRIKERS", _fontMono, 18, ColGold, TextAlignmentOptions.Center, new Vector2(0.04f, 0.095f), new Vector2(0.96f, 0.124f));
        }

        private void BuildModeTile(Transform parent, string name, string iconRel, string title, string sub, Vector2 aMin, Vector2 aMax, Action onClick)
        {
            var cardGo = CreateStudioCard(name, parent, aMin, aMax, ColCardTop, ColCardBot, ColBorderWarm, 0.20f, 0.06f);
            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = cardGo.GetComponent<Image>();
            cardGo.AddComponent<TactileBevelButton>();
            btn.onClick.AddListener(() => onClick());

            CreateArtImage("TileIcon", cardGo.transform, iconRel, new Vector2(0.05f, 0.14f), new Vector2(0.32f, 0.86f));
            CreateText("TileTitle", cardGo.transform, title, _fontDisplay, 26, ColInk, TextAlignmentOptions.Left, new Vector2(0.35f, 0.48f), new Vector2(0.95f, 0.88f));
            CreateText("TileSub", cardGo.transform, sub, _fontMono, 18, ColGold, TextAlignmentOptions.Left, new Vector2(0.35f, 0.14f), new Vector2(0.95f, 0.48f));
        }

        private void ClaimDailyClubPurse()
        {
            if (_dailyPurseClaimed)
            {
                _sound?.PlayTap();
                ShowLobbyToast("CLUB PURSE ALREADY COLLECTED THIS SESSION");
                return;
            }
            _dailyPurseClaimed = true;
            _sound?.PlayChestSparkle();
            _save.coins += 300;
            CarromSaveStore.Save(_save);
            RefreshAllHudLabels();
            ShowLobbyToast("OPT-IN CLUB PURSE CLAIMED (+300 CLUB COINS)");
        }

        // ==================== SCREEN 02: 6-CITY CLUB ARENA TOUR ====================

        private void BuildCityClubTourScreen()
        {
            var root = _tourScreen.transform;

            CreateTactileButton("TourBackBtn", root, "BACK", "", new Vector2(0.04f, 0.915f), new Vector2(0.22f, 0.972f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 22, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                ShowScreen("lobby");
            });
            CreateText("TourKicker", root, "SELECT YOUR TABLE", _fontMono, 19, ColGold, TextAlignmentOptions.Center, new Vector2(0.24f, 0.948f), new Vector2(0.74f, 0.978f));
            CreateText("TourTitle", root, "CITY CLUB TOUR", _fontDisplay, 38, ColInk, TextAlignmentOptions.Center, new Vector2(0.22f, 0.908f), new Vector2(0.76f, 0.952f));

            var coinPill = CreateStudioCard("TourCoins", root, new Vector2(0.76f, 0.918f), new Vector2(0.96f, 0.970f), ColCardTop, ColCardBot, ColBorderBrass, 0.42f);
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

            // Center Spotlight City Club Card + Left/Right Carousel Buttons
            CreateTactileButton("ClubPrevBtn", root, "<", "", new Vector2(0.02f, 0.51f), new Vector2(0.11f, 0.61f), ColCardTop, ColCardBot, ColBorderBrass, ColGold, 36, 0.08f, 0f, () => StepClubCarousel(-1));
            CreateTactileButton("ClubNextBtn", root, ">", "", new Vector2(0.89f, 0.51f), new Vector2(0.98f, 0.61f), ColCardTop, ColCardBot, ColBorderBrass, ColGold, 36, 0.08f, 0f, () => StepClubCarousel(1));

            var spot = CreateStudioCard("CityClubSpotlight", root, new Vector2(0.12f, 0.305f), new Vector2(0.88f, 0.815f), ColCardTop, ColCardBot, ColBorderBrass, 0.09f);
            _tourBadgeText = CreateText("ClubIdx", spot.transform, "CLUB 1 OF 6", _fontMono, 19, ColGold, TextAlignmentOptions.Left, new Vector2(0.06f, 0.90f), new Vector2(0.50f, 0.96f));
            _tourOnlineText = CreateText("ClubOn", spot.transform, "2,410 ONLINE", _fontMono, 19, ColEmeraldBright, TextAlignmentOptions.Right, new Vector2(0.50f, 0.90f), new Vector2(0.94f, 0.96f));
            _tourClubNameText = CreateText("ClubName", spot.transform, "MUMBAI GYMKHANA", _fontDisplay, 40, ColInk, TextAlignmentOptions.Center, new Vector2(0.04f, 0.81f), new Vector2(0.96f, 0.90f));
            _tourClubSubText = CreateText("ClubSub", spot.transform, "English Birch & Rosewood", _fontBody, 19, ColInkSub, TextAlignmentOptions.Center, new Vector2(0.06f, 0.75f), new Vector2(0.94f, 0.815f));

            _tourBoardPreviewImg = CreateArtImage("ClubBoardPreview", spot.transform, "Boards3D/board_hinoki_maple", new Vector2(0.16f, 0.34f), new Vector2(0.84f, 0.74f));

            var entryCard = CreateStudioCard("EntryTile", spot.transform, new Vector2(0.06f, 0.195f), new Vector2(0.48f, 0.315f), ColCardBot, ColBgDeep, ColBorderWarm, 0.20f);
            CreateText("EntryK", entryCard.transform, "TABLE ENTRY", _fontMono, 17, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.94f));
            _tourEntryText = CreateText("EntryV", entryCard.transform, "100", _fontMono, 28, ColInk, TextAlignmentOptions.Center, new Vector2(0f, 0.08f), new Vector2(1f, 0.58f));

            var prizeCard = CreateStudioCard("PrizeTile", spot.transform, new Vector2(0.52f, 0.195f), new Vector2(0.94f, 0.315f), ColBaizeTop, ColBaizeBot, ColEmeraldBright, 0.20f);
            CreateText("PrizeK", prizeCard.transform, "WINNER PRIZE", _fontMono, 17, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.94f));
            _tourPrizeText = CreateText("PrizeV", prizeCard.transform, "200", _fontMono, 28, ColGold, TextAlignmentOptions.Center, new Vector2(0f, 0.08f), new Vector2(1f, 0.58f));

            var playBtn = CreateTactileButton("PlayClubArenaBtn", spot.transform, "PLAY MUMBAI GYMKHANA", "INSTANT MATCH · EQUAL STRIKER WEIGHT",
                new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.175f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 28, 0.11f, 0.65f, StartSelectedCityClubMatch);
            var ptx = playBtn.GetComponentsInChildren<TMP_Text>();
            if (ptx.Length > 0) _tourPlayBtnTitle = ptx[0];

            // 6 Heritage City Club Thumbnail Strip
            var strip = CreateStudioCard("SixClubsStrip", root, new Vector2(0.04f, 0.132f), new Vector2(0.96f, 0.285f), ColCardTop, ColCardBot, ColBorderBrass, 0.14f);
            CreateText("StripLbl", strip.transform, "6 HERITAGE CITY CLUBS · TAP TO SWITCH", _fontMono, 18, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.95f));
            for (int i = 0; i < CityClubs.Length; i++)
            {
                int idx = i;
                float x0 = 0.025f + i * 0.159f;
                var slot = CreateStudioCard($"ClubThumb_{i}", strip.transform, new Vector2(x0, 0.08f), new Vector2(x0 + 0.148f, 0.74f), ColCardBot, ColBgDeep, i == 0 ? ColBorderBrass : ColBorderWarm, 0.16f);
                var btn = slot.AddComponent<Button>();
                btn.targetGraphic = slot.GetComponent<Image>();
                slot.AddComponent<TactileBevelButton>();
                btn.onClick.AddListener(() => { _sound?.PlayTap(); _selectedClubIndex = idx; RefreshCityClubCard(); });
                _tourStripSurfaces[i] = slot.GetComponent<StudioCardSurface>();

                CreateArtImage("ThumbBoard", slot.transform, $"Boards3D/{CityClubs[i].BoardId}", new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.94f));
                CreateText("ThumbName", slot.transform, CityClubs[i].ShortName, _fontBody, 17, ColInkSub, TextAlignmentOptions.Center, new Vector2(0f, 0.02f), new Vector2(1f, 0.28f));
            }

            // Private Cross-Play Bar
            CreateTactileButton("TourPrivateBar", root, "PRIVATE FRIEND TABLE  ·  CAR-XXXX", "HOST OR JOIN · ANDROID · iOS · WEB CROSS-PLAY",
                new Vector2(0.04f, 0.032f), new Vector2(0.96f, 0.114f), ColCardTop, ColCardBot, ColBorderBrass, ColGold, 24, 0.07f, 0f, OpenPrivateRoomModal);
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

        private void StepClubCarousel(int delta)
        {
            _sound?.PlayTap();
            _selectedClubIndex = (_selectedClubIndex + delta + CityClubs.Length) % CityClubs.Length;
            RefreshCityClubCard();
        }

        private void RefreshCityClubCard()
        {
            CityClubDef c = CityClubs[_selectedClubIndex];
            if (_tourBadgeText != null) _tourBadgeText.text = $"CLUB {_selectedClubIndex + 1} OF {CityClubs.Length}";
            if (_tourOnlineText != null) _tourOnlineText.text = $"{c.OnlineCount:N0} ONLINE";
            if (_tourClubNameText != null) _tourClubNameText.text = c.Name;
            if (_tourClubSubText != null) _tourClubSubText.text = c.Subtitle;
            if (_tourEntryText != null) _tourEntryText.text = c.EntryCoins.ToString("N0");
            if (_tourPrizeText != null) _tourPrizeText.text = c.PrizeCoins.ToString("N0");
            if (_tourPlayBtnTitle != null) _tourPlayBtnTitle.text = $"PLAY {c.Name}";
            if (_tourBoardPreviewImg != null)
            {
                Sprite sp = LoadArt($"Boards3D/{c.BoardId}");
                if (sp != null) _tourBoardPreviewImg.sprite = sp;
            }
            if (_lobbyHeroClubBadge != null) _lobbyHeroClubBadge.text = $"{c.Name} READY";

            for (int i = 0; i < _tourStripSurfaces.Length; i++)
            {
                if (_tourStripSurfaces[i] == null) continue;
                bool active = i == _selectedClubIndex;
                _tourStripSurfaces[i].Configure(
                    active ? ColCardWarmTop : ColCardBot,
                    active ? ColCardWarmBot : ColBgDeep,
                    active ? ColGold : ColBorderWarm,
                    Color.clear, 0.16f, active ? 0.022f : 0.012f, 0f, active ? 0.18f : 0.08f, 0f);
            }
        }

        // ==================== SCREEN 02b: PRIVATE TABLE VS ====================

        private void BuildVsScreen()
        {
            var root = _vsScreen.transform;
            CreateTactileButton("VsBackBtn", root, "BACK", "", new Vector2(0.04f, 0.91f), new Vector2(0.24f, 0.965f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 24, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                _ws?.SendJson("{\"type\":\"LEAVE_QUEUE\"}");
                ShowScreen("lobby");
            });

            _vsHeaderText = CreateText("VsHeader", root, "CLASSIC QUEEN · 1v1 CLUB MATCH", _fontDisplay, 34, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.81f), new Vector2(0.94f, 0.88f));

            var p1Card = CreateStudioCard("P1Card", root, new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.79f), ColCardTop, ColCardBot, ColEmeraldBright, 0.16f);
            CreateArtImage("P1Figurine", p1Card.transform, "Characters/char_01_arjun_striker", new Vector2(0.04f, 0.06f), new Vector2(0.24f, 0.94f));
            _vsPlayer1Text = CreateText("P1Label", p1Card.transform, _save.displayName, _fontDisplay, 32, ColEmeraldBright, TextAlignmentOptions.Left, new Vector2(0.28f, 0.1f), new Vector2(0.96f, 0.9f));

            var vsBadge = CreateStudioCard("VsCrest", root, new Vector2(0.41f, 0.57f), new Vector2(0.59f, 0.65f), ColCardWarmTop, ColCardWarmBot, ColGold, 0.24f);
            CreateText("VsTxt", vsBadge.transform, "VS", _fontDisplay, 42, ColGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            var p2Card = CreateStudioCard("P2Card", root, new Vector2(0.06f, 0.43f), new Vector2(0.94f, 0.56f), ColCardTop, ColCardBot, ColCrimson, 0.16f);
            CreateArtImage("P2Figurine", p2Card.transform, "Characters/char_02_meera_queen", new Vector2(0.76f, 0.06f), new Vector2(0.96f, 0.94f));
            _vsPlayer2Text = CreateText("P2Label", p2Card.transform, "WAITING FOR CHALLENGER", _fontDisplay, 28, ColCrimsonSoftText, TextAlignmentOptions.Right, new Vector2(0.04f, 0.1f), new Vector2(0.72f, 0.9f));

            var roomCard = CreateStudioCard("RoomCodeCard", root, new Vector2(0.06f, 0.23f), new Vector2(0.94f, 0.405f), ColCardTop, ColCardBot, ColBorderBrass, 0.14f);
            CreateText("CodeKicker", roomCard.transform, "PRIVATE TABLE CODE", _fontBody, 22, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.92f));
            _vsRoomCodeText = CreateText("CodeValue", roomCard.transform, "CAR-XXXX", _fontMono, 46, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.72f));

            CreateTactileButton("CreateRoomBtn", roomCard.transform, "HOST TABLE", "", new Vector2(0.04f, 0.06f), new Vector2(0.48f, 0.34f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 24, 0.10f, 0f, CreatePrivateRoomAction);
            CreateTactileButton("CopyCodeBtn", roomCard.transform, "COPY CODE", "", new Vector2(0.52f, 0.06f), new Vector2(0.96f, 0.34f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 24, 0.10f, 0f, () =>
            {
                _sound?.PlayTap();
                if (!string.IsNullOrEmpty(_activeRoomCode))
                {
#if UNITY_WEBGL && !UNITY_EDITOR
                    CarromCopyText(_activeRoomCode);
#else
                    GUIUtility.systemCopyBuffer = _activeRoomCode;
#endif
                    _vsStatusText.text = $"COPIED {_activeRoomCode} TO CLIPBOARD";
                }
            });

            var joinCard = CreateStudioCard("JoinInputCard", root, new Vector2(0.06f, 0.13f), new Vector2(0.62f, 0.21f), ColCardBot, ColBgDeep, ColBorderBrass, 0.22f);
            _joinCodeInput = CreateInputField("JoinCodeInput", joinCard.transform, "CAR-XXXX");
            CreateTactileButton("JoinCodeBtn", root, "JOIN TABLE", "", new Vector2(0.65f, 0.13f), new Vector2(0.94f, 0.21f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 24, 0.10f, 0f, JoinPrivateRoomAction);

            _vsStatusText = CreateText("VsStatus", root, "EQUAL STRIKER WEIGHT · FAIR CLUB RULES", _fontMono, 20, ColEmeraldBright, TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.11f));
        }

        // ==================== SCREEN 03: LIVE 3D TABLETOP HUD (TRANSPARENT CENTER!) ====================

        private void BuildGameplayHudScreen()
        {
            var root = _playScreen.transform;

            // Top Smoked-Walnut Match HUD with 9 Physical Pocketed Coin Pips per player (ZERO BANNERS!)
            var p1Card = CreateStudioCard("HudP1", root, new Vector2(0.035f, 0.900f), new Vector2(0.365f, 0.975f), ColCardTop, ColCardBot, ColEmeraldBright, 0.22f);
            p1Card.GetComponent<Image>().raycastTarget = false;
            CreateArtImage("HudP1Avatar", p1Card.transform, "Characters/char_01_arjun_striker", new Vector2(0.03f, 0.08f), new Vector2(0.28f, 0.92f));
            _hudP1Name = CreateText("P1Name", p1Card.transform, "You 0/9", _fontBody, 21, ColInk, TextAlignmentOptions.Left, new Vector2(0.30f, 0.48f), new Vector2(0.96f, 0.92f));
            BuildCoinPipRow(p1Card.transform, _hudP1Pips, 0.30f, 0.96f);

            var clockCard = CreateStudioCard("HudClock", root, new Vector2(0.382f, 0.900f), new Vector2(0.618f, 0.975f), ColCardBot, ColBgDeep, ColBorderBrass, 0.22f);
            clockCard.GetComponent<Image>().raycastTarget = false;
            _hudTurnLabel = CreateText("TurnLbl", clockCard.transform, "YOUR STRIKE", _fontBody, 17, ColGold, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.94f));
            _hudClockText = CreateText("ClockTxt", clockCard.transform, "00:25", _fontMono, 32, ColInk, TextAlignmentOptions.Center, new Vector2(0f, 0.06f), new Vector2(1f, 0.58f));

            var p2Card = CreateStudioCard("HudP2", root, new Vector2(0.635f, 0.900f), new Vector2(0.965f, 0.975f), ColCardTop, ColCardBot, ColCrimson, 0.22f);
            p2Card.GetComponent<Image>().raycastTarget = false;
            CreateArtImage("HudP2Avatar", p2Card.transform, "Characters/char_02_meera_queen", new Vector2(0.72f, 0.08f), new Vector2(0.97f, 0.92f));
            _hudP2Name = CreateText("P2Name", p2Card.transform, "Rival 0/9", _fontBody, 21, ColCrimsonSoftText, TextAlignmentOptions.Right, new Vector2(0.04f, 0.48f), new Vector2(0.70f, 0.92f));
            BuildCoinPipRow(p2Card.transform, _hudP2Pips, 0.04f, 0.70f);

            // Red Queen Velvet Pill + Exit + Sound Toggle
            var queenPill = CreateStudioCard("QueenPill", root, new Vector2(0.175f, 0.842f), new Vector2(0.845f, 0.888f), ColCrimsonTint, ColCardBot, ColCrimson, 0.38f);
            queenPill.GetComponent<Image>().raycastTarget = false;
            CreateArtImage("QueenVelvetIcon", queenPill.transform, "Icons3D/icon_crown_queen", new Vector2(0.025f, 0.10f), new Vector2(0.115f, 0.90f));
            _hudQueenPillText = CreateText("QueenTxt", queenPill.transform, "RED QUEEN LIVE · POCKET & COVER +3", _fontBody, 19, ColCrimsonSoftText, TextAlignmentOptions.Center, new Vector2(0.12f, 0f), new Vector2(0.97f, 1f));

            CreateTactileButton("ExitMatchBtn", root, "EXIT", "", new Vector2(0.035f, 0.842f), new Vector2(0.158f, 0.888f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 20, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                if (_isOnlineMatch && _ws != null && _ws.IsConnected) _ws.SendJson("{\"type\":\"FORFEIT\"}");
                ShowScreen("lobby");
            });

            CreateTactileButton("MatchSfxBtn", root, "SFX", "", new Vector2(0.862f, 0.842f), new Vector2(0.965f, 0.888f), ColCardTop, ColCardBot, ColBorderBrass, ColGold, 20, 0.06f, 0f, () =>
            {
                _save.soundMuted = !_save.soundMuted;
                _sound?.SetMuted(_save.soundMuted);
                CarromSaveStore.Save(_save);
                if (_hudToastText != null) _hudToastText.text = _save.soundMuted ? "AUDIO MUTED" : "CARROM FOLEY ON";
            });

            // CENTER 0.255 .. 0.835 IS 100% OPEN TRANSPARENT WINDOW EXPOSING TRUE 3D BEVELED TABLETOP!

            // Brass-Inlay Baseline Slide Rail Card with Live Clearance Indicator
            var railCard = CreateStudioCard("BaselineRailCard", root, new Vector2(0.035f, 0.140f), new Vector2(0.965f, 0.244f), ColCardTop, ColCardBot, ColBorderBrass, 0.18f);
            CreateText("RailHint", railCard.transform, "SLIDE STRIKER ON BASELINE", _fontBody, 18, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.05f, 0.62f), new Vector2(0.54f, 0.92f));
            _hudRailClearanceText = CreateText("RailClear", railCard.transform, "CLEAR · PULL BACK ON STRIKER", _fontMono, 17, ColEmeraldBright, TextAlignmentOptions.Right, new Vector2(0.45f, 0.62f), new Vector2(0.95f, 0.92f));
            _baselineSlider = CreateBaselineSlider(railCard.transform);
            _baselineSlider.onValueChanged.AddListener(v => _tabletop3D.SetStrikerSlideNormalized(v));

            _hudToastText = CreateText("HudToast", root, "", _fontMono, 19, ColGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.106f), new Vector2(0.95f, 0.136f));

            // 4 Dark Smoked-Walnut Carrom Reaction Medallions (ZERO ADS!)
            string[] emotes = { "Nice Cut", "Rebound", "Cover It", "Well Played" };
            string[] emoteWires = { "nice_cut", "rebound", "cover_it", "well_played" };
            string[] emoteIcons = { "Icons3D/icon_emote_nice", "Icons3D/icon_emote_clutch", "Icons3D/icon_emote_queen", "Icons3D/icon_emote_gg" };
            for (int i = 0; i < 4; i++)
            {
                string wire = emoteWires[i];
                string label = emotes[i];
                float x0 = 0.035f + i * 0.236f;
                var btnGo = CreateStudioCard($"Emote_{i}", root, new Vector2(x0, 0.024f), new Vector2(x0 + 0.220f, 0.098f), ColCardTop, ColCardBot, ColBorderBrass, 0.22f, 0.08f);
                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = btnGo.GetComponent<Image>();
                btnGo.AddComponent<TactileBevelButton>();
                CreateArtImage("CarromBadge3D", btnGo.transform, emoteIcons[i], new Vector2(0.06f, 0.14f), new Vector2(0.38f, 0.86f));
                CreateText("Lbl", btnGo.transform, label, _fontDisplay, 18, ColInk, TextAlignmentOptions.Left, new Vector2(0.40f, 0.10f), new Vector2(0.96f, 0.90f));
                btn.onClick.AddListener(() =>
                {
                    _sound?.PlayTap();
                    _hudToastText.text = $"YOU: {label.ToUpperInvariant()}";
                    if (_isOnlineMatch && _ws != null && _ws.IsConnected) _ws.SendJson($"{{\"type\":\"EMOTE\",\"emote\":\"{wire}\"}}");
                });
            }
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

            CreateTactileButton("RematchBtn", root, "RE-RACK & REMATCH", "FRESH BOARD · ALTERNATE BREAK", new Vector2(0.05f, 0.288f), new Vector2(0.95f, 0.405f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 36, 0.11f, 0.65f, () =>
            {
                _sound?.PlayTap();
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                {
                    _ws.SendJson("{\"type\":\"REMATCH\"}");
                    _vicSubtitleText.text = "RE-RACK SENT · WAITING FOR CHALLENGER...";
                }
                else if (_matchState != null && _matchState.Mode == CarromMode.TrickShot) StartTrickShotLevel(_matchState.TrickShotId);
                else StartSelectedCityClubMatch();
            });

            CreateTactileButton("DoubleCoinsBtn", root, "2X CLUB COINS", "OPT-IN REWARD VIDEO · ZERO FORCED ADS", new Vector2(0.05f, 0.165f), new Vector2(0.95f, 0.268f), ColSaffronTop, ColSaffronBot, ColSaffronLip, ColDarkText, 30, 0.11f, 0f, () =>
            {
                if (_doubleCoinsClaimed || _lastMatchCoinsWon <= 0) return;
                _doubleCoinsClaimed = true;
                _sound?.PlayChestSparkle();
                _save.coins += _lastMatchCoinsWon;
                CarromSaveStore.Save(_save);
                _vicCoinsText.text = $"+{_lastMatchCoinsWon * 2:N0} (2X)";
                RefreshAllHudLabels();
            });

            CreateTactileButton("ShareCardBtn", root, "SHARE CARD", "", new Vector2(0.05f, 0.055f), new Vector2(0.48f, 0.145f), ColCardTop, ColCardBot, ColBorderBrass, ColInk, 26, 0.07f, 0f, () =>
            {
                _sound?.PlayTap();
                _share?.ExportAndShare(_save.displayName, _selectedMode.ToString(), _matchState?.Team0Score ?? 0, _matchState?.Team1Score ?? 0, _lastMatchEloDelta, _lastMatchQueenCovered);
                _vicSubtitleText.text = "MATCH CARD EXPORTED!";
            });

            CreateTactileButton("VicHomeBtn", root, "CLUB LOUNGE", "", new Vector2(0.52f, 0.055f), new Vector2(0.95f, 0.145f), ColCardTop, ColCardBot, ColBorderBrass, ColGold, 26, 0.07f, 0f, () =>
            {
                _sound?.PlayTap();
                ShowScreen("lobby");
            });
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
                CreateText("LvNum", row.transform, $"BOARD {def.Id:00}", _fontMono, 21, earnedStars > 0 ? ColEmeraldBright : ColGold, TextAlignmentOptions.Left, new Vector2(0.15f, 0.56f), new Vector2(0.42f, 0.90f));
                CreateText("LvTitle", row.transform, def.Title, _fontDisplay, 28, ColInk, TextAlignmentOptions.Left, new Vector2(0.15f, 0.28f), new Vector2(0.72f, 0.62f));
                CreateText("LvMeta", row.transform, $"SET {def.Chapter} · PAR {def.ParShots} · {earnedStars}/3 STARS · +{def.CoinReward}", _fontMono, 18, ColInkSub, TextAlignmentOptions.Left, new Vector2(0.15f, 0.06f), new Vector2(0.72f, 0.32f));

                int capturedId = def.Id;
                CreateTactileButton($"PlayBoard_{def.Id}", row.transform, "STRIKE", "", new Vector2(0.74f, 0.18f), new Vector2(0.96f, 0.82f), ColEmeraldTop, ColEmeraldBot, ColEmeraldLip, Color.white, 23, 0.10f, 0f, () => StartTrickShotLevel(capturedId));
            }
        }

        // ==================== SCREEN 06: STRIKER KIT BAG (ZERO BANNER ADS!) ====================

        private void BuildKitBagScreen()
        {
            var root = _kitBagScreen.transform;
            CreateText("KitBagTitle", root, "KIT BAG", _fontDisplay, 46, ColInk, TextAlignmentOptions.Left, new Vector2(0.05f, 0.910f), new Vector2(0.55f, 0.970f));
            var cPill = CreateStudioCard("KitCoinPill", root, new Vector2(0.68f, 0.914f), new Vector2(0.96f, 0.968f), ColCardTop, ColCardBot, ColBorderBrass, 0.42f);
            CreateArtImage("KitBagCoin3D", cPill.transform, "Icons3D/icon_coin_gold", new Vector2(0.08f, 0.14f), new Vector2(0.36f, 0.86f));
            _kitBagCoinsHeader = CreateText("KitBagCoins", cPill.transform, "500", _fontMono, 26, ColGold, TextAlignmentOptions.Center, new Vector2(0.36f, 0f), new Vector2(0.96f, 1f));
            CreateText("KitBagGuarantee", root, "100% COSMETIC · EQUAL STRIKER PHYSICS · 6 CITY BOARDS", _fontBody, 19, ColEmeraldBright, TextAlignmentOptions.Left, new Vector2(0.05f, 0.872f), new Vector2(0.95f, 0.908f));

            _kitBagGridRoot = CreateVerticalScroll("KitBagScroll", root, new Vector2(0.04f, 0.100f), new Vector2(0.96f, 0.860f));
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
                string btnLbl = equipped ? "IN PLAY" : owned ? "USE" : "24H TRIAL";
                Color topC = equipped ? ColBaizeTop : owned ? ColEmeraldTop : ColSaffronTop;
                Color botC = equipped ? ColBaizeBot : owned ? ColEmeraldBot : ColSaffronBot;
                Color lipC = equipped ? ColEmeraldBright : owned ? ColEmeraldLip : ColSaffronLip;
                Color txtCol = (!equipped && !owned) ? ColDarkText : Color.white;
                CreateTactileButton($"Act_{cid}", row.transform, btnLbl, "", new Vector2(0.70f, 0.20f), new Vector2(0.96f, 0.80f), topC, botC, lipC, txtCol, 22, equipped ? 0f : 0.10f, 0f, () =>
                {
                    _sound?.PlayTap();
                    if (owned)
                    {
                        if (item.category == "striker") _save.equippedStrikerId = cid;
                        else if (item.category == "board") _save.equippedBoardId = cid;
                        else if (item.category == "puck") _save.equippedPuckId = cid;
                        else _save.equippedTrailId = cid;
                        CarromSaveStore.Save(_save);
                        _aws?.EquipCosmetic(cid, ApplyServerPlayerDto, _ => { });
                    }
                    else
                    {
                        if (item.category == "striker") _save.equippedStrikerId = cid;
                        else if (item.category == "board") _save.equippedBoardId = cid;
                        CarromSaveStore.Save(_save);
                        _aws?.StartCosmeticTrial(cid, ApplyServerPlayerDto, _ => { });
                    }
                    RefreshAllHudLabels();
                    RebuildKitBagGrid();
                });
            }
        }

        // ==================== SCREEN 07: CLUB RANKS ====================

        private void BuildRanksScreen()
        {
            var root = _ranksScreen.transform;
            CreateArtImage("RanksTrophy", root, "Icons3D/icon_trophy_arena", new Vector2(0.04f, 0.880f), new Vector2(0.16f, 0.972f));
            CreateText("RanksTitle", root, "CLUB RANKS", _fontDisplay, 44, ColInk, TextAlignmentOptions.Left, new Vector2(0.18f, 0.912f), new Vector2(0.95f, 0.970f));
            CreateText("RanksSub", root, "DISTRICT · STATE · NATIONAL · WORLD STANDINGS", _fontBody, 19, ColGold, TextAlignmentOptions.Left, new Vector2(0.18f, 0.876f), new Vector2(0.95f, 0.912f));
            _ranksListRoot = CreateVerticalScroll("RanksScroll", root, new Vector2(0.04f, 0.100f), new Vector2(0.96f, 0.862f));
        }

        private void RefreshRanksList()
        {
            if (_ranksListRoot == null) return;
            for (int i = _ranksListRoot.childCount - 1; i >= 0; i--) Destroy(_ranksListRoot.GetChild(i).gameObject);

            if (_aws != null)
            {
                _aws.FetchGlobalLeaderboard(25, res =>
                {
                    if (res?.entries == null) return;
                    for (int i = _ranksListRoot.childCount - 1; i >= 0; i--) Destroy(_ranksListRoot.GetChild(i).gameObject);
                    for (int i = 0; i < res.entries.Length; i++)
                    {
                        var r = res.entries[i];
                        AddRankRow(r.rank, r.displayName, r.countryCode, r.eloRating, r.playerLevel);
                    }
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
            CreateText("Rk", row.transform, $"#{rank}", _fontMono, 26, rank <= 3 ? ColGold : ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.02f, 0.1f), new Vector2(0.13f, 0.9f));
            CreateArtImage("Av", row.transform, chars[(rank - 1) % chars.Length], new Vector2(0.13f, 0.12f), new Vector2(0.23f, 0.88f));
            CreateText("Nm", row.transform, $"{name} ({cc})", _fontDisplay, 27, ColInk, TextAlignmentOptions.Left, new Vector2(0.25f, 0.1f), new Vector2(0.68f, 0.9f));
            CreateText("El", row.transform, $"LV {lv} · {elo:N0}", _fontMono, 23, ColEmeraldBright, TextAlignmentOptions.Right, new Vector2(0.68f, 0.1f), new Vector2(0.95f, 0.9f));
        }

        // ==================== DARK ROSEWOOD & BRASS BOTTOM NAV ====================

        private void BuildBottomTabBar()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _tabBar = CreateStudioCard("BottomTabBar", uiRoot, new Vector2(0f, 0f), new Vector2(1f, 0.086f), ColCardTop, ColBgDeep, ColBorderBrass, 0.02f);
            string[] tabs = { "CLUB", "TRICKS", "KIT BAG", "RANKS" };
            string[] ids = { "lobby", "tricks", "kitbag", "ranks" };
            for (int i = 0; i < 4; i++)
            {
                string target = ids[i];
                var btn = CreateTactileButton($"Tab_{tabs[i]}", _tabBar.transform, tabs[i], "",
                    new Vector2(0.02f + i * 0.245f, 0.12f), new Vector2(0.255f + i * 0.245f, 0.88f),
                    ColCardBot, ColBgDeep, ColBorderWarm, i == 0 ? ColGold : ColInkMuted, 22, 0.05f, 0f, () => { _sound?.PlayTap(); ShowScreen(target); });
                _tabLabels[i] = btn.GetComponentInChildren<TMP_Text>();
            }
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

        private Slider CreateBaselineSlider(Transform parent)
        {
            var go = new GameObject("BaselineSlider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, 0.12f);
            rt.anchorMax = new Vector2(0.95f, 0.58f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bg = CreateStudioCard("Track", go.transform, new Vector2(0f, 0.28f), new Vector2(1f, 0.72f), ColBgDeep, ColCardBot, ColBorderBrass, 0.48f);
            bg.GetComponent<Image>().raycastTarget = false;

            var glowGo = new GameObject("ClearanceGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(bg.transform, false);
            var grt = glowGo.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.08f, 0.34f);
            grt.anchorMax = new Vector2(0.92f, 0.66f);
            grt.offsetMin = Vector2.zero;
            grt.offsetMax = Vector2.zero;
            _hudRailGlowImg = glowGo.GetComponent<Image>();
            _hudRailGlowImg.color = new Color(0.165f, 0.776f, 0.455f, 0.48f);
            _hudRailGlowImg.raycastTarget = false;

            var handleArea = CreateRect("HandleArea", go.transform, new Vector2(0.05f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);
            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(handleArea, false);
            var hrt = handleGo.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(82f, 82f);
            _sliderStrikerKnob = handleGo.GetComponent<Image>();
            _sliderStrikerKnob.preserveAspect = true;
            Sprite strikerSp = LoadArt("Pieces3D/striker_cobalt_comet");
            if (strikerSp != null) { _sliderStrikerKnob.sprite = strikerSp; _sliderStrikerKnob.color = Color.white; }
            else { _sliderStrikerKnob.sprite = _circleSprite; _sliderStrikerKnob.color = ColGold; }

            var slider = go.GetComponent<Slider>();
            slider.minValue = -1f;
            slider.maxValue = 1f;
            slider.value = 0f;
            slider.handleRect = hrt;
            slider.targetGraphic = _sliderStrikerKnob;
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
