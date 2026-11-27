import crypto from "node:crypto";
import type { FastifyInstance } from "fastify";
import { z } from "zod";
import type { IInkClashStore } from "../../store/dataStore.js";
import { requireAuth } from "../auth/authRoutes.js";
import type { TokenService } from "../auth/tokenService.js";
import type { AuthoritativeDuelHub } from "../duel/duelGateway.js";
import type { LiveOpsConfigService } from "../liveops/liveopsStore.js";
import { moderateChatMessage, SAFE_QUICK_CHAT_PRESETS } from "./chatModeration.js";

export interface ChatMessageRecord {
  id: string;
  channel: string;
  userId: string;
  displayName: string;
  countryCode: string;
  equippedCharId: string;
  kind: "text" | "quick" | "room_invite";
  text: string;
  roomCode?: string;
  boardSize?: number;
  createdAt: string;
  deleted?: boolean;
}

export interface ChatReportRecord {
  id: string;
  messageId: string;
  reportedUserId: string;
  reportedDisplayName: string;
  messageText: string;
  reporterUserId: string;
  reason: string;
  status: "OPEN" | "RESOLVED_MUTED" | "DISMISSED";
  createdAt: string;
}

export class SocialChatService {
  private readonly messagesByChannel = new Map<string, ChatMessageRecord[]>();
  private readonly reports: ChatReportRecord[] = [];
  private readonly mutedUntilByUser = new Map<string, { untilMs: number; reason: string }>();
  private readonly blockedByUser = new Map<string, Set<string>>();
  private readonly lastSentMsByUser = new Map<string, number>();

  constructor() {
    this.seedWelcomeMessages();
  }

  private seedWelcomeMessages(): void {
    const now = new Date().toISOString();
    this.pushMessage({
      id: crypto.randomUUID(),
      channel: "global",
      userId: "00000000-0000-4000-a000-000000000001",
      displayName: "EmperorKaito",
      countryCode: "JP",
      equippedCharId: "char_20_grandmaster_sumi",
      kind: "quick",
      text: "Welcome to InkClash Global Arena! Drop a Room Code to race live!",
      createdAt: now,
    });
    this.pushMessage({
      id: crypto.randomUUID(),
      channel: "global",
      userId: "00000000-0000-4000-a000-000000000002",
      displayName: "VikramInk",
      countryCode: "IN",
      equippedCharId: "char_18_emperor_ryu",
      kind: "quick",
      text: "Who can beat my 5x5 Brain Speed record today?",
      createdAt: now,
    });
  }

  pushMessage(msg: ChatMessageRecord): void {
    const list = this.messagesByChannel.get(msg.channel) ?? [];
    list.push(msg);
    if (list.length > 200) list.splice(0, list.length - 200);
    this.messagesByChannel.set(msg.channel, list);
  }

  listMessages(channel: string, viewerUserId: string | undefined, limit = 30): ChatMessageRecord[] {
    const blocked = viewerUserId ? this.blockedByUser.get(viewerUserId) : undefined;
    const list = this.messagesByChannel.get(channel) ?? [];
    return list
      .filter((m) => !m.deleted && (!blocked || !blocked.has(m.userId)))
      .slice(-Math.min(50, Math.max(1, limit)));
  }

  isMuted(userId: string): { muted: boolean; untilIso?: string; reason?: string } {
    const rec = this.mutedUntilByUser.get(userId);
    if (!rec || rec.untilMs <= Date.now()) {
      if (rec) this.mutedUntilByUser.delete(userId);
      return { muted: false };
    }
    return { muted: true, untilIso: new Date(rec.untilMs).toISOString(), reason: rec.reason };
  }

  muteUser(userId: string, durationMinutes: number, reason: string): void {
    const untilMs = durationMinutes >= 999_999 ? Date.now() + 100 * 365 * 86_400_000 : Date.now() + durationMinutes * 60_000;
    this.mutedUntilByUser.set(userId, { untilMs, reason });
  }

  checkRateLimit(userId: string, minIntervalMs: number): boolean {
    const now = Date.now();
    const prev = this.lastSentMsByUser.get(userId) ?? 0;
    if (now - prev < minIntervalMs) return false;
    this.lastSentMsByUser.set(userId, now);
    return true;
  }

  blockUser(viewerUserId: string, targetUserId: string): void {
    let set = this.blockedByUser.get(viewerUserId);
    if (!set) {
      set = new Set<string>();
      this.blockedByUser.set(viewerUserId, set);
    }
    set.add(targetUserId);
  }

  createReport(reporterUserId: string, messageId: string, reason: string): ChatReportRecord | undefined {
    let target: ChatMessageRecord | undefined;
    for (const msgs of this.messagesByChannel.values()) {
      target = msgs.find((m) => m.id === messageId);
      if (target) break;
    }
    if (!target) return undefined;
    const rep: ChatReportRecord = {
      id: crypto.randomUUID(),
      messageId: target.id,
      reportedUserId: target.userId,
      reportedDisplayName: target.displayName,
      messageText: target.text,
      reporterUserId,
      reason: reason.trim().slice(0, 120),
      status: "OPEN",
      createdAt: new Date().toISOString(),
    };
    this.reports.unshift(rep);
    if (this.reports.length > 500) this.reports.length = 500;
    return rep;
  }

  listReports(status?: "OPEN" | "RESOLVED_MUTED" | "DISMISSED"): ChatReportRecord[] {
    if (!status) return [...this.reports];
    return this.reports.filter((r) => r.status === status);
  }

  moderateReport(reportId: string, action: "mute_1h" | "mute_24h" | "perm_mute" | "dismiss", deleteMessage: boolean): ChatReportRecord | undefined {
    const rep = this.reports.find((r) => r.id === reportId);
    if (!rep) return undefined;
    if (deleteMessage) {
      for (const msgs of this.messagesByChannel.values()) {
        const msg = msgs.find((m) => m.id === rep.messageId);
        if (msg) msg.deleted = true;
      }
    }
    if (action === "dismiss") {
      rep.status = "DISMISSED";
    } else {
      const mins = action === "mute_1h" ? 60 : action === "mute_24h" ? 1440 : 999_999;
      this.muteUser(rep.reportedUserId, mins, `Admin moderated report ${rep.id}`);
      rep.status = "RESOLVED_MUTED";
    }
    return rep;
  }

  getOpenReportCount(): number {
    return this.reports.filter((r) => r.status === "OPEN").length;
  }
}

const PostMessageSchema = z
  .object({
    channel: z.string().regex(/^(global|duel-invites|country:[A-Z]{2}|room:INK-[A-Z2-9]{4})$/),
    kind: z.enum(["text", "quick", "room_invite"]).default("text"),
    text: z.string().min(1).max(160).optional(),
    roomCode: z.string().regex(/^INK-[A-Z2-9]{4}$/).optional(),
    isUnder13SafeChat: z.boolean().default(false),
  })
  .strict();

const ReportSchema = z
  .object({
    messageId: z.string().uuid(),
    reason: z.string().min(3).max(120),
  })
  .strict();

const BlockSchema = z
  .object({
    targetUserId: z.string().uuid(),
  })
  .strict();

export function registerChatRoutes(
  app: FastifyInstance,
  store: IInkClashStore,
  tokens: TokenService,
  hub: AuthoritativeDuelHub,
  liveOps: LiveOpsConfigService,
  chat: SocialChatService,
): void {
  app.get("/v1/chat/presets", async (_req, reply) => {
    return reply.code(200).send({
      enabled: liveOps.getConfig().chat.enabled,
      presets: SAFE_QUICK_CHAT_PRESETS,
    });
  });

  app.get("/v1/chat/messages", async (req, reply) => {
    const cfg = liveOps.getConfig().chat;
    const query = req.query as { channel?: string; limit?: string };
    const channel = (query.channel || "global").trim();
    if (!/^(global|duel-invites|country:[A-Z]{2}|room:INK-[A-Z2-9]{4})$/.test(channel)) {
      return reply.code(400).send({ statusCode: 400, code: "INVALID_CHANNEL", message: "Unsupported chat channel.", requestId: req.id });
    }
    const limit = Math.min(50, Math.max(1, Number(query.limit || 30) || 30));
    let viewerId: string | undefined;
    const authHeader = req.headers.authorization;
    if (authHeader?.startsWith("Bearer ")) {
      try {
        viewerId = (await tokens.verifyAccessToken(authHeader.slice(7).trim())).sub;
      } catch {
        // Optional viewer auth for blocklist filtering
      }
    }
    return reply.code(200).send({
      enabled: cfg.enabled,
      channel,
      items: chat.listMessages(channel, viewerId, limit),
    });
  });

  app.post("/v1/chat/messages", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;

    const cfg = liveOps.getConfig().chat;
    if (!cfg.enabled) {
      return reply.code(503).send({
        statusCode: 503,
        code: "CHAT_DISABLED",
        message: "Global chat is temporarily paused by InkClash moderators.",
        requestId: req.id,
      });
    }

    const mute = chat.isMuted(claims.sub);
    if (mute.muted) {
      return reply.code(403).send({
        statusCode: 403,
        code: "USER_MUTED",
        message: `Your chat access is muted until ${mute.untilIso}.`,
        requestId: req.id,
      });
    }

    const parsed = PostMessageSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Invalid chat message payload.", requestId: req.id });
    }

    const user = await store.getUser(claims.sub);
    if (!user) {
      return reply.code(404).send({ statusCode: 404, code: "USER_NOT_FOUND", message: "Player not found.", requestId: req.id });
    }

    // Apple/Google Under-13 UGC safety: restrict minors strictly to preset Quick-Chat or Room Invites
    if (parsed.data.isUnder13SafeChat && parsed.data.kind === "text") {
      return reply.code(403).send({
        statusCode: 403,
        code: "SAFE_CHAT_QUICK_ONLY",
        message: "Safe Chat Mode allows preset quick messages and live room invites only.",
        requestId: req.id,
      });
    }

    if (!chat.checkRateLimit(claims.sub, cfg.rateLimitMs)) {
      return reply.code(429).send({ statusCode: 429, code: "CHAT_RATE_LIMITED", message: "Please wait a moment before sending another message.", requestId: req.id });
    }

    let finalText = "";
    let roomCode: string | undefined;
    let boardSize: number | undefined;

    if (parsed.data.kind === "room_invite") {
      if (!parsed.data.roomCode) {
        return reply.code(400).send({ statusCode: 400, code: "MISSING_ROOM_CODE", message: "Room invite requires an active live roomCode.", requestId: req.id });
      }
      const liveRoom = hub.getRoomByCode(parsed.data.roomCode);
      if (!liveRoom || liveRoom.status !== "WAITING") {
        return reply.code(409).send({
          statusCode: 409,
          code: "ROOM_NOT_WAITING",
          message: `Room ${parsed.data.roomCode} is not currently waiting for a challenger. Create a fresh live room first!`,
          requestId: req.id,
        });
      }
      roomCode = liveRoom.roomCode;
      boardSize = liveRoom.boardSize;
      finalText = `LIVE ${boardSize}x${boardSize} RACE! Tap to join Room ${roomCode} — First to Solve Wins!`;
    } else {
      const mod = moderateChatMessage(parsed.data.text ?? "", cfg.profanityFilterStrict);
      if (!mod.allowed) {
        return reply.code(400).send({
          statusCode: 400,
          code: mod.flaggedReason ?? "MESSAGE_BLOCKED",
          message: "Message blocked by InkClash community safety filter.",
          requestId: req.id,
        });
      }
      finalText = mod.sanitizedText;
    }

    const msg: ChatMessageRecord = {
      id: crypto.randomUUID(),
      channel: parsed.data.channel,
      userId: user.id,
      displayName: user.displayName,
      countryCode: user.countryCode,
      equippedCharId: user.equippedCharId,
      kind: parsed.data.kind,
      text: finalText,
      roomCode,
      boardSize,
      createdAt: new Date().toISOString(),
    };
    chat.pushMessage(msg);
    hub.broadcastGlobalChat(msg);
    return reply.code(201).send({ message: msg });
  });

  app.post("/v1/chat/report", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;
    const parsed = ReportSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Valid messageId and reason required.", requestId: req.id });
    }
    const report = chat.createReport(claims.sub, parsed.data.messageId, parsed.data.reason);
    if (!report) {
      return reply.code(404).send({ statusCode: 404, code: "MESSAGE_NOT_FOUND", message: "Chat message not found.", requestId: req.id });
    }
    await store.recordAudit(claims.sub, "CHAT_REPORT_FILED", "chat_message", report.messageId, { reportId: report.id });
    return reply.code(201).send({ reported: true, reportId: report.id });
  });

  app.post("/v1/chat/block", async (req, reply) => {
    const claims = await requireAuth(req, reply, tokens, store);
    if (!claims) return;
    const parsed = BlockSchema.safeParse(req.body ?? {});
    if (!parsed.success) {
      return reply.code(400).send({ statusCode: 400, code: "VALIDATION_ERROR", message: "Valid targetUserId required.", requestId: req.id });
    }
    chat.blockUser(claims.sub, parsed.data.targetUserId);
    return reply.code(200).send({ blocked: true, targetUserId: parsed.data.targetUserId });
  });
}
