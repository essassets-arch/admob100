import { DurableObject } from "cloudflare:workers";
import { buildDuelReelSequence } from "../lib/characters";
import { generateNonogramRoomCode, generateSecureId } from "../lib/jwt";
import type { AppEnv, GhostReplayPayload, GhostTimelinePoint, PlayerPublicProfile } from "../types";

export interface MatchQueueResponse {
  status: "queued" | "matched";
  boardSize: 5 | 10;
  roomId?: string;
  matchSeed?: string;
  opponent?: PlayerPublicProfile;
  leftReelSequence?: string[];
  rightReelSequence?: string[];
  isGhost?: boolean;
  waitMs?: number;
  fallbackAfterMs?: number;
}

export interface FriendRoomResponse {
  roomCode: string;
  roomId: string;
  boardSize: 5 | 10;
  matchSeed: string;
  status: "waiting" | "matched";
  opponent?: PlayerPublicProfile;
  leftReelSequence?: string[];
  rightReelSequence?: string[];
}

type QueueRow = {
  user_id: string;
  board_size: number;
  elo_rating: number;
  profile_json: string;
  queued_at: number;
  status: string;
  room_id: string | null;
  match_seed: string | null;
  opponent_json: string | null;
  is_ghost: number;
};

type FriendRoomRow = {
  code: string;
  board_size: number;
  room_id: string;
  match_seed: string;
  host_user_id: string;
  host_profile_json: string;
  guest_user_id: string | null;
  created_at: number;
};

/**
 * Isolated #001 Nonogram Duel Global Matchmaker & NONO-XXX Friend Room Coordinator.
 * Returns synchronized `leftReelSequence` & `rightReelSequence` character lists for the
 * counter-directional both-way scrolling VS matchmaking intro animation!
 */
export class NonogramMatchmakerDO extends DurableObject<AppEnv> {
  constructor(ctx: DurableObjectState, env: AppEnv) {
    super(ctx, env);
    ctx.blockConcurrencyWhile(async () => {
      this.ctx.storage.sql.exec(`
        CREATE TABLE IF NOT EXISTS queue_entries (
          user_id TEXT PRIMARY KEY,
          board_size INTEGER NOT NULL DEFAULT 5,
          elo_rating INTEGER NOT NULL,
          profile_json TEXT NOT NULL,
          queued_at INTEGER NOT NULL,
          status TEXT NOT NULL DEFAULT 'queued',
          room_id TEXT,
          match_seed TEXT,
          opponent_json TEXT,
          is_ghost INTEGER NOT NULL DEFAULT 0
        );
        CREATE TABLE IF NOT EXISTS friend_rooms (
          code TEXT PRIMARY KEY,
          board_size INTEGER NOT NULL DEFAULT 5,
          room_id TEXT NOT NULL,
          match_seed TEXT NOT NULL,
          host_user_id TEXT NOT NULL,
          host_profile_json TEXT NOT NULL,
          guest_user_id TEXT,
          created_at INTEGER NOT NULL
        );
      `);
    });
  }

  private getFallbackMs(): number {
    const parsed = Number(this.env.GHOST_FALLBACK_MS ?? "5000");
    return Number.isFinite(parsed) && parsed >= 100 ? parsed : 5000;
  }

  private getMatchDurationSec(boardSize: 5 | 10): number {
    const parsed = Number(this.env.MATCH_DURATION_SEC ?? (boardSize === 5 ? "75" : "90"));
    return Number.isFinite(parsed) && parsed >= 5 ? parsed : 90;
  }

  private purgeStale(now: number): void {
    this.ctx.storage.sql.exec("DELETE FROM queue_entries WHERE queued_at < ?", now - 90_000);
    this.ctx.storage.sql.exec("DELETE FROM friend_rooms WHERE created_at < ?", now - 15 * 60_000);
  }

  async joinQueue(player: PlayerPublicProfile, boardSize: 5 | 10 = 5): Promise<MatchQueueResponse> {
    const now = Date.now();
    this.purgeStale(now);
    this.ctx.storage.sql.exec("DELETE FROM queue_entries WHERE user_id = ?", player.userId);

    const candidates = this.ctx.storage.sql
      .exec<QueueRow>(
        "SELECT * FROM queue_entries WHERE status = 'queued' AND board_size = ? AND user_id != ? ORDER BY queued_at ASC",
        boardSize,
        player.userId,
      )
      .toArray();

    let bestMatch: QueueRow | null = null;
    let bestDiff = Number.MAX_SAFE_INTEGER;
    for (const c of candidates) {
      const waitedSec = Math.max(0, (now - c.queued_at) / 1000);
      const allowedDiff = 180 + Math.floor(waitedSec / 2) * 120;
      const diff = Math.abs(c.elo_rating - player.eloRating);
      if (diff <= allowedDiff && diff < bestDiff) {
        bestDiff = diff;
        bestMatch = c;
      }
    }

    if (bestMatch) {
      const rival = JSON.parse(bestMatch.profile_json) as PlayerPublicProfile;
      const roomId = generateSecureId("nrm");
      const matchSeed = generateSecureId("nseed");

      const roomStub = this.env.MATCH_ROOM_DO.get(this.env.MATCH_ROOM_DO.idFromName(roomId));
      await roomStub.initRoom({
        roomId,
        mode: boardSize === 5 ? "duel_5x5" : "duel_10x10",
        boardSize,
        matchSeed,
        durationSec: this.getMatchDurationSec(boardSize),
        player1: rival,
        player2: player,
        ghostReplay: null,
      });

      this.ctx.storage.sql.exec(
        "UPDATE queue_entries SET status = 'matched', room_id = ?, match_seed = ?, opponent_json = ?, is_ghost = 0 WHERE user_id = ?",
        roomId,
        matchSeed,
        JSON.stringify(player),
        bestMatch.user_id,
      );

      this.ctx.storage.sql.exec(
        `INSERT OR REPLACE INTO queue_entries (user_id, board_size, elo_rating, profile_json, queued_at, status, room_id, match_seed, opponent_json, is_ghost)
         VALUES (?, ?, ?, ?, ?, 'matched', ?, ?, ?, 0)`,
        player.userId,
        boardSize,
        player.eloRating,
        JSON.stringify(player),
        now,
        roomId,
        matchSeed,
        JSON.stringify(rival),
      );

      return {
        status: "matched",
        boardSize,
        roomId,
        matchSeed,
        opponent: rival,
        leftReelSequence: buildDuelReelSequence(player.characterId, `${matchSeed}:L:${player.userId}`),
        rightReelSequence: buildDuelReelSequence(rival.characterId, `${matchSeed}:R:${rival.userId}`),
        isGhost: false,
      };
    }

    this.ctx.storage.sql.exec(
      "INSERT INTO queue_entries (user_id, board_size, elo_rating, profile_json, queued_at, status) VALUES (?, ?, ?, ?, ?, 'queued')",
      player.userId,
      boardSize,
      player.eloRating,
      JSON.stringify(player),
      now,
    );

    return {
      status: "queued",
      boardSize,
      waitMs: 0,
      fallbackAfterMs: this.getFallbackMs(),
    };
  }

  async pollQueue(userId: string, forceGhostFallback = false): Promise<MatchQueueResponse> {
    const now = Date.now();
    const row = this.ctx.storage.sql
      .exec<QueueRow>("SELECT * FROM queue_entries WHERE user_id = ?", userId)
      .toArray()[0];

    if (!row) {
      return { status: "queued", boardSize: 5, waitMs: 0, fallbackAfterMs: this.getFallbackMs() };
    }

    const boardSize: 5 | 10 = row.board_size === 10 ? 10 : 5;
    const player = JSON.parse(row.profile_json) as PlayerPublicProfile;

    if (row.status === "matched" && row.room_id && row.match_seed && row.opponent_json) {
      const rival = JSON.parse(row.opponent_json) as PlayerPublicProfile;
      return {
        status: "matched",
        boardSize,
        roomId: row.room_id,
        matchSeed: row.match_seed,
        opponent: rival,
        leftReelSequence: buildDuelReelSequence(player.characterId, `${row.match_seed}:L:${player.userId}`),
        rightReelSequence: buildDuelReelSequence(rival.characterId, `${row.match_seed}:R:${rival.userId}`),
        isGhost: row.is_ghost === 1,
      };
    }

    const waitMs = now - row.queued_at;
    const fallbackMs = this.getFallbackMs();

    if (forceGhostFallback || waitMs >= fallbackMs) {
      const ghost = await this.pickSkillMatchedGhost(player.eloRating, boardSize);
      const roomId = generateSecureId("nrm");
      const roomStub = this.env.MATCH_ROOM_DO.get(this.env.MATCH_ROOM_DO.idFromName(roomId));
      await roomStub.initRoom({
        roomId,
        mode: boardSize === 5 ? "duel_5x5" : "duel_10x10",
        boardSize,
        matchSeed: ghost.matchSeed,
        durationSec: this.getMatchDurationSec(boardSize),
        player1: player,
        player2: ghost.profile,
        ghostReplay: ghost,
      });

      this.ctx.storage.sql.exec(
        "UPDATE queue_entries SET status = 'matched', room_id = ?, match_seed = ?, opponent_json = ?, is_ghost = 1 WHERE user_id = ?",
        roomId,
        ghost.matchSeed,
        JSON.stringify(ghost.profile),
        userId,
      );

      return {
        status: "matched",
        boardSize,
        roomId,
        matchSeed: ghost.matchSeed,
        opponent: ghost.profile,
        leftReelSequence: buildDuelReelSequence(player.characterId, `${ghost.matchSeed}:L:${player.userId}`),
        rightReelSequence: buildDuelReelSequence(ghost.profile.characterId, `${ghost.matchSeed}:R:${ghost.profile.userId}`),
        isGhost: true,
        waitMs,
      };
    }

    return { status: "queued", boardSize, waitMs, fallbackAfterMs: fallbackMs };
  }

  async leaveQueue(userId: string): Promise<{ removed: boolean }> {
    this.ctx.storage.sql.exec("DELETE FROM queue_entries WHERE user_id = ?", userId);
    return { removed: true };
  }

  async createFriendRoom(host: PlayerPublicProfile, boardSize: 5 | 10 = 5): Promise<FriendRoomResponse> {
    const now = Date.now();
    this.purgeStale(now);

    let code = generateNonogramRoomCode();
    for (let attempt = 0; attempt < 6; attempt++) {
      const exists = this.ctx.storage.sql.exec<{ code: string }>("SELECT code FROM friend_rooms WHERE code = ?", code).toArray();
      if (exists.length === 0) break;
      code = generateNonogramRoomCode();
    }

    const roomId = generateSecureId("nfrm");
    const matchSeed = generateSecureId("nseed");
    const roomStub = this.env.MATCH_ROOM_DO.get(this.env.MATCH_ROOM_DO.idFromName(roomId));
    await roomStub.initRoom({
      roomId,
      mode: "friend_room",
      boardSize,
      matchSeed,
      durationSec: this.getMatchDurationSec(boardSize),
      player1: host,
      player2: null,
      ghostReplay: null,
    });

    this.ctx.storage.sql.exec(
      "INSERT INTO friend_rooms (code, board_size, room_id, match_seed, host_user_id, host_profile_json, created_at) VALUES (?, ?, ?, ?, ?, ?, ?)",
      code,
      boardSize,
      roomId,
      matchSeed,
      host.userId,
      JSON.stringify(host),
      now,
    );

    return { roomCode: code, roomId, boardSize, matchSeed, status: "waiting" };
  }

  async joinFriendRoom(rawCode: string, guest: PlayerPublicProfile): Promise<FriendRoomResponse | { error: string; status: number }> {
    const clean = rawCode.trim().toUpperCase().replace(/[^A-Z0-9-]/g, "");
    const formatted = clean.startsWith("NONO-") ? clean : clean.length === 3 ? `NONO-${clean}` : clean;

    const row = this.ctx.storage.sql
      .exec<FriendRoomRow>("SELECT * FROM friend_rooms WHERE code = ?", formatted)
      .toArray()[0];

    if (!row) return { error: `Friend room '${formatted}' not found or expired.`, status: 404 };
    const boardSize: 5 | 10 = row.board_size === 10 ? 10 : 5;
    if (row.host_user_id === guest.userId) {
      return { roomCode: row.code, roomId: row.room_id, boardSize, matchSeed: row.match_seed, status: row.guest_user_id ? "matched" : "waiting" };
    }
    if (row.guest_user_id && row.guest_user_id !== guest.userId) {
      return { error: "Friend room is already full.", status: 409 };
    }

    const hostProfile = JSON.parse(row.host_profile_json) as PlayerPublicProfile;
    const roomStub = this.env.MATCH_ROOM_DO.get(this.env.MATCH_ROOM_DO.idFromName(row.room_id));
    await roomStub.attachSecondPlayer(guest);

    this.ctx.storage.sql.exec("UPDATE friend_rooms SET guest_user_id = ? WHERE code = ?", guest.userId, row.code);

    return {
      roomCode: row.code,
      roomId: row.room_id,
      boardSize,
      matchSeed: row.match_seed,
      status: "matched",
      opponent: hostProfile,
      leftReelSequence: buildDuelReelSequence(guest.characterId, `${row.match_seed}:L:${guest.userId}`),
      rightReelSequence: buildDuelReelSequence(hostProfile.characterId, `${row.match_seed}:R:${hostProfile.userId}`),
    };
  }

  private async pickSkillMatchedGhost(playerElo: number, boardSize: 5 | 10): Promise<GhostReplayPayload> {
    const row = await this.env.DB.prepare(
      `SELECT id, board_size, elo_bucket, match_seed, final_score, final_progress_pct, display_name, character_id, skin_id, timeline_json
       FROM nonogram_ghost_replays
       WHERE board_size = ?
       ORDER BY ABS(elo_bucket - ?) ASC, created_at DESC
       LIMIT 1`,
    )
      .bind(boardSize, playerElo)
      .first<{
        id: string;
        board_size: number;
        elo_bucket: number;
        match_seed: string;
        final_score: number;
        final_progress_pct: number;
        display_name: string;
        character_id: string;
        skin_id: string;
        timeline_json: string;
      }>();

    if (row) {
      return {
        id: row.id,
        boardSize,
        matchSeed: row.match_seed,
        finalScore: row.final_score,
        finalProgressPct: row.final_progress_pct,
        profile: {
          userId: `ghost_${row.id}`,
          displayName: row.display_name,
          characterId: row.character_id,
          skinId: row.skin_id,
          eloRating: row.elo_bucket,
          divisionIndex: Math.min(5, Math.max(0, Math.floor((row.elo_bucket - 800) / 200))),
          winStreak: 2,
          isGhost: true,
        },
        timeline: JSON.parse(row.timeline_json) as GhostTimelinePoint[],
      };
    }

    const seed = generateSecureId("nghost");
    return {
      id: "fallback_sakura",
      boardSize,
      matchSeed: seed,
      finalScore: 860,
      finalProgressPct: 96,
      profile: {
        userId: "ghost_fallback_sakura",
        displayName: "Sakura Yuki",
        characterId: "char_08_sakura_yuki",
        skinId: "tile_kyoto_jade",
        eloRating: playerElo,
        divisionIndex: 1,
        winStreak: 1,
        isGhost: true,
      },
      timeline: [
        { t: 3, progressPct: 18, score: 110, linesCleared: 1, attack: 0 },
        { t: 10, progressPct: 45, score: 310, linesCleared: 3, attack: 1 },
        { t: 20, progressPct: 74, score: 590, linesCleared: 6, attack: 1 },
        { t: 32, progressPct: 96, score: 860, linesCleared: 9, attack: 0 },
      ],
    };
  }
}
