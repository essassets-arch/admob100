import { useCallback, useEffect, useRef, useState } from "react";
import { buildAdminWebSocketUrl } from "../api";
import type { LiveTelemetrySnapshot } from "../types";

export type AdminWsStatus = "connecting" | "live" | "reconnecting" | "offline";

export interface AdminLiveSignals {
  dashboard: number;
  liveTables: number;
  matches: number;
  players: number;
  wallet: number;
  moderation: number;
  push: number;
  audit: number;
  config: number;
  maintenance: number;
}

const INITIAL_SIGNALS: AdminLiveSignals = {
  dashboard: 0,
  liveTables: 0,
  matches: 0,
  players: 0,
  wallet: 0,
  moderation: 0,
  push: 0,
  audit: 0,
  config: 0,
  maintenance: 0,
};

interface UseAdminLiveSocketOptions {
  enabled: boolean;
  onMaintenanceMode?: (active: boolean) => void;
  onAttentionCount?: (count: number) => void;
}

export function useAdminLiveSocket(options: UseAdminLiveSocketOptions) {
  const { enabled } = options;
  const [status, setStatus] = useState<AdminWsStatus>(enabled ? "connecting" : "offline");
  const [liveTelemetry, setLiveTelemetry] = useState<LiveTelemetrySnapshot | null>(null);
  const [signals, setSignals] = useState<AdminLiveSignals>(INITIAL_SIGNALS);
  const [lastEventAt, setLastEventAt] = useState<string | null>(null);

  const onMaintenanceRef = useRef(options.onMaintenanceMode);
  const onAttentionRef = useRef(options.onAttentionCount);
  onMaintenanceRef.current = options.onMaintenanceMode;
  onAttentionRef.current = options.onAttentionCount;

  const wsRef = useRef<WebSocket | null>(null);
  const pendingTopicsRef = useRef<Set<keyof AdminLiveSignals>>(new Set());
  const flushTimerRef = useRef<number | null>(null);

  const queueTopics = useCallback((topics: Array<keyof AdminLiveSignals>) => {
    for (const t of topics) pendingTopicsRef.current.add(t);
    if (flushTimerRef.current !== null) return;
    flushTimerRef.current = window.setTimeout(() => {
      flushTimerRef.current = null;
      const batch = [...pendingTopicsRef.current];
      pendingTopicsRef.current.clear();
      if (batch.length === 0) return;
      setSignals((prev) => {
        const next = { ...prev };
        for (const k of batch) next[k] = prev[k] + 1;
        return next;
      });
    }, 180);
  }, []);

  const requestSnapshot = useCallback(() => {
    const ws = wsRef.current;
    if (ws && ws.readyState === WebSocket.OPEN) {
      try {
        ws.send(JSON.stringify({ type: "REQUEST_SNAPSHOT" }));
      } catch {
        // ignore
      }
    }
  }, []);

  useEffect(() => {
    if (!enabled) {
      setStatus("offline");
      setLiveTelemetry(null);
      return;
    }

    let disposed = false;
    let attempt = 0;
    let reconnectTimer: number | null = null;
    let pingTimer: number | null = null;

    const clearTimers = () => {
      if (reconnectTimer !== null) {
        window.clearTimeout(reconnectTimer);
        reconnectTimer = null;
      }
      if (pingTimer !== null) {
        window.clearInterval(pingTimer);
        pingTimer = null;
      }
    };

    const connect = () => {
      if (disposed) return;
      setStatus(attempt === 0 ? "connecting" : "reconnecting");

      let ws: WebSocket;
      try {
        ws = new WebSocket(buildAdminWebSocketUrl());
      } catch {
        setStatus("offline");
        return;
      }
      wsRef.current = ws;

      ws.onopen = () => {
        if (disposed) {
          ws.close();
          return;
        }
        attempt = 0;
        setStatus("live");
        pingTimer = window.setInterval(() => {
          if (ws.readyState === WebSocket.OPEN) {
            try {
              ws.send(JSON.stringify({ type: "PING" }));
            } catch {
              // ignore
            }
          }
        }, 20_000);
      };

      ws.onmessage = (ev) => {
        if (disposed) return;
        let msg: Record<string, unknown>;
        try {
          msg = JSON.parse(String(ev.data)) as Record<string, unknown>;
        } catch {
          return;
        }

        const type = String(msg.type || "");
        if (type === "PONG") return;

        if (typeof msg.ts === "string") setLastEventAt(msg.ts);

        if (type === "ADMIN_WELCOME") {
          if (typeof msg.maintenanceMode === "boolean") {
            onMaintenanceRef.current?.(msg.maintenanceMode);
          }
          const att = msg.attention as { openChatReports?: number; pendingVoiceClips?: number } | undefined;
          if (att) {
            onAttentionRef.current?.(Number(att.openChatReports || 0) + Number(att.pendingVoiceClips || 0));
          }
          if (msg.telemetry) {
            setLiveTelemetry(msg.telemetry as LiveTelemetrySnapshot);
          }
          return;
        }

        if (type !== "ADMIN_EVENT") return;
        const topic = String(msg.topic || "");

        if (topic === "telemetry" && msg.telemetry) {
          setLiveTelemetry(msg.telemetry as LiveTelemetrySnapshot);
          queueTopics(["liveTables"]);
        } else if (topic === "match") {
          queueTopics(["matches", "dashboard", "players", "wallet"]);
        } else if (topic === "player") {
          queueTopics(["players", "wallet", "dashboard"]);
        } else if (topic === "moderation") {
          const att = msg.attention as { openChatReports?: number; pendingVoiceClips?: number } | undefined;
          if (att) {
            onAttentionRef.current?.(Number(att.openChatReports || 0) + Number(att.pendingVoiceClips || 0));
          }
          queueTopics(["moderation", "dashboard"]);
        } else if (topic === "maintenance") {
          if (typeof msg.enabled === "boolean") {
            onMaintenanceRef.current?.(msg.enabled);
          }
          queueTopics(["maintenance", "dashboard"]);
        } else if (topic === "push") {
          queueTopics(["push", "audit"]);
        } else if (topic === "audit") {
          queueTopics(["audit"]);
        } else if (topic === "config") {
          queueTopics(["config", "dashboard"]);
        }
      };

      ws.onclose = (ev) => {
        clearTimers();
        if (wsRef.current === ws) wsRef.current = null;
        if (disposed) return;
        // 4001 = unauthorized / session expired; stop reconnecting until signed in again
        if (ev.code === 4001) {
          setStatus("offline");
          return;
        }
        attempt += 1;
        setStatus("reconnecting");
        const delayMs = Math.min(10_000, 1000 * Math.pow(2, Math.min(attempt - 1, 3)));
        reconnectTimer = window.setTimeout(connect, delayMs);
      };

      ws.onerror = () => {
        // onclose handles reconnect cleanly
      };
    };

    connect();

    return () => {
      disposed = true;
      clearTimers();
      if (flushTimerRef.current !== null) {
        window.clearTimeout(flushTimerRef.current);
        flushTimerRef.current = null;
      }
      if (wsRef.current) {
        try {
          wsRef.current.close(1000, "Admin console closed");
        } catch {
          // ignore
        }
        wsRef.current = null;
      }
    };
  }, [enabled, queueTopics]);

  return {
    status,
    liveTelemetry,
    signals,
    lastEventAt,
    requestSnapshot,
  };
}
