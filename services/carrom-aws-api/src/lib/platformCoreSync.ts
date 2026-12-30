import type { AppEnv } from "../config/env.js";
import { DEFAULT_APPROVED_AUDIO_CLIPS } from "./clubStakes.js";

export interface PodHeartbeatMetrics {
  ccu: number;
  activeTables: number;
  mode1v1Tables: number;
  mode2v2Tables: number;
  privateRooms: number;
  humanVsHumanTables?: number;
  humanVsBotTables?: number;
  activeHumanPlayers?: number;
  activeBotPlayers?: number;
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

export interface CoreRemoteConfigDto {
  minSupportedVersionCode?: number;
  latestVersionName?: string;
  forceUpdate?: boolean;
  message?: string;
  playStoreUrl?: string;
  bannerInGameplayEnabled?: boolean;
  interstitialCooldownSec?: number;
  globalAudioKillSwitch?: boolean;
}

export async function fetchRemoteConfigFromCore(
  env: AppEnv,
  gameId = "carrom_clash_021"
): Promise<CoreRemoteConfigDto | null> {
  const baseUrl = getCoreBaseUrl(env);
  if (!baseUrl || env.NODE_ENV === "test") return null;
  try {
    const res = await fetch(`${baseUrl}/v1/public/games/${encodeURIComponent(gameId)}/remote-config`, {
      signal: AbortSignal.timeout(1500),
    });
    if (!res.ok) return null;
    return (await res.json()) as CoreRemoteConfigDto;
  } catch {
    return null;
  }
}

export async function submitSocialReportToCore(
  env: AppEnv,
  payload: {
    gameId: string;
    reporterUserId: string;
    reportedUserId: string;
    reason: string;
    transcript: Array<{ senderId: string; senderName: string; body: string; atUtc?: string }>;
  }
): Promise<boolean> {
  const baseUrl = getCoreBaseUrl(env);
  if (!baseUrl || env.NODE_ENV === "test") return true;
  try {
    const res = await fetch(`${baseUrl}/v1/internal/social/report`, {
      method: "POST",
      headers: {
        "content-type": "application/json",
        "x-ess-internal-key": env.ESS_INTERNAL_SERVICE_KEY,
      },
      body: JSON.stringify(payload),
      signal: AbortSignal.timeout(2500),
    });
    return res.ok;
  } catch {
    return false;
  }
}

export async function syncOfflineXpToCore(
  env: AppEnv,
  payload: {
    gameId: string;
    userId: string;
    subMode: "pass_and_play" | "vs_bot";
    matchesCompleted: number;
  }
): Promise<boolean> {
  const baseUrl = getCoreBaseUrl(env);
  if (!baseUrl || env.NODE_ENV === "test") return true;
  try {
    const res = await fetch(`${baseUrl}/v1/internal/offline/sync-xp`, {
      method: "POST",
      headers: {
        "content-type": "application/json",
        "x-ess-internal-key": env.ESS_INTERNAL_SERVICE_KEY,
      },
      body: JSON.stringify(payload),
      signal: AbortSignal.timeout(2000),
    });
    return res.ok;
  } catch {
    return false;
  }
}

export async function eraseUserInCore(env: AppEnv, userId: string): Promise<void> {
  const baseUrl = getCoreBaseUrl(env);
  if (!baseUrl || env.NODE_ENV === "test") return;
  try {
    await fetch(`${baseUrl}/v1/internal/users/${encodeURIComponent(userId)}`, {
      method: "DELETE",
      headers: {
        "x-ess-internal-key": env.ESS_INTERNAL_SERVICE_KEY,
      },
      signal: AbortSignal.timeout(2500),
    });
  } catch {
    // Non-fatal: local carrom_021 erasure already committed
  }
}

let cachedAudioCatalogAt = 0;
let cachedGlobalKillSwitch = false;
let cachedApprovedClipIds = new Set<string>(DEFAULT_APPROVED_AUDIO_CLIPS);

export async function isAudioClipAllowedWithCore(
  env: AppEnv,
  clipId: string,
  gameId = "carrom_clash_021"
): Promise<{ allowed: boolean; killSwitched: boolean }> {
  const baseUrl = getCoreBaseUrl(env);
  if (!baseUrl || env.NODE_ENV === "test") {
    return { allowed: cachedApprovedClipIds.has(clipId), killSwitched: false };
  }
  const now = Date.now();
  if (now - cachedAudioCatalogAt > 30_000) {
    try {
      const res = await fetch(`${baseUrl}/v1/public/games/${encodeURIComponent(gameId)}/bootstrap`, {
        signal: AbortSignal.timeout(1500),
      });
      if (res.ok) {
        const data = (await res.json()) as {
          audioVault?: Array<{ clipId?: string; status?: string }>;
          globalAudioKillSwitch?: boolean;
        };
        cachedGlobalKillSwitch = Boolean(data.globalAudioKillSwitch);
        if (Array.isArray(data.audioVault) && data.audioVault.length > 0) {
          const next = new Set<string>();
          for (const clip of data.audioVault) {
            if (clip.clipId && clip.status === "APPROVED") next.add(clip.clipId);
          }
          if (next.size > 0) cachedApprovedClipIds = next;
        }
        cachedAudioCatalogAt = now;
      }
    } catch {
      // Keep last cached state during transient Core outage
    }
  }
  if (cachedGlobalKillSwitch) return { allowed: false, killSwitched: true };
  return { allowed: cachedApprovedClipIds.has(clipId), killSwitched: false };
}
