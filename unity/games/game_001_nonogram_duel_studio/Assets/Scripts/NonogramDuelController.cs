using System;
using System.Collections.Generic;
using Emperor.Core;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Flagship Game Controller for #001 Nonogram Duel Studio (Unity 6.0 LTS).
    /// Orchestrates:
    /// - Live 1v1 Nonogram Duels via isolated Cloudflare backend (`services/nonogram-duel-cf`, port 8788 / prod URL)
    /// - Counter-directional Both-Way Scrolling VS Matchmaking Reels (`DualReelMatchmakingAnimator`)
    /// - All 20 Sculpted Ink Master Characters (`CharacterRosterManager`)
    /// - 1,050-Level Offline Kyoto Saga (`NonogramSolver`)
    /// - 4-Slot Win Chests (`ChestSlotManager`), 30-Tier Free Season Track (`SeasonTrackManager`)
    /// - Strict ZERO-BANNER active gameplay AdMob guard (`AdMobManager`) + AES-256-GCM Vault (`EssBackupManager`)
    /// </summary>
    public class NonogramDuelController : MonoBehaviour
    {
        [Header("Backend Endpoint (Isolated #001 Worker)")]
        [SerializeField] private string apiBaseUrl = "http://127.0.0.1:8788";

        [Header("Scene Subsystems")]
        [SerializeField] private DualReelMatchmakingAnimator reelAnimator;
        [SerializeField] private LiveDuelWebSocketClient wsClient;
        [SerializeField] private AdMobManager adMobManager;

        public CharacterRosterManager Roster { get; private set; }
        public ChestSlotManager Chests { get; private set; }
        public SeasonTrackManager SeasonTrack { get; private set; }
        public NonogramPuzzleData ActivePuzzle { get; private set; }
        public bool IsInActiveGameplay { get; private set; }

        private CellMark[] _board;
        private readonly HashSet<int> _clearedRows = new HashSet<int>();
        private readonly HashSet<int> _clearedCols = new HashSet<int>();

        public event Action<CellMoveOutcome> OnCellEvaluated;
        public event Action<string> OnIncomingInkSplash;

        private void Awake()
        {
            Roster = new CharacterRosterManager();
            Chests = new ChestSlotManager();
            SeasonTrack = new SeasonTrackManager();

            if (wsClient != null)
            {
                wsClient.OnMessageReceived += HandleServerWsMessage;
            }
        }

        public void EnterLobby()
        {
            IsInActiveGameplay = false;
            // Lobby banner allowed strictly outside active puzzle gameplay
            adMobManager?.SetGameplayActive(false);
        }

        public void StartSoloSagaLevel(int levelNumber)
        {
            EnterActiveGameplay();
            ActivePuzzle = NonogramSolver.GenerateKyotoSagaLevel(levelNumber);
            ResetBoardState(ActivePuzzle.Size);
        }

        public void StartLiveDuelRoom(string roomId, string jwtToken, string matchSeed, int boardSize = 5)
        {
            EnterActiveGameplay();
            ActivePuzzle = NonogramSolver.GenerateDeterministicDuelPuzzle(matchSeed, boardSize);
            ResetBoardState(ActivePuzzle.Size);

            if (reelAnimator != null) reelAnimator.PlayBothWayMatchClash(8);

            if (wsClient != null && !string.IsNullOrEmpty(roomId))
            {
                string wsBase = apiBaseUrl.Replace("https://", "wss://").Replace("http://", "ws://").TrimEnd('/');
                wsClient.ConnectAsync($"{wsBase}/v1/rooms/{roomId}/ws?token={Uri.EscapeDataString(jwtToken)}");
            }
        }

        public CellMoveOutcome TapCell(int row, int col, bool stampInk)
        {
            if (ActivePuzzle == null || _board == null) return default;
            var outcome = NonogramSolver.ApplyMove(ActivePuzzle, _board, _clearedRows, _clearedCols, row, col, stampInk);
            OnCellEvaluated?.Invoke(outcome);

            if (wsClient != null && wsClient.IsConnected)
            {
                string act = stampInk ? "fill" : "cross";
                wsClient.SendRawJson($"{{\"type\":\"CELL_ACTION\",\"row\":{row},\"col\":{col},\"action\":\"{act}\"}}");
            }

            if (outcome.CompletedBoard)
            {
                SeasonTrack.AddSeasonXp(120);
                Chests.AwardWinChest(totalWins: 1);
            }
            return outcome;
        }

        private void EnterActiveGameplay()
        {
            IsInActiveGameplay = true;
            // MANDATORY emperor-global-ui-director rule: ZERO banner ads during active gameplay
            adMobManager?.SetGameplayActive(true);
        }

        private void ResetBoardState(int size)
        {
            _board = new CellMark[size * size];
            _clearedRows.Clear();
            _clearedCols.Clear();
        }

        private void HandleServerWsMessage(string msgType, string rawJson)
        {
            if (msgType == "ATTACK_INK_SPLASH")
            {
                OnIncomingInkSplash?.Invoke(rawJson);
            }
        }
    }
}
