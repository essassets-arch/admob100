import type { MatchmakerDO } from "./durable/MatchmakerDO";
import type { MatchRoomDO } from "./durable/MatchRoomDO";
import type { CellCoord } from "./engine/blockGrid";
import type { ChestRarity } from "./lib/elo";

export interface AppEnv {
  DB: D1Database;
  ASSETS_BUCKET: R2Bucket;
  MATCHMAKER_DO: DurableObjectNamespace<MatchmakerDO>;
  MATCH_ROOM_DO: DurableObjectNamespace<MatchRoomDO>;
  APP_ENV?: string;
  MATCH_DURATION_SEC?: string;
  GHOST_FALLBACK_MS?: string;
  ALLOWED_ORIGIN?: string;
  JWT_SECRET?: string;
}

export interface UserRow {
  id: string;
  display_name: string;
  avatar_id: string;
  frame_id: string;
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
  gems: number;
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
  avatarId: string;
  frameId: string;
  skinId: string;
  eloRating: number;
  divisionIndex: number;
  winStreak: number;
  isGhost?: boolean;
}

export interface GhostTimelinePoint {
  t: number; // seconds elapsed since match start
  score: number;
  combo: number;
  attack: number;
}

export interface GhostReplayPayload {
  id: string;
  matchSeed: string;
  finalScore: number;
  profile: PlayerPublicProfile;
  timeline: GhostTimelinePoint[];
}

export type QuickEmoteId = "nice" | "wow" | "fire" | "gg" | "rematch";

export type ClientWsMessage =
  | { type: "READY" }
  | { type: "MOVE"; trayIndex: number; pieceSlot: number; row: number; col: number; rotations?: number }
  | { type: "EMOTE"; emote: QuickEmoteId }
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

export type ServerWsMessage =
  | {
      type: "ROOM_STATE";
      roomId: string;
      mode: "duel_90s" | "friend_room";
      status: "waiting" | "active" | "finished";
      matchSeed: string;
      durationSec: number;
      remainingMs: number;
      self: PlayerPublicProfile;
      opponent: PlayerPublicProfile | null;
      grid: number[];
      trayIndex: number;
      trayPieces: (number | null)[];
      score: number;
      comboStreak: number;
      opponentScore: number;
      opponentMiniGridHex: string;
    }
  | {
      type: "MATCH_START";
      roomId: string;
      matchSeed: string;
      startedAtMs: number;
      endsAtMs: number;
      durationSec: number;
      opponent: PlayerPublicProfile;
      trayIndex: number;
      trayPieces: number[];
    }
  | {
      type: "MOVE_ACK";
      accepted: boolean;
      reason?: string;
      score: number;
      pointsEarned: number;
      linesCleared: number;
      subgridsCleared: number;
      comboStreak: number;
      attackStonesSent: number;
      crackedStonesCleared: number;
      grid: number[];
      trayIndex: number;
      trayPieces: (number | null)[];
      remainingMs: number;
    }
  | {
      type: "OPPONENT_STATE";
      score: number;
      comboStreak: number;
      miniGridHex: string;
      remainingMs: number;
    }
  | {
      type: "ATTACK_CRACKED_STONE";
      fromUserId: string;
      count: number;
      cells: CellCoord[];
      grid: number[];
    }
  | {
      type: "EMOTE";
      fromUserId: string;
      emote: QuickEmoteId;
    }
  | {
      type: "MATCH_END";
      roomId: string;
      winnerId: string | null;
      isDraw: boolean;
      myScore: number;
      opponentScore: number;
      eloDelta: number;
      newElo: number;
      newWinStreak: number;
      coinsEarned: number;
      chestDrop: ChestDropSummary | null;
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
      trayIndex: number;
      trayPieces: number[];
      grid: number[];
    }
  | { type: "PONG"; ts: number; serverTimeMs: number }
  | { type: "ERROR"; message: string };
