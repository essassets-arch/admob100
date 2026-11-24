import type { RetentionState } from "@emperor/core-retention";

export type CellState = 0 | 1 | 2; // 0 = empty, 1 = filled (ink), 2 = crossed (X)

export type PackId = "warmup_5" | "classic_10" | "deep_15" | "grand_20" | "daily";

export type ThemeId = "washi" | "cedar" | "matcha" | "obsidian" | "sakura";

export interface NonogramPuzzle {
  id: string;
  number: number;
  title: string;
  subtitle: string;
  pack: PackId;
  size: 5 | 10 | 15 | 20;
  difficulty: 1 | 2 | 3 | 4 | 5;
  revealColor: string;
  solution: number[][]; // 0 or 1
  rowClues: number[][];
  colClues: number[][];
}

export interface DeductiveHint {
  row: number;
  col: number;
  expectedState: 1 | 2;
  axis: "row" | "col";
  lineIndex: number;
  clueText: string;
  explanation: string;
}

export interface UndoDelta {
  changes: Array<{ row: number; col: number; prev: CellState; next: CellState }>;
}

export interface GameSession {
  puzzleId: string;
  board: CellState[][];
  undoStack: UndoDelta[];
  mistakes: number;
  maxMistakes: number | null; // null = Pure Logic mode (no auto-check hearts)
  elapsedSec: number;
  hintsUsed: number;
  completed: boolean;
  failed: boolean;
  updatedAt: string;
}

export interface SolvedRecord {
  puzzleId: string;
  bestTimeSec: number;
  mistakes: number;
  completedAt: string;
}

export interface MissionProgressStats {
  totalCrossMarksPlaced: number;
  totalHintsUsed: number;
  totalFlawlessWins: number;
  dailyDateKey: string;
  dailyInkStamped: number;
  dailyLinesCompleted: number;
}

export interface PlayerProfile {
  themeId: ThemeId;
  assistMode: boolean; // true = 3-heart mistake highlight, false = pure logic
  autoCrossCompleted: boolean;
  soundEnabled: boolean;
  hapticsEnabled: boolean;
  dailyReminderEnabled: boolean;
  hintsBalance: number;
  tutorialCompleted: boolean;
  claimedMissionIds: string[];
  missionProgress: MissionProgressStats;
  installedAtMs: number;
  lastReviewPromptAtMs: number | null;
  currentStreak: number;
  longestStreak: number;
  lastDailySolvedDate: string | null;
  solvedDailyDates: string[];
  solvedRecords: Record<string, SolvedRecord>;
  activeSessions: Record<string, GameSession>;
  /** Shared 4-pillar brand retention state (Daily Rewards, Soft Economy, Weekly Rival Queue, Customize UI) */
  retention: RetentionState;
}
