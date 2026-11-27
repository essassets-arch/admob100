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
    /// Flagship Apple Arcade Tactile Studio App Orchestrator for Carrom Clash (Unity 6.3 LTS).
    /// Drives all 6 core screens (Home Lobby Hub, Matchmaking / CAR-XXXX VS Clash, Live Carrom Board HUD
    /// with ZERO banner ads, Victory Podium & 1-Tap Rematch, Offline Trick-Shot Saga, and Cosmetic-Only Armory)
    /// plus Global Leagues & Offline/Online deterministic dual-mode gameplay.
    /// </summary>
    public class CarromClashApp : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CarromCopyText(string text);
#endif

        // Studio Palette Tokens (Porcelain Alabaster)
        private static readonly Color ColCanvas = new Color(0.965f, 0.969f, 0.980f, 1f);
        private static readonly Color ColSurface = Color.white;
        private static readonly Color ColTray = new Color(0.918f, 0.937f, 0.969f, 1f);
        private static readonly Color ColInk = new Color(0.059f, 0.090f, 0.165f, 1f);
        private static readonly Color ColInkMuted = new Color(0.392f, 0.455f, 0.545f, 1f);
        private static readonly Color ColCobalt = new Color(0.145f, 0.388f, 0.922f, 1f);
        private static readonly Color ColCobaltLip = new Color(0.118f, 0.251f, 0.686f, 1f);
        private static readonly Color ColEmerald = new Color(0.020f, 0.588f, 0.412f, 1f);
        private static readonly Color ColEmeraldLip = new Color(0.016f, 0.471f, 0.341f, 1f);
        private static readonly Color ColGold = new Color(0.961f, 0.620f, 0.043f, 1f);
        private static readonly Color ColCoral = new Color(0.976f, 0.451f, 0.086f, 1f);
        private static readonly Color ColCrimson = new Color(0.863f, 0.149f, 0.149f, 1f);

        private CarromSoundStudio _sound;
        private CarromAwsClient _aws;
        private CarromDuelSocket _ws;
        private CarromShareCardRenderer _share;

        private TMP_FontAsset _fontDisplay;
        private TMP_FontAsset _fontBody;
        private TMP_FontAsset _fontMono;
        private Sprite _roundedSprite;
        private Sprite _circleSprite;

        private CarromSaveData _save;
        private CosmeticsCatalogFile _catalog;

        // Screens
        private GameObject _lobbyScreen;
        private GameObject _vsScreen;
        private GameObject _playScreen;
        private GameObject _victoryScreen;
        private GameObject _sagaScreen;
        private GameObject _armoryScreen;
        private GameObject _leaguesScreen;
        private GameObject _tabBar;
        private GameObject _lobbyBanner;

        // Live UI refs
        private TMP_Text _lobbyPlayerName;
        private TMP_Text _lobbyEloText;
        private TMP_Text _lobbyCoinsText;
        private TMP_Text _lobbyPlaySubText;
        private TMP_Text _lobbyStatusToast;
        private readonly Button[] _modeButtons = new Button[4];
        private readonly Image[] _modeButtonBgs = new Image[4];
        private readonly TMP_Text[] _modeButtonTexts = new TMP_Text[4];
        private readonly TMP_Text[] _chestSlotLabels = new TMP_Text[4];
        private readonly Button[] _chestSlotButtons = new Button[4];

        // VS / Room UI refs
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

        // Victory refs
        private TMP_Text _vicTitleText;
        private TMP_Text _vicSubtitleText;
        private TMP_Text _vicScoreText;
        private TMP_Text _vicEloText;
        private TMP_Text _vicCoinsText;
        private TMP_Text _vicQueenBadgeText;

        // Dynamic lists
        private Transform _sagaListRoot;
        private Transform _armoryGridRoot;
        private Transform _leaguesListRoot;
        private TMP_Text _sagaStarsHeader;
        private TMP_Text _armoryCoinsHeader;

        // Runtime match state
        private CarromMode _selectedMode = CarromMode.ClassicQueen;
        private int _selectedPlayerCount = 2;
        private bool _isOnlineMatch = false;
        private string _activeRoomCode = "";
        private int _localSeat = 0;
        private CarromMatchState _matchState;
        private float _turnClockSec = 25f;
        private bool _doubleCoinsClaimed = false;
        private int _lastMatchCoinsWon = 0;
        private int _lastMatchEloDelta = 0;
        private bool _lastMatchQueenCovered = false;

        private void Start()
        {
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

            // Silent zero-login-wall guest authentication on boot
            AuthenticateSilently();
        }

        private void Update()
        {
            if (_playScreen != null && _playScreen.activeSelf && _matchState != null && !_matchState.IsFinished && !_boardView.IsAnimating)
            {
                _turnClockSec -= Time.deltaTime;
                if (_turnClockSec < 0f) _turnClockSec = 0f;
                if (_hudClockText != null)
                {
                    int sec = Mathf.CeilToInt(_turnClockSec);
                    _hudClockText.text = $"00:{sec:00}";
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
                    ShowLobbyToast("ONLINE READY · EQUAL PHYSICS");
                },
                err =>
                {
                    ShowLobbyToast("OFFLINE STUDIO MODE · TRICK-SHOT SAGA READY");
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
                ShowLobbyToast("RECONNECTING STUDIO SERVER...");
            };
        }

        private void HandleWsMessage(string type, string rawJson)
        {
            if (type == "ROOM_CREATED")
            {
                var dto = JsonUtility.FromJson<WsRoomCreatedDto>(rawJson);
                _activeRoomCode = dto.roomCode;
                _vsRoomCodeText.text = dto.roomCode;
                _vsStatusText.text = $"SHARE CODE {dto.roomCode} · WAITING FOR RIVAL";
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
                string p2 = "Rival";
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
                // Because C# and TS are 100% bit-exact deterministic, replaying the server-authorized ShotCommand
                // produces the exact same trajectory, pockets, Queen/Cover transition, and FNV-1a stateHash!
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
                _vsHeaderText.text = $"{modeWire.Replace("_", " ").ToUpperInvariant()} · {(_selectedPlayerCount == 4 ? "2v2 TEAMS" : "1v1 DUEL")}";
                _vsRoomCodeText.text = "MATCHMAKING";
                _vsPlayer1Text.text = $"{_save.displayName} ({_save.eloRating} ELO)";
                _vsPlayer2Text.text = "SEARCHING SKILL-MATCHED RIVAL...";
                _vsStatusText.text = "5s INSTANT FALLBACK ACTIVE · EQUAL STRIKERS";
                ShowScreen("vs");
                _ws.SendJson($"{{\"type\":\"JOIN_QUEUE\",\"mode\":\"{modeWire}\",\"playerCount\":{_selectedPlayerCount},\"allowBotFallback\":true}}");
            }
            else
            {
                // Seamless offline local AI match so Play button NEVER dead-ends
                _isOnlineMatch = false;
                _matchState = CarromEngine.CreateStandardMatch(_selectedMode, _selectedPlayerCount);
                _localSeat = 0;
                StartGameplayView(_save.displayName, "Meera_Dojo (AI)");
            }
        }

        private void OpenPrivateRoomModal()
        {
            _sound?.PlayTap();
            _vsHeaderText.text = "PRIVATE CROSS-PLAY ROOM";
            _vsPlayer1Text.text = $"{_save.displayName} (HOST)";
            _vsPlayer2Text.text = "ENTER FRIEND CODE OR CREATE ROOM";
            _vsRoomCodeText.text = string.IsNullOrEmpty(_activeRoomCode) ? "CAR-XXXX" : _activeRoomCode;
            _vsStatusText.text = "WEBGL · ANDROID · IOS CROSS-PLAY";
            ShowScreen("vs");
        }

        private void CreatePrivateRoomAction()
        {
            _sound?.PlayTap();
            if (_ws == null || !_ws.IsConnected)
            {
                _vsStatusText.text = "CONNECTING TO SERVER... TRY AGAIN IN 1S";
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
                _vsStatusText.text = "ENTER VALID CODE (E.G. CAR-7K9P)";
                return;
            }
            if (_ws == null || !_ws.IsConnected)
            {
                _vsStatusText.text = "OFFLINE — CANNOT JOIN REMOTE ROOM";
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
            StartGameplayView(_save.displayName, $"PAR {def.ParShots} · LV {def.Id}");
        }

        private void StartGameplayView(string p1Name, string p2Name)
        {
            ShowScreen("play"); // Hides Lobby Banner & Tab Bar completely -> ZERO BANNER ADS!
            _hudP1Name.text = p1Name;
            _hudP2Name.text = p2Name;
            _turnClockSec = 25f;
            if (_baselineSlider != null) _baselineSlider.SetValueWithoutNotify(0f);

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

            // Local deterministic execution (Offline Trick-Shot Saga or Offline AI Match)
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

            // Offline AI bot takes its turn smoothly after 0.6s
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
            _hudTurnLabel.text = myTurn ? "YOUR TURN" : $"SEAT {_matchState.ActiveSeat + 1} TURN";

            _hudQueenPillText.text = _matchState.QueenState switch
            {
                QueenState.OnBoard => "QUEEN ON BOARD · COVER +3",
                QueenState.PendingCoverTeam0 => "COVER QUEEN NOW (TEAM 1)!",
                QueenState.PendingCoverTeam1 => "COVER QUEEN NOW (TEAM 2)!",
                QueenState.CoveredTeam0 => "QUEEN COVERED BY TEAM 1 (+3)",
                QueenState.CoveredTeam1 => "QUEEN COVERED BY TEAM 2 (+3)",
                _ => _matchState.Mode == CarromMode.TrickShot ? $"TRICK-SHOT LV {_matchState.TrickShotId} · PAR {_matchState.TrickParShots}" : "DISC POOL · FIRST TO CLEAR 9"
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

            _vicTitleText.text = won ? "VICTORY" : "MATCH COMPLETE";
            _vicSubtitleText.text = _matchState != null && _matchState.Mode == CarromMode.TrickShot
                ? $"TRICK-SHOT LEVEL {_matchState.TrickShotId} · {_matchState.TrickStarsEarned} STARS EARNED"
                : $"{_selectedMode.ToString().ToUpperInvariant()} · {(_matchState?.ShotCount ?? 0)} STROKES";
            _vicScoreText.text = $"{score0}  —  {score1}";
            _vicEloText.text = eloDelta >= 0 ? $"+{eloDelta}" : eloDelta.ToString();
            _vicCoinsText.text = $"+{coinsWon}";
            _vicQueenBadgeText.text = _lastMatchQueenCovered ? "QUEEN COVERED BONUS (+3 PTS)" : "CLEAN FINISH · EQUAL PHYSICS";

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
            _sagaScreen.SetActive(id == "saga");
            _armoryScreen.SetActive(id == "armory");
            _leaguesScreen.SetActive(id == "leagues");

            bool showTabBar = id == "lobby" || id == "saga" || id == "armory" || id == "leagues";
            _tabBar.SetActive(showTabBar);

            // HARD POLICY GATE: Adaptive banner strictly hidden during active gameplay, VS, and Victory!
            bool showLobbyBanner = id == "lobby" || id == "armory" || id == "leagues";
            _lobbyBanner.SetActive(showLobbyBanner);

            if (id == "saga") RebuildSagaList();
            if (id == "armory") RebuildArmoryGrid();
            if (id == "leagues") RefreshLeaguesList();
        }

        private void RefreshAllHudLabels()
        {
            if (_lobbyPlayerName != null) _lobbyPlayerName.text = _save.displayName;
            if (_lobbyEloText != null) _lobbyEloText.text = $"LV {_save.playerLevel} · {_save.eloRating:N0} ELO · STREAK {_save.winStreak}";
            if (_lobbyCoinsText != null) _lobbyCoinsText.text = _save.coins.ToString("N0");
            if (_armoryCoinsHeader != null) _armoryCoinsHeader.text = _save.coins.ToString("N0");
            if (_sagaStarsHeader != null) _sagaStarsHeader.text = $"{CarromSaveStore.GetTotalSagaStars(_save)} / 60 STARS";

            string modeLabel = _selectedMode == CarromMode.DiscPool ? "DISC POOL"
                : _selectedMode == CarromMode.Freestyle ? "FREESTYLE 120"
                : _selectedPlayerCount == 4 ? "2v2 TEAM CLASSIC" : "CLASSIC QUEEN";
            if (_lobbyPlaySubText != null)
            {
                _lobbyPlaySubText.text = $"{modeLabel} · EQUAL STRIKERS · WIN 250";
            }

            // Refresh 4-slot Win Chest Dock
            for (int slot = 0; slot < 4; slot++)
            {
                CarromChestSave chest = null;
                for (int i = 0; i < _save.winChests.Count; i++)
                {
                    if (_save.winChests[i].slotIndex == slot) { chest = _save.winChests[i]; break; }
                }
                if (_chestSlotLabels[slot] != null)
                {
                    _chestSlotLabels[slot].text = chest != null
                        ? $"{chest.rarity.ToUpperInvariant()}\nTAP OPEN"
                        : "EMPTY\nSLOT";
                }
                if (_chestSlotButtons[slot] != null)
                {
                    int capturedSlot = slot;
                    _chestSlotButtons[slot].onClick.RemoveAllListeners();
                    if (chest != null)
                    {
                        string capturedId = chest.id;
                        _chestSlotButtons[slot].onClick.AddListener(() => ClaimChestAction(capturedId, capturedSlot));
                    }
                }
            }
        }

        private void ClaimChestAction(string chestId, int slotIndex)
        {
            _sound?.PlayChestSparkle();
            if (_aws != null && _aws.IsOnlineAuthenticated)
            {
                _aws.ClaimChest(chestId, true, res =>
                {
                    ApplyServerPlayerDto(res.player);
                    ShowLobbyToast($"CHEST OPENED: +{res.coinsAwarded} COINS, +{res.xpAwarded} XP");
                }, err =>
                {
                    ShowLobbyToast("CHEST CLAIMED LOCALLY (+120 COINS)");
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
                ShowLobbyToast("WELCOME CHEST OPENED (+120 COINS)");
            }
        }

        private void ShowLobbyToast(string msg)
        {
            if (_lobbyStatusToast != null) _lobbyStatusToast.text = msg;
        }

        // ==================== UI BUILDER (APPLE ARCADE TACTILE STUDIO) ====================

        private void BuildAllScreens()
        {
            // Background Canvas fill
            var bgImg = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            bgImg.color = ColCanvas;

            _lobbyScreen = CreateScreenRoot("01_Home_Lobby_Hub");
            _vsScreen = CreateScreenRoot("02_Matchmaking_VS_Clash");
            _playScreen = CreateScreenRoot("03_Live_Carrom_Board_HUD");
            _victoryScreen = CreateScreenRoot("04_Victory_Podium_Rematch");
            _sagaScreen = CreateScreenRoot("05_Trick_Shot_Saga_Map");
            _armoryScreen = CreateScreenRoot("06_Armory_Strikers_Boards");
            _leaguesScreen = CreateScreenRoot("07_Global_Leagues");

            BuildLobbyScreen();
            BuildVsScreen();
            BuildGameplayScreen();
            BuildVictoryScreen();
            BuildSagaScreen();
            BuildArmoryScreen();
            BuildLeaguesScreen();
            BuildLobbyBannerAndTabBar();
        }

        private void BuildLobbyScreen()
        {
            var root = _lobbyScreen.transform;

            // Strictly 2 Header Clusters (Left: Profile/ELO; Right: Coins + Mute/Settings)
            var header = CreateRect("Header", root, new Vector2(0f, 0.90f), new Vector2(1f, 0.975f), new Vector2(40f, 0f), new Vector2(-40f, 0f));

            var leftCluster = CreateCard("ProfileCluster", header, new Vector2(0f, 0.08f), new Vector2(0.62f, 0.92f), ColSurface);
            _lobbyPlayerName = CreateText("PlayerName", leftCluster.transform, _save.displayName, _fontDisplay, 34, ColInk, TextAlignmentOptions.Left, new Vector2(0.06f, 0.48f), new Vector2(0.95f, 0.92f));
            _lobbyEloText = CreateText("PlayerElo", leftCluster.transform, "LV 1 · 1,200 ELO", _fontMono, 22, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.06f, 0.08f), new Vector2(0.95f, 0.46f));

            var coinCard = CreateCard("CoinPill", header, new Vector2(0.65f, 0.14f), new Vector2(0.87f, 0.86f), ColSurface);
            _lobbyCoinsText = CreateText("CoinsVal", coinCard.transform, "500", _fontMono, 28, ColInk, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            CreateTactileButton("MuteBtn", header, "SFX", "", new Vector2(0.89f, 0.14f), new Vector2(1f, 0.86f), ColSurface, ColInk, 22, () =>
            {
                _save.soundMuted = !_save.soundMuted;
                _sound?.SetMuted(_save.soundMuted);
                CarromSaveStore.Save(_save);
                ShowLobbyToast(_save.soundMuted ? "AUDIO MUTED" : "AUDIO ON");
            });

            // Hero Showcase Card
            var hero = CreateCard("HeroCard", root, new Vector2(0.04f, 0.46f), new Vector2(0.96f, 0.885f), ColSurface);
            CreateText("Kicker", hero.transform, "ARENA 1 · MAPLE PAVILION", _fontBody, 22, ColCobalt, TextAlignmentOptions.Left, new Vector2(0.05f, 0.88f), new Vector2(0.70f, 0.96f));
            CreateText("BrandTitle", hero.transform, "CARROM CLASH", _fontDisplay, 50, ColInk, TextAlignmentOptions.Left, new Vector2(0.05f, 0.77f), new Vector2(0.95f, 0.88f));

            // Mini Board Preview Panel
            var tray = CreateCard("MiniBoardTray", hero.transform, new Vector2(0.05f, 0.40f), new Vector2(0.95f, 0.75f), ColTray);
            var miniWalnut = CreateCard("MiniWalnut", tray.transform, new Vector2(0.32f, 0.08f), new Vector2(0.68f, 0.92f), new Color(0.23f, 0.14f, 0.10f, 1f));
            var miniMaple = CreateCard("MiniMaple", miniWalnut.transform, new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), new Color(0.95f, 0.85f, 0.68f, 1f));
            CreateCircle("MiniQueen", miniMaple.transform, new Vector2(0.43f, 0.43f), new Vector2(0.57f, 0.57f), ColCrimson);
            CreateCircle("MiniStriker", miniMaple.transform, new Vector2(0.42f, 0.14f), new Vector2(0.58f, 0.30f), ColCobalt);

            // 4-Mode Segmented Control
            var seg = CreateCard("ModeSegmented", hero.transform, new Vector2(0.05f, 0.27f), new Vector2(0.95f, 0.375f), ColTray);
            string[] modeNames = { "Disc Pool", "Classic", "Freestyle", "2v2 Team" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var btn = CreateTactileButton($"Mode_{i}", seg.transform, modeNames[i], "",
                    new Vector2(0.015f + i * 0.244f, 0.10f), new Vector2(0.252f + i * 0.244f, 0.90f),
                    i == 1 ? ColSurface : Color.clear, ColInk, 22, () => SelectMode(idx));
                _modeButtons[i] = btn;
                _modeButtonBgs[i] = btn.GetComponent<Image>();
                _modeButtonTexts[i] = btn.GetComponentInChildren<TMP_Text>();
            }

            // Primary Royal Cobalt 3D CTA
            var playBtn = CreateTactileButton("PlayOnlineBtn", hero.transform, "PLAY ONLINE 1v1", "CLASSIC QUEEN · EQUAL STRIKERS · WIN 250",
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.24f), ColCobalt, Color.white, 38, StartOnlineQueue);
            var playTexts = playBtn.GetComponentsInChildren<TMP_Text>();
            if (playTexts.Length > 1) _lobbyPlaySubText = playTexts[1];

            // Secondary Row: Private CAR-XXXX Room + Trick-Shot Saga
            CreateTactileButton("PrivateRoomCard", root, "PRIVATE ROOM", "CAR-XXXX · 1v1 & 2v2",
                new Vector2(0.04f, 0.34f), new Vector2(0.485f, 0.445f), ColSurface, ColInk, 28, OpenPrivateRoomModal);
            CreateTactileButton("TrickShotCard", root, "TRICK-SHOT SAGA", "20 OFFLINE PUZZLES",
                new Vector2(0.515f, 0.34f), new Vector2(0.96f, 0.445f), ColSurface, ColInk, 28, () => { _sound?.PlayTap(); ShowScreen("saga"); });

            // 4-Slot Win Chest Dock
            CreateText("ChestKicker", root, "WIN CHEST DOCK", _fontBody, 22, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.05f, 0.302f), new Vector2(0.6f, 0.332f));
            for (int slot = 0; slot < 4; slot++)
            {
                float x0 = 0.04f + slot * 0.235f;
                var b = CreateTactileButton($"ChestSlot_{slot}", root, "EMPTY\nSLOT", "",
                    new Vector2(x0, 0.195f), new Vector2(x0 + 0.215f, 0.298f), ColSurface, ColInk, 20, null);
                _chestSlotButtons[slot] = b;
                _chestSlotLabels[slot] = b.GetComponentInChildren<TMP_Text>();
            }

            _lobbyStatusToast = CreateText("LobbyToast", root, "STUDIO READY · 100% COSMETIC ARMORY", _fontMono, 20, ColEmerald, TextAlignmentOptions.Center, new Vector2(0.05f, 0.158f), new Vector2(0.95f, 0.188f));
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
                if (_modeButtonBgs[i] != null) _modeButtonBgs[i].color = i == idx ? ColSurface : Color.clear;
            }
            RefreshAllHudLabels();
        }

        private void BuildVsScreen()
        {
            var root = _vsScreen.transform;
            CreateTactileButton("VsBackBtn", root, "BACK", "", new Vector2(0.04f, 0.90f), new Vector2(0.24f, 0.955f), ColSurface, ColInk, 24, () =>
            {
                _sound?.PlayTap();
                _ws?.SendJson("{\"type\":\"LEAVE_QUEUE\"}");
                ShowScreen("lobby");
            });

            _vsHeaderText = CreateText("VsHeader", root, "CLASSIC QUEEN · 1v1 DUEL", _fontDisplay, 38, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.87f));

            var p1Card = CreateCard("P1Card", root, new Vector2(0.06f, 0.65f), new Vector2(0.94f, 0.77f), ColSurface);
            _vsPlayer1Text = CreateText("P1Label", p1Card.transform, _save.displayName, _fontDisplay, 34, ColCobalt, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            var vsBadge = CreateCard("VsCrest", root, new Vector2(0.41f, 0.56f), new Vector2(0.59f, 0.64f), ColInk);
            CreateText("VsTxt", vsBadge.transform, "VS", _fontDisplay, 42, ColGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            var p2Card = CreateCard("P2Card", root, new Vector2(0.06f, 0.43f), new Vector2(0.94f, 0.55f), ColSurface);
            _vsPlayer2Text = CreateText("P2Label", p2Card.transform, "WAITING FOR RIVAL", _fontDisplay, 34, ColCoral, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            var roomCard = CreateCard("RoomCodeCard", root, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.40f), ColSurface);
            CreateText("CodeKicker", roomCard.transform, "PRIVATE CROSS-PLAY CODE", _fontBody, 22, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.92f));
            _vsRoomCodeText = CreateText("CodeValue", roomCard.transform, "CAR-XXXX", _fontMono, 46, ColInk, TextAlignmentOptions.Center, new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.72f));

            CreateTactileButton("CreateRoomBtn", roomCard.transform, "CREATE ROOM", "", new Vector2(0.04f, 0.06f), new Vector2(0.48f, 0.34f), ColCobalt, Color.white, 24, CreatePrivateRoomAction);
            CreateTactileButton("CopyCodeBtn", roomCard.transform, "COPY CODE", "", new Vector2(0.52f, 0.06f), new Vector2(0.96f, 0.34f), ColEmerald, Color.white, 24, () =>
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

            // Join by friend code input row
            var joinCard = CreateCard("JoinInputCard", root, new Vector2(0.06f, 0.13f), new Vector2(0.62f, 0.21f), ColSurface);
            _joinCodeInput = CreateInputField("JoinCodeInput", joinCard.transform, "CAR-XXXX");
            CreateTactileButton("JoinCodeBtn", root, "JOIN ROOM", "", new Vector2(0.65f, 0.13f), new Vector2(0.94f, 0.21f), ColCobalt, Color.white, 24, JoinPrivateRoomAction);

            _vsStatusText = CreateText("VsStatus", root, "EQUAL STRIKERS · AUTHORITATIVE 120HZ PHYSICS", _fontMono, 21, ColEmerald, TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.11f));
        }

        private void BuildGameplayScreen()
        {
            var root = _playScreen.transform;

            // Compact Top Match HUD (ZERO BANNER ADS!)
            var p1Card = CreateCard("HudP1", root, new Vector2(0.04f, 0.89f), new Vector2(0.36f, 0.96f), ColSurface);
            _hudP1Name = CreateText("P1Name", p1Card.transform, "You", _fontBody, 24, ColCobalt, TextAlignmentOptions.Center, new Vector2(0f, 0.50f), new Vector2(1f, 0.95f));
            _hudP1Score = CreateText("P1Score", p1Card.transform, "0", _fontMono, 32, ColInk, TextAlignmentOptions.Center, new Vector2(0f, 0.05f), new Vector2(1f, 0.50f));

            var clockCard = CreateCard("HudClock", root, new Vector2(0.38f, 0.89f), new Vector2(0.62f, 0.96f), ColInk);
            _hudTurnLabel = CreateText("TurnLbl", clockCard.transform, "YOUR TURN", _fontBody, 18, new Color(0.58f, 0.77f, 0.99f, 1f), TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.95f));
            _hudClockText = CreateText("ClockTxt", clockCard.transform, "00:25", _fontMono, 32, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 0.05f), new Vector2(1f, 0.56f));

            var p2Card = CreateCard("HudP2", root, new Vector2(0.64f, 0.89f), new Vector2(0.96f, 0.96f), ColSurface);
            _hudP2Name = CreateText("P2Name", p2Card.transform, "Rival", _fontBody, 24, ColCoral, TextAlignmentOptions.Center, new Vector2(0f, 0.50f), new Vector2(1f, 0.95f));
            _hudP2Score = CreateText("P2Score", p2Card.transform, "0", _fontMono, 32, ColInk, TextAlignmentOptions.Center, new Vector2(0f, 0.05f), new Vector2(1f, 0.50f));

            // Queen / Mode Status Pill + Exit Button
            var queenPill = CreateCard("QueenPill", root, new Vector2(0.18f, 0.835f), new Vector2(0.82f, 0.878f), new Color(1f, 0.945f, 0.949f, 1f));
            _hudQueenPillText = CreateText("QueenTxt", queenPill.transform, "QUEEN ON BOARD · COVER +3", _fontBody, 21, ColCrimson, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            CreateTactileButton("ExitMatchBtn", root, "EXIT", "", new Vector2(0.04f, 0.835f), new Vector2(0.16f, 0.878f), ColSurface, ColInk, 20, () =>
            {
                _sound?.PlayTap();
                if (_isOnlineMatch && _ws != null && _ws.IsConnected) _ws.SendJson("{\"type\":\"FORFEIT\"}");
                ShowScreen("lobby");
            });

            // Hero Square Carrom Board (92% width, centered)
            var boardGo = new GameObject("CarromBoardStage", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            boardGo.transform.SetParent(root, false);
            var brt = boardGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.04f, 0.29f);
            brt.anchorMax = new Vector2(0.96f, 0.81f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            var arf = boardGo.GetComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1f;

            _boardView = boardGo.AddComponent<CarromBoardView>();
            _boardView.Initialize(brt, _roundedSprite, _circleSprite, _sound);
            _boardView.OnLocalShotCommitted += HandleLocalShotCommitted;
            _boardView.OnShotAnimationCompleted += HandleShotAnimationCompleted;

            // Tactile Baseline Slide Rail Card
            var railCard = CreateCard("BaselineRailCard", root, new Vector2(0.04f, 0.165f), new Vector2(0.96f, 0.265f), ColSurface);
            CreateText("RailHint", railCard.transform, "SLIDE STRIKER BASELINE · PULL BACK ON BOARD TO STRIKE", _fontBody, 20, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.92f));
            _baselineSlider = CreateBaselineSlider(railCard.transform);
            _baselineSlider.onValueChanged.AddListener(v => _boardView.SetStrikerSlideNormalized(v));

            _hudToastText = CreateText("HudToast", root, "", _fontMono, 20, ColCobalt, TextAlignmentOptions.Center, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.155f));

            // 4 Quick Tactical Emotes (ZERO BANNER ADS!)
            string[] emotes = { "Clean", "Clutch", "Whoa", "GG" };
            for (int i = 0; i < 4; i++)
            {
                string em = emotes[i].ToLowerInvariant();
                float x0 = 0.04f + i * 0.235f;
                CreateTactileButton($"Emote_{i}", root, emotes[i], "", new Vector2(x0, 0.045f), new Vector2(x0 + 0.215f, 0.108f), ColSurface, ColInk, 22, () =>
                {
                    _sound?.PlayTap();
                    _hudToastText.text = $"YOU: {em.ToUpperInvariant()}";
                    if (_isOnlineMatch && _ws != null && _ws.IsConnected) _ws.SendJson($"{{\"type\":\"EMOTE\",\"emote\":\"{em}\"}}");
                });
            }
        }

        private void BuildVictoryScreen()
        {
            var root = _victoryScreen.transform;

            var trophyBadge = CreateCard("TrophyBadge", root, new Vector2(0.39f, 0.80f), new Vector2(0.61f, 0.91f), ColGold);
            CreateText("TrophyGlyph", trophyBadge.transform, "WIN", _fontDisplay, 40, ColInk, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            _vicTitleText = CreateText("VicTitle", root, "VICTORY", _fontDisplay, 64, ColInk, TextAlignmentOptions.Center, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.79f));
            _vicSubtitleText = CreateText("VicSub", root, "CLASSIC QUEEN · BOARD CLEARED", _fontBody, 24, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.06f, 0.675f), new Vector2(0.94f, 0.715f));

            var statsCard = CreateCard("VicStatsCard", root, new Vector2(0.05f, 0.44f), new Vector2(0.95f, 0.655f), ColSurface);
            _vicScoreText = CreateText("VicScore", statsCard.transform, "24  —  11", _fontMono, 54, ColInk, TextAlignmentOptions.Center, new Vector2(0.05f, 0.64f), new Vector2(0.95f, 0.92f));
            _vicQueenBadgeText = CreateText("VicQueen", statsCard.transform, "QUEEN COVERED BONUS (+3 PTS)", _fontBody, 22, ColCrimson, TextAlignmentOptions.Center, new Vector2(0.08f, 0.46f), new Vector2(0.92f, 0.60f));

            var eloTile = CreateCard("EloTile", statsCard.transform, new Vector2(0.05f, 0.08f), new Vector2(0.47f, 0.42f), ColTray);
            CreateText("EloK", eloTile.transform, "ELO DELTA", _fontBody, 20, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.92f));
            _vicEloText = CreateText("EloV", eloTile.transform, "+24", _fontMono, 36, ColEmerald, TextAlignmentOptions.Center, new Vector2(0f, 0.08f), new Vector2(1f, 0.56f));

            var coinTile = CreateCard("CoinTile", statsCard.transform, new Vector2(0.53f, 0.08f), new Vector2(0.95f, 0.42f), ColTray);
            CreateText("CoinK", coinTile.transform, "COINS WON", _fontBody, 20, ColInkMuted, TextAlignmentOptions.Center, new Vector2(0f, 0.56f), new Vector2(1f, 0.92f));
            _vicCoinsText = CreateText("CoinV", coinTile.transform, "+250", _fontMono, 36, ColGold, TextAlignmentOptions.Center, new Vector2(0f, 0.08f), new Vector2(1f, 0.56f));

            CreateTactileButton("RematchBtn", root, "1-TAP REMATCH", "INSTANT FRESH RACK", new Vector2(0.05f, 0.29f), new Vector2(0.95f, 0.405f), ColCobalt, Color.white, 38, () =>
            {
                _sound?.PlayTap();
                if (_isOnlineMatch && _ws != null && _ws.IsConnected)
                {
                    _ws.SendJson("{\"type\":\"REMATCH\"}");
                    _vicSubtitleText.text = "REMATCH SENT · WAITING FOR RIVAL...";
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

            CreateTactileButton("DoubleCoinsBtn", root, "2X COINS BONUS", "OPT-IN REWARD VIDEO · NO INTERSTITIAL", new Vector2(0.05f, 0.165f), new Vector2(0.95f, 0.268f), ColEmerald, Color.white, 32, () =>
            {
                if (_doubleCoinsClaimed || _lastMatchCoinsWon <= 0) return;
                _doubleCoinsClaimed = true;
                _sound?.PlayChestSparkle();
                _save.coins += _lastMatchCoinsWon;
                CarromSaveStore.Save(_save);
                _vicCoinsText.text = $"+{_lastMatchCoinsWon * 2} (2X)";
                RefreshAllHudLabels();
            });

            CreateTactileButton("ShareCardBtn", root, "SHARE CARD", "", new Vector2(0.05f, 0.06f), new Vector2(0.48f, 0.145f), ColSurface, ColInk, 26, () =>
            {
                _sound?.PlayTap();
                _share?.ExportAndShare(_save.displayName, _selectedMode.ToString(), _matchState?.Team0Score ?? 0, _matchState?.Team1Score ?? 0, _lastMatchEloDelta, _lastMatchQueenCovered);
                _vicSubtitleText.text = "PNG VICTORY STORY CARD EXPORTED!";
            });

            CreateTactileButton("VicHomeBtn", root, "HOME LOBBY", "", new Vector2(0.52f, 0.06f), new Vector2(0.95f, 0.145f), ColSurface, ColInk, 26, () =>
            {
                _sound?.PlayTap();
                ShowScreen("lobby");
            });
        }

        private void BuildSagaScreen()
        {
            var root = _sagaScreen.transform;
            CreateText("SagaTitle", root, "TRICK-SHOT SAGA", _fontDisplay, 46, ColInk, TextAlignmentOptions.Left, new Vector2(0.05f, 0.90f), new Vector2(0.66f, 0.96f));
            _sagaStarsHeader = CreateText("SagaStars", root, "0 / 60 STARS", _fontMono, 24, ColGold, TextAlignmentOptions.Right, new Vector2(0.64f, 0.905f), new Vector2(0.95f, 0.955f));
            CreateText("SagaSub", root, "100% OFFLINE PLAYABLE · ZERO ENERGY WALLS", _fontBody, 21, ColEmerald, TextAlignmentOptions.Left, new Vector2(0.05f, 0.865f), new Vector2(0.95f, 0.898f));

            var scroll = CreateVerticalScroll("SagaScroll", root, new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.85f));
            _sagaListRoot = scroll;
        }

        private void RebuildSagaList()
        {
            if (_sagaListRoot == null) return;
            for (int i = _sagaListRoot.childCount - 1; i >= 0; i--) Destroy(_sagaListRoot.GetChild(i).gameObject);

            for (int i = 0; i < CarromTrickShotCatalog.All.Length; i++)
            {
                TrickShotDefinition def = CarromTrickShotCatalog.All[i];
                int earnedStars = 0;
                for (int s = 0; s < _save.sagaProgress.Count; s++)
                {
                    if (_save.sagaProgress[s].levelId == def.Id) { earnedStars = _save.sagaProgress[s].stars; break; }
                }

                var row = new GameObject($"SagaRow_{def.Id}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                row.transform.SetParent(_sagaListRoot, false);
                var img = row.GetComponent<Image>();
                img.sprite = _roundedSprite;
                img.type = Image.Type.Sliced;
                img.color = ColSurface;
                row.GetComponent<LayoutElement>().preferredHeight = 128f;

                CreateText("LvNum", row.transform, $"LV {def.Id:00}", _fontMono, 28, earnedStars > 0 ? ColEmerald : ColCobalt, TextAlignmentOptions.Center, new Vector2(0.02f, 0.15f), new Vector2(0.18f, 0.85f));
                CreateText("LvTitle", row.transform, def.Title, _fontDisplay, 30, ColInk, TextAlignmentOptions.Left, new Vector2(0.20f, 0.48f), new Vector2(0.72f, 0.90f));
                CreateText("LvMeta", row.transform, $"CH {def.Chapter} · PAR {def.ParShots} · {earnedStars}/3 STARS · +{def.CoinReward}", _fontMono, 20, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.20f, 0.10f), new Vector2(0.72f, 0.46f));

                int capturedId = def.Id;
                CreateTactileButton($"PlayLv_{def.Id}", row.transform, "PLAY", "", new Vector2(0.74f, 0.18f), new Vector2(0.96f, 0.82f), ColCobalt, Color.white, 24, () => StartTrickShotLevel(capturedId));
            }
        }

        private void BuildArmoryScreen()
        {
            var root = _armoryScreen.transform;
            CreateText("ArmoryTitle", root, "ARMORY", _fontDisplay, 46, ColInk, TextAlignmentOptions.Left, new Vector2(0.05f, 0.90f), new Vector2(0.55f, 0.96f));
            _armoryCoinsHeader = CreateText("ArmoryCoins", root, "500", _fontMono, 28, ColInk, TextAlignmentOptions.Right, new Vector2(0.55f, 0.905f), new Vector2(0.95f, 0.955f));
            CreateText("ArmoryGuarantee", root, "100% COSMETIC ONLY · EQUAL PHYSICS GUARANTEED", _fontBody, 21, ColEmerald, TextAlignmentOptions.Left, new Vector2(0.05f, 0.865f), new Vector2(0.95f, 0.898f));

            _armoryGridRoot = CreateVerticalScroll("ArmoryScroll", root, new Vector2(0.04f, 0.175f), new Vector2(0.96f, 0.85f));
        }

        private void RebuildArmoryGrid()
        {
            if (_armoryGridRoot == null || _catalog == null || _catalog.items == null) return;
            for (int i = _armoryGridRoot.childCount - 1; i >= 0; i--) Destroy(_armoryGridRoot.GetChild(i).gameObject);

            for (int i = 0; i < _catalog.items.Length; i++)
            {
                CosmeticItemDto item = _catalog.items[i];
                bool owned = _save.ownedCosmetics.Contains(item.id);
                bool equipped = _save.equippedStrikerId == item.id || _save.equippedBoardId == item.id ||
                                _save.equippedPuckId == item.id || _save.equippedTrailId == item.id;

                var row = new GameObject($"Cosmetic_{item.id}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                row.transform.SetParent(_armoryGridRoot, false);
                var img = row.GetComponent<Image>();
                img.sprite = _roundedSprite;
                img.type = Image.Type.Sliced;
                img.color = ColSurface;
                row.GetComponent<LayoutElement>().preferredHeight = 136f;

                ColorUtility.TryParseHtmlString(item.primaryHex, out Color swatchCol);
                CreateCircle("Swatch", row.transform, new Vector2(0.04f, 0.22f), new Vector2(0.14f, 0.78f), swatchCol);
                CreateText("Name", row.transform, item.name, _fontDisplay, 28, ColInk, TextAlignmentOptions.Left, new Vector2(0.17f, 0.50f), new Vector2(0.68f, 0.90f));
                CreateText("Sub", row.transform, $"{item.category.ToUpperInvariant()} · LV {item.requiredLevel} · {item.coinCost} COINS", _fontMono, 19, ColInkMuted, TextAlignmentOptions.Left, new Vector2(0.17f, 0.12f), new Vector2(0.68f, 0.48f));

                string cid = item.id;
                string btnLbl = equipped ? "EQUIPPED" : owned ? "EQUIP" : "24H TRIAL";
                Color btnCol = equipped ? ColTray : owned ? ColCobalt : ColEmerald;
                Color txtCol = equipped ? ColInk : Color.white;
                CreateTactileButton($"Act_{cid}", row.transform, btnLbl, "", new Vector2(0.70f, 0.20f), new Vector2(0.96f, 0.80f), btnCol, txtCol, 22, () =>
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
                    RebuildArmoryGrid();
                });
            }
        }

        private void BuildLeaguesScreen()
        {
            var root = _leaguesScreen.transform;
            CreateText("LeagueTitle", root, "GLOBAL LEAGUES", _fontDisplay, 46, ColInk, TextAlignmentOptions.Left, new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.96f));
            CreateText("LeagueSub", root, "LIVE SERVER-VERIFIED ELO STANDINGS", _fontBody, 21, ColCobalt, TextAlignmentOptions.Left, new Vector2(0.05f, 0.865f), new Vector2(0.95f, 0.898f));
            _leaguesListRoot = CreateVerticalScroll("LeaguesScroll", root, new Vector2(0.04f, 0.175f), new Vector2(0.96f, 0.85f));
        }

        private void RefreshLeaguesList()
        {
            if (_leaguesListRoot == null) return;
            for (int i = _leaguesListRoot.childCount - 1; i >= 0; i--) Destroy(_leaguesListRoot.GetChild(i).gameObject);

            if (_aws != null)
            {
                _aws.FetchGlobalLeaderboard(25, res =>
                {
                    if (res?.entries == null) return;
                    for (int i = _leaguesListRoot.childCount - 1; i >= 0; i--) Destroy(_leaguesListRoot.GetChild(i).gameObject);
                    for (int i = 0; i < res.entries.Length; i++)
                    {
                        var r = res.entries[i];
                        AddLeagueRow(r.rank, r.displayName, r.countryCode, r.eloRating, r.playerLevel);
                    }
                }, _ =>
                {
                    AddLeagueRow(1, _save.displayName, _save.countryCode, _save.eloRating, _save.playerLevel);
                });
            }
        }

        private void AddLeagueRow(int rank, string name, string cc, int elo, int lv)
        {
            var row = new GameObject($"Lb_{rank}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(_leaguesListRoot, false);
            var img = row.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = ColSurface;
            row.GetComponent<LayoutElement>().preferredHeight = 104f;

            CreateText("Rk", row.transform, $"#{rank}", _fontMono, 28, rank <= 3 ? ColGold : ColInkMuted, TextAlignmentOptions.Center, new Vector2(0.02f, 0.1f), new Vector2(0.16f, 0.9f));
            CreateText("Nm", row.transform, $"{name} ({cc})", _fontDisplay, 28, ColInk, TextAlignmentOptions.Left, new Vector2(0.18f, 0.1f), new Vector2(0.68f, 0.9f));
            CreateText("El", row.transform, $"LV {lv} · {elo:N0}", _fontMono, 24, ColCobalt, TextAlignmentOptions.Right, new Vector2(0.68f, 0.1f), new Vector2(0.95f, 0.9f));
        }

        private void BuildLobbyBannerAndTabBar()
        {
            // Lobby/Armory/Leagues Adaptive Banner ONLY (strictly disabled on Gameplay screen)
            _lobbyBanner = CreateCard("LobbyAdaptiveBanner", transform, new Vector2(0.04f, 0.095f), new Vector2(0.96f, 0.150f), ColTray);
            CreateText("BannerTxt", _lobbyBanner.transform, "ADAPTIVE BANNER DOCK · HIDDEN IN ACTIVE GAMEPLAY", _fontMono, 18, ColInkMuted, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            // Native 4-Tab Bottom Bar
            _tabBar = CreateCard("BottomTabBar", transform, new Vector2(0f, 0f), new Vector2(1f, 0.088f), ColSurface);
            string[] tabs = { "Play", "Saga", "Leagues", "Armory" };
            string[] ids = { "lobby", "saga", "leagues", "armory" };
            for (int i = 0; i < 4; i++)
            {
                string target = ids[i];
                CreateTactileButton($"Tab_{tabs[i]}", _tabBar.transform, tabs[i].ToUpperInvariant(), "",
                    new Vector2(0.02f + i * 0.245f, 0.12f), new Vector2(0.255f + i * 0.245f, 0.88f),
                    ColSurface, ColInk, 24, () => { _sound?.PlayTap(); ShowScreen(target); });
            }
        }

        // ==================== COMPACT UI PRIMITIVES ====================

        private GameObject CreateScreenRoot(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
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

        private GameObject CreateCard(string name, Transform parent, Vector2 aMin, Vector2 aMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            return go;
        }

        private void CreateCircle(string name, Transform parent, Vector2 aMin, Vector2 aMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = _circleSprite;
            img.color = color;
            img.raycastTarget = false;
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

        private Button CreateTactileButton(string name, Transform parent, string title, string subtitle, Vector2 aMin, Vector2 aMax, Color bg, Color fg, float fontSize, Action onClick)
        {
            var go = CreateCard(name, parent, aMin, aMax, bg);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            if (string.IsNullOrEmpty(subtitle))
            {
                CreateText("Label", go.transform, title, _fontDisplay, fontSize, fg, TextAlignmentOptions.Center, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));
            }
            else
            {
                CreateText("Title", go.transform, title, _fontDisplay, fontSize, fg, TextAlignmentOptions.Center, new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.92f));
                CreateText("Sub", go.transform, subtitle, _fontMono, Mathf.Max(18f, fontSize * 0.54f), new Color(fg.r, fg.g, fg.b, 0.86f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.44f));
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
            rt.anchorMin = new Vector2(0.06f, 0.16f);
            rt.anchorMax = new Vector2(0.94f, 0.56f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bg = CreateCard("Track", go.transform, new Vector2(0f, 0.30f), new Vector2(1f, 0.70f), ColTray);
            bg.GetComponent<Image>().raycastTarget = false;

            var handleArea = CreateRect("HandleArea", go.transform, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f), Vector2.zero, Vector2.zero);
            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(handleArea, false);
            var hrt = handleGo.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(64f, 64f);
            var himg = handleGo.GetComponent<Image>();
            himg.sprite = _circleSprite;
            himg.color = ColCobalt;

            var slider = go.GetComponent<Slider>();
            slider.minValue = -1f;
            slider.maxValue = 1f;
            slider.value = 0f;
            slider.handleRect = hrt;
            slider.targetGraphic = himg;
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
