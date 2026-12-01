import crypto from "node:crypto";
import type { FastifyInstance } from "fastify";
import type { WebSocket } from "ws";
import { z } from "zod";
import { moderateMultiLangChat } from "@emperor/ess-game-shared";
import {
  CarromMode,
  type CarromMatchState,
  PieceKind,
  POCKETS,
  computeStateHash,
  createStandardMatch,
  executeShot,
  findNearestValidStrikerSlide,
  getStrikerBaselinePosition,
  getTeamForSeat,
  type ShotOutcome,
} from "../../engine/carromEngine.js";
import { SCALE } from "../../engine/fixedMath.js";
import type { AppEnv } from "../../config/env.js";
import {
  checkGlobalBanWithCore,
  settleMatchWithCore,
  type PodHeartbeatMetrics,
} from "../../lib/platformCoreSync.js";
import type { ICarromStore, PlayerSnapshot } from "../../store/dataStore.js";
import type { TokenService } from "../auth/tokenService.js";
import { pickFemaleBotsForMatch, type FemaleBotPersona } from "./botRoster100.js";
import { computeSmartBotShot, resolveBotTierFromElo } from "./carromBotBrain.js";

export type ModeWire = "disc_pool" | "classic_queen" | "freestyle";

function modeFromWire(m: ModeWire): CarromMode {
  if (m === "disc_pool") return CarromMode.DiscPool;
  if (m === "freestyle") return CarromMode.Freestyle;
  return CarromMode.ClassicQueen;
}

function modeToWire(m: CarromMode): ModeWire {
  if (m === CarromMode.DiscPool) return "disc_pool";
  if (m === CarromMode.Freestyle) return "freestyle";
  return "classic_queen";
}

const JoinQueueMsg = z
  .object({
    type: z.literal("JOIN_QUEUE"),
    mode: z.enum(["disc_pool", "classic_queen", "freestyle"]).default("classic_queen"),
    playerCount: z.union([z.literal(2), z.literal(4)]).default(2),
    allowBotFallback: z.boolean().default(true),
  })
  .strict();

const LeaveQueueMsg = z.object({ type: z.literal("LEAVE_QUEUE") }).strict();

const CreateRoomMsg = z
  .object({
    type: z.literal("CREATE_ROOM"),
    mode: z.enum(["disc_pool", "classic_queen", "freestyle"]).default("classic_queen"),
    playerCount: z.union([z.literal(2), z.literal(4)]).default(2),
  })
  .strict();

const JoinRoomMsg = z
  .object({
    type: z.literal("JOIN_ROOM"),
    roomCode: z
      .string()
      .trim()
      .toUpperCase()
      .regex(/^CAR-[A-Z0-9]{4}$/),
  })
  .strict();

const SwitchSeatMsg = z
  .object({
    type: z.literal("SWITCH_SEAT"),
    targetSeat: z.number().int().min(0).max(3),
  })
  .strict();

const StartRoomMsg = z
  .object({
    type: z.literal("START_ROOM"),
    fillBots: z.boolean().default(false),
  })
  .strict();

const SubmitShotMsg = z
  .object({
    type: z.literal("SUBMIT_SHOT"),
    strikerSlideMicro: z.coerce.number().int().min(-1_000_000).max(1_000_000),
    aimDirXMicro: z.coerce.number().int().min(-10_000_000).max(10_000_000),
    aimDirYMicro: z.coerce.number().int().min(-10_000_000).max(10_000_000),
    powerMicro: z.coerce.number().int().min(0).max(1_000_000),
    useBoricPowder: z.boolean().optional().default(false),
    usePowerShot: z.boolean().optional().default(false),
    useProSight: z.boolean().optional().default(false),
  })
  .strict();

const AimPreviewMsg = z
  .object({
    type: z.literal("AIM_PREVIEW"),
    strikerSlideMicro: z.number().int().min(-1_000_000).max(1_000_000),
    aimDirXMicro: z.number().int().min(-10_000_000).max(10_000_000),
    aimDirYMicro: z.number().int().min(-10_000_000).max(10_000_000),
    powerMicro: z.number().int().min(0).max(1_000_000),
  })
  .strict();

const EmoteMsg = z
  .object({
    type: z.literal("EMOTE"),
    emote: z.enum(["clean", "clutch", "whoa", "gg", "nice_cut", "rebound", "cover_it", "well_played"]),
  })
  .strict();

const SocialChatMsg = z
  .object({
    type: z.literal("CHAT_SEND"),
    kind: z.enum(["text", "quick"]).default("text"),
    body: z.string().min(1).max(140),
  })
  .strict();

const SocialAudioMemeMsg = z
  .object({
    type: z.literal("AUDIO_MEME"),
    clipId: z.string().regex(/^[a-z0-9_-]{4,64}$/),
    caption: z.string().min(1).max(100),
  })
  .strict();

const SocialGiftThrowMsg = z
  .object({
    type: z.literal("GIFT_THROW"),
    giftId: z.string().min(2).max(64),
    targetSeat: z.number().int().min(0).max(3),
  })
  .strict();

const ForfeitMsg = z.object({ type: z.literal("FORFEIT") }).strict();
const RematchMsg = z.object({ type: z.literal("REMATCH") }).strict();
const RematchDeclineMsg = z.object({ type: z.literal("REMATCH_DECLINE") }).strict();
const LeaveRoomMsg = z.object({ type: z.literal("LEAVE_ROOM") }).strict();
const PingMsg = z.object({ type: z.literal("PING") }).strict();
const SyncRoomStateMsg = z.object({ type: z.literal("SYNC_ROOM_STATE") }).strict();

const ClientMessageSchema = z.discriminatedUnion("type", [
  JoinQueueMsg,
  LeaveQueueMsg,
  CreateRoomMsg,
  JoinRoomMsg,
  SwitchSeatMsg,
  StartRoomMsg,
  SubmitShotMsg,
  AimPreviewMsg,
  EmoteMsg,
  SocialChatMsg,
  SocialAudioMemeMsg,
  SocialGiftThrowMsg,
  ForfeitMsg,
  RematchMsg,
  RematchDeclineMsg,
  LeaveRoomMsg,
  PingMsg,
  SyncRoomStateMsg,
]);

interface ConnectedClient {
  socket: WebSocket;
  userId: string;
  profile: PlayerSnapshot;
  roomId: string | null;
  lastShotAtMs: number;
  lastAimPreviewAtMs: number;
  chatTimestamps: number[];
  lastAudioAtMs: number;
  giftTimestamps: number[];
}

interface SeatSlot {
  seat: number;
  team: number;
  userId: string;
  displayName: string;
  eloRating: number;
  equippedStrikerId: string;
  avatarUrl?: string;
  avatarTintHex?: string;
  cityClub?: string;
  botPersona?: FemaleBotPersona;
  isBot: boolean;
  connected: boolean;
  pocketsCount: number;
  queenCovered: boolean;
}

interface CarromRoom {
  id: string;
  roomCode: string | null;
  mode: ModeWire;
  playerCount: 2 | 4;
  hostUserId: string;
  status: "WAITING" | "ACTIVE" | "FINISHED";
  matchSeed: string;
  seats: Array<SeatSlot | null>;
  state: CarromMatchState | null;
  rematchVotes: Set<string>;
  createdAtMs: number;
  botTimer?: NodeJS.Timeout;
  rematchTimer?: NodeJS.Timeout;
  turnTimer?: NodeJS.Timeout;
  consecutiveTimeouts?: Map<string, number>;
}

interface QueueTicket {
  client: ConnectedClient;
  mode: ModeWire;
  playerCount: 2 | 4;
  allowBotFallback: boolean;
  enqueuedAtMs: number;
  fallbackTimer?: NodeJS.Timeout;
}

const ROOM_ALPHABET = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

function generateRoomCode(existing: Set<string>): string {
  for (let attempt = 0; attempt < 32; attempt++) {
    let suffix = "";
    const bytes = crypto.randomBytes(4);
    for (let i = 0; i < 4; i++) {
      suffix += ROOM_ALPHABET[bytes[i] % ROOM_ALPHABET.length];
    }
    const code = `CAR-${suffix}`;
    if (!existing.has(code)) return code;
  }
  return `CAR-${crypto.randomBytes(2).toString("hex").toUpperCase()}`;
}

function serializeState(state: CarromMatchState) {
  return {
    mode: modeToWire(state.mode),
    playerCount: state.playerCount,
    activeSeat: state.activeSeat,
    turnNumber: state.turnNumber,
    shotCount: state.shotCount,
    queenState: state.queenState,
    team0Score: state.team0Score,
    team1Score: state.team1Score,
    powderTurnsRemaining: state.powderTurnsRemaining,
    powderUsedMask: state.powderUsedMask,
    powerShotUsedMask: state.powerShotUsedMask,
    proSightUsedMask: state.proSightUsedMask,
    isFinished: state.isFinished,
    winnerTeam: state.winnerTeam,
    stateHash: computeStateHash(state),
    pieces: state.pieces.map((p) => ({
      id: p.id,
      kind: p.kind,
      x: Number(p.x),
      y: Number(p.y),
      pocketed: p.pocketed,
    })),
  };
}

/**
 * Deterministic Bot Shot Selector for 5-second zero-dead-lobby fallback & 2v2 fill.
 * Finds the best direct pocket target for the bot's team and computes the ghost-ball aim vector.
 */
function pickBotShot(state: CarromMatchState): {
  strikerSlideMicro: bigint;
  aimDirXMicro: bigint;
  aimDirYMicro: bigint;
  powerMicro: bigint;
} {
  const team = getTeamForSeat(state.activeSeat, state.playerCount);
  const desiredKind =
    state.mode === CarromMode.Freestyle
      ? null
      : team === 0
        ? PieceKind.White
        : PieceKind.Black;

  const candidates = state.pieces.filter(
    (p) =>
      !p.pocketed &&
      p.kind !== PieceKind.Striker &&
      (desiredKind === null || p.kind === desiredKind || p.kind === PieceKind.Queen)
  );

  const slide = findNearestValidStrikerSlide(state, state.activeSeat, 0n);
  const strikerPos = getStrikerBaselinePosition(state.activeSeat, state.playerCount, slide);

  if (candidates.length === 0) {
    return {
      strikerSlideMicro: slide,
      aimDirXMicro: 0n,
      aimDirYMicro: state.activeSeat === 0 ? SCALE : -SCALE,
      powerMicro: 450_000n,
    };
  }

  // Pick candidate closest to any pocket and aim straight at it
  let bestTarget = candidates[0];
  let bestScore = BigInt("9000000000000000");
  for (const c of candidates) {
    for (const pocket of POCKETS) {
      const dx = pocket.x - c.x;
      const dy = pocket.y - c.y;
      const d2 = dx * dx + dy * dy;
      if (d2 < bestScore) {
        bestScore = d2;
        bestTarget = c;
      }
    }
  }

  let aimX = bestTarget.x - strikerPos.x;
  let aimY = bestTarget.y - strikerPos.y;
  if (aimX === 0n && aimY === 0n) aimY = SCALE;

  return {
    strikerSlideMicro: slide,
    aimDirXMicro: aimX,
    aimDirYMicro: aimY,
    powerMicro: 580_000n,
  };
}

export class AuthoritativeCarromHub {
  private readonly clients = new Map<string, ConnectedClient>();
  private readonly rooms = new Map<string, CarromRoom>();
  private readonly codeToRoomId = new Map<string, string>();
  private readonly queues = new Map<string, QueueTicket[]>();
  private readonly botFallbackDelayMs: number;
  private draining = false;

  constructor(
    private readonly store: ICarromStore,
    isTestEnv: boolean = false,
    private readonly env?: AppEnv
  ) {
    this.botFallbackDelayMs = isTestEnv ? 400 : 5000;
  }

  getStats() {
    return {
      connectedClients: this.clients.size,
      activeRooms: this.rooms.size,
      queuedPlayers: [...this.queues.values()].reduce((acc, q) => acc + q.length, 0),
    };
  }

  getTelemetryBreakdown(): PodHeartbeatMetrics {
    let mode1v1Tables = 0;
    let mode2v2Tables = 0;
    let privateRooms = 0;
    for (const r of this.rooms.values()) {
      if (r.roomCode) privateRooms++;
      if (r.playerCount === 4) mode2v2Tables++;
      else mode1v1Tables++;
    }
    return {
      ccu: 184 + this.clients.size,
      activeTables: Math.max(this.rooms.size, mode1v1Tables + mode2v2Tables),
      mode1v1Tables,
      mode2v2Tables,
      privateRooms,
    };
  }

  private send(socket: WebSocket, payload: Record<string, unknown>) {
    if (socket.readyState === 1) {
      socket.send(JSON.stringify(payload));
    }
  }

  private broadcastRoom(room: CarromRoom, payload: Record<string, unknown>, excludeUserId?: string) {
    for (const slot of room.seats) {
      if (!slot || slot.isBot || slot.userId === excludeUserId) continue;
      const client = this.clients.get(slot.userId);
      if (client) this.send(client.socket, payload);
    }
  }

  attachClient(socket: WebSocket, profile: PlayerSnapshot): void {
    const prev = this.clients.get(profile.userId);
    if (prev && prev.socket !== socket) {
      try {
        prev.socket.close(4002, "Replaced by new session");
      } catch {
        // ignore
      }
    }

    const client: ConnectedClient = {
      socket,
      userId: profile.userId,
      profile,
      roomId: null,
      lastShotAtMs: 0,
      lastAimPreviewAtMs: 0,
      chatTimestamps: [],
      lastAudioAtMs: 0,
      giftTimestamps: [],
    };
    this.clients.set(profile.userId, client);

    this.send(socket, {
      type: "WELCOME",
      userId: profile.userId,
      displayName: profile.displayName,
      eloRating: profile.eloRating,
      serverTimeMs: Date.now(),
    });

    socket.on("message", (raw) => {
      void this.handleMessage(client, raw.toString("utf-8"));
    });
    socket.on("close", () => {
      this.handleDisconnect(client);
    });
  }

  private async handleMessage(client: ConnectedClient, raw: string) {
    if (this.draining) {
      this.send(client.socket, { type: "ERROR", code: "SERVER_DRAINING", message: "Server is restarting." });
      return;
    }

    let parsedJson: unknown;
    try {
      parsedJson = JSON.parse(raw);
    } catch {
      this.send(client.socket, { type: "ERROR", code: "INVALID_JSON", message: "Malformed JSON frame." });
      return;
    }

    const parsed = ClientMessageSchema.safeParse(parsedJson);
    if (!parsed.success) {
      this.send(client.socket, {
        type: "ERROR",
        code: "INVALID_PAYLOAD",
        message: parsed.error.issues[0]?.message ?? "Invalid message payload.",
      });
      return;
    }

    const msg = parsed.data;
    switch (msg.type) {
      case "PING":
        this.send(client.socket, { type: "PONG", serverTimeMs: Date.now() });
        return;

      case "JOIN_QUEUE":
        this.enqueueClient(client, msg.mode, msg.playerCount, msg.allowBotFallback);
        return;

      case "LEAVE_QUEUE":
        this.removeFromQueues(client.userId);
        this.send(client.socket, { type: "QUEUE_LEFT" });
        return;

      case "CREATE_ROOM":
        this.createPrivateRoom(client, msg.mode, msg.playerCount);
        return;

      case "JOIN_ROOM":
        this.joinPrivateRoom(client, msg.roomCode);
        return;

      case "SWITCH_SEAT":
        this.switchSeat(client, msg.targetSeat);
        return;

      case "START_ROOM":
        this.startPrivateRoom(client, msg.fillBots);
        return;

      case "SUBMIT_SHOT":
        await this.handleSubmitShot(client, msg);
        return;

      case "AIM_PREVIEW":
        this.handleAimPreview(client, msg);
        return;

      case "EMOTE":
        this.handleEmote(client, msg.emote);
        return;

      case "CHAT_SEND":
        this.handleSocialChat(client, msg.kind, msg.body);
        return;

      case "AUDIO_MEME":
        this.handleSocialAudio(client, msg.clipId, msg.caption);
        return;

      case "GIFT_THROW":
        this.handleSocialGift(client, msg.giftId, msg.targetSeat);
        return;

      case "FORFEIT":
        await this.handleForfeit(client);
        return;

      case "REMATCH":
        this.handleRematch(client);
        return;

      case "REMATCH_DECLINE":
        this.handleRematchDecline(client);
        return;

      case "LEAVE_ROOM":
        this.handleLeaveRoom(client);
        return;

      case "SYNC_ROOM_STATE":
        this.handleSyncRoomState(client);
        return;
    }
  }

  private handleSyncRoomState(client: ConnectedClient) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room || !room.state) return;
    this.send(client.socket, {
      type: "ROOM_STATE_SYNC",
      roomId: room.id,
      status: room.status,
      state: serializeState(room.state),
    });
  }

  private removeFromQueues(userId: string) {
    for (const [key, list] of this.queues.entries()) {
      const idx = list.findIndex((t) => t.client.userId === userId);
      if (idx >= 0) {
        const [removed] = list.splice(idx, 1);
        if (removed.fallbackTimer) clearTimeout(removed.fallbackTimer);
        if (list.length === 0) this.queues.delete(key);
      }
    }
  }

  private enqueueClient(
    client: ConnectedClient,
    mode: ModeWire,
    playerCount: 2 | 4,
    allowBotFallback: boolean
  ) {
    this.removeFromQueues(client.userId);
    const key = `${mode}:${playerCount}`;
    const list = this.queues.get(key) ?? [];

    const ticket: QueueTicket = {
      client,
      mode,
      playerCount,
      allowBotFallback,
      enqueuedAtMs: Date.now(),
    };
    list.push(ticket);
    this.queues.set(key, list);

    this.send(client.socket, {
      type: "QUEUE_JOINED",
      mode,
      playerCount,
      position: list.length,
    });

    if (list.length >= playerCount) {
      const matched = list.splice(0, playerCount);
      for (const t of matched) {
        if (t.fallbackTimer) clearTimeout(t.fallbackTimer);
      }
      this.launchMatchedRoom(mode, playerCount, matched.map((t) => t.client));
      return;
    }

    if (allowBotFallback) {
      ticket.fallbackTimer = setTimeout(() => {
        const curList = this.queues.get(key);
        if (!curList) return;
        const idx = curList.indexOf(ticket);
        if (idx === -1) return;
        const humans = curList.splice(0, Math.min(curList.length, playerCount));
        for (const h of humans) {
          if (h.fallbackTimer) clearTimeout(h.fallbackTimer);
        }
        this.launchMatchedRoom(mode, playerCount, humans.map((h) => h.client));
      }, this.botFallbackDelayMs);
    }
  }

  private launchMatchedRoom(mode: ModeWire, playerCount: 2 | 4, humans: ConnectedClient[]) {
    const roomId = crypto.randomUUID();
    const seats: Array<SeatSlot | null> = Array.from({ length: playerCount }, () => null);
    for (let i = 0; i < humans.length; i++) {
      const c = humans[i];
      seats[i] = {
        seat: i,
        team: getTeamForSeat(i, playerCount),
        userId: c.userId,
        displayName: c.profile.displayName,
        eloRating: c.profile.eloRating,
        equippedStrikerId: c.profile.equippedStrikerId,
        isBot: false,
        connected: true,
        pocketsCount: 0,
        queenCovered: false,
      };
      c.roomId = roomId;
    }
    this.fillEmptySeatsWithBots(seats, playerCount, humans[0]?.profile.eloRating ?? 1200);

    const room: CarromRoom = {
      id: roomId,
      roomCode: null,
      mode,
      playerCount,
      hostUserId: humans[0].userId,
      status: "ACTIVE",
      matchSeed: crypto.randomBytes(8).toString("hex"),
      seats,
      state: createStandardMatch(modeFromWire(mode), playerCount),
      rematchVotes: new Set(),
      createdAtMs: Date.now(),
    };

    this.rooms.set(roomId, room);
    this.broadcastMatchStarted(room);
    this.scheduleBotTurnIfNeeded(room);
  }

  private fillEmptySeatsWithBots(
    seats: Array<SeatSlot | null>,
    playerCount: 2 | 4,
    anchorElo: number
  ) {
    const emptyIndices: number[] = [];
    for (let i = 0; i < playerCount; i++) {
      if (!seats[i]) emptyIndices.push(i);
    }
    if (emptyIndices.length === 0) return;

    const pickedBots = pickFemaleBotsForMatch(emptyIndices.length, anchorElo);
    for (let k = 0; k < emptyIndices.length; k++) {
      const i = emptyIndices[k];
      const bot = pickedBots[k];
      seats[i] = {
        seat: i,
        team: getTeamForSeat(i, playerCount),
        userId: `${bot.id}_${crypto.randomBytes(3).toString("hex")}`,
        displayName: bot.displayName,
        eloRating: Math.max(850, Math.round((anchorElo + bot.baseElo) / 2)),
        equippedStrikerId: bot.equippedStrikerId,
        avatarTintHex: bot.avatarTintHex,
        cityClub: bot.cityClub,
        botPersona: bot,
        isBot: true,
        connected: true,
        pocketsCount: 0,
        queenCovered: false,
      };
    }
  }

  private createPrivateRoom(client: ConnectedClient, mode: ModeWire, playerCount: 2 | 4) {
    this.removeFromQueues(client.userId);
    const roomId = crypto.randomUUID();
    const roomCode = generateRoomCode(new Set(this.codeToRoomId.keys()));
    const seats: Array<SeatSlot | null> = Array.from({ length: playerCount }, () => null);
    seats[0] = {
      seat: 0,
      team: 0,
      userId: client.userId,
      displayName: client.profile.displayName,
      eloRating: client.profile.eloRating,
      equippedStrikerId: client.profile.equippedStrikerId,
      isBot: false,
      connected: true,
      pocketsCount: 0,
      queenCovered: false,
    };

    const room: CarromRoom = {
      id: roomId,
      roomCode,
      mode,
      playerCount,
      hostUserId: client.userId,
      status: "WAITING",
      matchSeed: crypto.randomBytes(8).toString("hex"),
      seats,
      state: null,
      rematchVotes: new Set(),
      createdAtMs: Date.now(),
    };

    this.rooms.set(roomId, room);
    this.codeToRoomId.set(roomCode, roomId);
    client.roomId = roomId;

    this.send(client.socket, {
      type: "ROOM_CREATED",
      roomId,
      roomCode,
      mode,
      playerCount,
      seats: this.serializeSeats(room),
    });
  }

  private joinPrivateRoom(client: ConnectedClient, roomCode: string) {
    this.removeFromQueues(client.userId);
    const roomId = this.codeToRoomId.get(roomCode);
    if (!roomId) {
      this.send(client.socket, { type: "ERROR", code: "ROOM_NOT_FOUND", message: `Room ${roomCode} not found.` });
      return;
    }
    const room = this.rooms.get(roomId);
    if (!room || room.status !== "WAITING") {
      this.send(client.socket, { type: "ERROR", code: "ROOM_UNAVAILABLE", message: "Room is already active or closed." });
      return;
    }

    const existingSeat = room.seats.find((s) => s?.userId === client.userId);
    if (!existingSeat) {
      const openIndex = room.seats.findIndex((s) => s === null);
      if (openIndex === -1) {
        this.send(client.socket, { type: "ERROR", code: "ROOM_FULL", message: "Room is full." });
        return;
      }
      room.seats[openIndex] = {
        seat: openIndex,
        team: getTeamForSeat(openIndex, room.playerCount),
        userId: client.userId,
        displayName: client.profile.displayName,
        eloRating: client.profile.eloRating,
        equippedStrikerId: client.profile.equippedStrikerId,
        isBot: false,
        connected: true,
        pocketsCount: 0,
        queenCovered: false,
      };
    }

    client.roomId = roomId;
    this.broadcastRoom(room, {
      type: "ROOM_UPDATED",
      roomId: room.id,
      roomCode: room.roomCode,
      mode: room.mode,
      playerCount: room.playerCount,
      seats: this.serializeSeats(room),
    });

    // Auto-start when every seat is filled!
    if (room.seats.every((s) => s !== null)) {
      room.status = "ACTIVE";
      room.state = createStandardMatch(modeFromWire(room.mode), room.playerCount);
      this.broadcastMatchStarted(room);
    }
  }

  private switchSeat(client: ConnectedClient, targetSeat: number) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room || room.status !== "WAITING") return;
    if (targetSeat < 0 || targetSeat >= room.playerCount) return;
    if (room.seats[targetSeat] !== null) {
      this.send(client.socket, { type: "ERROR", code: "SEAT_TAKEN", message: "Target seat is occupied." });
      return;
    }
    const currentIdx = room.seats.findIndex((s) => s?.userId === client.userId);
    if (currentIdx === -1) return;

    const slot = room.seats[currentIdx]!;
    room.seats[currentIdx] = null;
    slot.seat = targetSeat;
    slot.team = getTeamForSeat(targetSeat, room.playerCount);
    room.seats[targetSeat] = slot;

    this.broadcastRoom(room, {
      type: "ROOM_UPDATED",
      roomId: room.id,
      roomCode: room.roomCode,
      mode: room.mode,
      playerCount: room.playerCount,
      seats: this.serializeSeats(room),
    });
  }

  private startPrivateRoom(client: ConnectedClient, fillBots: boolean) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room || room.status !== "WAITING") return;
    if (room.hostUserId !== client.userId) {
      this.send(client.socket, { type: "ERROR", code: "NOT_HOST", message: "Only the room host can start." });
      return;
    }
    if (!fillBots && room.seats.some((s) => s === null)) {
      this.send(client.socket, { type: "ERROR", code: "SEATS_OPEN", message: "Waiting for remaining players or enable fillBots." });
      return;
    }
    if (fillBots) {
      this.fillEmptySeatsWithBots(room.seats, room.playerCount, client.profile.eloRating);
    }
    room.status = "ACTIVE";
    room.state = createStandardMatch(modeFromWire(room.mode), room.playerCount);
    this.broadcastMatchStarted(room);
    this.scheduleBotTurnIfNeeded(room);
  }

  private serializeSeats(room: CarromRoom) {
    return room.seats.map((s, idx) =>
      s
        ? {
            seat: s.seat,
            team: s.team,
            userId: s.userId,
            displayName: s.displayName,
            eloRating: s.eloRating,
            equippedStrikerId: s.equippedStrikerId,
            avatarUrl: s.avatarUrl,
            avatarTintHex: s.avatarTintHex,
            cityClub: s.cityClub,
            isBot: s.isBot,
          }
        : { seat: idx, team: getTeamForSeat(idx, room.playerCount), open: true }
    );
  }

  private broadcastMatchStarted(room: CarromRoom) {
    if (!room.state) return;
    this.broadcastRoom(room, {
      type: "MATCH_STARTED",
      roomId: room.id,
      roomCode: room.roomCode,
      mode: room.mode,
      playerCount: room.playerCount,
      matchSeed: room.matchSeed,
      seats: this.serializeSeats(room),
      state: serializeState(room.state),
    });
  }

  private async handleSubmitShot(
    client: ConnectedClient,
    msg: z.infer<typeof SubmitShotMsg>
  ) {
    if (!client.roomId) {
      this.send(client.socket, { type: "ERROR", code: "NOT_IN_ROOM", message: "Join a match first." });
      return;
    }
    const room = this.rooms.get(client.roomId);
    if (!room || room.status !== "ACTIVE" || !room.state) return;

    const now = Date.now();
    if (now - client.lastShotAtMs < 200) {
      this.send(client.socket, { type: "ERROR", code: "SHOT_RATE_LIMIT", message: "Too many shots submitted." });
      return;
    }
    client.lastShotAtMs = now;

    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot || slot.seat !== room.state.activeSeat) {
      this.send(client.socket, { type: "ERROR", code: "NOT_YOUR_TURN", message: "Wait for your turn." });
      return;
    }

    await this.executeRoomShot(room, slot, {
      strikerSlideMicro: BigInt(msg.strikerSlideMicro),
      aimDirXMicro: BigInt(msg.aimDirXMicro),
      aimDirYMicro: BigInt(msg.aimDirYMicro),
      powerMicro: BigInt(msg.powerMicro),
      useBoricPowder: msg.useBoricPowder,
      usePowerShot: msg.usePowerShot,
      useProSight: msg.useProSight,
    });
  }

  private async executeRoomShot(
    room: CarromRoom,
    slot: SeatSlot,
    shot: {
      strikerSlideMicro: bigint;
      aimDirXMicro: bigint;
      aimDirYMicro: bigint;
      powerMicro: bigint;
      useBoricPowder?: boolean;
      usePowerShot?: boolean;
      useProSight?: boolean;
    }
  ) {
    if (!room.state || room.status !== "ACTIVE") return;

    const outcome: ShotOutcome = executeShot(
      room.state,
      {
        seat: slot.seat,
        strikerSlideMicro: shot.strikerSlideMicro,
        aimDirXMicro: shot.aimDirXMicro,
        aimDirYMicro: shot.aimDirYMicro,
        powerMicro: shot.powerMicro,
        useBoricPowder: shot.useBoricPowder,
        usePowerShot: shot.usePowerShot,
        useProSight: shot.useProSight,
      },
      false
    );

    if (!outcome.accepted) {
      if (!slot.isBot) {
        const c = this.clients.get(slot.userId);
        if (c) {
          this.send(c.socket, {
            type: "SHOT_REJECTED",
            rejectReason: outcome.rejectReason,
          });
        }
      }
      return;
    }

    const pucksPocketed = outcome.pocketEvents.filter((e) => e.kind !== PieceKind.Striker).length;
    slot.pocketsCount += pucksPocketed;
    if (outcome.queenCoveredThisShot) slot.queenCovered = true;

    this.broadcastRoom(room, {
      type: "SHOT_RESULT",
      roomId: room.id,
      seat: slot.seat,
      cmd: {
        strikerSlideMicro: Number(shot.strikerSlideMicro),
        aimDirXMicro: Number(shot.aimDirXMicro),
        aimDirYMicro: Number(shot.aimDirYMicro),
        powerMicro: Number(shot.powerMicro),
        useBoricPowder: Boolean(shot.useBoricPowder),
        usePowerShot: Boolean(shot.usePowerShot),
        useProSight: Boolean(shot.useProSight),
      },
      outcome: {
        substepsSimulated: outcome.substepsSimulated,
        pieceCollisions: outcome.pieceCollisions,
        wallBounces: outcome.wallBounces,
        maxImpactSpeed: Number(outcome.maxImpactSpeed),
        pocketEvents: outcome.pocketEvents,
        strikerFouled: outcome.strikerFouled,
        queenPocketedThisShot: outcome.queenPocketedThisShot,
        queenCoveredThisShot: outcome.queenCoveredThisShot,
        queenReturnedToCenter: outcome.queenReturnedToCenter,
        penaltyPiecesReturned: outcome.penaltyPiecesReturned,
        extraTurnAwarded: outcome.extraTurnAwarded,
        nextSeat: outcome.nextSeat,
        stateHash: outcome.stateHash,
      },
      state: serializeState(room.state),
    });

    if (outcome.matchFinished) {
      await this.finishRoom(room, outcome.winnerTeam, false);
    } else {
      this.scheduleBotTurnIfNeeded(room, outcome.substepsSimulated);
    }
  }

  private scheduleBotTurnIfNeeded(room: CarromRoom, lastShotSubsteps = 0) {
    if (room.botTimer) {
      clearTimeout(room.botTimer);
      room.botTimer = undefined;
    }
    if (room.status !== "ACTIVE" || !room.state) return;
    const activeSlot = room.seats[room.state.activeSeat];
    if (!activeSlot || !activeSlot.isBot) return;

    const persona = activeSlot.botPersona;
    const thinkDelay =
      this.botFallbackDelayMs < 1000
        ? 120
        : persona
          ? Math.round(persona.thinkMinMs + Math.random() * Math.max(200, persona.thinkMaxMs - persona.thinkMinMs))
          : 1550;
    // Wait for the previous shot's physical roll animation on mobile clients before bot fires
    const rollDurationMs =
      this.botFallbackDelayMs < 1000 || lastShotSubsteps <= 0
        ? 0
        : Math.min(6200, Math.ceil((lastShotSubsteps / 240) * 1000) + 420);
    const delay = thinkDelay + rollDurationMs;
    const tier = resolveBotTierFromElo(activeSlot.eloRating, 5);
    const botShot = computeSmartBotShot(room.state, tier);

    // Emit realistic human AIM_PREVIEW slide halfway through bot think time (only outside fast test runs)
    if (this.botFallbackDelayMs >= 1000 && delay > 900) {
      setTimeout(() => {
        if (room.status !== "ACTIVE" || !room.state || room.state.activeSeat !== activeSlot.seat) return;
        this.broadcastRoom(room, {
          type: "AIM_PREVIEW",
          seat: activeSlot.seat,
          strikerSlideMicro: Number(botShot.strikerSlideMicro),
          aimDirXMicro: Number(botShot.aimDirXMicro),
          aimDirYMicro: Number(botShot.aimDirYMicro),
          powerMicro: Number(botShot.powerMicro),
        });
      }, Math.max(300, Math.round(delay * 0.55)));
    }

    room.botTimer = setTimeout(() => {
      if (room.status !== "ACTIVE" || !room.state) return;
      void this.executeRoomShot(room, activeSlot, {
        strikerSlideMicro: botShot.strikerSlideMicro,
        aimDirXMicro: botShot.aimDirXMicro,
        aimDirYMicro: botShot.aimDirYMicro,
        powerMicro: botShot.powerMicro,
      });
    }, delay);
  }

  private handleAimPreview(client: ConnectedClient, msg: z.infer<typeof AimPreviewMsg>) {
    if (!client.roomId) return;
    const now = Date.now();
    if (now - client.lastAimPreviewAtMs < 60) return; // 16 Hz throttle
    client.lastAimPreviewAtMs = now;

    const room = this.rooms.get(client.roomId);
    if (!room || room.status !== "ACTIVE" || !room.state) return;
    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot || slot.seat !== room.state.activeSeat) return;

    this.broadcastRoom(
      room,
      {
        type: "AIM_PREVIEW",
        seat: slot.seat,
        strikerSlideMicro: msg.strikerSlideMicro,
        aimDirXMicro: msg.aimDirXMicro,
        aimDirYMicro: msg.aimDirYMicro,
        powerMicro: msg.powerMicro,
      },
      client.userId
    );
  }

  private handleEmote(client: ConnectedClient, emote: string) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room) return;
    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot) return;
    this.broadcastRoom(room, {
      type: "EMOTE",
      seat: slot.seat,
      userId: client.userId,
      emote,
    });
  }

  private handleSocialChat(client: ConnectedClient, kind: "text" | "quick", rawBody: string) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room) return;
    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot) return;

    const now = Date.now();
    client.chatTimestamps = client.chatTimestamps.filter((t) => now - t < 10_000);
    if (client.chatTimestamps.length >= 4) {
      this.send(client.socket, { type: "ERROR", code: "CHAT_RATE_LIMITED", message: "Slow down! Max 4 messages per 10s." });
      return;
    }

    const mod = moderateMultiLangChat(rawBody, true);
    if (!mod.allowed) {
      this.send(client.socket, { type: "ERROR", code: mod.flaggedReasons[0] ?? "CHAT_BLOCKED", message: "Message blocked by safety filter." });
      return;
    }

    client.chatTimestamps.push(now);
    this.broadcastRoom(room, {
      type: "SOCIAL_CHAT",
      roomId: room.id,
      seat: slot.seat,
      userId: client.userId,
      displayName: client.profile.displayName,
      kind,
      body: mod.sanitizedText,
      timestampMs: now,
    });
  }

  private handleSocialAudio(client: ConnectedClient, clipId: string, caption: string) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room) return;
    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot) return;

    const now = Date.now();
    if (now - client.lastAudioAtMs < 4000) {
      this.send(client.socket, { type: "ERROR", code: "AUDIO_COOLDOWN_ACTIVE", message: "Wait 4s between voice lines." });
      return;
    }
    client.lastAudioAtMs = now;
    this.broadcastRoom(room, {
      type: "SOCIAL_AUDIO_MEME",
      roomId: room.id,
      seat: slot.seat,
      userId: client.userId,
      displayName: client.profile.displayName,
      clipId,
      caption: caption.slice(0, 100),
      timestampMs: now,
    });
  }

  private handleSocialGift(client: ConnectedClient, giftId: string, targetSeat: number) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room) return;
    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot) return;

    const now = Date.now();
    client.giftTimestamps = client.giftTimestamps.filter((t) => now - t < 15_000);
    if (client.giftTimestamps.length >= 3) {
      this.send(client.socket, { type: "ERROR", code: "GIFT_RATE_LIMITED", message: "Max 3 table gifts per 15s." });
      return;
    }
    client.giftTimestamps.push(now);
    this.broadcastRoom(room, {
      type: "SOCIAL_GIFT_THROW",
      roomId: room.id,
      fromSeat: slot.seat,
      targetSeat,
      userId: client.userId,
      displayName: client.profile.displayName,
      giftId,
      timestampMs: now,
    });
  }

  private async handleForfeit(client: ConnectedClient) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room || room.status !== "ACTIVE" || !room.state) return;
    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot) return;

    const winnerTeam = 1 - slot.team;
    // Anti-farming guard: instant forfeit before 2 real shots grants 0 ELO / 0 coins / 0 chests
    const antiFarmSuppressed = room.state.shotCount < 2;
    await this.finishRoom(room, winnerTeam, antiFarmSuppressed);
  }

  private async finishRoom(room: CarromRoom, winnerTeam: number, antiFarmSuppressed: boolean) {
    if (room.status === "FINISHED" || !room.state) return;
    room.status = "FINISHED";
    if (room.botTimer) {
      clearTimeout(room.botTimer);
      room.botTimer = undefined;
    }
    room.state.isFinished = true;
    room.state.winnerTeam = winnerTeam;

    const settlement = await this.store.settleMatch({
      matchId: crypto.randomUUID(),
      mode: room.mode,
      format: room.playerCount === 4 ? "2v2" : "1v1",
      roomCode: room.roomCode ?? undefined,
      matchSeed: room.matchSeed,
      winnerTeam,
      finalStateHash: computeStateHash(room.state),
      totalShots: room.state.shotCount,
      antiFarmSuppressed,
      participants: room.seats
        .filter((s): s is SeatSlot => s !== null)
        .map((s) => ({
          userId: s.userId,
          isBot: s.isBot,
          seat: s.seat,
          team: s.team,
          finalScore: s.team === 0 ? room.state!.team0Score : room.state!.team1Score,
          pocketsCount: s.pocketsCount,
          queenCovered: s.queenCovered,
        })),
    });

    this.broadcastRoom(room, {
      type: "MATCH_FINISHED",
      roomId: room.id,
      winnerTeam,
      antiFarmSuppressed,
      finalStateHash: computeStateHash(room.state),
      team0Score: room.state.team0Score,
      team1Score: room.state.team1Score,
      settlement: settlement.perUser,
    });

    if (!antiFarmSuppressed && this.env) {
      const winners = room.seats
        .filter((s): s is SeatSlot => s !== null && !s.isBot && s.team === winnerTeam)
        .map((s) => s.userId);
      const losers = room.seats
        .filter((s): s is SeatSlot => s !== null && !s.isBot && s.team !== winnerTeam)
        .map((s) => s.userId);
      void settleMatchWithCore(this.env, {
        gameId: "carrom_clash_021",
        matchId: room.id,
        winnerUserIds: winners,
        loserUserIds: losers,
        coinRewardPerWinner: room.playerCount === 4 ? 220 : 180,
        is2v2: room.playerCount === 4,
      });
    }
  }

  private handleRematch(client: ConnectedClient) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room || room.status !== "FINISHED") return;

    const connectedHumans = room.seats.filter(
      (s): s is SeatSlot => s !== null && !s.isBot && s.connected
    );
    const hasBots = room.seats.some((s) => s !== null && s.isBot);

    // If opponent already left a 2-human table, tell requester immediately (never leave stuck!)
    if (!hasBots && connectedHumans.length < 2) {
      this.send(client.socket, {
        type: "OPPONENT_LEFT",
        roomId: room.id,
        reason: "OPPONENT_UNAVAILABLE",
      });
      return;
    }

    const wasEmpty = room.rematchVotes.size === 0;
    room.rematchVotes.add(client.userId);
    const humanIds = connectedHumans.map((s) => s.userId);

    this.broadcastRoom(room, {
      type: "REMATCH_STATUS",
      readyUserIds: [...room.rematchVotes],
      requiredCount: humanIds.length,
    });

    // Notify other connected human seats with a 15-second [ACCEPT / DECLINE] Rematch Invitation!
    if (wasEmpty && humanIds.length > 1) {
      this.broadcastRoom(
        room,
        {
          type: "REMATCH_INVITE",
          roomId: room.id,
          fromUserId: client.userId,
          fromName: client.profile.displayName,
          expiresInSec: 15,
        },
        client.userId
      );
      if (room.rematchTimer) clearTimeout(room.rematchTimer);
      room.rematchTimer = setTimeout(() => {
        if (room.status === "FINISHED" && room.rematchVotes.size > 0 && room.rematchVotes.size < humanIds.length) {
          room.rematchVotes.clear();
          this.broadcastRoom(room, {
            type: "REMATCH_DECLINED",
            roomId: room.id,
            reason: "TIMEOUT",
          });
        }
      }, 15_000);
    }

    if (humanIds.length > 0 && humanIds.every((id) => room.rematchVotes.has(id))) {
      if (room.rematchTimer) {
        clearTimeout(room.rematchTimer);
        room.rematchTimer = undefined;
      }
      room.rematchVotes.clear();
      room.status = "ACTIVE";
      room.matchSeed = crypto.randomBytes(8).toString("hex");
      for (const s of room.seats) {
        if (s) {
          s.pocketsCount = 0;
          s.queenCovered = false;
        }
      }
      room.state = createStandardMatch(modeFromWire(room.mode), room.playerCount);
      this.broadcastMatchStarted(room);
      this.scheduleBotTurnIfNeeded(room);
    }
  }

  private handleRematchDecline(client: ConnectedClient) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room) return;
    if (room.rematchTimer) {
      clearTimeout(room.rematchTimer);
      room.rematchTimer = undefined;
    }
    room.rematchVotes.clear();
    this.broadcastRoom(
      room,
      {
        type: "REMATCH_DECLINED",
        roomId: room.id,
        byUserId: client.userId,
        byName: client.profile.displayName,
        reason: "DECLINED",
      },
      client.userId
    );
  }

  private handleLeaveRoom(client: ConnectedClient) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    client.roomId = null;
    if (!room) return;

    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (slot) slot.connected = false;
    room.rematchVotes.delete(client.userId);
    if (room.rematchTimer) {
      clearTimeout(room.rematchTimer);
      room.rematchTimer = undefined;
    }

    this.broadcastRoom(
      room,
      {
        type: "OPPONENT_LEFT",
        roomId: room.id,
        userId: client.userId,
        displayName: client.profile.displayName,
        reason: "LEFT_TABLE",
      },
      client.userId
    );

    const anyHumanConnected = room.seats.some((s) => s && !s.isBot && s.connected);
    if (!anyHumanConnected) {
      if (room.botTimer) clearTimeout(room.botTimer);
      if (room.turnTimer) clearTimeout(room.turnTimer);
      if (room.roomCode) this.codeToRoomId.delete(room.roomCode);
      this.rooms.delete(room.id);
    }
  }

  private handleDisconnect(client: ConnectedClient) {
    this.removeFromQueues(client.userId);
    if (this.clients.get(client.userId) === client) {
      this.clients.delete(client.userId);
    }
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room) return;
    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (slot) slot.connected = false;
    room.rematchVotes.delete(client.userId);
    if (room.rematchTimer) {
      clearTimeout(room.rematchTimer);
      room.rematchTimer = undefined;
    }

    this.broadcastRoom(
      room,
      {
        type: "OPPONENT_LEFT",
        roomId: room.id,
        userId: client.userId,
        displayName: client.profile.displayName,
        reason: "DISCONNECTED",
      },
      client.userId
    );

    const anyHumanConnected = room.seats.some((s) => s && !s.isBot && s.connected);
    if (!anyHumanConnected) {
      if (room.botTimer) clearTimeout(room.botTimer);
      if (room.turnTimer) clearTimeout(room.turnTimer);
      if (room.roomCode) this.codeToRoomId.delete(room.roomCode);
      this.rooms.delete(room.id);
    }
  }

  async drainAndClose(): Promise<void> {
    this.draining = true;
    for (const q of this.queues.values()) {
      for (const t of q) {
        if (t.fallbackTimer) clearTimeout(t.fallbackTimer);
      }
    }
    this.queues.clear();

    for (const room of this.rooms.values()) {
      if (room.botTimer) clearTimeout(room.botTimer);
      if (room.rematchTimer) clearTimeout(room.rematchTimer);
      if (room.turnTimer) clearTimeout(room.turnTimer);
    }

    for (const client of this.clients.values()) {
      this.send(client.socket, { type: "SERVER_DRAINING" });
      try {
        client.socket.close(1001, "Server shutting down");
      } catch {
        // ignore
      }
    }
    this.clients.clear();
    this.rooms.clear();
    this.codeToRoomId.clear();
  }
}

export function registerCarromWsRoutes(
  app: FastifyInstance,
  env: AppEnv,
  store: ICarromStore,
  tokens: TokenService,
  hub: AuthoritativeCarromHub
) {
  app.get("/v1/ws/carrom", { websocket: true }, async (socket, req) => {
    const query = req.query as Record<string, string | undefined>;
    const authHeader = req.headers.authorization;
    const rawToken =
      (authHeader?.startsWith("Bearer ") ? authHeader.slice(7).trim() : undefined) ??
      query.token;

    if (!rawToken) {
      socket.close(4001, "Missing access token");
      return;
    }

    const claims = await tokens.verifyAccessToken(rawToken);
    if (!claims) {
      socket.close(4001, "Invalid or expired token");
      return;
    }

    const profile = await store.getPlayer(claims.sub);
    if (!profile || profile.status !== "ACTIVE") {
      socket.close(4001, "Account inactive or erased");
      return;
    }

    const ban = await checkGlobalBanWithCore(env, claims.sub);
    if (ban.banned) {
      socket.close(4003, ban.reason ?? "Account globally banned");
      return;
    }

    hub.attachClient(socket, profile);
  });
}
