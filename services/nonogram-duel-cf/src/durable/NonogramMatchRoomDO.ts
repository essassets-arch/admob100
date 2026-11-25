import { DurableObject } from "cloudflare:workers";
import {
  applyNonogramCellAction,
  encodeSilhouetteHex,
  generateDeterministicDuelPuzzle,
  type GeneratedDuelPuzzle,
} from "../engine/nonogramDuel";
import { buildDuelReelSequence } from "../lib/characters";
import { CHEST_SPECS, calculateEloDelta, divisionForElo, selectWinChestRarity } from "../lib/elo";
import { extractBearerToken, generateSecureId, resolveJwtSecret, verifyJwt } from "../lib/jwt";
import type {
  AppEnv,
  CellState,
  ChestDropSummary,
  ClientWsMessage,
  GhostReplayPayload,
  GhostTimelinePoint,
  PlayerPublicProfile,
  PuzzlePublicPayload,
  ServerWsMessage,
  UserRow,
} from "../types";

export interface InitNonogramRoomConfig {
  roomId: string;
  mode: "duel_5x5" | "duel_10x10" | "friend_room";
  boardSize: 5 | 10;
  matchSeed: string;
  durationSec: number;
  player1: PlayerPublicProfile;
  player2: PlayerPublicProfile | null;
  ghostReplay: GhostReplayPayload | null;
}

interface RoomStateRecord {
  roomId: string;
  mode: "duel_5x5" | "duel_10x10" | "friend_room";
  boardSize: 5 | 10;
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
  board: CellState[];
  clearedRows: number[];
  clearedCols: number[];
  progressPct: number;
  score: number;
  mistakes: number;
  linesCleared: number;
  silhouetteHex: string;
  inkSplashUntilMs: number;
  timeline: GhostTimelinePoint[];
}

interface WsAttachment {
  userId: string;
  slot: 1 | 2;
}

function toPublicPuzzle(p: GeneratedDuelPuzzle): PuzzlePublicPayload {
  return {
    boardSize: p.boardSize,
    title: p.title,
    totalInkCells: p.totalInkCells,
    rowClues: p.rowClues,
    colClues: p.colClues,
  };
}

/**
 * Authoritative Live 1v1 Nonogram Duel Room (Cloudflare Durable Object + WebSocket Hibernation).
 */
export class NonogramMatchRoomDO extends DurableObject<AppEnv> {
  constructor(ctx: DurableObjectState, env: AppEnv) {
    super(ctx, env);
    ctx.blockConcurrencyWhile(async () => {
      this.ctx.storage.sql.exec("CREATE TABLE IF NOT EXISTS room_kv (k TEXT PRIMARY KEY, v TEXT NOT NULL);");
    });
  }

  private getState(): RoomStateRecord | null {
    const row = this.ctx.storage.sql.exec<{ v: string }>("SELECT v FROM room_kv WHERE k = 'room'").toArray()[0];
    return row ? (JSON.parse(row.v) as RoomStateRecord) : null;
  }

  private saveState(state: RoomStateRecord): void {
    this.ctx.storage.sql.exec("INSERT OR REPLACE INTO room_kv (k, v) VALUES ('room', ?)", JSON.stringify(state));
  }

  private getPlayer(slot: 1 | 2): PlayerStateRecord | null {
    const row = this.ctx.storage.sql.exec<{ v: string }>("SELECT v FROM room_kv WHERE k = ?", `p${slot}`).toArray()[0];
    return row ? (JSON.parse(row.v) as PlayerStateRecord) : null;
  }

  private savePlayer(player: PlayerStateRecord): void {
    this.ctx.storage.sql.exec("INSERT OR REPLACE INTO room_kv (k, v) VALUES (?, ?)", `p${player.slot}`, JSON.stringify(player));
  }

  private createFreshPlayer(slot: 1 | 2, profile: PlayerPublicProfile, boardSize: 5 | 10, isGhost: boolean): PlayerStateRecord {
    const board: CellState[] = Array.from({ length: boardSize * boardSize }, () => 0 as CellState);
    return {
      slot,
      userId: profile.userId,
      profile,
      isGhost,
      connected: isGhost,
      ready: isGhost,
      board,
      clearedRows: [],
      clearedCols: [],
      progressPct: 0,
      score: 0,
      mistakes: 0,
      linesCleared: 0,
      silhouetteHex: encodeSilhouetteHex(board),
      inkSplashUntilMs: 0,
      timeline: [],
    };
  }

  async initRoom(config: InitNonogramRoomConfig): Promise<{ initialized: true; roomId: string }> {
    const state: RoomStateRecord = {
      roomId: config.roomId,
      mode: config.mode,
      boardSize: config.boardSize,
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
    this.savePlayer(this.createFreshPlayer(1, config.player1, config.boardSize, false));
    if (config.player2) {
      this.savePlayer(this.createFreshPlayer(2, config.player2, config.boardSize, Boolean(config.ghostReplay)));
    }
    await this.ctx.storage.setAlarm(Date.now() + 5 * 60_000);
    return { initialized: true, roomId: config.roomId };
  }

  async attachSecondPlayer(player2: PlayerPublicProfile): Promise<{ attached: true }> {
    const state = this.getState();
    if (!state) throw new Error("Room not initialized");
    this.savePlayer(this.createFreshPlayer(2, player2, state.boardSize, false));
    const p1 = this.getPlayer(1);
    if (p1) {
      const puzzle = generateDeterministicDuelPuzzle(state.matchSeed, state.boardSize);
      this.sendToUser(p1.userId, this.buildRoomStateMsg(state, puzzle, p1, this.getPlayer(2)));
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
    const me = p1?.userId === payload.sub ? p1 : p2?.userId === payload.sub ? p2 : null;
    if (!me) return new Response("Not a participant in this room", { status: 403 });

    const pair = new WebSocketPair();
    const [client, server] = [pair[0], pair[1]];

    for (const existing of this.ctx.getWebSockets()) {
      const att = existing.deserializeAttachment() as WsAttachment | null;
      if (att?.userId === me.userId) {
        try {
          existing.close(1000, "Replaced by reconnect");
        } catch {
          // ignore
        }
      }
    }

    this.ctx.acceptWebSocket(server);
    server.serializeAttachment({ userId: me.userId, slot: me.slot } satisfies WsAttachment);

    me.connected = true;
    me.ready = true;
    this.savePlayer(me);

    const puzzle = generateDeterministicDuelPuzzle(state.matchSeed, state.boardSize);
    const rival = me.slot === 1 ? this.getPlayer(2) : this.getPlayer(1);
    server.send(JSON.stringify(this.buildRoomStateMsg(state, puzzle, me, rival)));

    const freshP1 = this.getPlayer(1);
    const freshP2 = this.getPlayer(2);
    if (state.status === "waiting" && freshP1?.ready && freshP2?.ready) {
      await this.startMatch(state, puzzle, freshP1, freshP2);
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
      this.safeSend(ws, { type: "ERROR", message: "Invalid JSON" });
      return;
    }

    if (msg.type === "PING") {
      this.safeSend(ws, { type: "PONG", ts: msg.ts, serverTimeMs: Date.now() });
      return;
    }

    const state = this.getState();
    if (!state) return;
    const me = this.getPlayer(att.slot);
    const rival = this.getPlayer(att.slot === 1 ? 2 : 1);
    if (!me) return;

    if (msg.type === "READY") {
      me.ready = true;
      this.savePlayer(me);
      if (state.status === "waiting" && rival?.ready) {
        const puzzle = generateDeterministicDuelPuzzle(state.matchSeed, state.boardSize);
        await this.startMatch(state, puzzle, att.slot === 1 ? me : rival, att.slot === 1 ? rival : me);
      }
      return;
    }

    if (msg.type === "EMOTE") {
      if (rival && !rival.isGhost) {
        this.sendToUser(rival.userId, { type: "EMOTE", fromUserId: me.userId, emote: msg.emote });
      }
      return;
    }

    if (msg.type === "FORFEIT") {
      if (state.status === "active") {
        if (rival) {
          rival.progressPct = Math.max(rival.progressPct, Math.min(100, me.progressPct + 1));
          rival.score = Math.max(rival.score, me.score + 1);
          this.savePlayer(rival);
        }
        await this.finishMatch(state);
      }
      return;
    }

    if (msg.type === "FINISH_NOW") {
      if (state.status === "active") await this.finishMatch(state);
      return;
    }

    if (msg.type === "REQUEST_REMATCH") {
      await this.handleRematchRequest(state, me, rival);
      return;
    }

    if (msg.type === "CELL_ACTION") {
      await this.handleCellAction(ws, state, me, rival, msg);
    }
  }

  async webSocketClose(ws: WebSocket, code: number, reason: string): Promise<void> {
    const att = ws.deserializeAttachment() as WsAttachment | null;
    if (att) {
      const p = this.getPlayer(att.slot);
      if (p) {
        p.connected = false;
        this.savePlayer(p);
      }
    }
    try {
      ws.close(code, reason);
    } catch {
      // ignore
    }
  }

  async alarm(): Promise<void> {
    const state = this.getState();
    if (!state || state.status !== "active") return;
    const now = Date.now();
    if (state.ghostReplay) {
      await this.advanceGhostReplay(state, now);
    }
    const freshState = this.getState();
    if (!freshState || freshState.status !== "active") return;
    if (now >= freshState.endsAtMs) {
      await this.finishMatch(freshState);
      return;
    }
    await this.scheduleNextAlarm(freshState, now);
  }

  private async startMatch(
    state: RoomStateRecord,
    puzzle: GeneratedDuelPuzzle,
    p1: PlayerStateRecord,
    p2: PlayerStateRecord,
  ): Promise<void> {
    const now = Date.now();
    state.status = "active";
    state.startedAtMs = now;
    state.endsAtMs = now + state.durationSec * 1000;
    state.ghostEventCursor = 0;
    state.rematchVoters = [];
    this.saveState(state);

    const pubPuzzle = toPublicPuzzle(puzzle);
    this.sendToUser(p1.userId, {
      type: "MATCH_START",
      roomId: state.roomId,
      matchSeed: state.matchSeed,
      startedAtMs: state.startedAtMs,
      endsAtMs: state.endsAtMs,
      durationSec: state.durationSec,
      puzzle: pubPuzzle,
      opponent: p2.profile,
      leftReelSequence: buildDuelReelSequence(p1.profile.characterId, `${state.matchSeed}:L:${p1.userId}`),
      rightReelSequence: buildDuelReelSequence(p2.profile.characterId, `${state.matchSeed}:R:${p2.userId}`),
    });

    if (!p2.isGhost) {
      this.sendToUser(p2.userId, {
        type: "MATCH_START",
        roomId: state.roomId,
        matchSeed: state.matchSeed,
        startedAtMs: state.startedAtMs,
        endsAtMs: state.endsAtMs,
        durationSec: state.durationSec,
        puzzle: pubPuzzle,
        opponent: p1.profile,
        leftReelSequence: buildDuelReelSequence(p2.profile.characterId, `${state.matchSeed}:L:${p2.userId}`),
        rightReelSequence: buildDuelReelSequence(p1.profile.characterId, `${state.matchSeed}:R:${p1.userId}`),
      });
    }

    await this.scheduleNextAlarm(state, now);
  }

  private async scheduleNextAlarm(state: RoomStateRecord, now: number): Promise<void> {
    if (state.ghostReplay && state.ghostEventCursor < state.ghostReplay.timeline.length) {
      const nextPt = state.ghostReplay.timeline[state.ghostEventCursor];
      const target = Math.min(state.endsAtMs, Math.max(now + 250, state.startedAtMs + nextPt.t * 1000));
      await this.ctx.storage.setAlarm(target);
      return;
    }
    await this.ctx.storage.setAlarm(Math.max(now + 250, state.endsAtMs));
  }

  private async advanceGhostReplay(state: RoomStateRecord, now: number): Promise<void> {
    if (!state.ghostReplay) return;
    const elapsedSec = (now - state.startedAtMs) / 1000;
    const p1 = this.getPlayer(1);
    const ghost = this.getPlayer(2);
    if (!p1 || !ghost) return;

    let updated = false;
    let attackTriggered = false;
    while (state.ghostEventCursor < state.ghostReplay.timeline.length) {
      const pt = state.ghostReplay.timeline[state.ghostEventCursor];
      if (pt.t > elapsedSec) break;
      ghost.progressPct = pt.progressPct;
      ghost.score = pt.score;
      ghost.linesCleared = pt.linesCleared;
      if (pt.attack > 0) attackTriggered = true;
      state.ghostEventCursor += 1;
      updated = true;
    }
    if (!updated) return;

    // Synthesize live rival silhouette mask proportional to ghost progress
    const puzzle = generateDeterministicDuelPuzzle(state.matchSeed, state.boardSize);
    const targetCells = Math.round((ghost.progressPct / 100) * puzzle.totalInkCells);
    let placed = 0;
    const synthBoard: CellState[] = Array.from({ length: state.boardSize * state.boardSize }, () => 0 as CellState);
    for (let r = 0; r < state.boardSize && placed < targetCells; r++) {
      for (let c = 0; c < state.boardSize && placed < targetCells; c++) {
        if (puzzle.solution[r][c] === 1) {
          synthBoard[r * state.boardSize + c] = 1;
          placed++;
        }
      }
    }
    ghost.silhouetteHex = encodeSilhouetteHex(synthBoard);
    this.saveState(state);
    this.savePlayer(ghost);

    this.sendToUser(p1.userId, {
      type: "OPPONENT_STATE",
      progressPct: ghost.progressPct,
      score: ghost.score,
      linesCleared: ghost.linesCleared,
      silhouetteHex: ghost.silhouetteHex,
      remainingMs: Math.max(0, state.endsAtMs - now),
    });

    if (attackTriggered) {
      const untilMs = now + 5000;
      p1.inkSplashUntilMs = untilMs;
      this.savePlayer(p1);
      this.sendToUser(p1.userId, {
        type: "ATTACK_INK_SPLASH",
        fromUserId: ghost.userId,
        obscuredRows: [0, 2],
        durationMs: 5000,
        untilMs,
      });
    }

    if (ghost.progressPct >= 100) {
      await this.finishMatch(state);
    }
  }

  private async handleCellAction(
    ws: WebSocket,
    state: RoomStateRecord,
    me: PlayerStateRecord,
    rival: PlayerStateRecord | null,
    msg: Extract<ClientWsMessage, { type: "CELL_ACTION" }>,
  ): Promise<void> {
    const now = Date.now();
    if (state.status !== "active") {
      this.safeSend(ws, { type: "ERROR", message: `Match is not active (${state.status})` });
      return;
    }
    if (now >= state.endsAtMs) {
      await this.finishMatch(state);
      return;
    }

    const puzzle = generateDeterministicDuelPuzzle(state.matchSeed, state.boardSize);
    const clearedRows = new Set(me.clearedRows);
    const clearedCols = new Set(me.clearedCols);
    const outcome = applyNonogramCellAction(puzzle, me.board, clearedRows, clearedCols, msg.row, msg.col, msg.action);

    me.clearedRows = Array.from(clearedRows);
    me.clearedCols = Array.from(clearedCols);
    me.progressPct = outcome.progressPct;
    me.score = Math.max(0, me.score + outcome.pointsEarned);
    if (outcome.isMistake) me.mistakes += 1;
    me.linesCleared = outcome.totalLinesCleared;
    me.silhouetteHex = encodeSilhouetteHex(me.board);

    const elapsedSec = Math.max(1, Math.round((now - state.startedAtMs) / 1000));
    if (outcome.newlyClearedRows.length > 0 || outcome.newlyClearedCols.length > 0 || outcome.completedBoard) {
      me.timeline.push({
        t: elapsedSec,
        progressPct: me.progressPct,
        score: me.score,
        linesCleared: me.linesCleared,
        attack: outcome.crossClearAttackSent ? 1 : 0,
      });
    }
    this.savePlayer(me);

    const remainingMs = Math.max(0, state.endsAtMs - now);
    this.safeSend(ws, {
      type: "CELL_ACK",
      accepted: outcome.accepted,
      row: msg.row,
      col: msg.col,
      appliedState: outcome.appliedState,
      isMistake: outcome.isMistake,
      newlyClearedRows: outcome.newlyClearedRows,
      newlyClearedCols: outcome.newlyClearedCols,
      crossClearAttackSent: outcome.crossClearAttackSent,
      progressPct: me.progressPct,
      score: me.score,
      pointsEarned: outcome.pointsEarned,
      mistakes: me.mistakes,
      linesCleared: me.linesCleared,
      board: me.board,
      remainingMs,
    });

    if (rival && !rival.isGhost) {
      this.sendToUser(rival.userId, {
        type: "OPPONENT_STATE",
        progressPct: me.progressPct,
        score: me.score,
        linesCleared: me.linesCleared,
        silhouetteHex: me.silhouetteHex,
        remainingMs,
      });

      if (outcome.crossClearAttackSent) {
        const untilMs = now + 5500;
        rival.inkSplashUntilMs = untilMs;
        this.savePlayer(rival);
        const obscuredRows = Array.from({ length: state.boardSize }, (_, r) => r)
          .filter((r) => !rival.clearedRows.includes(r))
          .slice(0, 2);
        this.sendToUser(rival.userId, {
          type: "ATTACK_INK_SPLASH",
          fromUserId: me.userId,
          obscuredRows: obscuredRows.length > 0 ? obscuredRows : [0],
          durationMs: 5500,
          untilMs,
        });
      }
    }

    // Instant victory when a player reaches 100% accuracy!
    if (outcome.completedBoard) {
      await this.finishMatch(state);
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

    const p1Rank = p1.progressPct * 10000 + p1.score;
    const p2Rank = p2.progressPct * 10000 + p2.score;
    const isDraw = p1Rank === p2Rank;
    const winnerId = isDraw ? null : p1Rank > p2Rank ? p1.userId : p2.userId;

    const p1Outcome: 1 | 0.5 | 0 = isDraw ? 0.5 : winnerId === p1.userId ? 1 : 0;
    const p2Outcome: 1 | 0.5 | 0 = isDraw ? 0.5 : winnerId === p2.userId ? 1 : 0;

    const isRanked = state.mode !== "friend_room";
    const p1Delta = isRanked ? calculateEloDelta(p1.profile.eloRating, p2.profile.eloRating, p1Outcome) : 0;
    const p2Delta = isRanked && !p2.isGhost ? calculateEloDelta(p2.profile.eloRating, p1.profile.eloRating, p2Outcome) : 0;

    const p1Res = await this.commitStats(p1, p1Outcome, p1Delta);
    const p2Res = p2.isGhost
      ? { newElo: p2.profile.eloRating, newWinStreak: p2.profile.winStreak, coinsEarned: 0, chestDrop: null }
      : await this.commitStats(p2, p2Outcome, p2Delta);

    const nowIso = new Date().toISOString();
    const stmts: D1PreparedStatement[] = [
      this.env.DB.prepare(
        `INSERT INTO nonogram_matches (id, mode, board_size, match_seed, player1_id, player2_id, is_ghost_opponent, player1_progress_pct, player2_progress_pct, player1_score, player2_score, winner_id, p1_elo_delta, p2_elo_delta, finished_at)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
      ).bind(
        generateSecureId("nmat"),
        state.mode,
        state.boardSize,
        state.matchSeed,
        p1.userId,
        p2.userId,
        p2.isGhost ? 1 : 0,
        p1.progressPct,
        p2.progressPct,
        p1.score,
        p2.score,
        winnerId,
        p1Delta,
        p2Delta,
        nowIso,
      ),
    ];

    for (const c of [p1, p2]) {
      if (!c.isGhost && c.progressPct >= 50 && c.timeline.length >= 1) {
        const eloBucket = Math.round(c.profile.eloRating / 50) * 50;
        stmts.push(
          this.env.DB.prepare(
            `INSERT INTO nonogram_ghost_replays (id, elo_bucket, board_size, match_seed, final_score, final_progress_pct, display_name, character_id, skin_id, timeline_json, created_at)
             VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
          ).bind(
            generateSecureId("ngh"),
            eloBucket,
            state.boardSize,
            state.matchSeed,
            c.score,
            c.progressPct,
            c.profile.displayName,
            c.profile.characterId,
            c.profile.skinId,
            JSON.stringify(c.timeline.slice(-30)),
            nowIso,
          ),
        );
      }
    }
    await this.env.DB.batch(stmts);

    p1.profile.eloRating = p1Res.newElo;
    p1.profile.winStreak = p1Res.newWinStreak;
    this.savePlayer(p1);
    if (!p2.isGhost) {
      p2.profile.eloRating = p2Res.newElo;
      p2.profile.winStreak = p2Res.newWinStreak;
      this.savePlayer(p2);
    }

    const puzzle = generateDeterministicDuelPuzzle(state.matchSeed, state.boardSize);
    this.sendToUser(p1.userId, {
      type: "MATCH_END",
      roomId: state.roomId,
      winnerId,
      isDraw,
      myProgressPct: p1.progressPct,
      opponentProgressPct: p2.progressPct,
      myScore: p1.score,
      opponentScore: p2.score,
      eloDelta: p1Delta,
      newElo: p1Res.newElo,
      newWinStreak: p1Res.newWinStreak,
      coinsEarned: p1Res.coinsEarned,
      chestDrop: p1Res.chestDrop,
      solution: puzzle.solution,
      rematchAvailable: true,
    });

    if (!p2.isGhost) {
      this.sendToUser(p2.userId, {
        type: "MATCH_END",
        roomId: state.roomId,
        winnerId,
        isDraw,
        myProgressPct: p2.progressPct,
        opponentProgressPct: p1.progressPct,
        myScore: p2.score,
        opponentScore: p1.score,
        eloDelta: p2Delta,
        newElo: p2Res.newElo,
        newWinStreak: p2Res.newWinStreak,
        coinsEarned: p2Res.coinsEarned,
        chestDrop: p2Res.chestDrop,
        solution: puzzle.solution,
        rematchAvailable: true,
      });
    }
  }

  private async commitStats(
    player: PlayerStateRecord,
    outcome: 1 | 0.5 | 0,
    eloDelta: number,
  ): Promise<{ newElo: number; newWinStreak: number; coinsEarned: number; chestDrop: ChestDropSummary | null }> {
    const row = await this.env.DB.prepare("SELECT * FROM users WHERE id = ?").bind(player.userId).first<UserRow>();
    if (!row) return { newElo: player.profile.eloRating, newWinStreak: 0, coinsEarned: 0, chestDrop: null };

    const newElo = Math.max(600, row.elo_rating + eloDelta);
    const div = divisionForElo(newElo);
    const won = outcome === 1;
    const newWinStreak = won ? row.win_streak + 1 : 0;
    const bestWinStreak = Math.max(row.best_win_streak, newWinStreak);
    const newTotalWins = row.total_wins + (won ? 1 : 0);
    const coinsEarned = (won ? 130 : outcome === 0.5 ? 75 : 45) + (won && newWinStreak >= 3 ? 25 : 0);
    const xpEarned = won ? 120 : 55;
    const nowIso = new Date().toISOString();

    const stmts: D1PreparedStatement[] = [
      this.env.DB.prepare(
        `UPDATE users SET elo_rating = ?, division_index = ?, win_streak = ?, best_win_streak = ?, xp = xp + ?, total_wins = ?, total_matches = total_matches + 1, last_seen_at = ? WHERE id = ?`,
      ).bind(newElo, div.index, newWinStreak, bestWinStreak, xpEarned, newTotalWins, nowIso, player.userId),
      this.env.DB.prepare("UPDATE wallets SET coins = coins + ?, season_xp = season_xp + ?, updated_at = ? WHERE user_id = ?").bind(
        coinsEarned,
        xpEarned,
        nowIso,
        player.userId,
      ),
    ];

    let chestDrop: ChestDropSummary | null = null;
    if (won) {
      const slots = await this.env.DB.prepare("SELECT slot_index FROM win_chest_slots WHERE user_id = ?")
        .bind(player.userId)
        .all<{ slot_index: number }>();
      const taken = new Set((slots.results ?? []).map((r) => r.slot_index));
      const freeSlot = [0, 1, 2, 3].find((s) => !taken.has(s));
      if (freeSlot !== undefined) {
        const rarity = selectWinChestRarity(newTotalWins);
        const spec = CHEST_SPECS[rarity];
        stmts.push(
          this.env.DB.prepare(
            `INSERT INTO win_chest_slots (id, user_id, slot_index, rarity, status, duration_sec, unlock_ready_at, coins_min, coins_max, created_at)
             VALUES (?, ?, ?, ?, 'locked', ?, NULL, ?, ?, ?)`,
          ).bind(generateSecureId("nch"), player.userId, freeSlot, rarity, spec.durationSec, spec.coinsMin, spec.coinsMax, nowIso),
        );
        chestDrop = { slotIndex: freeSlot, rarity, durationSec: spec.durationSec, coinsMin: spec.coinsMin, coinsMax: spec.coinsMax };
      }
    }

    await this.env.DB.batch(stmts);
    return { newElo, newWinStreak, coinsEarned, chestDrop };
  }

  private async handleRematchRequest(state: RoomStateRecord, me: PlayerStateRecord, rival: PlayerStateRecord | null): Promise<void> {
    if (state.status !== "finished" || !rival) return;
    if (!state.rematchVoters.includes(me.userId)) state.rematchVoters.push(me.userId);
    const bothAgreed = rival.isGhost || (state.rematchVoters.includes(me.userId) && state.rematchVoters.includes(rival.userId));

    if (!bothAgreed) {
      this.saveState(state);
      this.sendToUser(me.userId, { type: "REMATCH_STATUS", requestedByUserIds: state.rematchVoters });
      this.sendToUser(rival.userId, { type: "REMATCH_STATUS", requestedByUserIds: state.rematchVoters });
      return;
    }

    const nextSeed = generateSecureId("nseed");
    const now = Date.now();
    state.status = "active";
    state.matchSeed = nextSeed;
    state.startedAtMs = now;
    state.endsAtMs = now + state.durationSec * 1000;
    state.ghostEventCursor = 0;
    state.rematchVoters = [];
    state.matchNumber += 1;
    this.saveState(state);

    const freshP1 = this.createFreshPlayer(1, this.getPlayer(1)!.profile, state.boardSize, false);
    freshP1.connected = true;
    freshP1.ready = true;
    const freshP2 = this.createFreshPlayer(2, this.getPlayer(2)!.profile, state.boardSize, Boolean(state.ghostReplay));
    freshP2.connected = true;
    freshP2.ready = true;
    this.savePlayer(freshP1);
    this.savePlayer(freshP2);

    const puzzle = generateDeterministicDuelPuzzle(nextSeed, state.boardSize);
    const pub = toPublicPuzzle(puzzle);
    const payload: ServerWsMessage = {
      type: "REMATCH_STARTED",
      matchSeed: nextSeed,
      startedAtMs: state.startedAtMs,
      endsAtMs: state.endsAtMs,
      durationSec: state.durationSec,
      puzzle: pub,
      board: freshP1.board,
    };
    this.sendToUser(freshP1.userId, payload);
    if (!freshP2.isGhost) this.sendToUser(freshP2.userId, payload);
    await this.scheduleNextAlarm(state, now);
  }

  private buildRoomStateMsg(
    state: RoomStateRecord,
    puzzle: GeneratedDuelPuzzle,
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
      puzzle: toPublicPuzzle(puzzle),
      self: me.profile,
      opponent: rival ? rival.profile : null,
      leftReelSequence: buildDuelReelSequence(me.profile.characterId, `${state.matchSeed}:L:${me.userId}`),
      rightReelSequence: rival ? buildDuelReelSequence(rival.profile.characterId, `${state.matchSeed}:R:${rival.userId}`) : [],
      board: me.board,
      progressPct: me.progressPct,
      score: me.score,
      mistakes: me.mistakes,
      linesCleared: me.linesCleared,
      opponentProgressPct: rival?.progressPct ?? 0,
      opponentScore: rival?.score ?? 0,
      opponentSilhouetteHex: rival?.silhouetteHex ?? "",
      inkSplashUntilMs: me.inkSplashUntilMs,
    };
  }

  private sendToUser(userId: string, msg: ServerWsMessage): void {
    const data = JSON.stringify(msg);
    for (const ws of this.ctx.getWebSockets()) {
      const att = ws.deserializeAttachment() as WsAttachment | null;
      if (att?.userId === userId) {
        try {
          ws.send(data);
        } catch {
          // ignore closed socket
        }
      }
    }
  }

  private safeSend(ws: WebSocket, msg: ServerWsMessage): void {
    try {
      ws.send(JSON.stringify(msg));
    } catch {
      // ignore
    }
  }
}
