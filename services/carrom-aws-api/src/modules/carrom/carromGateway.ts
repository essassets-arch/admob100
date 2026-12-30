import crypto from "node:crypto";
import type { FastifyInstance } from "fastify";
import type { WebSocket } from "ws";
import { z } from "zod";
import { moderateMultiLangChat } from "@emperor/ess-game-shared";
import {
  CarromMode,
  type CarromMatchState,
  PieceKind,
  advanceToNextActiveSeat,
  computeStateHash,
  createStandardMatch,
  executeShot,
  findNearestValidStrikerSlide,
  getStrikerBaselinePosition,
  getTeamForSeat,
  type ShotOutcome,
} from "../../engine/carromEngine.js";
import type { AppEnv } from "../../config/env.js";
import {
  CLUB_STAKES,
  DEFAULT_APPROVED_AUDIO_CLIPS,
  getClubStakeById,
  getTableGiftById,
} from "../../lib/clubStakes.js";
import {
  checkGlobalBanWithCore,
  isAudioClipAllowedWithCore,
  settleMatchWithCore,
  type PodHeartbeatMetrics,
} from "../../lib/platformCoreSync.js";
import type { ICarromStore, PlayerSnapshot } from "../../store/dataStore.js";
import type { CarromAdminStore } from "../admin/adminStore.js";
import type { TokenService } from "../auth/tokenService.js";
import { pickFemaleBotsForMatch, type FemaleBotPersona } from "./botRoster100.js";
import { computeSmartBotShotAsync, resolveBotTierFromElo } from "./carromBotBrain.js";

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
    clubId: z.string().trim().toLowerCase().max(32).optional(),
  })
  .strict();

const LeaveQueueMsg = z.object({ type: z.literal("LEAVE_QUEUE") }).strict();

const CreateRoomMsg = z
  .object({
    type: z.literal("CREATE_ROOM"),
    mode: z.enum(["disc_pool", "classic_queen", "freestyle"]).default("classic_queen"),
    playerCount: z.union([z.literal(2), z.literal(3), z.literal(4)]).default(2),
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

const RejoinRoomMsg = z
  .object({
    type: z.literal("REJOIN_ROOM"),
    roomId: z.string().trim().min(4).max(64).optional(),
  })
  .strict();

const SwitchSeatMsg = z
  .object({
    type: z.literal("SWITCH_SEAT"),
    targetSeat: z.number().int().min(0).max(3),
  })
  .strict();

const SwapWaitingSeatsMsg = z
  .object({
    type: z.literal("SWAP_WAITING_SEATS"),
    fromSeat: z.number().int().min(0).max(3),
    toSeat: z.number().int().min(0).max(3),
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
    clientShotSeq: z.coerce.number().int().min(0).max(1_000_000).optional(),
    clientSentAtMs: z.coerce.number().int().min(0).optional(),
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
const PingMsg = z
  .object({
    type: z.literal("PING"),
    clientTsMs: z.coerce.number().int().min(0).optional(),
  })
  .strict();
const SyncRoomStateMsg = z.object({ type: z.literal("SYNC_ROOM_STATE") }).strict();

const ClientMessageSchema = z.discriminatedUnion("type", [
  JoinQueueMsg,
  LeaveQueueMsg,
  CreateRoomMsg,
  JoinRoomMsg,
  RejoinRoomMsg,
  SwitchSeatMsg,
  SwapWaitingSeatsMsg,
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
  rawFrameTimestamps: number[];
  wsMsgTimestamps: number[];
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
  eliminated?: boolean;
  pocketsCount: number;
  queenCovered: boolean;
}

interface CarromRoom {
  id: string;
  roomCode: string | null;
  clubId: string | null;
  entryCoins: number;
  prizeCoins: number;
  turnTimeoutMs?: number;
  mode: ModeWire;
  playerCount: 2 | 3 | 4;
  hostUserId: string;
  status: "WAITING" | "ACTIVE" | "FINISHED";
  matchSeq: number;
  matchSeed: string;
  lastBreakerSeat?: number;
  seats: Array<SeatSlot | null>;
  state: CarromMatchState | null;
  rematchVotes: Set<string>;
  createdAtMs: number;
  finishedAtMs?: number;
  botTimer?: NodeJS.Timeout;
  botAimTimer?: NodeJS.Timeout;
  rematchTimer?: NodeJS.Timeout;
  turnTimer?: NodeJS.Timeout;
  turnDeadlineAtMs?: number;
  consecutiveTimeouts: Map<string, number>;
  disconnectTimers: Map<string, NodeJS.Timeout>;
  botTurnSeq?: number;
  rematchLock?: boolean;
  recentShotResults?: Map<string, Record<string, unknown>>;
}

interface QueueTicket {
  client: ConnectedClient;
  mode: ModeWire;
  playerCount: 2 | 4;
  clubId: string;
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
    team2Score: state.team2Score,
    eliminatedMask: state.eliminatedMask,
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

export class AuthoritativeCarromHub {
  private readonly clients = new Map<string, ConnectedClient>();
  private readonly rooms = new Map<string, CarromRoom>();
  private readonly codeToRoomId = new Map<string, string>();
  private readonly userActiveRoom = new Map<string, string>(); // userId -> active roomId (survives brief WS drops)
  private readonly queues = new Map<string, QueueTicket[]>();
  private readonly enqueueGen = new Map<string, number>();
  private botFallbackDelayMs: number;
  private clubBotDifficulty: Record<string, "casual" | "club" | "pro" | "master"> = {};
  private adminStore?: CarromAdminStore;
  private liveEventSink?: (event: { kind: "telemetry" | "match"; matchId?: string }) => void;
  /** Client-side faded 3-2-1 stopwatch countdown length shown before the opening break. */
  private readonly matchIntroCountdownMs: number;
  private turnTimeoutMs: number;
  private disconnectGraceMs: number;
  private waitingDisconnectGraceMs: number;
  private readonly reaperTimer: NodeJS.Timeout;
  private draining = false;

  constructor(
    private readonly store: ICarromStore,
    private readonly isTestEnv: boolean = false,
    private readonly env?: AppEnv
  ) {
    this.botFallbackDelayMs = isTestEnv ? 400 : 5000;
    this.matchIntroCountdownMs = isTestEnv ? 0 : 3000;
    this.turnTimeoutMs = 25_000;
    this.disconnectGraceMs = 30_000;
    this.waitingDisconnectGraceMs = 120_000;
    this.reaperTimer = setInterval(() => this.reapIdleRooms(), 60_000);
    this.reaperTimer.unref?.();
  }

  /** Test hooks so automated suites can verify real turn timeouts & disconnect grace in milliseconds. */
  setAdminStore(adminStore: CarromAdminStore): void {
    this.adminStore = adminStore;
  }

  setLiveEventSink(sink: (event: { kind: "telemetry" | "match"; matchId?: string }) => void): void {
    this.liveEventSink = sink;
  }

  setTurnTimeoutMsForTest(ms: number): void {
    this.turnTimeoutMs = Math.max(50, ms);
  }

  setDisconnectGraceMsForTest(ms: number): void {
    this.disconnectGraceMs = Math.max(50, ms);
    this.waitingDisconnectGraceMs = Math.max(50, ms);
  }

  private isLiveRoom(room: CarromRoom): boolean {
    if (room.status === "FINISHED") return false;
    return room.seats.some((s) => s !== null && !s.isBot && s.connected);
  }

  private isLiveRealUserRoom(room: CarromRoom): boolean {
    if (!this.isLiveRoom(room)) return false;
    return !room.seats.some((s) => s !== null && s.isBot);
  }

  getStats() {
    let activeLiveRooms = 0;
    for (const room of this.rooms.values()) {
      if (this.isLiveRoom(room)) activeLiveRooms += 1;
    }
    return {
      connectedClients: this.clients.size,
      activeRooms: activeLiveRooms,
      queuedPlayers: [...this.queues.values()].reduce((acc, q) => acc + q.length, 0),
    };
  }

  getMatchmakingRuntime() {
    return {
      botFallbackDelayMs: this.botFallbackDelayMs,
      turnTimeoutMs: this.turnTimeoutMs,
      clubBotDifficulty: { ...this.clubBotDifficulty },
    };
  }

  getConnectedUserIds(): string[] {
    const ids: string[] = [];
    for (const uid of this.clients.keys()) {
      ids.push(uid);
      if (ids.length >= 2000) break;
    }
    return ids;
  }

  updateMatchmakingRuntime(next: {
    botFallbackDelayMs?: number;
    turnTimeoutMs?: number;
    clubBotDifficulty?: Record<string, "casual" | "club" | "pro" | "master">;
  }): void {
    if (typeof next.botFallbackDelayMs === "number" && Number.isFinite(next.botFallbackDelayMs)) {
      this.botFallbackDelayMs = Math.max(400, Math.min(30_000, Math.round(next.botFallbackDelayMs)));
    }
    if (typeof next.turnTimeoutMs === "number" && Number.isFinite(next.turnTimeoutMs)) {
      this.turnTimeoutMs = Math.max(10_000, Math.min(90_000, Math.round(next.turnTimeoutMs)));
    }
    if (next.clubBotDifficulty) {
      this.clubBotDifficulty = { ...this.clubBotDifficulty, ...next.clubBotDifficulty };
    }
  }

  getLiveRoomsSnapshot(options?: { includeBots?: boolean }) {
    const now = Date.now();
    const includeBots = options?.includeBots ?? true;
    return [...this.rooms.values()]
      .filter((room) => (includeBots ? this.isLiveRoom(room) : this.isLiveRealUserRoom(room)))
      .sort((a, b) => b.createdAtMs - a.createdAtMs)
      .map((room) => {
        const occupied = room.seats.filter((s): s is SeatSlot => s !== null);
        const humanCount = occupied.filter((s) => !s.isBot).length;
        const botCount = occupied.filter((s) => s.isBot).length;
        const format = room.playerCount === 4 ? "2v2" : room.playerCount === 3 ? "3p" : "1v1";
        return {
          roomId: room.id,
          roomCode: room.roomCode,
          clubId: room.clubId ?? "private",
          mode: room.mode,
          format,
          status: room.status,
          entryCoins: room.entryCoins,
          prizeCoins: room.prizeCoins,
          shotCount: room.state?.shotCount ?? 0,
          turnSeat: room.state?.activeSeat ?? 0,
          createdAt: new Date(room.createdAtMs).toISOString(),
          elapsedSec: Math.max(0, Math.floor((now - room.createdAtMs) / 1000)),
          hasBot: botCount > 0,
          humanCount,
          botCount,
          seats: occupied.map((s) => ({
            seat: s.seat,
            team: s.team,
            userId: s.userId,
            displayName: s.displayName,
            eloRating: s.eloRating,
            isBot: s.isBot,
            connected: s.connected,
            pocketsCount: s.pocketsCount,
            queenCovered: s.queenCovered,
          })),
        };
      });
  }

  async forceCloseRoom(
    roomId: string,
    reason: string
  ): Promise<{ closed: boolean; refundedPlayers: number; entryCoinsRefunded: number; roomCode: string | null }> {
    const room = this.rooms.get(roomId);
    if (!room) {
      return { closed: false, refundedPlayers: 0, entryCoinsRefunded: 0, roomCode: null };
    }
    let refundedPlayers = 0;
    const entryCoins = room.entryCoins;
    if (entryCoins > 0 && room.status !== "FINISHED") {
      for (const slot of room.seats) {
        if (!slot || slot.isBot) continue;
        await this.store.refundMatchEntry(slot.userId, entryCoins, `admin_close_${room.id}_${room.matchSeq}`);
        refundedPlayers++;
      }
    }
    this.broadcastRoom(room, {
      type: "ROOM_CLOSED_BY_ADMIN",
      roomId: room.id,
      reason,
      refundedCoins: entryCoins,
    });
    const roomCode = room.roomCode;
    this.destroyRoom(room);
    return {
      closed: true,
      refundedPlayers,
      entryCoinsRefunded: refundedPlayers * entryCoins,
      roomCode,
    };
  }

  getClubLiveCounts(): Record<string, { players: number; tables: number }> {
    const counts: Record<string, { players: number; tables: number }> = {};
    for (const c of CLUB_STAKES) {
      counts[c.id] = { players: 0, tables: 0 };
    }
    for (const room of this.rooms.values()) {
      if (room.status !== "ACTIVE" || !room.clubId || !this.isLiveRoom(room)) continue;
      const bucket = counts[room.clubId] ?? (counts[room.clubId] = { players: 0, tables: 0 });
      bucket.tables += 1;
      bucket.players += room.seats.filter((s) => s !== null && !s.isBot && s.connected).length;
    }
    for (const q of this.queues.values()) {
      for (const t of q) {
        const bucket = counts[t.clubId] ?? (counts[t.clubId] = { players: 0, tables: 0 });
        bucket.players += 1;
      }
    }
    return counts;
  }

  getTelemetryBreakdown(): PodHeartbeatMetrics {
    let mode1v1Tables = 0;
    let mode2v2Tables = 0;
    let privateRooms = 0;
    let humanVsHumanTables = 0;
    let humanVsBotTables = 0;
    let activeHumanPlayers = 0;
    let activeBotPlayers = 0;
    for (const r of this.rooms.values()) {
      if (!this.isLiveRoom(r)) continue;
      if (r.roomCode) privateRooms++;
      if (r.playerCount === 4) mode2v2Tables++;
      else mode1v1Tables++;
      if (r.seats.some((s) => s !== null && s.isBot)) humanVsBotTables++;
      else humanVsHumanTables++;
      for (const s of r.seats) {
        if (!s) continue;
        if (s.isBot) activeBotPlayers++;
        else if (s.connected) activeHumanPlayers++;
      }
    }
    return {
      ccu: this.clients.size,
      activeTables: mode1v1Tables + mode2v2Tables,
      mode1v1Tables,
      mode2v2Tables,
      privateRooms,
      humanVsHumanTables,
      humanVsBotTables,
      activeHumanPlayers,
      activeBotPlayers,
    };
  }

  disconnectUser(userId: string): void {
    this.removeFromQueues(userId);
    const activeRoomId = this.userActiveRoom.get(userId);
    if (activeRoomId) {
      const room = this.rooms.get(activeRoomId);
      this.userActiveRoom.delete(userId);
      if (room) {
        const dt = room.disconnectTimers.get(userId);
        if (dt) {
          clearTimeout(dt);
          room.disconnectTimers.delete(userId);
        }
        const slot = room.seats.find((s) => s?.userId === userId);
        if (slot) {
          slot.connected = false;
          if (room.status === "ACTIVE" && room.state) {
            void this.finishRoom(room, 1 - slot.team, room.state.shotCount < 2);
          }
        }
      }
    }
    const client = this.clients.get(userId);
    if (client) {
      this.clients.delete(userId);
      try {
        client.socket.close(4001, "Account erased or suspended");
      } catch {
        // ignore
      }
    }
  }

  /**
   * Immediately broadcasts Maintenance Mode transitions to all connected WebSocket clients
   * and (when turning ON) cancels queued matchmaking tickets and optionally closes waiting rooms.
   */
  notifyMaintenanceStateChanged(
    enabled: boolean,
    message: string,
    options?: { clearQueues?: boolean; closeWaitingRooms?: boolean }
  ): { notifiedClients: number; clearedQueues: number; closedWaitingRooms: number } {
    const cleanMsg =
      message?.trim() || "Carrom Clash servers are undergoing quick maintenance. Back in a few minutes.";
    let clearedQueues = 0;
    let closedWaitingRooms = 0;

    if (enabled && options?.clearQueues !== false) {
      for (const [key, list] of this.queues.entries()) {
        for (const ticket of list) {
          if (ticket.fallbackTimer) {
            clearTimeout(ticket.fallbackTimer);
            ticket.fallbackTimer = undefined;
          }
          clearedQueues += 1;
          this.send(ticket.client.socket, {
            type: "QUEUE_LEFT",
            reason: "MAINTENANCE_MODE",
            message: cleanMsg,
          });
        }
        this.queues.delete(key);
      }
    }

    if (enabled && options?.closeWaitingRooms) {
      for (const room of [...this.rooms.values()]) {
        if (room.status !== "WAITING") continue;
        closedWaitingRooms += 1;
        this.broadcastRoom(room, {
          type: "ROOM_CLOSED",
          roomId: room.id,
          reason: "MAINTENANCE_MODE",
          message: cleanMsg,
        });
        this.destroyRoom(room);
      }
    }

    let notifiedClients = 0;
    for (const client of this.clients.values()) {
      notifiedClients += 1;
      this.send(client.socket, {
        type: "MAINTENANCE_MODE",
        enabled,
        message: enabled ? cleanMsg : "",
      });
    }

    return { notifiedClients, clearedQueues, closedWaitingRooms };
  }

  private reapIdleRooms(): void {
    const now = Date.now();
    for (const [id, room] of this.rooms.entries()) {
      const anyHumanConnected = room.seats.some((s) => s && !s.isBot && s.connected);
      if (room.status === "WAITING" && now - room.createdAtMs > 15 * 60_000) {
        this.destroyRoom(room);
      } else if (
        room.status === "FINISHED" &&
        ((!anyHumanConnected && now - (room.finishedAtMs ?? room.createdAtMs) > 60_000) ||
          now - (room.finishedAtMs ?? room.createdAtMs) > 3 * 60_000)
      ) {
        this.destroyRoom(room);
      }
    }
  }

  private clearBotTimers(room: CarromRoom): void {
    room.botTurnSeq = (room.botTurnSeq ?? 0) + 1;
    if (room.botTimer) {
      clearTimeout(room.botTimer);
      room.botTimer = undefined;
    }
    if (room.botAimTimer) {
      clearTimeout(room.botAimTimer);
      room.botAimTimer = undefined;
    }
  }

  private async resolveEffectiveClub(clubId?: string) {
    const base = getClubStakeById(clubId);
    if (!this.adminStore) {
      return { ...base, mode: "classic_queen" as ModeWire, turnTimerSec: Math.round(this.turnTimeoutMs / 1000), enabled: true };
    }
    const cfg = await this.adminStore.getConfig().catch(() => null);
    const ov = cfg?.clubs.find((c) => c.id === base.id);
    if (!ov) {
      return { ...base, mode: "classic_queen" as ModeWire, turnTimerSec: Math.round(this.turnTimeoutMs / 1000), enabled: true };
    }
    return {
      id: ov.id,
      name: ov.name,
      boardId: ov.boardId,
      entryCoins: ov.entryCoins,
      prizeCoins: ov.prizeCoins,
      unlockLevel: ov.unlockLevel,
      mode: ov.mode as ModeWire,
      turnTimerSec: ov.turnTimerSec,
      botDifficulty: ov.botDifficulty,
      enabled: ov.enabled,
    };
  }

  private getTurnTimingFields(room: CarromRoom): { turnDurationMs: number; turnRemainingMs: number } {
    const duration = room.turnTimeoutMs ?? this.turnTimeoutMs;
    if (!room.turnDeadlineAtMs) {
      return { turnDurationMs: duration, turnRemainingMs: duration };
    }
    return {
      turnDurationMs: duration,
      turnRemainingMs: Math.max(0, Math.min(duration + 16_000, room.turnDeadlineAtMs - Date.now())),
    };
  }

  private clearRoomTimers(room: CarromRoom): void {
    this.clearBotTimers(room);
    if (room.rematchTimer) {
      clearTimeout(room.rematchTimer);
      room.rematchTimer = undefined;
    }
    if (room.turnTimer) {
      clearTimeout(room.turnTimer);
      room.turnTimer = undefined;
    }
    room.turnDeadlineAtMs = undefined;
    for (const t of room.disconnectTimers.values()) {
      clearTimeout(t);
    }
    room.disconnectTimers.clear();
  }

  private destroyRoom(room: CarromRoom): void {
    this.clearRoomTimers(room);
    for (const s of room.seats) {
      if (s && !s.isBot) {
        if (this.userActiveRoom.get(s.userId) === room.id) {
          this.userActiveRoom.delete(s.userId);
        }
        const c = this.clients.get(s.userId);
        if (c && c.roomId === room.id) c.roomId = null;
      }
    }
    if (room.roomCode) this.codeToRoomId.delete(room.roomCode);
    this.rooms.delete(room.id);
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
      rawFrameTimestamps: [],
      wsMsgTimestamps: [],
      chatTimestamps: [],
      lastAudioAtMs: 0,
      giftTimestamps: [],
    };
    this.clients.set(profile.userId, client);
    this.liveEventSink?.({ kind: "telemetry" });

    this.send(socket, {
      type: "WELCOME",
      userId: profile.userId,
      displayName: profile.displayName,
      eloRating: profile.eloRating,
      serverTimeMs: Date.now(),
    });

    // Seamless auto-reattach if returning within disconnect grace window (ACTIVE or FINISHED rematch screen)!
    const priorRoomId = this.userActiveRoom.get(profile.userId);
    if (priorRoomId) {
      const room = this.rooms.get(priorRoomId);
      if (room && room.status === "ACTIVE" && room.state) {
        this.reattachClientToRoom(client, room);
      } else if (room && room.status === "FINISHED" && room.state) {
        const slot = room.seats.find((s) => s?.userId === client.userId);
        if (slot) {
          const timer = room.disconnectTimers.get(client.userId);
          if (timer) {
            clearTimeout(timer);
            room.disconnectTimers.delete(client.userId);
          }
          slot.connected = true;
          client.roomId = room.id;
        }
      } else if (room && room.status === "WAITING") {
        const slot = room.seats.find((s) => s?.userId === client.userId);
        if (slot) {
          const timer = room.disconnectTimers.get(client.userId);
          if (timer) {
            clearTimeout(timer);
            room.disconnectTimers.delete(client.userId);
          }
          slot.connected = true;
          client.roomId = room.id;
          this.send(client.socket, this.buildWaitingRoomPayload(room, "ROOM_UPDATED"));
        } else {
          this.userActiveRoom.delete(profile.userId);
        }
      } else {
        this.userActiveRoom.delete(profile.userId);
      }
    }

    socket.on("message", (raw) => {
      void this.handleMessage(client, raw.toString("utf-8"));
    });
    socket.on("close", () => {
      this.handleDisconnect(client);
    });
  }

  private reattachClientToRoom(client: ConnectedClient, room: CarromRoom): void {
    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot || !room.state) return;

    const timer = room.disconnectTimers.get(client.userId);
    if (timer) {
      clearTimeout(timer);
      room.disconnectTimers.delete(client.userId);
    }
    slot.connected = true;
    client.roomId = room.id;
    this.userActiveRoom.set(client.userId, room.id);

    this.send(client.socket, {
      type: "ROOM_STATE_SYNC",
      roomId: room.id,
      roomCode: room.roomCode,
      clubId: room.clubId,
      mode: room.mode,
      playerCount: room.playerCount,
      status: room.status,
      ...this.getTurnTimingFields(room),
      seats: this.serializeSeats(room),
      state: serializeState(room.state),
    });

    this.broadcastRoom(
      room,
      {
        type: "OPPONENT_RECONNECTED",
        roomId: room.id,
        seat: slot.seat,
        userId: client.userId,
        displayName: client.profile.displayName,
      },
      client.userId
    );
  }

  private async handleMessage(client: ConnectedClient, raw: string) {
    if (this.draining) {
      this.send(client.socket, { type: "ERROR", code: "SERVER_DRAINING", message: "Server is restarting." });
      return;
    }

    // 1. High-ceiling raw-frame flood guard (300 frames / 5s = 60 Hz sustained) to stop extreme DoS floods
    //    without EVER starving normal AIM_PREVIEW + SUBMIT_SHOT gameplay traffic.
    const now = Date.now();
    client.rawFrameTimestamps = client.rawFrameTimestamps.filter((t) => now - t < 5000);
    if (client.rawFrameTimestamps.length >= 300) {
      this.send(client.socket, {
        type: "ERROR",
        code: "WS_RATE_LIMITED",
        message: "Too many messages sent. Please slow down.",
      });
      return;
    }
    client.rawFrameTimestamps.push(now);

    let parsedJson: unknown;
    try {
      parsedJson = JSON.parse(raw);
    } catch {
      client.wsMsgTimestamps = client.wsMsgTimestamps.filter((t) => now - t < 5000);
      client.wsMsgTimestamps.push(now);
      this.send(client.socket, { type: "ERROR", code: "INVALID_JSON", message: "Malformed JSON frame." });
      return;
    }

    const parsed = ClientMessageSchema.safeParse(parsedJson);
    if (!parsed.success) {
      client.wsMsgTimestamps = client.wsMsgTimestamps.filter((t) => now - t < 5000);
      client.wsMsgTimestamps.push(now);
      this.send(client.socket, {
        type: "ERROR",
        code: "INVALID_PAYLOAD",
        message: parsed.error.issues[0]?.message ?? "Invalid message payload.",
      });
      return;
    }

    const msg = parsed.data;

    // 2. Keepalive & cosmetic AIM_PREVIEW bypass the critical gameplay bucket so prolonged aiming
    //    NEVER exhausts rate-limit tokens and NEVER drops a subsequent SUBMIT_SHOT!
    if (msg.type === "PING") {
      this.send(client.socket, {
        type: "PONG",
        serverTimeMs: now,
        ...(typeof msg.clientTsMs === "number" ? { clientTsMs: msg.clientTsMs } : {}),
      });
      return;
    }
    if (msg.type === "AIM_PREVIEW") {
      this.handleAimPreview(client, msg);
      return;
    }

    // 3. Per-socket critical gameplay command bucket (60 commands / 5s)
    client.wsMsgTimestamps = client.wsMsgTimestamps.filter((t) => now - t < 5000);
    if (client.wsMsgTimestamps.length >= 60) {
      this.send(client.socket, {
        type: "ERROR",
        code: "WS_RATE_LIMITED",
        message: "Too many messages sent. Please slow down.",
      });
      return;
    }
    client.wsMsgTimestamps.push(now);

    switch (msg.type) {
      case "JOIN_QUEUE":
        await this.enqueueClient(client, msg.mode, msg.playerCount, msg.allowBotFallback, msg.clubId);
        return;

      case "LEAVE_QUEUE":
        this.removeFromQueues(client.userId);
        this.send(client.socket, { type: "QUEUE_LEFT" });
        return;

      case "CREATE_ROOM":
        await this.createPrivateRoom(client, msg.mode, msg.playerCount);
        return;

      case "JOIN_ROOM":
        await this.joinPrivateRoom(client, msg.roomCode);
        return;

      case "REJOIN_ROOM":
        this.handleRejoinRoom(client, msg.roomId);
        return;

      case "SWITCH_SEAT":
        this.switchSeat(client, msg.targetSeat);
        return;

      case "SWAP_WAITING_SEATS":
        this.swapWaitingSeats(client, msg.fromSeat, msg.toSeat);
        return;

      case "START_ROOM":
        await this.startPrivateRoom(client, msg.fillBots);
        return;

      case "SUBMIT_SHOT":
        await this.handleSubmitShot(client, msg);
        return;

      case "EMOTE":
        this.handleEmote(client, msg.emote);
        return;

      case "CHAT_SEND":
        await this.handleSocialChat(client, msg.kind, msg.body);
        return;

      case "AUDIO_MEME":
        await this.handleSocialAudio(client, msg.clipId, msg.caption);
        return;

      case "GIFT_THROW":
        await this.handleSocialGift(client, msg.giftId, msg.targetSeat);
        return;

      case "FORFEIT":
        await this.handleForfeit(client);
        return;

      case "REMATCH":
        await this.handleRematch(client);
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

  private handleRejoinRoom(client: ConnectedClient, requestedRoomId?: string) {
    const roomId = requestedRoomId ?? this.userActiveRoom.get(client.userId) ?? client.roomId;
    if (!roomId) {
      this.send(client.socket, { type: "ERROR", code: "NO_ACTIVE_ROOM", message: "No active match to rejoin." });
      return;
    }
    const room = this.rooms.get(roomId);
    if (!room) {
      this.send(client.socket, { type: "ERROR", code: "ROOM_EXPIRED", message: "Room has expired or closed." });
      return;
    }
    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot) {
      this.send(client.socket, { type: "ERROR", code: "NOT_IN_ROOM", message: "You are not seated in this match." });
      return;
    }
    if (room.status === "WAITING") {
      const timer = room.disconnectTimers.get(client.userId);
      if (timer) {
        clearTimeout(timer);
        room.disconnectTimers.delete(client.userId);
      }
      slot.connected = true;
      client.roomId = room.id;
      this.userActiveRoom.set(client.userId, room.id);
      this.send(client.socket, this.buildWaitingRoomPayload(room, "ROOM_UPDATED"));
      return;
    }
    if (room.status !== "ACTIVE" || !room.state) {
      this.send(client.socket, { type: "ERROR", code: "ROOM_EXPIRED", message: "Match has already ended." });
      return;
    }
    this.reattachClientToRoom(client, room);
  }

  private handleSyncRoomState(client: ConnectedClient) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room || !room.state) return;
    this.send(client.socket, {
      type: "ROOM_STATE_SYNC",
      roomId: room.id,
      roomCode: room.roomCode,
      clubId: room.clubId,
      mode: room.mode,
      playerCount: room.playerCount,
      status: room.status,
      ...this.getTurnTimingFields(room),
      seats: this.serializeSeats(room),
      state: serializeState(room.state),
    });
  }

  private removeFromQueues(userId: string) {
    this.enqueueGen.set(userId, (this.enqueueGen.get(userId) ?? 0) + 1);
    for (const [key, list] of this.queues.entries()) {
      const idx = list.findIndex((t) => t.client.userId === userId);
      if (idx >= 0) {
        const [removed] = list.splice(idx, 1);
        if (removed.fallbackTimer) clearTimeout(removed.fallbackTimer);
        if (list.length === 0) this.queues.delete(key);
      }
    }
  }

  private async enqueueClient(
    client: ConnectedClient,
    mode: ModeWire,
    playerCount: 2 | 4,
    allowBotFallback: boolean,
    requestedClubId?: string
  ) {
    if (this.adminStore) {
      const cfg = await this.adminStore.getConfig();
      if (cfg.appControl.maintenanceMode) {
        this.send(client.socket, {
          type: "ERROR",
          code: "MAINTENANCE_MODE",
          message: cfg.appControl.maintenanceMessage || "Servers are under maintenance.",
        });
        return;
      }
      if (playerCount === 2 && !cfg.playModes.online1v1) {
        this.send(client.socket, { type: "ERROR", code: "MODE_DISABLED", message: "Online 1v1 is temporarily disabled." });
        return;
      }
      if (playerCount === 4 && !cfg.playModes.online2v2) {
        this.send(client.socket, { type: "ERROR", code: "MODE_DISABLED", message: "Online 2v2 is temporarily disabled." });
        return;
      }
      if (requestedClubId) {
        const clubCfg = cfg.clubs.find((c) => c.id === requestedClubId.trim().toLowerCase());
        if (clubCfg && !clubCfg.enabled) {
          this.send(client.socket, { type: "ERROR", code: "CLUB_DISABLED", message: `${clubCfg.name} is temporarily closed.` });
          return;
        }
      }
    }
    this.removeFromQueues(client.userId);
    const myGen = (this.enqueueGen.get(client.userId) ?? 0) + 1;
    this.enqueueGen.set(client.userId, myGen);
    if (client.roomId) {
      const prevRoom = this.rooms.get(client.roomId);
      if (prevRoom?.status === "FINISHED") {
        this.handleLeaveRoom(client);
      }
    }
    const club = await this.resolveEffectiveClub(requestedClubId);
    const freshProfile = await this.store.getPlayer(client.userId);
    if (this.clients.get(client.userId) !== client || this.enqueueGen.get(client.userId) !== myGen || client.socket.readyState !== 1) {
      return;
    }
    if (!freshProfile) {
      this.send(client.socket, { type: "ERROR", code: "ACCOUNT_INACTIVE", message: "Account unavailable." });
      return;
    }
    client.profile = freshProfile;

    if (freshProfile.playerLevel < club.unlockLevel) {
      this.send(client.socket, {
        type: "ERROR",
        code: "CLUB_LEVEL_LOCKED",
        clubId: club.id,
        currentLevel: freshProfile.playerLevel,
        requiredLevel: club.unlockLevel,
        currentCoins: freshProfile.coins,
        requiredCoins: club.entryCoins,
        message: `${club.name} unlocks at Level ${club.unlockLevel}.`,
      });
      return;
    }
    if (freshProfile.coins < club.entryCoins) {
      this.send(client.socket, {
        type: "ERROR",
        code: "INSUFFICIENT_COINS",
        clubId: club.id,
        currentLevel: freshProfile.playerLevel,
        requiredLevel: club.unlockLevel,
        currentCoins: freshProfile.coins,
        requiredCoins: club.entryCoins,
        message: `Requires ${club.entryCoins} coins to enter ${club.name}.`,
      });
      return;
    }

    const key = `${club.id}:${mode}:${playerCount}`;
    const list = (this.queues.get(key) ?? []).filter((t) => t.client.userId !== client.userId);

    const ticket: QueueTicket = {
      client,
      mode,
      playerCount,
      clubId: club.id,
      allowBotFallback,
      enqueuedAtMs: Date.now(),
    };
    list.push(ticket);
    this.queues.set(key, list);

    this.send(client.socket, {
      type: "QUEUE_JOINED",
      clubId: club.id,
      entryCoins: club.entryCoins,
      prizeCoins: club.prizeCoins,
      turnTimeoutMs: this.isTestEnv ? undefined : Math.max(10_000, Math.min(90_000, club.turnTimerSec * 1000)),
      mode,
      playerCount,
      position: list.length,
    });
    this.liveEventSink?.({ kind: "telemetry" });

    if (list.length >= playerCount) {
      const matched = list.splice(0, playerCount);
      if (list.length === 0) this.queues.delete(key);
      for (const t of matched) {
        if (t.fallbackTimer) clearTimeout(t.fallbackTimer);
      }
      await this.launchMatchedRoom(mode, playerCount, club.id, matched.map((t) => t.client));
      return;
    }

    if (allowBotFallback) {
      ticket.fallbackTimer = setTimeout(() => {
        const curList = this.queues.get(key);
        if (!curList) return;
        const idx = curList.indexOf(ticket);
        if (idx === -1) return;
        const humans = curList.splice(0, Math.min(curList.length, playerCount));
        if (curList.length === 0) this.queues.delete(key);
        for (const h of humans) {
          if (h.fallbackTimer) clearTimeout(h.fallbackTimer);
        }
        void this.launchMatchedRoom(mode, playerCount, club.id, humans.map((h) => h.client));
      }, this.botFallbackDelayMs);
    }
  }

  private async launchMatchedRoom(
    mode: ModeWire,
    playerCount: 2 | 4,
    clubId: string,
    humans: ConnectedClient[]
  ) {
    if (humans.length === 0) return;
    const club = await this.resolveEffectiveClub(clubId);
    const roomId = crypto.randomUUID();
    const escrowRef = `${roomId}_1`;

    // Atomic club entry escrow with full rollback if any participant fails debit!
    const debited: Array<{ client: ConnectedClient; entryCoins: number }> = [];
    for (const c of humans) {
      const debit = await this.store.debitMatchEntry(c.userId, club.id, escrowRef, club);
      if (!debit.ok) {
        for (const prev of debited) {
          await this.store.refundMatchEntry(prev.client.userId, prev.entryCoins, escrowRef);
          this.send(prev.client.socket, {
            type: "ERROR",
            code: "MATCH_CANCELLED_REFUNDED",
            message: "Opponent could not cover club stake. Your entry coins were refunded.",
          });
        }
        const freshFailed = await this.store.getPlayer(c.userId);
        if (freshFailed) c.profile = freshFailed;
        this.send(c.socket, {
          type: "ERROR",
          code: debit.code,
          clubId: club.id,
          currentLevel: freshFailed?.playerLevel ?? c.profile.playerLevel,
          requiredLevel: club.unlockLevel,
          currentCoins: freshFailed?.coins ?? c.profile.coins,
          requiredCoins: club.entryCoins,
          message: debit.message,
        });
        return;
      }
      c.profile = debit.snapshot;
      debited.push({ client: c, entryCoins: debit.entryCoins });
    }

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
        avatarUrl: c.profile.avatarUrl,
        isBot: false,
        connected: true,
        pocketsCount: 0,
        queenCovered: false,
      };
      c.roomId = roomId;
      this.userActiveRoom.set(c.userId, roomId);
    }
    this.fillEmptySeatsWithBots(seats, playerCount, humans[0]?.profile.eloRating ?? 1200);

    const initState = this.createFairFirstTurnMatch(mode, playerCount, undefined);
    const room: CarromRoom = {
      id: roomId,
      roomCode: null,
      clubId: club.id,
      entryCoins: club.entryCoins,
      prizeCoins: club.prizeCoins,
      turnTimeoutMs: this.isTestEnv ? undefined : Math.max(10_000, Math.min(90_000, club.turnTimerSec * 1000)),
      mode,
      playerCount,
      hostUserId: humans[0].userId,
      status: "ACTIVE",
      matchSeq: 1,
      matchSeed: crypto.randomBytes(8).toString("hex"),
      lastBreakerSeat: initState.activeSeat,
      seats,
      state: initState,
      rematchVotes: new Set(),
      createdAtMs: Date.now(),
      consecutiveTimeouts: new Map(),
      disconnectTimers: new Map(),
    };

    this.rooms.set(roomId, room);
    this.startMatchWithIntroCountdown(room);
  }

  private createFairFirstTurnMatch(
    mode: ModeWire,
    playerCount: 2 | 3 | 4,
    prevBreakerSeat: number | undefined
  ): CarromMatchState {
    const state = createStandardMatch(modeFromWire(mode), playerCount);
    const firstSeat =
      typeof prevBreakerSeat === "number" && prevBreakerSeat >= 0 && prevBreakerSeat < playerCount
        ? (prevBreakerSeat + 1) % playerCount
        : crypto.randomInt(0, playerCount);
    state.activeSeat = firstSeat;
    const striker = state.pieces[state.pieces.length - 1];
    if (striker && striker.kind === PieceKind.Striker) {
      const pos = getStrikerBaselinePosition(firstSeat, playerCount, 0n);
      striker.x = pos.x;
      striker.y = pos.y;
      striker.pocketed = false;
    }
    return state;
  }

  private fillEmptySeatsWithBots(
    seats: Array<SeatSlot | null>,
    playerCount: 2 | 3 | 4,
    anchorElo: number
  ) {
    if (playerCount === 3) return;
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

  private async createPrivateRoom(client: ConnectedClient, mode: ModeWire, playerCount: 2 | 3 | 4) {
    if (this.adminStore) {
      const cfg = await this.adminStore.getConfig();
      if (cfg.appControl.maintenanceMode) {
        this.send(client.socket, {
          type: "ERROR",
          code: "MAINTENANCE_MODE",
          message: cfg.appControl.maintenanceMessage || "Servers are under maintenance.",
        });
        return;
      }
      if (!cfg.playModes.onlinePrivateRoom) {
        this.send(client.socket, { type: "ERROR", code: "MODE_DISABLED", message: "Private rooms are temporarily disabled." });
        return;
      }
    }
    this.removeFromQueues(client.userId);
    // Detach cleanly from any previous room & enforce max 1 WAITING room per host (anti-leak DoS)
    if (client.roomId) {
      this.handleLeaveRoom(client);
    }
    for (const existing of this.rooms.values()) {
      if (existing.status === "WAITING" && existing.hostUserId === client.userId) {
        this.destroyRoom(existing);
      }
    }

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
      avatarUrl: client.profile.avatarUrl,
      isBot: false,
      connected: true,
      pocketsCount: 0,
      queenCovered: false,
    };

    const room: CarromRoom = {
      id: roomId,
      roomCode,
      clubId: null,
      entryCoins: 0,
      prizeCoins: 0,
      mode,
      playerCount,
      hostUserId: client.userId,
      status: "WAITING",
      matchSeq: 1,
      matchSeed: crypto.randomBytes(8).toString("hex"),
      seats,
      state: null,
      rematchVotes: new Set(),
      createdAtMs: Date.now(),
      consecutiveTimeouts: new Map(),
      disconnectTimers: new Map(),
    };

    this.rooms.set(roomId, room);
    this.codeToRoomId.set(roomCode, roomId);
    client.roomId = roomId;
    this.userActiveRoom.set(client.userId, roomId);

    this.send(client.socket, this.buildWaitingRoomPayload(room, "ROOM_CREATED"));
    this.liveEventSink?.({ kind: "telemetry" });
  }

  private async joinPrivateRoom(client: ConnectedClient, roomCode: string) {
    if (this.adminStore) {
      const cfg = await this.adminStore.getConfig();
      if (cfg.appControl.maintenanceMode) {
        this.send(client.socket, {
          type: "ERROR",
          code: "MAINTENANCE_MODE",
          message: cfg.appControl.maintenanceMessage || "Servers are under maintenance.",
        });
        return;
      }
      if (!cfg.playModes.onlinePrivateRoom) {
        this.send(client.socket, { type: "ERROR", code: "MODE_DISABLED", message: "Private rooms are temporarily disabled." });
        return;
      }
    }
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
      if (client.roomId && client.roomId !== roomId) {
        this.handleLeaveRoom(client);
      }
      room.seats[openIndex] = {
        seat: openIndex,
        team: getTeamForSeat(openIndex, room.playerCount),
        userId: client.userId,
        displayName: client.profile.displayName,
        eloRating: client.profile.eloRating,
        equippedStrikerId: client.profile.equippedStrikerId,
        avatarUrl: client.profile.avatarUrl,
        isBot: false,
        connected: true,
        pocketsCount: 0,
        queenCovered: false,
      };
    } else if (client.roomId && client.roomId !== roomId) {
      this.handleLeaveRoom(client);
    }

    client.roomId = roomId;
    this.userActiveRoom.set(client.userId, roomId);
    this.broadcastRoom(room, this.buildWaitingRoomPayload(room, "ROOM_UPDATED"));

    if (room.seats.every((s) => s !== null)) {
      room.status = "ACTIVE";
      room.state = this.createFairFirstTurnMatch(room.mode, room.playerCount, room.lastBreakerSeat);
      room.lastBreakerSeat = room.state.activeSeat;
      for (const s of room.seats) {
        if (s && !s.isBot) this.userActiveRoom.set(s.userId, room.id);
      }
      this.startMatchWithIntroCountdown(room);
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

    this.broadcastRoom(room, this.buildWaitingRoomPayload(room, "ROOM_UPDATED"));
  }

  /**
   * Authoritative Host drag-and-drop / swap for 4-player (2v2) waiting rooms.
   * Swaps any two seats (occupied <-> occupied or occupied <-> open), preserving hostUserId.
   */
  private swapWaitingSeats(client: ConnectedClient, fromSeat: number, toSeat: number) {
    if (!client.roomId) {
      this.send(client.socket, { type: "ERROR", code: "NO_ACTIVE_ROOM", message: "Not in a room." });
      return;
    }
    const room = this.rooms.get(client.roomId);
    if (!room) {
      this.send(client.socket, { type: "ERROR", code: "ROOM_EXPIRED", message: "Room is closed or expired." });
      return;
    }
    if (room.status !== "WAITING") {
      this.send(client.socket, { type: "ERROR", code: "ROOM_UNAVAILABLE", message: "Match has already started." });
      return;
    }
    if (room.hostUserId !== client.userId) {
      this.send(client.socket, { type: "ERROR", code: "NOT_HOST", message: "Only the room host can arrange teams." });
      return;
    }
    if (room.playerCount !== 4) {
      this.send(client.socket, {
        type: "ERROR",
        code: "INVALID_OPERATION",
        message: "Team rearrangement is only available on 4-player tables.",
      });
      return;
    }
    if (fromSeat < 0 || fromSeat >= 4 || toSeat < 0 || toSeat >= 4 || fromSeat === toSeat) return;

    const slotA = room.seats[fromSeat];
    const slotB = room.seats[toSeat];
    if (!slotA && !slotB) return;

    room.seats[fromSeat] = slotB;
    room.seats[toSeat] = slotA;
    if (slotA) {
      slotA.seat = toSeat;
      slotA.team = getTeamForSeat(toSeat, room.playerCount);
    }
    if (slotB) {
      slotB.seat = fromSeat;
      slotB.team = getTeamForSeat(fromSeat, room.playerCount);
    }

    this.broadcastRoom(room, this.buildWaitingRoomPayload(room, "ROOM_UPDATED"));
  }

  private buildWaitingRoomPayload(room: CarromRoom, type: "ROOM_CREATED" | "ROOM_UPDATED") {
    return {
      type,
      roomId: room.id,
      roomCode: room.roomCode,
      mode: room.mode,
      playerCount: room.playerCount,
      hostUserId: room.hostUserId,
      seats: this.serializeSeats(room),
    };
  }

  private async startPrivateRoom(client: ConnectedClient, fillBots: boolean) {
    if (this.adminStore) {
      const cfg = await this.adminStore.getConfig();
      if (cfg.appControl.maintenanceMode) {
        this.send(client.socket, {
          type: "ERROR",
          code: "MAINTENANCE_MODE",
          message: cfg.appControl.maintenanceMessage || "Servers are under maintenance.",
        });
        return;
      }
    }
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room || room.status !== "WAITING") return;
    if (room.hostUserId !== client.userId) {
      this.send(client.socket, { type: "ERROR", code: "NOT_HOST", message: "Only the room host can start." });
      return;
    }
    if (room.playerCount === 3 && fillBots) {
      this.send(client.socket, {
        type: "ERROR",
        code: "NO_BOTS_IN_3P",
        message: "3-Player private tables require 3 real friends (no bots).",
      });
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
    room.state = this.createFairFirstTurnMatch(room.mode, room.playerCount, room.lastBreakerSeat);
    room.lastBreakerSeat = room.state.activeSeat;
    for (const s of room.seats) {
      if (s && !s.isBot) this.userActiveRoom.set(s.userId, room.id);
    }
    this.startMatchWithIntroCountdown(room);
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
            connected: s.connected,
          }
        : { seat: idx, team: getTeamForSeat(idx, room.playerCount), open: true }
    );
  }

  /**
   * Starts Turn 1 only after the client's faded 3-2-1 stopwatch countdown (+ 0.95s VS lock + RTT jitter):
   * the human turn clock gets the full intro as grace and a breaking bot never shoots during the countdown.
   */
  private startMatchWithIntroCountdown(room: CarromRoom) {
    const turnGraceMs = this.isTestEnv ? 0 : this.matchIntroCountdownMs + 1400;
    const botIntroMs = this.isTestEnv ? 0 : this.matchIntroCountdownMs + 1100;
    this.startTurnTimer(room, turnGraceMs);
    this.broadcastMatchStarted(room);
    this.scheduleBotTurnIfNeeded(room, 0, botIntroMs);
    this.liveEventSink?.({ kind: "telemetry" });
  }

  private broadcastMatchStarted(room: CarromRoom) {
    if (!room.state) return;
    this.broadcastRoom(room, {
      type: "MATCH_STARTED",
      roomId: room.id,
      roomCode: room.roomCode,
      clubId: room.clubId,
      entryCoins: room.entryCoins,
      prizeCoins: room.prizeCoins,
      mode: room.mode,
      playerCount: room.playerCount,
      hostUserId: room.hostUserId,
      firstTurnSeat: room.state.activeSeat,
      turnTimeoutSec: Math.round((room.turnTimeoutMs ?? this.turnTimeoutMs) / 1000),
      introCountdownMs: this.matchIntroCountdownMs,
      ...this.getTurnTimingFields(room),
      matchSeed: room.matchSeed,
      seats: this.serializeSeats(room),
      state: serializeState(room.state),
    });
  }

  private startTurnTimer(room: CarromRoom, extraRollMs = 0) {
    if (room.turnTimer) {
      clearTimeout(room.turnTimer);
      room.turnTimer = undefined;
    }
    room.turnDeadlineAtMs = undefined;
    if (room.status !== "ACTIVE" || !room.state) return;
    const activeSlot = room.seats[room.state.activeSeat];
    if (!activeSlot || activeSlot.isBot) return;

    const activeUserId = activeSlot.userId;
    const expectedTurn = room.state.turnNumber;
    const totalMs = (room.turnTimeoutMs ?? this.turnTimeoutMs) + Math.max(0, extraRollMs);
    room.turnDeadlineAtMs = Date.now() + totalMs;

    room.turnTimer = setTimeout(() => {
      void this.handleTurnTimeout(room, activeUserId, expectedTurn);
    }, totalMs);
  }

  private async handleTurnTimeout(room: CarromRoom, timedOutUserId: string, expectedTurn: number) {
    if (room.status !== "ACTIVE" || !room.state) return;
    if (room.state.turnNumber !== expectedTurn) return;
    const slot = room.seats[room.state.activeSeat];
    if (!slot || slot.userId !== timedOutUserId) return;

    this.clearBotTimers(room);
    if (room.turnTimer) {
      clearTimeout(room.turnTimer);
      room.turnTimer = undefined;
    }
    room.turnDeadlineAtMs = undefined;

    const count = (room.consecutiveTimeouts.get(timedOutUserId) ?? 0) + 1;
    room.consecutiveTimeouts.set(timedOutUserId, count);

    if (count >= 3) {
      this.broadcastRoom(
        room,
        {
          type: "OPPONENT_LEFT",
          roomId: room.id,
          userId: timedOutUserId,
          displayName: slot.displayName,
          reason: "TIMEOUT_FORFEIT",
        },
        timedOutUserId
      );
      await this.handleSeatEliminationOrForfeit(room, slot, room.state.shotCount < 2);
      return;
    }

    const timedOutSeat = slot.seat;
    advanceToNextActiveSeat(room.state);
    const nextSeat = room.state.activeSeat;
    room.state.turnNumber += 1;

    const striker = room.state.pieces[room.state.pieces.length - 1];
    if (striker && striker.kind === PieceKind.Striker) {
      const slide = findNearestValidStrikerSlide(room.state, nextSeat, 0n);
      const pos = getStrikerBaselinePosition(nextSeat, room.playerCount, slide);
      striker.x = pos.x;
      striker.y = pos.y;
      striker.pocketed = false;
    }

    this.startTurnTimer(room);

    this.broadcastRoom(room, {
      type: "TURN_TIMEOUT",
      roomId: room.id,
      timedOutSeat,
      timedOutUserId,
      timeoutsCount: count,
      nextSeat,
      ...this.getTurnTimingFields(room),
      state: serializeState(room.state),
    });

    this.scheduleBotTurnIfNeeded(room);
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
    if (
      room &&
      room.state &&
      typeof msg.clientShotSeq === "number" &&
      msg.clientShotSeq > 0
    ) {
      const replayKey = `${room.matchSeq}:${client.userId}:${msg.clientShotSeq}`;
      const cached = room.recentShotResults?.get(replayKey);
      if (cached) {
        this.send(client.socket, {
          ...cached,
          replayed: true,
          ...this.getTurnTimingFields(room),
        });
        return;
      }
    }
    if (!room || room.status !== "ACTIVE" || !room.state) {
      this.send(client.socket, {
        type: "ERROR",
        code: !room || room.status === "FINISHED" ? "ROOM_EXPIRED" : "ROOM_NOT_ACTIVE",
        message: "Match is no longer active.",
      });
      return;
    }

    const now = Date.now();
    if (now - client.lastShotAtMs < 200) {
      this.send(client.socket, {
        type: "ERROR",
        code: "SHOT_RATE_LIMIT",
        message: "Too many shots submitted.",
        ...(typeof msg.clientShotSeq === "number" ? { clientShotSeq: msg.clientShotSeq } : {}),
        ...this.getTurnTimingFields(room),
        state: serializeState(room.state),
      });
      return;
    }

    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot || slot.seat !== room.state.activeSeat) {
      this.send(client.socket, {
        type: "ERROR",
        code: "NOT_YOUR_TURN",
        message: "Wait for your turn.",
        ...(typeof msg.clientShotSeq === "number" ? { clientShotSeq: msg.clientShotSeq } : {}),
        ...this.getTurnTimingFields(room),
        state: serializeState(room.state),
      });
      return;
    }
    client.lastShotAtMs = now;

    await this.executeRoomShot(room, slot, {
      strikerSlideMicro: BigInt(msg.strikerSlideMicro),
      aimDirXMicro: BigInt(msg.aimDirXMicro),
      aimDirYMicro: BigInt(msg.aimDirYMicro),
      powerMicro: BigInt(msg.powerMicro),
      useBoricPowder: msg.useBoricPowder,
      usePowerShot: msg.usePowerShot,
      useProSight: msg.useProSight,
      clientShotSeq: msg.clientShotSeq,
      clientSentAtMs: msg.clientSentAtMs,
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
      clientShotSeq?: number;
      clientSentAtMs?: number;
    }
  ) {
    if (!room.state || room.status !== "ACTIVE") return;
    if (slot.seat !== room.state.activeSeat) return;

    const shotReceiveMs = Date.now();
    this.clearBotTimers(room);
    if (room.turnTimer) {
      clearTimeout(room.turnTimer);
      room.turnTimer = undefined;
    }
    room.turnDeadlineAtMs = undefined;

    let activeShot = shot;
    let outcome: ShotOutcome = executeShot(
      room.state,
      {
        seat: slot.seat,
        strikerSlideMicro: activeShot.strikerSlideMicro,
        aimDirXMicro: activeShot.aimDirXMicro,
        aimDirYMicro: activeShot.aimDirYMicro,
        powerMicro: activeShot.powerMicro,
        useBoricPowder: activeShot.useBoricPowder,
        usePowerShot: activeShot.usePowerShot,
        useProSight: activeShot.useProSight,
      },
      false
    );

    // If an AI bot's planned shot is ever rejected, immediately retry ONCE with a guaranteed-valid clamped slide toward center.
    if (!outcome.accepted && slot.isBot) {
      const safeSlide = findNearestValidStrikerSlide(room.state, slot.seat, 0n);
      const safePos = getStrikerBaselinePosition(slot.seat, room.playerCount, safeSlide);
      const dirX = safePos.x === 0n && safePos.y === 0n ? 0n : -safePos.x;
      const dirY = safePos.x === 0n && safePos.y === 0n ? 1_000_000n : -safePos.y;
      activeShot = {
        strikerSlideMicro: safeSlide,
        aimDirXMicro: dirX,
        aimDirYMicro: dirY,
        powerMicro: 620_000n,
      };
      outcome = executeShot(
        room.state,
        {
          seat: slot.seat,
          strikerSlideMicro: activeShot.strikerSlideMicro,
          aimDirXMicro: activeShot.aimDirXMicro,
          aimDirYMicro: activeShot.aimDirYMicro,
          powerMicro: activeShot.powerMicro,
        },
        false
      );
    }

    if (!outcome.accepted) {
      if (!slot.isBot) {
        console.warn(
          JSON.stringify({
            event: "carrom_shot_rejected",
            roomId: room.id,
            seat: slot.seat,
            activeSeat: room.state.activeSeat,
            turnNumber: room.state.turnNumber,
            rejectReason: outcome.rejectReason,
            clientShotSeq: activeShot.clientShotSeq,
          })
        );
        this.startTurnTimer(room);
        const c = this.clients.get(slot.userId);
        if (c) {
          this.send(c.socket, {
            type: "SHOT_REJECTED",
            rejectReason: outcome.rejectReason,
            ...(typeof activeShot.clientShotSeq === "number" ? { clientShotSeq: activeShot.clientShotSeq } : {}),
            ...this.getTurnTimingFields(room),
            state: serializeState(room.state),
          });
        }
      } else {
        // Hard safety net: never let a rejected bot shot freeze the room — pass turn cleanly to next seat.
        const nextSeat = (slot.seat + 1) % room.playerCount;
        room.state.activeSeat = nextSeat;
        room.state.turnNumber += 1;
        this.startTurnTimer(room);
        this.broadcastRoom(room, {
          type: "ROOM_STATE_SYNC",
          roomId: room.id,
          roomCode: room.roomCode,
          clubId: room.clubId,
          mode: room.mode,
          playerCount: room.playerCount,
          status: room.status,
          ...this.getTurnTimingFields(room),
          seats: this.serializeSeats(room),
          state: serializeState(room.state),
        });
        this.scheduleBotTurnIfNeeded(room);
      }
      return;
    }

    room.consecutiveTimeouts.set(slot.userId, 0);

    const pucksPocketed = outcome.pocketEvents.filter((e) => e.kind !== PieceKind.Striker).length;
    slot.pocketsCount += pucksPocketed;
    if (outcome.queenCoveredThisShot) slot.queenCovered = true;

    const rollMs =
      outcome.matchFinished || this.isTestEnv || outcome.substepsSimulated <= 0
        ? 0
        : Math.min(14_000, Math.ceil((outcome.substepsSimulated / 240) * 1000) + 1200);
    if (!outcome.matchFinished) {
      this.startTurnTimer(room, rollMs);
    }

    const shotResultPayload: Record<string, unknown> = {
      type: "SHOT_RESULT",
      roomId: room.id,
      seat: slot.seat,
      ...(typeof activeShot.clientShotSeq === "number" ? { clientShotSeq: activeShot.clientShotSeq } : {}),
      cmd: {
        strikerSlideMicro: Number(activeShot.strikerSlideMicro),
        aimDirXMicro: Number(activeShot.aimDirXMicro),
        aimDirYMicro: Number(activeShot.aimDirYMicro),
        powerMicro: Number(activeShot.powerMicro),
        useBoricPowder: Boolean(activeShot.useBoricPowder),
        usePowerShot: Boolean(activeShot.usePowerShot),
        useProSight: Boolean(activeShot.useProSight),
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
      ...this.getTurnTimingFields(room),
      state: serializeState(room.state),
    };

    if (!slot.isBot && typeof activeShot.clientShotSeq === "number" && activeShot.clientShotSeq > 0) {
      if (!room.recentShotResults) room.recentShotResults = new Map();
      const replayKey = `${room.matchSeq}:${slot.userId}:${activeShot.clientShotSeq}`;
      room.recentShotResults.set(replayKey, shotResultPayload);
      while (room.recentShotResults.size > 20) {
        const oldestKey = room.recentShotResults.keys().next().value;
        if (oldestKey === undefined) break;
        room.recentShotResults.delete(oldestKey);
      }
    }

    console.info(
      JSON.stringify({
        event: "carrom_shot_executed",
        roomId: room.id,
        matchSeq: room.matchSeq,
        matchSeed: room.matchSeed,
        playerId: slot.userId,
        isBot: slot.isBot,
        seat: slot.seat,
        turnNumber: room.state.turnNumber,
        shotCount: room.state.shotCount,
        clientShotSeq: activeShot.clientShotSeq ?? null,
        clientSentAtMs: activeShot.clientSentAtMs ?? null,
        serverReceiveMs: shotReceiveMs,
        execDurationMs: Date.now() - shotReceiveMs,
        substepsSimulated: outcome.substepsSimulated,
        pieceCollisions: outcome.pieceCollisions,
        wallBounces: outcome.wallBounces,
        strikerSlideMicro: Number(activeShot.strikerSlideMicro),
        aimDirXMicro: Number(activeShot.aimDirXMicro),
        aimDirYMicro: Number(activeShot.aimDirYMicro),
        powerMicro: Number(activeShot.powerMicro),
        pocketEvents: outcome.pocketEvents,
        strikerFouled: outcome.strikerFouled,
        extraTurnAwarded: outcome.extraTurnAwarded,
        nextSeat: outcome.nextSeat,
        stateHash: outcome.stateHash,
      })
    );

    this.broadcastRoom(room, shotResultPayload);
    this.liveEventSink?.({ kind: "telemetry" });

    if (outcome.matchFinished) {
      await this.finishRoom(room, outcome.winnerTeam, false);
    } else {
      this.scheduleBotTurnIfNeeded(room, outcome.substepsSimulated);
    }
  }

  private scheduleBotTurnIfNeeded(room: CarromRoom, lastShotSubsteps = 0, extraIntroMs = 0) {
    this.clearBotTimers(room);
    if (room.status !== "ACTIVE" || !room.state) return;
    const activeSlot = room.seats[room.state.activeSeat];
    if (!activeSlot || !activeSlot.isBot) return;

    const myBotSeq = room.botTurnSeq ?? 0;
    const expectedSeat = activeSlot.seat;
    const expectedTurn = room.state.turnNumber;
    const persona = activeSlot.botPersona;
    const thinkDelay =
      this.botFallbackDelayMs < 1000
        ? 120
        : persona
          ? Math.round(persona.thinkMinMs + Math.random() * Math.max(200, persona.thinkMaxMs - persona.thinkMinMs))
          : 1550;
    const rollDurationMs =
      this.botFallbackDelayMs < 1000 || lastShotSubsteps <= 0
        ? 0
        : Math.min(14_000, Math.ceil((lastShotSubsteps / 240) * 1000) + 650);
    const baseDelay = thinkDelay + rollDurationMs;
    const introMs = Math.max(0, extraIntroMs);
    const totalDelay = baseDelay + introMs;
    const tier = resolveBotTierFromElo(activeSlot.eloRating, 5);
    const startedAtMs = Date.now();

    void computeSmartBotShotAsync(room.state, tier).then((botShot) => {
      if (
        this.draining ||
        room.status !== "ACTIVE" ||
        !room.state ||
        room.state.activeSeat !== expectedSeat ||
        room.state.turnNumber !== expectedTurn ||
        (room.botTurnSeq ?? 0) !== myBotSeq
      ) {
        return;
      }

      const elapsedMs = Date.now() - startedAtMs;
      const delay = Math.max(20, totalDelay - elapsedMs);
      const aimAt = Math.max(20, introMs + Math.max(300, Math.round(baseDelay * 0.55)) - elapsedMs);

      if (this.botFallbackDelayMs >= 1000 && baseDelay > 900 && aimAt < delay - 120) {
        room.botAimTimer = setTimeout(() => {
          room.botAimTimer = undefined;
          if (
            room.status !== "ACTIVE" ||
            !room.state ||
            room.state.activeSeat !== expectedSeat ||
            room.state.turnNumber !== expectedTurn ||
            (room.botTurnSeq ?? 0) !== myBotSeq
          ) {
            return;
          }
          this.broadcastRoom(room, {
            type: "AIM_PREVIEW",
            seat: expectedSeat,
            strikerSlideMicro: Number(botShot.strikerSlideMicro),
            aimDirXMicro: Number(botShot.aimDirXMicro),
            aimDirYMicro: Number(botShot.aimDirYMicro),
            powerMicro: Number(botShot.powerMicro),
          });
        }, aimAt);
      }

      room.botTimer = setTimeout(() => {
        room.botTimer = undefined;
        if (
          room.status !== "ACTIVE" ||
          !room.state ||
          room.state.activeSeat !== expectedSeat ||
          room.state.turnNumber !== expectedTurn ||
          (room.botTurnSeq ?? 0) !== myBotSeq
        ) {
          return;
        }
        void this.executeRoomShot(room, activeSlot, {
          strikerSlideMicro: botShot.strikerSlideMicro,
          aimDirXMicro: botShot.aimDirXMicro,
          aimDirYMicro: botShot.aimDirYMicro,
          powerMicro: botShot.powerMicro,
        });
      }, delay);
    });
  }

  private handleAimPreview(client: ConnectedClient, msg: z.infer<typeof AimPreviewMsg>) {
    if (!client.roomId) return;
    const now = Date.now();
    if (now - client.lastAimPreviewAtMs < 80) return; // Silent 12.5 Hz cap — excess frames never error
    client.lastAimPreviewAtMs = now;

    const room = this.rooms.get(client.roomId);
    if (!room || room.status !== "ACTIVE" || !room.state) {
      this.send(client.socket, {
        type: "ERROR",
        code: !room || room.status === "FINISHED" ? "ROOM_EXPIRED" : "ROOM_NOT_ACTIVE",
        message: "Match is no longer active.",
      });
      return;
    }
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

  private async handleSocialChat(client: ConnectedClient, kind: "text" | "quick", rawBody: string) {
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

    if (this.adminStore) {
      const cfg = await this.adminStore.getConfig();
      const lower = rawBody.toLowerCase();
      if (cfg.moderation.blockedWords.some((w) => w && lower.includes(w.toLowerCase()))) {
        this.send(client.socket, { type: "ERROR", code: "CHAT_BLOCKED_WORD", message: "Message blocked by club safety filter." });
        return;
      }
    }

    client.chatTimestamps.push(now);
    this.broadcastRoom(room, {
      type: "SOCIAL_CHAT",
      roomId: room.id,
      seat: slot.seat,
      userId: client.userId,
      senderId: client.userId,
      displayName: client.profile.displayName,
      senderName: client.profile.displayName,
      kind,
      body: mod.sanitizedText,
      timestampMs: now,
    });
  }

  private async handleSocialAudio(client: ConnectedClient, clipId: string, caption: string) {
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

    // Verify approved clip ID & respect Admin Global Audio Mute + clip status!
    if (this.adminStore) {
      const cfg = await this.adminStore.getConfig();
      if (cfg.moderation.globalVoiceMute) {
        this.send(client.socket, { type: "ERROR", code: "AUDIO_KILL_SWITCH_ACTIVE", message: "Club voice clips are temporarily muted." });
        return;
      }
      const adminClip = cfg.moderation.voiceClips.find((c) => c.clipId === clipId);
      if (adminClip && adminClip.status !== "APPROVED") {
        this.send(client.socket, { type: "ERROR", code: "AUDIO_CLIP_NOT_APPROVED", message: "Voice clip is currently muted or pending approval." });
        return;
      }
    }
    const audioCheck = this.env
      ? await isAudioClipAllowedWithCore(this.env, clipId)
      : { allowed: DEFAULT_APPROVED_AUDIO_CLIPS.has(clipId), killSwitched: false };
    if (audioCheck.killSwitched) {
      this.send(client.socket, { type: "ERROR", code: "AUDIO_KILL_SWITCH_ACTIVE", message: "Club voice clips are temporarily muted." });
      return;
    }
    if (!audioCheck.allowed) {
      this.send(client.socket, { type: "ERROR", code: "AUDIO_CLIP_NOT_APPROVED", message: "Voice clip is not in the approved studio pack." });
      return;
    }

    // Moderate caption to close the chat-filter bypass vector!
    const mod = moderateMultiLangChat(caption, true);
    if (!mod.allowed) {
      this.send(client.socket, { type: "ERROR", code: mod.flaggedReasons[0] ?? "CAPTION_BLOCKED", message: "Voice caption blocked by safety filter." });
      return;
    }

    client.lastAudioAtMs = now;
    this.broadcastRoom(room, {
      type: "SOCIAL_AUDIO_MEME",
      roomId: room.id,
      seat: slot.seat,
      userId: client.userId,
      senderId: client.userId,
      displayName: client.profile.displayName,
      senderName: client.profile.displayName,
      clipId,
      caption: mod.sanitizedText.slice(0, 100),
      timestampMs: now,
    });
  }

  private async handleSocialGift(client: ConnectedClient, giftId: string, targetSeat: number) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room) return;
    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot) return;

    const gift = getTableGiftById(giftId);
    if (!gift) {
      this.send(client.socket, { type: "ERROR", code: "UNKNOWN_GIFT", message: "Gift not found in club catalog." });
      return;
    }

    const now = Date.now();
    client.giftTimestamps = client.giftTimestamps.filter((t) => now - t < 15_000);
    if (client.giftTimestamps.length >= 3) {
      this.send(client.socket, { type: "ERROR", code: "GIFT_RATE_LIMITED", message: "Max 3 table gifts per 15s." });
      return;
    }

    if (gift.coinCost > 0) {
      const txRef = `${room.id}_${now}_${client.userId}_${client.giftTimestamps.length}`;
      const paid = await this.store.debitTableGift(client.userId, gift.giftId, gift.coinCost, txRef);
      if (!paid) {
        this.send(client.socket, { type: "ERROR", code: "INSUFFICIENT_COINS", message: `Need ${gift.coinCost} coins to send ${gift.label}.` });
        return;
      }
    }

    client.giftTimestamps.push(now);
    this.broadcastRoom(room, {
      type: "SOCIAL_GIFT_THROW",
      roomId: room.id,
      seat: slot.seat,
      fromSeat: slot.seat,
      targetSeat,
      userId: client.userId,
      senderId: client.userId,
      displayName: client.profile.displayName,
      senderName: client.profile.displayName,
      giftId: gift.giftId,
      coinCost: gift.coinCost,
      timestampMs: now,
    });
  }

  private async handleSeatEliminationOrForfeit(
    room: CarromRoom,
    slot: SeatSlot,
    antiFarmSuppressed: boolean
  ) {
    if (room.status !== "ACTIVE" || !room.state) return;
    if (room.playerCount !== 3) {
      await this.finishRoom(room, 1 - slot.team, antiFarmSuppressed);
      return;
    }

    slot.eliminated = true;
    room.state.eliminatedMask |= 1 << (slot.seat & 3);
    const activeSurvivors = room.seats.filter((s): s is SeatSlot => s !== null && !s.eliminated);
    if (activeSurvivors.length <= 1) {
      await this.finishRoom(room, activeSurvivors[0]?.team ?? 0, antiFarmSuppressed);
      return;
    }

    this.clearBotTimers(room);
    if (room.state.activeSeat === slot.seat) {
      advanceToNextActiveSeat(room.state);
      room.state.turnNumber += 1;
      const striker = room.state.pieces[room.state.pieces.length - 1];
      if (striker && striker.kind === PieceKind.Striker) {
        const safeSlide = findNearestValidStrikerSlide(room.state, room.state.activeSeat, 0n);
        const pos = getStrikerBaselinePosition(room.state.activeSeat, room.playerCount, safeSlide);
        striker.x = pos.x;
        striker.y = pos.y;
        striker.pocketed = false;
      }
      this.startTurnTimer(room);
    }

    this.broadcastRoom(room, {
      type: "ROOM_STATE_SYNC",
      roomId: room.id,
      roomCode: room.roomCode,
      clubId: room.clubId,
      mode: room.mode,
      playerCount: room.playerCount,
      status: room.status,
      ...this.getTurnTimingFields(room),
      seats: this.serializeSeats(room),
      state: serializeState(room.state),
    });
  }

  private async handleForfeit(client: ConnectedClient) {
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room || room.status !== "ACTIVE" || !room.state) {
      this.send(client.socket, {
        type: "ERROR",
        code: !room || room.status === "FINISHED" ? "ROOM_EXPIRED" : "ROOM_NOT_ACTIVE",
        message: "Match is no longer active.",
      });
      return;
    }
    const slot = room.seats.find((s) => s?.userId === client.userId);
    if (!slot) return;

    const antiFarmSuppressed = room.state.shotCount < 2;
    if (room.playerCount === 3) {
      slot.connected = false;
      client.roomId = null;
      this.userActiveRoom.delete(client.userId);
      this.broadcastRoom(
        room,
        {
          type: "OPPONENT_LEFT",
          roomId: room.id,
          userId: client.userId,
          displayName: client.profile.displayName,
          reason: "FORFEIT",
        },
        client.userId
      );
      await this.handleSeatEliminationOrForfeit(room, slot, antiFarmSuppressed);
      return;
    }
    await this.finishRoom(room, 1 - slot.team, antiFarmSuppressed);
  }

  private async finishRoom(room: CarromRoom, winnerTeam: number, antiFarmSuppressed: boolean) {
    if (room.status === "FINISHED" || !room.state) return;
    room.status = "FINISHED";
    room.finishedAtMs = Date.now();
    this.clearRoomTimers(room);
    room.state.isFinished = true;
    room.state.winnerTeam = winnerTeam;

    for (const s of room.seats) {
      if (s && !s.isBot && this.userActiveRoom.get(s.userId) === room.id) {
        this.userActiveRoom.delete(s.userId);
      }
    }

    const matchId = crypto.randomUUID();
    const isRanked = !room.roomCode;
    let eventMult = 1;
    let adminXpRules: { online1v1Win?: number; online2v2Win?: number; onlineLoss?: number; xpPerLevel?: number } | undefined;
    let adminChestCfg: import("../../store/dataStore.js").ChestRuntimeOverride | undefined;
    if (this.adminStore) {
      const adminCfg = await this.adminStore.getConfig().catch(() => null);
      eventMult = Math.max(1, Math.min(5, Number(adminCfg?.appControl.eventCoinMultiplier ?? 1) || 1));
      adminXpRules = adminCfg?.xpRules;
      adminChestCfg = adminCfg?.rewards.winChests;
    }
    const basePrizeCoins =
      room.prizeCoins > 0 ? room.prizeCoins : room.playerCount === 4 ? 220 : 180;
    const effectivePrizeCoins =
      room.prizeCoins > 0 || eventMult > 1 ? Math.round(basePrizeCoins * eventMult) : undefined;
    let settlement: { perUser: Record<string, { eloDelta: number; coinsAwarded: number; xpAwarded: number }> } = {
      perUser: {},
    };
    try {
      settlement = await this.store.settleMatch({
        matchId,
        mode: room.mode,
        format: room.playerCount === 4 ? "2v2" : room.playerCount === 3 ? "3p" : "1v1",
        roomCode: room.roomCode ?? undefined,
        clubId: room.clubId ?? undefined,
        prizeCoins: effectivePrizeCoins,
        isRanked,
        xpRules: adminXpRules,
        chestConfig: adminChestCfg,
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
            finalScore:
              s.team === 0
                ? room.state!.team0Score
                : s.team === 1
                  ? room.state!.team1Score
                  : room.state!.team2Score,
            pocketsCount: s.pocketsCount,
            queenCovered: s.queenCovered,
          })),
      });
    } catch (err) {
      console.error(JSON.stringify({ event: "carrom_settle_match_failed", roomId: room.id, matchId, error: String(err) }));
    }

    const basePayload = {
      type: "MATCH_FINISHED",
      roomId: room.id,
      matchId,
      clubId: room.clubId,
      prizeCoins: room.prizeCoins,
      isRanked,
      winnerTeam,
      antiFarmSuppressed,
      finalStateHash: computeStateHash(room.state),
      team0Score: room.state.team0Score,
      team1Score: room.state.team1Score,
      team2Score: room.state.team2Score,
      settlement: settlement.perUser,
    };

    for (const slot of room.seats) {
      if (!slot || slot.isBot) continue;
      const client = this.clients.get(slot.userId);
      if (!client) continue;
      let updatedPlayer: PlayerSnapshot | null = null;
      try {
        updatedPlayer = await this.store.getPlayer(slot.userId);
      } catch {
        // Keep client online & finish emission resilient on transient DB blip
      }
      if (updatedPlayer) client.profile = updatedPlayer;
      const myRes = settlement.perUser[slot.userId];
      this.send(client.socket, {
        ...basePayload,
        eloDelta: myRes?.eloDelta ?? 0,
        coinsAwarded: myRes?.coinsAwarded ?? 0,
        xpAwarded: myRes?.xpAwarded ?? 0,
        player: updatedPlayer ?? client.profile,
      });
    }

    if (!antiFarmSuppressed && isRanked && this.env) {
      const winners = room.seats
        .filter((s): s is SeatSlot => s !== null && !s.isBot && s.team === winnerTeam)
        .map((s) => s.userId);
      const losers = room.seats
        .filter((s): s is SeatSlot => s !== null && !s.isBot && s.team !== winnerTeam)
        .map((s) => s.userId);
      void settleMatchWithCore(this.env, {
        gameId: "carrom_clash_021",
        matchId: `${room.id}:${room.matchSeq}`,
        winnerUserIds: winners,
        loserUserIds: losers,
        coinRewardPerWinner: room.prizeCoins > 0 ? room.prizeCoins : room.playerCount === 4 ? 220 : 180,
        is2v2: room.playerCount === 4,
      });
    }
    this.liveEventSink?.({ kind: "match", matchId });
    this.liveEventSink?.({ kind: "telemetry" });
  }

  private async handleRematch(client: ConnectedClient) {
    if (this.adminStore) {
      const cfg = await this.adminStore.getConfig();
      if (cfg.appControl.maintenanceMode) {
        this.send(client.socket, {
          type: "ERROR",
          code: "MAINTENANCE_MODE",
          message: cfg.appControl.maintenanceMessage || "Servers are under maintenance.",
        });
        return;
      }
    }
    if (!client.roomId) return;
    const room = this.rooms.get(client.roomId);
    if (!room || room.status !== "FINISHED" || room.rematchLock) return;
    room.rematchLock = true;
    try {
      const connectedHumans = room.seats.filter(
        (s): s is SeatSlot => s !== null && !s.isBot && s.connected
      );
      const hasBots = room.seats.some((s) => s !== null && s.isBot);

      if ((!hasBots && connectedHumans.length < 2) || (room.playerCount === 3 && connectedHumans.length < 3)) {
        this.send(client.socket, {
          type: "OPPONENT_LEFT",
          roomId: room.id,
          reason: "OPPONENT_UNAVAILABLE",
        });
        return;
      }

      // Immediate pre-vote coin & level validation on staked club tables so low-coin players never invite a rival
      if (!room.roomCode && room.clubId && room.entryCoins > 0) {
        const club = await this.resolveEffectiveClub(room.clubId);
        const freshProfile = await this.store.getPlayer(client.userId);
        if (!freshProfile) {
          this.send(client.socket, { type: "ERROR", code: "ACCOUNT_INACTIVE", message: "Account unavailable." });
          return;
        }
        client.profile = freshProfile;
        if (freshProfile.playerLevel < club.unlockLevel) {
          this.send(client.socket, {
            type: "ERROR",
            code: "CLUB_LEVEL_LOCKED",
            clubId: club.id,
            currentLevel: freshProfile.playerLevel,
            requiredLevel: club.unlockLevel,
            currentCoins: freshProfile.coins,
            requiredCoins: room.entryCoins,
            message: `${club.name} unlocks at Level ${club.unlockLevel}.`,
          });
          return;
        }
        if (freshProfile.coins < room.entryCoins) {
          this.send(client.socket, {
            type: "ERROR",
            code: "INSUFFICIENT_COINS",
            clubId: club.id,
            currentLevel: freshProfile.playerLevel,
            requiredLevel: club.unlockLevel,
            currentCoins: freshProfile.coins,
            requiredCoins: room.entryCoins,
            message: `Need ${room.entryCoins} coins for a ${club.name} rematch.`,
          });
          return;
        }
      }

      const wasEmpty = room.rematchVotes.size === 0;
      room.rematchVotes.add(client.userId);
      const humanIds = connectedHumans.map((s) => s.userId);

      this.broadcastRoom(room, {
        type: "REMATCH_STATUS",
        readyUserIds: [...room.rematchVotes],
        requiredCount: humanIds.length,
      });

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

        const nextSeq = room.matchSeq + 1;
        // Escrow stakes again if ranked club match
        if (!room.roomCode && room.clubId && room.entryCoins > 0) {
          const rematchClub = await this.resolveEffectiveClub(room.clubId);
          const escrowRef = `${room.id}_${nextSeq}`;
          const debited: Array<{ userId: string; entryCoins: number }> = [];
          for (const uid of humanIds) {
            const debit = await this.store.debitMatchEntry(uid, room.clubId, escrowRef, rematchClub);
            if (!debit.ok) {
              for (const prev of debited) {
                await this.store.refundMatchEntry(prev.userId, prev.entryCoins, escrowRef);
              }
              const failedClient = this.clients.get(uid);
              const failedFresh = await this.store.getPlayer(uid);
              if (failedClient && failedFresh) {
                failedClient.profile = failedFresh;
                const rematchClub = getClubStakeById(room.clubId);
                this.send(failedClient.socket, {
                  type: "ERROR",
                  code: "INSUFFICIENT_COINS",
                  clubId: room.clubId,
                  currentLevel: failedFresh.playerLevel,
                  requiredLevel: rematchClub.unlockLevel,
                  currentCoins: failedFresh.coins,
                  requiredCoins: room.entryCoins,
                  message: `Need ${room.entryCoins} coins for rematch.`,
                });
              }
              room.rematchVotes.clear();
              this.broadcastRoom(room, {
                type: "REMATCH_DECLINED",
                roomId: room.id,
                reason: "INSUFFICIENT_COINS",
              });
              return;
            }
            const c = this.clients.get(uid);
            if (c) c.profile = debit.snapshot;
            debited.push({ userId: uid, entryCoins: debit.entryCoins });
          }
        }

        // 2v2 zombie-seat fix: replace any disconnected human seat with a fresh bot!
        for (let i = 0; i < room.seats.length; i++) {
          const s = room.seats[i];
          if (s && !s.isBot && !s.connected) {
            room.seats[i] = null;
          }
        }
        this.fillEmptySeatsWithBots(room.seats, room.playerCount, client.profile.eloRating);

        room.rematchVotes.clear();
        room.matchSeq = nextSeq;
        room.status = "ACTIVE";
        room.finishedAtMs = undefined;
        room.matchSeed = crypto.randomBytes(8).toString("hex");
        room.consecutiveTimeouts.clear();
        room.recentShotResults?.clear();
        for (const s of room.seats) {
          if (s) {
            s.eliminated = false;
            s.pocketsCount = 0;
            s.queenCovered = false;
            if (!s.isBot) this.userActiveRoom.set(s.userId, room.id);
          }
        }
        room.state = this.createFairFirstTurnMatch(room.mode, room.playerCount, room.lastBreakerSeat);
        room.lastBreakerSeat = room.state.activeSeat;
        this.startMatchWithIntroCountdown(room);
      }
    } finally {
      room.rematchLock = false;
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

    if (this.userActiveRoom.get(client.userId) === room.id) {
      this.userActiveRoom.delete(client.userId);
    }
    const dt = room.disconnectTimers.get(client.userId);
    if (dt) {
      clearTimeout(dt);
      room.disconnectTimers.delete(client.userId);
    }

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

    if (room.status === "ACTIVE" && slot && room.state) {
      void this.handleSeatEliminationOrForfeit(room, slot, room.state.shotCount < 2);
      return;
    }

    if (room.status === "WAITING") {
      this.vacateWaitingSeat(room, client.userId);
      return;
    }

    const anyHumanConnected = room.seats.some((s) => s && !s.isBot && s.connected);
    if (!anyHumanConnected) {
      this.destroyRoom(room);
    }
  }

  private vacateWaitingSeat(room: CarromRoom, leavingUserId: string) {
    let vacated = false;
    for (let i = 0; i < room.seats.length; i++) {
      if (room.seats[i]?.userId === leavingUserId) {
        room.seats[i] = null;
        vacated = true;
      }
    }
    const connectedHost = room.seats.find((s) => s && !s.isBot && s.connected);
    const graceHost = room.seats.find((s) => s && !s.isBot && (s.connected || room.disconnectTimers.has(s.userId)));
    const remainingHost = connectedHost ?? graceHost;
    if (!remainingHost) {
      this.destroyRoom(room);
      return;
    }
    if (room.hostUserId === leavingUserId) {
      room.hostUserId = remainingHost.userId;
    }
    if (vacated) {
      this.broadcastRoom(room, this.buildWaitingRoomPayload(room, "ROOM_UPDATED"));
    }
  }

  private handleDisconnect(client: ConnectedClient) {
    this.removeFromQueues(client.userId);
    if (this.clients.get(client.userId) === client) {
      this.clients.delete(client.userId);
    }
    this.liveEventSink?.({ kind: "telemetry" });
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

    // Active match -> 30-second disconnect grace window so spotty mobile networks can REJOIN seamlessly!
    if (room.status === "ACTIVE" && slot && room.state) {
      this.userActiveRoom.set(client.userId, room.id);
      this.broadcastRoom(
        room,
        {
          type: "OPPONENT_RECONNECTING",
          roomId: room.id,
          seat: slot.seat,
          userId: client.userId,
          displayName: client.profile.displayName,
          graceSec: Math.max(1, Math.ceil(this.disconnectGraceMs / 1000)),
        },
        client.userId
      );

      const prevTimer = room.disconnectTimers.get(client.userId);
      if (prevTimer) clearTimeout(prevTimer);
      const graceTimer = setTimeout(() => {
        room.disconnectTimers.delete(client.userId);
        if (room.status !== "ACTIVE" || !room.state || slot.connected) return;
        this.userActiveRoom.delete(client.userId);
        this.broadcastRoom(
          room,
          {
            type: "OPPONENT_LEFT",
            roomId: room.id,
            userId: client.userId,
            displayName: client.profile.displayName,
            reason: "DISCONNECTED_TIMEOUT",
          },
          client.userId
        );
        void this.handleSeatEliminationOrForfeit(room, slot, room.state.shotCount < 2);
      }, this.disconnectGraceMs);
      room.disconnectTimers.set(client.userId, graceTimer);
      return;
    }

    if (room.status === "FINISHED" && slot) {
      this.userActiveRoom.set(client.userId, room.id);
      const prevTimer = room.disconnectTimers.get(client.userId);
      if (prevTimer) clearTimeout(prevTimer);
      const rematchGraceMs = Math.min(5000, this.disconnectGraceMs);
      const graceTimer = setTimeout(() => {
        room.disconnectTimers.delete(client.userId);
        if (this.userActiveRoom.get(client.userId) === room.id) {
          this.userActiveRoom.delete(client.userId);
        }
        if (slot.connected || room.status !== "FINISHED") return;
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
          this.destroyRoom(room);
        }
      }, rematchGraceMs);
      room.disconnectTimers.set(client.userId, graceTimer);
      return;
    }

    if (room.status === "WAITING" && slot) {
      // Hold waiting room seats across brief background/WhatsApp invite hops (120s default).
      this.userActiveRoom.set(client.userId, room.id);
      const prevTimer = room.disconnectTimers.get(client.userId);
      if (prevTimer) clearTimeout(prevTimer);
      const waitGrace = setTimeout(() => {
        room.disconnectTimers.delete(client.userId);
        if (this.userActiveRoom.get(client.userId) === room.id) {
          this.userActiveRoom.delete(client.userId);
        }
        if (slot.connected || room.status !== "WAITING") return;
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
        this.vacateWaitingSeat(room, client.userId);
      }, this.waitingDisconnectGraceMs);
      room.disconnectTimers.set(client.userId, waitGrace);
      return;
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
      this.destroyRoom(room);
    }
  }

  async drainAndClose(): Promise<void> {
    this.draining = true;
    clearInterval(this.reaperTimer);
    for (const q of this.queues.values()) {
      for (const t of q) {
        if (t.fallbackTimer) clearTimeout(t.fallbackTimer);
      }
    }
    this.queues.clear();

    for (const room of this.rooms.values()) {
      this.clearRoomTimers(room);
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
    this.userActiveRoom.clear();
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
