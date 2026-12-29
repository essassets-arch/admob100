import type { FastifyInstance } from "fastify";
import type { WebSocket } from "ws";
import type { AuthoritativeCarromHub } from "../carrom/carromGateway.js";
import {
  ADMIN_SESSION_COOKIE,
  AdminTokenService,
  parseCookieHeader,
  type CarromAdminClaims,
} from "./adminSecurity.js";
import type { CarromAdminStore } from "./adminStore.js";

export type AdminLiveTopic =
  | "telemetry"
  | "match"
  | "player"
  | "moderation"
  | "maintenance"
  | "push"
  | "config"
  | "audit";

interface AdminWsClient {
  socket: WebSocket;
  claims: CarromAdminClaims;
  connectedAtMs: number;
}

const MAX_ADMIN_SOCKETS = 50;
const TELEMETRY_THROTTLE_MS = 350;

export class AdminLiveBroker {
  private readonly clients = new Set<AdminWsClient>();
  private telemetryTimer: NodeJS.Timeout | null = null;
  private lastTelemetrySentMs = 0;

  constructor(
    private readonly adminStore: CarromAdminStore,
    private readonly hub: AuthoritativeCarromHub
  ) {}

  getConnectedAdminCount(): number {
    return this.clients.size;
  }

  private send(socket: WebSocket, payload: Record<string, unknown>): void {
    if (socket.readyState !== 1) return;
    try {
      socket.send(JSON.stringify(payload));
    } catch {
      // ignore closed socket race
    }
  }

  private buildTelemetryPayload() {
    return {
      stats: this.hub.getStats(),
      breakdown: this.hub.getTelemetryBreakdown(),
      clubCounts: this.hub.getClubLiveCounts(),
      rooms: this.hub.getLiveRoomsSnapshot(),
      onlineUserIds: this.hub.getConnectedUserIds(),
    };
  }

  publish(topic: AdminLiveTopic, payload: Record<string, unknown> = {}): void {
    if (this.clients.size === 0) return;
    const msg = {
      type: "ADMIN_EVENT",
      topic,
      ts: new Date().toISOString(),
      ...payload,
    };
    for (const c of [...this.clients]) {
      if (c.socket.readyState !== 1) {
        this.clients.delete(c);
        continue;
      }
      this.send(c.socket, msg);
    }
  }

  /**
   * Coalesces high-frequency live room/shot/queue telemetry to at most 1 push per 350ms
   * so the Admin Console updates in < 0.4s without flooding browsers during active games.
   */
  scheduleTelemetryBroadcast(): void {
    if (this.clients.size === 0) return;
    const now = Date.now();
    const elapsed = now - this.lastTelemetrySentMs;
    if (elapsed >= TELEMETRY_THROTTLE_MS && !this.telemetryTimer) {
      this.lastTelemetrySentMs = now;
      this.publish("telemetry", { telemetry: this.buildTelemetryPayload() });
      return;
    }
    if (this.telemetryTimer) return;
    const delay = Math.max(40, TELEMETRY_THROTTLE_MS - elapsed);
    this.telemetryTimer = setTimeout(() => {
      this.telemetryTimer = null;
      this.lastTelemetrySentMs = Date.now();
      this.publish("telemetry", { telemetry: this.buildTelemetryPayload() });
    }, delay);
    this.telemetryTimer.unref();
  }

  async publishAttentionAndMaintenanceSnapshot(): Promise<void> {
    if (this.clients.size === 0) return;
    const cfg = await this.adminStore.getConfig().catch(() => null);
    if (!cfg) return;
    const openChatReports = cfg.moderation.chatReports.filter((r) => r.status === "OPEN").length;
    const pendingVoiceClips = cfg.moderation.voiceClips.filter(
      (v) => v.status === "PENDING_APPROVAL"
    ).length;
    this.publish("moderation", {
      attention: { openChatReports, pendingVoiceClips },
      maintenanceMode: cfg.appControl.maintenanceMode,
    });
  }

  handleAuditEvent(action: string, entityType: string, entityId?: string | null): void {
    this.publish("audit", { action, entityType, entityId: entityId ?? null });

    if (entityType === "app_control") {
      void this.adminStore
        .getConfig()
        .then((cfg) => {
          this.publish("maintenance", {
            enabled: cfg.appControl.maintenanceMode,
            message: cfg.appControl.maintenanceMessage,
            updatedAt: cfg.updatedAt,
          });
          this.publish("config", { section: "app_control" });
        })
        .catch(() => undefined);
      return;
    }

    if (entityType === "push_campaign") {
      this.publish("push", { action, entityId: entityId ?? null });
      return;
    }

    if (
      entityType === "ban" ||
      entityType === "chat_report" ||
      entityType === "voice_clip" ||
      entityType === "chat_filter"
    ) {
      void this.publishAttentionAndMaintenanceSnapshot();
      if (entityType === "ban") {
        this.publish("player", { action });
      }
      return;
    }

    if (entityType === "wallet" || entityType === "player" || entityType === "cosmetic") {
      this.publish("player", { action, entityType, entityId: entityId ?? null });
      return;
    }

    if (entityType === "live_room") {
      this.scheduleTelemetryBroadcast();
      this.publish("match", { action, roomId: entityId ?? null });
      return;
    }

    if (
      entityType === "clubs_rules" ||
      entityType === "matchmaking" ||
      entityType === "armory" ||
      entityType === "trick_shot" ||
      entityType === "rewards" ||
      entityType === "ads" ||
      entityType === "ads_control" ||
      entityType === "admin_team"
    ) {
      this.publish("config", { section: entityType, action });
    }
  }

  registerWsRoute(app: FastifyInstance, adminTokens: AdminTokenService): void {
    app.get("/v1/ws/admin", { websocket: true }, async (socket, req) => {
      const cookies = parseCookieHeader(req.headers.cookie);
      const cookieTok = cookies[ADMIN_SESSION_COOKIE];
      const authHeader = req.headers.authorization;
      const bearerTok = authHeader?.startsWith("Bearer ") ? authHeader.slice(7).trim() : "";
      const queryTok =
        typeof (req.query as Record<string, unknown> | undefined)?.token === "string"
          ? String((req.query as Record<string, unknown>).token).trim()
          : "";

      const token = cookieTok || bearerTok || queryTok;
      if (!token) {
        socket.close(4001, "Admin authentication required");
        return;
      }

      const claims = await adminTokens.verifyToken(token);
      if (!claims) {
        socket.close(4001, "Invalid or expired admin session");
        return;
      }

      if (this.clients.size >= MAX_ADMIN_SOCKETS) {
        socket.close(4008, "Too many active admin console connections");
        return;
      }

      const client: AdminWsClient = {
        socket,
        claims,
        connectedAtMs: Date.now(),
      };
      this.clients.add(client);

      const cfg = await this.adminStore.getConfig().catch(() => null);
      const openChatReports = cfg
        ? cfg.moderation.chatReports.filter((r) => r.status === "OPEN").length
        : 0;
      const pendingVoiceClips = cfg
        ? cfg.moderation.voiceClips.filter((v) => v.status === "PENDING_APPROVAL").length
        : 0;

      this.send(socket, {
        type: "ADMIN_WELCOME",
        ts: new Date().toISOString(),
        admin: {
          id: claims.sub,
          email: claims.email,
          displayName: claims.displayName,
          role: claims.role,
        },
        maintenanceMode: Boolean(cfg?.appControl.maintenanceMode),
        maintenanceMessage: cfg?.appControl.maintenanceMessage ?? "",
        attention: { openChatReports, pendingVoiceClips },
        telemetry: this.buildTelemetryPayload(),
      });

      socket.on("message", (raw) => {
        try {
          const parsed = JSON.parse(raw.toString("utf8")) as { type?: string };
          if (parsed?.type === "PING") {
            this.send(socket, { type: "PONG", serverTimeMs: Date.now() });
          } else if (parsed?.type === "REQUEST_SNAPSHOT") {
            this.send(socket, {
              type: "ADMIN_EVENT",
              topic: "telemetry",
              ts: new Date().toISOString(),
              telemetry: this.buildTelemetryPayload(),
            });
          }
        } catch {
          // ignore malformed control frame
        }
      });

      socket.on("close", () => {
        this.clients.delete(client);
      });

      socket.on("error", () => {
        this.clients.delete(client);
      });
    });
  }

  closeAll(): void {
    if (this.telemetryTimer) {
      clearTimeout(this.telemetryTimer);
      this.telemetryTimer = null;
    }
    for (const c of [...this.clients]) {
      try {
        c.socket.close(1001, "Server shutting down");
      } catch {
        // ignore
      }
    }
    this.clients.clear();
  }
}
