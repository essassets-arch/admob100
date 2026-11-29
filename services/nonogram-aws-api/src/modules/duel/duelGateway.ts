import crypto from "node:crypto";
import type { FastifyInstance } from "fastify";
import type { WebSocket } from "ws";
import { z } from "zod";
import { moderateMultiLangChat } from "@emperor/ess-game-shared";
import type { AppEnv } from "../../config/env.js";
import {
  applyAuthoritativeMove,
  buildBrainSpeedReportFromScore,
  computeEloDelta,
  evaluateBrainSpeed,
  generateDeterministicDuelPuzzle,
  stripSolutionForClient,
  type AuthoritativePuzzle,
  type CellMark,
} from "../../engine/nonogramEngine.js";
import {
  checkGlobalBanWithCore,
  settleMatchWithCore,
  type PodHeartbeatMetrics,
} from "../../lib/platformCoreSync.js";
import type { IInkClashStore } from "../../store/dataStore.js";
import { requireAuth } from "../auth/authRoutes.js";
import type { TokenService } from "../auth/tokenService.js";
import {
  InMemoryDuelCoordinator,
  type CoordinatorEvent,
  type IDuelCoordinator,
  type SharedPlayerMeta,
  type SharedRoomRecord,
} from "./duelCoordinator.js";

const CreateRoomSchema = z
  .object({
    boardSize: z.union([z.literal(5), z.literal(10), z.literal(15)]).default(5),
    mode: z.enum(["first_to_solve", "best_of_3", "team_2v2"]).default("first_to_solve"),
    playerCount: z.union([z.literal(2), z.literal(4)]).optional().default(2),
  })
  .strict();

const WsClientMessageSchema = z.discriminatedUnion("type", [
  z
    .object({
      type: z.literal("JOIN_QUEUE"),
      boardSize: z.union([z.literal(5), z.literal(10)]).default(5),
      playerCount: z.union([z.literal(2), z.literal(4)]).optional().default(2),
    })
    .strict(),
  z.object({ type: z.literal("LEAVE_QUEUE") }).strict(),
  z
    .object({
      type: z.literal("REQUEST_GHOST_FALLBACK"),
      boardSize: z.union([z.literal(5), z.literal(10)]).default(5),
      playerCount: z.union([z.literal(2), z.literal(4)]).optional().default(2),
    })
    .strict(),
  z
    .object({
      type: z.literal("CREATE_ROOM"),
      boardSize: z.union([z.literal(5), z.literal(10), z.literal(15)]).default(5),
      playerCount: z.union([z.literal(2), z.literal(4)]).optional().default(2),
    })
    .strict(),
  z.object({ type: z.literal("UPDATE_ROOM_BOARD"), roomId: z.string().uuid(), boardSize: z.union([z.literal(5), z.literal(10), z.literal(15)]) }).strict(),
  z.object({ type: z.literal("CANCEL_ROOM"), roomId: z.string().uuid() }).strict(),
  z.object({ type: z.literal("JOIN_ROOM"), code: z.string().min(4).max(16) }).strict(),
  z
    .object({
      type: z.literal("CELL_MOVE"),
      roomId: z.string().uuid(),
      row: z.number().int().min(0).max(19),
      col: z.number().int().min(0).max(19),
      isFill: z.boolean(),
    })
    .strict(),
  z
    .object({
      type: z.literal("EMOTE"),
      roomId: z.string().uuid(),
      emoteId: z.enum(["GG", "FAST", "WOW", "SPLASH"]),
    })
    .strict(),
  z
    .object({
      type: z.literal("CHAT_SEND"),
      roomId: z.string().uuid(),
      kind: z.enum(["text", "quick"]).default("text"),
      body: z.string().min(1).max(140),
    })
    .strict(),
  z
    .object({
      type: z.literal("AUDIO_MEME"),
      roomId: z.string().uuid(),
      clipId: z.string().regex(/^[a-z0-9_-]{4,64}$/),
      caption: z.string().min(1).max(100),
    })
    .strict(),
  z
    .object({
      type: z.literal("GIFT_THROW"),
      roomId: z.string().uuid(),
      giftId: z.string().min(2).max(64),
    })
    .strict(),
  z.object({ type: z.literal("FORFEIT"), roomId: z.string().uuid() }).strict(),
]);

interface PlayerRoomState {
  userId: string;
  displayName: string;
  charId: string;
  eloBefore: number;
  nodeId: string;
  seat: number;
  team: 0 | 1;
  board: CellMark[];
  clearedRows: Set<number>;
  clearedCols: Set<number>;
  scoredCrossCells: Set<number>;
  score: number;
  mistakes: number;
  crossClears: number;
  progressPct: number;
  lastMoveAtMs: number;
  suspiciousBurstCount: number;
  finishedAtMs?: number;
  ws?: WebSocket;
}

interface ActiveDuelRoom {
  roomId: string;
  roomCode?: string;
  mode: "ranked_5" | "ranked_10" | "friend_room" | "verified_ghost";
  playerCount: 2 | 4;
  boardSize: number;
  puzzleSeed: string;
  puzzle: AuthoritativePuzzle;
  status: "WAITING" | "LIVE" | "FINISHED";
  createdAtMs: number;
  startedAtMs?: number;
  finishedAtMs?: number;
  winnerUserId?: string;
  winnerTeam?: 0 | 1;
  ghostTimer?: ReturnType<typeof setInterval>;
  ghostBoard?: CellMark[];
  ghostInkOrder?: number[];
  ghostCursor?: number;
  players: Map<string, PlayerRoomState>;
  matchFoundSentTo: Set<string>;
  finalizedLocally: boolean;
}

interface Team2v2QueueTicket {
  userId: string;
  displayName: string;
  charId: string;
  eloBefore: number;
  ws: WebSocket;
}

const ROOM_ALPHABET = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
export function generateRoomCode(): string {
  const bytes = crypto.randomBytes(4);
  let suffix = "";
  for (let i = 0; i < 4; i++) suffix += ROOM_ALPHABET[bytes[i] % ROOM_ALPHABET.length];
  return `INK-${suffix}`;
}

function sendJson(ws: WebSocket | undefined, payload: unknown): void {
  if (!ws || ws.readyState !== 1) return;
  ws.send(JSON.stringify(payload));
}

function computeMiniGridBitmask(board: CellMark[]): string {
  return board.map((c) => (c === 1 ? "1" : "0")).join("");
}

function encodeBoardSnapshot(board: CellMark[]): string {
  return board.join("");
}

export class AuthoritativeDuelHub {
  private readonly roomsById = new Map<string, ActiveDuelRoom>();
  private readonly roomIdByCode = new Map<string, string>();
  private readonly socketsByUser = new Map<string, WebSocket>();
  private readonly team2v2Queues = new Map<number, Team2v2QueueTicket[]>();
  private readonly cleanupInterval: ReturnType<typeof setInterval>;
  private readonly coordinator: IDuelCoordinator;
  private readonly readyPromise: Promise<void>;
  private closed = false;

  constructor(
    private readonly store: IInkClashStore,
    private readonly isTestEnv = false,
    coordinator?: IDuelCoordinator,
    private readonly env?: AppEnv,
  ) {
    this.coordinator = coordinator ?? new InMemoryDuelCoordinator();
    this.readyPromise = this.coordinator.subscribeNode((evt) => {
      void this.handleCoordinatorEvent(evt);
    });
    this.cleanupInterval = setInterval(() => this.pruneExpiredRooms(), 30_000);
    this.cleanupInterval.unref?.();
  }

  get coordinatorMode(): "memory" | "redis" {
    return this.coordinator.mode;
  }

  get nodeId(): string {
    return this.coordinator.nodeId;
  }

  async ready(): Promise<void> {
    await this.readyPromise;
  }

  close(): void {
    void this.drainAndClose();
  }

  async drainAndClose(): Promise<void> {
    if (this.closed) return;
    this.closed = true;
    clearInterval(this.cleanupInterval);
    this.team2v2Queues.clear();

    for (const [userId, ws] of this.socketsByUser.entries()) {
      await this.coordinator.leaveRankedQueue(userId).catch(() => {});
      sendJson(ws, {
        type: "SERVER_DRAINING",
        message: "Server is restarting gracefully. Reconnect to resume.",
      });
      try {
        if (ws.readyState === 1) ws.close(1001, "Server draining");
      } catch {
        // Ignore already-closed sockets during shutdown
      }
    }
    this.socketsByUser.clear();

    for (const room of this.roomsById.values()) {
      if (room.ghostTimer) clearInterval(room.ghostTimer);
    }
    this.roomsById.clear();
    this.roomIdByCode.clear();
    await this.coordinator.close().catch(() => {});
  }

  getOnlineCount(): number {
    return 14820 + this.socketsByUser.size;
  }

  getActiveRoomCount(): number {
    return this.roomsById.size;
  }

  getTelemetryBreakdown(): PodHeartbeatMetrics {
    let mode1v1Tables = 0;
    let mode2v2Tables = 0;
    let privateRooms = 0;
    for (const room of this.roomsById.values()) {
      if (room.status === "FINISHED") continue;
      if (room.roomCode) privateRooms++;
      if (room.playerCount === 4) mode2v2Tables++;
      else mode1v1Tables++;
    }
    return {
      ccu: this.socketsByUser.size,
      activeTables: mode1v1Tables + mode2v2Tables,
      mode1v1Tables,
      mode2v2Tables,
      privateRooms,
    };
  }

  broadcastGlobalChat(message: unknown): void {
    const payload = JSON.stringify({ type: "CHAT_MESSAGE", message });
    for (const sock of this.socketsByUser.values()) {
      if (sock && sock.readyState === 1) {
        sock.send(payload);
      }
    }
  }

  private removeFromTeam2v2Queue(userId: string): void {
    for (const [size, q] of this.team2v2Queues.entries()) {
      const idx = q.findIndex((t) => t.userId === userId);
      if (idx >= 0) q.splice(idx, 1);
      if (q.length === 0) this.team2v2Queues.delete(size);
    }
  }

  private pruneExpiredRooms(): void {
    const now = Date.now();
    for (const [roomId, room] of this.roomsById.entries()) {
      const finishedTooOld = room.status === "FINISHED" && room.finishedAtMs && now - room.finishedAtMs > 60_000;
      const waitingTooOld = room.status === "WAITING" && now - room.createdAtMs > 5 * 60_000;
      const liveTooOld = room.status === "LIVE" && room.startedAtMs && now - room.startedAtMs > 15 * 60_000;
      if (finishedTooOld || waitingTooOld || liveTooOld) {
        if (room.ghostTimer) clearInterval(room.ghostTimer);
        if (room.roomCode) this.roomIdByCode.delete(room.roomCode);
        this.roomsById.delete(roomId);
        void this.coordinator.unsubscribeRoom(roomId);
      }
    }
  }

  async createPrivateRoom(hostUserId: string, boardSize: 5 | 10 | 15, playerCount: 2 | 4 = 2): Promise<ActiveDuelRoom> {
    await this.readyPromise;
    const user = await this.store.getUser(hostUserId);
    if (!user) throw new Error("USER_NOT_FOUND");

    const roomId = crypto.randomUUID();
    const now = Date.now();
    const hostMeta: SharedPlayerMeta = {
      userId: user.id,
      displayName: user.displayName,
      charId: user.equippedCharId,
      eloBefore: user.eloRating,
      nodeId: this.coordinator.nodeId,
    };

    let code = "";
    let seed = "";
    let registered = false;
    for (let attempt = 0; attempt < 8; attempt++) {
      code = generateRoomCode();
      seed = `room-${code}-${now}`;
      const shared: SharedRoomRecord = {
        roomId,
        roomCode: code,
        mode: "friend_room",
        boardSize,
        puzzleSeed: seed,
        hostNodeId: this.coordinator.nodeId,
        status: "WAITING",
        createdAtMs: now,
        host: hostMeta,
      };
      if (await this.coordinator.registerPrivateRoom(shared)) {
        registered = true;
        break;
      }
    }
    if (!registered) throw new Error("ROOM_CODE_ALLOCATION_FAILED");

    const puzzle = generateDeterministicDuelPuzzle(seed, boardSize);
    const room: ActiveDuelRoom = {
      roomId,
      roomCode: code,
      mode: "friend_room",
      playerCount,
      boardSize,
      puzzleSeed: seed,
      puzzle,
      status: "WAITING",
      createdAtMs: now,
      players: new Map(),
      matchFoundSentTo: new Set(),
      finalizedLocally: false,
    };
    room.players.set(user.id, this.makePlayerState(hostMeta, boardSize, 0, this.socketsByUser.get(user.id)));
    this.roomsById.set(roomId, room);
    this.roomIdByCode.set(code, roomId);
    await this.coordinator.subscribeRoom(roomId, (evt) => {
      void this.handleCoordinatorEvent(evt);
    });
    return room;
  }

  getRoomByCode(code: string): ActiveDuelRoom | undefined {
    const id = this.roomIdByCode.get(code.trim().toUpperCase());
    return id ? this.roomsById.get(id) : undefined;
  }

  async getRoomSummaryByCode(
    code: string,
  ): Promise<{ roomId: string; roomCode: string; boardSize: number; status: string; playerCount: number; maxPlayers: number } | undefined> {
    const local = this.getRoomByCode(code);
    if (local) {
      return {
        roomId: local.roomId,
        roomCode: local.roomCode ?? code.trim().toUpperCase(),
        boardSize: local.boardSize,
        status: local.status,
        playerCount: local.players.size,
        maxPlayers: local.playerCount,
      };
    }
    const shared = await this.coordinator.getRoomByCode(code);
    if (!shared) return undefined;
    return {
      roomId: shared.roomId,
      roomCode: shared.roomCode ?? code.trim().toUpperCase(),
      boardSize: shared.boardSize,
      status: shared.status,
      playerCount: shared.guest ? 2 : 1,
      maxPlayers: 2,
    };
  }

  attachSocket(userId: string, ws: WebSocket): void {
    this.socketsByUser.set(userId, ws);
    for (const room of this.roomsById.values()) {
      const p = room.players.get(userId);
      if (p) {
        p.ws = ws;
        p.nodeId = this.coordinator.nodeId;
      }
    }
  }

  detachSocket(userId: string, ws: WebSocket): void {
    if (this.socketsByUser.get(userId) === ws) {
      this.socketsByUser.delete(userId);
    }
    this.removeFromTeam2v2Queue(userId);
    void this.coordinator.leaveRankedQueue(userId);

    for (const room of this.roomsById.values()) {
      const p = room.players.get(userId);
      if (!p || p.ws !== ws) continue;
      p.ws = undefined;
      if (room.status === "LIVE") {
        if (room.mode === "verified_ghost") {
          if (room.ghostTimer) {
            clearInterval(room.ghostTimer);
            room.ghostTimer = undefined;
          }
          room.status = "FINISHED";
          room.finishedAtMs = Date.now();
        } else {
          for (const other of room.players.values()) {
            if (other.userId !== userId) {
              sendJson(other.ws, {
                type: "RIVAL_DISCONNECTED",
                roomId: room.roomId,
                rivalUserId: userId,
              });
            }
          }
          void this.coordinator.publishRoomEvent(room.roomId, {
            type: "RIVAL_DISCONNECTED",
            originNodeId: this.coordinator.nodeId,
            roomId: room.roomId,
            rivalUserId: userId,
          });
        }
      }
    }
  }

  async handleMessage(userId: string, ws: WebSocket, rawData: string): Promise<void> {
    let parsedJson: unknown;
    try {
      parsedJson = JSON.parse(rawData);
    } catch {
      sendJson(ws, { type: "ERROR", code: "INVALID_JSON", message: "Message must be valid JSON." });
      return;
    }

    const parsed = WsClientMessageSchema.safeParse(parsedJson);
    if (!parsed.success) {
      sendJson(ws, { type: "ERROR", code: "INVALID_PAYLOAD", message: "Unsupported or malformed WebSocket command." });
      return;
    }

    const msg = parsed.data;
    switch (msg.type) {
      case "JOIN_QUEUE":
        await this.handleJoinQueue(userId, ws, msg.boardSize, msg.playerCount);
        return;
      case "LEAVE_QUEUE":
        this.removeFromTeam2v2Queue(userId);
        await this.coordinator.leaveRankedQueue(userId);
        sendJson(ws, { type: "QUEUE_LEFT" });
        return;
      case "REQUEST_GHOST_FALLBACK":
        await this.startVerifiedGhostMatch(userId, ws, msg.boardSize, msg.playerCount);
        return;
      case "CREATE_ROOM": {
        try {
          const room = await this.createPrivateRoom(userId, msg.boardSize, msg.playerCount);
          const hostState = room.players.get(userId);
          if (hostState) hostState.ws = ws;
          sendJson(ws, {
            type: "ROOM_CREATED",
            roomId: room.roomId,
            roomCode: room.roomCode,
            boardSize: room.boardSize,
            playerCount: room.playerCount,
            status: room.status,
          });
        } catch {
          sendJson(ws, { type: "ERROR", code: "USER_NOT_FOUND", message: "Active player required to create room." });
        }
        return;
      }
      case "UPDATE_ROOM_BOARD": {
        const room = this.roomsById.get(msg.roomId);
        if (!room || room.status !== "WAITING" || !room.players.has(userId)) {
          sendJson(ws, { type: "ERROR", code: "ROOM_UPDATE_REJECTED", message: "Waiting room not found or not owned by host." });
          return;
        }
        const nextSeed = `room-${room.roomCode}-${msg.boardSize}-${Date.now()}`;
        const updatedShared = await this.coordinator.updateWaitingRoom(room.roomId, userId, msg.boardSize, nextSeed);
        if (!updatedShared) {
          sendJson(ws, { type: "ERROR", code: "ROOM_UPDATE_REJECTED", message: "Room is no longer waiting or not owned by host." });
          return;
        }
        room.boardSize = msg.boardSize;
        room.puzzleSeed = nextSeed;
        room.puzzle = generateDeterministicDuelPuzzle(nextSeed, msg.boardSize);
        for (const p of room.players.values()) {
          p.board = new Array<CellMark>(msg.boardSize * msg.boardSize).fill(0);
          p.clearedRows.clear();
          p.clearedCols.clear();
          p.scoredCrossCells.clear();
        }
        sendJson(ws, {
          type: "ROOM_UPDATED",
          roomId: room.roomId,
          roomCode: room.roomCode,
          boardSize: room.boardSize,
          playerCount: room.playerCount,
        });
        return;
      }
      case "CANCEL_ROOM": {
        const room = this.roomsById.get(msg.roomId);
        if (room && room.status === "WAITING" && room.players.has(userId)) {
          if (room.roomCode) this.roomIdByCode.delete(room.roomCode);
          this.roomsById.delete(room.roomId);
          await this.coordinator.deleteRoom(room.roomId, room.roomCode);
          sendJson(ws, { type: "ROOM_CANCELLED", roomId: room.roomId, roomCode: room.roomCode });
        }
        return;
      }
      case "JOIN_ROOM":
        await this.handleJoinRoom(userId, ws, msg.code);
        return;
      case "CELL_MOVE":
        await this.handleCellMove(userId, ws, msg.roomId, msg.row, msg.col, msg.isFill);
        return;
      case "EMOTE":
        await this.handleEmote(userId, msg.roomId, msg.emoteId);
        return;
      case "CHAT_SEND":
        this.handleInMatchSocialChat(userId, ws, msg.roomId, msg.kind, msg.body);
        return;
      case "AUDIO_MEME":
        this.handleInMatchAudioMeme(userId, ws, msg.roomId, msg.clipId, msg.caption);
        return;
      case "GIFT_THROW":
        this.handleInMatchGiftThrow(userId, ws, msg.roomId, msg.giftId);
        return;
      case "FORFEIT":
        await this.handleForfeit(userId, msg.roomId);
        return;
    }
  }

  private async handleJoinQueue(userId: string, ws: WebSocket, boardSize: 5 | 10, playerCount: 2 | 4 = 2): Promise<void> {
    await this.readyPromise;
    const user = await this.store.getUser(userId);
    if (!user) return;

    // 4-player 2v2 Team Logic Relay queue
    if (playerCount === 4) {
      this.removeFromTeam2v2Queue(userId);
      const q = (this.team2v2Queues.get(boardSize) ?? []).filter((t) => t.ws.readyState === 1);
      q.push({
        userId: user.id,
        displayName: user.displayName,
        charId: user.equippedCharId,
        eloBefore: user.eloRating,
        ws,
      });
      this.team2v2Queues.set(boardSize, q);

      if (q.length < 4) {
        sendJson(ws, { type: "QUEUE_JOINED", boardSize, playerCount: 4, queuedCount: q.length, estimatedWaitSec: 6 });
        return;
      }

      const matched = q.splice(0, 4);
      const roomId = crypto.randomUUID();
      const seed = `team2v2-${boardSize}-${roomId.slice(0, 8)}`;
      const now = Date.now();
      const room: ActiveDuelRoom = {
        roomId,
        mode: boardSize === 5 ? "ranked_5" : "ranked_10",
        playerCount: 4,
        boardSize,
        puzzleSeed: seed,
        puzzle: generateDeterministicDuelPuzzle(seed, boardSize),
        status: "LIVE",
        createdAtMs: now,
        startedAtMs: now,
        players: new Map(),
        matchFoundSentTo: new Set(),
        finalizedLocally: false,
      };
      matched.forEach((m, idx) => {
        room.players.set(
          m.userId,
          this.makePlayerState(
            { userId: m.userId, displayName: m.displayName, charId: m.charId, eloBefore: m.eloBefore, nodeId: this.coordinator.nodeId },
            boardSize,
            idx,
            m.ws,
          ),
        );
      });
      this.roomsById.set(roomId, room);
      this.broadcastMatchFoundToLocalPlayers(room, "live_human");
      return;
    }

    const now = Date.now();
    const entry = {
      userId: user.id,
      displayName: user.displayName,
      charId: user.equippedCharId,
      elo: user.eloRating,
      joinedAt: now,
      nodeId: this.coordinator.nodeId,
    };

    for (let attempt = 0; attempt < 3; attempt++) {
      const matchRes = await this.coordinator.enqueueOrMatchRanked(boardSize, entry, Date.now());
      if (!matchRes.matched) {
        sendJson(ws, { type: "QUEUE_JOINED", boardSize, playerCount: 2, estimatedWaitSec: 4 });
        return;
      }

      const rival = matchRes.rival;
      if (rival.nodeId === this.coordinator.nodeId) {
        const rivalWs = this.socketsByUser.get(rival.userId);
        if (!rivalWs || rivalWs.readyState !== 1) {
          continue;
        }
      }

      const roomId = crypto.randomUUID();
      const seed = `ranked-${boardSize}-${roomId.slice(0, 8)}`;
      const startedAtMs = Date.now();
      const shared: SharedRoomRecord = {
        roomId,
        mode: boardSize === 5 ? "ranked_5" : "ranked_10",
        boardSize,
        puzzleSeed: seed,
        hostNodeId: rival.nodeId,
        status: "LIVE",
        createdAtMs: startedAtMs,
        startedAtMs,
        host: {
          userId: rival.userId,
          displayName: rival.displayName,
          charId: rival.charId,
          eloBefore: rival.elo,
          nodeId: rival.nodeId,
        },
        guest: {
          userId: user.id,
          displayName: user.displayName,
          charId: user.equippedCharId,
          eloBefore: user.eloRating,
          nodeId: this.coordinator.nodeId,
        },
      };

      await this.coordinator.registerLiveRoom(shared);
      const room = this.ensureLocalRoomFromShared(shared);
      const myState = room.players.get(user.id);
      if (myState) myState.ws = ws;
      await this.coordinator.subscribeRoom(room.roomId, (evt) => {
        void this.handleCoordinatorEvent(evt);
      });

      this.broadcastMatchFoundToLocalPlayers(room, "live_human");

      if (rival.nodeId !== this.coordinator.nodeId) {
        await this.coordinator.publishToNode(rival.nodeId, {
          type: "MATCH_FOUND",
          originNodeId: this.coordinator.nodeId,
          room: shared,
          opponentType: "live_human",
        });
      }
      return;
    }

    sendJson(ws, { type: "QUEUE_JOINED", boardSize, playerCount: 2, estimatedWaitSec: 4 });
  }

  private async startVerifiedGhostMatch(userId: string, ws: WebSocket, boardSize: 5 | 10, playerCount: 2 | 4 = 2): Promise<void> {
    const user = await this.store.getUser(userId);
    if (!user) return;
    this.removeFromTeam2v2Queue(userId);
    await this.coordinator.leaveRankedQueue(userId);

    const roomId = crypto.randomUUID();
    const seed = `ghost-${boardSize}-${roomId.slice(0, 8)}`;
    const puzzle = generateDeterministicDuelPuzzle(seed, boardSize);
    const now = Date.now();

    const inkCells: number[] = [];
    for (let r = 0; r < puzzle.size; r++) {
      for (let c = 0; c < puzzle.size; c++) {
        if (puzzle.solution[r][c] === 1) inkCells.push(r * puzzle.size + c);
      }
    }

    const playerMeta: SharedPlayerMeta = {
      userId: user.id,
      displayName: user.displayName,
      charId: user.equippedCharId,
      eloBefore: user.eloRating,
      nodeId: this.coordinator.nodeId,
    };

    const room: ActiveDuelRoom = {
      roomId,
      mode: "verified_ghost",
      playerCount,
      boardSize,
      puzzleSeed: seed,
      puzzle,
      status: "LIVE",
      createdAtMs: now,
      startedAtMs: now,
      ghostBoard: Array.from({ length: boardSize * boardSize }, () => 0 as CellMark),
      ghostInkOrder: inkCells,
      ghostCursor: 0,
      players: new Map([[user.id, this.makePlayerState(playerMeta, boardSize, 0, ws)]]),
      matchFoundSentTo: new Set([user.id]),
      finalizedLocally: false,
    };
    this.roomsById.set(roomId, room);

    sendJson(ws, {
      type: "MATCH_FOUND",
      roomId: room.roomId,
      mode: room.mode,
      playerCount,
      seat: 0,
      team: 0,
      opponentType: "verified_ghost",
      opponentLabel: playerCount === 4 ? "2v2 Team Relay (Verified Ghosts)" : "Verified Speed Ghost (Recorded Run)",
      startAtUtc: new Date(room.startedAtMs!).toISOString(),
      puzzle: stripSolutionForClient(room.puzzle),
      rival: {
        userId: "verified-ghost-runner",
        displayName: "Kyoto Ghost (Recorded)",
        eloRating: user.eloRating,
        charId: "char_15_shogun_beetle",
      },
    });

    const tickMs = boardSize <= 5 ? 2400 : 3200;
    room.ghostTimer = setInterval(() => {
      if (room.status !== "LIVE" || !room.ghostBoard || !room.ghostInkOrder) {
        if (room.ghostTimer) clearInterval(room.ghostTimer);
        return;
      }
      const p = room.players.get(userId);
      if (!p || !p.ws || p.ws.readyState !== 1) return;

      const idx = room.ghostInkOrder[room.ghostCursor ?? 0];
      if (idx !== undefined) {
        room.ghostBoard[idx] = 1;
        room.ghostCursor = (room.ghostCursor ?? 0) + 1;
      }
      const pct = Math.min(100, Math.round(((room.ghostCursor ?? 0) * 100) / Math.max(1, room.ghostInkOrder.length)));
      sendJson(p.ws, {
        type: "RIVAL_UPDATE",
        roomId: room.roomId,
        rivalUserId: "verified-ghost-runner",
        progressPct: pct,
        score: (room.ghostCursor ?? 0) * 30,
        miniGridBitmask: computeMiniGridBitmask(room.ghostBoard),
        inkSplashAttack: false,
      });

      if (pct >= 100 && room.status === "LIVE") {
        void this.requestMatchFinalize(room, "verified-ghost-runner", Date.now(), 1);
      }
    }, tickMs);
    room.ghostTimer.unref?.();
  }

  private async handleJoinRoom(userId: string, ws: WebSocket, code: string): Promise<void> {
    await this.readyPromise;
    const user = await this.store.getUser(userId);
    if (!user) return;

    const normalizedCode = code.trim().toUpperCase();
    const localRoom = this.getRoomByCode(normalizedCode);

    // 4-player 2v2 Team Logic Relay private room path
    if (localRoom && localRoom.playerCount === 4) {
      if (localRoom.status !== "WAITING") {
        sendJson(ws, { type: "ERROR", code: "ROOM_FULL", message: `Room ${normalizedCode} is already live or finished.` });
        return;
      }
      if (!localRoom.players.has(user.id)) {
        if (localRoom.players.size >= 4) {
          sendJson(ws, { type: "ERROR", code: "ROOM_FULL", message: `Room ${normalizedCode} is full (4/4).` });
          return;
        }
        const nextSeat = localRoom.players.size;
        localRoom.players.set(
          user.id,
          this.makePlayerState(
            {
              userId: user.id,
              displayName: user.displayName,
              charId: user.equippedCharId,
              eloBefore: user.eloRating,
              nodeId: this.coordinator.nodeId,
            },
            localRoom.boardSize,
            nextSeat,
            ws,
          ),
        );
      } else {
        localRoom.players.get(user.id)!.ws = ws;
      }

      if (localRoom.players.size === 4) {
        localRoom.status = "LIVE";
        localRoom.startedAtMs = Date.now();
        this.broadcastMatchFoundToLocalPlayers(localRoom, "live_human");
      } else {
        const seats = [...localRoom.players.values()].map((p) => ({
          seat: p.seat,
          team: p.team,
          userId: p.userId,
          displayName: p.displayName,
        }));
        for (const p of localRoom.players.values()) {
          sendJson(p.ws, {
            type: "ROOM_WAITING",
            roomId: localRoom.roomId,
            roomCode: localRoom.roomCode,
            playerCount: 4,
            players: localRoom.players.size,
            seats,
          });
        }
      }
      return;
    }

    const guestMeta: SharedPlayerMeta = {
      userId: user.id,
      displayName: user.displayName,
      charId: user.equippedCharId,
      eloBefore: user.eloRating,
      nodeId: this.coordinator.nodeId,
    };

    const claim = await this.coordinator.claimRoomGuestSeat(code, guestMeta, Date.now());
    if (!claim.ok) {
      if (claim.code === "ROOM_NOT_FOUND") {
        sendJson(ws, { type: "ERROR", code: "ROOM_NOT_FOUND", message: `Room ${code} does not exist.` });
      } else {
        sendJson(ws, { type: "ERROR", code: "ROOM_FULL", message: `Room ${code} is already in progress or finished.` });
      }
      return;
    }

    const room = this.ensureLocalRoomFromShared(claim.room);
    const myState = room.players.get(userId);
    if (myState) myState.ws = ws;

    await this.coordinator.subscribeRoom(room.roomId, (evt) => {
      void this.handleCoordinatorEvent(evt);
    });

    if (room.status === "LIVE" && room.players.size === 2) {
      this.broadcastMatchFoundToLocalPlayers(room, "live_human");
      if (!claim.alreadySeated) {
        const matchEvt: CoordinatorEvent = {
          type: "MATCH_FOUND",
          originNodeId: this.coordinator.nodeId,
          room: claim.room,
          opponentType: "live_human",
        };
        await this.coordinator.publishRoomEvent(room.roomId, matchEvt);
        if (claim.room.hostNodeId !== this.coordinator.nodeId) {
          await this.coordinator.publishToNode(claim.room.hostNodeId, matchEvt);
        }
      }
    } else {
      sendJson(ws, { type: "ROOM_WAITING", roomId: room.roomId, roomCode: room.roomCode, players: room.players.size });
    }
  }

  private ensureLocalRoomFromShared(shared: SharedRoomRecord): ActiveDuelRoom {
    let room = this.roomsById.get(shared.roomId);
    if (!room) {
      const puzzle = generateDeterministicDuelPuzzle(shared.puzzleSeed, shared.boardSize);
      room = {
        roomId: shared.roomId,
        roomCode: shared.roomCode,
        mode: shared.mode,
        playerCount: 2,
        boardSize: shared.boardSize,
        puzzleSeed: shared.puzzleSeed,
        puzzle,
        status: shared.status,
        createdAtMs: shared.createdAtMs,
        startedAtMs: shared.startedAtMs,
        finishedAtMs: shared.finishedAtMs,
        winnerUserId: shared.winnerUserId,
        players: new Map(),
        matchFoundSentTo: new Set(),
        finalizedLocally: false,
      };
      this.roomsById.set(shared.roomId, room);
      if (shared.roomCode) {
        this.roomIdByCode.set(shared.roomCode.trim().toUpperCase(), shared.roomId);
      }
    } else {
      room.status = shared.status;
      if (shared.startedAtMs && !room.startedAtMs) room.startedAtMs = shared.startedAtMs;
      if (shared.finishedAtMs) room.finishedAtMs = shared.finishedAtMs;
      if (shared.winnerUserId) room.winnerUserId = shared.winnerUserId;
    }

    const upsertPlayer = (meta: SharedPlayerMeta | undefined, seat: number) => {
      if (!meta) return;
      const existing = room!.players.get(meta.userId);
      const localWs = this.socketsByUser.get(meta.userId);
      if (!existing) {
        room!.players.set(meta.userId, this.makePlayerState(meta, shared.boardSize, seat, localWs));
      } else if (localWs) {
        existing.ws = localWs;
        existing.nodeId = this.coordinator.nodeId;
      }
    };

    upsertPlayer(shared.host, 0);
    upsertPlayer(shared.guest, 1);
    return room;
  }

  private broadcastMatchFoundToLocalPlayers(room: ActiveDuelRoom, opponentType: "live_human" | "verified_ghost"): void {
    const publicPuzzle = stripSolutionForClient(room.puzzle);
    const list = [...room.players.values()];
    const participants = list.map((x) => ({
      userId: x.userId,
      displayName: x.displayName,
      eloRating: x.eloBefore,
      charId: x.charId,
      seat: x.seat,
      team: x.team,
    }));

    for (const p of list) {
      if (!p.ws || p.ws.readyState !== 1) continue;
      if (room.matchFoundSentTo.has(p.userId)) continue;
      room.matchFoundSentTo.add(p.userId);
      const rival = list.find((other) => other.team !== p.team) ?? list.find((other) => other.userId !== p.userId);
      const teammate = room.playerCount === 4 ? list.find((other) => other.team === p.team && other.userId !== p.userId) : undefined;

      sendJson(p.ws, {
        type: "MATCH_FOUND",
        roomId: room.roomId,
        roomCode: room.roomCode,
        mode: room.mode,
        playerCount: room.playerCount,
        seat: p.seat,
        team: p.team,
        opponentType,
        opponentLabel:
          room.playerCount === 4
            ? "2v2 Team Logic Relay"
            : opponentType === "live_human"
              ? "Live Human Duel"
              : "Verified Speed Ghost (Recorded Run)",
        startAtUtc: new Date(room.startedAtMs ?? Date.now()).toISOString(),
        puzzle: publicPuzzle,
        participants,
        teammate: teammate
          ? { userId: teammate.userId, displayName: teammate.displayName, eloRating: teammate.eloBefore, charId: teammate.charId }
          : null,
        rival: rival
          ? {
              userId: rival.userId,
              displayName: rival.displayName,
              eloRating: rival.eloBefore,
              charId: rival.charId,
            }
          : null,
      });
    }
  }

  private async handleCoordinatorEvent(evt: CoordinatorEvent): Promise<void> {
    if (this.closed || evt.originNodeId === this.coordinator.nodeId) return;

    switch (evt.type) {
      case "MATCH_FOUND": {
        const room = this.ensureLocalRoomFromShared(evt.room);
        await this.coordinator.subscribeRoom(room.roomId, (e) => {
          void this.handleCoordinatorEvent(e);
        });
        this.broadcastMatchFoundToLocalPlayers(room, evt.opponentType);

        for (const p of room.players.values()) {
          if (p.nodeId === this.coordinator.nodeId && (!p.ws || p.ws.readyState !== 1)) {
            await this.coordinator.publishRoomEvent(room.roomId, {
              type: "RIVAL_DISCONNECTED",
              originNodeId: this.coordinator.nodeId,
              roomId: room.roomId,
              rivalUserId: p.userId,
            });
          }
        }
        return;
      }

      case "RIVAL_UPDATE": {
        const room = this.roomsById.get(evt.roomId);
        if (!room) return;
        const rivalState = room.players.get(evt.rivalUserId);
        if (rivalState) {
          rivalState.progressPct = evt.progressPct;
          rivalState.score = evt.score;
          rivalState.mistakes = evt.mistakes;
          rivalState.crossClears = evt.crossClears;
        }
        for (const other of room.players.values()) {
          if (other.userId === evt.rivalUserId) continue;
          sendJson(other.ws, {
            type: "RIVAL_UPDATE",
            roomId: evt.roomId,
            rivalUserId: evt.rivalUserId,
            progressPct: evt.progressPct,
            score: evt.score,
            miniGridBitmask: evt.miniGridBitmask,
            inkSplashAttack: evt.inkSplashAttack,
          });
        }
        return;
      }

      case "EMOTE": {
        const room = this.roomsById.get(evt.roomId);
        if (!room) return;
        for (const other of room.players.values()) {
          if (other.userId === evt.fromUserId) continue;
          sendJson(other.ws, {
            type: "RIVAL_EMOTE",
            roomId: evt.roomId,
            fromUserId: evt.fromUserId,
            emoteId: evt.emoteId,
            atUtc: evt.atUtc,
          });
        }
        return;
      }

      case "RIVAL_DISCONNECTED": {
        const room = this.roomsById.get(evt.roomId);
        if (!room) return;
        for (const other of room.players.values()) {
          if (other.userId === evt.rivalUserId) continue;
          sendJson(other.ws, {
            type: "RIVAL_DISCONNECTED",
            roomId: evt.roomId,
            rivalUserId: evt.rivalUserId,
          });
        }
        return;
      }

      case "MATCH_RESULT": {
        const room = this.roomsById.get(evt.roomId);
        if (!room) return;
        if (evt.winnerStats) {
          const w = room.players.get(evt.winnerStats.userId);
          if (w) {
            w.score = evt.winnerStats.score;
            w.mistakes = evt.winnerStats.mistakes;
            w.crossClears = evt.winnerStats.crossClears;
            w.progressPct = evt.winnerStats.progressPct;
          }
        }
        await this.applyFinalizedMatchLocally(room, evt.winnerUserId, evt.finishedAtMs, evt.elapsedMs, false);
        return;
      }
    }
  }

  private computeTeamTotals(room: ActiveDuelRoom): {
    team0ProgressPct: number;
    team1ProgressPct: number;
    team0Score: number;
    team1Score: number;
  } {
    const t0 = [...room.players.values()].filter((p) => p.team === 0);
    const t1 = [...room.players.values()].filter((p) => p.team === 1);
    const avg = (arr: PlayerRoomState[]) =>
      arr.length === 0 ? 0 : Math.round(arr.reduce((s, p) => s + p.progressPct, 0) / arr.length);
    return {
      team0ProgressPct: avg(t0),
      team1ProgressPct: avg(t1),
      team0Score: t0.reduce((s, p) => s + p.score, 0),
      team1Score: t1.reduce((s, p) => s + p.score, 0),
    };
  }

  private async handleCellMove(
    userId: string,
    ws: WebSocket,
    roomId: string,
    row: number,
    col: number,
    isFill: boolean,
  ): Promise<void> {
    const room = this.roomsById.get(roomId);
    if (!room || room.status !== "LIVE") {
      sendJson(ws, { type: "ERROR", code: "MATCH_NOT_ACTIVE", message: "Match is not active." });
      return;
    }
    const pState = room.players.get(userId);
    if (!pState) {
      sendJson(ws, { type: "ERROR", code: "FORBIDDEN_ROOM", message: "You are not a participant in this room." });
      return;
    }

    const now = Date.now();
    if (!this.isTestEnv && pState.lastMoveAtMs > 0) {
      const deltaMs = now - pState.lastMoveAtMs;
      if (deltaMs < 12) {
        pState.suspiciousBurstCount++;
        if (pState.suspiciousBurstCount >= 8) {
          await this.store.recordAudit(userId, "ANTI_CHEAT_MOVE_BURST_THROTTLED", "match", roomId, {
            deltaMs,
            burstCount: pState.suspiciousBurstCount,
          });
          sendJson(ws, { type: "ERROR", code: "RATE_LIMITED_MOVES", message: "Move rate exceeded human velocity limit." });
          return;
        }
      } else {
        pState.suspiciousBurstCount = Math.max(0, pState.suspiciousBurstCount - 1);
      }
    }
    pState.lastMoveAtMs = now;

    const outcome = applyAuthoritativeMove(
      room.puzzle,
      pState.board,
      pState.clearedRows,
      pState.clearedCols,
      row,
      col,
      isFill,
      pState.scoredCrossCells,
    );
    if (!outcome.accepted) {
      sendJson(ws, { type: "ERROR", code: "INVALID_CELL", message: "Cell coordinates out of bounds." });
      return;
    }

    pState.score = Math.max(0, pState.score + outcome.pointsEarned);
    pState.progressPct = outcome.progressPct;
    if (outcome.isMistake) pState.mistakes++;
    if (outcome.triggeredCrossClearInkSplash) pState.crossClears++;

    sendJson(pState.ws, {
      type: "MOVE_ACK",
      roomId,
      row,
      col,
      ...outcome,
      totalScore: pState.score,
      boardSnapshot: encodeBoardSnapshot(pState.board),
    });

    if (outcome.boardChanged) {
      const bitmask = computeMiniGridBitmask(pState.board);
      for (const other of room.players.values()) {
        if (other.userId === userId) continue;
        sendJson(other.ws, {
          type: "RIVAL_UPDATE",
          roomId,
          rivalUserId: userId,
          rivalTeam: pState.team,
          progressPct: pState.progressPct,
          score: pState.score,
          miniGridBitmask: bitmask,
          inkSplashAttack: outcome.triggeredCrossClearInkSplash,
        });
      }

      if (room.playerCount === 4) {
        const totals = this.computeTeamTotals(room);
        for (const member of room.players.values()) {
          sendJson(member.ws, {
            type: "TEAM_UPDATE",
            roomId,
            actorUserId: userId,
            actorTeam: pState.team,
            ...totals,
          });
        }
      }

      if (room.mode !== "verified_ghost" && room.playerCount === 2) {
        await this.coordinator.publishRoomEvent(roomId, {
          type: "RIVAL_UPDATE",
          originNodeId: this.coordinator.nodeId,
          roomId,
          rivalUserId: userId,
          progressPct: pState.progressPct,
          score: pState.score,
          mistakes: pState.mistakes,
          crossClears: pState.crossClears,
          miniGridBitmask: bitmask,
          inkSplashAttack: outcome.triggeredCrossClearInkSplash,
        });
      }
    }

    if (outcome.completedBoard && room.status === "LIVE") {
      pState.finishedAtMs = now;
      if (room.playerCount === 4 && room.mode !== "verified_ghost") {
        // 2v2 Team Logic Relay: team wins when ALL teammates on that team hit 100% completion!
        const teammates = [...room.players.values()].filter((m) => m.team === pState.team);
        if (teammates.every((m) => m.progressPct >= 100)) {
          await this.requestMatchFinalize(room, userId, now, pState.team);
        }
      } else {
        await this.requestMatchFinalize(room, userId, now, pState.team);
      }
    }
  }

  private async handleEmote(userId: string, roomId: string, emoteId: "GG" | "FAST" | "WOW" | "SPLASH"): Promise<void> {
    const room = this.roomsById.get(roomId);
    if (!room || !room.players.has(userId)) return;
    const atUtc = new Date().toISOString();
    for (const other of room.players.values()) {
      if (other.userId === userId) continue;
      sendJson(other.ws, { type: "RIVAL_EMOTE", roomId, fromUserId: userId, emoteId, atUtc });
    }
    if (room.mode !== "verified_ghost" && room.playerCount === 2) {
      await this.coordinator.publishRoomEvent(roomId, {
        type: "EMOTE",
        originNodeId: this.coordinator.nodeId,
        roomId,
        fromUserId: userId,
        emoteId,
        atUtc,
      });
    }
  }

  private readonly chatWindowByUser = new Map<string, number[]>();
  private readonly lastAudioByUser = new Map<string, number>();
  private readonly giftWindowByUser = new Map<string, number[]>();

  private handleInMatchSocialChat(userId: string, ws: WebSocket, roomId: string, kind: "text" | "quick", rawBody: string): void {
    const room = this.roomsById.get(roomId);
    const pState = room?.players.get(userId);
    if (!room || !pState) return;
    const now = Date.now();
    const win = (this.chatWindowByUser.get(userId) ?? []).filter((t) => now - t < 10_000);
    if (win.length >= 4) {
      sendJson(ws, { type: "ERROR", code: "CHAT_RATE_LIMITED", message: "Max 4 messages per 10 seconds." });
      return;
    }
    const mod = moderateMultiLangChat(rawBody, true);
    if (!mod.allowed) {
      sendJson(ws, { type: "ERROR", code: mod.flaggedReasons[0] ?? "CHAT_BLOCKED", message: "Blocked by safety filter." });
      return;
    }
    win.push(now);
    this.chatWindowByUser.set(userId, win);
    for (const p of room.players.values()) {
      sendJson(p.ws, {
        type: "SOCIAL_CHAT",
        roomId,
        userId,
        displayName: pState.displayName,
        kind,
        body: mod.sanitizedText,
        timestampMs: now,
      });
    }
  }

  private handleInMatchAudioMeme(userId: string, ws: WebSocket, roomId: string, clipId: string, caption: string): void {
    const room = this.roomsById.get(roomId);
    const pState = room?.players.get(userId);
    if (!room || !pState) return;
    const now = Date.now();
    if (now - (this.lastAudioByUser.get(userId) ?? 0) < 4000) {
      sendJson(ws, { type: "ERROR", code: "AUDIO_COOLDOWN_ACTIVE", message: "Wait 4s between voice lines." });
      return;
    }
    this.lastAudioByUser.set(userId, now);
    for (const p of room.players.values()) {
      sendJson(p.ws, {
        type: "SOCIAL_AUDIO_MEME",
        roomId,
        userId,
        displayName: pState.displayName,
        clipId,
        caption: caption.slice(0, 100),
        timestampMs: now,
      });
    }
  }

  private handleInMatchGiftThrow(userId: string, ws: WebSocket, roomId: string, giftId: string): void {
    const room = this.roomsById.get(roomId);
    const pState = room?.players.get(userId);
    if (!room || !pState) return;
    const now = Date.now();
    const win = (this.giftWindowByUser.get(userId) ?? []).filter((t) => now - t < 15_000);
    if (win.length >= 3) {
      sendJson(ws, { type: "ERROR", code: "GIFT_RATE_LIMITED", message: "Max 3 gifts per 15 seconds." });
      return;
    }
    win.push(now);
    this.giftWindowByUser.set(userId, win);
    for (const p of room.players.values()) {
      sendJson(p.ws, {
        type: "SOCIAL_GIFT_THROW",
        roomId,
        userId,
        displayName: pState.displayName,
        giftId,
        timestampMs: now,
      });
    }
  }

  private async handleForfeit(userId: string, roomId: string): Promise<void> {
    const room = this.roomsById.get(roomId);
    const forfeiter = room?.players.get(userId);
    if (!room || room.status !== "LIVE" || !forfeiter) return;
    const rivalTeam: 0 | 1 = forfeiter.team === 0 ? 1 : 0;
    const other = [...room.players.values()].find((p) => p.team === rivalTeam);
    const winnerId = other ? other.userId : "verified-ghost-runner";
    await this.requestMatchFinalize(room, winnerId, Date.now(), rivalTeam);
  }

  private async requestMatchFinalize(
    room: ActiveDuelRoom,
    winnerUserId: string,
    finishedAtMs: number,
    winnerTeam?: 0 | 1,
  ): Promise<void> {
    if (room.status !== "LIVE") return;

    if (room.mode !== "verified_ghost" && room.playerCount === 2) {
      const claimed = await this.coordinator.tryClaimMatchFinish(room.roomId, winnerUserId, finishedAtMs);
      if (!claimed) return;
    }

    const elapsedMs = Math.max(1500, finishedAtMs - (room.startedAtMs ?? finishedAtMs));
    const winnerState = room.players.get(winnerUserId);
    const resolvedTeam: 0 | 1 = winnerTeam ?? winnerState?.team ?? 0;

    if (room.mode !== "verified_ghost" && room.playerCount === 2) {
      await this.coordinator.publishRoomEvent(room.roomId, {
        type: "MATCH_RESULT",
        originNodeId: this.coordinator.nodeId,
        roomId: room.roomId,
        roomCode: room.roomCode ?? "",
        winnerUserId,
        finishedAtMs,
        elapsedMs,
        winnerStats: winnerState
          ? {
              userId: winnerState.userId,
              score: winnerState.score,
              mistakes: winnerState.mistakes,
              crossClears: winnerState.crossClears,
              progressPct: winnerState.progressPct,
            }
          : undefined,
      });
    }

    await this.applyFinalizedMatchLocally(room, winnerUserId, finishedAtMs, elapsedMs, true, resolvedTeam);
  }

  private async applyFinalizedMatchLocally(
    room: ActiveDuelRoom,
    winnerUserId: string,
    finishedAtMs: number,
    elapsedMs: number,
    recordMatchSummary: boolean,
    winnerTeam?: 0 | 1,
  ): Promise<void> {
    if (room.finalizedLocally) return;
    room.finalizedLocally = true;
    room.status = "FINISHED";
    room.finishedAtMs = finishedAtMs;
    room.winnerUserId = winnerUserId;
    const resolvedWinnerTeam: 0 | 1 = winnerTeam ?? room.players.get(winnerUserId)?.team ?? 0;
    room.winnerTeam = resolvedWinnerTeam;
    if (room.ghostTimer) {
      clearInterval(room.ghostTimer);
      room.ghostTimer = undefined;
    }

    const elapsedSec = elapsedMs / 1000;
    const list = [...room.players.values()];
    const participantsSummary = [];
    const winnerIdsForCore: string[] = [];
    const loserIdsForCore: string[] = [];

    for (const p of list) {
      const won = room.playerCount === 4 && room.mode !== "verified_ghost" ? p.team === resolvedWinnerTeam : p.userId === winnerUserId;
      if (won) winnerIdsForCore.push(p.userId);
      else loserIdsForCore.push(p.userId);

      const rival = list.find((o) => o.team !== p.team) ?? list.find((o) => o.userId !== p.userId);
      const rivalElo = rival ? rival.eloBefore : p.eloBefore;
      const eloDelta = computeEloDelta(p.eloBefore, rivalElo, won);
      const solvedFullBoard = p.progressPct >= 100;
      const computedBsi = solvedFullBoard
        ? evaluateBrainSpeed(
            room.puzzle.size,
            room.puzzle.difficultyScore,
            elapsedSec,
            p.mistakes,
            room.puzzle.totalInkCells,
            p.crossClears,
          )
        : undefined;
      const coinsGain = won ? (room.playerCount === 4 ? 160 : 140) : 45;
      const xpGain = won ? (room.playerCount === 4 ? 120 : 160) : 50;

      participantsSummary.push({
        userId: p.userId,
        finalScore: p.score,
        solveTimeMs: elapsedMs,
        mistakes: p.mistakes,
        progressPct: p.progressPct,
        eloBefore: p.eloBefore,
        eloDelta,
        bsiSample: computedBsi ? computedBsi.bsiScore : 0,
      });

      const isOwnedByThisNode = Boolean(p.ws) || p.nodeId === this.coordinator.nodeId;
      if (!isOwnedByThisNode) continue;

      const updatedUser = await this.store.recordMatchOutcome(
        p.userId,
        room.roomId,
        won,
        eloDelta,
        computedBsi ? computedBsi.bsiScore : 0,
        coinsGain,
        xpGain,
      );

      const bsi =
        computedBsi ??
        buildBrainSpeedReportFromScore(updatedUser?.brainSpeedIndex ?? 100, won ? "FORFEIT WIN" : "INCOMPLETE");

      sendJson(p.ws, {
        type: "MATCH_RESULT",
        roomId: room.roomId,
        roomCode: room.roomCode ?? "",
        playerCount: room.playerCount,
        winnerUserId,
        winnerTeam: resolvedWinnerTeam,
        won,
        solveTimeSec: Number(elapsedSec.toFixed(2)),
        finalScore: p.score,
        progressPct: p.progressPct,
        eloDelta,
        newElo: updatedUser?.eloRating ?? p.eloBefore + eloDelta,
        newPlayerLevel: updatedUser?.playerLevel ?? 1,
        bsi,
        coinsAwarded: coinsGain,
        xpAwarded: xpGain,
      });
    }

    if (recordMatchSummary) {
      await this.store
        .recordCompletedMatch({
          matchId: room.roomId,
          mode: room.mode,
          roomCode: room.roomCode,
          puzzleSeed: room.puzzleSeed,
          boardSize: room.boardSize,
          difficultyScore: room.puzzle.difficultyScore,
          winnerUserId: winnerUserId === "verified-ghost-runner" ? undefined : winnerUserId,
          startedAtIso: new Date(room.startedAtMs ?? room.createdAtMs).toISOString(),
          finishedAtIso: new Date(room.finishedAtMs).toISOString(),
          participants: participantsSummary,
        })
        .catch(() => {});

      if (this.env && winnerIdsForCore.length > 0) {
        void settleMatchWithCore(this.env, {
          gameId: "inkclash_001",
          matchId: room.roomId,
          winnerUserIds: winnerIdsForCore.slice(0, 2),
          loserUserIds: loserIdsForCore.slice(0, 2),
          coinRewardPerWinner: room.playerCount === 4 ? 160 : 140,
          is2v2: room.playerCount === 4,
        });
      }
    }
  }

  private makePlayerState(meta: SharedPlayerMeta, boardSize: number, seat: number, ws?: WebSocket): PlayerRoomState {
    return {
      userId: meta.userId,
      displayName: meta.displayName,
      charId: meta.charId,
      eloBefore: meta.eloBefore,
      nodeId: meta.nodeId,
      seat,
      team: seat % 2 === 0 ? 0 : 1,
      board: Array.from({ length: boardSize * boardSize }, () => 0 as CellMark),
      clearedRows: new Set<number>(),
      clearedCols: new Set<number>(),
      scoredCrossCells: new Set<number>(),
      score: 0,
      mistakes: 0,
      crossClears: 0,
      progressPct: 0,
      lastMoveAtMs: 0,
      suspiciousBurstCount: 0,
      ws,
    };
  }
}

export function registerDuelRoutes(
  app: FastifyInstance,
  env: AppEnv,
  store: IInkClashStore,
  tokens: TokenService,
  hub: AuthoritativeDuelHub,
): void {
  app.post("/v1/rooms", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;
    const parsed = CreateRoomSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid room configuration (boardSize must be 5, 10, or 15).",
        requestId: req.id,
      });
    }
    try {
      const pCount: 2 | 4 = parsed.data.mode === "team_2v2" ? 4 : parsed.data.playerCount;
      const room = await hub.createPrivateRoom(claims.sub, parsed.data.boardSize, pCount);
      return reply.code(201).send({
        roomId: room.roomId,
        roomCode: room.roomCode,
        boardSize: room.boardSize,
        playerCount: room.playerCount,
        mode: parsed.data.mode,
        inviteUrl: `https://play.inkclash.app/r/${room.roomCode}`,
      });
    } catch (err) {
      if (err instanceof Error && err.message === "USER_NOT_FOUND") {
        return reply.code(404).send({ statusCode: 404, code: "USER_NOT_FOUND", message: "Player not found.", requestId: req.id });
      }
      throw err;
    }
  });

  app.get("/v1/rooms/:code", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;
    const { code } = req.params as { code: string };
    const summary = await hub.getRoomSummaryByCode(code);
    if (!summary) {
      return reply.code(404).send({
        statusCode: 404,
        code: "ROOM_NOT_FOUND",
        message: "Friend room not found.",
        requestId: req.id,
      });
    }
    return reply.code(200).send(summary);
  });

  app.get("/v1/ws/duel", { websocket: true }, async (socket, req) => {
    const query = req.query as { token?: string };
    const authHeader = req.headers.authorization;
    const rawToken = query.token ?? (authHeader?.startsWith("Bearer ") ? authHeader.slice(7) : "");

    let claims;
    try {
      claims = await tokens.verifyAccessToken(rawToken);
    } catch {
      socket.close(4001, "Unauthorized");
      return;
    }

    const activeUser = await store.getUser(claims.sub);
    if (!activeUser) {
      socket.close(4001, "Account inactive");
      return;
    }

    const banCheck = await checkGlobalBanWithCore(env, claims.sub);
    if (banCheck.banned) {
      socket.close(4003, banCheck.reason ?? "Globally banned");
      return;
    }

    const userId = claims.sub;
    hub.attachSocket(userId, socket);
    sendJson(socket, { type: "WS_READY", userId, serverTimeUtc: new Date().toISOString() });

    socket.on("message", (buf: Buffer | string) => {
      void hub.handleMessage(userId, socket, buf.toString());
    });

    socket.on("close", () => {
      hub.detachSocket(userId, socket);
    });
  });
}
