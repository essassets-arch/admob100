import type { AppEnv } from "../config/env.js";

export interface PodHeartbeatMetrics {
  ccu: number;
  activeTables: number;
  mode1v1Tables: number;
  mode2v2Tables: number;
  privateRooms: number;
}

export interface PodSettlementPayload {
  gameId: string;
  matchId: string;
  winnerUserIds: string[];
  loserUserIds: string[];
  coinRewardPerWinner: number;
  is2v2: boolean;
}

function getCoreBaseUrl(env?: AppEnv): string | null {
  const raw = env?.PLATFORM_CORE_URL?.trim();
  if (!raw) return null;
  return raw.replace(/\/+$/, "");
}

export async function checkGlobalBanWithCore(
  env: AppEnv | undefined,
  userId: string,
  deviceKey?: string,
  ipHash?: string,
): Promise<{ banned: boolean; reason: string | null }> {
  const base = getCoreBaseUrl(env);
  if (!base || !env) return { banned: false, reason: null };

  const qs = new URLSearchParams();
  if (userId) qs.set("userId", userId);
  if (deviceKey) qs.set("deviceKey", deviceKey);
  if (ipHash) qs.set("ipHash", ipHash);

  const ac = new AbortController();
  const timer = setTimeout(() => ac.abort(), 1200);
  try {
    const res = await fetch(`${base}/v1/internal/bans/check?${qs.toString()}`, {
      method: "GET",
      headers: { "x-ess-internal-key": env.ESS_INTERNAL_SERVICE_KEY },
      signal: ac.signal,
    });
    if (!res.ok) return { banned: false, reason: null };
    const data = (await res.json()) as { banned?: boolean; reason?: string | null };
    return { banned: Boolean(data.banned), reason: data.reason ?? null };
  } catch {
    // Fail-open when Platform Core is unreachable so isolated pods stay fault-tolerant
    return { banned: false, reason: null };
  } finally {
    clearTimeout(timer);
  }
}

export async function settleMatchWithCore(
  env: AppEnv | undefined,
  payload: PodSettlementPayload,
): Promise<boolean> {
  const base = getCoreBaseUrl(env);
  if (!base || !env || payload.winnerUserIds.length === 0) return false;

  const ac = new AbortController();
  const timer = setTimeout(() => ac.abort(), 2000);
  try {
    const res = await fetch(`${base}/v1/internal/pods/settle`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        "x-ess-internal-key": env.ESS_INTERNAL_SERVICE_KEY,
      },
      body: JSON.stringify(payload),
      signal: ac.signal,
    });
    return res.ok;
  } catch {
    return false;
  } finally {
    clearTimeout(timer);
  }
}

export function startPlatformHeartbeatLoop(
  env: AppEnv,
  gameId: string,
  getMetrics: () => PodHeartbeatMetrics,
): () => void {
  const base = getCoreBaseUrl(env);
  if (!base || env.NODE_ENV === "test") {
    return () => undefined;
  }

  const push = async () => {
    const m = getMetrics();
    const ac = new AbortController();
    const timer = setTimeout(() => ac.abort(), 1500);
    try {
      await fetch(`${base}/v1/internal/pods/heartbeat`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "x-ess-internal-key": env.ESS_INTERNAL_SERVICE_KEY,
        },
        body: JSON.stringify({
          gameId,
          ccu: m.ccu,
          activeTables: m.activeTables,
          mode1v1Tables: m.mode1v1Tables,
          mode2v2Tables: m.mode2v2Tables,
          privateRooms: m.privateRooms,
        }),
        signal: ac.signal,
      });
    } catch {
      // Non-fatal: pod runs fault-isolated even if Platform Core restarts
    } finally {
      clearTimeout(timer);
    }
  };

  void push();
  const interval = setInterval(() => void push(), 15_000);
  interval.unref?.();
  return () => clearInterval(interval);
}
