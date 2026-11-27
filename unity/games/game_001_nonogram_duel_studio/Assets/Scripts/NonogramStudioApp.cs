using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Emperor.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    [Serializable]
    internal class WsRoomCreatedDto
    {
        public string type;
        public string roomId;
        public string roomCode;
        public int boardSize;
        public string status;
    }

    [Serializable]
    internal class WsChatBroadcastDto
    {
        public string type;
        public AwsChatMessageDto message;
    }

    [Serializable]
    internal class WsPuzzleDto
    {
        public string puzzleId;
        public string title;
        public int size;
        public int totalInkCells;
        public int logicPasses;
        public int difficultyScore;
        public string difficultyTier;
        public string revealAccentHex;
        public string[] rowCluesSerialized;
        public string[] colCluesSerialized;
    }

    [Serializable]
    internal class WsRivalDto
    {
        public string userId;
        public string displayName;
        public int eloRating;
        public string charId;
    }

    [Serializable]
    internal class WsMatchFoundDto
    {
        public string type;
        public string roomId;
        public string roomCode;
        public string mode;
        public string opponentType;
        public string opponentLabel;
        public string startAtUtc;
        public WsPuzzleDto puzzle;
        public WsRivalDto rival;
    }

    [Serializable]
    internal class WsMoveAckDto
    {
        public string type;
        public string roomId;
        public int row;
        public int col;
        public bool accepted;
        public bool boardChanged;
        public bool isMistake;
        public int appliedMark;
        public int newlyClearedRows;
        public int newlyClearedCols;
        public int[] clearedRowIndices;
        public int[] clearedColIndices;
        public bool triggeredCrossClearInkSplash;
        public int pointsEarned;
        public int progressPct;
        public bool completedBoard;
        public int totalScore;
        public string boardSnapshot;
    }

    [Serializable]
    internal class WsRivalUpdateDto
    {
        public string type;
        public string roomId;
        public string rivalUserId;
        public int progressPct;
        public int score;
        public string miniGridBitmask;
        public bool inkSplashAttack;
    }

    [Serializable]
    internal class WsRivalEmoteDto
    {
        public string type;
        public string roomId;
        public string fromUserId;
        public string emoteId;
    }

    [Serializable]
    internal class WsBsiDto
    {
        public int bsiScore;
        public float globalTopPercent;
        public int estimatedGlobalRank;
        public string speedBadge;
    }

    [Serializable]
    internal class WsMatchResultDto
    {
        public string type;
        public string roomId;
        public string roomCode;
        public string winnerUserId;
        public bool won;
        public float solveTimeSec;
        public int finalScore;
        public int progressPct;
        public int eloDelta;
        public int newElo;
        public int newPlayerLevel;
        public WsBsiDto bsi;
        public int coinsAwarded;
        public int xpAwarded;
    }

    [Serializable]
    internal class WsErrorDto
    {
        public string type;
        public string code;
        public string message;
    }

    [Serializable]
    internal class WsJoinQueueCmd
    {
        public string type = "JOIN_QUEUE";
        public int boardSize;
    }

    [Serializable]
    internal class WsGhostFallbackCmd
    {
        public string type = "REQUEST_GHOST_FALLBACK";
        public int boardSize;
    }

    [Serializable]
    internal class WsCreateRoomCmd
    {
        public string type = "CREATE_ROOM";
        public int boardSize;
    }

    [Serializable]
    internal class WsJoinRoomCmd
    {
        public string type = "JOIN_ROOM";
        public string code;
    }

    [Serializable]
    internal class WsCellMoveCmd
    {
        public string type = "CELL_MOVE";
        public string roomId;
        public int row;
        public int col;
        public bool isFill;
    }

    [Serializable]
    internal class WsEmoteCmd
    {
        public string type = "EMOTE";
        public string roomId;
        public string emoteId;
    }

    [Serializable]
    internal class WsForfeitCmd
    {
        public string type = "FORFEIT";
        public string roomId;
    }

    [Serializable]
    internal class WsUpdateRoomBoardCmd
    {
        public string type = "UPDATE_ROOM_BOARD";
        public string roomId;
        public int boardSize;
    }

    [Serializable]
    internal class WsCancelRoomCmd
    {
        public string type = "CANCEL_ROOM";
        public string roomId;
    }

    /// <summary>
    /// Flagship 10-Screen Runtime Orchestrator for InkClash: Live Logic Duel (Unity 6.3 LTS).
    /// Powers real-time Authoritative AWS WebSocket PvP + `INK-XXXX` Friend Room Races,
    /// transparent Verified Speed Ghost fallback, durable local `.essbackup` v2 persistence,
    /// live AWS REST sync (Auth, Daily Rewards, Merit Character Unlocks, Saga Sync, Leaderboards),
    /// living animated Ink Master companions, and genuine PNG Viral Share Cards.
    /// </summary>
    public class NonogramStudioApp : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void InkClashCopyText(string text);
#endif

        [Header("11 Screen Roots")]
        public GameObject lobbyScreen;
        public GameObject duelClashOverlay;
        public GameObject gameplayScreen;
        public GameObject victoryOverlay;
        public GameObject sagaMapScreen;
        public GameObject dailyModalOverlay;
        public GameObject rosterScreen;
        public GameObject leaderboardScreen;
        public GameObject friendRoomScreen;
        public GameObject profileAuthOverlay;
        public GameObject chatLoungeScreen;

        [Header("01 Lobby HUD & Living Hero Stage")]
        public CharacterStageActor lobbyHeroActor;
        public Button lobbyHeroTapButton;
        public TMP_Text lobbyLevelText;
        public TMP_Text lobbyHeroName;
        public TMP_Text lobbyHeroTitle;
        public TMP_Text lobbySpecialtyBadgeText;
        public TMP_Text lobbyEloText;
        public TMP_Text lobbyCoinsText;
        public TMP_Text lobbyStreakText;
        public TMP_Text lobbyChestStatusText;
        public TMP_Text lobbyAuthBadgeText;
        public TMP_Text lobbyDailyBadgeText;
        public TMP_Text lobbyToastText;

        [Header("02 Both-Way VS Reel Stage")]
        public RectTransform leftReelTrack;
        public RectTransform rightReelTrack;
        public RectTransform vsCrestBadge;
        public RectTransform clashShakeRoot;
        public TMP_Text clashTitleText;
        public TMP_Text clashSubTitleText;

        [Header("03 Gameplay HUD (ZERO BANNER)")]
        public Image hudPlayerAvatar;
        public Image hudRivalAvatar;
        public CharacterStageActor boardSidekickActor;
        public TMP_Text hudPlayerPctText;
        public TMP_Text hudRivalPctText;
        public TMP_Text hudTimerText;
        public TMP_Text hudDifficultyBadgeText;
        public Image tugFillPlayer;
        public RectTransform rivalMiniGridContainer;
        public RectTransform boardCellsContainer;
        public RectTransform rowCluesContainer;
        public RectTransform colCluesContainer;
        public TMP_Text modeIndicatorText;
        public TMP_Text hintButtonText;
        public Image toolToggleIcon;
        public RectTransform rivalHudTarget;
        public GameObject offlineVaultBadgeRoot;
        public TMP_Text offlineVaultCoinsText;
        public TMP_Text offlineVaultTierText;

        [Header("04 Victory Podium & Viral Share")]
        public CharacterStageActor victoryHeroActor;
        public TMP_Text victoryHeadline;
        public TMP_Text victoryQuote;
        public TMP_Text victoryBsiHeadline;
        public TMP_Text victoryStats;
        public TMP_Text victoryShareFeedbackText;

        [Header("05 Candy Crush Saga World Map")]
        public RectTransform sagaMapContent;
        public TMP_Text sagaHeaderSubtitle;

        [Header("06 Daily Rewards Modal")]
        public RectTransform dailyCardsContainer;
        public StudioCardSurface dailyDay7Surface;
        public TMP_Text dailyDay7Text;
        public TMP_Text dailyStatusText;

        [Header("07 Subway Surfers-Style 3D Ink Masters Carousel")]
        public RectTransform rosterGridContent;
        public TMP_Text rosterHeaderSubtitle;
        public TMP_Text rosterSpecialtySpotlightText;
        public CharacterTurntable3D rosterTurntable3D;
        public StudioCardSurface rosterStageSurface;
        public TMP_Text rosterCounterRarityText;
        public TMP_Text rosterThemeWorldText;
        public TMP_Text rosterCharNameText;
        public GameObject rosterSpeechBubbleRoot;
        public TMP_Text rosterSpeechBubbleText;
        public Button rosterPrevButton;
        public Button rosterNextButton;
        public Button rosterSpin360Button;
        public Button rosterActionButton;
        public TMP_Text rosterActionButtonText;
        public StudioCardSurface rosterActionButtonSurface;

        [Header("08 Global Leaderboards")]
        public RectTransform leaderboardListContent;
        public TMP_Text leaderboardTabTitle;

        [Header("09 Friend Room Code Lobby")]
        public TMP_Text friendRoomCodeText;
        public TMP_Text friendRoomStatusText;
        public TMP_Text friendRoomSizeText;
        public TMP_InputField roomJoinCodeInput;
        public Button roomJoinCodeButton;
        public Button roomPostChatInviteButton;

        [Header("10 Profile & Social Auth (Google/Apple/Facebook/Snapchat)")]
        public TMP_Text profileStatusText;
        public TMP_Text profileBsiCardText;
        public TMP_Text profileAwsSyncText;
        public TMP_Text profileAdHoneymoonText;

        [Header("11 Store-Compliant Global Chat Lounge")]
        public RectTransform chatMessagesContent;
        public TMP_Text chatHeaderSubtitle;
        public TMP_Text chatStatusText;
        public TMP_InputField chatMessageInput;
        public Button chatSendButton;
        public Button chatTabGlobalButton;
        public Button chatTabInvitesButton;
        public Button chatSafeModeToggleButton;
        public TMP_Text chatSafeModeButtonText;
        public Button chatPostRoomButton;
        public Button chatQuickGgButton;
        public Button chatQuick5x5Button;
        public Button chatQuickRematchButton;
        public Button chatQuickSpeedButton;
        public Button chatBackButton;

        [Header("All Interactive Buttons (Serialized -> Wired at Runtime)")]
        public Button play5x5Button;
        public Button sagaMapButton;
        public Button friendRoomButton;
        public Button leaderboardButton;
        public Button winChestButton;
        public Button globalChatButton;
        public Button rosterButton;
        public Button dailyGiftButton;
        public Button profileAuthButton;

        public Button toolToggleButton;
        public Button hintButton;
        public Button skinButton;
        public Button backLobbyButton;
        public Button emoteGgButton;
        public Button emoteFastButton;
        public Button emoteWowButton;
        public Button emoteSplashButton;

        public Button rematchButton;
        public Button shareRankButton;
        public Button victoryHomeButton;

        public Button sagaBackButton;
        public Button dailyClaimButton;
        public Button dailyDoubleClaimButton;
        public Button dailyCloseButton;
        public Button rosterBackButton;

        public Button lbTabEloButton;
        public Button lbTabBsiButton;
        public Button lbTabCountryButton;
        public Button lbBackButton;

        public Button roomNewCodeButton;
        public Button roomCopyInviteButton;
        public Button roomToggleSizeButton;
        public Button roomStartRaceButton;
        public Button roomBackButton;

        public Button authGoogleButton;
        public Button authAppleButton;
        public Button authFacebookButton;
        public Button authSnapchatButton;
        public Button authTestChimeButton;
        public Button authCloseButton;
        public Button audioMuteToggleButton;
        public Button audioVolumeCycleButton;
        public Button musicVolumeCycleButton;
        public TMP_Text audioMuteButtonText;
        public TMP_Text audioVolumeButtonText;
        public TMP_Text musicVolumeButtonText;

        private CharacterRosterManager _roster;
        private ChestSlotManager _chests;
        private SeasonTrackManager _season;
        private DailyRewardManager _daily;
        private AdMobManager _adMob;
        private InkClashAdPolicyController _adPolicy;
        private AwsLiveClient _aws;
        private OtaLiveOpsManager _ota;
        private ViralShareCardRenderer _shareRenderer;
        private InkClashDuelSocket _ws;
        private InkClashPushAndDeepLink _pushDeepLink;
        private UaTelemetryAdapter _ua;
        private INativeAuthProvider _nativeAuth;
        private InkClashSavedState _save;
        private OfflineCoinDecayConfig _offlineVaultConfig = new OfflineCoinDecayConfig();

        private TMP_FontAsset _fontDisplay;
        private TMP_FontAsset _fontBody;
        private TMP_FontAsset _fontMono;

        private NonogramPuzzleData _activePuzzle;
        private CellMark[] _board;
        private readonly HashSet<int> _clearedRows = new HashSet<int>();
        private readonly HashSet<int> _clearedCols = new HashSet<int>();
        private readonly HashSet<int> _scoredCrossCells = new HashSet<int>();
        private readonly List<NonogramGridCellView> _cellViews = new List<NonogramGridCellView>();
        private readonly List<Image> _rivalMiniCells = new List<Image>();
        private readonly List<TMP_Text> _rowClueLabels = new List<TMP_Text>();
        private readonly List<TMP_Text> _colClueLabels = new List<TMP_Text>();
        private readonly Dictionary<int, int> _sagaStarsByLevel = new Dictionary<int, int>();

        private int _playerLevel = 1;
        private int _playerXp = 0;
        private int _coins = 480;
        private int _hintsOwned = 3;
        private int _elo = 1200;
        private int _bestBsi = 100;
        private int _winStreak = 0;
        private int _totalWins = 0;
        private int _gamesPlayedCount = 0;
        private int _highestSagaLevel = 1;
        private int _activeSagaLevel = 1;
        private float _masterVolume = 0.92f;
        private float _sfxVolume = 0.92f;
        private float _voiceVolume = 0.95f;
        private float _musicVolume = 0.42f;
        private bool _audioMuted;
        private bool _isUnder13SafeChat;
        private bool _chatEnabled = true;
        private string _activeChatChannel = "global";
        private readonly List<AwsChatMessageDto> _chatFeed = new List<AwsChatMessageDto>();
        private int _specialtyMistakeShieldsLeft;
        private int _specialtyBonusHintsLeft;
        private bool _isHostingWaitingRoom;
        private int _rosterPreviewIndex;
        private Coroutine _rosterSpeechCo;
        private string _pendingDeepLinkRoomCode = "";
        private bool _isDuelMode = true;
        private bool _isAuthoritativeWsMatch;
        private string _activeWsRoomId = "";
        private string _activeOpponentType = "verified_ghost";
        private string _activeRivalName = "Kyoto Ghost";
        private bool _stampInkMode = true;
        private int _comboCount;
        private int _matchMistakes;
        private int _matchCrossClears;
        private float _matchElapsedSec;
        private int _lastMatchBoardSize = 5;
        private int _friendRoomBoardSize = 5;
        private string _activeRoomCode = "";
        private string _activeLeaderboardTab = "elo";
        private string _activeTileSkin = "tile_cobalt_ceramic";
        private string _activeRivalCharId = "char_15_shogun_beetle";
        private int _rivalProgressPct;
        private int _playerProgressPct;
        private int _playerScore;
        private float _matchTimeLeft;
        private bool _matchRunning;
        private bool _playedIntroChime;
        private bool _waitingForMatchFound;
        private bool _welcomeChestClaimed;
        private int _claimedWinChests;
        private string _readyChestType = "";
        private int _readyChestWinNumber;
        private float _lastSagaMapWidth;
        private int _pendingHintConsumes;
        private string _pendingWsCommandOnConnect = "";
        private BrainSpeedReport _lastMatchBsi;
        private float _lastMatchSolveSec;

        private Coroutine _rivalAiCoroutine;
        private Coroutine _clashCoroutine;
        private Coroutine _revealCoroutine;
        private Coroutine _queueTimeoutCoroutine;
        private Coroutine _toastCoroutine;

        private static readonly string[] TileSkinIds =
        {
            "tile_cobalt_ceramic", "tile_kyoto_jade", "tile_gold_kintsugi", "tile_hinoki_wood"
        };

        private void Awake()
        {
            _fontDisplay = Resources.Load<TMP_FontAsset>("Fonts/Outfit-Black SDF");
            _fontBody = Resources.Load<TMP_FontAsset>("Fonts/PlusJakartaSans-Bold SDF");
            _fontMono = Resources.Load<TMP_FontAsset>("Fonts/JetBrainsMono-Bold SDF");
            WireAllSceneButtons();
        }

        private void Start()
        {
            _adMob = FindFirstObjectByType<AdMobManager>();
            _adPolicy = FindFirstObjectByType<InkClashAdPolicyController>();
            _aws = FindFirstObjectByType<AwsLiveClient>();
            _ota = FindFirstObjectByType<OtaLiveOpsManager>();
            _shareRenderer = FindFirstObjectByType<ViralShareCardRenderer>();
            _ws = FindFirstObjectByType<InkClashDuelSocket>();
            _pushDeepLink = FindFirstObjectByType<InkClashPushAndDeepLink>();
            _ua = FindFirstObjectByType<UaTelemetryAdapter>();
            _nativeAuth = NativeAuthProviderFactory.CreateDefault();

            rosterTurntable3D?.BindTapCallback(OnTapRoster3DHero);
            rosterTurntable3D?.BindSwipeNavigateCallback(StepRosterPreview);
            rosterTurntable3D?.SetStageActive(false);

            if (_ws != null)
            {
                _ws.OnConnected += HandleWsConnected;
                _ws.OnMessage += HandleWsMessage;
                _ws.OnDisconnected += HandleWsDisconnected;
            }
            if (_pushDeepLink != null)
            {
                _pushDeepLink.OnRoomDeepLinkReceived += HandleRoomDeepLinkActivated;
            }

            _roster = new CharacterRosterManager();
            _chests = new ChestSlotManager();
            _season = new SeasonTrackManager(seasonXp: 480);
            _daily = new DailyRewardManager();

            LoadLocalPersistentState();
            ApplyAudioSettingsToStudio();
            SyncChestDockState();
            _activeRoomCode = "";

            if (_ua != null && _save != null)
            {
                bool prevD1 = _save.sentD1Return;
                bool prevD7 = _save.sentD7Return;
                _ua.EvaluateRetentionDayEvents(_save.firstInstallUtcDate, DateTime.UtcNow, ref _save.sentD1Return, ref _save.sentD7Return);
                if (prevD1 != _save.sentD1Return || prevD7 != _save.sentD7Return) SaveLocalPersistentState();
            }

            // Check cold-start invite deep link (WebGL `?room=INK-XXXX`, Universal Link, or `inkclash://room/INK-XXXX`)
            string coldLinkRoom = _pushDeepLink != null ? _pushDeepLink.ConsumePendingRoomCode() : string.Empty;
            if (string.IsNullOrEmpty(coldLinkRoom) && InkClashPushAndDeepLink.TryExtractRoomCodeFromUrl(Application.absoluteURL, out string urlRoom))
            {
                coldLinkRoom = urlRoom;
            }

            if (_aws != null)
            {
                _aws.RequestLiveOpsBootstrap(resp =>
                {
                    _ota?.ApplyBootstrapResponse(resp, Application.version, autoFetchRemoteCatalog: false);
                    if (resp != null)
                    {
                        if (resp.admobPolicy != null) _adPolicy?.ApplyRemotePolicy(resp.admobPolicy);
                        if (resp.offlineCoinVault != null && resp.offlineCoinVault.tier1Coins > 0) _offlineVaultConfig = resp.offlineCoinVault;
                        if (resp.chatPolicy != null) _chatEnabled = resp.chatPolicy.enabled;
                    }
                    if (profileAwsSyncText != null && resp != null)
                    {
                        string otaNote = _ota != null ? $" · {_ota.StatusSummary}" : "";
                        profileAwsSyncText.text = _aws.IsOnlineConnected
                            ? $"GLOBAL CLOUD LIVE · {resp.globalPlayersOnline:N0} Online{otaNote}"
                            : $"OFFLINE SAGA READY{otaNote} (Auto-syncs on reconnect)";
                    }
                    RefreshProfileModalUi();

                    if (_aws.IsOnlineConnected)
                    {
                        BootstrapAwsGuestAndSocket();
                    }
                });
            }

            BuildRosterGalleryCards();
            BuildSagaWorldMapNodes();
            BuildDailyRewardCards();
            BuildLeaderboardRows("elo");

            if (!string.IsNullOrEmpty(coldLinkRoom))
            {
                OpenFriendRoomFromDeepLink(coldLinkRoom);
            }
            else
            {
                ShowLobby();
            }
        }

        private void OnDestroy()
        {
            if (_ws != null)
            {
                _ws.OnConnected -= HandleWsConnected;
                _ws.OnMessage -= HandleWsMessage;
                _ws.OnDisconnected -= HandleWsDisconnected;
            }
            if (_pushDeepLink != null)
            {
                _pushDeepLink.OnRoomDeepLinkReceived -= HandleRoomDeepLinkActivated;
            }
        }

        private void LoadLocalPersistentState()
        {
            _save = InkClashSaveStore.LoadOrCreate();
            _playerLevel = Math.Max(1, _save.playerLevel);
            _playerXp = Math.Max(0, _save.playerXp);
            _coins = Math.Max(0, _save.coins);
            _hintsOwned = Math.Max(0, _save.hintsOwned);
            _elo = Math.Clamp(_save.elo, 400, 4000);
            _bestBsi = Math.Clamp(_save.bestBsi, 55, 198);
            _winStreak = Math.Max(0, _save.winStreak);
            _totalWins = Math.Max(0, _save.totalWins);
            _gamesPlayedCount = Math.Max(0, _save.gamesPlayedCount);
            _adPolicy?.SetGamesCompleted(_gamesPlayedCount);
            _highestSagaLevel = Math.Clamp(_save.highestSagaLevel, 1, 1050);
            _activeTileSkin = string.IsNullOrEmpty(_save.activeTileSkin) ? "tile_cobalt_ceramic" : _save.activeTileSkin;
            _welcomeChestClaimed = _save.welcomeChestClaimed;
            _claimedWinChests = Math.Clamp(_save.claimedWinChests, 0, _totalWins);
            _masterVolume = Mathf.Clamp01(_save.masterVolume);
            _sfxVolume = Mathf.Clamp01(_save.sfxVolume);
            _voiceVolume = Mathf.Clamp01(_save.voiceVolume);
            _musicVolume = Mathf.Clamp01(_save.musicVolume);
            _audioMuted = _save.audioMuted;
            _isUnder13SafeChat = _save.isUnder13SafeChat;

            _roster.RestoreState(_save.unlockedCharIds, _save.equippedCharId);
            _daily.RestoreState(_save.dailyStreakDay, _save.lastDailyUtcDate);
            _sagaStarsByLevel.Clear();
            foreach (var entry in _save.sagaStars)
            {
                if (entry.levelNumber >= 1) _sagaStarsByLevel[entry.levelNumber] = Math.Clamp(entry.stars, 1, 3);
            }
            _aws?.RestoreSession(_save.authProvider, _save.displayName, _save.accessToken, _save.refreshToken);
        }

        private void SaveLocalPersistentState()
        {
            if (_save == null) _save = InkClashSaveStore.CreateDefault();
            _save.playerLevel = _playerLevel;
            _save.playerXp = _playerXp;
            _save.coins = _coins;
            _save.hintsOwned = _hintsOwned;
            _save.elo = _elo;
            _save.bestBsi = _bestBsi;
            _save.winStreak = _winStreak;
            _save.totalWins = _totalWins;
            _save.gamesPlayedCount = _gamesPlayedCount;
            _save.highestSagaLevel = _highestSagaLevel;
            _save.equippedCharId = _roster.EquippedCharacterId;
            _save.activeTileSkin = _activeTileSkin;
            _save.dailyStreakDay = _daily.CurrentStreakDay;
            _save.lastDailyUtcDate = _daily.LastClaimedUtcDate;
            _save.welcomeChestClaimed = _welcomeChestClaimed;
            _save.claimedWinChests = _claimedWinChests;
            _save.audioSettingsInitialized = true;
            _save.masterVolume = _masterVolume;
            _save.sfxVolume = _sfxVolume;
            _save.voiceVolume = _voiceVolume;
            _save.musicVolume = _musicVolume;
            _save.audioMuted = _audioMuted;
            _save.isUnder13SafeChat = _isUnder13SafeChat;

            if (_aws != null)
            {
                _save.authProvider = _aws.AuthProvider;
                _save.displayName = _aws.PlayerDisplayName;
                _save.accessToken = _aws.AccessToken;
                _save.refreshToken = _aws.RefreshToken;
            }

            _save.unlockedCharIds.Clear();
            foreach (string id in _roster.UnlockedIds) _save.unlockedCharIds.Add(id);

            _save.sagaStars.Clear();
            foreach (var kv in _sagaStarsByLevel)
                _save.sagaStars.Add(new SagaStarEntryDto { levelNumber = kv.Key, stars = kv.Value });

            InkClashSaveStore.Save(_save);
        }

        private void SyncChestDockState()
        {
            _chests = new ChestSlotManager();
            if (!_welcomeChestClaimed)
            {
                _readyChestType = "welcome";
                _readyChestWinNumber = 0;
                _chests.AwardWinChest(totalWins: 3, startReady: true);
            }
            else if (_totalWins > _claimedWinChests)
            {
                _readyChestType = "win";
                _readyChestWinNumber = _claimedWinChests + 1;
                _chests.AwardWinChest(totalWins: _readyChestWinNumber, startReady: true);
            }
            else
            {
                _readyChestType = "";
                _readyChestWinNumber = 0;
            }
        }

        private void BootstrapAwsGuestAndSocket()
        {
            if (_aws == null) return;
            _aws.EnsureGuestSession(_save.deviceId, _save.displayName, "IN", (ok, resp) =>
            {
                if (!ok || resp == null) return;
                if (!string.IsNullOrEmpty(resp.provider) && resp.provider != "guest")
                {
                    _save.authProvider = resp.provider;
                }
                SaveLocalPersistentState();
                ConnectDuelSocketIfNeeded();
                if (_save.pendingSagaSync != null && _save.pendingSagaSync.Count > 0)
                {
                    FlushPendingSagaSync(SyncProfileFromAws);
                }
                else
                {
                    SyncProfileFromAws();
                }
                RefreshLobbyHud();
                Debug.Log($"[InkClash] AWS Session Active (userId={resp.userId}, provider={resp.provider}, wsReady={_ws != null})");

                if (!string.IsNullOrEmpty(_pendingDeepLinkRoomCode))
                {
                    string dlCode = _pendingDeepLinkRoomCode;
                    _pendingDeepLinkRoomCode = "";
                    AutoJoinDeepLinkRoom(dlCode);
                }
            });
        }

        private void SyncProfileFromAws()
        {
            if (_aws == null || !_aws.IsOnlineConnected || string.IsNullOrEmpty(_aws.AccessToken)) return;
            _aws.FetchProfile((ok, profile) =>
            {
                if (!ok || profile == null) return;
                ApplyServerProfile(profile);
            });
        }

        public void ApplyServerProfile(AwsProfileMeDto profile)
        {
            if (profile == null) return;
            _playerLevel = Math.Max(1, profile.playerLevel);
            _playerXp = Math.Max(0, profile.playerXp);
            _elo = Math.Clamp(profile.eloRating > 0 ? profile.eloRating : 1200, 400, 4000);
            _bestBsi = Math.Clamp(profile.brainSpeedIndex > 0 ? profile.brainSpeedIndex : 100, 55, 198);
            _winStreak = Math.Max(0, profile.winStreak);
            _totalWins = Math.Max(0, profile.totalWins);
            _welcomeChestClaimed = profile.welcomeChestClaimed;
            if (_claimedWinChests > _totalWins) _claimedWinChests = _totalWins;

            if (profile.balances != null)
            {
                _coins = Math.Max(0, profile.balances.coins);
                if (_pendingHintConsumes == 0)
                {
                    _hintsOwned = Math.Max(0, profile.balances.hints);
                }
            }
            if (!string.IsNullOrEmpty(profile.displayName))
            {
                _aws?.SetPlayerDisplayName(profile.displayName);
            }
            if (profile.unlockedCharacters != null && profile.unlockedCharacters.Length > 0 && _roster != null)
            {
                _roster.RestoreState(profile.unlockedCharacters, profile.equippedCharId);
            }
            if (profile.dailyStatus != null && _daily != null)
            {
                _daily.RestoreState(profile.dailyStatus.currentStreakDay, profile.dailyStatus.lastClaimedUtcDate ?? "");
            }
            if (profile.sagaNodes != null)
            {
                // Deterministically reconcile Saga showcase nodes with authoritative server `sagaNodes`
                // while preserving any local offline runs queued in `pendingSagaSync` (zero phantom star drift).
                _sagaStarsByLevel.Clear();
                int highestCleared = 0;
                foreach (var node in profile.sagaNodes)
                {
                    if (node == null || node.levelNumber < 1) continue;
                    int clampedStars = Math.Clamp(node.stars, 1, 3);
                    _sagaStarsByLevel[node.levelNumber] = clampedStars;
                    if (node.levelNumber > highestCleared) highestCleared = node.levelNumber;
                }
                if (_save != null && _save.pendingSagaSync != null)
                {
                    foreach (var pending in _save.pendingSagaSync)
                    {
                        if (pending == null || pending.levelNumber < 1) continue;
                        int clampedStars = Math.Clamp(pending.stars, 1, 3);
                        int prev = _sagaStarsByLevel.TryGetValue(pending.levelNumber, out int ex) ? ex : 0;
                        _sagaStarsByLevel[pending.levelNumber] = Math.Max(prev, clampedStars);
                        if (pending.levelNumber > highestCleared) highestCleared = pending.levelNumber;
                    }
                }
                _highestSagaLevel = Math.Clamp(highestCleared + 1, 1, 1050);
            }

            SyncChestDockState();
            SaveLocalPersistentState();
            RefreshLobbyHud();
            RefreshProfileModalUi();
            BuildRosterGalleryCards();
            BuildDailyRewardCards();
            if (sagaMapScreen != null && sagaMapScreen.activeSelf) BuildSagaWorldMapNodes();
            if (leaderboardScreen != null && leaderboardScreen.activeSelf) BuildLeaderboardRows(_activeLeaderboardTab);
            Debug.Log($"[InkClash] Synced Authoritative Profile from AWS: LV {_playerLevel}, ELO {_elo}, Coins {_coins}, Hints {_hintsOwned}, Streak {_winStreak}");
        }

        private void ConnectDuelSocketIfNeeded(string queuedCommandJson = null, bool forceReconnect = false)
        {
            if (!string.IsNullOrEmpty(queuedCommandJson)) _pendingWsCommandOnConnect = queuedCommandJson;
            if (_ws == null || _aws == null) return;
            if (_ws.IsConnected && !forceReconnect)
            {
                FlushPendingWsCommand();
                return;
            }
            if (forceReconnect && _ws.IsConnected)
            {
                _ws.Disconnect();
            }
            string wsUrl = _aws.GetDuelWebSocketUrl();
            if (!string.IsNullOrEmpty(wsUrl))
            {
                _ws.Connect(wsUrl);
            }
        }

        private void FlushPendingWsCommand()
        {
            if (_ws != null && _ws.IsConnected && !string.IsNullOrEmpty(_pendingWsCommandOnConnect))
            {
                string cmd = _pendingWsCommandOnConnect;
                _pendingWsCommandOnConnect = "";
                _ws.SendJson(cmd);
            }
        }

        private void FlushPendingSagaSync(Action onComplete = null)
        {
            if (_aws == null || !_aws.IsOnlineConnected || _save == null || _save.pendingSagaSync.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }
            var batch = new List<PendingSagaRunDto>(_save.pendingSagaSync);
            _aws.SyncSagaRuns(batch, (ok, res, _) =>
            {
                if (ok && res != null)
                {
                    _save.pendingSagaSync.Clear();
                    SaveLocalPersistentState();
                    Debug.Log($"[InkClash] Synced {res.syncedCount} offline Saga runs to AWS Cloud.");
                }
                onComplete?.Invoke();
            });
        }

        private void WireAllSceneButtons()
        {
            BindButton(lobbyHeroTapButton, OnTapLobbyHero);
            BindButton(play5x5Button, () => StartLiveDuelMatch(5, isFriendRace: false));
            BindButton(sagaMapButton, ShowSagaMapScreen);
            BindButton(friendRoomButton, ShowFriendRoomScreen);
            BindButton(leaderboardButton, ShowLeaderboardScreen);
            BindButton(winChestButton, OpenReadyWinChest);
            BindButton(globalChatButton, ShowChatLoungeScreen);
            BindButton(rosterButton, ShowRosterScreen);
            BindButton(dailyGiftButton, ShowDailyRewardsModal);
            BindButton(profileAuthButton, ShowProfileAuthModal);

            BindButton(toolToggleButton, ToggleInkCrossTool);
            BindButton(hintButton, UseSmartHintCrystal);
            BindButton(skinButton, Cycle3DTileSkin);
            BindButton(backLobbyButton, OnBackToLobbyFromBoard);

            BindButton(emoteGgButton, () => SendBattleEmote("GG", "GG! Nice speed!"));
            BindButton(emoteFastButton, () => SendBattleEmote("FAST", "LIGHTNING FAST!"));
            BindButton(emoteWowButton, () => SendBattleEmote("WOW", "WHOA! Close race!"));
            BindButton(emoteSplashButton, () => SendBattleEmote("SPLASH", "INK SPLASH INCOMING!"));

            BindButton(rematchButton, () => StartLiveDuelMatch(_lastMatchBoardSize, isFriendRace: false));
            BindButton(shareRankButton, TriggerViralScoreShare);
            BindButton(victoryHomeButton, ShowLobby);

            BindButton(sagaBackButton, ShowLobby);
            BindButton(dailyClaimButton, () => ClaimDailyReward(doubled: false));
            BindButton(dailyDoubleClaimButton, () => ClaimDailyReward(doubled: true));
            BindButton(dailyCloseButton, () => SetActiveSafe(dailyModalOverlay, false));
            BindButton(rosterPrevButton, () => StepRosterPreview(-1));
            BindButton(rosterNextButton, () => StepRosterPreview(1));
            BindButton(rosterSpin360Button, OnSpinRoster360);
            BindButton(rosterActionButton, OnRosterPrimaryActionClicked);
            BindButton(rosterBackButton, ShowLobby);

            BindButton(lbTabEloButton, () => BuildLeaderboardRows("elo"));
            BindButton(lbTabBsiButton, () => BuildLeaderboardRows("bsi"));
            BindButton(lbTabCountryButton, () => BuildLeaderboardRows("country"));
            BindButton(lbBackButton, ShowLobby);

            BindButton(roomNewCodeButton, CreateLiveFriendRoomOnAws);
            BindButton(roomCopyInviteButton, CopyFriendRoomInviteLink);
            BindButton(roomPostChatInviteButton, PostActiveRoomInviteToGlobalChat);
            BindButton(roomJoinCodeButton, () => JoinFriendRoomByCodeOnAws(isDeepLink: false));
            BindButton(roomToggleSizeButton, ToggleFriendRoomBoardSize);
            BindButton(roomStartRaceButton, () => StartFriendGhostPracticeRace(_friendRoomBoardSize));
            BindButton(roomBackButton, OnLeaveFriendRoomToLobby);

            BindButton(authGoogleButton, () => LinkSocialAccount("google"));
            BindButton(authAppleButton, () => LinkSocialAccount("apple"));
            BindButton(authFacebookButton, () => LinkSocialAccount("facebook"));
            BindButton(authSnapchatButton, () => LinkSocialAccount("snapchat"));
            BindButton(authTestChimeButton, PlaySignatureBrandChimeDemo);
            BindButton(audioMuteToggleButton, ToggleAudioMute);
            BindButton(audioVolumeCycleButton, CycleMasterVolume);
            BindButton(musicVolumeCycleButton, CycleMusicVolume);
            BindButton(authCloseButton, () => SetActiveSafe(profileAuthOverlay, false));

            BindButton(chatTabGlobalButton, () => SwitchChatChannel("global"));
            BindButton(chatTabInvitesButton, () => SwitchChatChannel("duel-invites"));
            BindButton(chatSafeModeToggleButton, ToggleChatSafeMode);
            BindButton(chatSendButton, SendChatInputMessage);
            BindButton(chatPostRoomButton, PostActiveRoomInviteToGlobalChat);
            BindButton(chatQuickGgButton, () => SendQuickChatMessage("GG! Great match!"));
            BindButton(chatQuick5x5Button, () => SendQuickChatMessage("Anyone up for a 5x5 live duel?"));
            BindButton(chatQuickRematchButton, () => SendQuickChatMessage("Rematch? Let's race!"));
            BindButton(chatQuickSpeedButton, () => SendQuickChatMessage("Lightning speed! Nice solve!"));
            BindButton(chatBackButton, ShowLobby);

            Debug.Log("[InkClash] Wired all 50 runtime UI buttons cleanly across 11 Apple Arcade screens.");
        }

        private static void BindButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        private void StopAllMatchCoroutines()
        {
            if (_rivalAiCoroutine != null) { StopCoroutine(_rivalAiCoroutine); _rivalAiCoroutine = null; }
            if (_clashCoroutine != null) { StopCoroutine(_clashCoroutine); _clashCoroutine = null; }
            if (_revealCoroutine != null) { StopCoroutine(_revealCoroutine); _revealCoroutine = null; }
            if (_queueTimeoutCoroutine != null) { StopCoroutine(_queueTimeoutCoroutine); _queueTimeoutCoroutine = null; }
            _waitingForMatchFound = false;
        }

        private void Update()
        {
            if (sagaMapScreen != null && sagaMapScreen.activeSelf && sagaMapContent != null)
            {
                float curW = sagaMapContent.rect.width;
                if (curW > 200f && Mathf.Abs(curW - _lastSagaMapWidth) > 8f)
                {
                    BuildSagaWorldMapNodes();
                }
            }

            if (!_matchRunning) return;
            _matchElapsedSec += Time.deltaTime;

            if (!_isDuelMode)
            {
                // ZERO-TIME-LIMIT OFFLINE SAGA: count UP continuously and tick Decaying Golden Coin Vault!
                if (hudTimerText != null)
                {
                    int secUp = Mathf.FloorToInt(_matchElapsedSec);
                    hudTimerText.text = $"{secUp / 60:00}:{secUp % 60:00}";
                }
                UpdateOfflineCoinVaultHud();
                return;
            }

            _matchTimeLeft -= Time.deltaTime;
            if (_matchTimeLeft <= 20f || _playerProgressPct >= 70 || _rivalProgressPct >= 70)
            {
                AdaptiveMusicDirector.Instance?.TransitionTo(MusicMood.DuelClimax, 0.55f);
            }
            if (_matchTimeLeft <= 0f)
            {
                _matchTimeLeft = 0f;
                if (_isAuthoritativeWsMatch && _ws != null && _ws.IsConnected && !string.IsNullOrEmpty(_activeWsRoomId))
                {
                    _ws.SendJson(JsonUtility.ToJson(new WsForfeitCmd { roomId = _activeWsRoomId }));
                }
                else
                {
                    FinishLocalMatch();
                }
            }
            if (hudTimerText != null)
            {
                int sec = Mathf.CeilToInt(_matchTimeLeft);
                hudTimerText.text = $"{sec / 60:00}:{sec % 60:00}";
            }
        }

        private void SetGameplayAdState(bool activeGameplay)
        {
            if (_adPolicy != null) _adPolicy.SetGameplayActive(activeGameplay);
            else _adMob?.SetGameplayActive(activeGameplay);
        }

        private void HideAllScreens()
        {
            SetActiveSafe(lobbyScreen, false);
            SetActiveSafe(duelClashOverlay, false);
            SetActiveSafe(gameplayScreen, false);
            SetActiveSafe(victoryOverlay, false);
            SetActiveSafe(sagaMapScreen, false);
            SetActiveSafe(dailyModalOverlay, false);
            SetActiveSafe(rosterScreen, false);
            SetActiveSafe(leaderboardScreen, false);
            SetActiveSafe(friendRoomScreen, false);
            SetActiveSafe(profileAuthOverlay, false);
            SetActiveSafe(chatLoungeScreen, false);
            rosterTurntable3D?.SetStageActive(false);
        }

        private void OnBackToLobbyFromBoard()
        {
            if (_matchRunning && _isAuthoritativeWsMatch && _ws != null && _ws.IsConnected && !string.IsNullOrEmpty(_activeWsRoomId))
            {
                _ws.SendJson(JsonUtility.ToJson(new WsForfeitCmd { roomId = _activeWsRoomId }));
            }
            ShowLobby();
        }

        private void OnLeaveFriendRoomToLobby()
        {
            CancelHostingWaitingRoomIfAny();
            ShowLobby();
        }

        private void CancelHostingWaitingRoomIfAny()
        {
            if (_isHostingWaitingRoom && !string.IsNullOrEmpty(_activeWsRoomId) && _ws != null && _ws.IsConnected)
            {
                _ws.SendJson(JsonUtility.ToJson(new WsCancelRoomCmd { roomId = _activeWsRoomId }));
            }
            _isHostingWaitingRoom = false;
            _activeWsRoomId = "";
            _activeRoomCode = "";
        }

        public void ShowLobby()
        {
            Debug.Log("[InkClash] Screen -> 01 Home Battle Hub");
            _matchRunning = false;
            _isAuthoritativeWsMatch = false;
            if (_isHostingWaitingRoom) CancelHostingWaitingRoomIfAny();
            else _activeWsRoomId = "";
            NonogramGridCellView.ResetDragState();
            StopAllMatchCoroutines();

            if (_ws != null && _ws.IsConnected)
            {
                _ws.SendJson("{\"type\":\"LEAVE_QUEUE\"}");
            }

            HideAllScreens();
            SetActiveSafe(lobbyScreen, true);
            SetGameplayAdState(false);
            AdaptiveMusicDirector.Instance?.TransitionTo(MusicMood.Lobby, 0.8f);
            _ua?.SetScreenContext("01_Home_Battle_Hub", activeGameplay: false);
            RefreshLobbyHud();
        }

        private void OnTapLobbyHero()
        {
            var ch = _roster.GetEquipped();
            if (!_playedIntroChime)
            {
                _playedIntroChime = true;
                NonogramSoundStudio.Instance?.PlayBrandChime();
            }
            AdaptiveMusicDirector.Instance?.TransitionTo(MusicMood.Lobby, 0.6f);
            lobbyHeroActor?.PlayJumpCelebrate(72f, playSound: true);
            lobbyHeroActor?.Speak(ch.tauntLine, ch.voiceCue, 2.8f);
            PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(18);
            Debug.Log($"[InkClash] Home Hero Jumped & Spoke: \"{ch.tauntLine}\"");
        }

        public void ShowSagaMapScreen()
        {
            Debug.Log("[InkClash] Screen -> 05 Candy Crush Saga World Map");
            NonogramSoundStudio.Instance?.PlayUiPop(1.06f);
            HideAllScreens();
            SetActiveSafe(sagaMapScreen, true);
            _ua?.SetScreenContext("05_Saga_World_Map", activeGameplay: false);
            BuildSagaWorldMapNodes();
        }

        public void ShowDailyRewardsModal()
        {
            Debug.Log("[InkClash] Screen -> 06 Daily Rewards Calendar");
            NonogramSoundStudio.Instance?.PlayUiPop(1.1f);
            SetActiveSafe(dailyModalOverlay, true);
            BuildDailyRewardCards();
        }

        public void ShowRosterScreen()
        {
            Debug.Log("[InkClash] Screen -> 07 Subway Surfers 3D Ink Masters Carousel");
            NonogramSoundStudio.Instance?.PlayUiPop(1.08f);
            HideAllScreens();
            SetActiveSafe(rosterScreen, true);
            rosterTurntable3D?.SetStageActive(true);
            _ua?.SetScreenContext("07_Ink_Masters_Roster", activeGameplay: false);

            // Start centered on the player's currently equipped Ink Master
            _rosterPreviewIndex = 0;
            for (int i = 0; i < _roster.Roster.Count; i++)
            {
                if (_roster.Roster[i].id == _roster.EquippedCharacterId) { _rosterPreviewIndex = i; break; }
            }
            BuildRosterGalleryCards();
            RenderRoster3DShowcase(entranceDir: 0, playVoice: false);
        }

        public void ShowLeaderboardScreen()
        {
            Debug.Log("[InkClash] Screen -> 08 Global ELO & Brain Speed Leaderboards");
            NonogramSoundStudio.Instance?.PlayUiPop(1.08f);
            HideAllScreens();
            BuildLeaderboardRows(_activeLeaderboardTab);
            SetActiveSafe(leaderboardScreen, true);
            _ua?.SetScreenContext("08_Global_Leaderboards", activeGameplay: false);
        }

        public void ShowFriendRoomScreen()
        {
            Debug.Log("[InkClash] Screen -> 09 Friend Room Code Race");
            NonogramSoundStudio.Instance?.PlayUiPop(1.08f);
            if (!_isHostingWaitingRoom) _activeRoomCode = "";
            HideAllScreens();
            RefreshFriendRoomUi();
            SetActiveSafe(friendRoomScreen, true);
            _ua?.SetScreenContext("09_Friend_Room_Lobby", activeGameplay: false);
            if (_aws != null && _aws.IsOnlineConnected) ConnectDuelSocketIfNeeded();
        }

        public void ShowProfileAuthModal()
        {
            Debug.Log("[InkClash] Screen -> 10 Profile & Google/Apple Sign-In");
            NonogramSoundStudio.Instance?.PlayUiPop(1.08f);
            RefreshProfileModalUi();
            SetActiveSafe(profileAuthOverlay, true);
        }

        // =========================================================================
        // LIVE WEBSOCKET HANDLERS (`services/nonogram-aws-api/src/modules/duel/`)
        // =========================================================================
        private void HandleWsConnected()
        {
            Debug.Log("[InkClashWS] Connected live to AWS Authoritative Duel Gateway.");
            FlushPendingWsCommand();
        }

        private void HandleWsDisconnected(string reason)
        {
            Debug.Log($"[InkClashWS] Disconnected: {reason}");
            if (_waitingForMatchFound)
            {
                _waitingForMatchFound = false;
                LaunchOfflineGhostFallback(_lastMatchBoardSize);
            }
        }

        private void HandleWsMessage(string msgType, string rawJson)
        {
            switch (msgType)
            {
                case "WS_READY":
                    FlushPendingWsCommand();
                    return;

                case "ROOM_CREATED":
                {
                    var dto = JsonUtility.FromJson<WsRoomCreatedDto>(rawJson);
                    if (dto != null && !string.IsNullOrEmpty(dto.roomCode))
                    {
                        _activeRoomCode = dto.roomCode;
                        _activeWsRoomId = dto.roomId;
                        if (dto.boardSize > 0) _friendRoomBoardSize = dto.boardSize;
                        _isHostingWaitingRoom = true;
                        _waitingForMatchFound = true;
                        RefreshFriendRoomUi();
                        if (friendRoomStatusText != null)
                            friendRoomStatusText.text = $"ROOM {_activeRoomCode} LIVE ({_friendRoomBoardSize}x{_friendRoomBoardSize}) — SHARE OR POST TO CHAT!";
                        Debug.Log($"[InkClash] Live AWS Room Created: {_activeRoomCode} (roomId={_activeWsRoomId}, board={_friendRoomBoardSize})");
                    }
                    return;
                }

                case "ROOM_UPDATED":
                {
                    var dto = JsonUtility.FromJson<WsRoomCreatedDto>(rawJson);
                    if (dto != null)
                    {
                        if (dto.boardSize > 0) _friendRoomBoardSize = dto.boardSize;
                        RefreshFriendRoomUi();
                        if (friendRoomStatusText != null)
                            friendRoomStatusText.text = $"ROOM {dto.roomCode} SYNCED TO {_friendRoomBoardSize}x{_friendRoomBoardSize} LIVE ON SERVER!";
                    }
                    return;
                }

                case "ROOM_CANCELLED":
                {
                    _isHostingWaitingRoom = false;
                    _activeWsRoomId = "";
                    _activeRoomCode = "";
                    RefreshFriendRoomUi();
                    return;
                }

                case "CHAT_MESSAGE":
                {
                    var env = JsonUtility.FromJson<WsChatBroadcastDto>(rawJson);
                    if (env != null && env.message != null && !string.IsNullOrEmpty(env.message.id))
                    {
                        bool matchChannel = env.message.channel == _activeChatChannel || (_activeChatChannel == "duel-invites" && env.message.kind == "room_invite");
                        if (matchChannel)
                        {
                            bool exists = false;
                            for (int i = 0; i < _chatFeed.Count; i++)
                                if (_chatFeed[i].id == env.message.id) { exists = true; break; }
                            if (!exists)
                            {
                                _chatFeed.Add(env.message);
                                if (_chatFeed.Count > 50) _chatFeed.RemoveAt(0);
                                if (chatLoungeScreen != null && chatLoungeScreen.activeSelf) RenderChatMessages();
                            }
                        }
                    }
                    return;
                }

                case "QUEUE_JOINED":
                    if (clashTitleText != null) clashTitleText.text = "MATCHING LIVE HUMAN...";
                    if (clashSubTitleText != null) clashSubTitleText.text = "SEARCHING GLOBAL ELO QUEUE (GHOST READY IF QUIET)";
                    return;

                case "MATCH_FOUND":
                {
                    var dto = JsonUtility.FromJson<WsMatchFoundDto>(rawJson);
                    if (dto == null || dto.puzzle == null) return;
                    if (_queueTimeoutCoroutine != null) { StopCoroutine(_queueTimeoutCoroutine); _queueTimeoutCoroutine = null; }
                    _waitingForMatchFound = false;
                    _isHostingWaitingRoom = false;
                    _isDuelMode = true;
                    _isAuthoritativeWsMatch = true;
                    _activeWsRoomId = dto.roomId ?? "";
                    _activeOpponentType = string.IsNullOrEmpty(dto.opponentType) ? "live_human" : dto.opponentType;
                    if (!string.IsNullOrEmpty(dto.roomCode)) _activeRoomCode = dto.roomCode;
                    _activeRivalCharId = dto.rival != null && !string.IsNullOrEmpty(dto.rival.charId) ? dto.rival.charId : "char_15_shogun_beetle";
                    _activeRivalName = dto.rival != null && !string.IsNullOrEmpty(dto.rival.displayName) ? dto.rival.displayName : "Live Challenger";

                    var puzzle = ParsePublicWsPuzzle(dto.puzzle);
                    Debug.Log($"[InkClash] Authoritative MATCH_FOUND (room={_activeWsRoomId}, type={_activeOpponentType}, rival={_activeRivalName}, size={puzzle.Size})");

                    if (_clashCoroutine != null) StopCoroutine(_clashCoroutine);
                    _clashCoroutine = StartCoroutine(RunBothWayClashThenStartAuthoritativeBoard(puzzle, !string.IsNullOrEmpty(dto.roomCode)));
                    return;
                }

                case "MOVE_ACK":
                {
                    var ack = JsonUtility.FromJson<WsMoveAckDto>(rawJson);
                    if (ack != null && ack.roomId == _activeWsRoomId) ApplyAuthoritativeMoveAck(ack);
                    return;
                }

                case "RIVAL_UPDATE":
                {
                    var upd = JsonUtility.FromJson<WsRivalUpdateDto>(rawJson);
                    if (upd == null || upd.roomId != _activeWsRoomId) return;
                    _rivalProgressPct = Mathf.Clamp(upd.progressPct, 0, 100);
                    UpdateTugOfWarUi();
                    UpdateRivalMiniGrid(upd.miniGridBitmask);
                    if (upd.inkSplashAttack)
                    {
                        boardSidekickActor?.PlayHitRecoil();
                        NonogramSoundStudio.Instance?.PlayAttackHit();
                        boardSidekickActor?.Speak("Rival Ink Splash!", _roster.GetEquipped().voiceCue, 1.4f);
                    }
                    return;
                }

                case "RIVAL_EMOTE":
                {
                    var em = JsonUtility.FromJson<WsRivalEmoteDto>(rawJson);
                    if (em == null || em.roomId != _activeWsRoomId) return;
                    NonogramSoundStudio.Instance?.PlayEmotePop();
                    boardSidekickActor?.Speak($"{_activeRivalName}: {em.emoteId}!", null, 1.8f);
                    Debug.Log($"[InkClash] Received Live Rival Emote: {em.emoteId}");
                    return;
                }

                case "RIVAL_DISCONNECTED":
                    if (hudDifficultyBadgeText != null) hudDifficultyBadgeText.text = "RIVAL DISCONNECTED · FINISH TO WIN!";
                    return;

                case "MATCH_RESULT":
                {
                    var res = JsonUtility.FromJson<WsMatchResultDto>(rawJson);
                    if (res != null && res.roomId == _activeWsRoomId)
                    {
                        ApplyAuthoritativeMatchResult(res);
                    }
                    return;
                }

                case "SERVER_DRAINING":
                {
                    Debug.Log("[InkClashWS] Server draining gracefully (ECS rollout) — preparing reconnect.");
                    ShowLobbyToast("Server updating cleanly — reconnecting...");
                    if (friendRoomScreen != null && friendRoomScreen.activeSelf && friendRoomStatusText != null)
                        friendRoomStatusText.text = "Server updating cleanly — tap JOIN LIVE to reconnect.";
                    return;
                }

                case "ERROR":
                {
                    var err = JsonUtility.FromJson<WsErrorDto>(rawJson);
                    if (err != null)
                    {
                        Debug.LogWarning($"[InkClashWS] Server Error [{err.code}]: {err.message}");
                        if (friendRoomScreen != null && friendRoomScreen.activeSelf && friendRoomStatusText != null)
                            friendRoomStatusText.text = err.message;
                        else
                            ShowLobbyToast(err.message);
                    }
                    return;
                }
            }
        }

        private static NonogramPuzzleData ParsePublicWsPuzzle(WsPuzzleDto dto)
        {
            int n = Math.Max(5, dto.size);
            int[][] rowClues = ParseSerializedClues(dto.rowCluesSerialized, n);
            int[][] colClues = ParseSerializedClues(dto.colCluesSerialized, n);
            return NonogramSolver.BuildPublicCluesOnlyPuzzle(
                dto.puzzleId,
                dto.title,
                n,
                dto.totalInkCells,
                dto.logicPasses,
                dto.difficultyScore,
                dto.difficultyTier,
                dto.revealAccentHex,
                rowClues,
                colClues);
        }

        private static int[][] ParseSerializedClues(string[] serialized, int expectedLen)
        {
            var result = new int[expectedLen][];
            for (int i = 0; i < expectedLen; i++)
            {
                if (serialized != null && i < serialized.Length && !string.IsNullOrWhiteSpace(serialized[i]))
                {
                    string[] parts = serialized[i].Split(',');
                    var list = new List<int>(parts.Length);
                    foreach (string p in parts)
                    {
                        if (int.TryParse(p.Trim(), out int v)) list.Add(v);
                    }
                    result[i] = list.Count > 0 ? list.ToArray() : new[] { 0 };
                }
                else
                {
                    result[i] = new[] { 0 };
                }
            }
            return result;
        }

        // =========================================================================
        // MATCH ENTRY POINTS (LIVE QUEUE / LIVE ROOM CODE / SAGA / GHOST FALLBACK)
        // =========================================================================
        public void StartLiveDuelMatch(int boardSize = 5, bool isFriendRace = false)
        {
            Debug.Log($"[InkClash] Starting Live 1v1 Duel Clash ({boardSize}x{boardSize}, roomRace={isFriendRace})");
            NonogramSoundStudio.Instance?.PlayBrandChime();
            StopAllMatchCoroutines();

            _lastMatchBoardSize = boardSize;
            _isDuelMode = true;
            SetGameplayAdState(true); // ZERO BANNER IN MATCHMAKING & GAMEPLAY
            _ua?.SetScreenContext("02_BothWay_VS_Clash_Stage", activeGameplay: true);

            // Attempt real live AWS WebSocket matchmaking first!
            if (_aws != null && _aws.IsOnlineConnected && !string.IsNullOrEmpty(_aws.AccessToken) && _ws != null)
            {
                _waitingForMatchFound = true;
                HideAllScreens();
                SetActiveSafe(duelClashOverlay, true);
                if (vsCrestBadge != null)
                {
                    vsCrestBadge.gameObject.SetActive(true);
                    vsCrestBadge.SetAsLastSibling();
                    vsCrestBadge.localScale = Vector3.one * 0.72f;
                }
                if (clashTitleText != null) clashTitleText.text = "MATCHING LIVE HUMAN...";
                if (clashSubTitleText != null) clashSubTitleText.text = "GLOBAL AWS ELO QUEUE · TRANSPARENT GHOST IF QUIET";

                string cmd = JsonUtility.ToJson(new WsJoinQueueCmd { boardSize = boardSize <= 5 ? 5 : 10 });
                ConnectDuelSocketIfNeeded(cmd);
                _queueTimeoutCoroutine = StartCoroutine(QueueQuietFallbackRoutine(boardSize <= 5 ? 5 : 10));
                return;
            }

            LaunchOfflineGhostFallback(boardSize);
        }

        private IEnumerator QueueQuietFallbackRoutine(int boardSize)
        {
            yield return new WaitForSecondsRealtime(2.4f);
            if (!_waitingForMatchFound) yield break;

            if (_ws != null && _ws.IsConnected)
            {
                Debug.Log("[InkClash] Queue quiet — requesting transparently labeled Verified Speed Ghost from AWS.");
                _ws.SendJson(JsonUtility.ToJson(new WsGhostFallbackCmd { boardSize = boardSize }));
                yield return new WaitForSecondsRealtime(2.0f);
                if (_waitingForMatchFound)
                {
                    _waitingForMatchFound = false;
                    LaunchOfflineGhostFallback(boardSize);
                }
            }
            else
            {
                _waitingForMatchFound = false;
                LaunchOfflineGhostFallback(boardSize);
            }
        }

        private void LaunchOfflineGhostFallback(int boardSize)
        {
            _isAuthoritativeWsMatch = false;
            _activeWsRoomId = "";
            _activeOpponentType = "offline_ghost";
            _activeRivalName = "Verified Speed Ghost";

            string seed = $"ghost-{DateTime.UtcNow.Ticks % 1000000}";
            var all = _roster.Roster;
            var rivalPick = all[UnityEngine.Random.Range(0, all.Count)];
            if (rivalPick.id == _roster.EquippedCharacterId) rivalPick = all[rivalPick.index % all.Count];
            _activeRivalCharId = rivalPick.id;

            var puzzle = NonogramSolver.GenerateDeterministicDuelPuzzle(seed, boardSize);
            if (_clashCoroutine != null) StopCoroutine(_clashCoroutine);
            _clashCoroutine = StartCoroutine(RunBothWayClashThenStartAuthoritativeBoard(puzzle, isFriendRace: false));
        }

        private void CreateLiveFriendRoomOnAws()
        {
            NonogramSoundStudio.Instance?.PlayUiPop(1.12f);
            if (_aws != null && _aws.IsOnlineConnected && !string.IsNullOrEmpty(_aws.AccessToken) && _ws != null)
            {
                if (_isHostingWaitingRoom && !string.IsNullOrEmpty(_activeWsRoomId) && _ws.IsConnected)
                {
                    _ws.SendJson(JsonUtility.ToJson(new WsCancelRoomCmd { roomId = _activeWsRoomId }));
                }
                if (friendRoomStatusText != null) friendRoomStatusText.text = "Creating verified live room on Cloud Matchmaker...";
                string cmd = JsonUtility.ToJson(new WsCreateRoomCmd { boardSize = _friendRoomBoardSize });
                ConnectDuelSocketIfNeeded(cmd);
                return;
            }
            _activeRoomCode = "";
            RefreshFriendRoomUi();
            if (friendRoomStatusText != null)
                friendRoomStatusText.text = "Offline — reconnect to Cloud to create a verified live room code!";
        }

        private void HandleRoomDeepLinkActivated(string roomCode)
        {
            if (string.IsNullOrWhiteSpace(roomCode)) return;
            OpenFriendRoomFromDeepLink(roomCode);
            if (_aws != null && _aws.IsOnlineConnected && !string.IsNullOrEmpty(_aws.AccessToken))
            {
                _pendingDeepLinkRoomCode = "";
                AutoJoinDeepLinkRoom(roomCode);
            }
        }

        private void OpenFriendRoomFromDeepLink(string roomCode)
        {
            string norm = NormalizeRoomCode(roomCode);
            if (string.IsNullOrEmpty(norm)) return;
            // Cleanly teardown any active match or waiting room before handling a warm deep-link switch
            if (_matchRunning && _isAuthoritativeWsMatch && _ws != null && _ws.IsConnected && !string.IsNullOrEmpty(_activeWsRoomId))
            {
                _ws.SendJson(JsonUtility.ToJson(new WsForfeitCmd { roomId = _activeWsRoomId }));
            }
            _matchRunning = false;
            _isAuthoritativeWsMatch = false;
            if (_isHostingWaitingRoom) CancelHostingWaitingRoomIfAny();
            StopAllMatchCoroutines();
            SetGameplayAdState(false);

            _pendingDeepLinkRoomCode = norm;
            _activeRoomCode = norm;
            HideAllScreens();
            SetActiveSafe(friendRoomScreen, true);
            _ua?.SetScreenContext("09_Friend_Room_Lobby", activeGameplay: false);
            if (roomJoinCodeInput != null) roomJoinCodeInput.text = norm;
            RefreshFriendRoomUi();
            if (friendRoomStatusText != null)
                friendRoomStatusText.text = $"DEEP LINK INVITE {norm} — CONNECTING TO LIVE ROOM...";
            Debug.Log($"[InkClash DeepLink] Opened 09_Friend_Room_Lobby with pre-filled room code {norm}");
        }

        private void AutoJoinDeepLinkRoom(string roomCode)
        {
            string norm = NormalizeRoomCode(roomCode);
            if (string.IsNullOrEmpty(norm)) return;
            if (roomJoinCodeInput != null) roomJoinCodeInput.text = norm;
            _activeRoomCode = norm;
            Debug.Log($"[InkClash DeepLink] Auto-joining live room {norm} via AWS WebSocket...");
            JoinFriendRoomByCodeOnAws(isDeepLink: true);
        }

        private void JoinFriendRoomByCodeOnAws(bool isDeepLink = false)
        {
            string raw = roomJoinCodeInput != null ? roomJoinCodeInput.text : _activeRoomCode;
            string code = NormalizeRoomCode(raw);
            if (string.IsNullOrEmpty(code))
            {
                NonogramSoundStudio.Instance?.PlayMistakeKnock();
                if (friendRoomStatusText != null) friendRoomStatusText.text = "Enter a valid friend room code (e.g. INK-48K9)!";
                return;
            }

            NonogramSoundStudio.Instance?.PlayBrandChime();
            if (_aws != null && _aws.IsOnlineConnected && !string.IsNullOrEmpty(_aws.AccessToken) && _ws != null)
            {
                _activeRoomCode = code;
                _waitingForMatchFound = true;
                if (friendRoomStatusText != null) friendRoomStatusText.text = $"Joining Live Room {code} on AWS...";
                _ua?.TrackRoomCodeJoined(isDeepLink ? "deep_link" : "manual");
                if (_save != null)
                {
                    _save.hasJoinedFriendRoom = true;
                    _ua?.UpdateSkAdNetwork4(_totalWins, _playerLevel, _save.sentD1Return, _save.hasSharedStoryCard, _save.hasJoinedFriendRoom);
                    SaveLocalPersistentState();
                }
                string cmd = JsonUtility.ToJson(new WsJoinRoomCmd { code = code });
                ConnectDuelSocketIfNeeded(cmd);
                return;
            }

            if (friendRoomStatusText != null)
                friendRoomStatusText.text = "Offline — reconnect to AWS Cloud to join a live friend's room!";
        }

        private void StartFriendGhostPracticeRace(int boardSize)
        {
            NonogramSoundStudio.Instance?.PlayBrandChime();
            StopAllMatchCoroutines();
            _lastMatchBoardSize = boardSize;
            _isDuelMode = true;
            SetGameplayAdState(true);

            if (_aws != null && _aws.IsOnlineConnected && !string.IsNullOrEmpty(_aws.AccessToken) && _ws != null)
            {
                _waitingForMatchFound = true;
                HideAllScreens();
                SetActiveSafe(duelClashOverlay, true);
                if (vsCrestBadge != null)
                {
                    vsCrestBadge.gameObject.SetActive(true);
                    vsCrestBadge.SetAsLastSibling();
                    vsCrestBadge.localScale = Vector3.one * 0.72f;
                }
                if (clashTitleText != null) clashTitleText.text = "STARTING VERIFIED SPEED GHOST...";
                string cmd = JsonUtility.ToJson(new WsGhostFallbackCmd { boardSize = boardSize <= 5 ? 5 : 10 });
                ConnectDuelSocketIfNeeded(cmd);
                return;
            }

            LaunchOfflineGhostFallback(boardSize);
        }

        public static string NormalizeRoomCode(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "";
            string clean = input.Trim().ToUpperInvariant().Replace(" ", "");
            if (clean.Length == 4 && !clean.StartsWith("INK-", StringComparison.Ordinal))
            {
                clean = "INK-" + clean;
            }
            return clean.Length >= 4 ? clean : "";
        }

        public void StartSagaNodeLevel(int levelNumber)
        {
            Debug.Log($"[InkClash] Starting Offline Saga World Level {levelNumber}");
            StopAllMatchCoroutines();
            _activeSagaLevel = levelNumber;
            _isDuelMode = false;
            _isAuthoritativeWsMatch = false;
            _activeWsRoomId = "";
            _activeOpponentType = "saga";
            SetGameplayAdState(true);
            HideAllScreens();
            var puzzle = NonogramSolver.GenerateKyotoSagaLevel(levelNumber);
            BeginBoardPlay(puzzle, isDuel: false);
        }

        public void ToggleInkCrossTool()
        {
            _stampInkMode = !_stampInkMode;
            Debug.Log($"[InkClash] Tool toggled -> {(_stampInkMode ? "INK STAMP" : "CROSS X")}");
            NonogramSoundStudio.Instance?.PlayUiPop(_stampInkMode ? 1.05f : 0.88f);
            if (modeIndicatorText != null) modeIndicatorText.text = _stampInkMode ? "INK STAMP" : "CROSS X";
            if (toolToggleIcon != null)
                toolToggleIcon.sprite = Resources.Load<Sprite>(_stampInkMode ? "Art/Icons/icon_stamp_brush" : "Art/Icons/icon_cross_mark");
        }

        public void Cycle3DTileSkin()
        {
            int idx = Array.IndexOf(TileSkinIds, _activeTileSkin);
            _activeTileSkin = TileSkinIds[(idx + 1) % TileSkinIds.Length];
            Debug.Log($"[InkClash] 3D Tile Skin -> {_activeTileSkin}");
            NonogramSoundStudio.Instance?.PlayUiPop(1.18f);
            Sprite sp = LoadTileSprite(_activeTileSkin);
            for (int i = 0; i < _cellViews.Count && i < _board.Length; i++)
            {
                _cellViews[i].ApplyVisual(_board[i], sp, animatePop: false);
            }
            SaveLocalPersistentState();
        }

        public void UseSmartHintCrystal()
        {
            if (!_matchRunning || _activePuzzle == null) return;
            bool usingFreeSpecialtyHint = !_isDuelMode && _specialtyBonusHintsLeft > 0;
            if (!usingFreeSpecialtyHint && _hintsOwned <= 0)
            {
                NonogramSoundStudio.Instance?.PlayMistakeKnock();
                boardSidekickActor?.Speak("Out of Hint Crystals! Claim Daily Gift!", null, 2.0f);
                return;
            }

            if (NonogramSolver.TryDeduceNextHintCell(_activePuzzle, _board, out int hr, out int hc))
            {
                if (usingFreeSpecialtyHint)
                {
                    _specialtyBonusHintsLeft--;
                    UpdateHintButtonLabel();
                    boardSidekickActor?.Speak("Character Specialty Free Hint!", null, 1.8f);
                }
                else
                {
                    _hintsOwned--;
                    UpdateHintButtonLabel();
                    SaveLocalPersistentState();
                    Debug.Log($"[InkClash] Smart Hint Crystal deduced ({hr},{hc}), remaining={_hintsOwned}");

                    if (_aws != null && _aws.IsOnlineConnected && !string.IsNullOrEmpty(_aws.AccessToken))
                    {
                        string matchRef = _isAuthoritativeWsMatch && !string.IsNullOrEmpty(_activeWsRoomId)
                            ? _activeWsRoomId
                            : (_activePuzzle.PuzzleId ?? "local");
                        string idemKey = $"h-{matchRef.Substring(0, Math.Min(24, matchRef.Length))}-{hr}x{hc}-{Guid.NewGuid().ToString("N").Substring(0, 12)}";
                        _pendingHintConsumes++;
                        _aws.ConsumeHint(idemKey, matchRef, (ok, srv, err) =>
                        {
                            _pendingHintConsumes = Math.Max(0, _pendingHintConsumes - 1);
                            if (ok && srv != null)
                            {
                                _hintsOwned = _pendingHintConsumes == 0
                                    ? Math.Max(0, srv.hintsRemaining)
                                    : Math.Min(_hintsOwned, Math.Max(0, srv.hintsRemaining));
                                UpdateHintButtonLabel();
                                SaveLocalPersistentState();
                                Debug.Log($"[InkClash] AWS Authoritative Hint Consumed (remaining={_hintsOwned}, applied={srv.applied})");
                            }
                            else
                            {
                                Debug.LogWarning($"[InkClash] AWS Hint consume reconcile: {err}");
                                if (_pendingHintConsumes == 0) SyncProfileFromAws();
                            }
                        });
                    }
                }

                HandleCellInteract(hr, hc, isDrag: false, forceFill: true);
            }
        }

        private void UpdateHintButtonLabel()
        {
            if (hintButtonText != null)
            {
                hintButtonText.text = (!_isDuelMode && _specialtyBonusHintsLeft > 0)
                    ? $"HINT ({_hintsOwned}+{_specialtyBonusHintsLeft})"
                    : $"HINT ({_hintsOwned})";
            }
        }

        private void SendBattleEmote(string emoteId, string emoteText)
        {
            NonogramSoundStudio.Instance?.PlayEmotePop();
            var ch = _roster.GetEquipped();
            boardSidekickActor?.PlayJumpCelebrate(46f, playSound: false);
            boardSidekickActor?.Speak(emoteText, ch.voiceCue, 2.0f);
            if (_isAuthoritativeWsMatch && _ws != null && _ws.IsConnected && !string.IsNullOrEmpty(_activeWsRoomId))
            {
                _ws.SendJson(JsonUtility.ToJson(new WsEmoteCmd { roomId = _activeWsRoomId, emoteId = emoteId }));
            }
            Debug.Log($"[InkClash] Battle Emote sent -> {emoteId} ({emoteText})");
        }

        public void OpenReadyWinChest()
        {
            if (string.IsNullOrEmpty(_readyChestType))
            {
                ShowLobbyToast("Win a 1v1 Duel to earn your next Win Chest!");
                NonogramSoundStudio.Instance?.PlayMistakeKnock();
                return;
            }
            string chestType = _readyChestType;
            int winNum = _readyChestWinNumber;
            _readyChestType = "";
            _readyChestWinNumber = 0;
            _chests?.OpenChest(0, instantViaRewardedAd: true);

            NonogramSoundStudio.Instance?.PlayChestRattle();
            if (_aws != null && _aws.IsOnlineConnected && !string.IsNullOrEmpty(_aws.AccessToken))
            {
                _aws.ClaimWinChest(chestType, winNum, (ok, srv, err) =>
                {
                    if (ok && srv != null)
                    {
                        if (chestType == "welcome") _welcomeChestClaimed = true;
                        else _claimedWinChests = Math.Max(_claimedWinChests, winNum);
                        _coins = Math.Max(0, srv.coinsBalance);
                        _playerLevel = Math.Max(1, srv.playerLevel);
                        _playerXp = Math.Max(0, srv.playerXp);
                        SyncChestDockState();
                        SaveLocalPersistentState();
                        StartCoroutine(PlayChestOpenCelebration(srv.rarity ?? chestType, srv.coinsAwarded, srv.xpAwarded));
                        Debug.Log($"[InkClash] Claimed {srv.rarity} Chest via AWS (+{srv.coinsAwarded} coins, +{srv.xpAwarded} XP, LV {_playerLevel})");
                    }
                    else
                    {
                        NonogramSoundStudio.Instance?.PlayMistakeKnock();
                        ShowLobbyToast(string.IsNullOrEmpty(err) ? "Chest already claimed." : err);
                        SyncProfileFromAws();
                    }
                });
                return;
            }

            // Offline fallback matching exact server chest spec
            int offlineCoins = chestType == "welcome" ? 120 : (winNum % 12 == 0 ? 380 : winNum % 6 == 0 ? 220 : winNum % 3 == 0 ? 135 : 75);
            int offlineXp = chestType == "welcome" ? 80 : (winNum % 12 == 0 ? 140 : winNum % 6 == 0 ? 110 : winNum % 3 == 0 ? 80 : 50);
            string offlineRarity = chestType == "welcome" ? "welcome" : (winNum % 12 == 0 ? "emperor" : winNum % 6 == 0 ? "gold" : winNum % 3 == 0 ? "silver" : "bronze");
            if (chestType == "welcome") _welcomeChestClaimed = true;
            else _claimedWinChests = Math.Max(_claimedWinChests, winNum);
            _coins += offlineCoins;
            _playerXp += offlineXp;
            CheckLevelUp();
            SyncChestDockState();
            SaveLocalPersistentState();
            StartCoroutine(PlayChestOpenCelebration(offlineRarity, offlineCoins, offlineXp));
        }

        private IEnumerator PlayChestOpenCelebration(string rarity, int coinsAwarded, int xpAwarded)
        {
            yield return new WaitForSecondsRealtime(0.28f);
            NonogramSoundStudio.Instance?.PlayChestBurst();
            PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(48);
            lobbyHeroActor?.PlayJumpCelebrate(76f, playSound: true);
            lobbyHeroActor?.Speak($"+{coinsAwarded} Coins! Awesome!", _roster.GetEquipped().voiceCue, 2.6f);
            ShowLobbyToast($"{rarity.ToUpper()} CHEST OPENED: +{coinsAwarded} Earned Coins & +{xpAwarded} XP!");
            RefreshLobbyHud();
            RefreshProfileModalUi();
        }

        private void ClaimDailyReward(bool doubled)
        {
            var res = _daily.ClaimToday(DateTime.UtcNow, doubled);
            if (!res.Claimed)
            {
                NonogramSoundStudio.Instance?.PlayMistakeKnock();
                if (dailyStatusText != null) dailyStatusText.text = res.Message;
                return;
            }
            _coins += res.CoinsAwarded;
            _hintsOwned += res.HintsAwarded;
            SaveLocalPersistentState();

            _ua?.TrackDailyClaimed(res.DayClaimed, doubled);
            _pushDeepLink?.ScheduleOptInDailyStreakReminder((res.DayClaimed % 7) + 1, _aws != null ? _aws.PlayerDisplayName : "Master");

            NonogramSoundStudio.Instance?.PlayDailyClaim();
            PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(44);
            if (dailyStatusText != null) dailyStatusText.text = res.Message + (doubled ? " (2x BONUS!)" : "");
            BuildDailyRewardCards();
            RefreshLobbyHud();
            Debug.Log($"[InkClash] Daily Reward claimed: {res.Message}");

            if (_aws != null && _aws.IsOnlineConnected && !string.IsNullOrEmpty(_aws.AccessToken))
            {
                _aws.ClaimDailyReward(doubled, (ok, srv, msg) =>
                {
                    if (ok && srv != null)
                    {
                        _coins = Math.Max(0, srv.coinsBalance);
                        _hintsOwned = Math.Max(0, srv.hintsBalance);
                        SaveLocalPersistentState();
                        RefreshLobbyHud();
                        if (dailyStatusText != null)
                            dailyStatusText.text = $"Day {srv.dayClaimed} Claimed & Verified on AWS (+{srv.coinsAwarded} Coins)!";
                    }
                    else
                    {
                        if (dailyStatusText != null && !string.IsNullOrEmpty(msg)) dailyStatusText.text = msg;
                        SyncProfileFromAws();
                    }
                });
            }
        }

        private void CopyFriendRoomInviteLink()
        {
            if (string.IsNullOrEmpty(_activeRoomCode))
            {
                NonogramSoundStudio.Instance?.PlayMistakeKnock();
                if (friendRoomStatusText != null) friendRoomStatusText.text = "Tap CREATE LIVE ROOM first to generate a live room code!";
                return;
            }
            string link = $"Join my InkClash Live First-to-Solve Duel! Room Code: {_activeRoomCode} -> https://play.inkclash.app/r/{_activeRoomCode}";
#if UNITY_WEBGL && !UNITY_EDITOR
            InkClashCopyText(link);
#else
            GUIUtility.systemCopyBuffer = link;
#endif
            NonogramSoundStudio.Instance?.PlayBrandChime();
            if (friendRoomStatusText != null) friendRoomStatusText.text = $"Copied invite link for {_activeRoomCode} — share on WhatsApp/Snapchat!";
        }

        private void ToggleFriendRoomBoardSize()
        {
            _friendRoomBoardSize = _friendRoomBoardSize == 5 ? 10 : 5;
            NonogramSoundStudio.Instance?.PlayUiPop(1.05f);
            RefreshFriendRoomUi();
            if (_isHostingWaitingRoom && !string.IsNullOrEmpty(_activeWsRoomId) && _ws != null && _ws.IsConnected)
            {
                _ws.SendJson(JsonUtility.ToJson(new WsUpdateRoomBoardCmd { roomId = _activeWsRoomId, boardSize = _friendRoomBoardSize }));
                if (friendRoomStatusText != null)
                    friendRoomStatusText.text = $"Syncing Room {_activeRoomCode} to {_friendRoomBoardSize}x{_friendRoomBoardSize} on server...";
            }
        }

        private void LinkSocialAccount(string provider)
        {
            NonogramSoundStudio.Instance?.PlayBrandChime();
            if (_aws == null) return;
            if (_nativeAuth == null) _nativeAuth = NativeAuthProviderFactory.CreateDefault();

            Action<bool, string> cb = (ok, msg) =>
            {
                if (profileStatusText != null) profileStatusText.text = msg;
                if (ok)
                {
                    SaveLocalPersistentState();
                    // Force WebSocket reconnect with newly issued Google/Apple/Facebook/Snapchat JWT + userId!
                    ConnectDuelSocketIfNeeded(forceReconnect: true);
                    SyncProfileFromAws();
                }
                RefreshLobbyHud();
                RefreshProfileModalUi();
            };

            Action<NativeAuthTokenResult> onNativeToken = tokenRes =>
            {
                if (!tokenRes.Success || string.IsNullOrEmpty(tokenRes.IdToken))
                {
                    if (profileStatusText != null)
                        profileStatusText.text = string.IsNullOrEmpty(tokenRes.ErrorMessage)
                            ? $"{provider.ToUpper()} sign-in requires a native store build."
                            : tokenRes.ErrorMessage;
                    return;
                }

                string targetName = string.IsNullOrWhiteSpace(tokenRes.DisplayName) ? "Emperor Pro" : tokenRes.DisplayName;
                if (provider == "google") _aws.SignInWithGoogleMockOrToken(tokenRes.IdToken, targetName, cb);
                else if (provider == "apple") _aws.SignInWithAppleMockOrToken(tokenRes.IdToken, targetName, cb);
                else if (provider == "facebook") _aws.SignInWithFacebookToken(tokenRes.IdToken, targetName, cb);
                else _aws.SignInWithSnapchatToken(tokenRes.IdToken, targetName, cb);
            };

            if (provider == "google") _nativeAuth.RequestGoogleIdToken(_save.deviceId, "Emperor Pro", onNativeToken);
            else if (provider == "apple") _nativeAuth.RequestAppleIdToken(_save.deviceId, "Emperor Pro", onNativeToken);
            else if (provider == "facebook") _nativeAuth.RequestFacebookIdToken(_save.deviceId, "Emperor Pro", onNativeToken);
            else _nativeAuth.RequestSnapchatAuthToken(_save.deviceId, "Emperor Pro", onNativeToken);
        }

        private void ApplyAudioSettingsToStudio()
        {
            NonogramSoundStudio.Instance?.ApplyAudioSettings(_masterVolume, _sfxVolume, _voiceVolume, _musicVolume, _audioMuted);
            RefreshAudioSettingsUi();
        }

        private void ToggleAudioMute()
        {
            _audioMuted = !_audioMuted;
            ApplyAudioSettingsToStudio();
            SaveLocalPersistentState();
            if (!_audioMuted) NonogramSoundStudio.Instance?.PlayUiPop(1.08f);
            if (profileStatusText != null)
                profileStatusText.text = _audioMuted ? "Studio Audio Muted (Saved)." : $"Studio Audio Active ({Mathf.RoundToInt(_masterVolume * 100f)}%).";
        }

        private void CycleMasterVolume()
        {
            _audioMuted = false;
            if (_masterVolume >= 0.90f) _masterVolume = 0.70f;
            else if (_masterVolume >= 0.65f) _masterVolume = 0.45f;
            else if (_masterVolume >= 0.40f) _masterVolume = 0.25f;
            else _masterVolume = 1.00f;

            ApplyAudioSettingsToStudio();
            SaveLocalPersistentState();
            NonogramSoundStudio.Instance?.PlayUiPop(1.0f + _masterVolume * 0.15f);
            if (profileStatusText != null)
                profileStatusText.text = $"SFX & Master Volume set to {Mathf.RoundToInt(_masterVolume * 100f)}%.";
        }

        private void CycleMusicVolume()
        {
            _audioMuted = false;
            if (_musicVolume >= 0.65f) _musicVolume = 0.42f;
            else if (_musicVolume >= 0.35f) _musicVolume = 0.20f;
            else if (_musicVolume > 0.05f) _musicVolume = 0.0f;
            else _musicVolume = 0.70f;

            ApplyAudioSettingsToStudio();
            SaveLocalPersistentState();
            NonogramSoundStudio.Instance?.PlayUiPop(1.06f);
            if (profileStatusText != null)
                profileStatusText.text = _musicVolume <= 0.01f ? "Background Music Muted (SFX still active)." : $"Background Music set to {Mathf.RoundToInt(_musicVolume * 100f)}%.";
        }

        private void RefreshAudioSettingsUi()
        {
            if (audioMuteButtonText != null) audioMuteButtonText.text = _audioMuted ? "SOUND: OFF" : "SOUND: ON";
            if (audioVolumeButtonText != null) audioVolumeButtonText.text = $"SFX: {Mathf.RoundToInt(_masterVolume * 100f)}%";
            if (musicVolumeButtonText != null) musicVolumeButtonText.text = _musicVolume <= 0.01f ? "MUSIC: OFF" : $"MUSIC: {Mathf.RoundToInt(_musicVolume * 100f)}%";
        }

        private void PlaySignatureBrandChimeDemo()
        {
            NonogramSoundStudio.Instance?.PlayBrandChime();
            PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(22);
            if (profileStatusText != null) profileStatusText.text = "Played Signature InkClash Brand Sonic Chime!";
        }

        private void TriggerViralScoreShare()
        {
            var ch = _roster.GetEquipped();
            var bsi = _lastMatchBsi.BsiScore > 0
                ? _lastMatchBsi
                : BrainSpeedCalculator.EvaluateMatch(
                    _activePuzzle != null ? _activePuzzle.Size : 5,
                    _activePuzzle != null ? _activePuzzle.DifficultyScore : 35,
                    Mathf.Max(5f, _matchElapsedSec),
                    _matchMistakes,
                    _activePuzzle != null ? _activePuzzle.TotalInkCells : 16,
                    _matchCrossClears);
            float solveSec = _lastMatchSolveSec > 0.1f ? _lastMatchSolveSec : Mathf.Max(5f, _matchElapsedSec);

            string pName = _aws != null ? _aws.PlayerDisplayName : "Emperor Pro";
            string title = _activePuzzle != null ? _activePuzzle.Title : "Kyoto Lantern";
            string accent = _activePuzzle != null ? _activePuzzle.RevealAccentHex : "#2563EB";
            _shareRenderer?.BuildAndTriggerShare(
                pName,
                ch.name,
                _elo,
                bsi,
                solveSec,
                title,
                _activeRoomCode,
                _board,
                _activePuzzle != null ? _activePuzzle.Size : 5,
                accent,
                ch.id);

            _ua?.TrackShareCardClicked(bsi.BsiScore, bsi.GlobalTopPercent);
            if (_save != null)
            {
                _save.hasSharedStoryCard = true;
                _ua?.UpdateSkAdNetwork4(_totalWins, _playerLevel, _save.sentD1Return, _save.hasSharedStoryCard, _save.hasJoinedFriendRoom);
                SaveLocalPersistentState();
            }

            string displayCode = string.IsNullOrWhiteSpace(_activeRoomCode) ? "INK-48K9" : _activeRoomCode.Trim().ToUpperInvariant();
            if (victoryShareFeedbackText != null)
                victoryShareFeedbackText.text = $"EXPORTED 1080x1920 STORY CARD + COPIED! Top {bsi.GlobalTopPercent:F1}% · Room {displayCode}";
        }

        // =========================================================================
        // 02. FIXED FULL-BLEED CENTERED BOTH-WAY COUNTER-SCROLLING VS CLASH STAGE!
        // =========================================================================
        private IEnumerator RunBothWayClashThenStartAuthoritativeBoard(NonogramPuzzleData puzzle, bool isFriendRace)
        {
            HideAllScreens();
            SetActiveSafe(duelClashOverlay, true);

            int seedHash = (puzzle.PuzzleId ?? "inkclash").GetHashCode();
            var leftSeq = BuildPaddedReelSequence(_roster.EquippedCharacterId, seedHash, out int leftTargetIdx);
            var rightSeq = BuildPaddedReelSequence(_activeRivalCharId, seedHash + 77, out int rightTargetIdx);

            const float cardStride = 315f;
            PopulateCenteredReelTrack(leftReelTrack, leftSeq, cardStride, isPlayerSide: true);
            PopulateCenteredReelTrack(rightReelTrack, rightSeq, cardStride, isPlayerSide: false);

            float leftStartY = (leftTargetIdx + 6) * cardStride;
            float leftEndY = leftTargetIdx * cardStride;
            float rightStartY = (rightTargetIdx - 6) * cardStride;
            float rightEndY = rightTargetIdx * cardStride;

            bool isLiveHuman = _activeOpponentType == "live_human";
            if (clashTitleText != null) clashTitleText.text = isFriendRace ? $"ROOM {_activeRoomCode} LIVE RACE" : isLiveHuman ? "LIVE HUMAN DUEL LOCKED!" : "VERIFIED SPEED GHOST";
            if (clashSubTitleText != null) clashSubTitleText.text = isLiveHuman ? "REAL-TIME AWS MATCH · FIRST TO SOLVE WINS!" : "RECORDED SPEED GHOST RUN · BEAT THE CLOCK!";
            if (vsCrestBadge != null)
            {
                vsCrestBadge.gameObject.SetActive(true);
                vsCrestBadge.SetAsLastSibling();
                vsCrestBadge.localScale = Vector3.one * 0.68f;
            }
            NonogramSoundStudio.Instance?.PlayCue("sfx_reel_whoosh", 1.0f, 0.9f);

            const float leftDur = 1.25f;
            const float rightDur = 1.85f;
            float elapsed = 0f;
            bool leftLocked = false;
            int lastTick = -1;

            while (elapsed < rightDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float tL = Mathf.Clamp01(elapsed / leftDur);
                float tR = Mathf.Clamp01(elapsed / rightDur);

                float eL = DualReelMatchmakingAnimator.EvaluateReelEasing(tL);
                float eR = DualReelMatchmakingAnimator.EvaluateReelEasing(tR);

                if (leftReelTrack != null) leftReelTrack.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(leftStartY, leftEndY, eL));
                if (rightReelTrack != null) rightReelTrack.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(rightStartY, rightEndY, eR));
                if (vsCrestBadge != null)
                {
                    float pulse = 0.68f + Mathf.Sin(elapsed * 9f) * 0.04f;
                    vsCrestBadge.localScale = Vector3.one * pulse;
                }

                int tick = Mathf.FloorToInt(eR * 12f);
                if (tick > lastTick && tick < 12)
                {
                    lastTick = tick;
                    NonogramSoundStudio.Instance?.PlayCue("sfx_reel_tick", Mathf.Lerp(0.90f, 1.30f, tR), 0.72f);
                }
                if (!leftLocked && tL >= 1f)
                {
                    leftLocked = true;
                    NonogramSoundStudio.Instance?.PlayCue("sfx_reel_lock_left", 1.0f, 0.95f);
                }
                yield return null;
            }

            if (leftReelTrack != null) leftReelTrack.anchoredPosition = new Vector2(0f, leftEndY);
            if (rightReelTrack != null) rightReelTrack.anchoredPosition = new Vector2(0f, rightEndY);
            if (vsCrestBadge != null)
            {
                vsCrestBadge.gameObject.SetActive(true);
                vsCrestBadge.SetAsLastSibling();
                vsCrestBadge.localScale = Vector3.one * 0.88f;
            }

            NonogramSoundStudio.Instance?.PlayCue("sfx_reel_slam_right", 1.0f, 1.0f);
            var myCh = _roster.GetEquipped();
            var rivalCh = _roster.GetById(_activeRivalCharId);
            if (clashTitleText != null) clashTitleText.text = $"{myCh.name.ToUpper()}  VS  {rivalCh.name.ToUpper()}";
            if (clashSubTitleText != null) clashSubTitleText.text = $"\"{myCh.tauntLine}\"  ·  FIRST TO SOLVE WINS!";
            NonogramSoundStudio.Instance?.PlayVoiceBark(myCh.voiceCue);

            yield return new WaitForSecondsRealtime(0.08f);
            NonogramSoundStudio.Instance?.PlayCue("sfx_vs_clash_gong", 1.0f, 1.0f);
            PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(42);

            float shake = 0f;
            while (shake < 0.34f)
            {
                shake += Time.unscaledDeltaTime;
                float decay = 1f - shake / 0.34f;
                if (vsCrestBadge != null)
                {
                    vsCrestBadge.SetAsLastSibling();
                    float pop = Mathf.LerpUnclamped(0.88f, 1.05f, StudioEase.OutBack(Mathf.Min(1f, shake / 0.22f)));
                    vsCrestBadge.localScale = Vector3.one * pop;
                }
                if (clashShakeRoot != null)
                {
                    clashShakeRoot.anchoredPosition = new Vector2(Mathf.Sin(shake * 90f) * 14f * decay, Mathf.Cos(shake * 74f) * 14f * decay);
                }
                yield return null;
            }
            if (clashShakeRoot != null) clashShakeRoot.anchoredPosition = Vector2.zero;
            if (vsCrestBadge != null)
            {
                vsCrestBadge.SetAsLastSibling();
                vsCrestBadge.localScale = Vector3.one;
            }

            yield return new WaitForSecondsRealtime(0.85f);
            NonogramSoundStudio.Instance?.PlayCue("sfx_countdown_go", 1.0f, 1.0f);
            SetActiveSafe(duelClashOverlay, false);

            BeginBoardPlay(puzzle, isDuel: true);
        }

        public static List<string> BuildUniqueReelSequence(IReadOnlyList<InkMasterCharacter> roster, string targetCharId, int seed, int slotCount, out int targetIndex)
        {
            targetIndex = Math.Clamp(slotCount / 2, 0, Math.Max(0, slotCount - 1));
            var pool = new List<string>(roster != null ? roster.Count : 0);
            if (roster != null)
            {
                for (int i = 0; i < roster.Count; i++)
                {
                    if (roster[i] != null && roster[i].id != targetCharId) pool.Add(roster[i].id);
                }
            }

            // Fisher-Yates shuffle guarantees zero duplicate characters visible on a reel
            var rng = new System.Random(seed);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                string tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }

            var list = new List<string>(slotCount);
            int cursor = 0;
            for (int i = 0; i < slotCount; i++)
            {
                if (i == targetIndex)
                {
                    list.Add(targetCharId);
                }
                else if (pool.Count > 0)
                {
                    list.Add(pool[cursor % pool.Count]);
                    cursor++;
                }
                else
                {
                    list.Add(targetCharId);
                }
            }
            return list;
        }

        private List<string> BuildPaddedReelSequence(string targetCharId, int seed, out int targetIndex)
        {
            return BuildUniqueReelSequence(_roster.Roster, targetCharId, seed, 15, out targetIndex);
        }

        private void PopulateCenteredReelTrack(RectTransform track, List<string> charIds, float stride, bool isPlayerSide)
        {
            if (track == null) return;
            ClearChildren(track);

            Color sideColor = isPlayerSide ? new Color(0.15f, 0.39f, 0.92f) : new Color(0.95f, 0.25f, 0.37f);
            for (int i = 0; i < charIds.Count; i++)
            {
                var ch = _roster.GetById(charIds[i]);
                Color charAccent = ParseHex(ch.inkColorHex, sideColor);
                // Blend side identity (Cobalt for You, Coral for Live Challenger) so mirror matches remain visually distinct
                Color accent = Color.Lerp(charAccent, sideColor, i == 7 ? 0.72f : 0.35f);

                var card = new GameObject($"ReelCard_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface));
                card.transform.SetParent(track, false);
                var rt = card.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(410f, 290f);
                rt.anchoredPosition = new Vector2(0f, -i * stride);

                var surf = card.GetComponent<StudioCardSurface>();
                surf.topColor = Color.Lerp(new Color(0.12f, 0.17f, 0.28f, 0.96f), accent, 0.30f);
                surf.bottomColor = new Color(0.06f, 0.09f, 0.16f, 0.98f);
                surf.borderColor = new Color(accent.r, accent.g, accent.b, i == 7 ? 0.96f : 0.85f);
                surf.cornerRadius = 0.13f;
                surf.borderWidth = i == 7 ? 0.018f : 0.014f;
                surf.specular = 0.18f;
                surf.ApplyMaterial();

                var pGo = new GameObject("CutoutPortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                pGo.transform.SetParent(card.transform, false);
                var prt = pGo.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.12f, 0.24f);
                prt.anchorMax = new Vector2(0.88f, 0.96f);
                prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                var pImg = pGo.GetComponent<Image>();
                pImg.sprite = LoadCharacterSprite(ch.id);
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;

                var nameTxt = CreateTmpText(rt, "Name", ch.name.ToUpper(), 30, _fontDisplay, Color.white, TextAlignmentOptions.Center);
                nameTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.24f);
                nameTxt.rectTransform.offsetMin = Vector2.zero; nameTxt.rectTransform.offsetMax = Vector2.zero;

                var rarTxt = CreateTmpText(rt, "Rarity", $"{ch.rarity.ToUpper()} · LV {ch.requiredPlayerLevel}", 18, _fontMono, new Color(0.98f, 0.80f, 0.24f), TextAlignmentOptions.Center);
                rarTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.01f);
                rarTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.10f);
                rarTxt.rectTransform.offsetMin = Vector2.zero; rarTxt.rectTransform.offsetMax = Vector2.zero;
            }
        }

        // =========================================================================
        // 03. LIVE 1v1 & CURATED PIXEL-ART SAGA BOARD
        // =========================================================================
        private void BeginBoardPlay(NonogramPuzzleData puzzle, bool isDuel)
        {
            _activePuzzle = puzzle;
            _board = new CellMark[puzzle.Size * puzzle.Size];
            _clearedRows.Clear();
            _clearedCols.Clear();
            _scoredCrossCells.Clear();
            _playerProgressPct = 0;
            _rivalProgressPct = 0;
            _playerScore = 0;
            _comboCount = 0;
            _matchMistakes = 0;
            _matchCrossClears = 0;
            _matchElapsedSec = 0f;
            _matchTimeLeft = puzzle.Size <= 5 ? 75f : 120f;
            _matchRunning = true;
            _specialtyMistakeShieldsLeft = 0;
            _specialtyBonusHintsLeft = 0;

            SetActiveSafe(gameplayScreen, true);
            SetActiveSafe(victoryOverlay, false);
            SetGameplayAdState(true);
            AdaptiveMusicDirector.Instance?.TransitionTo(isDuel ? MusicMood.DuelLive : MusicMood.SagaFocus, 0.65f);
            _ua?.SetScreenContext("03_Live_1v1_Battle_Board", activeGameplay: true);

            var myCh = _roster.GetEquipped();
            if (!isDuel && myCh != null)
            {
                if (myCh.specialtyCode == "mistake_shield") _specialtyMistakeShieldsLeft = Math.Max(1, myCh.specialtyValue);
                else if (myCh.specialtyCode == "bonus_hint") _specialtyBonusHintsLeft = Math.Max(1, myCh.specialtyValue);
            }

            if (hudPlayerAvatar != null) hudPlayerAvatar.sprite = LoadCharacterSprite(myCh.id);
            if (hudRivalAvatar != null)
            {
                hudRivalAvatar.gameObject.SetActive(isDuel);
                hudRivalAvatar.sprite = LoadCharacterSprite(_activeRivalCharId);
            }
            if (hudRivalPctText != null) hudRivalPctText.gameObject.SetActive(isDuel);
            SetActiveSafe(offlineVaultBadgeRoot, !isDuel);

            if (boardSidekickActor != null)
            {
                boardSidekickActor.SetCharacterVisual(LoadCharacterSprite(myCh.id), ParseHex(myCh.inkColorHex, Color.blue), _winStreak >= 3);
                boardSidekickActor.PlayJumpCelebrate(42f, playSound: false);
                if (!isDuel && !string.IsNullOrEmpty(myCh.specialtyName))
                {
                    boardSidekickActor.Speak($"{myCh.specialtyName} Active!", myCh.voiceCue, 2.2f);
                }
            }
            if (hudDifficultyBadgeText != null)
            {
                string tier = string.IsNullOrEmpty(puzzle.DifficultyTier) ? "NOVICE" : puzzle.DifficultyTier.ToUpper();
                string oppTag = !isDuel
                    ? $"SAGA LV {_activeSagaLevel} · NO TIME LIMIT"
                    : _activeOpponentType == "live_human"
                        ? "LIVE HUMAN PVP"
                        : _activeOpponentType == "verified_ghost"
                            ? "VERIFIED SPEED GHOST"
                            : "OFFLINE SPEED GHOST";
                hudDifficultyBadgeText.text = $"{puzzle.Title.ToUpper()} · {tier} · {oppTag}";
            }
            if (modeIndicatorText != null) modeIndicatorText.text = _stampInkMode ? "INK STAMP" : "CROSS X";
            UpdateHintButtonLabel();
            if (toolToggleIcon != null) toolToggleIcon.sprite = Resources.Load<Sprite>(_stampInkMode ? "Art/Icons/icon_stamp_brush" : "Art/Icons/icon_cross_mark");
            NonogramGridCellView.ResetDragState();

            BuildGridUi(puzzle);
            BuildRivalMiniGrid(puzzle.Size, isDuel);
            UpdateTugOfWarUi();
            if (!isDuel) UpdateOfflineCoinVaultHud();

            // Character Specialty: Start-of-Stage Safe Ink Reveals (strictly Offline Saga only — fair play in Ranked 1v1!)
            if (!isDuel && myCh != null && myCh.specialtyCode == "start_reveal_cells" && myCh.specialtyValue > 0)
            {
                int reveals = Math.Clamp(myCh.specialtyValue, 1, 3);
                for (int k = 0; k < reveals; k++)
                {
                    if (NonogramSolver.TryDeduceNextHintCell(puzzle, _board, out int rr, out int cc))
                    {
                        HandleCellInteract(rr, cc, isDrag: false, forceFill: true);
                    }
                }
            }

            if (_rivalAiCoroutine != null) { StopCoroutine(_rivalAiCoroutine); _rivalAiCoroutine = null; }
            // Only run local offline ghost simulator when NOT in a server-authoritative WebSocket match!
            if (isDuel && !_isAuthoritativeWsMatch)
            {
                _rivalAiCoroutine = StartCoroutine(RunOfflineGhostSimulation());
            }
        }

        private OfflineVaultQuote EvaluateCurrentOfflineVault()
        {
            var myCh = _roster?.GetEquipped();
            int graceSec = (myCh != null && myCh.specialtyCode == "vault_grace_sec") ? Math.Max(0, myCh.specialtyValue) : 0;
            float decaySlow = (myCh != null && myCh.specialtyCode == "vault_decay_slow_pct") ? myCh.specialtyValue / 100f : 0f;
            float coinBonus = 0f;
            bool isBoss = _activeSagaLevel % 5 == 0;
            if (myCh != null)
            {
                if (myCh.specialtyCode == "saga_coin_bonus_pct") coinBonus += myCh.specialtyValue / 100f;
                else if (myCh.specialtyCode == "boss_coin_bonus_pct" && isBoss) coinBonus += myCh.specialtyValue / 100f;
            }
            int size = _activePuzzle != null ? _activePuzzle.Size : 5;
            return OfflineCoinVaultCalculator.Evaluate(
                _matchElapsedSec,
                size,
                _matchMistakes,
                _offlineVaultConfig,
                specialtyGraceSeconds: graceSec,
                specialtyDecaySlowdownPct: decaySlow,
                specialtyCoinBonusPct: coinBonus,
                isBossStage: isBoss);
        }

        private void UpdateOfflineCoinVaultHud()
        {
            if (offlineVaultBadgeRoot == null || !offlineVaultBadgeRoot.activeSelf) return;
            var q = EvaluateCurrentOfflineVault();
            if (offlineVaultCoinsText != null) offlineVaultCoinsText.text = $"{q.Coins} COINS";
            if (offlineVaultTierText != null)
            {
                offlineVaultTierText.text = q.IsAtFloor
                    ? "FLOOR · NO LIMIT"
                    : $"{q.Stars} STARS · DROP IN {q.SecondsUntilNextDrop}s";
            }
        }

        private void BuildRivalMiniGrid(int size, bool visible)
        {
            if (rivalMiniGridContainer == null) return;
            rivalMiniGridContainer.gameObject.SetActive(visible);
            ClearChildren(rivalMiniGridContainer);
            _rivalMiniCells.Clear();
            if (!visible) return;

            var glg = rivalMiniGridContainer.GetComponent<GridLayoutGroup>();
            if (glg != null)
            {
                glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                glg.constraintCount = size;
                float cellPx = size <= 5 ? 12f : 6f;
                glg.cellSize = new Vector2(cellPx, cellPx);
                glg.spacing = new Vector2(size <= 5 ? 2f : 1f, size <= 5 ? 2f : 1f);
            }

            Color emptyCol = new Color(0.80f, 0.85f, 0.92f, 0.85f);
            for (int i = 0; i < size * size; i++)
            {
                var dot = new GameObject($"M_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                dot.transform.SetParent(rivalMiniGridContainer, false);
                var img = dot.GetComponent<Image>();
                img.color = emptyCol;
                img.raycastTarget = false;
                _rivalMiniCells.Add(img);
            }
        }

        private void UpdateRivalMiniGrid(string bitmask)
        {
            if (string.IsNullOrEmpty(bitmask) || _rivalMiniCells.Count == 0) return;
            Color filledCol = new Color(0.94f, 0.25f, 0.37f, 1f);
            Color emptyCol = new Color(0.80f, 0.85f, 0.92f, 0.85f);
            int len = Mathf.Min(bitmask.Length, _rivalMiniCells.Count);
            for (int i = 0; i < len; i++)
            {
                _rivalMiniCells[i].color = bitmask[i] == '1' ? filledCol : emptyCol;
            }
        }

        private void BuildGridUi(NonogramPuzzleData puzzle)
        {
            ClearChildren(boardCellsContainer);
            ClearChildren(rowCluesContainer);
            ClearChildren(colCluesContainer);
            _cellViews.Clear();
            _rowClueLabels.Clear();
            _colClueLabels.Clear();

            int n = puzzle.Size;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(boardCellsContainer);
            float boardW = boardCellsContainer.rect.width > 100f ? boardCellsContainer.rect.width : 650f;
            float boardH = boardCellsContainer.rect.height > 100f ? boardCellsContainer.rect.height : 650f;
            float side = Mathf.Max(360f, Mathf.Min(boardW, boardH) - 28f);
            float spacing = n <= 5 ? 10f : n <= 10 ? 5f : 3f;
            float cellSz = Mathf.Floor((side - spacing * (n - 1)) / n);
            float used = cellSz * n + spacing * (n - 1);
            int padX = Mathf.Max(10, Mathf.FloorToInt((boardW - used) * 0.5f));
            int padY = Mathf.Max(10, Mathf.FloorToInt((boardH - used) * 0.5f));

            var gridLayout = boardCellsContainer.GetComponent<GridLayoutGroup>();
            if (gridLayout != null)
            {
                gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                gridLayout.constraintCount = n;
                gridLayout.cellSize = new Vector2(cellSz, cellSz);
                gridLayout.spacing = new Vector2(spacing, spacing);
                gridLayout.padding = new RectOffset(padX, padX, padY, padY);
                gridLayout.childAlignment = TextAnchor.MiddleCenter;
            }

            if (colCluesContainer != null)
            {
                var hlg = colCluesContainer.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null)
                {
                    hlg.padding = new RectOffset(padX, padX, 4, 4);
                    hlg.spacing = spacing;
                    hlg.childControlWidth = true;
                    hlg.childControlHeight = true;
                    hlg.childForceExpandWidth = true;
                    hlg.childForceExpandHeight = true;
                }
            }
            if (rowCluesContainer != null)
            {
                var vlg = rowCluesContainer.GetComponent<VerticalLayoutGroup>();
                if (vlg != null)
                {
                    vlg.padding = new RectOffset(2, 10, padY, padY);
                    vlg.spacing = spacing;
                    vlg.childControlWidth = true;
                    vlg.childControlHeight = true;
                    vlg.childForceExpandWidth = true;
                    vlg.childForceExpandHeight = true;
                }
            }

            Sprite tileSprite = LoadTileSprite(_activeTileSkin);
            Sprite roundedSprite = Resources.Load<Sprite>("Art/UI/RoundedCard");

            for (int r = 0; r < n; r++)
            {
                var t = CreateTmpText(rowCluesContainer, $"RowClue_{r}", string.Join(" ", puzzle.RowClues[r]), n <= 5 ? 30 : 19, _fontMono, new Color(0.08f, 0.13f, 0.24f), TextAlignmentOptions.MidlineRight);
                _rowClueLabels.Add(t);
            }
            for (int c = 0; c < n; c++)
            {
                var t = CreateTmpText(colCluesContainer, $"ColClue_{c}", string.Join("\n", puzzle.ColClues[c]), n <= 5 ? 26 : 17, _fontMono, new Color(0.08f, 0.13f, 0.24f), TextAlignmentOptions.Bottom);
                _colClueLabels.Add(t);
            }

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    var cellGo = new GameObject($"Cell_{r}_{c}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(NonogramGridCellView));
                    cellGo.transform.SetParent(boardCellsContainer, false);
                    var bg = cellGo.GetComponent<Image>();
                    bg.color = Color.white;
                    if (roundedSprite != null) { bg.sprite = roundedSprite; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 2.6f; }

                    var tileGo = new GameObject("Tile", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    tileGo.transform.SetParent(cellGo.transform, false);
                    StretchFull(tileGo.GetComponent<RectTransform>(), 3f);
                    var tileImg = tileGo.GetComponent<Image>();
                    tileImg.sprite = tileSprite;
                    tileImg.enabled = false;
                    tileImg.raycastTarget = false;

                    var xTxt = CreateTmpText(cellGo.GetComponent<RectTransform>(), "X", "X", n <= 5 ? 46 : 26, _fontDisplay, new Color(0.88f, 0.11f, 0.28f), TextAlignmentOptions.Center);
                    StretchFull(xTxt.rectTransform, 0f);
                    xTxt.enabled = false;
                    xTxt.raycastTarget = false;

                    var view = cellGo.GetComponent<NonogramGridCellView>();
                    view.Initialize(r, c, bg, tileImg, xTxt, (rr, cc, drag) => HandleCellInteract(rr, cc, drag, forceFill: false), null);
                    _cellViews.Add(view);
                }
            }
        }

        private void HandleCellInteract(int row, int col, bool isDrag, bool forceFill)
        {
            if (!_matchRunning || _activePuzzle == null) return;
            bool fill = forceFill || _stampInkMode;

            // Server-Authoritative Live PvP / Room Code Race: send move to AWS, never evaluate hidden Solution locally!
            if (_isAuthoritativeWsMatch && _ws != null && _ws.IsConnected && !string.IsNullOrEmpty(_activeWsRoomId))
            {
                _ws.SendJson(JsonUtility.ToJson(new WsCellMoveCmd
                {
                    roomId = _activeWsRoomId,
                    row = row,
                    col = col,
                    isFill = fill
                }));
                return;
            }

            var outcome = NonogramSolver.ApplyMove(_activePuzzle, _board, _clearedRows, _clearedCols, row, col, fill, _scoredCrossCells);
            if (!outcome.Accepted) return;

            ApplyMoveFeedbackVisuals(row, col, outcome.IsMistake, outcome.AppliedMark, outcome.NewlyClearedRows, outcome.NewlyClearedCols, outcome.TriggeredCrossClearInkSplash, outcome.PointsEarned, outcome.ProgressPct, outcome.CompletedBoard);
        }

        private void ApplyAuthoritativeMoveAck(WsMoveAckDto ack)
        {
            if (!_matchRunning || _activePuzzle == null || !ack.accepted) return;
            if (!string.IsNullOrEmpty(ack.boardSnapshot) && ack.boardSnapshot.Length == _board.Length)
            {
                for (int i = 0; i < _board.Length; i++)
                {
                    char ch = ack.boardSnapshot[i];
                    _board[i] = ch == '1' ? CellMark.InkFill : ch == '2' ? CellMark.CrossOut : CellMark.Blank;
                }
            }
            if (ack.clearedRowIndices != null)
            {
                foreach (int r in ack.clearedRowIndices) _clearedRows.Add(r);
            }
            if (ack.clearedColIndices != null)
            {
                foreach (int c in ack.clearedColIndices) _clearedCols.Add(c);
            }

            _playerScore = ack.totalScore;
            ApplyMoveFeedbackVisuals(
                ack.row,
                ack.col,
                ack.isMistake,
                (CellMark)ack.appliedMark,
                ack.newlyClearedRows,
                ack.newlyClearedCols,
                ack.triggeredCrossClearInkSplash,
                pointsDelta: 0, // score already set authoritatively from ack.totalScore
                ack.progressPct,
                completedBoard: false); // Wait for server MATCH_RESULT to open Victory Podium!
        }

        private void ApplyMoveFeedbackVisuals(
            int row,
            int col,
            bool isMistake,
            CellMark appliedMark,
            int newlyClearedRows,
            int newlyClearedCols,
            bool triggeredCrossSplash,
            int pointsDelta,
            int progressPct,
            bool completedBoard)
        {
            int n = _activePuzzle.Size;
            int idx = row * n + col;
            if (idx < 0 || idx >= _cellViews.Count) return;

            Sprite tileSprite = LoadTileSprite(_activeTileSkin);
            var cellView = _cellViews[idx];
            var myCh = _roster.GetEquipped();

            for (int i = 0; i < _board.Length && i < _cellViews.Count; i++)
            {
                _cellViews[i].ApplyVisual(_board[i], tileSprite, animatePop: i == idx && appliedMark == CellMark.InkFill);
            }

            if (isMistake)
            {
                if (!_isDuelMode && _specialtyMistakeShieldsLeft > 0)
                {
                    _specialtyMistakeShieldsLeft--;
                    NonogramSoundStudio.Instance?.PlayUiPop(1.2f);
                    boardSidekickActor?.Speak($"{myCh.specialtyName} Shield Saved You!", null, 1.8f);
                }
                else
                {
                    _comboCount = 0;
                    _matchMistakes++;
                    cellView.PlayMistakeFlash();
                    boardSidekickActor?.PlayHitRecoil();
                    NonogramSoundStudio.Instance?.PlayMistakeKnock();
                }
            }
            else if (appliedMark == CellMark.InkFill)
            {
                _comboCount++;
                NonogramSoundStudio.Instance?.PlayInkStampCombo(_comboCount);
                Color inkColor = ParseHex(myCh?.inkColorHex, new Color(0.145f, 0.388f, 0.922f));
                PooledUiParticleSystem.Instance?.BurstAtRect(cellView.GetComponent<RectTransform>(), inkColor, count: 10, speed: 240f, lifetime: 0.42f, sizePx: 14f);
            }
            else if (appliedMark == CellMark.CrossOut)
            {
                NonogramSoundStudio.Instance?.PlayCrossBamboo();
            }

            if (newlyClearedRows > 0 || newlyClearedCols > 0)
            {
                NonogramSoundStudio.Instance?.PlayLineChime(newlyClearedRows + newlyClearedCols);
                boardSidekickActor?.PlayJumpCelebrate(56f, playSound: false);
                for (int r = 0; r < n; r++)
                    if (_clearedRows.Contains(r) && r < _rowClueLabels.Count) _rowClueLabels[r].color = new Color(0.62f, 0.68f, 0.76f);
                for (int c = 0; c < n; c++)
                    if (_clearedCols.Contains(c) && c < _colClueLabels.Count) _colClueLabels[c].color = new Color(0.62f, 0.68f, 0.76f);
                for (int c = 0; c < n; c++) _cellViews[row * n + c].PlayLineWaveFlash(c * 0.03f);
            }

            if (triggeredCrossSplash)
            {
                _matchCrossClears++;
                NonogramSoundStudio.Instance?.PlayAttackFire();
                boardSidekickActor?.Speak(myCh.comboLine, myCh.voiceCue, 1.8f);
                PooledUiParticleSystem.Instance?.FireInkSplashArc(
                    cellView.GetComponent<RectTransform>(),
                    rivalHudTarget,
                    new Color(0.145f, 0.388f, 0.922f),
                    () => NonogramSoundStudio.Instance?.PlayAttackHit());
            }

            if (pointsDelta != 0) _playerScore = Mathf.Max(0, _playerScore + pointsDelta);
            _playerProgressPct = progressPct;
            UpdateTugOfWarUi();

            if (completedBoard)
            {
                if (_revealCoroutine != null) StopCoroutine(_revealCoroutine);
                _revealCoroutine = StartCoroutine(PlayPixelArtRevealThenCommit(() => FinishLocalMatch()));
            }
        }

        private void ApplyAuthoritativeMatchResult(WsMatchResultDto res)
        {
            _matchRunning = false;
            _playerProgressPct = res.progressPct;
            _elo = Mathf.Clamp(res.newElo, 400, 4000);
            _coins += Math.Max(0, res.coinsAwarded);
            _playerXp += Math.Max(0, res.xpAwarded);
            bool leveledUp = CheckLevelUp();
            if (res.newPlayerLevel > _playerLevel) { _playerLevel = res.newPlayerLevel; leveledUp = true; }
            _winStreak = res.won ? _winStreak + 1 : 0;
            if (res.won) _totalWins++;
            _gamesPlayedCount++;
            _adPolicy?.SetGamesCompleted(_gamesPlayedCount);

            var bsi = res.bsi != null
                ? new BrainSpeedReport
                {
                    BsiScore = res.bsi.bsiScore,
                    GlobalTopPercent = res.bsi.globalTopPercent,
                    EstimatedGlobalRank = res.bsi.estimatedGlobalRank,
                    SpeedBadge = res.bsi.speedBadge
                }
                : BrainSpeedCalculator.EvaluateMatch(_activePuzzle.Size, _activePuzzle.DifficultyScore, Mathf.Max(3.5f, res.solveTimeSec), _matchMistakes, _activePuzzle.TotalInkCells, _matchCrossClears);
            // Only 100% solved boards update global Brain Speed record
            if (res.progressPct >= 100 && bsi.BsiScore > _bestBsi) _bestBsi = bsi.BsiScore;
            if (_save != null)
            {
                if (!_save.sentTutorialComplete && res.progressPct >= 100)
                {
                    _save.sentTutorialComplete = true;
                    _ua?.TrackTutorialComplete(_activePuzzle != null ? _activePuzzle.Size : 5);
                }
                if (res.won && !_save.sentFirstDuelWin)
                {
                    _save.sentFirstDuelWin = true;
                    _ua?.TrackFirstDuelWin(_elo, bsi.BsiScore);
                }
                _ua?.UpdateSkAdNetwork4(_totalWins, _playerLevel, _save.sentD1Return, _save.hasSharedStoryCard, _save.hasJoinedFriendRoom);
            }
            SyncChestDockState();
            SaveLocalPersistentState();
            RefreshLobbyHud();
            SyncProfileFromAws();

            Action showPodium = () =>
            {
                ShowVictoryPodium(res.won, leveledUp, res.eloDelta, res.coinsAwarded, bsi, res.solveTimeSec);
            };

            if (res.won)
            {
                if (_revealCoroutine != null) StopCoroutine(_revealCoroutine);
                _revealCoroutine = StartCoroutine(PlayPixelArtRevealThenCommit(showPodium));
            }
            else
            {
                showPodium();
            }
        }

        private IEnumerator PlayPixelArtRevealThenCommit(Action onRevealDone)
        {
            _matchRunning = false;
            if (_rivalAiCoroutine != null) { StopCoroutine(_rivalAiCoroutine); _rivalAiCoroutine = null; }
            NonogramSoundStudio.Instance?.PlayArtReveal();
            Color revealCol = ParseHex(_activePuzzle != null ? _activePuzzle.RevealAccentHex : "#2563EB", new Color(0.15f, 0.39f, 0.92f));
            int n = _activePuzzle != null ? _activePuzzle.Size : 5;

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    int idx = r * n + c;
                    bool isInk = idx < _board.Length && _board[idx] == CellMark.InkFill;
                    if (isInk && idx < _cellViews.Count)
                    {
                        var tileImg = _cellViews[idx].transform.Find("Tile")?.GetComponent<Image>();
                        if (tileImg != null) tileImg.color = revealCol;
                        _cellViews[idx].PlayLineWaveFlash(0f);
                    }
                }
                yield return new WaitForSecondsRealtime(0.055f);
            }
            yield return new WaitForSecondsRealtime(0.40f);
            _revealCoroutine = null;
            onRevealDone?.Invoke();
        }

        private IEnumerator RunOfflineGhostSimulation()
        {
            int n = _activePuzzle != null ? _activePuzzle.Size : 5;
            var ghostMask = new char[n * n];
            for (int i = 0; i < ghostMask.Length; i++) ghostMask[i] = '0';
            int cursor = 0;

            while (_matchRunning && _rivalProgressPct < 100)
            {
                yield return new WaitForSeconds(UnityEngine.Random.Range(2.4f, 3.8f));
                if (!_matchRunning) yield break;
                _rivalProgressPct = Mathf.Min(100, _rivalProgressPct + UnityEngine.Random.Range(8, 14));
                int targetFills = Mathf.RoundToInt((_rivalProgressPct / 100f) * (_activePuzzle != null ? _activePuzzle.TotalInkCells : n * n / 2));
                while (cursor < targetFills && cursor < ghostMask.Length)
                {
                    ghostMask[cursor] = '1';
                    cursor++;
                }
                UpdateTugOfWarUi();
                UpdateRivalMiniGrid(new string(ghostMask));
                if (_rivalProgressPct >= 100) FinishLocalMatch();
            }
        }

        private void UpdateTugOfWarUi()
        {
            if (hudPlayerPctText != null) hudPlayerPctText.text = $"{_playerProgressPct}%";
            if (hudRivalPctText != null) hudRivalPctText.text = _isDuelMode ? $"{_rivalProgressPct}%" : $"LV {_activeSagaLevel}";
            if (tugFillPlayer != null)
            {
                float ratio = _isDuelMode
                    ? ((_playerProgressPct == 0 && _rivalProgressPct == 0) ? 0.5f : Mathf.Clamp(_playerProgressPct / Mathf.Max(1f, _playerProgressPct + _rivalProgressPct), 0.12f, 0.88f))
                    : Mathf.Clamp01(_playerProgressPct / 100f);
                tugFillPlayer.rectTransform.anchorMax = new Vector2(Mathf.Max(0.06f, ratio), 1f);
            }
        }

        private void FinishLocalMatch()
        {
            _matchRunning = false;
            if (_rivalAiCoroutine != null) { StopCoroutine(_rivalAiCoroutine); _rivalAiCoroutine = null; }

            // Strict win rule: AFK 0% vs 0% timeout NEVER counts as a win!
            bool won = !_isDuelMode
                ? (_playerProgressPct >= 100)
                : (_playerProgressPct > 0 && (_playerProgressPct > _rivalProgressPct || (_playerProgressPct == 100 && _rivalProgressPct < 100)));

            int eloDelta = _isDuelMode ? (won ? 22 : -14) : 0;
            int coinsGain = won ? 140 : 45;
            int xpGain = won ? 160 : 50;

            if (!_isDuelMode && won)
            {
                var vaultQuote = EvaluateCurrentOfflineVault();
                int stars = vaultQuote.Stars;
                bool hadPrev = _sagaStarsByLevel.TryGetValue(_activeSagaLevel, out int prevStars);
                int improvedStars = hadPrev ? Math.Max(0, stars - prevStars) : stars;
                // Decaying Golden Coin Vault: 0-3m = 500c -> 400 -> 300 -> 200 -> 100 floor (with Character Specialty bonus!)
                var myCh = _roster?.GetEquipped();
                int extraSpecialtyCoins = 0;
                if (myCh != null && myCh.specialtyCode == "cross_bonus_coins") extraSpecialtyCoins += _matchCrossClears * myCh.specialtyValue;
                else if (myCh != null && myCh.specialtyCode == "combo_bonus_coins") extraSpecialtyCoins += Math.Min(10, _comboCount) * myCh.specialtyValue;

                coinsGain = !hadPrev
                    ? (vaultQuote.Coins + extraSpecialtyCoins)
                    : Math.Max(40, improvedStars * 35);
                xpGain = !hadPrev ? (90 + stars * 25) : 15;
                if (myCh != null && myCh.specialtyCode == "saga_xp_bonus_pct")
                {
                    xpGain = Mathf.RoundToInt(xpGain * (1f + myCh.specialtyValue / 100f));
                }

                _sagaStarsByLevel[_activeSagaLevel] = Math.Max(prevStars, stars);
                if (_activeSagaLevel >= _highestSagaLevel) _highestSagaLevel = _activeSagaLevel + 1;
                _save.pendingSagaSync.Add(new PendingSagaRunDto
                {
                    levelNumber = _activeSagaLevel,
                    stars = stars,
                    solveTimeMs = Mathf.Max(1500, Mathf.RoundToInt(_matchElapsedSec * 1000f)),
                    mistakes = _matchMistakes
                });
            }

            _elo = Mathf.Clamp(_elo + eloDelta, 400, 4000);
            _coins += coinsGain;
            _playerXp += xpGain;
            bool leveledUp = CheckLevelUp();
            _winStreak = won ? _winStreak + 1 : 0;
            if (won) _totalWins++;
            _gamesPlayedCount++;
            _adPolicy?.SetGamesCompleted(_gamesPlayedCount);

            var bsi = BrainSpeedCalculator.EvaluateMatch(
                _activePuzzle.Size,
                _activePuzzle.DifficultyScore,
                Mathf.Max(4f, _matchElapsedSec),
                _matchMistakes,
                _activePuzzle.TotalInkCells,
                _matchCrossClears);
            if (_playerProgressPct >= 100 && bsi.BsiScore > _bestBsi) _bestBsi = bsi.BsiScore;
            if (_save != null)
            {
                if (!_save.sentTutorialComplete && _playerProgressPct >= 100)
                {
                    _save.sentTutorialComplete = true;
                    _ua?.TrackTutorialComplete(_activePuzzle != null ? _activePuzzle.Size : 5);
                }
                if (won && _isDuelMode && !_save.sentFirstDuelWin)
                {
                    _save.sentFirstDuelWin = true;
                    _ua?.TrackFirstDuelWin(_elo, bsi.BsiScore);
                }
                _ua?.UpdateSkAdNetwork4(_totalWins, _playerLevel, _save.sentD1Return, _save.hasSharedStoryCard, _save.hasJoinedFriendRoom);
            }

            if (won) SyncChestDockState();
            SaveLocalPersistentState();
            if (!_isDuelMode && won)
            {
                FlushPendingSagaSync(SyncProfileFromAws);
            }
            ShowVictoryPodium(won, leveledUp, eloDelta, coinsGain, bsi, _matchElapsedSec);
        }

        private void ShowVictoryPodium(bool won, bool leveledUp, int eloDelta, int coinsGain, BrainSpeedReport bsi, float solveSec)
        {
            _lastMatchBsi = bsi;
            _lastMatchSolveSec = solveSec;
            if (won)
            {
                if (leveledUp) NonogramSoundStudio.Instance?.PlayLevelUp();
                else NonogramSoundStudio.Instance?.PlayVictoryFanfare();
                PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(56);
            }

            var myCh = _roster.GetEquipped();
            SetActiveSafe(victoryOverlay, true);
            if (victoryHeroActor != null)
            {
                victoryHeroActor.SetCharacterVisual(LoadCharacterSprite(myCh.id), ParseHex(myCh.inkColorHex, Color.blue), _winStreak >= 3);
                if (won) victoryHeroActor.PlayVictoryDance();
                victoryHeroActor.Speak(myCh.victoryLine, myCh.voiceCue, 3.5f);
            }
            if (victoryHeadline != null) victoryHeadline.text = won ? (leveledUp ? $"LEVEL {_playerLevel} VICTORY!" : "VICTORY!") : "DUEL COMPLETE";
            if (victoryQuote != null) victoryQuote.text = $"\"{myCh.victoryLine}\" — {myCh.name}";
            if (victoryBsiHeadline != null) victoryBsiHeadline.text = $"BRAIN SPEED {bsi.BsiScore}  ·  TOP {bsi.GlobalTopPercent:F1}% WORLDWIDE";
            if (victoryStats != null)
                victoryStats.text = _isDuelMode
                    ? $"{_playerProgressPct}% vs {_rivalProgressPct}%  |  ELO {(eloDelta >= 0 ? "+" : "")}{eloDelta} ({_elo})  |  +{coinsGain} COINS"
                    : $"ARTWORK: {_activePuzzle.Title.ToUpper()}  |  {solveSec:F1}s  |  +{coinsGain} COINS  |  LV {_playerLevel}";
            if (victoryShareFeedbackText != null)
            {
                victoryShareFeedbackText.text = !string.IsNullOrEmpty(_activeRoomCode)
                    ? $"Matched in Room {_activeRoomCode} — Share your Brain Speed Card!"
                    : "Export your 1080x1920 Brain Speed Story Card to challenge friends!";
            }
        }

        private bool CheckLevelUp()
        {
            bool leveled = false;
            while (_playerXp >= _playerLevel * 200)
            {
                _playerXp -= _playerLevel * 200;
                _playerLevel++;
                leveled = true;
            }
            return leveled;
        }

        private void RefreshLobbyHud()
        {
            var ch = _roster.GetEquipped();
            float topPct = BrainSpeedCalculator.EstimateTopPercentFromBsi(_bestBsi);
            Sprite heroSp = LoadCharacterSprite(ch.id);
            if (lobbyHeroActor != null)
            {
                lobbyHeroActor.SetCharacterVisual(heroSp, ParseHex(ch.inkColorHex, Color.blue), _winStreak >= 3);
                if (lobbyHeroActor.characterImage != null) lobbyHeroActor.characterImage.enabled = true;
            }
            if (lobbyLevelText != null) lobbyLevelText.text = $"LV {_playerLevel}";
            if (lobbyHeroName != null) lobbyHeroName.text = ch.name;
            if (lobbyHeroTitle != null) lobbyHeroTitle.text = $"{ch.title}  ·  BSI {_bestBsi} (TOP {topPct:F1}%)";
            if (lobbySpecialtyBadgeText != null)
            {
                string world = string.IsNullOrEmpty(ch.themeWorld) ? ch.chapterName : ch.themeWorld;
                string spec = string.IsNullOrEmpty(ch.specialtyName) ? "LOGIC SPECIALTY" : ch.specialtyName;
                lobbySpecialtyBadgeText.text = $"{world.ToUpper()}  ·  {spec.ToUpper()}";
            }
            if (lobbyEloText != null) lobbyEloText.text = $"{_elo:N0}";
            if (lobbyCoinsText != null) lobbyCoinsText.text = _coins.ToString("N0");
            if (lobbyStreakText != null) lobbyStreakText.text = _winStreak.ToString();
            if (lobbyChestStatusText != null)
                lobbyChestStatusText.text = _readyChestType == "welcome"
                    ? "WELCOME CHEST READY!"
                    : (_readyChestType == "win" && _chests?.Slots[0] != null)
                        ? $"{_chests.Slots[0].rarity.ToUpper()} CHEST READY!"
                        : "WIN 1v1 FOR A CHEST";
            if (lobbyAuthBadgeText != null)
                lobbyAuthBadgeText.text = _aws != null && _aws.AuthProvider != "guest" ? _aws.AuthProvider.ToUpper() : "SIGN IN";
            if (lobbyDailyBadgeText != null)
                lobbyDailyBadgeText.text = _daily.CanClaimToday(DateTime.UtcNow) ? $"DAY {_daily.CurrentStreakDay}!" : "CLAIMED";
            if (lobbyToastText != null && _toastCoroutine == null)
            {
                lobbyToastText.gameObject.SetActive(true);
                lobbyToastText.text = $"Tap {ch.name} to jump & speak · Open 20 Ink Masters for 3D!";
            }
        }

        private void RefreshFriendRoomUi()
        {
            if (friendRoomCodeText != null)
                friendRoomCodeText.text = string.IsNullOrEmpty(_activeRoomCode) ? "---" : _activeRoomCode;
            if (friendRoomSizeText != null)
                friendRoomSizeText.text = $"BOARD: {_friendRoomBoardSize}x{_friendRoomBoardSize}  (TAP TO SWITCH)";
        }

        private void RefreshProfileModalUi()
        {
            string prov = _aws != null ? _aws.AuthProvider.ToUpper() : "GUEST";
            string nm = _aws != null ? _aws.PlayerDisplayName : "Master Player";
            float topPct = BrainSpeedCalculator.EstimateTopPercentFromBsi(_bestBsi);
            if (profileBsiCardText != null)
                profileBsiCardText.text = $"{nm} ({prov})\nLV {_playerLevel}  ·  {_elo:N0} ELO  ·  BRAIN SPEED BSI {_bestBsi} (TOP {topPct:F1}% GLOBAL)";
            if (profileAdHoneymoonText != null)
            {
                profileAdHoneymoonText.text = _adPolicy != null
                    ? _adPolicy.GetHoneymoonStatusBadge()
                    : $"AD-FREE HONEYMOON ({_gamesPlayedCount}/4 GAMES)";
            }
            RefreshAudioSettingsUi();
        }

        // =========================================================================
        // 05. CANDY CRUSH-STYLE WINDING OFFLINE SAGA WORLD MAP
        // =========================================================================
        public static string FormatSagaNodeSubtitle(int stars, bool isCurrent, bool isBoss, bool unlocked)
        {
            if (stars >= 3) return "3/3 STARS · MASTERED";
            if (stars > 0) return $"{stars}/3 STARS · CLEARED";
            if (isCurrent) return isBoss ? "BOSS DUEL · PLAY" : "NEXT STAGE · PLAY";
            if (isBoss) return unlocked ? "BOSS STAGE · PLAY" : "BOSS · LOCKED";
            return unlocked ? "PLAY STAGE" : "LOCKED";
        }

        private void BuildSagaWorldMapNodes()
        {
            if (sagaMapContent == null) return;
            ClearChildren(sagaMapContent);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(sagaMapContent);
            _lastSagaMapWidth = sagaMapContent.rect.width;
            if (sagaHeaderSubtitle != null)
                sagaHeaderSubtitle.text = $"NO TIME LIMIT · UNDER 3:00 = {_offlineVaultConfig.tier1Coins} COINS · STAGE {_highestSagaLevel}/1,050";

            const float rowHeight = 160f;
            const float rowSpacing = 14f;
            float availW = sagaMapContent.rect.width > 200f ? sagaMapContent.rect.width - 28f : 964f;
            Sprite circleSprite = Resources.Load<Sprite>("Art/UI/CircleDot");
            Sprite crownSprite = Resources.Load<Sprite>("Art/Icons/icon_crown_kintsugi");
            Sprite trophySprite = Resources.Load<Sprite>("Art/Icons/icon_trophy_arena");
            Sprite crestSprite = Resources.Load<Sprite>("Art/Icons/icon_duel_crest");

            float[] xs = { 0.25f, 0.50f, 0.75f, 0.50f };
            string lastChapter = "";
            for (int lv = 1; lv <= 30; lv++)
            {
                string chapter = CuratedArtLibrary.GetChapterNameForLevel(lv);
                Color chapCol = ParseHex(CuratedArtLibrary.GetChapterAccentHex(lv), new Color(0.02f, 0.59f, 0.41f));

                if (chapter != lastChapter)
                {
                    lastChapter = chapter;
                    var banner = new GameObject($"Chapter_{lv}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface), typeof(LayoutElement));
                    banner.transform.SetParent(sagaMapContent, false);
                    banner.GetComponent<LayoutElement>().preferredHeight = 76f;
                    var bs = banner.GetComponent<StudioCardSurface>();
                    bs.topColor = chapCol;
                    bs.bottomColor = Color.Lerp(chapCol, Color.black, 0.22f);
                    bs.cornerRadius = 0.28f;
                    bs.ApplyMaterial();
                    var bt = CreateTmpText(banner.GetComponent<RectTransform>(), "Title", $"CHAPTER: {chapter.ToUpper()}", 26, _fontDisplay, Color.white, TextAlignmentOptions.Center);
                    StretchFull(bt.rectTransform, 6f);
                }

                var row = new GameObject($"SagaRow_{lv}", typeof(RectTransform), typeof(LayoutElement));
                row.transform.SetParent(sagaMapContent, false);
                row.GetComponent<LayoutElement>().preferredHeight = rowHeight;

                float cx = xs[(lv - 1) % 4];
                bool unlocked = lv <= _highestSagaLevel;
                bool isCurrent = lv == _highestSagaLevel;
                bool isBoss = lv % 5 == 0;
                int stars = _sagaStarsByLevel.TryGetValue(lv, out int st) ? st : 0;
                bool mastered = stars >= 3;

                // Subtle Apple Arcade winding path connector (soft halo casing + smooth road ribbon + crisp circular stepping pearls)
                bool hasNextInChapter = lv < 30 && CuratedArtLibrary.GetChapterNameForLevel(lv + 1) == chapter;
                if (hasNextInChapter)
                {
                    float nextCx = xs[lv % 4];
                    Vector2 p0 = new Vector2((cx - 0.5f) * availW, 0f);
                    Vector2 p1 = new Vector2((nextCx - 0.5f) * availW, -(rowHeight + rowSpacing));
                    Vector2 delta = p1 - p0;
                    float length = delta.magnitude;
                    float angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                    bool pathCleared = lv < _highestSagaLevel;

                    // Outer soft path casing for crisp contrast on alabaster canvas
                    var casingGo = new GameObject($"PathCasing_{lv}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    casingGo.transform.SetParent(row.transform, false);
                    var crt = casingGo.GetComponent<RectTransform>();
                    crt.anchorMin = new Vector2(0.5f, 0.5f);
                    crt.anchorMax = new Vector2(0.5f, 0.5f);
                    crt.sizeDelta = new Vector2(length, 20f);
                    crt.anchoredPosition = (p0 + p1) * 0.5f;
                    crt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                    var cImg = casingGo.GetComponent<Image>();
                    cImg.color = pathCleared
                        ? new Color(1f, 0.94f, 0.72f, 0.92f)
                        : new Color(0.86f, 0.90f, 0.96f, 0.90f);
                    cImg.raycastTarget = false;

                    // Inner smooth path track
                    var ribbonGo = new GameObject($"PathConnector_{lv}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    ribbonGo.transform.SetParent(row.transform, false);
                    var rrt = ribbonGo.GetComponent<RectTransform>();
                    rrt.anchorMin = new Vector2(0.5f, 0.5f);
                    rrt.anchorMax = new Vector2(0.5f, 0.5f);
                    rrt.sizeDelta = new Vector2(length, 10f);
                    rrt.anchoredPosition = (p0 + p1) * 0.5f;
                    rrt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                    var rImg = ribbonGo.GetComponent<Image>();
                    rImg.color = pathCleared
                        ? new Color(0.95f, 0.68f, 0.12f, 0.78f)
                        : new Color(0.68f, 0.75f, 0.86f, 0.72f);
                    rImg.raycastTarget = false;

                    // Clean circular stepping-stone pearls evenly spaced along the visible gap between nodes
                    float[] beadTs = { 0.39f, 0.50f, 0.61f };
                    foreach (float btVal in beadTs)
                    {
                        Vector2 bPos = Vector2.Lerp(p0, p1, btVal);
                        var haloGo = new GameObject($"PathPearlHalo_{lv}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                        haloGo.transform.SetParent(row.transform, false);
                        var hrt = haloGo.GetComponent<RectTransform>();
                        hrt.anchorMin = new Vector2(0.5f, 0.5f);
                        hrt.anchorMax = new Vector2(0.5f, 0.5f);
                        hrt.sizeDelta = new Vector2(20f, 20f);
                        hrt.anchoredPosition = bPos;
                        var hImg = haloGo.GetComponent<Image>();
                        if (circleSprite != null) hImg.sprite = circleSprite;
                        hImg.color = new Color(1f, 1f, 1f, 0.95f);
                        hImg.raycastTarget = false;

                        var dotGo = new GameObject($"PathPearl_{lv}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                        dotGo.transform.SetParent(row.transform, false);
                        var drt = dotGo.GetComponent<RectTransform>();
                        drt.anchorMin = new Vector2(0.5f, 0.5f);
                        drt.anchorMax = new Vector2(0.5f, 0.5f);
                        drt.sizeDelta = new Vector2(13f, 13f);
                        drt.anchoredPosition = bPos;
                        var dImg = dotGo.GetComponent<Image>();
                        if (circleSprite != null) dImg.sprite = circleSprite;
                        dImg.color = pathCleared
                            ? new Color(0.94f, 0.58f, 0.04f, 1f)
                            : new Color(0.56f, 0.65f, 0.79f, 0.96f);
                        dImg.raycastTarget = false;
                    }
                }

                var nodeGo = new GameObject($"Node_{lv}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface), typeof(Button), typeof(TactileBevelButton));
                nodeGo.transform.SetParent(row.transform, false);
                var nrt = nodeGo.GetComponent<RectTransform>();
                nrt.anchorMin = new Vector2(cx - 0.22f, 0.10f);
                nrt.anchorMax = new Vector2(cx + 0.22f, 0.90f);
                nrt.offsetMin = Vector2.zero; nrt.offsetMax = Vector2.zero;

                var ns = nodeGo.GetComponent<StudioCardSurface>();
                if (isCurrent)
                {
                    ns.topColor = new Color(0.24f, 0.54f, 0.99f);
                    ns.bottomColor = new Color(0.13f, 0.36f, 0.91f);
                    ns.borderColor = new Color(0.98f, 0.82f, 0.26f);
                    ns.lipColor = new Color(0.09f, 0.23f, 0.68f);
                }
                else if (mastered)
                {
                    ns.topColor = new Color(1f, 0.98f, 0.90f);
                    ns.bottomColor = new Color(0.99f, 0.92f, 0.68f);
                    ns.borderColor = new Color(0.95f, 0.64f, 0.06f);
                    ns.lipColor = new Color(0.82f, 0.50f, 0.04f);
                }
                else if (unlocked)
                {
                    ns.topColor = Color.white;
                    ns.bottomColor = new Color(0.93f, 0.96f, 1f);
                    ns.borderColor = isBoss ? new Color(0.95f, 0.62f, 0.04f) : chapCol;
                    ns.lipColor = new Color(0.68f, 0.76f, 0.86f);
                }
                else
                {
                    ns.topColor = new Color(0.89f, 0.92f, 0.96f);
                    ns.bottomColor = new Color(0.81f, 0.85f, 0.91f);
                    ns.borderColor = isBoss ? new Color(0.85f, 0.62f, 0.24f) : new Color(0.72f, 0.78f, 0.86f);
                    ns.lipColor = new Color(0.65f, 0.70f, 0.79f);
                }
                ns.lipHeight = 0.13f;
                ns.cornerRadius = 0.22f;
                ns.borderWidth = isCurrent || mastered || isBoss ? 0.015f : 0.010f;
                ns.sheenSpeed = isCurrent ? 1.2f : mastered ? 0.45f : 0f;
                ns.ApplyMaterial();

                Sprite badgeIcon = mastered ? crownSprite : stars > 0 ? trophySprite : (isBoss || isCurrent) ? crestSprite : null;
                float textLeftAnchor = badgeIcon != null ? 0.24f : 0.05f;
                if (badgeIcon != null)
                {
                    var iconGo = new GameObject("Badge3D", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    iconGo.transform.SetParent(nrt, false);
                    var irt = iconGo.GetComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0.04f, 0.18f);
                    irt.anchorMax = new Vector2(0.22f, 0.86f);
                    irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
                    var iImg = iconGo.GetComponent<Image>();
                    iImg.sprite = badgeIcon;
                    iImg.preserveAspect = true;
                    iImg.raycastTarget = false;
                }

                string titleLabel = isBoss ? $"BOSS {lv}" : $"STAGE {lv}";
                string subLabel = FormatSagaNodeSubtitle(stars, isCurrent, isBoss, unlocked);
                Color titleCol = isCurrent ? Color.white : unlocked ? new Color(0.06f, 0.09f, 0.16f) : new Color(0.36f, 0.42f, 0.52f);
                Color subCol = isCurrent
                    ? new Color(1f, 0.93f, 0.64f)
                    : mastered
                        ? new Color(0.68f, 0.36f, 0.02f)
                        : stars > 0
                            ? new Color(0.02f, 0.52f, 0.36f)
                            : isBoss
                                ? new Color(0.76f, 0.38f, 0.02f)
                                : new Color(0.42f, 0.48f, 0.58f);

                var titleTmp = CreateTmpText(nrt, "StageTitle", titleLabel, 26, _fontDisplay, titleCol, badgeIcon != null ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center);
                titleTmp.rectTransform.anchorMin = new Vector2(textLeftAnchor, 0.46f);
                titleTmp.rectTransform.anchorMax = new Vector2(0.95f, 0.90f);
                titleTmp.rectTransform.offsetMin = Vector2.zero; titleTmp.rectTransform.offsetMax = Vector2.zero;

                var subTmp = CreateTmpText(nrt, "StageSub", subLabel, 17, _fontMono, subCol, badgeIcon != null ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center);
                subTmp.rectTransform.anchorMin = new Vector2(textLeftAnchor, 0.14f);
                subTmp.rectTransform.anchorMax = new Vector2(0.95f, 0.48f);
                subTmp.rectTransform.offsetMin = Vector2.zero; subTmp.rectTransform.offsetMax = Vector2.zero;
                subTmp.textWrappingMode = TextWrappingModes.NoWrap;
                subTmp.overflowMode = TextOverflowModes.Ellipsis;

                int targetLv = lv;
                var btn = nodeGo.GetComponent<Button>();
                btn.targetGraphic = nodeGo.GetComponent<Image>();
                btn.onClick.AddListener(() =>
                {
                    if (targetLv <= _highestSagaLevel) StartSagaNodeLevel(targetLv);
                    else NonogramSoundStudio.Instance?.PlayMistakeKnock();
                });
            }
        }

        // =========================================================================
        // 06. 7-DAY ESCALATING DAILY REWARD CALENDAR (3x2 GRID + WIDE DAY 7 VAULT)
        // =========================================================================
        private void BuildDailyRewardCards()
        {
            if (dailyCardsContainer == null) return;
            ClearChildren(dailyCardsContainer);
            for (int i = 0; i < 6 && i < DailyRewardManager.Calendar.Length; i++)
            {
                var d = DailyRewardManager.Calendar[i];
                bool isToday = d.Day == _daily.CurrentStreakDay && _daily.CanClaimToday(DateTime.UtcNow);
                bool claimed = d.Day < _daily.CurrentStreakDay || (d.Day == _daily.CurrentStreakDay && !_daily.CanClaimToday(DateTime.UtcNow));

                var card = new GameObject($"Daily_{d.Day}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface));
                card.transform.SetParent(dailyCardsContainer, false);
                var surf = card.GetComponent<StudioCardSurface>();
                surf.topColor = isToday ? new Color(1f, 0.95f, 0.78f) : claimed ? new Color(0.86f, 0.98f, 0.92f) : Color.white;
                surf.bottomColor = isToday ? new Color(0.99f, 0.86f, 0.48f) : new Color(0.94f, 0.96f, 0.99f);
                surf.borderColor = isToday ? new Color(0.95f, 0.60f, 0.04f) : claimed ? new Color(0.05f, 0.65f, 0.45f) : new Color(0.82f, 0.86f, 0.92f);
                surf.borderWidth = isToday ? 0.014f : 0.008f;
                surf.cornerRadius = 0.16f;
                surf.ApplyMaterial();

                string stateSuffix = claimed ? "\nCLAIMED" : "";
                var t = CreateTmpText(card.GetComponent<RectTransform>(), "Txt", $"DAY {d.Day}\n{d.Label}{stateSuffix}", 21, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center);
                StretchFull(t.rectTransform, 8f);
            }

            if (dailyDay7Surface != null && dailyDay7Text != null)
            {
                bool isDay7 = _daily.CurrentStreakDay == 7 && _daily.CanClaimToday(DateTime.UtcNow);
                dailyDay7Surface.topColor = isDay7 ? new Color(1f, 0.93f, 0.64f) : new Color(1f, 0.97f, 0.86f);
                dailyDay7Surface.bottomColor = isDay7 ? new Color(0.98f, 0.80f, 0.34f) : new Color(0.99f, 0.91f, 0.66f);
                dailyDay7Surface.borderColor = new Color(0.95f, 0.60f, 0.04f);
                dailyDay7Surface.borderWidth = isDay7 ? 0.018f : 0.010f;
                dailyDay7Surface.ApplyMaterial();
                dailyDay7Text.text = isDay7
                    ? "DAY 7 GRAND VAULT READY!  ·  750 COINS + 3 HINTS + FREEZE"
                    : "DAY 7 GRAND VAULT  ·  750 COINS + 3 HINTS + FREEZE SHIELD";
            }

            if (dailyStatusText != null)
                dailyStatusText.text = _daily.CanClaimToday(DateTime.UtcNow)
                    ? $"DAY {_daily.CurrentStreakDay} GIFT READY! Claim daily to build your 30-day streak!"
                    : "Today's reward claimed! Come back tomorrow UTC for the next crate!";
        }

        // =========================================================================
        // 07. SUBWAY SURFERS-STYLE END-TO-END 3D CHARACTER CAROUSEL (20 INK MASTERS)
        // =========================================================================
        private void BuildRosterGalleryCards()
        {
            if (rosterHeaderSubtitle != null)
                rosterHeaderSubtitle.text = $"YOUR LEVEL: LV {_playerLevel}  ·  EARNED COINS: {_coins:N0}  (ZERO PAY-TO-WIN)";

            if (rosterGridContent == null || _roster == null || _roster.Roster.Count == 0) return;
            ClearChildren(rosterGridContent);
            _rosterPreviewIndex = Math.Clamp(_rosterPreviewIndex, 0, _roster.Roster.Count - 1);

            for (int i = 0; i < _roster.Roster.Count; i++)
            {
                var ch = _roster.Roster[i];
                bool selected = i == _rosterPreviewIndex;
                bool unlocked = _roster.IsUnlocked(ch.id);
                bool equipped = _roster.EquippedCharacterId == ch.id;
                Color accent = ParseHex(ch.inkColorHex, new Color(0.15f, 0.39f, 0.92f));

                var thumb = new GameObject($"Thumb_{i}_{ch.id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface), typeof(Button), typeof(LayoutElement));
                thumb.transform.SetParent(rosterGridContent, false);
                var le = thumb.GetComponent<LayoutElement>();
                le.preferredWidth = 112f;
                le.minWidth = 112f;

                var surf = thumb.GetComponent<StudioCardSurface>();
                surf.topColor = selected ? Color.Lerp(Color.white, accent, 0.25f) : Color.white;
                surf.bottomColor = ParseHex(ch.cardBgHex, new Color(0.94f, 0.96f, 1f));
                surf.borderColor = selected ? new Color(0.98f, 0.72f, 0.08f) : equipped ? accent : new Color(0.80f, 0.86f, 0.93f);
                surf.borderWidth = selected ? 0.032f : 0.015f;
                surf.cornerRadius = 0.22f;
                surf.ApplyMaterial();

                var imgGo = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                imgGo.transform.SetParent(thumb.transform, false);
                var imgRt = imgGo.GetComponent<RectTransform>();
                imgRt.anchorMin = new Vector2(0.08f, 0.16f);
                imgRt.anchorMax = new Vector2(0.92f, 0.94f);
                imgRt.offsetMin = Vector2.zero; imgRt.offsetMax = Vector2.zero;
                var pImg = imgGo.GetComponent<Image>();
                pImg.sprite = LoadCharacterSprite(ch.id);
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;
                pImg.color = unlocked ? Color.white : new Color(0.62f, 0.66f, 0.74f, 0.95f);

                string numTag = equipped ? "EQ" : unlocked ? $"{i + 1:00}" : $"L{ch.requiredPlayerLevel}";
                var numTxt = CreateTmpText(thumb.GetComponent<RectTransform>(), "Num", numTag, 15, _fontMono, selected ? accent : new Color(0.28f, 0.36f, 0.48f), TextAlignmentOptions.Center);
                numTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.01f);
                numTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.20f);
                numTxt.rectTransform.offsetMin = Vector2.zero; numTxt.rectTransform.offsetMax = Vector2.zero;

                int targetIdx = i;
                var btn = thumb.GetComponent<Button>();
                btn.targetGraphic = thumb.GetComponent<Image>();
                btn.onClick.AddListener(() => SelectRosterIndex(targetIdx));
            }

            if (rosterScreen != null && rosterScreen.activeSelf)
            {
                RenderRoster3DShowcase(entranceDir: 0, playVoice: false);
            }
        }

        private void StepRosterPreview(int delta)
        {
            if (_roster == null || _roster.Roster.Count == 0) return;
            int count = _roster.Roster.Count;
            _rosterPreviewIndex = (_rosterPreviewIndex + delta + count) % count;
            NonogramSoundStudio.Instance?.PlayCue("sfx_reel_tick", delta > 0 ? 1.08f : 0.94f, 0.85f);
            BuildRosterGalleryCards();
            RenderRoster3DShowcase(entranceDir: delta, playVoice: true);
            Debug.Log($"[InkClash] 3D Character Carousel -> #{_rosterPreviewIndex + 1}/20 ({_roster.Roster[_rosterPreviewIndex].name})");
        }

        private void SelectRosterIndex(int index)
        {
            if (_roster == null || _roster.Roster.Count == 0) return;
            int next = Math.Clamp(index, 0, _roster.Roster.Count - 1);
            int dir = next >= _rosterPreviewIndex ? 1 : -1;
            _rosterPreviewIndex = next;
            NonogramSoundStudio.Instance?.PlayUiPop(1.06f);
            BuildRosterGalleryCards();
            RenderRoster3DShowcase(entranceDir: dir, playVoice: true);
        }

        private void RenderRoster3DShowcase(int entranceDir, bool playVoice)
        {
            if (_roster == null || _roster.Roster.Count == 0) return;
            _rosterPreviewIndex = Math.Clamp(_rosterPreviewIndex, 0, _roster.Roster.Count - 1);
            var ch = _roster.Roster[_rosterPreviewIndex];
            bool unlocked = _roster.IsUnlocked(ch.id);
            bool equipped = _roster.EquippedCharacterId == ch.id;
            bool levelMet = _playerLevel >= Math.Max(1, ch.requiredPlayerLevel);
            bool canAfford = _coins >= ch.coinCost;

            if (rosterTurntable3D != null)
            {
                rosterTurntable3D.ShowCharacter(ch, LoadCharacterSprite(ch.id), isLocked: !unlocked, entranceDir: entranceDir);
            }

            if (rosterStageSurface != null)
            {
                Color accent = ParseHex(ch.inkColorHex, new Color(0.145f, 0.388f, 0.922f));
                Color bgTint = ParseHex(ch.cardBgHex, new Color(0.92f, 0.95f, 1f));
                rosterStageSurface.topColor = Color.white;
                rosterStageSurface.bottomColor = bgTint;
                rosterStageSurface.borderColor = accent;
                rosterStageSurface.ApplyMaterial();
            }

            if (rosterCounterRarityText != null)
                rosterCounterRarityText.text = $"{_rosterPreviewIndex + 1:00} / {_roster.Roster.Count:00}  ·  {ch.rarity.ToUpper()}";
            if (rosterThemeWorldText != null)
                rosterThemeWorldText.text = (string.IsNullOrEmpty(ch.themeWorld) ? ch.chapterName : ch.themeWorld).ToUpper();
            if (rosterCharNameText != null)
                rosterCharNameText.text = $"{ch.name.ToUpper()}  ·  {ch.title}";

            UpdateRosterSpotlight(ch);

            if (rosterActionButtonText != null)
            {
                if (equipped)
                    rosterActionButtonText.text = $"EQUIPPED  ·  {ch.name.ToUpper()}";
                else if (unlocked)
                    rosterActionButtonText.text = $"EQUIP {ch.name.ToUpper()}";
                else if (levelMet && canAfford)
                    rosterActionButtonText.text = $"UNLOCK NOW  ·  {ch.coinCost:N0} EARNED COINS";
                else if (levelMet)
                    rosterActionButtonText.text = $"NEED {ch.coinCost - _coins:N0} MORE COINS (COST: {ch.coinCost:N0}C)";
                else
                    rosterActionButtonText.text = $"LOCKED  ·  REACH LV {ch.requiredPlayerLevel} + {ch.coinCost:N0} COINS";
            }

            if (rosterActionButtonSurface != null)
            {
                if (equipped)
                {
                    rosterActionButtonSurface.topColor = new Color(0.24f, 0.53f, 0.98f);
                    rosterActionButtonSurface.bottomColor = new Color(0.13f, 0.36f, 0.91f);
                    rosterActionButtonSurface.lipColor = new Color(0.09f, 0.23f, 0.68f);
                }
                else if (unlocked)
                {
                    rosterActionButtonSurface.topColor = new Color(0.08f, 0.74f, 0.53f);
                    rosterActionButtonSurface.bottomColor = new Color(0.02f, 0.56f, 0.39f);
                    rosterActionButtonSurface.lipColor = new Color(0.01f, 0.38f, 0.26f);
                }
                else if (levelMet && canAfford)
                {
                    rosterActionButtonSurface.topColor = new Color(0.99f, 0.78f, 0.18f);
                    rosterActionButtonSurface.bottomColor = new Color(0.94f, 0.54f, 0.04f);
                    rosterActionButtonSurface.lipColor = new Color(0.68f, 0.32f, 0.02f);
                }
                else
                {
                    rosterActionButtonSurface.topColor = new Color(0.32f, 0.38f, 0.49f);
                    rosterActionButtonSurface.bottomColor = new Color(0.22f, 0.27f, 0.36f);
                    rosterActionButtonSurface.lipColor = new Color(0.14f, 0.18f, 0.25f);
                }
                rosterActionButtonSurface.ApplyMaterial();
            }

            if (playVoice)
            {
                NonogramSoundStudio.Instance?.PlayVoiceBark(ch.voiceCue);
                ShowRosterSpeechBubble(ch.tauntLine);
            }
            else
            {
                SetActiveSafe(rosterSpeechBubbleRoot, false);
            }
        }

        private void OnTapRoster3DHero()
        {
            if (_roster == null || _roster.Roster.Count == 0) return;
            var ch = _roster.Roster[Math.Clamp(_rosterPreviewIndex, 0, _roster.Roster.Count - 1)];
            NonogramSoundStudio.Instance?.PlayVoiceBark(ch.voiceCue);
            ShowRosterSpeechBubble(ch.tauntLine);
            PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(20);
            Debug.Log($"[InkClash] 3D Showcase Hero Jumped & Spoke: {ch.name} -> \"{ch.tauntLine}\"");
        }

        private void OnSpinRoster360()
        {
            rosterTurntable3D?.TriggerFull360Spin();
        }

        private void ShowRosterSpeechBubble(string line)
        {
            if (rosterSpeechBubbleRoot == null || rosterSpeechBubbleText == null || string.IsNullOrEmpty(line)) return;
            if (_rosterSpeechCo != null) StopCoroutine(_rosterSpeechCo);
            _rosterSpeechCo = StartCoroutine(RosterSpeechRoutine(line));
        }

        private IEnumerator RosterSpeechRoutine(string line)
        {
            rosterSpeechBubbleText.text = line;
            rosterSpeechBubbleRoot.SetActive(true);
            yield return new WaitForSecondsRealtime(2.4f);
            rosterSpeechBubbleRoot.SetActive(false);
            _rosterSpeechCo = null;
        }

        private void OnRosterPrimaryActionClicked()
        {
            if (_roster == null || _roster.Roster.Count == 0) return;
            var ch = _roster.Roster[Math.Clamp(_rosterPreviewIndex, 0, _roster.Roster.Count - 1)];
            string cid = ch.id;

            if (!_roster.IsUnlocked(cid))
            {
                var attempt = _roster.TryUnlockWithLevelAndCoins(cid, _playerLevel, ref _coins);
                if (!attempt.Success)
                {
                    NonogramSoundStudio.Instance?.PlayMistakeKnock();
                    if (rosterHeaderSubtitle != null) rosterHeaderSubtitle.text = attempt.Reason;
                    ShowRosterSpeechBubble(attempt.Reason);
                    Debug.Log($"[InkClash] Merit Gate Blocked: {attempt.Reason}");
                    return;
                }
                NonogramSoundStudio.Instance?.PlayCharacterUnlock();
                PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(36);
                rosterTurntable3D?.TriggerSpecialFlourish();
                _roster.Equip(cid);
                _ua?.TrackCharacterUnlocked(cid, _playerLevel);
                SaveLocalPersistentState();
                BuildRosterGalleryCards();
                RenderRoster3DShowcase(entranceDir: 0, playVoice: true);
                RefreshLobbyHud();

                if (_aws != null && _aws.IsOnlineConnected)
                {
                    _aws.UnlockCharacter(cid, (ok, srv, err) =>
                    {
                        if (ok && srv != null)
                        {
                            _coins = Math.Max(0, srv.coinsRemaining);
                            SaveLocalPersistentState();
                            BuildRosterGalleryCards();
                            RefreshLobbyHud();
                            _aws.EquipCharacter(cid, null);
                        }
                        else
                        {
                            if (rosterHeaderSubtitle != null && !string.IsNullOrEmpty(err)) rosterHeaderSubtitle.text = err;
                            SyncProfileFromAws();
                        }
                    });
                }
                return;
            }

            NonogramSoundStudio.Instance?.PlayVoiceBark(ch.voiceCue);
            rosterTurntable3D?.TriggerSpecialFlourish();
            _roster.Equip(cid);
            if (_aws != null && _aws.IsOnlineConnected) _aws.EquipCharacter(cid, null);
            SaveLocalPersistentState();
            BuildRosterGalleryCards();
            RenderRoster3DShowcase(entranceDir: 0, playVoice: true);
            RefreshLobbyHud();
        }

        private void UpdateRosterSpotlight(InkMasterCharacter ch)
        {
            if (rosterSpecialtySpotlightText == null || ch == null) return;
            string specName = string.IsNullOrEmpty(ch.specialtyName) ? "Logic Mastery" : ch.specialtyName;
            string specDesc = string.IsNullOrEmpty(ch.specialtyDescription) ? "Active in Offline Saga (Pure Skill in Ranked 1v1)" : ch.specialtyDescription;
            rosterSpecialtySpotlightText.text = $"{specName.ToUpper()}: {specDesc}";
        }

        // =========================================================================
        // 08. GLOBAL LEADERBOARDS (LIVE AWS FETCH + OFFLINE FALLBACK)
        // =========================================================================
        private void BuildLeaderboardRows(string tab)
        {
            _activeLeaderboardTab = tab;
            if (leaderboardListContent == null) return;

            if (leaderboardTabTitle != null)
                leaderboardTabTitle.text = tab == "bsi" ? "WORLD FASTEST BRAIN SPEED (BSI)" : tab == "country" ? "COUNTRY CHAMPIONS (INDIA / GLOBAL)" : "GLOBAL COMPETITIVE ELO RANKINGS";

            if (_aws != null && _aws.IsOnlineConnected)
            {
                _aws.FetchLeaderboard(tab, tab == "country" ? "IN" : null, 25, (ok, resp) =>
                {
                    if (ok && resp != null && resp.items != null && resp.items.Length > 0 && _activeLeaderboardTab == tab)
                    {
                        var liveRows = new List<(string rank, string name, string country, string stat, string charId, bool isMe)>();
                        bool sawMe = false;
                        foreach (var item in resp.items)
                        {
                            bool isMe = !string.IsNullOrEmpty(_aws.UserId) && item.userId == _aws.UserId;
                            if (isMe) sawMe = true;
                            string stat = tab == "bsi"
                                ? $"BSI {item.brainSpeedIndex} · LV {item.playerLevel}"
                                : $"{item.eloRating:N0} ELO · LV {item.playerLevel}";
                            liveRows.Add(($"#{item.rank}", isMe ? $"{item.displayName} (YOU)" : item.displayName, item.countryCode, stat, item.equippedCharId, isMe));
                        }
                        if (!sawMe)
                        {
                            string myStat = tab == "bsi"
                                ? $"BSI {_bestBsi} · TOP {BrainSpeedCalculator.EstimateTopPercentFromBsi(_bestBsi):F1}%"
                                : $"{_elo:N0} ELO · LV {_playerLevel}";
                            int myRank = Math.Max(resp.items.Length + 1, resp.total);
                            liveRows.Add(($"#{myRank}", $"{_aws.PlayerDisplayName} (YOU)", "IN", myStat, _roster.EquippedCharacterId, true));
                        }
                        RenderLeaderboardItems(liveRows);
                    }
                });
            }

            // Immediate responsive local fallback while live fetch resolves or offline
            var fallback = new List<(string rank, string name, string country, string stat, string charId, bool isMe)>(tab == "bsi"
                ? new[]
                {
                    ("#1", "SoraLogic_JP", "JP", "BSI 192 · 11.4s avg", "char_20_grandmaster_sumi", false),
                    ("#2", "AaravSpeed", "IN", "BSI 188 · 12.1s avg", "char_18_emperor_ryu", false),
                    ("#3", "MinjiPulse", "KR", "BSI 184 · 12.8s avg", "char_14_kintsugi_fox", false),
                    ("#4", "ElenaGrid", "DE", "BSI 179 · 13.6s avg", "char_16_moon_usagi", false),
                    ("#5", "LucasBlitz", "US", "BSI 175 · 14.2s avg", "char_13_tengu_raijin", false),
                    ("#412", "YOU (Master)", "IN", $"BSI {_bestBsi} · TOP {BrainSpeedCalculator.EstimateTopPercentFromBsi(_bestBsi):F1}%", _roster.EquippedCharacterId, true)
                }
                : new[]
                {
                    ("#1", "EmperorKaito", "JP", "2,890 ELO · LV 128", "char_20_grandmaster_sumi", false),
                    ("#2", "VikramInk", "IN", "2,765 ELO · LV 114", "char_18_emperor_ryu", false),
                    ("#3", "ClaraZen", "FR", "2,680 ELO · LV 105", "char_19_wave_spirit", false),
                    ("#4", "MateoFast", "BR", "2,590 ELO · LV 96", "char_15_shogun_beetle", false),
                    ("#5", "HanaKyoto", "KR", "2,510 ELO · LV 89", "char_08_sakura_yuki", false),
                    ("#1,204", "YOU (Master)", "IN", $"{_elo:N0} ELO · LV {_playerLevel}", _roster.EquippedCharacterId, true)
                });
            RenderLeaderboardItems(fallback);
        }

        private void RenderLeaderboardItems(List<(string rank, string name, string country, string stat, string charId, bool isMe)> rows)
        {
            if (leaderboardListContent == null) return;
            ClearChildren(leaderboardListContent);

            foreach (var r in rows)
            {
                var card = new GameObject($"Lb_{r.rank}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface), typeof(LayoutElement));
                card.transform.SetParent(leaderboardListContent, false);
                card.GetComponent<LayoutElement>().preferredHeight = 112f;

                var surf = card.GetComponent<StudioCardSurface>();
                surf.topColor = r.isMe ? new Color(0.90f, 0.95f, 1f) : Color.white;
                surf.bottomColor = r.isMe ? new Color(0.84f, 0.91f, 1f) : new Color(0.96f, 0.97f, 0.99f);
                surf.borderColor = r.isMe ? new Color(0.145f, 0.388f, 0.922f) : new Color(0.85f, 0.89f, 0.94f);
                surf.cornerRadius = 0.22f;
                surf.borderWidth = 0.010f;
                surf.ApplyMaterial();

                var rt = card.GetComponent<RectTransform>();
                var rk = CreateTmpText(rt, "Rank", r.rank, 28, _fontMono, r.isMe ? new Color(0.145f, 0.388f, 0.922f) : new Color(0.80f, 0.45f, 0.02f), TextAlignmentOptions.MidlineLeft);
                rk.rectTransform.anchorMin = new Vector2(0.04f, 0f); rk.rectTransform.anchorMax = new Vector2(0.22f, 1f);
                rk.rectTransform.offsetMin = Vector2.zero; rk.rectTransform.offsetMax = Vector2.zero;

                var avGo = new GameObject("Av", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                avGo.transform.SetParent(card.transform, false);
                var avRt = avGo.GetComponent<RectTransform>();
                avRt.anchorMin = new Vector2(0.22f, 0.08f); avRt.anchorMax = new Vector2(0.35f, 0.92f);
                avRt.offsetMin = Vector2.zero; avRt.offsetMax = Vector2.zero;
                var avImg = avGo.GetComponent<Image>();
                avImg.sprite = LoadCharacterSprite(r.charId);
                avImg.preserveAspect = true;
                avImg.raycastTarget = false;

                var nm = CreateTmpText(rt, "Name", $"{r.name} [{r.country}]\n{r.stat}", 22, _fontBody, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.MidlineLeft);
                nm.rectTransform.anchorMin = new Vector2(0.38f, 0.05f); nm.rectTransform.anchorMax = new Vector2(0.96f, 0.95f);
                nm.rectTransform.offsetMin = Vector2.zero; nm.rectTransform.offsetMax = Vector2.zero;
            }
        }

        // =========================================================================
        // 11. STORE-COMPLIANT REAL-TIME GLOBAL CHAT & CLICKABLE ROOM INVITES
        // =========================================================================
        public void ShowChatLoungeScreen()
        {
            Debug.Log("[InkClash] Screen -> 11 Global Chat Lounge");
            NonogramSoundStudio.Instance?.PlayUiPop(1.08f);
            HideAllScreens();
            SetActiveSafe(chatLoungeScreen, true);
            _ua?.SetScreenContext("11_Global_Chat_Lounge", activeGameplay: false);
            RefreshChatSafeModeUi();
            RefreshChatFeedFromAws();
        }

        private void SwitchChatChannel(string channel)
        {
            _activeChatChannel = string.IsNullOrEmpty(channel) ? "global" : channel;
            NonogramSoundStudio.Instance?.PlayUiPop(1.05f);
            RefreshChatFeedFromAws();
        }

        private void ToggleChatSafeMode()
        {
            _isUnder13SafeChat = !_isUnder13SafeChat;
            SaveLocalPersistentState();
            NonogramSoundStudio.Instance?.PlayUiPop(1.06f);
            RefreshChatSafeModeUi();
        }

        private void RefreshChatSafeModeUi()
        {
            if (chatSafeModeButtonText != null)
                chatSafeModeButtonText.text = _isUnder13SafeChat ? "SAFE: ON (U13)" : "SAFE: OFF";
            if (chatMessageInput != null)
                chatMessageInput.interactable = !_isUnder13SafeChat && _chatEnabled;
            if (chatSendButton != null)
                chatSendButton.interactable = !_isUnder13SafeChat && _chatEnabled;
            if (chatStatusText != null)
                chatStatusText.text = !_chatEnabled
                    ? "Chat is temporarily paused by InkClash Moderators."
                    : _isUnder13SafeChat
                        ? "Under-13 Safe Chat ON: Preset Quick-Chat & Live Room Invites only!"
                        : "Live Safe Chat · Profanity & PII Filter Active · 1-Tap Report";
        }

        private void RefreshChatFeedFromAws()
        {
            if (chatHeaderSubtitle != null)
            {
                chatHeaderSubtitle.text = _activeChatChannel == "duel-invites"
                    ? "LIVE DUEL INVITES · TAP ANY CARD TO RACE FIRST-TO-SOLVE!"
                    : "GLOBAL ARENA CHAT · TAP ROOM INVITES TO RACE INSTANTLY";
            }

            if (_aws != null && _aws.IsOnlineConnected)
            {
                string reqChan = _activeChatChannel;
                _aws.FetchChatMessages(reqChan, 30, (ok, resp) =>
                {
                    if (ok && resp != null && reqChan == _activeChatChannel)
                    {
                        _chatEnabled = resp.enabled;
                        RefreshChatSafeModeUi();
                        _chatFeed.Clear();
                        if (resp.items != null) _chatFeed.AddRange(resp.items);
                        RenderChatMessages();
                    }
                });
                return;
            }

            if (_chatFeed.Count == 0)
            {
                _chatFeed.Add(new AwsChatMessageDto
                {
                    id = "offline-welcome",
                    channel = "global",
                    displayName = "EmperorKaito",
                    countryCode = "JP",
                    equippedCharId = "char_20_grandmaster_sumi",
                    kind = "quick",
                    text = "Reconnect to Global Cloud to chat live and join instant Room Code races!"
                });
            }
            RenderChatMessages();
        }

        private void SendChatInputMessage()
        {
            if (!_chatEnabled)
            {
                NonogramSoundStudio.Instance?.PlayMistakeKnock();
                if (chatStatusText != null) chatStatusText.text = "Global Chat is currently paused by moderators.";
                return;
            }
            if (_isUnder13SafeChat)
            {
                NonogramSoundStudio.Instance?.PlayMistakeKnock();
                if (chatStatusText != null) chatStatusText.text = "Safe Chat Mode allows preset Quick-Chat chips & Room Invites only!";
                return;
            }
            string raw = chatMessageInput != null ? chatMessageInput.text.Trim() : "";
            if (string.IsNullOrEmpty(raw)) return;
            if (chatMessageInput != null) chatMessageInput.text = "";

            SendChatPayload("text", raw);
        }

        private void SendQuickChatMessage(string presetText)
        {
            if (!_chatEnabled)
            {
                NonogramSoundStudio.Instance?.PlayMistakeKnock();
                return;
            }
            SendChatPayload("quick", presetText);
        }

        private void SendChatPayload(string kind, string text)
        {
            NonogramSoundStudio.Instance?.PlayEmotePop();
            if (_aws != null && _aws.IsOnlineConnected && !string.IsNullOrEmpty(_aws.AccessToken))
            {
                _aws.PostChatMessage(_activeChatChannel, kind, text, _isUnder13SafeChat, (ok, resp, err) =>
                {
                    if (ok && resp != null && resp.message != null)
                    {
                        if (chatStatusText != null) chatStatusText.text = "Sent live to Global Arena!";
                        bool exists = false;
                        for (int i = 0; i < _chatFeed.Count; i++)
                            if (_chatFeed[i].id == resp.message.id) { exists = true; break; }
                        if (!exists)
                        {
                            _chatFeed.Add(resp.message);
                            RenderChatMessages();
                        }
                    }
                    else
                    {
                        NonogramSoundStudio.Instance?.PlayMistakeKnock();
                        if (chatStatusText != null) chatStatusText.text = string.IsNullOrEmpty(err) ? "Message could not be sent." : err;
                    }
                });
                return;
            }
            if (chatStatusText != null) chatStatusText.text = "Offline — reconnect to Cloud to send live chat messages!";
        }

        private void PostActiveRoomInviteToGlobalChat()
        {
            if (string.IsNullOrEmpty(_activeRoomCode) || !_isHostingWaitingRoom)
            {
                NonogramSoundStudio.Instance?.PlayMistakeKnock();
                string msg = "Create a live room first in ROOM CODE RACE to drop a clickable battle invite!";
                if (friendRoomScreen != null && friendRoomScreen.activeSelf && friendRoomStatusText != null) friendRoomStatusText.text = msg;
                if (chatStatusText != null) chatStatusText.text = msg;
                return;
            }
            if (_aws == null || !_aws.IsOnlineConnected || string.IsNullOrEmpty(_aws.AccessToken))
            {
                if (chatStatusText != null) chatStatusText.text = "Reconnect to Cloud to post live room invites!";
                return;
            }
            NonogramSoundStudio.Instance?.PlayBrandChime();
            string targetChannel = chatLoungeScreen != null && chatLoungeScreen.activeSelf ? _activeChatChannel : "global";
            _aws.PostChatRoomInvite(targetChannel, _activeRoomCode, _isUnder13SafeChat, (ok, resp, err) =>
            {
                if (ok && resp != null && resp.message != null)
                {
                    string okMsg = $"Dropped LIVE Room {_activeRoomCode} invite into Global Chat!";
                    if (friendRoomStatusText != null) friendRoomStatusText.text = okMsg;
                    if (chatStatusText != null) chatStatusText.text = okMsg;
                    if (chatLoungeScreen != null && chatLoungeScreen.activeSelf)
                    {
                        _chatFeed.Add(resp.message);
                        RenderChatMessages();
                    }
                }
                else
                {
                    NonogramSoundStudio.Instance?.PlayMistakeKnock();
                    string failMsg = string.IsNullOrEmpty(err) ? "Could not post room invite." : err;
                    if (friendRoomStatusText != null) friendRoomStatusText.text = failMsg;
                    if (chatStatusText != null) chatStatusText.text = failMsg;
                }
            });
        }

        private void RenderChatMessages()
        {
            if (chatMessagesContent == null) return;
            ClearChildren(chatMessagesContent);

            for (int i = 0; i < _chatFeed.Count; i++)
            {
                var m = _chatFeed[i];
                bool isInvite = m.kind == "room_invite" && !string.IsNullOrEmpty(m.roomCode);
                bool isMe = _aws != null && !string.IsNullOrEmpty(_aws.UserId) && m.userId == _aws.UserId;

                var card = new GameObject($"ChatMsg_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface), typeof(LayoutElement));
                card.transform.SetParent(chatMessagesContent, false);
                card.GetComponent<LayoutElement>().preferredHeight = isInvite ? 136f : 106f;

                var surf = card.GetComponent<StudioCardSurface>();
                if (isInvite)
                {
                    surf.topColor = new Color(0.14f, 0.12f, 0.34f);
                    surf.bottomColor = new Color(0.08f, 0.08f, 0.22f);
                    surf.borderColor = new Color(0.62f, 0.42f, 0.99f);
                }
                else if (isMe)
                {
                    surf.topColor = new Color(0.90f, 0.95f, 1f);
                    surf.bottomColor = new Color(0.84f, 0.91f, 1f);
                    surf.borderColor = new Color(0.24f, 0.52f, 0.98f);
                }
                else
                {
                    surf.topColor = Color.white;
                    surf.bottomColor = new Color(0.96f, 0.97f, 0.99f);
                    surf.borderColor = new Color(0.84f, 0.88f, 0.94f);
                }
                surf.cornerRadius = 0.20f;
                surf.borderWidth = 0.010f;
                surf.ApplyMaterial();

                var rt = card.GetComponent<RectTransform>();

                var avGo = new GameObject("Av", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                avGo.transform.SetParent(card.transform, false);
                var avRt = avGo.GetComponent<RectTransform>();
                avRt.anchorMin = new Vector2(0.02f, 0.14f); avRt.anchorMax = new Vector2(0.14f, 0.86f);
                avRt.offsetMin = Vector2.zero; avRt.offsetMax = Vector2.zero;
                var avImg = avGo.GetComponent<Image>();
                avImg.sprite = LoadCharacterSprite(string.IsNullOrEmpty(m.equippedCharId) ? "char_01_kitsune_hiro" : m.equippedCharId);
                avImg.preserveAspect = true;
                avImg.raycastTarget = false;

                Color nameCol = isInvite ? new Color(0.99f, 0.82f, 0.26f) : new Color(0.145f, 0.388f, 0.922f);
                Color bodyCol = isInvite ? Color.white : new Color(0.08f, 0.12f, 0.20f);
                string headerStr = $"{(string.IsNullOrEmpty(m.displayName) ? "Master" : m.displayName)} [{(string.IsNullOrEmpty(m.countryCode) ? "GL" : m.countryCode)}]";

                var hdr = CreateTmpText(rt, "Hdr", headerStr, 18, _fontMono, nameCol, TextAlignmentOptions.MidlineLeft);
                hdr.rectTransform.anchorMin = new Vector2(0.15f, 0.62f); hdr.rectTransform.anchorMax = new Vector2(0.74f, 0.94f);
                hdr.rectTransform.offsetMin = Vector2.zero; hdr.rectTransform.offsetMax = Vector2.zero;

                var body = CreateTmpText(rt, "Body", m.text ?? "", 20, _fontBody, bodyCol, TextAlignmentOptions.MidlineLeft);
                body.rectTransform.anchorMin = new Vector2(0.15f, 0.08f); body.rectTransform.anchorMax = new Vector2(isInvite ? 0.68f : 0.80f, 0.64f);
                body.rectTransform.offsetMin = Vector2.zero; body.rectTransform.offsetMax = Vector2.zero;
                body.textWrappingMode = TextWrappingModes.Normal;

                if (isInvite)
                {
                    string inviteCode = m.roomCode;
                    var joinGo = new GameObject("JoinInviteBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface), typeof(Button), typeof(TactileBevelButton));
                    joinGo.transform.SetParent(card.transform, false);
                    var jrt = joinGo.GetComponent<RectTransform>();
                    jrt.anchorMin = new Vector2(0.70f, 0.16f); jrt.anchorMax = new Vector2(0.97f, 0.84f);
                    jrt.offsetMin = Vector2.zero; jrt.offsetMax = Vector2.zero;
                    var js = joinGo.GetComponent<StudioCardSurface>();
                    js.topColor = new Color(0.08f, 0.78f, 0.54f);
                    js.bottomColor = new Color(0.02f, 0.56f, 0.39f);
                    js.lipColor = new Color(0.01f, 0.36f, 0.24f);
                    js.lipHeight = 0.14f;
                    js.cornerRadius = 0.24f;
                    js.ApplyMaterial();
                    var jt = CreateTmpText(jrt, "Lbl", $"JOIN\n{inviteCode}", 17, _fontDisplay, Color.white, TextAlignmentOptions.Center);
                    StretchFull(jt.rectTransform, 4f);
                    var jBtn = joinGo.GetComponent<Button>();
                    jBtn.targetGraphic = joinGo.GetComponent<Image>();
                    jBtn.onClick.AddListener(() =>
                    {
                        if (roomJoinCodeInput != null) roomJoinCodeInput.text = inviteCode;
                        _activeRoomCode = inviteCode;
                        JoinFriendRoomByCodeOnAws(isDeepLink: false);
                    });
                }
                else if (!isMe && !string.IsNullOrEmpty(m.id) && m.id != "offline-welcome")
                {
                    string targetMsgId = m.id;
                    var repGo = new GameObject("ReportBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface), typeof(Button));
                    repGo.transform.SetParent(card.transform, false);
                    var rrt = repGo.GetComponent<RectTransform>();
                    rrt.anchorMin = new Vector2(0.81f, 0.24f); rrt.anchorMax = new Vector2(0.97f, 0.76f);
                    rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
                    var rs = repGo.GetComponent<StudioCardSurface>();
                    rs.topColor = new Color(0.98f, 0.90f, 0.92f);
                    rs.bottomColor = new Color(0.95f, 0.82f, 0.85f);
                    rs.borderColor = new Color(0.88f, 0.25f, 0.36f);
                    rs.cornerRadius = 0.28f;
                    rs.ApplyMaterial();
                    var rtTxt = CreateTmpText(rrt, "Lbl", "REPORT", 14, _fontDisplay, new Color(0.75f, 0.10f, 0.22f), TextAlignmentOptions.Center);
                    StretchFull(rtTxt.rectTransform, 2f);
                    var rBtn = repGo.GetComponent<Button>();
                    rBtn.targetGraphic = repGo.GetComponent<Image>();
                    rBtn.onClick.AddListener(() =>
                    {
                        _aws?.ReportChatMessage(targetMsgId, "Inappropriate chat content", (ok, _, err) =>
                        {
                            if (chatStatusText != null)
                                chatStatusText.text = ok ? "Message reported to InkClash Moderation Team!" : (err ?? "Report failed.");
                        });
                    });
                }
            }
        }

        private void ShowLobbyToast(string message)
        {
            if (lobbyToastText == null) return;
            if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
            _toastCoroutine = StartCoroutine(ToastRoutine(message));
        }

        private IEnumerator ToastRoutine(string msg)
        {
            lobbyToastText.gameObject.SetActive(true);
            lobbyToastText.text = msg;
            yield return new WaitForSecondsRealtime(3.2f);
            _toastCoroutine = null;
            string heroName = _roster?.GetEquipped()?.name ?? "Kitsune Hiro";
            lobbyToastText.text = $"Tap {heroName} to hear a jump & taunt!";
        }

        private static Sprite LoadCharacterSprite(string charId) => Resources.Load<Sprite>($"Art/Characters/{charId}");
        private static Sprite LoadTileSprite(string skinId) => Resources.Load<Sprite>($"Art/Tiles/{skinId}");
        private static void SetActiveSafe(GameObject go, bool active) { if (go != null) go.SetActive(active); }
        private static void ClearChildren(Transform parent) { for (int i = parent.childCount - 1; i >= 0; i--) Destroy(parent.GetChild(i).gameObject); }

        private static void StretchFull(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
        }

        private static TMP_Text CreateTmpText(RectTransform parent, string name, string content, float size, TMP_FontAsset font, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = content;
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.enableAutoSizing = false;
            t.raycastTarget = false;
            return t;
        }

        private static Color ParseHex(string hex, Color fallback) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
    }
}
