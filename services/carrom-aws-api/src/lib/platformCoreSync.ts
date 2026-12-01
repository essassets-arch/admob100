import type { AppEnv } from "../config/env.js";

export interface PodHeartbeatMetrics {
  ccu: number;
  activeTables: number;
  mode1v1Tables: number;
  mode2v2Tables: number;
  privateRooms: number;
}

export interface PodSettlePayload {
  gameId: string;
  matchId: string;
  winnerUserIds: string[];
  loserUserIds: string[];
  coinRewardPerWinner: number;
  is2v2: boolean;
}

export interface PodPlayerSyncPayload {
  gameId: string;
  userId: string;
  deviceKey?: string;
  provider: string;
  displayName: string;
  countryCode: string;
  eloRating?: number;
  coins?: number;
}

function getCoreBaseUrl(env: AppEnv): string {
  return (env.PLATFORM_CORE_URL ?? "").trim().replace(/\/+$/, "");
}

export function startPlatformHeartbeatLoop(
  env: AppEnv,
  gameId: string,
  getMetrics: () => PodHeartbeatMetrics,
  intervalMs = 15_000,
): () => void {
  const baseUrl = getCoreBaseUrl(env);
  if (!baseUrl || env.NODE_ENV === "test") {
    return () => {};
  }

  const push = async () => {
    try {
      const m = getMetrics();
      await fetch(`${baseUrl}/v1/internal/pods/heartbeat`, {
        method: "POST",
        headers: {
          "content-type": "application/json",
          "x-ess-internal-key": env.ESS_INTERNAL_SERVICE_KEY,
        },
        body: JSON.stringify({ gameId, ...m }),
        signal: AbortSignal.timeout(2000),
      });
    } catch {
      // Fault isolation: pod stays live during Control Plane restarts
    }
  };

  void push();
  const timer = setInterval(() => void push(), intervalMs);
  timer.unref?.();
  return () => clearInterval(timer);
}

export async function checkGlobalBanWithCore(
  env: AppEnv,
  userId: string,
): Promise<{ banned: boolean; reason: string | null }> {
  const baseUrl = getCoreBaseUrl(env);
  if (!baseUrl) return { banned: false, reason: null };
  try {
    const res = await fetch(
      `${baseUrl}/v1/internal/bans/check?userId=${encodeURIComponent(userId)}`,
      {
        headers: { "x-ess-internal-key": env.ESS_INTERNAL_SERVICE_KEY },
        signal: AbortSignal.timeout(1200),
      },
    );
    if (!res.ok) return { banned: false, reason: null };
    const data = (await res.json()) as { banned?: boolean; reason?: string | null };
    return { banned: Boolean(data.banned), reason: data.reason ?? null };
  } catch {
    return { banned: false, reason: null };
  }
}

export async function settleMatchWithCore(env: AppEnv, payload: PodSettlePayload): Promise<void> {
  const baseUrl = getCoreBaseUrl(env);
  if (!baseUrl || payload.winnerUserIds.length === 0) return;
  try {
    await fetch(`${baseUrl}/v1/internal/pods/settle`, {
      method: "POST",
      headers: {
        "content-type": "application/json",
        "x-ess-internal-key": env.ESS_INTERNAL_SERVICE_KEY,
      },
      body: JSON.stringify(payload),
      signal: AbortSignal.timeout(2500),
    });
  } catch {
    // Non-fatal
  }
}

export async function syncPlayerToCore(env: AppEnv, payload: PodPlayerSyncPayload): Promise<void> {
  const baseUrl = getCoreBaseUrl(env);
  if (!baseUrl || env.NODE_ENV === "test") return;
  try {
    await fetch(`${baseUrl}/v1/internal/pods/player-sync`, {
      method: "POST",
      headers: {
        "content-type": "application/json",
        "x-ess-internal-key": env.ESS_INTERNAL_SERVICE_KEY,
      },
      body: JSON.stringify(payload),
      signal: AbortSignal.timeout(2000),
    });
  } catch {
    // Non-fatal: pod stays live during Control Plane restarts
  }
}
