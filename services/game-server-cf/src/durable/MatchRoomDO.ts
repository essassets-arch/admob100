import { DurableObject } from "cloudflare:workers";
import {
  BlockGridEngine,
  PIECE_LIBRARY,
  generateDeterministicTray,
  rotatePieceClockwise,
} from "../engine/blockGrid";
import { CHEST_SPECS, calculateEloDelta, divisionForElo, selectWinChestRarity } from "../lib/elo";
import { extractBearerToken, generateSecureId, resolveJwtSecret, verifyJwt } from "../lib/jwt";
import type {
  AppEnv,
  ChestDropSummary,
  ClientWsMessage,
  GhostReplayPayload,
  GhostTimelinePoint,
  PlayerPublicProfile,
  ServerWsMessage,
  UserRow,
} from "../types";

export interface InitRoomConfig {
  roomId: string;
  mode: "duel_90s" | "friend_room";
  matchSeed: string;
  durationSec: number;
  player1: PlayerPublicProfile;
  player2: PlayerPublicProfile | null;
  ghostReplay: GhostReplayPayload | null;
}

interface RoomStateRecord {
  roomId: string;
  mode: "duel_90s" | "friend_room";
  status: "waiting" | "active" | "finished";
  matchSeed: string;
  durationSec: number;
  startedAtMs: number;
  endsAtMs: number;
  ghostReplay: GhostReplayPayload | null;
  ghostEventCursor: number;
  rematchVoters: string[];
  matchNumber: number;
}

interface PlayerStateRecord {
  slot: 1 | 2;
  userId: string;
  profile: PlayerPublicProfile;
  isGhost: boolean;
  connected: boolean;
  ready: boolean;
  gridCells: number[];
  trayIndex: number;
  trayPieces: (number | null)[];
  score: number;
  comboStreak: number;
  stonesSent: number;
  miniGridHex: string;
  timeline: GhostTimelinePoint[];
}

interface WsAttachment {
  userId: string;
  slot: 1 | 2;
}

/**
 * Authoritative 90-Second Same-Seed Live 1v1 Battle Room (WebSocket Hibernation + SQLite + DO Alarms).
 * - One Durable Object instance per active 1v1 match (horizontal infinite scaling).
 * - Validates every move with `BlockGridEngine`, routes Cracked Stone attacks, streams opponent
 *   81-bit mini-grid & score live, executes Ghost Replay ticks via DO Alarm, persists ELO + Win Chests
 *   + new Ghost Replays into Cloudflare D1, and supports instant 1-Tap Rematch on the same WebSocket!
 */
export class MatchRoomDO extends DurableObject<AppEnv> {
  constructor(ctx: DurableObjectState, env: AppEnv) {
    super(ctx, env);
    ctx.blockConcurrencyWhile(async () => {
      this.ctx.storage.sql.exec(`
        CREATE TABLE IF NOT EXISTS room_kv (
          k TEXT PRIMARY KEY,
          v TEXT NOT NULL
        );
      `);
    });
  }

  private getState(): RoomStateRecord | null {
    const row = this.ctx.storage.sql.exec<{ v: string }>("SELECT v FROM room_kv WHERE k = 'room'").toArray()[0];
    return row ? (JSON.parse(row.v) as RoomStateRecord) : null;
  }

  private saveState(state: RoomStateRecord): void {
    this.ctx.storage.sql.exec(
      "INSERT OR REPLACE INTO room_kv (k, v) VALUES ('room', ?)",
      JSON.stringify(state),
    );
  }

  private getPlayer(slot: 1 | 2): PlayerStateRecord | null {
    const row = this.ctx.storage.sql
      .exec<{ v: string }>("SELECT v FROM room_kv WHERE k = ?", `p${slot}`)
      .toArray()[0];
    return row ? (JSON.parse(row.v) as PlayerStateRecord) : null;
  }

  private savePlayer(player: PlayerStateRecord): void {
    this.ctx.storage.sql.exec(
      "INSERT OR REPLACE INTO room_kv (k, v) VALUES (?, ?)",
      `p${player.slot}`,
      JSON.stringify(player),
    );
  }

  private createFreshPlayerState(slot: 1 | 2, profile: PlayerPublicProfile, matchSeed: string, isGhost: boolean): PlayerStateRecord {
    const engine = new BlockGridEngine(9);
    const tray0 = generateDeterministicTray(matchSeed, 0);
    return {
      slot,
      userId: profile.userId,
      profile,
      isGhost,
      connected: isGhost,
      ready: isGhost,
      gridCells: engine.exportCells(),
      trayIndex: 0,
      trayPieces: tray0,
      score: 0,
      comboStreak: 0,
      stonesSent: 0,
      miniGridHex: engine.encodeMiniGridHex(),
      timeline: [],
    };
  }

  async initRoom(config: InitRoomConfig): Promise<{ initialized: true; roomId: string }> {
    const state: RoomStateRecord = {
      roomId: config.roomId,
      mode: config.mode,
      status: "waiting",
      matchSeed: config.matchSeed,
      durationSec: config.durationSec,
      startedAtMs: 0,
      endsAtMs: 0,
      ghostReplay: config.ghostReplay,
      ghostEventCursor: 0,
      rematchVoters: [],
      matchNumber: 1,
    };
    this.saveState(state);
    this.savePlayer(this.createFreshPlayerState(1, config.player1, config.matchSeed, false));

    if (config.player2) {
      this.savePlayer(
        this.createFreshPlayerState(2, config.player2, config.matchSeed, Boolean(config.ghostReplay)),
      );
    }

    // Cleanup alarm if room is never joined within 5 minutes
    await this.ctx.storage.setAlarm(Date.now() + 5 * 60_000);
    return { initialized: true, roomId: config.roomId };
  }

  async attachSecondPlayer(player2: PlayerPublicProfile): Promise<{ attached: true }> {
    const state = this.getState();
    if (!state) throw new Error("Room not initialized");
    this.savePlayer(this.createFreshPlayerState(2, player2, state.matchSeed, false));
    // Notify Player 1 if already connected in Friend Room waiting lobby
    const p1 = this.getPlayer(1);
    if (p1) {
      this.sendToUser(p1.userId, this.buildRoomStateMsg(state, p1, this.getPlayer(2)));
    }
    return { attached: true };
  }

  async fetch(request: Request): Promise<Response> {
    if (request.headers.get("Upgrade")?.toLowerCase() !== "websocket") {
      const state = this.getState();
      return Response.json({ room: state, p1: this.getPlayer(1)?.profile ?? null, p2: this.getPlayer(2)?.profile ?? null });
    }

    const state = this.getState();
    if (!state) return new Response("Room not initialized", { status: 404 });

    const token = extractBearerToken(request);
    if (!token) return new Response("Missing JWT token", { status: 401 });
    const payload = await verifyJwt(token, resolveJwtSecret(this.env));
    if (!payload) return new Response("Invalid JWT token", { status: 401 });

    const p1 = this.getPlayer(1);
    const p2 = this.getPlayer(2);
    let myPlayer: PlayerStateRecord | null = null;
    if (p1 && p1.userId === payload.sub) myPlayer = p1;
    else if (p2 && p2.userId === payload.sub) myPlayer = p2;

    if (!myPlayer) {
      return new Response("Player is not a participant in this room", { status: 403 });
    }

    const pair = new WebSocketPair();
    const client = pair[0];
    const server = pair[1];

    // Close any previous stale socket for the same user (seamless reconnect!)
    for (const existing of this.ctx.getWebSockets()) {
      const att = existing.deserializeAttachment() as WsAttachment | null;
      if (att?.userId === myPlayer.userId) {
        try {
          existing.close(1000, "Replaced by newer connection");
        } catch {
          // ignore
        }
      }
    }

    this.ctx.acceptWebSocket(server);
    server.serializeAttachment({ userId: myPlayer.userId, slot: myPlayer.slot } satisfies WsAttachment);

    myPlayer.connected = true;
    myPlayer.ready = true;
    this.savePlayer(myPlayer);

    const rival = myPlayer.slot === 1 ? this.getPlayer(2) : this.getPlayer(1);
    server.send(JSON.stringify(this.buildRoomStateMsg(state, myPlayer, rival)));

    // Auto-start match once both slots exist and are ready (instant for Ghost matches!)
    const freshP1 = this.getPlayer(1);
    const freshP2 = this.getPlayer(2);
    if (state.status === "waiting" && freshP1?.ready && freshP2?.ready) {
      await this.startMatch(state, freshP1, freshP2);
    }

    return new Response(null, { status: 101, webSocket: client });
  }

  async webSocketMessage(ws: WebSocket, message: string | ArrayBuffer): Promise<void> {
    const att = ws.deserializeAttachment() as WsAttachment | null;
    if (!att) return;

    const raw = typeof message === "string" ? message : new TextDecoder().decode(message);
    let msg: ClientWsMessage;
    try {
      msg = JSON.parse(raw) as ClientWsMessage;
    } catch {
      this.safeSend(ws, { type: "ERROR", message: "Invalid JSON payload" });
      return;
    }

    if (msg.type === "PING") {
      this.safeSend(ws, { type: "PONG", ts: msg.ts, serverTimeMs: Date.now() });
      return;
    }

    const state = this.getState();
    if (!state) {
      this.safeSend(ws, { type: "ERROR", message: "Room missing" });
      return;
    }

    const me = this.getPlayer(att.slot);
    const rival = this.getPlayer(att.slot === 1 ? 2 : 1);
    if (!me) return;

    if (msg.type === "READY") {
      me.ready = true;
      this.savePlayer(me);
      if (state.status === "waiting" && rival?.ready) {
        await this.startMatch(state, att.slot === 1 ? me : rival, att.slot === 1 ? rival : me);
      }
      return;
    }

    if (msg.type === "EMOTE") {
      const allowed = ["nice", "wow", "fire", "gg", "rematch"];
      if (allowed.includes(msg.emote) && rival && !rival.isGhost) {
        this.sendToUser(rival.userId, { type: "EMOTE", fromUserId: me.userId, emote: msg.emote });
      }
      return;
    }

    if (msg.type === "FORFEIT") {
      if (state.status === "active") {
        // Rival wins immediately
        if (rival) {
          rival.score = Math.max(rival.score, me.score + 1);
          this.savePlayer(rival);
        }
        await this.finishMatch(state);
      }
      return;
    }

    if (msg.type === "FINISH_NOW") {
      if (state.status === "active") {
        await this.finishMatch(state);
      }
      return;
    }

    if (msg.type === "REQUEST_REMATCH") {
      await this.handleRematchRequest(state, me, rival);
      return;
    }

    if (msg.type === "MOVE") {
      await this.handleMove(ws, state, me, rival, msg);
    }
  }

  async webSocketClose(ws: WebSocket, code: number, reason: string): Promise<void> {
    const att = ws.deserializeAttachment() as WsAttachment | null;
    if (att) {
      const player = this.getPlayer(att.slot);
      if (player) {
        player.connected = false;
        this.savePlayer(player);
      }
    }
    try {
      ws.close(code, reason);
    } catch {
      // already closed
    }
  }

  async alarm(): Promise<void> {
    const state = this.getState();
    if (!state) return;

    if (state.status === "active") {
      const now = Date.now();
      if (state.ghostReplay) {
        await this.advanceGhostReplay(state, now);
      }
      if (now >= state.endsAtMs) {
        await this.finishMatch(state);
        return;
      }
      await this.scheduleNextAlarm(state, now);
    }
  }

  private async startMatch(state: RoomStateRecord, p1: PlayerStateRecord, p2: PlayerStateRecord): Promise<void> {
    const now = Date.now();
    state.status = "active";
    state.startedAtMs = now;
    state.endsAtMs = now + state.durationSec * 1000;
    state.ghostEventCursor = 0;
    state.rematchVoters = [];
    this.saveState(state);

    const tray0 = generateDeterministicTray(state.matchSeed, 0);
    this.sendToUser(p1.userId, {
      type: "MATCH_START",
      roomId: state.roomId,
      matchSeed: state.matchSeed,
      startedAtMs: state.startedAtMs,
      endsAtMs: state.endsAtMs,
      durationSec: state.durationSec,
      opponent: p2.profile,
      trayIndex: 0,
      trayPieces: tray0,
    });
    if (!p2.isGhost) {
      this.sendToUser(p2.userId, {
        type: "MATCH_START",
        roomId: state.roomId,
        matchSeed: state.matchSeed,
        startedAtMs: state.startedAtMs,
        endsAtMs: state.endsAtMs,
        durationSec: state.durationSec,
        opponent: p1.profile,
        trayIndex: 0,
        trayPieces: tray0,
      });
    }

    await this.scheduleNextAlarm(state, now);
  }

  private async scheduleNextAlarm(state: RoomStateRecord, now: number): Promise<void> {
    if (state.ghostReplay && state.ghostEventCursor < state.ghostReplay.timeline.length) {
      const nextPt = state.ghostReplay.timeline[state.ghostEventCursor];
      const nextEventAt = state.startedAtMs + nextPt.t * 1000;
      const target = Math.min(state.endsAtMs, Math.max(now + 250, nextEventAt));
      await this.ctx.storage.setAlarm(target);
      return;
    }
    await this.ctx.storage.setAlarm(Math.max(now + 200, state.endsAtMs));
  }

  private async advanceGhostReplay(state: RoomStateRecord, now: number): Promise<void> {
    if (!state.ghostReplay) return;
    const elapsedSec = (now - state.startedAtMs) / 1000;
    const p1 = this.getPlayer(1);
    const ghost = this.getPlayer(2);
    if (!p1 || !ghost) return;

    let updated = false;
    let totalAttackStones = 0;

    while (state.ghostEventCursor < state.ghostReplay.timeline.length) {
      const pt = state.ghostReplay.timeline[state.ghostEventCursor];
      if (pt.t > elapsedSec) break;
      ghost.score = pt.score;
      ghost.comboStreak = pt.combo;
      totalAttackStones += pt.attack;
      state.ghostEventCursor += 1;
      updated = true;
    }

    if (!updated) return;

    // Synthesize plausible ghost mini-board activity hex from score
    const ghostEngine = new BlockGridEngine(9);
    const seedCells = Math.min(48, 8 + Math.floor(ghost.score / 35));
    ghostEngine.injectCrackedStones(seedCells, `${state.matchSeed}:ghost:${state.ghostEventCursor}`);
    ghost.miniGridHex = ghostEngine.encodeMiniGridHex();

    this.saveState(state);
    this.savePlayer(ghost);

    const remainingMs = Math.max(0, state.endsAtMs - now);
    this.sendToUser(p1.userId, {
      type: "OPPONENT_STATE",
      score: ghost.score,
      comboStreak: ghost.comboStreak,
      miniGridHex: ghost.miniGridHex,
      remainingMs,
    });

    if (totalAttackStones > 0) {
      const p1Engine = new BlockGridEngine(9);
      p1Engine.loadCells(p1.gridCells);
      const injected = p1Engine.injectCrackedStones(
        Math.min(2, totalAttackStones),
        `${state.matchSeed}:gatk:${state.ghostEventCursor}`,
      );
      if (injected.length > 0) {
        p1.gridCells = p1Engine.exportCells();
        p1.miniGridHex = p1Engine.encodeMiniGridHex();
        this.savePlayer(p1);
        this.sendToUser(p1.userId, {
          type: "ATTACK_CRACKED_STONE",
          fromUserId: ghost.userId,
          count: injected.length,
          cells: injected,
          grid: p1.gridCells,
        });
      }
    }
  }

  private async handleMove(
    ws: WebSocket,
    state: RoomStateRecord,
    me: PlayerStateRecord,
    rival: PlayerStateRecord | null,
    msg: Extract<ClientWsMessage, { type: "MOVE" }>,
  ): Promise<void> {
    const now = Date.now();
    if (state.status !== "active") {
      this.safeSend(ws, { type: "ERROR", message: `Match is not active (status=${state.status})` });
      return;
    }
    if (now >= state.endsAtMs) {
      await this.finishMatch(state);
      return;
    }

    const remainingMs = Math.max(0, state.endsAtMs - now);
    if (msg.trayIndex !== me.trayIndex || msg.pieceSlot < 0 || msg.pieceSlot > 2) {
      this.safeSend(ws, {
        type: "MOVE_ACK",
        accepted: false,
        reason: "Stale trayIndex or invalid pieceSlot",
        score: me.score,
        pointsEarned: 0,
        linesCleared: 0,
        subgridsCleared: 0,
        comboStreak: me.comboStreak,
        attackStonesSent: 0,
        crackedStonesCleared: 0,
        grid: me.gridCells,
        trayIndex: me.trayIndex,
        trayPieces: me.trayPieces,
        remainingMs,
      });
      return;
    }

    const pieceIdIndex = me.trayPieces[msg.pieceSlot];
    if (pieceIdIndex === null || pieceIdIndex === undefined) {
      this.safeSend(ws, {
        type: "MOVE_ACK",
        accepted: false,
        reason: "Piece slot already consumed",
        score: me.score,
        pointsEarned: 0,
        linesCleared: 0,
        subgridsCleared: 0,
        comboStreak: me.comboStreak,
        attackStonesSent: 0,
        crackedStonesCleared: 0,
        grid: me.gridCells,
        trayIndex: me.trayIndex,
        trayPieces: me.trayPieces,
        remainingMs,
      });
      return;
    }

    const basePiece = PIECE_LIBRARY[pieceIdIndex];
    const rotatedPiece = rotatePieceClockwise(basePiece, msg.rotations ?? 0);

    const engine = new BlockGridEngine(9);
    engine.loadCells(me.gridCells);
    engine.score = me.score;
    engine.comboStreak = me.comboStreak;

    const outcome = engine.placePiece(rotatedPiece, msg.row, msg.col);
    if (!outcome.placed) {
      this.safeSend(ws, {
        type: "MOVE_ACK",
        accepted: false,
        reason: "Illegal grid placement",
        score: me.score,
        pointsEarned: 0,
        linesCleared: 0,
        subgridsCleared: 0,
        comboStreak: me.comboStreak,
        attackStonesSent: 0,
        crackedStonesCleared: 0,
        grid: me.gridCells,
        trayIndex: me.trayIndex,
        trayPieces: me.trayPieces,
        remainingMs,
      });
      return;
    }

    me.gridCells = engine.exportCells();
    me.score = engine.score;
    me.comboStreak = outcome.comboStreak;
    me.stonesSent += outcome.attackStonesTriggered;
    me.miniGridHex = engine.encodeMiniGridHex();
    me.trayPieces[msg.pieceSlot] = null;

    if (me.trayPieces.every((p) => p === null)) {
      me.trayIndex += 1;
      me.trayPieces = generateDeterministicTray(state.matchSeed, me.trayIndex);
    }

    // Record compact point for Ghost Replay library
    const elapsedSec = Math.max(1, Math.round((now - state.startedAtMs) / 1000));
    me.timeline.push({
      t: elapsedSec,
      score: me.score,
      combo: me.comboStreak,
      attack: outcome.attackStonesTriggered,
    });

    this.savePlayer(me);

    this.safeSend(ws, {
      type: "MOVE_ACK",
      accepted: true,
      score: me.score,
      pointsEarned: outcome.pointsEarned,
      linesCleared: outcome.linesCleared,
      subgridsCleared: outcome.subgridsCleared,
      comboStreak: outcome.comboStreak,
      attackStonesSent: outcome.attackStonesTriggered,
      crackedStonesCleared: outcome.crackedStonesCleared,
      grid: me.gridCells,
      trayIndex: me.trayIndex,
      trayPieces: me.trayPieces,
      remainingMs,
    });

    if (rival && !rival.isGhost) {
      this.sendToUser(rival.userId, {
        type: "OPPONENT_STATE",
        score: me.score,
        comboStreak: me.comboStreak,
        miniGridHex: me.miniGridHex,
        remainingMs,
      });

      if (outcome.attackStonesTriggered > 0) {
        const rivalEngine = new BlockGridEngine(9);
        rivalEngine.loadCells(rival.gridCells);
        const cells = rivalEngine.injectCrackedStones(
          outcome.attackStonesTriggered,
          `${state.matchSeed}:atk:${me.slot}:${me.trayIndex}:${me.score}`,
        );
        if (cells.length > 0) {
          rival.gridCells = rivalEngine.exportCells();
          rival.miniGridHex = rivalEngine.encodeMiniGridHex();
          this.savePlayer(rival);
          this.sendToUser(rival.userId, {
            type: "ATTACK_CRACKED_STONE",
            fromUserId: me.userId,
            count: cells.length,
            cells,
            grid: rival.gridCells,
          });
        }
      }
    }
  }

  private async finishMatch(state: RoomStateRecord): Promise<void> {
    if (state.status === "finished") return;
    state.status = "finished";
    state.rematchVoters = [];
    this.saveState(state);
    await this.ctx.storage.deleteAlarm();

    const p1 = this.getPlayer(1);
    const p2 = this.getPlayer(2);
    if (!p1 || !p2) return;

    const isDraw = p1.score === p2.score;
    const winnerId = isDraw ? null : p1.score > p2.score ? p1.userId : p2.userId;

    const p1Outcome: 1 | 0.5 | 0 = isDraw ? 0.5 : winnerId === p1.userId ? 1 : 0;
    const p2Outcome: 1 | 0.5 | 0 = isDraw ? 0.5 : winnerId === p2.userId ? 1 : 0;

    // Friend Rooms do not farm ranked ELO, while Ranked 90s Duels adjust ELO cleanly
    const p1Delta =
      state.mode === "duel_90s" ? calculateEloDelta(p1.profile.eloRating, p2.profile.eloRating, p1Outcome) : 0;
    const p2Delta =
      state.mode === "duel_90s" && !p2.isGhost
        ? calculateEloDelta(p2.profile.eloRating, p1.profile.eloRating, p2Outcome)
        : 0;

    const p1Result = await this.commitPlayerMatchStats(p1, p1Outcome, p1Delta);
    const p2Result = p2.isGhost
      ? { newElo: p2.profile.eloRating, newWinStreak: p2.profile.winStreak, coinsEarned: 0, chestDrop: null }
      : await this.commitPlayerMatchStats(p2, p2Outcome, p2Delta);

    // Record match history & save strong human timeline into ghost_replays for future <5s matchmaking!
    const nowIso = new Date().toISOString();
    const matchId = generateSecureId("mat");
    const statements: D1PreparedStatement[] = [
      this.env.DB.prepare(
        `INSERT INTO matches (id, mode, match_seed, player1_id, player2_id, is_ghost_opponent, player1_score, player2_score, winner_id, p1_elo_delta, p2_elo_delta, finished_at)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
      ).bind(
        matchId,
        state.mode,
        state.matchSeed,
        p1.userId,
        p2.userId,
        p2.isGhost ? 1 : 0,
        p1.score,
        p2.score,
        winnerId,
        p1Delta,
        p2Delta,
        nowIso,
      ),
    ];

    for (const candidate of [p1, p2]) {
      if (!candidate.isGhost && candidate.score >= 80 && candidate.timeline.length >= 1) {
        const eloBucket = Math.round(candidate.profile.eloRating / 50) * 50;
        statements.push(
          this.env.DB.prepare(
            `INSERT INTO ghost_replays (id, elo_bucket, match_seed, final_score, display_name, avatar_id, frame_id, skin_id, timeline_json, created_at)
             VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
          ).bind(
            generateSecureId("gh"),
            eloBucket,
            state.matchSeed,
            candidate.score,
            candidate.profile.displayName,
            candidate.profile.avatarId,
            candidate.profile.frameId,
            candidate.profile.skinId,
            JSON.stringify(candidate.timeline.slice(-40)),
            nowIso,
          ),
        );
      }
    }

    await this.env.DB.batch(statements);

    // Update cached profiles inside room so 1-Tap Rematch reflects fresh ELO & streak
    p1.profile.eloRating = p1Result.newElo;
    p1.profile.winStreak = p1Result.newWinStreak;
    this.savePlayer(p1);
    if (!p2.isGhost) {
      p2.profile.eloRating = p2Result.newElo;
      p2.profile.winStreak = p2Result.newWinStreak;
      this.savePlayer(p2);
    }

    this.sendToUser(p1.userId, {
      type: "MATCH_END",
      roomId: state.roomId,
      winnerId,
      isDraw,
      myScore: p1.score,
      opponentScore: p2.score,
      eloDelta: p1Delta,
      newElo: p1Result.newElo,
      newWinStreak: p1Result.newWinStreak,
      coinsEarned: p1Result.coinsEarned,
      chestDrop: p1Result.chestDrop,
      rematchAvailable: true,
    });

    if (!p2.isGhost) {
      this.sendToUser(p2.userId, {
        type: "MATCH_END",
        roomId: state.roomId,
        winnerId,
        isDraw,
        myScore: p2.score,
        opponentScore: p1.score,
        eloDelta: p2Delta,
        newElo: p2Result.newElo,
        newWinStreak: p2Result.newWinStreak,
        coinsEarned: p2Result.coinsEarned,
        chestDrop: p2Result.chestDrop,
        rematchAvailable: true,
      });
    }
  }

  private async commitPlayerMatchStats(
    player: PlayerStateRecord,
    outcome: 1 | 0.5 | 0,
    eloDelta: number,
  ): Promise<{ newElo: number; newWinStreak: number; coinsEarned: number; chestDrop: ChestDropSummary | null }> {
    const row = await this.env.DB.prepare("SELECT * FROM users WHERE id = ?")
      .bind(player.userId)
      .first<UserRow>();
    if (!row) {
      return { newElo: player.profile.eloRating, newWinStreak: 0, coinsEarned: 0, chestDrop: null };
    }

    const newElo = Math.max(600, row.elo_rating + eloDelta);
    const div = divisionForElo(newElo);
    const won = outcome === 1;
    const newWinStreak = won ? row.win_streak + 1 : 0;
    const bestWinStreak = Math.max(row.best_win_streak, newWinStreak);
    const newTotalWins = row.total_wins + (won ? 1 : 0);
    const streakBonus = won && newWinStreak >= 3 ? 20 : 0;
    const coinsEarned = (won ? 120 : outcome === 0.5 ? 70 : 40) + streakBonus;
    const xpEarned = won ? 110 : 50;
    const nowIso = new Date().toISOString();

    const stmts: D1PreparedStatement[] = [
      this.env.DB.prepare(
        `UPDATE users
         SET elo_rating = ?, division_index = ?, win_streak = ?, best_win_streak = ?,
             xp = xp + ?, total_wins = ?, total_matches = total_matches + 1, last_seen_at = ?
         WHERE id = ?`,
      ).bind(newElo, div.index, newWinStreak, bestWinStreak, xpEarned, newTotalWins, nowIso, player.userId),
      this.env.DB.prepare(
        "UPDATE wallets SET coins = coins + ?, season_xp = season_xp + ?, updated_at = ? WHERE user_id = ?",
      ).bind(coinsEarned, xpEarned, nowIso, player.userId),
    ];

    let chestDrop: ChestDropSummary | null = null;
    if (won) {
      const existingSlots = await this.env.DB.prepare(
        "SELECT slot_index FROM win_chest_slots WHERE user_id = ?",
      )
        .bind(player.userId)
        .all<{ slot_index: number }>();
      const taken = new Set((existingSlots.results ?? []).map((r) => r.slot_index));
      let openSlot = -1;
      for (let s = 0; s < 4; s++) {
        if (!taken.has(s)) {
          openSlot = s;
          break;
        }
      }
      if (openSlot >= 0) {
        const rarity = selectWinChestRarity(newTotalWins);
        const spec = CHEST_SPECS[rarity];
        stmts.push(
          this.env.DB.prepare(
            `INSERT INTO win_chest_slots (id, user_id, slot_index, rarity, status, duration_sec, unlock_ready_at, coins_min, coins_max, created_at)
             VALUES (?, ?, ?, ?, 'locked', ?, NULL, ?, ?, ?)`,
          ).bind(
            generateSecureId("ch"),
            player.userId,
            openSlot,
            rarity,
            spec.durationSec,
            spec.coinsMin,
            spec.coinsMax,
            nowIso,
          ),
        );
        chestDrop = {
          slotIndex: openSlot,
          rarity,
          durationSec: spec.durationSec,
          coinsMin: spec.coinsMin,
          coinsMax: spec.coinsMax,
        };
      }
    }

    await this.env.DB.batch(stmts);
    return { newElo, newWinStreak, coinsEarned, chestDrop };
  }

  private async handleRematchRequest(
    state: RoomStateRecord,
    me: PlayerStateRecord,
    rival: PlayerStateRecord | null,
  ): Promise<void> {
    if (state.status !== "finished" || !rival) return;
    if (!state.rematchVoters.includes(me.userId)) {
      state.rematchVoters.push(me.userId);
    }

    const bothReady = rival.isGhost || state.rematchVoters.includes(rival.userId);
    if (!bothReady) {
      this.saveState(state);
      this.broadcast({ type: "REMATCH_STATUS", requestedByUserIds: state.rematchVoters });
      return;
    }

    // Launch instant rematch on the same WebSocket connection with a brand new deterministic seed!
    const newSeed = generateSecureId("seed");
    const now = Date.now();
    state.matchNumber += 1;
    state.matchSeed = newSeed;
    state.status = "active";
    state.startedAtMs = now;
    state.endsAtMs = now + state.durationSec * 1000;
    state.ghostEventCursor = 0;
    state.rematchVoters = [];
    this.saveState(state);

    const freshP1 = this.createFreshPlayerState(1, (this.getPlayer(1) ?? me).profile, newSeed, false);
    const freshP2 = this.createFreshPlayerState(2, (this.getPlayer(2) ?? rival).profile, newSeed, rival.isGhost);
    freshP1.connected = true;
    freshP1.ready = true;
    freshP2.connected = true;
    freshP2.ready = true;
    this.savePlayer(freshP1);
    this.savePlayer(freshP2);

    const tray0 = generateDeterministicTray(newSeed, 0);
    this.broadcast({
      type: "REMATCH_STARTED",
      matchSeed: newSeed,
      startedAtMs: state.startedAtMs,
      endsAtMs: state.endsAtMs,
      durationSec: state.durationSec,
      trayIndex: 0,
      trayPieces: tray0,
      grid: freshP1.gridCells,
    });

    await this.scheduleNextAlarm(state, now);
  }

  private buildRoomStateMsg(
    state: RoomStateRecord,
    me: PlayerStateRecord,
    rival: PlayerStateRecord | null,
  ): ServerWsMessage {
    return {
      type: "ROOM_STATE",
      roomId: state.roomId,
      mode: state.mode,
      status: state.status,
      matchSeed: state.matchSeed,
      durationSec: state.durationSec,
      remainingMs: state.status === "active" ? Math.max(0, state.endsAtMs - Date.now()) : state.durationSec * 1000,
      self: me.profile,
      opponent: rival?.profile ?? null,
      grid: me.gridCells,
      trayIndex: me.trayIndex,
      trayPieces: me.trayPieces,
      score: me.score,
      comboStreak: me.comboStreak,
      opponentScore: rival?.score ?? 0,
      opponentMiniGridHex: rival?.miniGridHex ?? "",
    };
  }

  private sendToUser(userId: string, payload: ServerWsMessage): void {
    const serialized = JSON.stringify(payload);
    for (const ws of this.ctx.getWebSockets()) {
      const att = ws.deserializeAttachment() as WsAttachment | null;
      if (att?.userId === userId) {
        try {
          ws.send(serialized);
        } catch {
          // ignore dropped socket
        }
      }
    }
  }

  private broadcast(payload: ServerWsMessage): void {
    const serialized = JSON.stringify(payload);
    for (const ws of this.ctx.getWebSockets()) {
      try {
        ws.send(serialized);
      } catch {
        // ignore dropped socket
      }
    }
  }

  private safeSend(ws: WebSocket, payload: ServerWsMessage): void {
    try {
      ws.send(JSON.stringify(payload));
    } catch {
      // ignore
    }
  }
}
