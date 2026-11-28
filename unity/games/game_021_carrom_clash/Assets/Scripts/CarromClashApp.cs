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
    /// 100% Carrom-Native Tactile Club App Orchestrator (Unity 6.3 LTS).
    /// Warm Boric-Chalk Ivory, Deep Heritage Club Emerald, Burnished Rosewood, Crimson Queen Ruby,
    /// and Antique Brass palette with 100% Carrom terminology (Club Tables, Trick Shots, Kit Bag,
    /// Club Kit Boxes, Club Ranks), wooden-coin click foley on every touch, and zero banner ads in gameplay.
    /// </summary>
    public class CarromClashApp : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CarromCopyText(string text);
#endif

        // 100% Authentic Carrom Club Heritage Palette (Warm Chalk, Rosewood, Club Emerald, Brass, Crimson Queen)
        private static readonly Color ColCanvas = new Color(0.980f, 0.965f, 0.941f, 1f);        // #FAF6F0 Warm Boric Chalk
        private static readonly Color ColSurface = new Color(1.000f, 0.992f, 0.976f, 1f);       // #FFFDF9 Warm Ivory Paper
        private static readonly Color ColSurfaceBottom = new Color(0.969f, 0.945f, 0.902f, 1f); // #F7F1E6 Birch Cream
        private static readonly Color ColBorder = new Color(0.898f, 0.847f, 0.765f, 1f);        // #E5D8C3 Cedar Sand
        private static readonly Color ColTray = new Color(0.937f, 0.898f, 0.831f, 1f);          // #EFE5D4 Powdered Birch
        private static readonly Color ColTrayBottom = new Color(0.898f, 0.847f, 0.761f, 1f);
        private static readonly Color ColBaizeTop = new Color(0.086f, 0.314f, 0.220f, 1f);      // #165038 Heritage Club Baize
        private static readonly Color ColBaizeBottom = new Color(0.051f, 0.212f, 0.145f, 1f);   // #0D3625 Deep Felt
        private static readonly Color ColInk = new Color(0.165f, 0.090f, 0.051f, 1f);           // #2A170D Deep Rosewood Ink
        private static readonly Color ColInkBottom = new Color(0.247f, 0.137f, 0.078f, 1f);
        private static readonly Color ColInkMuted = new Color(0.451f, 0.353f, 0.282f, 1f);      // #735A48 Warm Walnut Muted
        private static readonly Color ColEmeraldTop = new Color(0.086f, 0.502f, 0.294f, 1f);    // #16804B Primary Club CTA
        private static readonly Color ColEmerald = new Color(0.059f, 0.349f, 0.212f, 1f);       // #0F5936
        private static readonly Color ColEmeraldLip = new Color(0.035f, 0.220f, 0.133f, 1f);    // #093822
        private static readonly Color ColAmberTop = new Color(0.918f, 0.424f, 0.098f, 1f);      // #EA6C19 Burnt Saffron CTA
        private static readonly Color ColAmber = new Color(0.761f, 0.255f, 0.047f, 1f);         // #C2410C
        private static readonly Color ColAmberLip = new Color(0.569f, 0.180f, 0.035f, 1f);
        private static readonly Color ColBrassTop = new Color(0.961f, 0.761f, 0.278f, 1f);      // #F5C247 Antique Brass
        private static readonly Color ColBrass = new Color(0.769f, 0.498f, 0.067f, 1f);         // #C47F11
        private static readonly Color ColCrimson = new Color(0.745f, 0.114f, 0.212f, 1f);       // #BE1D36 Crimson Queen

        private CarromSoundStudio _sound;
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

        // Screens
        private RectTransform _safeAreaRoot;
        private GameObject _lobbyScreen;
        private GameObject _vsScreen;
        private GameObject _playScreen;
        private GameObject _victoryScreen;
        private GameObject _tricksScreen;
        private GameObject _kitBagScreen;
        private GameObject _ranksScreen;
        private GameObject _tabBar;
        private GameObject _lobbyBanner;

        // Live UI refs
        private TMP_Text _lobbyPlayerName;
        private TMP_Text _lobbyEloText;
        private TMP_Text _lobbyCoinsText;
        private TMP_Text _lobbyPlaySubText;
        private TMP_Text _lobbyStatusToast;
        private Image _lobbyMiniBoardImg;
        private Image _lobbyMiniStrikerImg;
        private readonly Button[] _modeButtons = new Button[4];
        private readonly StudioCardSurface[] _modeButtonSurfaces = new StudioCardSurface[4];
        private readonly TMP_Text[] _kitBoxLabels = new TMP_Text[4];
        private readonly Image[] _kitBoxIcons = new Image[4];
        private readonly Button[] _kitBoxButtons = new Button[4];

        // VS / Private Table UI refs
        private TMP_Text _vsHeaderText;
        private TMP_Text _vsRoomCodeText;
        private TMP_Text _vsPlayer1Text;
        private TMP_Text _vsPlayer2Text;
        private TMP_Text _vsStatusText;
        private TMP_InputField _joinCodeInput;

        // Gameplay HUD refs (ZERO banners!)
        private CarromBoardView _boardView;
        private TMP_Text _hudP1Name;
        private TMP_Text _hudP1Score;
        private TMP_Text _hudP2Name;
        private TMP_Text _hudP2Score;
        private TMP_Text _hudTurnLabel;
        private TMP_Text _hudClockText;
        private TMP_Text _hudQueenPillText;
        private TMP_Text _hudToastText;
        private Slider _baselineSlider;
        private Image _sliderStrikerKnob;

        // Victory refs
        private TMP_Text _vicTitleText;
        private TMP_Text _vicSubtitleText;
        private TMP_Text _vicScoreText;
        private TMP_Text _vicEloText;
        private TMP_Text _vicCoinsText;
        private TMP_Text _vicQueenBadgeText;

        // Dynamic lists
        private Transform _tricksListRoot;
        private Transform _kitBagGridRoot;
        private Transform _ranksListRoot;
        private TMP_Text _tricksStarsHeader;
        private TMP_Text _kitBagCoinsHeader;

        // Runtime match state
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

            BuildAllScreens();
            WireWebSocketHandlers();
            RefreshAllHudLabels();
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
            if (_playScreen != null && _playScreen.activeSelf && _matchState != null && !_matchState.IsFinished && !_boardView.IsAnimating)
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
            if (ta != null)
            {
                _catalog = JsonUtility.FromJson<CosmeticsCatalogFile>(ta.text);
            }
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
                    if (_ws != null && !_ws.IsConnected)
                    {
                        _ws.Connect(_aws.GetWebSocketUrl());
                    }
                    ShowLobbyToast("CLUB TABLES OPEN · EQUAL STRIKER WEIGHT");
                },
                err =>
                {
                    ShowLobbyToast("OFFLINE CLUB MODE · 20 TRICK SHOTS READY");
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
            _ws.OnDisconnected += reason =>
            {
                ShowLobbyToast("RECONNECTING TO CLUB HALL...");
            };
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
                StartGameplayView(p1, p2);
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
                _boardView.PlayTrajectory(outcome);
            }
            else if (type == "EMOTE")
            {
                var dto = JsonUtility.FromJson<WsEmoteDto>(rawJson);
                if (_hudToastText != null && dto != null)
                {
                    _hudToastText.text = $"SEAT {dto.seat + 1}: {dto.emote.ToUpperInvariant()}";
                }
            }
            else if (type == "MATCH_FINISHED")
            {
                var dto = JsonUtility.FromJson<WsMatchFinishedDto>(rawJson);
                if (_matchState != null && dto != null)
                {
                    int localTeam = CarromEngine.GetTeamForSeat(_localSeat, _matchState.PlayerCount);
                    bool won = dto.winnerTeam == localTeam;
                    ShowVictoryPodium(won, dto.team0Score, dto.team1Score, dto.antiFarmSuppressed ? 0 : (won ? 24 : -18), won && !dto.antiFarmSuppressed ? 250 : 0);
                }
            }
        }

        // ==================== MODE LAUNCHERS ====================

        private void StartOnlineQueue()
        {
            _sound?.PlayTap();
            string modeWire = _selectedMode == CarromMode.DiscPool ? "disc_pool" : _selectedMode == CarromMode.Freestyle ? "freestyle" : "classic_queen";

            if (_ws != null && _ws.IsConnected)
            {
                _vsHeaderText.text = $"{modeWire.Replace("_", " ").ToUpperInvariant()} · {(_selectedPlayerCount == 4 ? "2v2 PAIRS" : "1v1 CLUB MATCH")}";
                _vsRoomCodeText.text = "RACKING BOARD";
                _vsPlayer1Text.text = $"{_save.displayName} ({_save.eloRating} ELO)";
                _vsPlayer2Text.text = "MATCHING CLUB CHALLENGER...";
                _vsStatusText.text = "EQUAL STRIKER WEIGHT · INSTANT TABLE READY";
                ShowScreen("vs");
                _ws.SendJson($"{{\"type\":\"JOIN_QUEUE\",\"mode\":\"{modeWire}\",\"playerCount\":{_selectedPlayerCount},\"allowBotFallback\":true}}");
            }
            else
            {
                _isOnlineMatch = false;
                _matchState = CarromEngine.CreateStandardMatch(_selectedMode, _selectedPlayerCount);
                _localSeat = 0;
                StartGameplayView(_save.displayName, "Ananya_Club");
            }
        }

        private void OpenPrivateRoomModal()
        {
            _sound?.PlayTap();
            _vsHeaderText.text = "PRIVATE CLUB TABLE";
            _vsPlayer1Text.text = $"{_save.displayName} (BREAK)";
            _vsPlayer2Text.text = "SHARE CODE OR JOIN FRIEND TABLE";
            _vsRoomCodeText.text = string.IsNullOrEmpty(_activeRoomCode) ? "CAR-XXXX" : _activeRoomCode;
            _vsStatusText.text = "MOBILE & WEB CROSS-PLAY · EQUAL STRIKERS";
            ShowScreen("vs");
        }

        private void CreatePrivateRoomAction()
        {
            _sound?.PlayTap();
            if (_ws == null || !_ws.IsConnected)
            {
                _vsStatusText.text = "CONNECTING TO CLUB HALL... TRY AGAIN IN 1S";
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
            StartGameplayView(_save.displayName, $"PAR {def.ParShots} · BOARD {def.Id}");
        }

        private void StartGameplayView(string p1Name, string p2Name)
        {
            ShowScreen("play");
            _hudP1Name.text = p1Name;
            _hudP2Name.text = p2Name;
            _turnClockSec = 25f;
            _lastDisplayedClockSec = 25;
            if (_hudClockText != null) _hudClockText.text = "00:25";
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

            // Force layout pass BEFORE binding match state so AspectRatioFitter computes exact board pixels on mobile!
            Canvas.ForceUpdateCanvases();
            _boardView.ApplyBoardTheme(_save.equippedBoardId, _save.equippedStrikerId);
            bool myTurn = _matchState.ActiveSeat == _localSeat;
            _boardView.BindMatchState(_matchState, _localSeat, myTurn, _save.equippedStrikerId);
            UpdateGameplayHud();
        }

        private void HandleLocalShotCommitted(ShotCommand cmd)
        {
            if (_matchState == null || _matchState.IsFinished) return;
            if (_isOnlineMatch && _ws != null && _ws.IsConnected)
            {
                _boardView.SetCanShoot(false);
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
            _boardView.PlayTrajectory(outcome);
        }

        private void HandleShotAnimationCompleted(ShotOutcome outcome)
        {
            if (_matchState == null) return;
            _turnClockSec = 25f;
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
                    int delta = won ? 20 : -12;
                    int coins = won ? 250 : 0;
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
            _boardView.SetCanShoot(myTurn);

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
                PowerMicro = 560_000L
            };
            _sound?.PlayStrikerFlick(0.56f);
            ShotOutcome outcome = CarromEngine.ExecuteShot(_matchState, cmd, recordTrajectory: true);
            _boardView.PlayTrajectory(outcome);
        }

        private void UpdateGameplayHud()
        {
            if (_matchState == null) return;
            _hudP1Score.text = _matchState.Team0Score.ToString();
            _hudP2Score.text = _matchState.Mode == CarromMode.TrickShot
                ? $"SHOT {_matchState.ShotCount}/{_matchState.TrickMaxShots}"
                : _matchState.Team1Score.ToString();

            bool myTurn = _matchState.ActiveSeat == _localSeat;
            _hudTurnLabel.text = myTurn ? "YOUR STRIKE" : $"SEAT {_matchState.ActiveSeat + 1} TURN";

            _hudQueenPillText.text = _matchState.QueenState switch
            {
                QueenState.OnBoard => "RED QUEEN LIVE · POCKET & COVER +3",
                QueenState.PendingCoverTeam0 => "COVER THE QUEEN NOW!",
                QueenState.PendingCoverTeam1 => "RIVAL TO COVER QUEEN",
                QueenState.CoveredTeam0 => "QUEEN COVERED (+3 PTS)",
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

            _vicTitleText.text = won ? "BOARD CLEARED" : "MATCH COMPLETE";
            _vicSubtitleText.text = _matchState != null && _matchState.Mode == CarromMode.TrickShot
                ? $"TRICK BOARD {_matchState.TrickShotId} · {_matchState.TrickStarsEarned} STARS EARNED"
                : $"MUMBAI GYMKHANA · {(_matchState?.ShotCount ?? 0)} STRIKES";
            _vicScoreText.text = $"{score0}  —  {score1}";
            _vicEloText.text = eloDelta >= 0 ? $"+{eloDelta}" : eloDelta.ToString();
            _vicCoinsText.text = $"+{coinsWon}";
            _vicQueenBadgeText.text = _lastMatchQueenCovered ? "RED QUEEN COVERED (+3 BONUS)" : "CLEAN FINISH · EQUAL STRIKER WEIGHT";

            RefreshAllHudLabels();
            ShowScreen("victory");
        }

        // ==================== SCREEN NAVIGATION ====================

        private void ShowScreen(string id)
        {
            _lobbyScreen.SetActive(id == "lobby");
            _vsScreen.SetActive(id == "vs");
            _playScreen.SetActive(id == "play");
            _victoryScreen.SetActive(id == "victory");
            _tricksScreen.SetActive(id == "tricks");
            _kitBagScreen.SetActive(id == "kitbag");
            _ranksScreen.SetActive(id == "ranks");

            bool showTabBar = id == "lobby" || id == "tricks" || id == "kitbag" || id == "ranks";
            _tabBar.SetActive(showTabBar);

            // HARD POLICY GATE: Adaptive banner strictly hidden during active gameplay, VS, and Victory!
            bool showLobbyBanner = id == "lobby" || id == "kitbag" || id == "ranks";
            _lobbyBanner.SetActive(showLobbyBanner);

            if (id == "tricks") RebuildTricksList();
            if (id == "kitbag") RebuildKitBagGrid();
            if (id == "ranks") RefreshRanksList();
        }

        private void RefreshAllHudLabels()
        {
            if (_lobbyPlayerName != null) _lobbyPlayerName.text = _save.displayName;
            if (_lobbyEloText != null) _lobbyEloText.text = $"LV {_save.playerLevel} · {_save.eloRating:N0} ELO · STREAK {_save.winStreak}";
            if (_lobbyCoinsText != null) _lobbyCoinsText.text = _save.coins.ToString("N0");
            if (_kitBagCoinsHeader != null) _kitBagCoinsHeader.text = _save.coins.ToString("N0");
            if (_tricksStarsHeader != null) _tricksStarsHeader.text = $"{CarromSaveStore.GetTotalSagaStars(_save)} / 60 STARS";

            if (_lobbyMiniBoardImg != null)
            {
                Sprite bsp = LoadArt($"Boards3D/{_save.equippedBoardId}") ?? LoadArt("Boards3D/board_hinoki_maple");
                if (bsp != null) _lobbyMiniBoardImg.sprite = bsp;
            }
            if (_lobbyMiniStrikerImg != null)
            {
                Sprite ssp = LoadArt($"Pieces3D/{_save.equippedStrikerId}") ?? LoadArt("Pieces3D/striker_cobalt_comet");
                if (ssp != null) _lobbyMiniStrikerImg.sprite = ssp;
            }

            string modeLabel = _selectedMode == CarromMode.DiscPool ? "DISC POOL"
                : _selectedMode == CarromMode.Freestyle ? "FREESTYLE 120"
                : _selectedPlayerCount == 4 ? "2v2 PAIRS CLASSIC" : "CLASSIC QUEEN & COVER";
            if (_lobbyPlaySubText != null)
            {
                _lobbyPlaySubText.text = $"{modeLabel} · BREAK FIRST · WIN 250";
            }

            // Refresh 4-slot Club Kit Box Dock (Rosewood Caddy, Striker Case, Maharaja Trunk, Club Vault)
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
                }
                if (_kitBoxIcons[slot] != null)
                {
                    if (box != null)
                    {
                        string key = box.rarity.ToLowerInvariant() switch
                        {
                            "silver" => "Icons3D/icon_chest_silver",
                            "gold" => "Icons3D/icon_chest_gold",
                            "emperor" => "Icons3D/icon_chest_emperor",
                            _ => "Icons3D/icon_chest_bronze"
                        };
                        _kitBoxIcons[slot].sprite = LoadArt(key);
                        _kitBoxIcons[slot].color = Color.white;
                        _kitBoxIcons[slot].enabled = _kitBoxIcons[slot].sprite != null;
                    }
                    else
                    {
                        _kitBoxIcons[slot].sprite = LoadArt("Icons3D/icon_chest_bronze");
                        _kitBoxIcons[slot].color = new Color(1f, 1f, 1f, 0.24f);
                        _kitBoxIcons[slot].enabled = _kitBoxIcons[slot].sprite != null;
                    }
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
                }, err =>
                {
                    ShowLobbyToast("ROSEWOOD CADDY OPENED (+120 COINS)");
                    _save.coins += 120;
                    _save.winChests.RemoveAll(c => c.slotIndex == slotIndex);
                    CarromSaveStore.Save(_save);
                    RefreshAllHudLabels();
                });
            }
            else
            {
                _save.coins += 120;
                _save.winChests.RemoveAll(c => c.slotIndex == slotIndex);
                CarromSaveStore.Save(_save);
                RefreshAllHudLabels();
                ShowLobbyToast("CLUB KIT BOX OPENED (+120 COINS)");
            }
        }

        private void ShowLobbyToast(string msg)
        {
            if (_lobbyStatusToast != null) _lobbyStatusToast.text = msg;
        }

        // ==================== UI BUILDER (HERITAGE CARROM CLUB) ====================

        private void BuildAllScreens()
        {
            var bgImg = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            bgImg.color = ColCanvas;
            bgImg.raycastTarget = false;

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(CarromSafeAreaFitter));
            safeGo.transform.SetParent(transform, false);
            _safeAreaRoot = safeGo.GetComponent<RectTransform>();
            _safeAreaRoot.anchorMin = Vector2.zero;
            _safeAreaRoot.anchorMax = Vector2.one;
            _safeAreaRoot.offsetMin = Vector2.zero;
            _safeAreaRoot.offsetMax = Vector2.zero;
            safeGo.GetComponent<CarromSafeAreaFitter>().ApplySafeArea(force: true);

            _lobbyScreen = CreateScreenRoot("01_Club_Lobby_Hub");
            _vsScreen = CreateScreenRoot("02_Club_Table_Matchmaking");
            _playScreen = CreateScreenRoot("03_Live_Carrom_Board_HUD");
            _victoryScreen = CreateScreenRoot("04_Board_Cleared_Rematch");
            _tricksScreen = CreateScreenRoot("05_Club_Trick_Shots");
            _kitBagScreen = CreateScreenRoot("06_Striker_Kit_Bag");
            _ranksScreen = CreateScreenRoot("07_Club_Ranks");

            BuildLobbyScreen();
            BuildVsScreen();
            BuildGameplayScreen();
            BuildVictoryScreen();
            BuildTricksScreen();
            BuildKitBagScreen();
            BuildRanksScreen();
            BuildLobbyBannerAndTabBar();
        }

        private void BuildLobbyScreen()
        {
            var root = _lobbyScreen.transform;

            // Strictly 2 Header Clusters (Left: 3D Club Avatar + Hot-Hand Streak; Right: Rosewood-Brass Club Coin + SFX)
            var header = CreateRect("Header", root, new Vector2(0f, 0.90f), new Vector2(1f, 0.975f), new Vector2(40f, 0f), new Vector2(-40f, 0f));

            var leftCluster = CreateStudioCard("ProfileCluster", header, new Vector2(0f, 0.06f), new Vector2(0.62f, 0.94f), ColSurface, ColSurfaceBottom, ColBorder, 0.24f);
            CreateArtImage("AvatarFigurine", leftCluster.transform, "Characters/char_01_arjun_striker", new Vector2(0.02f, 0.08f), new Vector2(0.22f, 0.92f));
            CreateArtImage("StreakStriker", leftCluster.transform, "Icons3D/icon_flame_streak", new Vector2(0.15f, 0.04f), new Vector2(0.27f, 0.46f));
            _lobbyPlayerName = CreateText("PlayerName", leftCluster.transform, _save.displayName, _fontDisplay, 32, ColInk, TextAlignmentOptions.Left, new Vector2(0.27f, 0.48f), new Vector2(0.96f, 0.92f));
            _lobbyEloText = CreateText("PlayerElo", leftCluster.transform, "LV 1 · 1,200 ELO", _fontMono, 20, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.27f, 0.08f), new Vector2(0.96f, 0.46f));

            var coinCard = CreateStudioCard("CoinPill", header, new Vector2(0.64f, 0.12f), new Vector2(0.87f, 0.88f), ColSurface, ColSurfaceBottom, ColBorder, 0.42f);
            CreateArtImage("ClubCoin3D", coinCard.transform, "Icons3D/icon_coin_gold", new Vector2(0.08f, 0.14f), new Vector2(0.38f, 0.86f));
            _lobbyCoinsText = CreateText("CoinsVal", coinCard.transform, "500", _fontMono, 28, ColInk, TextAlignmentOptions.Center, new Vector2(0.36f, 0f), new Vector2(0.96f, 1f));

            CreateTactileButton("MuteBtn", header, "SFX", "", new Vector2(0.89f, 0.12f), new Vector2(1f, 0.88f), ColSurface, ColSurfaceBottom, ColBorder, ColInk, 20, 0.06f, 0f, () =>
            {
                _save.soundMuted = !_save.soundMuted;
                _sound?.SetMuted(_save.soundMuted);
                CarromSaveStore.Save(_save);
                ShowLobbyToast(_save.soundMuted ? "BOARD AUDIO MUTED" : "CARROM WOOD AUDIO ON");
            });

            // Hero Club Table Showcase Card (Deep Club Emerald Felt tray + Real Rosewood Carrom Board + Brass Board Trophy)
            var hero = CreateStudioCard("HeroCard", root, new Vector2(0.04f, 0.46f), new Vector2(0.96f, 0.885f), ColSurface, ColSurfaceBottom, ColBorder, 0.09f);
            CreateText("Kicker", hero.transform, "MUMBAI GYMKHANA · TABLE 3", _fontBody, 22, ColEmerald, TextAlignmentOptions.Left, new Vector2(0.05f, 0.89f), new Vector2(0.76f, 0.96f));
            CreateText("BrandTitle", hero.transform, "CARROM CLASH", _fontDisplay, 48, ColInk, TextAlignmentOptions.Left, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.89f));

            var tray = CreateStudioCard("MiniBoardTray", hero.transform, new Vector2(0.05f, 0.40f), new Vector2(0.95f, 0.76f), ColBaizeTop, ColBaizeBottom, ColBrass, 0.11f);
            _lobbyMiniBoardImg = CreateArtImage("MiniBoard3D", tray.transform, "Boards3D/board_hinoki_maple", new Vector2(0.28f, 0.05f), new Vector2(0.72f, 0.95f));
            if (_lobbyMiniBoardImg != null)
            {
                CreateArtImage("MiniQueen3D", _lobbyMiniBoardImg.transform, "Pieces3D/piece_queen_crimson", new Vector2(0.45f, 0.45f), new Vector2(0.55f, 0.55f));
                CreateArtImage("MiniWhite1", _lobbyMiniBoardImg.transform, "Pieces3D/piece_puck_white", new Vector2(0.36f, 0.50f), new Vector2(0.45f, 0.59f));
                CreateArtImage("MiniBlack1", _lobbyMiniBoardImg.transform, "Pieces3D/piece_puck_black", new Vector2(0.55f, 0.50f), new Vector2(0.64f, 0.59f));
                CreateArtImage("MiniWhite2", _lobbyMiniBoardImg.transform, "Pieces3D/piece_puck_white", new Vector2(0.46f, 0.56f), new Vector2(0.55f, 0.65f));
                _lobbyMiniStrikerImg = CreateArtImage("MiniStriker3D", _lobbyMiniBoardImg.transform, "Pieces3D/striker_cobalt_comet", new Vector2(0.43f, 0.14f), new Vector2(0.57f, 0.28f));
            }
            CreateArtImage("HeroFigurine", tray.transform, "Characters/char_01_arjun_striker", new Vector2(0.03f, 0.06f), new Vector2(0.25f, 0.94f));
            CreateArtImage("HeroTrophy", tray.transform, "Icons3D/icon_trophy_arena", new Vector2(0.75f, 0.10f), new Vector2(0.97f, 0.90f));

            // 4-Mode Segmented Control
            var seg = CreateStudioCard("ModeSegmented", hero.transform, new Vector2(0.05f, 0.27f), new Vector2(0.95f, 0.375f), ColTray, ColTrayBottom, ColBorder, 0.26f);
            string[] modeNames = { "Disc Pool", "Classic", "Freestyle", "2v2 Pairs" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var btn = CreateTactileButton($"Mode_{i}", seg.transform, modeNames[i], "",
                    new Vector2(0.015f + i * 0.244f, 0.10f), new Vector2(0.252f + i * 0.244f, 0.90f),
                    i == 1 ? ColSurface : new Color(1f, 1f, 1f, 0f),
                    i == 1 ? ColSurfaceBottom : new Color(1f, 1f, 1f, 0f),
                    i == 1 ? ColBorder : Color.clear,
                    ColInk, 21, 0f, 0f, () => SelectMode(idx));
                _modeButtons[i] = btn;
                _modeButtonSurfaces[i] = btn.GetComponent<StudioCardSurface>();
            }

            // Primary Deep Heritage Club Emerald 3D CTA with Brass Gloss Sheen
            var playBtn = CreateTactileButton("PlayOnlineBtn", hero.transform, "PLAY CLUB 1v1", "CLASSIC QUEEN & COVER · BREAK FIRST · WIN 250",
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.24f), ColEmeraldTop, ColEmerald, ColEmeraldLip, Color.white, 38, 0.11f, 0.65f, StartOnlineQueue);
            var playTexts = playBtn.GetComponentsInChildren<TMP_Text>();
            if (playTexts.Length > 1) _lobbyPlaySubText = playTexts[1];

            // Secondary Row: Private CAR-XXXX Table + Offline Trick Shots
            CreateTactileButton("PrivateRoomCard", root, "PRIVATE TABLE", "CAR-XXXX · 1v1 & 2v2 PAIRS",
                new Vector2(0.04f, 0.34f), new Vector2(0.485f, 0.445f), ColSurface, ColSurfaceBottom, ColBorder, ColInk, 26, 0.06f, 0f, OpenPrivateRoomModal);
            CreateTactileButton("TrickShotsCard", root, "TRICK SHOTS", "20 OFFLINE BOARDS · 0 WALLS",
                new Vector2(0.515f, 0.34f), new Vector2(0.96f, 0.445f), ColSurface, ColSurfaceBottom, ColBorder, ColInk, 26, 0.06f, 0f, () => { _sound?.PlayTap(); ShowScreen("tricks"); });

            // 4-Slot Club Kit Boxes (Rosewood Coin Caddy, Striker Case, Maharaja Trunk, Club Vault)
            CreateText("KitBoxKicker", root, "CLUB KIT BOXES", _fontBody, 22, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.05f, 0.302f), new Vector2(0.6f, 0.332f));
            for (int slot = 0; slot < 4; slot++)
            {
                float x0 = 0.04f + slot * 0.235f;
                var cardGo = CreateStudioCard($"KitBoxSlot_{slot}", root, new Vector2(x0, 0.192f), new Vector2(x0 + 0.215f, 0.298f), ColSurface, ColSurfaceBottom, ColBorder, 0.18f);
                var btn = cardGo.AddComponent<Button>();
                btn.targetGraphic = cardGo.GetComponent<Image>();
                cardGo.AddComponent<TactileBevelButton>();

                _kitBoxIcons[slot] = CreateArtImage("KitBoxIcon3D", cardGo.transform, "Icons3D/icon_chest_bronze", new Vector2(0.14f, 0.34f), new Vector2(0.86f, 0.94f));
                _kitBoxLabels[slot] = CreateText("KitBoxLbl", cardGo.transform, "WIN 1v1", _fontMono, 18, ColInk, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.36f));
                _kitBoxButtons[slot] = btn;
            }

            _lobbyStatusToast = CreateText("LobbyToast", root, "100% COSMETIC KIT BAG · EQUAL STRIKER WEIGHT", _fontMono, 20, ColEmerald, TextAlignmentOptions.Center, new Vector2(0.05f, 0.156f), new Vector2(0.95f, 0.186f));
        }

        private void SelectMode(int idx)
        {
            _sound?.PlayTap();
            if (idx == 0) { _selectedMode = CarromMode.DiscPool; _selectedPlayerCount = 2; }
            else if (idx == 1) { _selectedMode = CarromMode.ClassicQueen; _selectedPlayerCount = 2; }
            else if (idx == 2) { _selectedMode = CarromMode.Freestyle; _selectedPlayerCount = 2; }
            else { _selectedMode = CarromMode.ClassicQueen; _selectedPlayerCount = 4; }

            for (int i = 0; i < 4; i++)
            {
                if (_modeButtonSurfaces[i] != null)
                {
                    bool active = i == idx;
                    _modeButtonSurfaces[i].Configure(
                        active ? ColSurface : new Color(1f, 1f, 1f, 0f),
                        active ? ColSurfaceBottom : new Color(1f, 1f, 1f, 0f),
                        active ? ColBorder : Color.clear,
                        Color.clear, 0.22f, active ? 0.012f : 0f, 0f, active ? 0.16f : 0f, 0f);
                }
            }
            RefreshAllHudLabels();
        }

        private void BuildVsScreen()
        {
            var root = _vsScreen.transform;
            CreateTactileButton("VsBackBtn", root, "BACK", "", new Vector2(0.04f, 0.90f), new Vector2(0.24f, 0.955f), ColSurface, ColSurfaceBottom, ColBorder, ColInk, 24, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                _ws?.SendJson("{\"type\":\"LEAVE_QUEUE\"}");
                ShowScreen("lobby");
            });

            _vsHeaderText = CreateText("VsHeader", root, "CLASSIC QUEEN · 1v1 CLUB MATCH", _fontDisplay, 36, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.87f));

            var p1Card = CreateStudioCard("P1Card", root, new Vector2(0.06f, 0.65f), new Vector2(0.94f, 0.78f), ColSurface, ColSurfaceBottom, ColEmerald, 0.16f);
            CreateArtImage("P1Figurine", p1Card.transform, "Characters/char_01_arjun_striker", new Vector2(0.04f, 0.06f), new Vector2(0.24f, 0.94f));
            _vsPlayer1Text = CreateText("P1Label", p1Card.transform, _save.displayName, _fontDisplay, 34, ColEmerald, TextAlignmentOptions.Left, new Vector2(0.28f, 0.1f), new Vector2(0.96f, 0.9f));

            var vsBadge = CreateStudioCard("VsCrest", root, new Vector2(0.41f, 0.56f), new Vector2(0.59f, 0.64f), ColInk, ColInkBottom, ColBrassTop, 0.24f);
            CreateText("VsTxt", vsBadge.transform, "VS", _fontDisplay, 42, ColBrassTop, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            var p2Card = CreateStudioCard("P2Card", root, new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.55f), ColSurface, ColSurfaceBottom, ColCrimson, 0.16f);
            CreateArtImage("P2Figurine", p2Card.transform, "Characters/char_02_meera_queen", new Vector2(0.76f, 0.06f), new Vector2(0.96f, 0.94f));
            _vsPlayer2Text = CreateText("P2Label", p2Card.transform, "WAITING FOR CHALLENGER", _fontDisplay, 30, ColCrimson, TextAlignmentOptions.Right, new Vector2(0.04f, 0.1f), new Vector2(0.72f, 0.9f));

            var roomCard = CreateStudioCard("RoomCodeCard", root, new Vector2(0.06f, 0.23f), new Vector2(0.94f, 0.40f), ColSurface, ColSurfaceBottom, ColBorder, 0.14f);
            CreateText("CodeKicker", roomCard.transform, "PRIVATE TABLE CODE", _fontBody, 22, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.92f));
            _vsRoomCodeText = CreateText("CodeValue", roomCard.transform, "CAR-XXXX", _fontMono, 46, ColInk, TextAlignmentOptions.Center, new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.72f));

            CreateTactileButton("CreateRoomBtn", roomCard.transform, "HOST TABLE", "", new Vector2(0.04f, 0.06f), new Vector2(0.48f, 0.34f), ColEmeraldTop, ColEmerald, ColEmeraldLip, Color.white, 24, 0.10f, 0f, CreatePrivateRoomAction);
            CreateTactileButton("CopyCodeBtn", roomCard.transform, "COPY CODE", "", new Vector2(0.52f, 0.06f), new Vector2(0.96f, 0.34f), ColAmberTop, ColAmber, ColAmberLip, Color.white, 24, 0.10f, 0f, () =>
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

            var joinCard = CreateStudioCard("JoinInputCard", root, new Vector2(0.06f, 0.13f), new Vector2(0.62f, 0.21f), ColSurface, ColSurfaceBottom, ColBorder, 0.22f);
            _joinCodeInput = CreateInputField("JoinCodeInput", joinCard.transform, "CAR-XXXX");
            CreateTactileButton("JoinCodeBtn", root, "JOIN TABLE", "", new Vector2(0.65f, 0.13f), new Vector2(0.94f, 0.21f), ColEmeraldTop, ColEmerald, ColEmeraldLip, Color.white, 24, 0.10f, 0f, JoinPrivateRoomAction);

            _vsStatusText = CreateText("VsStatus", root, "EQUAL STRIKER WEIGHT · FAIR CLUB RULES", _fontMono, 21, ColEmerald, TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.11f));
        }

        private void BuildGameplayScreen()
        {
            var root = _playScreen.transform;

            // Compact Top Match HUD (ZERO BANNER ADS!)
            var p1Card = CreateStudioCard("HudP1", root, new Vector2(0.04f, 0.89f), new Vector2(0.36f, 0.965f), ColSurface, ColSurfaceBottom, ColEmerald, 0.20f);
            CreateArtImage("HudP1Avatar", p1Card.transform, "Characters/char_01_arjun_striker", new Vector2(0.04f, 0.08f), new Vector2(0.32f, 0.92f));
            _hudP1Name = CreateText("P1Name", p1Card.transform, "You", _fontBody, 22, ColEmerald, TextAlignmentOptions.Left, new Vector2(0.34f, 0.50f), new Vector2(0.96f, 0.94f));
            _hudP1Score = CreateText("P1Score", p1Card.transform, "0", _fontMono, 32, ColInk, TextAlignmentOptions.Left, new Vector2(0.34f, 0.06f), new Vector2(0.96f, 0.52f));

            var clockCard = CreateStudioCard("HudClock", root, new Vector2(0.38f, 0.89f), new Vector2(0.62f, 0.965f), ColInk, ColInkBottom, ColBrass, 0.22f);
            _hudTurnLabel = CreateText("TurnLbl", clockCard.transform, "YOUR STRIKE", _fontBody, 17, ColBrassTop, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.94f));
            _hudClockText = CreateText("ClockTxt", clockCard.transform, "00:25", _fontMono, 32, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 0.05f), new Vector2(1f, 0.56f));

            var p2Card = CreateStudioCard("HudP2", root, new Vector2(0.64f, 0.89f), new Vector2(0.96f, 0.965f), ColSurface, ColSurfaceBottom, ColBorder, 0.20f);
            CreateArtImage("HudP2Avatar", p2Card.transform, "Characters/char_02_meera_queen", new Vector2(0.68f, 0.08f), new Vector2(0.96f, 0.92f));
            _hudP2Name = CreateText("P2Name", p2Card.transform, "Rival", _fontBody, 22, ColCrimson, TextAlignmentOptions.Right, new Vector2(0.04f, 0.50f), new Vector2(0.66f, 0.94f));
            _hudP2Score = CreateText("P2Score", p2Card.transform, "0", _fontMono, 32, ColInk, TextAlignmentOptions.Right, new Vector2(0.04f, 0.06f), new Vector2(0.66f, 0.52f));

            // Red Queen Velvet Medallion Pill + Exit Button
            var queenPill = CreateStudioCard("QueenPill", root, new Vector2(0.18f, 0.832f), new Vector2(0.90f, 0.878f), new Color(1f, 0.955f, 0.955f, 1f), new Color(0.992f, 0.910f, 0.915f, 1f), new Color(0.950f, 0.720f, 0.740f, 1f), 0.36f);
            CreateArtImage("QueenVelvetIcon", queenPill.transform, "Icons3D/icon_crown_queen", new Vector2(0.025f, 0.10f), new Vector2(0.115f, 0.90f));
            _hudQueenPillText = CreateText("QueenTxt", queenPill.transform, "RED QUEEN LIVE · POCKET & COVER +3", _fontBody, 19, ColCrimson, TextAlignmentOptions.Center, new Vector2(0.12f, 0f), new Vector2(0.97f, 1f));

            CreateTactileButton("ExitMatchBtn", root, "EXIT", "", new Vector2(0.04f, 0.832f), new Vector2(0.16f, 0.878f), ColSurface, ColSurfaceBottom, ColBorder, ColInk, 20, 0.06f, 0f, () =>
            {
                _sound?.PlayTap();
                if (_isOnlineMatch && _ws != null && _ws.IsConnected) _ws.SendJson("{\"type\":\"FORFEIT\"}");
                ShowScreen("lobby");
            });

            // Bounded BoardSlot guarantees AspectRatioFitter.FitInParent NEVER overflows into BaselineRailCard on short mobile screens!
            var boardSlotRt = CreateRect("CarromBoardSlot", root, new Vector2(0.03f, 0.274f), new Vector2(0.97f, 0.820f), Vector2.zero, Vector2.zero);

            // Hero Square Photorealistic Carrom Board (isolated nested Canvas so 60Hz coin glide never rebuilds static HUD!)
            var boardGo = new GameObject("CarromBoardStage", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter), typeof(Canvas), typeof(GraphicRaycaster));
            boardGo.transform.SetParent(boardSlotRt, false);
            var boardCanvas = boardGo.GetComponent<Canvas>();
            boardCanvas.overrideSorting = false;
            var brt = boardGo.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            var arf = boardGo.GetComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1f;

            _boardView = boardGo.AddComponent<CarromBoardView>();
            _boardView.Initialize(brt, _roundedSprite, _circleSprite, _sound);
            _boardView.OnLocalShotCommitted += HandleLocalShotCommitted;
            _boardView.OnShotAnimationCompleted += HandleShotAnimationCompleted;

            // Tactile Baseline Slide Rail Card with real 3D Striker knob + Boric Powder Slide Sound
            var railCard = CreateStudioCard("BaselineRailCard", root, new Vector2(0.04f, 0.162f), new Vector2(0.96f, 0.262f), ColSurface, ColSurfaceBottom, ColBorder, 0.18f);
            CreateText("RailHint", railCard.transform, "SLIDE STRIKER ON BASELINE · PULL BACK & FLICK", _fontBody, 19, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.92f));
            _baselineSlider = CreateBaselineSlider(railCard.transform);
            _baselineSlider.onValueChanged.AddListener(v => _boardView.SetStrikerSlideNormalized(v));

            _hudToastText = CreateText("HudToast", root, "", _fontMono, 20, ColEmerald, TextAlignmentOptions.Center, new Vector2(0.05f, 0.122f), new Vector2(0.95f, 0.155f));

            // 4 Authentic Carrom Club Reaction Badges (ZERO EMOJIS · ZERO BANNERS!)
            string[] emotes = { "Nice Cut", "Rebound", "Cover It", "Well Played" };
            string[] emoteWires = { "nice_cut", "rebound", "cover_it", "well_played" };
            string[] emoteIcons = { "Icons3D/icon_emote_nice", "Icons3D/icon_emote_clutch", "Icons3D/icon_emote_queen", "Icons3D/icon_emote_gg" };
            for (int i = 0; i < 4; i++)
            {
                string wire = emoteWires[i];
                string label = emotes[i];
                float x0 = 0.04f + i * 0.235f;
                var btnGo = CreateStudioCard($"Emote_{i}", root, new Vector2(x0, 0.040f), new Vector2(x0 + 0.215f, 0.112f), ColSurface, ColSurfaceBottom, ColBorder, 0.22f, 0.08f);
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

        private void BuildVictoryScreen()
        {
            var root = _victoryScreen.transform;

            // Real 3D Brass & Rosewood Carrom Board Championship Trophy
            CreateArtImage("VictoryTrophy3D", root, "Icons3D/icon_trophy_arena", new Vector2(0.30f, 0.785f), new Vector2(0.70f, 0.960f));

            _vicTitleText = CreateText("VicTitle", root, "BOARD CLEARED", _fontDisplay, 56, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.705f), new Vector2(0.94f, 0.785f));
            _vicSubtitleText = CreateText("VicSub", root, "MUMBAI GYMKHANA · CLASSIC QUEEN 1v1", _fontBody, 23, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.06f, 0.662f), new Vector2(0.94f, 0.702f));

            var statsCard = CreateStudioCard("VicStatsCard", root, new Vector2(0.05f, 0.435f), new Vector2(0.95f, 0.648f), ColSurface, ColSurfaceBottom, ColBorder, 0.14f);
            _vicScoreText = CreateText("VicScore", statsCard.transform, "24  —  11", _fontMono, 54, ColInk, TextAlignmentOptions.Center, new Vector2(0.05f, 0.64f), new Vector2(0.95f, 0.92f));
            CreateArtImage("VicQueenIcon", statsCard.transform, "Icons3D/icon_crown_queen", new Vector2(0.10f, 0.45f), new Vector2(0.19f, 0.61f));
            _vicQueenBadgeText = CreateText("VicQueen", statsCard.transform, "RED QUEEN COVERED (+3 BONUS)", _fontBody, 22, ColCrimson, TextAlignmentOptions.Center, new Vector2(0.18f, 0.46f), new Vector2(0.92f, 0.60f));

            var eloTile = CreateStudioCard("EloTile", statsCard.transform, new Vector2(0.05f, 0.08f), new Vector2(0.47f, 0.42f), ColTray, ColTrayBottom, ColBorder, 0.18f);
            CreateText("EloK", eloTile.transform, "CLUB RATING", _fontBody, 20, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.92f));
            _vicEloText = CreateText("EloV", eloTile.transform, "+24", _fontMono, 36, ColEmerald, TextAlignmentOptions.Center, new Vector2(0f, 0.08f), new Vector2(1f, 0.56f));

            var coinTile = CreateStudioCard("CoinTile", statsCard.transform, new Vector2(0.53f, 0.08f), new Vector2(0.95f, 0.42f), ColTray, ColTrayBottom, ColBorder, 0.18f);
            CreateArtImage("VicCoin3D", coinTile.transform, "Icons3D/icon_coin_gold", new Vector2(0.10f, 0.12f), new Vector2(0.32f, 0.54f));
            CreateText("CoinK", coinTile.transform, "CLUB COINS", _fontBody, 20, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.92f));
            _vicCoinsText = CreateText("CoinV", coinTile.transform, "+250", _fontMono, 36, ColBrass, TextAlignmentOptions.Center, new Vector2(0.28f, 0.08f), new Vector2(0.96f, 0.56f));

            CreateTactileButton("RematchBtn", root, "RE-RACK & REMATCH", "FRESH BOARD · ALTERNATE BREAK", new Vector2(0.05f, 0.288f), new Vector2(0.95f, 0.405f), ColEmeraldTop, ColEmerald, ColEmeraldLip, Color.white, 36, 0.11f, 0.65f, () =>
            {
                _sound?.PlayTap();
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                {
                    _ws.SendJson("{\"type\":\"REMATCH\"}");
                    _vicSubtitleText.text = "RE-RACK SENT · WAITING FOR CHALLENGER...";
                }
                else if (_matchState != null && _matchState.Mode == CarromMode.TrickShot)
                {
                    StartTrickShotLevel(_matchState.TrickShotId);
                }
                else
                {
                    StartOnlineQueue();
                }
            });

            CreateTactileButton("DoubleCoinsBtn", root, "2X CLUB COINS (+250)", "OPT-IN REWARD VIDEO · ZERO FORCED ADS", new Vector2(0.05f, 0.165f), new Vector2(0.95f, 0.268f), ColAmberTop, ColAmber, ColAmberLip, Color.white, 30, 0.11f, 0f, () =>
            {
                if (_doubleCoinsClaimed || _lastMatchCoinsWon <= 0) return;
                _doubleCoinsClaimed = true;
                _sound?.PlayChestSparkle();
                _save.coins += _lastMatchCoinsWon;
                CarromSaveStore.Save(_save);
                _vicCoinsText.text = $"+{_lastMatchCoinsWon * 2} (2X)";
                RefreshAllHudLabels();
            });

            CreateTactileButton("ShareCardBtn", root, "SHARE CARD", "", new Vector2(0.05f, 0.055f), new Vector2(0.48f, 0.145f), ColSurface, ColSurfaceBottom, ColBorder, ColInk, 26, 0.07f, 0f, () =>
            {
                _sound?.PlayTap();
                _share?.ExportAndShare(_save.displayName, _selectedMode.ToString(), _matchState?.Team0Score ?? 0, _matchState?.Team1Score ?? 0, _lastMatchEloDelta, _lastMatchQueenCovered);
                _vicSubtitleText.text = "MATCH CARD EXPORTED!";
            });

            CreateTactileButton("VicHomeBtn", root, "CLUB LOBBY", "", new Vector2(0.52f, 0.055f), new Vector2(0.95f, 0.145f), ColSurface, ColSurfaceBottom, ColBorder, ColInk, 26, 0.07f, 0f, () =>
            {
                _sound?.PlayTap();
                ShowScreen("lobby");
            });
        }

        private void BuildTricksScreen()
        {
            var root = _tricksScreen.transform;
            CreateArtImage("TricksCoachFigurine", root, "Characters/char_04_zara_blitz", new Vector2(0.04f, 0.875f), new Vector2(0.18f, 0.965f));
            CreateText("TricksTitle", root, "TRICK SHOTS", _fontDisplay, 44, ColInk, TextAlignmentOptions.Left, new Vector2(0.20f, 0.91f), new Vector2(0.68f, 0.965f));
            _tricksStarsHeader = CreateText("TricksStars", root, "0 / 60 STARS", _fontMono, 24, ColBrass, TextAlignmentOptions.Right, new Vector2(0.66f, 0.912f), new Vector2(0.95f, 0.960f));
            CreateText("TricksSub", root, "20 OFFLINE CARROM BOARDS · ZERO ENERGY WALLS", _fontBody, 19, ColEmerald, TextAlignmentOptions.Left, new Vector2(0.20f, 0.875f), new Vector2(0.95f, 0.908f));

            _tricksListRoot = CreateVerticalScroll("TricksScroll", root, new Vector2(0.04f, 0.115f), new Vector2(0.96f, 0.86f));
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
                surf.Configure(ColSurface, ColSurfaceBottom, ColBorder, Color.clear, 0.16f, 0.012f, 0f, 0.14f, 0f);
                row.GetComponent<LayoutElement>().preferredHeight = 132f;

                CreateArtImage("StageBadge", row.transform, earnedStars >= 3 ? "Icons3D/icon_crown_queen" : "Icons3D/icon_emote_nice", new Vector2(0.03f, 0.22f), new Vector2(0.12f, 0.78f));
                CreateText("LvNum", row.transform, $"BOARD {def.Id:00}", _fontMono, 22, earnedStars > 0 ? ColEmerald : ColAmber, TextAlignmentOptions.Left, new Vector2(0.14f, 0.56f), new Vector2(0.38f, 0.90f));
                CreateText("LvTitle", row.transform, def.Title, _fontDisplay, 28, ColInk, TextAlignmentOptions.Left, new Vector2(0.14f, 0.28f), new Vector2(0.72f, 0.62f));
                CreateText("LvMeta", row.transform, $"SET {def.Chapter} · PAR {def.ParShots} · {earnedStars}/3 STARS · +{def.CoinReward}", _fontMono, 19, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.14f, 0.06f), new Vector2(0.72f, 0.32f));

                int capturedId = def.Id;
                CreateTactileButton($"PlayBoard_{def.Id}", row.transform, "STRIKE", "", new Vector2(0.74f, 0.18f), new Vector2(0.96f, 0.82f), ColEmeraldTop, ColEmerald, ColEmeraldLip, Color.white, 23, 0.10f, 0f, () => StartTrickShotLevel(capturedId));
            }
        }

        private void BuildKitBagScreen()
        {
            var root = _kitBagScreen.transform;
            CreateText("KitBagTitle", root, "KIT BAG", _fontDisplay, 46, ColInk, TextAlignmentOptions.Left, new Vector2(0.05f, 0.90f), new Vector2(0.55f, 0.96f));
            CreateArtImage("KitBagCoin3D", root, "Icons3D/icon_coin_gold", new Vector2(0.70f, 0.905f), new Vector2(0.77f, 0.955f));
            _kitBagCoinsHeader = CreateText("KitBagCoins", root, "500", _fontMono, 28, ColInk, TextAlignmentOptions.Right, new Vector2(0.76f, 0.905f), new Vector2(0.95f, 0.955f));
            CreateText("KitBagGuarantee", root, "100% COSMETIC · EQUAL STRIKER WEIGHT GUARANTEED", _fontBody, 20, ColEmerald, TextAlignmentOptions.Left, new Vector2(0.05f, 0.865f), new Vector2(0.95f, 0.898f));

            _kitBagGridRoot = CreateVerticalScroll("KitBagScroll", root, new Vector2(0.04f, 0.175f), new Vector2(0.96f, 0.85f));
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
                surf.Configure(ColSurface, ColSurfaceBottom, equipped ? ColEmerald : ColBorder, Color.clear, 0.16f, equipped ? 0.020f : 0.012f, 0f, 0.14f, 0f);
                row.GetComponent<LayoutElement>().preferredHeight = 148f;

                CreateArtImage("Preview3D", row.transform, ResolveCosmeticArtPath(item), new Vector2(0.03f, 0.12f), new Vector2(0.17f, 0.88f));
                CreateText("Name", row.transform, item.name, _fontDisplay, 28, ColInk, TextAlignmentOptions.Left, new Vector2(0.19f, 0.50f), new Vector2(0.68f, 0.90f));
                CreateText("Sub", row.transform, $"{item.category.ToUpperInvariant()} · LV {item.requiredLevel} · {item.coinCost} COINS", _fontMono, 19, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.19f, 0.12f), new Vector2(0.68f, 0.48f));

                string cid = item.id;
                string btnLbl = equipped ? "IN PLAY" : owned ? "USE" : "24H TRIAL";
                Color topC = equipped ? ColTray : owned ? ColEmeraldTop : ColAmberTop;
                Color botC = equipped ? ColTrayBottom : owned ? ColEmerald : ColAmber;
                Color lipC = equipped ? ColBorder : owned ? ColEmeraldLip : ColAmberLip;
                Color txtCol = equipped ? ColInk : Color.white;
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

        private void BuildRanksScreen()
        {
            var root = _ranksScreen.transform;
            CreateArtImage("RanksTrophy", root, "Icons3D/icon_trophy_arena", new Vector2(0.04f, 0.875f), new Vector2(0.16f, 0.965f));
            CreateText("RanksTitle", root, "CLUB RANKS", _fontDisplay, 44, ColInk, TextAlignmentOptions.Left, new Vector2(0.18f, 0.905f), new Vector2(0.95f, 0.965f));
            CreateText("RanksSub", root, "DISTRICT · STATE · NATIONAL · WORLD STANDINGS", _fontBody, 19, ColEmerald, TextAlignmentOptions.Left, new Vector2(0.18f, 0.870f), new Vector2(0.95f, 0.905f));
            _ranksListRoot = CreateVerticalScroll("RanksScroll", root, new Vector2(0.04f, 0.175f), new Vector2(0.96f, 0.855f));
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
            surf.Configure(ColSurface, ColSurfaceBottom, rank <= 3 ? ColBrass : ColBorder, Color.clear, 0.18f, 0.012f, 0f, 0.14f, 0f);
            row.GetComponent<LayoutElement>().preferredHeight = 112f;

            string[] chars = { "Characters/char_01_arjun_striker", "Characters/char_02_meera_queen", "Characters/char_03_kenji_master", "Characters/char_04_zara_blitz" };
            CreateText("Rk", row.transform, $"#{rank}", _fontMono, 26, rank <= 3 ? ColBrass : ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.02f, 0.1f), new Vector2(0.13f, 0.9f));
            CreateArtImage("Av", row.transform, chars[(rank - 1) % chars.Length], new Vector2(0.13f, 0.12f), new Vector2(0.23f, 0.88f));
            CreateText("Nm", row.transform, $"{name} ({cc})", _fontDisplay, 27, ColInk, TextAlignmentOptions.Left, new Vector2(0.25f, 0.1f), new Vector2(0.68f, 0.9f));
            CreateText("El", row.transform, $"LV {lv} · {elo:N0}", _fontMono, 23, ColEmerald, TextAlignmentOptions.Right, new Vector2(0.68f, 0.1f), new Vector2(0.95f, 0.9f));
        }

        private void BuildLobbyBannerAndTabBar()
        {
            Transform uiRoot = _safeAreaRoot != null ? _safeAreaRoot : transform;
            _lobbyBanner = CreateStudioCard("LobbyAdaptiveBanner", uiRoot, new Vector2(0.04f, 0.095f), new Vector2(0.96f, 0.150f), ColTray, ColTrayBottom, ColBorder, 0.24f);
            CreateText("BannerTxt", _lobbyBanner.transform, "ADAPTIVE BANNER DOCK · HIDDEN IN ACTIVE GAMEPLAY", _fontMono, 18, ColInkMuted, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            _tabBar = CreateStudioCard("BottomTabBar", uiRoot, new Vector2(0f, 0f), new Vector2(1f, 0.088f), ColSurface, ColSurfaceBottom, ColBorder, 0.02f);
            string[] tabs = { "Play", "Tricks", "Ranks", "Kit Bag" };
            string[] ids = { "lobby", "tricks", "ranks", "kitbag" };
            for (int i = 0; i < 4; i++)
            {
                string target = ids[i];
                CreateTactileButton($"Tab_{tabs[i]}", _tabBar.transform, tabs[i].ToUpperInvariant(), "",
                    new Vector2(0.02f + i * 0.245f, 0.12f), new Vector2(0.255f + i * 0.245f, 0.88f),
                    ColSurface, ColSurfaceBottom, ColBorder, ColInk, 22, 0.05f, 0f, () => { _sound?.PlayTap(); ShowScreen(target); });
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

        private GameObject CreateStudioCard(
            string name,
            Transform parent,
            Vector2 aMin,
            Vector2 aMax,
            Color top,
            Color bottom,
            Color border,
            float cornerRadius = 0.14f,
            float lipHeight = 0f,
            float sheenSpeed = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var surf = go.AddComponent<StudioCardSurface>();
            surf.Configure(top, bottom, border, border, cornerRadius, border.a > 0.01f ? 0.014f : 0f, lipHeight, 0.18f, sheenSpeed);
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
            if (sp != null)
            {
                img.sprite = sp;
                img.color = Color.white;
            }
            else
            {
                img.sprite = _circleSprite;
                img.color = new Color(0.88f, 0.84f, 0.78f, 0.4f);
            }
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

        private Button CreateTactileButton(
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
            Action onClick)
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
                CreateText("Sub", go.transform, subtitle, _fontMono, Mathf.Max(18f, fontSize * 0.50f), new Color(fg.r, fg.g, fg.b, 0.88f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.46f));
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
            var txt = CreateText("Text", textArea, "", _fontMono, 32, ColInk, TextAlignmentOptions.Left, Vector2.zero, Vector2.one);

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
            rt.anchorMin = new Vector2(0.06f, 0.14f);
            rt.anchorMax = new Vector2(0.94f, 0.58f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bg = CreateStudioCard("Track", go.transform, new Vector2(0f, 0.30f), new Vector2(1f, 0.70f), ColTray, ColTrayBottom, ColBorder, 0.48f);
            bg.GetComponent<Image>().raycastTarget = false;

            var handleArea = CreateRect("HandleArea", go.transform, new Vector2(0.05f, 0f), new Vector2(0.95f, 1f), Vector2.zero, Vector2.zero);
            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(handleArea, false);
            var hrt = handleGo.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(76f, 76f);
            _sliderStrikerKnob = handleGo.GetComponent<Image>();
            _sliderStrikerKnob.preserveAspect = true;
            Sprite strikerSp = LoadArt("Pieces3D/striker_cobalt_comet");
            if (strikerSp != null)
            {
                _sliderStrikerKnob.sprite = strikerSp;
                _sliderStrikerKnob.color = Color.white;
            }
            else
            {
                _sliderStrikerKnob.sprite = _circleSprite;
                _sliderStrikerKnob.color = ColCrimson;
            }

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
