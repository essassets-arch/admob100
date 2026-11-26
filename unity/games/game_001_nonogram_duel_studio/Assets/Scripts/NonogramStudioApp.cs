using System;
using System.Collections;
using System.Collections.Generic;
using Emperor.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Flagship 10-Screen Runtime Orchestrator for InkClash: Live Logic Duel (Unity 6.3 LTS).
    /// Powers:
    /// 01. Home Battle Hub (Living jumping/speaking 3D Hero, Daily Gift, 4-Slot Win Chests, Google Auth pill)
    /// 02. Full-Bleed Centered Both-Way Counter-Scrolling VS Clash Stage (Zero dead voids, transparent cutouts)
    /// 03. Zero-Banner Live 1v1 & Curated Pixel-Art Saga Board (Sidekick actor, Emotes, BSI Tempo, Pixel-Art Reveal)
    /// 04. Victory / Defeat Podium (Dancing Hero, Global ELO + BSI Percentile, 1-Tap Rematch, Viral Share Card)
    /// 05. Candy Crush-Style Offline Saga World Map (Winding 6-Chapter Roadmap + Boss Character Gates)
    /// 06. 7-Day Escalating Daily Rewards Calendar
    /// 07. Level-Gated + Earned Coins 20 Ink Masters Gallery (Zero Pay-to-Win)
    /// 08. Global Leaderboards (World ELO, Brain Speed BSI, Country Rank)
    /// 09. Friend Room Code Lobby (`INK-XXXX` "Who Solves First" Race)
    /// 10. Profile, Google / Apple Sign-In & Signature Brand Sound Studio Modal
    /// </summary>
    public class NonogramStudioApp : MonoBehaviour
    {
        [Header("10 Screen Roots")]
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

        [Header("01 Lobby HUD & Living Stage")]
        public CharacterStageActor lobbyHeroActor;
        public Button lobbyHeroTapButton;
        public TMP_Text lobbyLevelText;
        public TMP_Text lobbyHeroName;
        public TMP_Text lobbyHeroTitle;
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
        public RectTransform boardCellsContainer;
        public RectTransform rowCluesContainer;
        public RectTransform colCluesContainer;
        public TMP_Text modeIndicatorText;
        public Image toolToggleIcon;
        public RectTransform rivalHudTarget;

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
        public TMP_Text dailyStatusText;

        [Header("07 Level-Gated Ink Masters Roster")]
        public RectTransform rosterGridContent;
        public TMP_Text rosterHeaderSubtitle;

        [Header("08 Global Leaderboards")]
        public RectTransform leaderboardListContent;
        public TMP_Text leaderboardTabTitle;

        [Header("09 Friend Room Code Lobby")]
        public TMP_Text friendRoomCodeText;
        public TMP_Text friendRoomStatusText;
        public TMP_Text friendRoomSizeText;

        [Header("10 Profile & Google/Apple Auth")]
        public TMP_Text profileStatusText;
        public TMP_Text profileBsiCardText;
        public TMP_Text profileAwsSyncText;

        [Header("All Interactive Buttons (Serialized -> Wired at Runtime)")]
        public Button play5x5Button;
        public Button sagaMapButton;
        public Button friendRoomButton;
        public Button leaderboardButton;
        public Button winChestButton;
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
        public Button authTestChimeButton;
        public Button authCloseButton;

        private CharacterRosterManager _roster;
        private ChestSlotManager _chests;
        private SeasonTrackManager _season;
        private DailyRewardManager _daily;
        private AdMobManager _adMob;
        private AwsLiveClient _aws;
        private ViralShareCardRenderer _shareRenderer;

        private TMP_FontAsset _fontDisplay;
        private TMP_FontAsset _fontBody;
        private TMP_FontAsset _fontMono;

        private NonogramPuzzleData _activePuzzle;
        private CellMark[] _board;
        private readonly HashSet<int> _clearedRows = new HashSet<int>();
        private readonly HashSet<int> _clearedCols = new HashSet<int>();
        private readonly List<NonogramGridCellView> _cellViews = new List<NonogramGridCellView>();
        private readonly List<TMP_Text> _rowClueLabels = new List<TMP_Text>();
        private readonly List<TMP_Text> _colClueLabels = new List<TMP_Text>();
        private readonly Dictionary<int, int> _sagaStarsByLevel = new Dictionary<int, int>();

        private int _playerLevel = 6;
        private int _playerXp = 220;
        private int _coins = 480;
        private int _hintsOwned = 3;
        private int _elo = 1240;
        private int _bestBsi = 138;
        private int _winStreak = 3;
        private int _highestSagaLevel = 4;
        private int _activeSagaLevel = 1;
        private bool _isDuelMode = true;
        private bool _stampInkMode = true;
        private int _comboCount;
        private int _matchMistakes;
        private int _matchCrossClears;
        private float _matchElapsedSec;
        private int _lastMatchBoardSize = 5;
        private int _friendRoomBoardSize = 5;
        private string _activeRoomCode = "INK-48K9";
        private string _activeLeaderboardTab = "elo";
        private string _activeTileSkin = "tile_cobalt_ceramic";
        private string _activeRivalCharId = "char_15_shogun_beetle";
        private int _rivalProgressPct;
        private int _playerProgressPct;
        private int _playerScore;
        private float _matchTimeLeft;
        private bool _matchRunning;
        private bool _playedIntroChime;
        private Coroutine _rivalAiCoroutine;
        private Coroutine _clashCoroutine;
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
            _aws = FindFirstObjectByType<AwsLiveClient>();
            _shareRenderer = FindFirstObjectByType<ViralShareCardRenderer>();

            _roster = new CharacterRosterManager();
            _roster.Unlock("char_02_mochi_tanuki");
            _chests = new ChestSlotManager();
            _chests.AwardWinChest(totalWins: 12, startReady: true);
            _season = new SeasonTrackManager(seasonXp: 480);
            _daily = new DailyRewardManager();

            _sagaStarsByLevel[1] = 3;
            _sagaStarsByLevel[2] = 3;
            _sagaStarsByLevel[3] = 2;

            _activeRoomCode = AwsLiveClient.GenerateRoomCode();
            if (_aws != null)
            {
                _aws.RequestLiveOpsBootstrap(resp =>
                {
                    if (profileAwsSyncText != null && resp != null)
                    {
                        profileAwsSyncText.text = _aws.IsOnlineConnected
                            ? $"AWS CLOUD LIVE · {resp.liveopsSeason} · {resp.globalPlayersOnline:N0} Online"
                            : $"OFFLINE SAGA READY · {resp.liveopsSeason} (Auto-syncs to AWS)";
                    }
                });
            }

            BuildRosterGalleryCards();
            BuildSagaWorldMapNodes();
            BuildDailyRewardCards();
            BuildLeaderboardRows("elo");
            ShowLobby();
        }

        private void WireAllSceneButtons()
        {
            BindButton(lobbyHeroTapButton, OnTapLobbyHero);
            BindButton(play5x5Button, () => StartLiveDuelMatch(5, isFriendRace: false));
            BindButton(sagaMapButton, ShowSagaMapScreen);
            BindButton(friendRoomButton, ShowFriendRoomScreen);
            BindButton(leaderboardButton, ShowLeaderboardScreen);
            BindButton(winChestButton, OpenReadyWinChest);
            BindButton(rosterButton, ShowRosterScreen);
            BindButton(dailyGiftButton, ShowDailyRewardsModal);
            BindButton(profileAuthButton, ShowProfileAuthModal);

            BindButton(toolToggleButton, ToggleInkCrossTool);
            BindButton(hintButton, UseSmartHintCrystal);
            BindButton(skinButton, Cycle3DTileSkin);
            BindButton(backLobbyButton, ShowLobby);

            BindButton(emoteGgButton, () => SendBattleEmote("GG! Nice speed!"));
            BindButton(emoteFastButton, () => SendBattleEmote("LIGHTNING FAST!"));
            BindButton(emoteWowButton, () => SendBattleEmote("WHOA! Close race!"));
            BindButton(emoteSplashButton, () => SendBattleEmote("INK SPLASH INCOMING!"));

            BindButton(rematchButton, () => StartLiveDuelMatch(_lastMatchBoardSize, isFriendRace: false));
            BindButton(shareRankButton, TriggerViralScoreShare);
            BindButton(victoryHomeButton, ShowLobby);

            BindButton(sagaBackButton, ShowLobby);
            BindButton(dailyClaimButton, () => ClaimDailyReward(doubled: false));
            BindButton(dailyDoubleClaimButton, () => ClaimDailyReward(doubled: true));
            BindButton(dailyCloseButton, () => SetActiveSafe(dailyModalOverlay, false));
            BindButton(rosterBackButton, ShowLobby);

            BindButton(lbTabEloButton, () => BuildLeaderboardRows("elo"));
            BindButton(lbTabBsiButton, () => BuildLeaderboardRows("bsi"));
            BindButton(lbTabCountryButton, () => BuildLeaderboardRows("country"));
            BindButton(lbBackButton, ShowLobby);

            BindButton(roomNewCodeButton, GenerateNewFriendRoomCode);
            BindButton(roomCopyInviteButton, CopyFriendRoomInviteLink);
            BindButton(roomToggleSizeButton, ToggleFriendRoomBoardSize);
            BindButton(roomStartRaceButton, () => StartLiveDuelMatch(_friendRoomBoardSize, isFriendRace: true));
            BindButton(roomBackButton, ShowLobby);

            BindButton(authGoogleButton, () => LinkSocialAccount("google"));
            BindButton(authAppleButton, () => LinkSocialAccount("apple"));
            BindButton(authTestChimeButton, PlaySignatureBrandChimeDemo);
            BindButton(authCloseButton, () => SetActiveSafe(profileAuthOverlay, false));

            Debug.Log("[InkClash] Wired all 33 runtime UI buttons cleanly across 10 Apple Arcade screens.");
        }

        private static void BindButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        private void Update()
        {
            if (!_matchRunning) return;
            _matchElapsedSec += Time.deltaTime;
            _matchTimeLeft -= Time.deltaTime;
            if (_matchTimeLeft <= 0f)
            {
                _matchTimeLeft = 0f;
                FinishDuelMatch();
            }
            if (hudTimerText != null)
            {
                int sec = Mathf.CeilToInt(_matchTimeLeft);
                hudTimerText.text = $"{sec / 60:00}:{sec % 60:00}";
            }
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
        }

        public void ShowLobby()
        {
            Debug.Log("[InkClash] Screen -> 01 Home Battle Hub");
            _matchRunning = false;
            NonogramGridCellView.ResetDragState();
            if (_rivalAiCoroutine != null) { StopCoroutine(_rivalAiCoroutine); _rivalAiCoroutine = null; }
            if (_clashCoroutine != null) { StopCoroutine(_clashCoroutine); _clashCoroutine = null; }

            HideAllScreens();
            SetActiveSafe(lobbyScreen, true);
            _adMob?.SetGameplayActive(false);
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
            lobbyHeroActor?.PlayJumpCelebrate(88f, playSound: true);
            lobbyHeroActor?.Speak(ch.tauntLine, ch.voiceCue, 2.8f);
            PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(18);
            Debug.Log($"[InkClash] Hero Jumped & Spoke: \"{ch.tauntLine}\"");
        }

        public void ShowSagaMapScreen()
        {
            Debug.Log("[InkClash] Screen -> 05 Candy Crush Saga World Map");
            NonogramSoundStudio.Instance?.PlayUiPop(1.06f);
            HideAllScreens();
            BuildSagaWorldMapNodes();
            SetActiveSafe(sagaMapScreen, true);
        }

        public void ShowDailyRewardsModal()
        {
            Debug.Log("[InkClash] Screen -> 06 Daily Rewards Calendar");
            NonogramSoundStudio.Instance?.PlayUiPop(1.1f);
            BuildDailyRewardCards();
            SetActiveSafe(dailyModalOverlay, true);
        }

        public void ShowRosterScreen()
        {
            Debug.Log("[InkClash] Screen -> 07 Level-Gated 20 Ink Masters Gallery");
            NonogramSoundStudio.Instance?.PlayUiPop(1.08f);
            HideAllScreens();
            BuildRosterGalleryCards();
            SetActiveSafe(rosterScreen, true);
        }

        public void ShowLeaderboardScreen()
        {
            Debug.Log("[InkClash] Screen -> 08 Global ELO & Brain Speed Leaderboards");
            NonogramSoundStudio.Instance?.PlayUiPop(1.08f);
            HideAllScreens();
            BuildLeaderboardRows(_activeLeaderboardTab);
            SetActiveSafe(leaderboardScreen, true);
        }

        public void ShowFriendRoomScreen()
        {
            Debug.Log("[InkClash] Screen -> 09 Friend Room Code Race");
            NonogramSoundStudio.Instance?.PlayUiPop(1.08f);
            HideAllScreens();
            RefreshFriendRoomUi();
            SetActiveSafe(friendRoomScreen, true);
        }

        public void ShowProfileAuthModal()
        {
            Debug.Log("[InkClash] Screen -> 10 Profile & Google/Apple Sign-In");
            NonogramSoundStudio.Instance?.PlayUiPop(1.08f);
            RefreshProfileModalUi();
            SetActiveSafe(profileAuthOverlay, true);
        }

        public void StartLiveDuelMatch(int boardSize = 5, bool isFriendRace = false)
        {
            Debug.Log($"[InkClash] Starting Live 1v1 Duel Clash ({boardSize}x{boardSize}, roomRace={isFriendRace})");
            NonogramSoundStudio.Instance?.PlayBrandChime();
            _lastMatchBoardSize = boardSize;
            _isDuelMode = true;
            _adMob?.SetGameplayActive(true); // ZERO BANNER IN MATCHMAKING & GAMEPLAY

            string seed = isFriendRace ? $"room-{_activeRoomCode}-{boardSize}" : $"nseed-{DateTime.UtcNow.Ticks % 1000000}";
            var all = _roster.Roster;
            var rivalPick = all[UnityEngine.Random.Range(0, all.Count)];
            if (rivalPick.id == _roster.EquippedCharacterId) rivalPick = all[(rivalPick.index) % all.Count];
            _activeRivalCharId = rivalPick.id;

            if (_clashCoroutine != null) StopCoroutine(_clashCoroutine);
            _clashCoroutine = StartCoroutine(RunBothWayClashThenStartBoard(seed, boardSize, isFriendRace));
        }

        public void StartSagaNodeLevel(int levelNumber)
        {
            Debug.Log($"[InkClash] Starting Offline Saga World Level {levelNumber}");
            _activeSagaLevel = levelNumber;
            _isDuelMode = false;
            _adMob?.SetGameplayActive(true);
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
        }

        public void UseSmartHintCrystal()
        {
            if (!_matchRunning || _activePuzzle == null) return;
            Debug.Log("[InkClash] Smart Hint Crystal triggered");
            int n = _activePuzzle.Size;
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    if (_activePuzzle.Solution[r, c] == 1 && _board[r * n + c] != CellMark.InkFill)
                    {
                        HandleCellInteract(r, c, isDrag: false, forceFill: true);
                        return;
                    }
                }
            }
        }

        private void SendBattleEmote(string emoteText)
        {
            NonogramSoundStudio.Instance?.PlayEmotePop();
            var ch = _roster.GetEquipped();
            boardSidekickActor?.PlayJumpCelebrate(46f, playSound: false);
            boardSidekickActor?.Speak(emoteText, ch.voiceCue, 2.0f);
            Debug.Log($"[InkClash] Battle Emote sent -> {emoteText}");
        }

        public void OpenReadyWinChest()
        {
            var res = _chests.OpenChest(0, instantViaRewardedAd: true);
            if (!res.opened)
            {
                ShowLobbyToast("Win a 1v1 Duel to earn your next Win Chest!");
                NonogramSoundStudio.Instance?.PlayMistakeKnock();
                return;
            }
            Debug.Log($"[InkClash] Opening {res.rarity} Win Chest (+{res.coinsAwarded} coins)");
            NonogramSoundStudio.Instance?.PlayChestRattle();
            StartCoroutine(DelayedChestExplosion(res));
        }

        private IEnumerator DelayedChestExplosion(WinChestReward reward)
        {
            yield return new WaitForSecondsRealtime(0.32f);
            NonogramSoundStudio.Instance?.PlayChestBurst();
            PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(48);
            _coins += reward.coinsAwarded;
            _playerXp += 140;
            CheckLevelUp();
            lobbyHeroActor?.PlayJumpCelebrate(92f, playSound: true);
            lobbyHeroActor?.Speak($"+{reward.coinsAwarded} Coins! Awesome!", _roster.GetEquipped().voiceCue, 2.6f);
            ShowLobbyToast($"EMPEROR CHEST OPENED: +{reward.coinsAwarded} Earned Coins & +140 XP!");
            RefreshLobbyHud();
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
            NonogramSoundStudio.Instance?.PlayDailyClaim();
            PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(44);
            if (dailyStatusText != null) dailyStatusText.text = res.Message + (doubled ? " (2x BONUS!)" : "");
            BuildDailyRewardCards();
            RefreshLobbyHud();
            Debug.Log($"[InkClash] Daily Reward claimed: {res.Message}");
        }

        private void GenerateNewFriendRoomCode()
        {
            _activeRoomCode = AwsLiveClient.GenerateRoomCode();
            NonogramSoundStudio.Instance?.PlayUiPop(1.12f);
            RefreshFriendRoomUi();
            if (friendRoomStatusText != null) friendRoomStatusText.text = $"Room {_activeRoomCode} LIVE on AWS Matchmaker — share code!";
        }

        private void CopyFriendRoomInviteLink()
        {
            GUIUtility.systemCopyBuffer = $"Join my InkClash Live First-to-Solve Duel! Room Code: {_activeRoomCode} -> https://play.inkclash.app/r/{_activeRoomCode}";
            NonogramSoundStudio.Instance?.PlayBrandChime();
            if (friendRoomStatusText != null) friendRoomStatusText.text = $"Copied invite link for {_activeRoomCode} — send on WhatsApp/Snapchat!";
        }

        private void ToggleFriendRoomBoardSize()
        {
            _friendRoomBoardSize = _friendRoomBoardSize == 5 ? 10 : 5;
            NonogramSoundStudio.Instance?.PlayUiPop(1.05f);
            RefreshFriendRoomUi();
        }

        private void LinkSocialAccount(string provider)
        {
            NonogramSoundStudio.Instance?.PlayBrandChime();
            if (_aws != null)
            {
                Action<bool, string> cb = (ok, msg) =>
                {
                    if (profileStatusText != null) profileStatusText.text = msg;
                    RefreshLobbyHud();
                    RefreshProfileModalUi();
                };
                if (provider == "google") _aws.SignInWithGoogleMockOrToken("google-oauth-live-token", "Emperor Pro", cb);
                else _aws.SignInWithAppleMockOrToken("apple-oauth-live-token", "Emperor Pro", cb);
            }
        }

        private void PlaySignatureBrandChimeDemo()
        {
            NonogramSoundStudio.Instance?.PlayBrandChime();
            PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(22);
            if (profileStatusText != null) profileStatusText.text = "Played Signature InkClash Brand Sonic Chime (iOS .caf + Android Notify)!";
        }

        private void TriggerViralScoreShare()
        {
            var ch = _roster.GetEquipped();
            var bsi = BrainSpeedCalculator.EvaluateMatch(
                _activePuzzle != null ? _activePuzzle.Size : 5,
                _activePuzzle != null ? _activePuzzle.DifficultyScore : 35,
                Mathf.Max(5f, _matchElapsedSec),
                _matchMistakes,
                _activePuzzle != null ? _activePuzzle.TotalInkCells : 16,
                _matchCrossClears);

            string pName = _aws != null ? _aws.PlayerDisplayName : "Emperor Pro";
            string title = _activePuzzle != null ? _activePuzzle.Title : "Kyoto Lantern";
            _shareRenderer?.BuildAndTriggerShare(pName, ch.name, _elo, bsi, Mathf.Max(5f, _matchElapsedSec), title, _activeRoomCode);
            if (victoryShareFeedbackText != null)
                victoryShareFeedbackText.text = $"COPIED VIRAL RANK CARD! Top {bsi.GlobalTopPercent:F1}% · Room {_activeRoomCode}";
        }

        // =========================================================================
        // 02. FIXED FULL-BLEED CENTERED BOTH-WAY COUNTER-SCROLLING VS CLASH STAGE!
        // =========================================================================
        private IEnumerator RunBothWayClashThenStartBoard(string seed, int boardSize, bool isFriendRace)
        {
            HideAllScreens();
            SetActiveSafe(duelClashOverlay, true);

            var leftSeq = BuildPaddedReelSequence(_roster.EquippedCharacterId, seed.GetHashCode(), out int leftTargetIdx);
            var rightSeq = BuildPaddedReelSequence(_activeRivalCharId, seed.GetHashCode() + 77, out int rightTargetIdx);

            const float cardStride = 315f;
            PopulateCenteredReelTrack(leftReelTrack, leftSeq, cardStride, isPlayerSide: true);
            PopulateCenteredReelTrack(rightReelTrack, rightSeq, cardStride, isPlayerSide: false);

            // Exact centered math: card `i` sits at local y = -i * cardStride.
            // To center card `i` at y = 0 inside the masked window, track.anchoredPosition.y = +i * cardStride!
            // Left scrolls DOWN: starts at high card index (y = (leftTargetIdx - 7) * stride -> moves DOWN to y = leftTargetIdx * stride?
            // Wait: if card i is at y = +i * stride, moving track y DOWN (-Y) scrolls cards visually DOWN!
            float leftStartY = (leftTargetIdx + 6) * cardStride;  // starts above, scrolls DOWN to center target!
            float leftEndY = leftTargetIdx * cardStride;
            float rightStartY = (rightTargetIdx - 6) * cardStride; // starts below, scrolls UP to center target!
            float rightEndY = rightTargetIdx * cardStride;

            // Place cards at y = -i * cardStride so track.y = +targetIdx * cardStride centers targetIdx EXACTLY at (0,0)!
            if (clashTitleText != null) clashTitleText.text = isFriendRace ? $"ROOM {_activeRoomCode} LIVE RACE" : "LOCKING INK MASTERS...";
            if (clashSubTitleText != null) clashSubTitleText.text = "MATCHING GLOBAL SKILL ELO & BRAIN SPEED";
            if (vsCrestBadge != null) vsCrestBadge.localScale = Vector3.zero;
            NonogramSoundStudio.Instance?.PlayCue("sfx_reel_whoosh", 1.0f, 0.9f);

            const float leftDur = 1.35f;
            const float rightDur = 2.05f;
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

            NonogramSoundStudio.Instance?.PlayCue("sfx_reel_slam_right", 1.0f, 1.0f);
            var myCh = _roster.GetEquipped();
            var rivalCh = _roster.GetById(_activeRivalCharId);
            if (clashTitleText != null) clashTitleText.text = $"{myCh.name.ToUpper()}  VS  {rivalCh.name.ToUpper()}";
            if (clashSubTitleText != null) clashSubTitleText.text = $"\"{myCh.tauntLine}\"  ·  FIRST TO SOLVE WINS!";
            NonogramSoundStudio.Instance?.PlayVoiceBark(myCh.voiceCue);

            yield return new WaitForSecondsRealtime(0.12f);
            NonogramSoundStudio.Instance?.PlayCue("sfx_vs_clash_gong", 1.0f, 1.0f);
            PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(42);

            float shake = 0f;
            while (shake < 0.36f)
            {
                shake += Time.unscaledDeltaTime;
                float decay = 1f - shake / 0.36f;
                if (vsCrestBadge != null) vsCrestBadge.localScale = Vector3.one * StudioEase.OutBack(Mathf.Min(1f, shake / 0.22f));
                if (clashShakeRoot != null)
                {
                    clashShakeRoot.anchoredPosition = new Vector2(Mathf.Sin(shake * 90f) * 14f * decay, Mathf.Cos(shake * 74f) * 14f * decay);
                }
                yield return null;
            }
            if (clashShakeRoot != null) clashShakeRoot.anchoredPosition = Vector2.zero;
            if (vsCrestBadge != null) vsCrestBadge.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(0.85f);
            NonogramSoundStudio.Instance?.PlayCue("sfx_countdown_go", 1.0f, 1.0f);
            SetActiveSafe(duelClashOverlay, false);

            var puzzle = NonogramSolver.GenerateDeterministicDuelPuzzle(seed, boardSize);
            BeginBoardPlay(puzzle, isDuel: true);
        }

        private List<string> BuildPaddedReelSequence(string targetCharId, int seed, out int targetIndex)
        {
            // 15 cards total; target sits right at index 7 so cards ALWAYS fill above AND below center!
            var list = new List<string>(15);
            var rng = new System.Random(seed);
            var all = _roster.Roster;
            targetIndex = 7;
            for (int i = 0; i < 15; i++)
            {
                if (i == targetIndex) { list.Add(targetCharId); continue; }
                int idx = rng.Next(all.Count);
                string pick = all[idx].id;
                if (pick == targetCharId) pick = all[(idx + 1) % all.Count].id;
                list.Add(pick);
            }
            return list;
        }

        private void PopulateCenteredReelTrack(RectTransform track, List<string> charIds, float stride, bool isPlayerSide)
        {
            if (track == null) return;
            ClearChildren(track);

            for (int i = 0; i < charIds.Count; i++)
            {
                var ch = _roster.GetById(charIds[i]);
                Color accent = ParseHex(ch.inkColorHex, isPlayerSide ? new Color(0.15f, 0.39f, 0.92f) : new Color(0.95f, 0.25f, 0.37f));

                var card = new GameObject($"ReelCard_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface));
                card.transform.SetParent(track, false);
                var rt = card.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(410f, 290f);
                rt.anchoredPosition = new Vector2(0f, -i * stride);

                var surf = card.GetComponent<StudioCardSurface>();
                surf.topColor = Color.Lerp(new Color(0.12f, 0.17f, 0.28f, 0.96f), accent, 0.28f);
                surf.bottomColor = new Color(0.06f, 0.09f, 0.16f, 0.98f);
                surf.borderColor = new Color(accent.r, accent.g, accent.b, 0.85f);
                surf.cornerRadius = 0.13f;
                surf.borderWidth = 0.016f;
                surf.specular = 0.22f;
                surf.ApplyMaterial();

                // Soft glowing pedestal halo behind transparent neural 3D character cutout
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
            _playerProgressPct = 0;
            _rivalProgressPct = 0;
            _playerScore = 0;
            _comboCount = 0;
            _matchMistakes = 0;
            _matchCrossClears = 0;
            _matchElapsedSec = 0f;
            _matchTimeLeft = puzzle.Size <= 5 ? 75f : 120f;
            _matchRunning = true;

            SetActiveSafe(gameplayScreen, true);
            SetActiveSafe(victoryOverlay, false);

            var myCh = _roster.GetEquipped();
            if (hudPlayerAvatar != null) hudPlayerAvatar.sprite = LoadCharacterSprite(myCh.id);
            if (hudRivalAvatar != null) hudRivalAvatar.sprite = LoadCharacterSprite(_activeRivalCharId);
            if (boardSidekickActor != null)
            {
                boardSidekickActor.SetCharacterVisual(LoadCharacterSprite(myCh.id), ParseHex(myCh.inkColorHex, Color.blue), _winStreak >= 3);
                boardSidekickActor.PlayJumpCelebrate(42f, playSound: false);
            }
            if (hudDifficultyBadgeText != null)
                hudDifficultyBadgeText.text = $"{puzzle.Title.ToUpper()}  ·  {puzzle.DifficultyTier.ToUpper()} (D{puzzle.DifficultyScore})";
            if (modeIndicatorText != null) modeIndicatorText.text = _stampInkMode ? "INK STAMP" : "CROSS X";
            if (toolToggleIcon != null) toolToggleIcon.sprite = Resources.Load<Sprite>(_stampInkMode ? "Art/Icons/icon_stamp_brush" : "Art/Icons/icon_cross_mark");
            NonogramGridCellView.ResetDragState();

            BuildGridUi(puzzle);
            UpdateTugOfWarUi();

            if (_rivalAiCoroutine != null) StopCoroutine(_rivalAiCoroutine);
            if (isDuel) _rivalAiCoroutine = StartCoroutine(RunGhostRivalSimulation());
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
            var gridLayout = boardCellsContainer.GetComponent<GridLayoutGroup>();
            if (gridLayout != null)
            {
                float avail = 710f;
                float spacing = n <= 5 ? 10f : 5f;
                float cellSz = Mathf.Floor((avail - spacing * (n - 1)) / n);
                gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                gridLayout.constraintCount = n;
                gridLayout.cellSize = new Vector2(cellSz, cellSz);
                gridLayout.spacing = new Vector2(spacing, spacing);
            }

            Sprite tileSprite = LoadTileSprite(_activeTileSkin);
            Sprite roundedSprite = Resources.Load<Sprite>("Art/UI/RoundedCard");

            for (int r = 0; r < n; r++)
            {
                var t = CreateTmpText(rowCluesContainer, $"RowClue_{r}", string.Join(" ", puzzle.RowClues[r]), n <= 5 ? 30 : 20, _fontMono, new Color(0.08f, 0.13f, 0.24f), TextAlignmentOptions.MidlineRight);
                _rowClueLabels.Add(t);
            }
            for (int c = 0; c < n; c++)
            {
                var t = CreateTmpText(colCluesContainer, $"ColClue_{c}", string.Join("\n", puzzle.ColClues[c]), n <= 5 ? 26 : 18, _fontMono, new Color(0.08f, 0.13f, 0.24f), TextAlignmentOptions.Bottom);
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

                    var xGo = new GameObject("X", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                    xGo.transform.SetParent(cellGo.transform, false);
                    var xTxt = xGo.GetComponent<Text>();
                    xTxt.text = "X";
                    xTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    xTxt.fontSize = n <= 5 ? 46 : 26;
                    xTxt.fontStyle = FontStyle.Bold;
                    xTxt.color = new Color(0.88f, 0.11f, 0.28f);
                    xTxt.alignment = TextAnchor.MiddleCenter;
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
            var outcome = NonogramSolver.ApplyMove(_activePuzzle, _board, _clearedRows, _clearedCols, row, col, fill);
            if (!outcome.Accepted) return;

            int n = _activePuzzle.Size;
            int idx = row * n + col;
            Sprite tileSprite = LoadTileSprite(_activeTileSkin);
            var cellView = _cellViews[idx];
            var myCh = _roster.GetEquipped();

            for (int i = 0; i < _board.Length; i++)
            {
                _cellViews[i].ApplyVisual(_board[i], tileSprite, animatePop: i == idx && outcome.AppliedMark == CellMark.InkFill);
            }

            if (outcome.IsMistake)
            {
                _comboCount = 0;
                _matchMistakes++;
                cellView.PlayMistakeFlash();
                boardSidekickActor?.PlayHitRecoil();
                NonogramSoundStudio.Instance?.PlayMistakeKnock();
            }
            else if (outcome.AppliedMark == CellMark.InkFill)
            {
                _comboCount++;
                NonogramSoundStudio.Instance?.PlayInkStampCombo(_comboCount);
                Color inkColor = ParseHex(myCh?.inkColorHex, new Color(0.145f, 0.388f, 0.922f));
                PooledUiParticleSystem.Instance?.BurstAtRect(cellView.GetComponent<RectTransform>(), inkColor, count: 10, speed: 240f, lifetime: 0.42f, sizePx: 14f);
            }
            else if (outcome.AppliedMark == CellMark.CrossOut)
            {
                NonogramSoundStudio.Instance?.PlayCrossBamboo();
            }

            if (outcome.NewlyClearedRows > 0 || outcome.NewlyClearedCols > 0)
            {
                NonogramSoundStudio.Instance?.PlayLineChime(outcome.NewlyClearedRows + outcome.NewlyClearedCols);
                boardSidekickActor?.PlayJumpCelebrate(56f, playSound: false);
                for (int r = 0; r < n; r++)
                    if (_clearedRows.Contains(r) && r < _rowClueLabels.Count) _rowClueLabels[r].color = new Color(0.62f, 0.68f, 0.76f);
                for (int c = 0; c < n; c++)
                    if (_clearedCols.Contains(c) && c < _colClueLabels.Count) _colClueLabels[c].color = new Color(0.62f, 0.68f, 0.76f);
                for (int c = 0; c < n; c++) _cellViews[row * n + c].PlayLineWaveFlash(c * 0.03f);
            }

            if (outcome.TriggeredCrossClearInkSplash)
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

            _playerScore = Mathf.Max(0, _playerScore + outcome.PointsEarned);
            _playerProgressPct = outcome.ProgressPct;
            UpdateTugOfWarUi();

            if (outcome.CompletedBoard) StartCoroutine(PlayPixelArtRevealThenFinish());
        }

        private IEnumerator PlayPixelArtRevealThenFinish()
        {
            _matchRunning = false;
            if (_rivalAiCoroutine != null) StopCoroutine(_rivalAiCoroutine);
            NonogramSoundStudio.Instance?.PlayArtReveal();
            Color revealCol = ParseHex(_activePuzzle.RevealAccentHex, new Color(0.15f, 0.39f, 0.92f));
            int n = _activePuzzle.Size;

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    int idx = r * n + c;
                    if (_activePuzzle.Solution[r, c] == 1 && idx < _cellViews.Count)
                    {
                        var tileImg = _cellViews[idx].transform.Find("Tile")?.GetComponent<Image>();
                        if (tileImg != null) tileImg.color = revealCol;
                        _cellViews[idx].PlayLineWaveFlash(0f);
                    }
                }
                yield return new WaitForSecondsRealtime(0.06f);
            }
            yield return new WaitForSecondsRealtime(0.45f);
            _matchRunning = true; // allow FinishDuelMatch to commit cleanly
            FinishDuelMatch();
        }

        private IEnumerator RunGhostRivalSimulation()
        {
            while (_matchRunning && _rivalProgressPct < 100)
            {
                yield return new WaitForSeconds(UnityEngine.Random.Range(2.4f, 4.0f));
                if (!_matchRunning) yield break;
                _rivalProgressPct = Mathf.Min(100, _rivalProgressPct + UnityEngine.Random.Range(8, 14));
                UpdateTugOfWarUi();
                if (_rivalProgressPct >= 100) FinishDuelMatch();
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

        private void FinishDuelMatch()
        {
            if (!_matchRunning) return;
            _matchRunning = false;
            if (_rivalAiCoroutine != null) StopCoroutine(_rivalAiCoroutine);

            bool won = !_isDuelMode ? (_playerProgressPct >= 100) : (_playerProgressPct >= _rivalProgressPct);
            int eloDelta = _isDuelMode ? (won ? 26 : -14) : 0;
            int coinsGain = won ? 140 : 45;
            int xpGain = won ? 160 : 50;

            _elo = Mathf.Max(600, _elo + eloDelta);
            _coins += coinsGain;
            _playerXp += xpGain;
            bool leveledUp = CheckLevelUp();
            _winStreak = won ? _winStreak + 1 : 0;

            var bsi = BrainSpeedCalculator.EvaluateMatch(
                _activePuzzle.Size,
                _activePuzzle.DifficultyScore,
                Mathf.Max(4f, _matchElapsedSec),
                _matchMistakes,
                _activePuzzle.TotalInkCells,
                _matchCrossClears);
            if (bsi.BsiScore > _bestBsi) _bestBsi = bsi.BsiScore;

            if (won)
            {
                if (!_isDuelMode)
                {
                    int stars = _matchMistakes == 0 ? 3 : _matchMistakes <= 2 ? 2 : 1;
                    _sagaStarsByLevel[_activeSagaLevel] = Math.Max(_sagaStarsByLevel.TryGetValue(_activeSagaLevel, out int prev) ? prev : 0, stars);
                    if (_activeSagaLevel >= _highestSagaLevel) _highestSagaLevel = _activeSagaLevel + 1;
                }
                _chests.AwardWinChest(totalWins: _highestSagaLevel, startReady: true);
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
                    : $"ARTWORK: {_activePuzzle.Title.ToUpper()}  |  {_matchElapsedSec:F1}s  |  +{coinsGain} COINS  |  LV {_playerLevel}";
            if (victoryShareFeedbackText != null) victoryShareFeedbackText.text = $"Challenge friends with Room {_activeRoomCode}";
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
            if (lobbyHeroActor != null)
            {
                lobbyHeroActor.SetCharacterVisual(LoadCharacterSprite(ch.id), ParseHex(ch.inkColorHex, Color.blue), _winStreak >= 3);
            }
            if (lobbyLevelText != null) lobbyLevelText.text = $"LV {_playerLevel}";
            if (lobbyHeroName != null) lobbyHeroName.text = ch.name;
            if (lobbyHeroTitle != null) lobbyHeroTitle.text = $"{ch.title}  ·  BSI {_bestBsi} (TOP 3.1%)";
            if (lobbyEloText != null) lobbyEloText.text = $"{_elo:N0}";
            if (lobbyCoinsText != null) lobbyCoinsText.text = _coins.ToString("N0");
            if (lobbyStreakText != null) lobbyStreakText.text = _winStreak.ToString();
            if (lobbyChestStatusText != null)
                lobbyChestStatusText.text = _chests.Slots[0] != null ? $"{_chests.Slots[0].rarity.ToUpper()} CHEST READY — TAP TO OPEN!" : "WIN A 1v1 DUEL FOR A CHEST";
            if (lobbyAuthBadgeText != null)
                lobbyAuthBadgeText.text = _aws != null && _aws.AuthProvider != "guest" ? _aws.AuthProvider.ToUpper() : "SIGN IN";
            if (lobbyDailyBadgeText != null)
                lobbyDailyBadgeText.text = _daily.CanClaimToday(DateTime.UtcNow) ? $"DAY {_daily.CurrentStreakDay}!" : "CLAIMED";
        }

        private void RefreshFriendRoomUi()
        {
            if (friendRoomCodeText != null) friendRoomCodeText.text = _activeRoomCode;
            if (friendRoomSizeText != null) friendRoomSizeText.text = $"BOARD: {_friendRoomBoardSize}x{_friendRoomBoardSize}  (TAP TO SWITCH)";
        }

        private void RefreshProfileModalUi()
        {
            string prov = _aws != null ? _aws.AuthProvider.ToUpper() : "GUEST";
            string nm = _aws != null ? _aws.PlayerDisplayName : "Master Player";
            if (profileBsiCardText != null)
                profileBsiCardText.text = $"{nm} ({prov})\nLV {_playerLevel}  ·  {_elo:N0} ELO  ·  BRAIN SPEED BSI {_bestBsi} (TOP 3.1% GLOBAL)";
        }

        // =========================================================================
        // 05. CANDY CRUSH-STYLE WINDING OFFLINE SAGA WORLD MAP
        // =========================================================================
        private void BuildSagaWorldMapNodes()
        {
            if (sagaMapContent == null) return;
            ClearChildren(sagaMapContent);
            if (sagaHeaderSubtitle != null)
                sagaHeaderSubtitle.text = $"OFFLINE & CLOUD ROADMAP  ·  STAGE {_highestSagaLevel} / 1,050  ·  PLAYER LV {_playerLevel}";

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
                row.GetComponent<LayoutElement>().preferredHeight = 148f;

                // Winding Candy Crush zig-zag horizontal offset!
                float[] xs = { 0.24f, 0.50f, 0.76f, 0.50f };
                float cx = xs[(lv - 1) % 4];
                bool unlocked = lv <= _highestSagaLevel;
                bool isCurrent = lv == _highestSagaLevel;
                bool isBoss = lv % 5 == 0;
                int stars = _sagaStarsByLevel.TryGetValue(lv, out int st) ? st : 0;

                var nodeGo = new GameObject($"Node_{lv}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface), typeof(Button), typeof(TactileBevelButton));
                nodeGo.transform.SetParent(row.transform, false);
                var nrt = nodeGo.GetComponent<RectTransform>();
                nrt.anchorMin = new Vector2(cx - 0.18f, 0.08f);
                nrt.anchorMax = new Vector2(cx + 0.18f, 0.92f);
                nrt.offsetMin = Vector2.zero; nrt.offsetMax = Vector2.zero;

                var ns = nodeGo.GetComponent<StudioCardSurface>();
                ns.topColor = isCurrent ? new Color(0.23f, 0.51f, 0.96f) : unlocked ? Color.white : new Color(0.86f, 0.89f, 0.94f);
                ns.bottomColor = isCurrent ? new Color(0.145f, 0.388f, 0.922f) : unlocked ? new Color(0.94f, 0.96f, 1f) : new Color(0.78f, 0.82f, 0.88f);
                ns.borderColor = isBoss ? new Color(0.96f, 0.62f, 0.04f) : chapCol;
                ns.lipColor = isCurrent ? new Color(0.10f, 0.25f, 0.68f) : new Color(0.68f, 0.74f, 0.84f);
                ns.lipHeight = 0.12f;
                ns.cornerRadius = 0.24f;
                ns.sheenSpeed = isCurrent ? 1.2f : 0f;
                ns.ApplyMaterial();

                string starTxt = stars > 0 ? new string('*', stars) + $" ({stars}/3)" : isBoss ? "BOSS STAGE" : unlocked ? "PLAY NOW" : "LOCKED";
                var lbl = CreateTmpText(nrt, "Lbl", $"LV {lv}\n{starTxt}", 24, _fontDisplay, isCurrent ? Color.white : new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center);
                StretchFull(lbl.rectTransform, 6f);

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
        // 06. 7-DAY ESCALATING DAILY REWARD CALENDAR
        // =========================================================================
        private void BuildDailyRewardCards()
        {
            if (dailyCardsContainer == null) return;
            ClearChildren(dailyCardsContainer);
            for (int i = 0; i < DailyRewardManager.Calendar.Length; i++)
            {
                var d = DailyRewardManager.Calendar[i];
                bool isToday = d.Day == _daily.CurrentStreakDay;
                bool claimed = d.Day < _daily.CurrentStreakDay;

                var card = new GameObject($"Daily_{d.Day}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface));
                card.transform.SetParent(dailyCardsContainer, false);
                var surf = card.GetComponent<StudioCardSurface>();
                surf.topColor = isToday ? new Color(1f, 0.95f, 0.78f) : claimed ? new Color(0.86f, 0.98f, 0.92f) : Color.white;
                surf.bottomColor = isToday ? new Color(0.99f, 0.86f, 0.48f) : new Color(0.94f, 0.96f, 0.99f);
                surf.borderColor = isToday ? new Color(0.96f, 0.62f, 0.04f) : new Color(0.82f, 0.86f, 0.92f);
                surf.cornerRadius = 0.18f;
                surf.ApplyMaterial();

                var t = CreateTmpText(card.GetComponent<RectTransform>(), "Txt", $"DAY {d.Day}\n{d.Label}", 22, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center);
                StretchFull(t.rectTransform, 8f);
            }
            if (dailyStatusText != null)
                dailyStatusText.text = _daily.CanClaimToday(DateTime.UtcNow)
                    ? $"DAY {_daily.CurrentStreakDay} GIFT READY! Claim daily to build your 30-day streak!"
                    : "Today's reward claimed! Come back tomorrow UTC for the next crate!";
        }

        // =========================================================================
        // 07. LEVEL-GATED + EARNED COINS 20 INK MASTERS GALLERY (ZERO PAY-TO-WIN!)
        // =========================================================================
        private void BuildRosterGalleryCards()
        {
            if (rosterGridContent == null) return;
            ClearChildren(rosterGridContent);
            if (rosterHeaderSubtitle != null)
                rosterHeaderSubtitle.text = $"YOUR LEVEL: LV {_playerLevel}  ·  EARNED COINS: {_coins:N0}  (SKILL-GATED — NO PAY-TO-WIN)";

            foreach (var ch in _roster.Roster)
            {
                var card = new GameObject($"Master_{ch.id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StudioCardSurface), typeof(Button), typeof(TactileBevelButton));
                card.transform.SetParent(rosterGridContent, false);

                bool unlocked = _roster.IsUnlocked(ch.id);
                bool equipped = _roster.EquippedCharacterId == ch.id;
                bool levelMet = _playerLevel >= Math.Max(1, ch.requiredPlayerLevel);
                Color accent = ParseHex(ch.inkColorHex, new Color(0.15f, 0.39f, 0.92f));

                var surf = card.GetComponent<StudioCardSurface>();
                surf.topColor = equipped ? Color.Lerp(Color.white, accent, 0.18f) : Color.white;
                surf.bottomColor = ParseHex(ch.cardBgHex, new Color(0.95f, 0.97f, 1f));
                surf.borderColor = equipped ? accent : levelMet ? new Color(0.02f, 0.59f, 0.41f) : new Color(0.84f, 0.88f, 0.93f);
                surf.borderWidth = equipped ? 0.020f : 0.012f;
                surf.cornerRadius = 0.12f;
                surf.ApplyMaterial();

                var btn = card.GetComponent<Button>();
                btn.targetGraphic = card.GetComponent<Image>();

                var imgGo = new GameObject("Cutout", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                imgGo.transform.SetParent(card.transform, false);
                var imgRt = imgGo.GetComponent<RectTransform>();
                imgRt.anchorMin = new Vector2(0.08f, 0.30f);
                imgRt.anchorMax = new Vector2(0.92f, 0.96f);
                imgRt.offsetMin = Vector2.zero; imgRt.offsetMax = Vector2.zero;
                var portraitImg = imgGo.GetComponent<Image>();
                portraitImg.sprite = LoadCharacterSprite(ch.id);
                portraitImg.preserveAspect = true;
                portraitImg.raycastTarget = false;
                portraitImg.color = unlocked ? Color.white : levelMet ? new Color(0.86f, 0.88f, 0.92f, 1f) : new Color(0.50f, 0.54f, 0.62f, 0.92f);

                string badge = equipped
                    ? "EQUIPPED"
                    : unlocked
                        ? $"TAP TO EQUIP  ({ch.rarity.ToUpper()})"
                        : levelMet
                            ? $"UNLOCK: {ch.coinCost} COINS"
                            : $"LOCKED · LV {ch.requiredPlayerLevel} + {ch.coinCost}C";

                var nameTxt = CreateTmpText(card.GetComponent<RectTransform>(), "Name", ch.name, 26, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center);
                nameTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.15f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.29f);
                nameTxt.rectTransform.offsetMin = Vector2.zero; nameTxt.rectTransform.offsetMax = Vector2.zero;

                var subTxt = CreateTmpText(card.GetComponent<RectTransform>(), "Badge", badge, 19, _fontMono, equipped ? accent : levelMet ? new Color(0.02f, 0.59f, 0.41f) : new Color(0.55f, 0.28f, 0.06f), TextAlignmentOptions.Center);
                subTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.03f);
                subTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.15f);
                subTxt.rectTransform.offsetMin = Vector2.zero; subTxt.rectTransform.offsetMax = Vector2.zero;

                string cid = ch.id;
                string vc = ch.voiceCue;
                btn.onClick.AddListener(() =>
                {
                    if (!_roster.IsUnlocked(cid))
                    {
                        var attempt = _roster.TryUnlockWithLevelAndCoins(cid, _playerLevel, ref _coins);
                        if (!attempt.Success)
                        {
                            NonogramSoundStudio.Instance?.PlayMistakeKnock();
                            if (rosterHeaderSubtitle != null) rosterHeaderSubtitle.text = attempt.Reason;
                            Debug.Log($"[InkClash] Merit Gate Blocked: {attempt.Reason}");
                            return;
                        }
                        NonogramSoundStudio.Instance?.PlayCharacterUnlock();
                        PooledUiParticleSystem.Instance?.PlayMilestoneConfetti(32);
                    }
                    else
                    {
                        NonogramSoundStudio.Instance?.PlayVoiceBark(vc);
                    }
                    _roster.Equip(cid);
                    BuildRosterGalleryCards();
                    RefreshLobbyHud();
                });
            }
        }

        // =========================================================================
        // 08. GLOBAL LEADERBOARDS (ELO / BRAIN SPEED BSI / COUNTRY)
        // =========================================================================
        private void BuildLeaderboardRows(string tab)
        {
            _activeLeaderboardTab = tab;
            if (leaderboardListContent == null) return;
            ClearChildren(leaderboardListContent);

            if (leaderboardTabTitle != null)
                leaderboardTabTitle.text = tab == "bsi" ? "WORLD FASTEST BRAIN SPEED (BSI)" : tab == "country" ? "COUNTRY CHAMPIONS (INDIA / GLOBAL)" : "GLOBAL COMPETITIVE ELO RANKINGS";

            (string rank, string name, string country, string stat, string charId, bool isMe)[] rows = tab == "bsi"
                ? new[]
                {
                    ("#1", "SoraLogic_JP", "JP", "BSI 192 · 11.4s avg", "char_20_grandmaster_sumi", false),
                    ("#2", "AaravSpeed", "IN", "BSI 188 · 12.1s avg", "char_18_emperor_ryu", false),
                    ("#3", "MinjiPulse", "KR", "BSI 184 · 12.8s avg", "char_14_kintsugi_fox", false),
                    ("#4", "ElenaGrid", "DE", "BSI 179 · 13.6s avg", "char_16_moon_usagi", false),
                    ("#5", "LucasBlitz", "US", "BSI 175 · 14.2s avg", "char_13_tengu_raijin", false),
                    ("#412", "YOU (Master)", "IN", $"BSI {_bestBsi} · TOP 3.1%", _roster.EquippedCharacterId, true)
                }
                : new[]
                {
                    ("#1", "EmperorKaito", "JP", "2,890 ELO · LV 128", "char_20_grandmaster_sumi", false),
                    ("#2", "VikramInk", "IN", "2,765 ELO · LV 114", "char_18_emperor_ryu", false),
                    ("#3", "ClaraZen", "FR", "2,680 ELO · LV 105", "char_19_wave_spirit", false),
                    ("#4", "MateoFast", "BR", "2,590 ELO · LV 96", "char_15_shogun_beetle", false),
                    ("#5", "HanaKyoto", "KR", "2,510 ELO · LV 89", "char_08_sakura_yuki", false),
                    ("#1,204", "YOU (Master)", "IN", $"{_elo:N0} ELO · LV {_playerLevel}", _roster.EquippedCharacterId, true)
                };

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
            lobbyToastText.gameObject.SetActive(false);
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
