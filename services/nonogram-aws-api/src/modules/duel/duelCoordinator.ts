import crypto from "node:crypto";
import { Redis } from "ioredis";

export interface SharedPlayerMeta {
  userId: string;
  displayName: string;
  charId: string;
  eloBefore: number;
  nodeId: string;
}

export interface SharedRoomRecord {
  roomId: string;
  roomCode?: string;
  mode: "ranked_5" | "ranked_10" | "friend_room";
  boardSize: number;
  puzzleSeed: string;
  hostNodeId: string;
  status: "WAITING" | "LIVE" | "FINISHED";
  createdAtMs: number;
  startedAtMs?: number;
  finishedAtMs?: number;
  winnerUserId?: string;
  host: SharedPlayerMeta;
  guest?: SharedPlayerMeta;
}

export interface RankedQueueEntry {
  userId: string;
  displayName: string;
  charId: string;
  elo: number;
  joinedAt: number;
  nodeId: string;
}

export type CoordinatorEvent =
  | {
      type: "MATCH_FOUND";
      originNodeId: string;
      room: SharedRoomRecord;
      opponentType: "live_human";
    }
  | {
      type: "RIVAL_UPDATE";
      originNodeId: string;
      roomId: string;
      rivalUserId: string;
      progressPct: number;
      score: number;
      mistakes: number;
      crossClears: number;
      miniGridBitmask: string;
      inkSplashAttack: boolean;
    }
  | {
      type: "EMOTE";
      originNodeId: string;
      roomId: string;
      fromUserId: string;
      emoteId: "GG" | "FAST" | "WOW" | "SPLASH";
      atUtc: string;
    }
  | {
      type: "RIVAL_DISCONNECTED";
      originNodeId: string;
      roomId: string;
      rivalUserId: string;
    }
  | {
      type: "MATCH_RESULT";
      originNodeId: string;
      roomId: string;
      roomCode: string;
      winnerUserId: string;
      finishedAtMs: number;
      elapsedMs: number;
      winnerStats?: {
        userId: string;
        score: number;
        mistakes: number;
        crossClears: number;
        progressPct: number;
      };
    };

export type ClaimGuestResult =
  | { ok: true; room: SharedRoomRecord; alreadySeated: boolean }
  | { ok: false; code: "ROOM_NOT_FOUND" | "ROOM_FULL" };

export interface IDuelCoordinator {
  readonly mode: "memory" | "redis";
  readonly nodeId: string;
  registerPrivateRoom(record: SharedRoomRecord, ttlSec?: number): Promise<boolean>;
  registerLiveRoom(record: SharedRoomRecord, ttlSec?: number): Promise<void>;
  updateWaitingRoom(roomId: string, hostUserId: string, boardSize: number, puzzleSeed: string): Promise<boolean>;
  getRoomByCode(code: string): Promise<SharedRoomRecord | undefined>;
  getRoomById(roomId: string): Promise<SharedRoomRecord | undefined>;
  claimRoomGuestSeat(code: string, guest: SharedPlayerMeta, startedAtMs: number): Promise<ClaimGuestResult>;
  tryClaimMatchFinish(roomId: string, winnerUserId: string, finishedAtMs: number): Promise<boolean>;
  enqueueOrMatchRanked(
    boardSize: 5 | 10,
    entry: RankedQueueEntry,
    nowMs: number,
  ): Promise<{ matched: true; rival: RankedQueueEntry } | { matched: false }>;
  leaveRankedQueue(userId: string): Promise<void>;
  subscribeNode(handler: (evt: CoordinatorEvent) => void): Promise<void>;
  subscribeRoom(roomId: string, handler: (evt: CoordinatorEvent) => void): Promise<void>;
  unsubscribeRoom(roomId: string): Promise<void>;
  publishToNode(targetNodeId: string, evt: CoordinatorEvent): Promise<void>;
  publishRoomEvent(roomId: string, evt: CoordinatorEvent): Promise<void>;
  deleteRoom(roomId: string, roomCode?: string): Promise<void>;
  close(): Promise<void>;
}

/** Minimal Redis command subset required by RedisDuelCoordinator (supports real ioredis & deterministic multi-node tests). */
export interface IRedisCommandClient {
  get(key: string): Promise<string | null>;
  set(key: string, value: string, secondsToken: "EX", seconds: number): Promise<string | null>;
  set(key: string, value: string, secondsToken: "EX", seconds: number, nxToken: "NX"): Promise<string | null>;
  del(...keys: string[]): Promise<number>;
  zrem(key: string, ...members: string[]): Promise<number>;
  hdel(key: string, ...fields: string[]): Promise<number>;
  publish(channel: string, message: string): Promise<number>;
  eval(script: string, numkeys: number, ...args: Array<string | number>): Promise<unknown>;
  quit(): Promise<string>;
}

export interface IRedisSubClient {
  subscribe(channel: string): Promise<unknown>;
  unsubscribe(channel: string): Promise<unknown>;
  on(event: "message", listener: (channel: string, message: string) => void): unknown;
  quit(): Promise<string>;
}

export const ROOM_TTL_SECONDS = 1800;
export const QUEUE_STALE_MS = 120_000;

export function allowedEloDiffForWait(waitSec: number): number {
  return Math.min(1200, 140 + Math.floor(Math.max(0, waitSec) / 2) * 80);
}

/**
 * Single-node in-memory coordinator (zero external dependencies).
 * Default when `REDIS_URL` is not set (local dev & unit tests).
 */
export class InMemoryDuelCoordinator implements IDuelCoordinator {
  readonly mode = "memory" as const;
  readonly nodeId: string;

  private readonly roomsById = new Map<string, SharedRoomRecord>();
  private readonly roomIdByCode = new Map<string, string>();
  private readonly queues = new Map<5 | 10, Map<string, RankedQueueEntry>>([
    [5, new Map()],
    [10, new Map()],
  ]);
  private nodeHandler?: (evt: CoordinatorEvent) => void;
  private readonly roomHandlers = new Map<string, (evt: CoordinatorEvent) => void>();

  constructor(nodeId?: string) {
    this.nodeId = nodeId ?? `node-mem-${crypto.randomBytes(4).toString("hex")}`;
  }

  async registerPrivateRoom(record: SharedRoomRecord): Promise<boolean> {
    if (!record.roomCode) return false;
    const normCode = record.roomCode.trim().toUpperCase();
    if (this.roomIdByCode.has(normCode)) return false;
    const copy: SharedRoomRecord = structuredClone(record);
    copy.roomCode = normCode;
    this.roomsById.set(copy.roomId, copy);
    this.roomIdByCode.set(normCode, copy.roomId);
    return true;
  }

  async registerLiveRoom(record: SharedRoomRecord): Promise<void> {
    const copy: SharedRoomRecord = structuredClone(record);
    this.roomsById.set(copy.roomId, copy);
    if (copy.roomCode) {
      this.roomIdByCode.set(copy.roomCode.trim().toUpperCase(), copy.roomId);
    }
  }

  async updateWaitingRoom(roomId: string, hostUserId: string, boardSize: number, puzzleSeed: string): Promise<boolean> {
    const room = this.roomsById.get(roomId);
    if (!room || room.status !== "WAITING" || room.host.userId !== hostUserId) return false;
    room.boardSize = boardSize;
    room.puzzleSeed = puzzleSeed;
    return true;
  }

  async getRoomByCode(code: string): Promise<SharedRoomRecord | undefined> {
    const id = this.roomIdByCode.get(code.trim().toUpperCase());
    if (!id) return undefined;
    const rec = this.roomsById.get(id);
    return rec ? structuredClone(rec) : undefined;
  }

  async getRoomById(roomId: string): Promise<SharedRoomRecord | undefined> {
    const rec = this.roomsById.get(roomId);
    return rec ? structuredClone(rec) : undefined;
  }

  async claimRoomGuestSeat(code: string, guest: SharedPlayerMeta, startedAtMs: number): Promise<ClaimGuestResult> {
    const id = this.roomIdByCode.get(code.trim().toUpperCase());
    const room = id ? this.roomsById.get(id) : undefined;
    if (!room) return { ok: false, code: "ROOM_NOT_FOUND" };

    if (room.host.userId === guest.userId || room.guest?.userId === guest.userId) {
      return { ok: true, room: structuredClone(room), alreadySeated: true };
    }
    if (room.status !== "WAITING" || room.guest) {
      return { ok: false, code: "ROOM_FULL" };
    }

    room.guest = { ...guest };
    room.status = "LIVE";
    room.startedAtMs = startedAtMs;
    return { ok: true, room: structuredClone(room), alreadySeated: false };
  }

  async tryClaimMatchFinish(roomId: string, winnerUserId: string, finishedAtMs: number): Promise<boolean> {
    const room = this.roomsById.get(roomId);
    if (!room) return true; // Local ghost/unregistered fallback
    if (room.status === "FINISHED" || room.winnerUserId) return false;
    room.status = "FINISHED";
    room.winnerUserId = winnerUserId;
    room.finishedAtMs = finishedAtMs;
    return true;
  }

  async enqueueOrMatchRanked(
    boardSize: 5 | 10,
    entry: RankedQueueEntry,
    nowMs: number,
  ): Promise<{ matched: true; rival: RankedQueueEntry } | { matched: false }> {
    await this.leaveRankedQueue(entry.userId);
    const q = this.queues.get(boardSize)!;

    let best: RankedQueueEntry | undefined;
    let bestDiff = Number.MAX_SAFE_INTEGER;
    for (const [uid, cand] of q.entries()) {
      if (nowMs - cand.joinedAt > QUEUE_STALE_MS) {
        q.delete(uid);
        continue;
      }
      if (uid === entry.userId) continue;
      const waitSec = (nowMs - cand.joinedAt) / 1000;
      const diff = Math.abs(cand.elo - entry.elo);
      if (diff <= allowedEloDiffForWait(waitSec) && diff < bestDiff) {
        bestDiff = diff;
        best = cand;
      }
    }

    if (best) {
      q.delete(best.userId);
      return { matched: true, rival: { ...best } };
    }

    q.set(entry.userId, { ...entry });
    return { matched: false };
  }

  async leaveRankedQueue(userId: string): Promise<void> {
    for (const q of this.queues.values()) {
      q.delete(userId);
    }
  }

  async subscribeNode(handler: (evt: CoordinatorEvent) => void): Promise<void> {
    this.nodeHandler = handler;
  }

  async subscribeRoom(roomId: string, handler: (evt: CoordinatorEvent) => void): Promise<void> {
    this.roomHandlers.set(roomId, handler);
  }

  async unsubscribeRoom(roomId: string): Promise<void> {
    this.roomHandlers.delete(roomId);
  }

  async publishToNode(targetNodeId: string, evt: CoordinatorEvent): Promise<void> {
    if (targetNodeId === this.nodeId && this.nodeHandler) {
      this.nodeHandler(evt);
    }
  }

  async publishRoomEvent(roomId: string, evt: CoordinatorEvent): Promise<void> {
    const handler = this.roomHandlers.get(roomId);
    if (handler) handler(evt);
  }

  async deleteRoom(roomId: string, roomCode?: string): Promise<void> {
    const rec = this.roomsById.get(roomId);
    const code = roomCode ?? rec?.roomCode;
    if (code) this.roomIdByCode.delete(code.trim().toUpperCase());
    this.roomsById.delete(roomId);
    this.roomHandlers.delete(roomId);
  }

  async close(): Promise<void> {
    this.roomsById.clear();
    this.roomIdByCode.clear();
    this.roomHandlers.clear();
    for (const q of this.queues.values()) q.clear();
  }
}

// Atomic Lua scripts for multi-task ECS Fargate Redis/Valkey coordination (zero double-match / zero race)
const LUA_ENQUEUE_OR_MATCH = `
local zkey = KEYS[1]
local hkey = KEYS[2]
local userId = ARGV[1]
local elo = tonumber(ARGV[2])
local nowMs = tonumber(ARGV[3])
local entryJson = ARGV[4]
local maxStaleMs = tonumber(ARGV[5])

redis.call('ZREM', zkey, userId)
redis.call('HDEL', hkey, userId)

local candidates = redis.call('ZRANGEBYSCORE', zkey, elo - 1200, elo + 1200)
local bestId = nil
local bestRaw = nil
local bestDiff = 999999

for _, candId in ipairs(candidates) do
  if candId ~= userId then
    local raw = redis.call('HGET', hkey, candId)
    if not raw then
      redis.call('ZREM', zkey, candId)
    else
      local ok, cand = pcall(cjson.decode, raw)
      if not ok or not cand or (nowMs - (tonumber(cand.joinedAt) or 0)) > maxStaleMs then
        redis.call('ZREM', zkey, candId)
        redis.call('HDEL', hkey, candId)
      else
        local waitSec = math.max(0, (nowMs - tonumber(cand.joinedAt)) / 1000)
        local allowed = math.min(1200, 140 + math.floor(waitSec / 2) * 80)
        local diff = math.abs((tonumber(cand.elo) or elo) - elo)
        if diff <= allowed and diff < bestDiff then
          bestDiff = diff
          bestId = candId
          bestRaw = raw
        end
      end
    end
  end
end

if bestId ~= nil then
  redis.call('ZREM', zkey, bestId)
  redis.call('HDEL', hkey, bestId)
  return bestRaw
end

redis.call('ZADD', zkey, elo, userId)
redis.call('HSET', hkey, userId, entryJson)
redis.call('EXPIRE', zkey, 600)
redis.call('EXPIRE', hkey, 600)
return nil
`;

const LUA_CLAIM_ROOM_GUEST = `
local codeKey = KEYS[1]
local roomPrefix = ARGV[1]
local guestJson = ARGV[2]
local guestUserId = ARGV[3]
local startedAtMs = tonumber(ARGV[4])
local ttlSec = tonumber(ARGV[5])

local roomId = redis.call('GET', codeKey)
if not roomId then
  return 'ERR:ROOM_NOT_FOUND'
end

local roomKey = roomPrefix .. roomId
local roomRaw = redis.call('GET', roomKey)
if not roomRaw then
  return 'ERR:ROOM_NOT_FOUND'
end

local room = cjson.decode(roomRaw)
if room.host and room.host ~= cjson.null and room.host.userId == guestUserId then
  return 'OK:ALREADY:' .. roomRaw
end
if room.guest and room.guest ~= cjson.null and room.guest.userId == guestUserId then
  return 'OK:ALREADY:' .. roomRaw
end
if room.status ~= 'WAITING' or (room.guest ~= nil and room.guest ~= cjson.null) then
  return 'ERR:ROOM_FULL'
end

room.guest = cjson.decode(guestJson)
room.status = 'LIVE'
room.startedAtMs = startedAtMs
local updated = cjson.encode(room)
redis.call('SET', roomKey, updated, 'EX', ttlSec)
return 'OK:JOINED:' .. updated
`;

const LUA_UPDATE_WAITING_ROOM = `
local roomKey = KEYS[1]
local hostUserId = ARGV[1]
local boardSize = tonumber(ARGV[2])
local puzzleSeed = ARGV[3]
local ttlSec = tonumber(ARGV[4])

local roomRaw = redis.call('GET', roomKey)
if not roomRaw then
  return 0
end

local room = cjson.decode(roomRaw)
if room.status ~= 'WAITING' or not room.host or room.host == cjson.null or room.host.userId ~= hostUserId then
  return 0
end

room.boardSize = boardSize
room.puzzleSeed = puzzleSeed
redis.call('SET', roomKey, cjson.encode(room), 'EX', ttlSec)
return 1
`;

const LUA_CLAIM_MATCH_FINISH = `
local roomKey = KEYS[1]
local winnerUserId = ARGV[1]
local finishedAtMs = tonumber(ARGV[2])
local ttlSec = tonumber(ARGV[3])

local roomRaw = redis.call('GET', roomKey)
if not roomRaw then
  return 0
end

local room = cjson.decode(roomRaw)
if room.status == 'FINISHED' or (room.winnerUserId ~= nil and room.winnerUserId ~= cjson.null) then
  return 0
end

room.status = 'FINISHED'
room.winnerUserId = winnerUserId
room.finishedAtMs = finishedAtMs
redis.call('SET', roomKey, cjson.encode(room), 'EX', ttlSec)
return 1
`;

/**
 * Multi-Node ECS Fargate Distributed Duel Coordinator backed by ElastiCache Valkey / Redis.
 * Enables seamless cross-task `INK-XXXX` friend room discovery, atomic ZSET+Lua ELO matchmaking,
 * and sub-10ms Redis Pub/Sub relay (`MATCH_FOUND`, `RIVAL_UPDATE`, `EMOTE`, `RIVAL_DISCONNECTED`, `MATCH_RESULT`).
 */
export class RedisDuelCoordinator implements IDuelCoordinator {
  readonly mode = "redis" as const;
  readonly nodeId: string;

  private readonly pub: IRedisCommandClient;
  private readonly sub: IRedisSubClient;
  private readonly keyPrefix: string;
  private nodeHandler?: (evt: CoordinatorEvent) => void;
  private readonly roomHandlers = new Map<string, (evt: CoordinatorEvent) => void>();
  private closed = false;

  constructor(
    redisUrlOrClients: string | { pub: IRedisCommandClient; sub: IRedisSubClient },
    options?: { nodeId?: string; keyPrefix?: string },
  ) {
    this.nodeId = options?.nodeId ?? `node-${crypto.randomBytes(6).toString("hex")}`;
    this.keyPrefix = options?.keyPrefix ?? "inkclash:";

    if (typeof redisUrlOrClients === "string") {
      const pubClient = new Redis(redisUrlOrClients, {
        maxRetriesPerRequest: 2,
        enableReadyCheck: true,
      });
      const subClient = new Redis(redisUrlOrClients, {
        maxRetriesPerRequest: null,
        enableReadyCheck: true,
      });
      // Prevent unhandled EventEmitter 'error' crashes during transient Valkey failovers
      pubClient.on("error", () => {});
      subClient.on("error", () => {});
      this.pub = pubClient;
      this.sub = subClient;
    } else {
      this.pub = redisUrlOrClients.pub;
      this.sub = redisUrlOrClients.sub;
    }

    this.sub.on("message", (channel: string, message: string) => {
      if (this.closed) return;
      let parsed: CoordinatorEvent;
      try {
        parsed = JSON.parse(message) as CoordinatorEvent;
      } catch {
        return;
      }

      const nodeChannel = this.nodeChannel(this.nodeId);
      if (channel === nodeChannel) {
        this.nodeHandler?.(parsed);
        return;
      }

      const roomPrefix = `${this.keyPrefix}room:`;
      if (channel.startsWith(roomPrefix)) {
        const roomId = channel.slice(roomPrefix.length);
        this.roomHandlers.get(roomId)?.(parsed);
      }
    });
  }

  private roomCodeKey(code: string): string {
    return `${this.keyPrefix}room_code:${code.trim().toUpperCase()}`;
  }

  private roomDataKey(roomId: string): string {
    return `${this.keyPrefix}room_data:${roomId}`;
  }

  private roomChannel(roomId: string): string {
    return `${this.keyPrefix}room:${roomId}`;
  }

  private nodeChannel(nodeId: string): string {
    return `${this.keyPrefix}node:${nodeId}`;
  }

  private queueZsetKey(boardSize: 5 | 10): string {
    return `${this.keyPrefix}queue:ranked_${boardSize}`;
  }

  private queueMetaKey(boardSize: 5 | 10): string {
    return `${this.keyPrefix}queue_meta:ranked_${boardSize}`;
  }

  async registerPrivateRoom(record: SharedRoomRecord, ttlSec = ROOM_TTL_SECONDS): Promise<boolean> {
    if (!record.roomCode) return false;
    const normCode = record.roomCode.trim().toUpperCase();
    const copy: SharedRoomRecord = { ...record, roomCode: normCode };

    // Write room_data BEFORE claiming room_code NX so concurrent joiners on other ECS tasks never observe a dangling room_code
    await this.pub.set(this.roomDataKey(copy.roomId), JSON.stringify(copy), "EX", ttlSec);
    const claimed = await this.pub.set(this.roomCodeKey(normCode), copy.roomId, "EX", ttlSec, "NX");
    if (claimed !== "OK") {
      await this.pub.del(this.roomDataKey(copy.roomId)).catch(() => {});
      return false;
    }
    return true;
  }

  async registerLiveRoom(record: SharedRoomRecord, ttlSec = ROOM_TTL_SECONDS): Promise<void> {
    await this.pub.set(this.roomDataKey(record.roomId), JSON.stringify(record), "EX", ttlSec);
    if (record.roomCode) {
      await this.pub.set(this.roomCodeKey(record.roomCode), record.roomId, "EX", ttlSec);
    }
  }

  async updateWaitingRoom(roomId: string, hostUserId: string, boardSize: number, puzzleSeed: string): Promise<boolean> {
    const updated = await this.pub.eval(
      LUA_UPDATE_WAITING_ROOM,
      1,
      this.roomDataKey(roomId),
      hostUserId,
      boardSize,
      puzzleSeed,
      ROOM_TTL_SECONDS,
    );
    return Number(updated) === 1;
  }

  async getRoomByCode(code: string): Promise<SharedRoomRecord | undefined> {
    const roomId = await this.pub.get(this.roomCodeKey(code));
    if (!roomId) return undefined;
    return this.getRoomById(roomId);
  }

  async getRoomById(roomId: string): Promise<SharedRoomRecord | undefined> {
    const raw = await this.pub.get(this.roomDataKey(roomId));
    if (!raw) return undefined;
    try {
      return JSON.parse(raw) as SharedRoomRecord;
    } catch {
      return undefined;
    }
  }

  async claimRoomGuestSeat(code: string, guest: SharedPlayerMeta, startedAtMs: number): Promise<ClaimGuestResult> {
    const rawRes = await this.pub.eval(
      LUA_CLAIM_ROOM_GUEST,
      1,
      this.roomCodeKey(code),
      `${this.keyPrefix}room_data:`,
      JSON.stringify(guest),
      guest.userId,
      startedAtMs,
      ROOM_TTL_SECONDS,
    );

    const res = String(rawRes ?? "ERR:ROOM_NOT_FOUND");
    if (res === "ERR:ROOM_NOT_FOUND") return { ok: false, code: "ROOM_NOT_FOUND" };
    if (res === "ERR:ROOM_FULL") return { ok: false, code: "ROOM_FULL" };
    if (res.startsWith("OK:ALREADY:")) {
      return { ok: true, room: JSON.parse(res.slice("OK:ALREADY:".length)) as SharedRoomRecord, alreadySeated: true };
    }
    if (res.startsWith("OK:JOINED:")) {
      return { ok: true, room: JSON.parse(res.slice("OK:JOINED:".length)) as SharedRoomRecord, alreadySeated: false };
    }
    return { ok: false, code: "ROOM_NOT_FOUND" };
  }

  async tryClaimMatchFinish(roomId: string, winnerUserId: string, finishedAtMs: number): Promise<boolean> {
    const claimed = await this.pub.eval(
      LUA_CLAIM_MATCH_FINISH,
      1,
      this.roomDataKey(roomId),
      winnerUserId,
      finishedAtMs,
      300,
    );
    return Number(claimed) === 1;
  }

  async enqueueOrMatchRanked(
    boardSize: 5 | 10,
    entry: RankedQueueEntry,
    nowMs: number,
  ): Promise<{ matched: true; rival: RankedQueueEntry } | { matched: false }> {
    // Ensure user isn't lingering in the other board-size queue
    const otherSize: 5 | 10 = boardSize === 5 ? 10 : 5;
    await Promise.all([
      this.pub.zrem(this.queueZsetKey(otherSize), entry.userId),
      this.pub.hdel(this.queueMetaKey(otherSize), entry.userId),
    ]);

    const res = await this.pub.eval(
      LUA_ENQUEUE_OR_MATCH,
      2,
      this.queueZsetKey(boardSize),
      this.queueMetaKey(boardSize),
      entry.userId,
      entry.elo,
      nowMs,
      JSON.stringify(entry),
      QUEUE_STALE_MS,
    );

    if (typeof res === "string" && res.length > 0) {
      return { matched: true, rival: JSON.parse(res) as RankedQueueEntry };
    }
    return { matched: false };
  }

  async leaveRankedQueue(userId: string): Promise<void> {
    await Promise.all([
      this.pub.zrem(this.queueZsetKey(5), userId),
      this.pub.hdel(this.queueMetaKey(5), userId),
      this.pub.zrem(this.queueZsetKey(10), userId),
      this.pub.hdel(this.queueMetaKey(10), userId),
    ]);
  }

  async subscribeNode(handler: (evt: CoordinatorEvent) => void): Promise<void> {
    this.nodeHandler = handler;
    await this.sub.subscribe(this.nodeChannel(this.nodeId));
  }

  async subscribeRoom(roomId: string, handler: (evt: CoordinatorEvent) => void): Promise<void> {
    const alreadySubscribed = this.roomHandlers.has(roomId);
    this.roomHandlers.set(roomId, handler);
    if (!alreadySubscribed) {
      await this.sub.subscribe(this.roomChannel(roomId));
    }
  }

  async unsubscribeRoom(roomId: string): Promise<void> {
    if (!this.roomHandlers.has(roomId)) return;
    this.roomHandlers.delete(roomId);
    await this.sub.unsubscribe(this.roomChannel(roomId)).catch(() => {});
  }

  async publishToNode(targetNodeId: string, evt: CoordinatorEvent): Promise<void> {
    await this.pub.publish(this.nodeChannel(targetNodeId), JSON.stringify(evt));
  }

  async publishRoomEvent(roomId: string, evt: CoordinatorEvent): Promise<void> {
    await this.pub.publish(this.roomChannel(roomId), JSON.stringify(evt));
  }

  async deleteRoom(roomId: string, roomCode?: string): Promise<void> {
    const keys = [this.roomDataKey(roomId)];
    if (roomCode) keys.push(this.roomCodeKey(roomCode));
    await this.pub.del(...keys).catch(() => {});
    await this.unsubscribeRoom(roomId);
  }

  async close(): Promise<void> {
    if (this.closed) return;
    this.closed = true;
    this.roomHandlers.clear();
    await Promise.all([this.sub.quit().catch(() => {}), this.pub.quit().catch(() => {})]);
  }
}

export function createDuelCoordinator(redisUrl?: string, nodeId?: string): IDuelCoordinator {
  if (redisUrl && redisUrl.trim().length > 0) {
    return new RedisDuelCoordinator(redisUrl, { nodeId });
  }
  return new InMemoryDuelCoordinator(nodeId);
}
