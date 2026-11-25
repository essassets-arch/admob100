import { DurableObject } from "cloudflare:workers";
import { generateFriendRoomCode, generateSecureId } from "../lib/jwt";
import type { AppEnv, GhostReplayPayload, GhostTimelinePoint, PlayerPublicProfile } from "../types";

export interface MatchQueueResponse {
  status: "queued" | "matched";
  roomId?: string;
  matchSeed?: string;
  opponent?: PlayerPublicProfile;
  isGhost?: boolean;
  waitMs?: number;
  fallbackAfterMs?: number;
}

export interface FriendRoomResponse {
  roomCode: string;
  roomId: string;
  matchSeed: string;
  status: "waiting" | "matched";
  opponent?: PlayerPublicProfile;
}

type QueueRow = {
  user_id: string;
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
  room_id: string;
  match_seed: string;
  host_user_id: string;
  host_profile_json: string;
  guest_user_id: string | null;
  created_at: number;
};

/**
 * Global Matchmaking & 6-Character Friend Room Coordinator (SQLite-backed Durable Object).
 * - Pairs real humans within an expanding ELO window (±150 base, +100 every 2s).
 * - Guarantees zero dead lobbies via automatic 5-second skill-matched Ghost Replay fallback from D1.
 */
export class MatchmakerDO extends DurableObject<AppEnv> {
  constructor(ctx: DurableObjectState, env: AppEnv) {
    super(ctx, env);
    ctx.blockConcurrencyWhile(async () => {
      this.ctx.storage.sql.exec(`
        CREATE TABLE IF NOT EXISTS queue_entries (
          user_id TEXT PRIMARY KEY,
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

  private getMatchDurationSec(): number {
    const parsed = Number(this.env.MATCH_DURATION_SEC ?? "90");
    return Number.isFinite(parsed) && parsed >= 5 ? parsed : 90;
  }

  private purgeStale(now: number): void {
    // Drop abandoned queue entries older than 90s and friend rooms older than 15m
    this.ctx.storage.sql.exec("DELETE FROM queue_entries WHERE queued_at < ?", now - 90_000);
    this.ctx.storage.sql.exec("DELETE FROM friend_rooms WHERE created_at < ?", now - 15 * 60_000);
  }

  async joinQueue(player: PlayerPublicProfile): Promise<MatchQueueResponse> {
    const now = Date.now();
    this.purgeStale(now);

    // Clear any prior ticket for this user
    this.ctx.storage.sql.exec("DELETE FROM queue_entries WHERE user_id = ?", player.userId);

    // Search for an available human opponent within expanding ELO range
    const candidates = this.ctx.storage.sql
      .exec<QueueRow>(
        "SELECT * FROM queue_entries WHERE status = 'queued' AND user_id != ? ORDER BY queued_at ASC",
        player.userId,
      )
      .toArray();

    let bestMatch: QueueRow | null = null;
    let bestDiff = Number.MAX_SAFE_INTEGER;
    for (const c of candidates) {
      const waitedSec = Math.max(0, (now - c.queued_at) / 1000);
      const allowedDiff = 150 + Math.floor(waitedSec / 2) * 100;
      const diff = Math.abs(c.elo_rating - player.eloRating);
      if (diff <= allowedDiff && diff < bestDiff) {
        bestDiff = diff;
        bestMatch = c;
      }
    }

    if (bestMatch) {
      const rival = JSON.parse(bestMatch.profile_json) as PlayerPublicProfile;
      const roomId = generateSecureId("rm");
      const matchSeed = generateSecureId("seed");

      const roomStub = this.env.MATCH_ROOM_DO.get(this.env.MATCH_ROOM_DO.idFromName(roomId));
      await roomStub.initRoom({
        roomId,
        mode: "duel_90s",
        matchSeed,
        durationSec: this.getMatchDurationSec(),
        player1: rival,
        player2: player,
        ghostReplay: null,
      });

      this.ctx.storage.sql.exec(
        `UPDATE queue_entries
         SET status = 'matched', room_id = ?, match_seed = ?, opponent_json = ?, is_ghost = 0
         WHERE user_id = ?`,
        roomId,
        matchSeed,
        JSON.stringify(player),
        bestMatch.user_id,
      );

      this.ctx.storage.sql.exec(
        `INSERT OR REPLACE INTO queue_entries (user_id, elo_rating, profile_json, queued_at, status, room_id, match_seed, opponent_json, is_ghost)
         VALUES (?, ?, ?, ?, 'matched', ?, ?, ?, 0)`,
        player.userId,
        player.eloRating,
        JSON.stringify(player),
        now,
        roomId,
        matchSeed,
        JSON.stringify(rival),
      );

      return {
        status: "matched",
        roomId,
        matchSeed,
        opponent: rival,
        isGhost: false,
      };
    }

    // No human waiting yet — enqueue and let client poll (5s Ghost Fallback guarantees instant match!)
    this.ctx.storage.sql.exec(
      `INSERT INTO queue_entries (user_id, elo_rating, profile_json, queued_at, status)
       VALUES (?, ?, ?, ?, 'queued')`,
      player.userId,
      player.eloRating,
      JSON.stringify(player),
      now,
    );

    return {
      status: "queued",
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
      return { status: "queued", waitMs: 0, fallbackAfterMs: this.getFallbackMs() };
    }

    if (row.status === "matched" && row.room_id && row.match_seed && row.opponent_json) {
      return {
        status: "matched",
        roomId: row.room_id,
        matchSeed: row.match_seed,
        opponent: JSON.parse(row.opponent_json) as PlayerPublicProfile,
        isGhost: row.is_ghost === 1,
      };
    }

    const waitMs = now - row.queued_at;
    const fallbackMs = this.getFallbackMs();

    if (forceGhostFallback || waitMs >= fallbackMs) {
      const player = JSON.parse(row.profile_json) as PlayerPublicProfile;
      const ghost = await this.pickSkillMatchedGhost(player.eloRating);
      const roomId = generateSecureId("rm");

      const roomStub = this.env.MATCH_ROOM_DO.get(this.env.MATCH_ROOM_DO.idFromName(roomId));
      await roomStub.initRoom({
        roomId,
        mode: "duel_90s",
        matchSeed: ghost.matchSeed,
        durationSec: this.getMatchDurationSec(),
        player1: player,
        player2: ghost.profile,
        ghostReplay: ghost,
      });

      this.ctx.storage.sql.exec(
        `UPDATE queue_entries
         SET status = 'matched', room_id = ?, match_seed = ?, opponent_json = ?, is_ghost = 1
         WHERE user_id = ?`,
        roomId,
        ghost.matchSeed,
        JSON.stringify(ghost.profile),
        userId,
      );

      return {
        status: "matched",
        roomId,
        matchSeed: ghost.matchSeed,
        opponent: ghost.profile,
        isGhost: true,
        waitMs,
      };
    }

    return {
      status: "queued",
      waitMs,
      fallbackAfterMs: fallbackMs,
    };
  }

  async leaveQueue(userId: string): Promise<{ removed: boolean }> {
    this.ctx.storage.sql.exec("DELETE FROM queue_entries WHERE user_id = ?", userId);
    return { removed: true };
  }

  async createFriendRoom(host: PlayerPublicProfile): Promise<FriendRoomResponse> {
    const now = Date.now();
    this.purgeStale(now);

    let code = generateFriendRoomCode();
    for (let attempt = 0; attempt < 6; attempt++) {
      const exists = this.ctx.storage.sql
        .exec<{ code: string }>("SELECT code FROM friend_rooms WHERE code = ?", code)
        .toArray();
      if (exists.length === 0) break;
      code = generateFriendRoomCode();
    }

    const roomId = generateSecureId("frm");
    const matchSeed = generateSecureId("seed");

    const roomStub = this.env.MATCH_ROOM_DO.get(this.env.MATCH_ROOM_DO.idFromName(roomId));
    await roomStub.initRoom({
      roomId,
      mode: "friend_room",
      matchSeed,
      durationSec: this.getMatchDurationSec(),
      player1: host,
      player2: null,
      ghostReplay: null,
    });

    this.ctx.storage.sql.exec(
      `INSERT INTO friend_rooms (code, room_id, match_seed, host_user_id, host_profile_json, created_at)
       VALUES (?, ?, ?, ?, ?, ?)`,
      code,
      roomId,
      matchSeed,
      host.userId,
      JSON.stringify(host),
      now,
    );

    return {
      roomCode: code,
      roomId,
      matchSeed,
      status: "waiting",
    };
  }

  async joinFriendRoom(rawCode: string, guest: PlayerPublicProfile): Promise<FriendRoomResponse | { error: string; status: number }> {
    const normalized = rawCode.trim().toUpperCase().replace(/[^A-Z0-9]/g, "");
    const formatted = normalized.length === 6 ? `${normalized.slice(0, 3)}-${normalized.slice(3, 6)}` : rawCode.trim().toUpperCase();

    const row = this.ctx.storage.sql
      .exec<FriendRoomRow>("SELECT * FROM friend_rooms WHERE code = ?", formatted)
      .toArray()[0];

    if (!row) {
      return { error: `Friend room '${formatted}' not found or expired.`, status: 404 };
    }
    if (row.host_user_id === guest.userId) {
      return {
        roomCode: row.code,
        roomId: row.room_id,
        matchSeed: row.match_seed,
        status: row.guest_user_id ? "matched" : "waiting",
      };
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
      matchSeed: row.match_seed,
      status: "matched",
      opponent: hostProfile,
    };
  }

  private async pickSkillMatchedGhost(playerElo: number): Promise<GhostReplayPayload> {
    const row = await this.env.DB.prepare(
      `SELECT id, elo_bucket, match_seed, final_score, display_name, avatar_id, frame_id, skin_id, timeline_json
       FROM ghost_replays
       ORDER BY ABS(elo_bucket - ?) ASC, created_at DESC
       LIMIT 1`,
    )
      .bind(playerElo)
      .first<{
        id: string;
        elo_bucket: number;
        match_seed: string;
        final_score: number;
        display_name: string;
        avatar_id: string;
        frame_id: string;
        skin_id: string;
        timeline_json: string;
      }>();

    if (row) {
      const timeline = JSON.parse(row.timeline_json) as GhostTimelinePoint[];
      return {
        id: row.id,
        matchSeed: row.match_seed,
        finalScore: row.final_score,
        profile: {
          userId: `ghost_${row.id}`,
          displayName: row.display_name,
          avatarId: row.avatar_id,
          frameId: row.frame_id,
          skinId: row.skin_id,
          eloRating: row.elo_bucket,
          divisionIndex: Math.min(5, Math.max(0, Math.floor((row.elo_bucket - 800) / 200))),
          winStreak: 2,
          isGhost: true,
        },
        timeline,
      };
    }

    // Ultimate fallback if D1 ghost_replays table is ever empty
    const seed = generateSecureId("ghostseed");
    return {
      id: "fallback_kenji",
      matchSeed: seed,
      finalScore: 960,
      profile: {
        userId: "ghost_fallback_kenji",
        displayName: "Kenji T.",
        avatarId: "sparkle",
        frameId: "jade",
        skinId: "kyoto_jade",
        eloRating: playerElo,
        divisionIndex: 1,
        winStreak: 1,
        isGhost: true,
      },
      timeline: [
        { t: 4, score: 36, combo: 0, attack: 0 },
        { t: 12, score: 144, combo: 1, attack: 0 },
        { t: 24, score: 312, combo: 2, attack: 1 },
        { t: 42, score: 540, combo: 1, attack: 0 },
        { t: 64, score: 780, combo: 2, attack: 1 },
        { t: 84, score: 960, combo: 1, attack: 0 },
      ],
    };
  }
}
