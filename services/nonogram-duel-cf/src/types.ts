import type { NonogramMatchmakerDO } from "./durable/NonogramMatchmakerDO";
import type { NonogramMatchRoomDO } from "./durable/NonogramMatchRoomDO";
import type { ChestRarity } from "./lib/elo";

export interface AppEnv {
  DB: D1Database;
  MATCHMAKER_DO: DurableObjectNamespace<NonogramMatchmakerDO>;
  MATCH_ROOM_DO: DurableObjectNamespace<NonogramMatchRoomDO>;
  APP_ENV?: string;
  MATCH_DURATION_SEC?: string;
  GHOST_FALLBACK_MS?: string;
  ALLOWED_ORIGIN?: string;
  JWT_SECRET?: string;
}

export interface UserRow {
  id: string;
  display_name: string;
  equipped_character_id: string;
  equipped_skin_id: string;
  elo_rating: number;
  division_index: number;
  win_streak: number;
  best_win_streak: number;
  xp: number;
  total_wins: number;
  total_matches: number;
  created_at: string;
  last_seen_at: string;
}

export interface WalletRow {
  user_id: string;
  coins: number;
  streak_freezes: number;
  daily_cycle_day: number;
  last_daily_claim_date: string;
  daily_streak: number;
  best_daily_streak: number;
  season_xp: number;
  season_tier_claimed: number;
  updated_at: string;
}

export interface WinChestRow {
  id: string;
  user_id: string;
  slot_index: number;
  rarity: ChestRarity;
  status: "locked" | "unlocking" | "ready";
  duration_sec: number;
  unlock_ready_at: string | null;
  coins_min: number;
  coins_max: number;
  created_at: string;
}

export interface PlayerPublicProfile {
  userId: string;
  displayName: string;
  characterId: string;
  skinId: string;
  eloRating: number;
  divisionIndex: number;
  winStreak: number;
  isGhost?: boolean;
}

export interface GhostTimelinePoint {
  t: number;
  progressPct: number;
  score: number;
  linesCleared: number;
  attack: number;
}

export interface GhostReplayPayload {
  id: string;
  boardSize: 5 | 10;
  matchSeed: string;
  finalScore: number;
  finalProgressPct: number;
  profile: PlayerPublicProfile;
  timeline: GhostTimelinePoint[];
}

export type CellState = 0 | 1 | 2; // 0=blank, 1=ink filled, 2=cross X

export type ClientWsMessage =
  | { type: "READY" }
  | { type: "CELL_ACTION"; row: number; col: number; action: "fill" | "cross" | "erase" }
  | { type: "EMOTE"; emote: "nice" | "wow" | "fire" | "gg" | "rematch" }
  | { type: "FORFEIT" }
  | { type: "FINISH_NOW" }
  | { type: "REQUEST_REMATCH" }
  | { type: "PING"; ts: number };

export interface ChestDropSummary {
  slotIndex: number;
  rarity: ChestRarity;
  durationSec: number;
  coinsMin: number;
  coinsMax: number;
}

export interface PuzzlePublicPayload {
  boardSize: 5 | 10;
  title: string;
  totalInkCells: number;
  rowClues: number[][];
  colClues: number[][];
}

export type ServerWsMessage =
  | {
      type: "ROOM_STATE";
      roomId: string;
      mode: "duel_5x5" | "duel_10x10" | "friend_room";
      status: "waiting" | "active" | "finished";
      matchSeed: string;
      durationSec: number;
      remainingMs: number;
      puzzle: PuzzlePublicPayload;
      self: PlayerPublicProfile;
      opponent: PlayerPublicProfile | null;
      leftReelSequence: string[];
      rightReelSequence: string[];
      board: CellState[];
      progressPct: number;
      score: number;
      mistakes: number;
      linesCleared: number;
      opponentProgressPct: number;
      opponentScore: number;
      opponentSilhouetteHex: string;
      inkSplashUntilMs: number;
    }
  | {
      type: "MATCH_START";
      roomId: string;
      matchSeed: string;
      startedAtMs: number;
      endsAtMs: number;
      durationSec: number;
      puzzle: PuzzlePublicPayload;
      opponent: PlayerPublicProfile;
      leftReelSequence: string[];
      rightReelSequence: string[];
    }
  | {
      type: "CELL_ACK";
      accepted: boolean;
      row: number;
      col: number;
      appliedState: CellState;
      isMistake: boolean;
      newlyClearedRows: number[];
      newlyClearedCols: number[];
      crossClearAttackSent: boolean;
      progressPct: number;
      score: number;
      pointsEarned: number;
      mistakes: number;
      linesCleared: number;
      board: CellState[];
      remainingMs: number;
    }
  | {
      type: "OPPONENT_STATE";
      progressPct: number;
      score: number;
      linesCleared: number;
      silhouetteHex: string;
      remainingMs: number;
    }
  | {
      type: "ATTACK_INK_SPLASH";
      fromUserId: string;
      obscuredRows: number[];
      durationMs: number;
      untilMs: number;
    }
  | {
      type: "EMOTE";
      fromUserId: string;
      emote: "nice" | "wow" | "fire" | "gg" | "rematch";
    }
  | {
      type: "MATCH_END";
      roomId: string;
      winnerId: string | null;
      isDraw: boolean;
      myProgressPct: number;
      opponentProgressPct: number;
      myScore: number;
      opponentScore: number;
      eloDelta: number;
      newElo: number;
      newWinStreak: number;
      coinsEarned: number;
      chestDrop: ChestDropSummary | null;
      solution: number[][];
      rematchAvailable: boolean;
    }
  | {
      type: "REMATCH_STATUS";
      requestedByUserIds: string[];
    }
  | {
      type: "REMATCH_STARTED";
      matchSeed: string;
      startedAtMs: number;
      endsAtMs: number;
      durationSec: number;
      puzzle: PuzzlePublicPayload;
      board: CellState[];
    }
  | { type: "PONG"; ts: number; serverTimeMs: number }
  | { type: "ERROR"; message: string };
