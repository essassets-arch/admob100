import {
  checkAndroidAutoBackupHealth,
  createEncryptedPortableBackupAsync,
  createPortableBackup,
  restorePortableBackup,
  restorePortableBackupAsync,
  type BackupHealthReport
} from "@emperor/core-backup";
import {
  createDefaultRetentionState,
  rolloverWeeklyLeagueIfNeeded
} from "@emperor/core-retention";
import { getTodayDateKey } from "../engine/dailyGenerator";
import type { PlayerProfile } from "../engine/types";

const APP_ID = "001";
const APP_SLUG = "nonogram-studio-offline";
const WEB_STORAGE_KEY = `emperor_${APP_ID}_profile_v2`;
const LEGACY_STORAGE_KEY = `emperor_${APP_ID}_profile_v1`;

export function createDefaultProfile(nowMs = Date.now()): PlayerProfile {
  const now = new Date(nowMs);
  return {
    themeId: "washi",
    assistMode: true,
    autoCrossCompleted: true,
    soundEnabled: true,
    hapticsEnabled: true,
    dailyReminderEnabled: false,
    hintsBalance: 5,
    tutorialCompleted: false,
    claimedMissionIds: [],
    missionProgress: {
      totalCrossMarksPlaced: 0,
      totalHintsUsed: 0,
      totalFlawlessWins: 0,
      dailyDateKey: getTodayDateKey(now),
      dailyInkStamped: 0,
      dailyLinesCompleted: 0
    },
    installedAtMs: nowMs,
    lastReviewPromptAtMs: null,
    currentStreak: 0,
    longestStreak: 0,
    lastDailySolvedDate: null,
    solvedDailyDates: [],
    solvedRecords: {},
    activeSessions: {},
    retention: createDefaultRetentionState({
      appId: APP_ID,
      defaultDisplayName: "You",
      defaultAvatarId: "lotus",
      defaultThemeId: "washi",
      defaultHudId: "standard_hud",
      defaultSfxPackId: "kyoto_koto",
      now
    })
  };
}

function hydrateProfile(raw: Partial<PlayerProfile>): PlayerProfile {
  const fallback = createDefaultProfile();
  const baseRetention = raw.retention
    ? {
        ...fallback.retention,
        ...raw.retention,
        profile: { ...fallback.retention.profile, ...(raw.retention.profile ?? {}) },
        wallet: { ...fallback.retention.wallet, ...(raw.retention.wallet ?? {}) },
        dailyRewards: { ...fallback.retention.dailyRewards, ...(raw.retention.dailyRewards ?? {}) },
        league: { ...fallback.retention.league, ...(raw.retention.league ?? {}) },
        customize: { ...fallback.retention.customize, ...(raw.retention.customize ?? {}) },
        domainQueue: { ...fallback.retention.domainQueue, ...(raw.retention.domainQueue ?? {}) }
      }
    : fallback.retention;

  const rolled = rolloverWeeklyLeagueIfNeeded(baseRetention);

  return {
    ...fallback,
    ...raw,
    claimedMissionIds: Array.isArray(raw.claimedMissionIds) ? raw.claimedMissionIds : [],
    missionProgress: {
      ...fallback.missionProgress,
      ...(raw.missionProgress ?? {})
    },
    retention: rolled.state
  };
}

export async function loadPlayerProfile(): Promise<PlayerProfile> {
  const fallback = createDefaultProfile();
  try {
    if (typeof localStorage === "undefined") return fallback;
    const raw = localStorage.getItem(WEB_STORAGE_KEY) ?? localStorage.getItem(LEGACY_STORAGE_KEY);
    if (!raw) return fallback;
    return hydrateProfile(JSON.parse(raw) as Partial<PlayerProfile>);
  } catch {
    return fallback;
  }
}

export async function savePlayerProfile(profile: PlayerProfile): Promise<void> {
  try {
    if (typeof localStorage !== "undefined") {
      localStorage.setItem(WEB_STORAGE_KEY, JSON.stringify(profile));
    }
  } catch {
    // Non-fatal
  }
}

export async function serializeNonogramBackupAsync(
  profile: PlayerProfile,
  passphrase?: string
): Promise<string> {
  return createEncryptedPortableBackupAsync({
    appId: APP_ID,
    appSlug: APP_SLUG,
    schemaVersion: 2,
    data: profile as unknown as Record<string, unknown>,
    passphrase
  });
}

export async function parseNonogramBackupAsync(
  rawText: string,
  passphrase?: string
): Promise<PlayerProfile> {
  const res = await restorePortableBackupAsync<Record<string, unknown>>({
    rawText,
    expectedAppId: APP_ID,
    passphrase
  });
  return hydrateProfile(res.data as Partial<PlayerProfile>);
}

export function serializeNonogramBackup(profile: PlayerProfile, passphrase?: string): string {
  return createPortableBackup({
    appId: APP_ID,
    appSlug: APP_SLUG,
    schemaVersion: 2,
    data: profile as unknown as Record<string, unknown>,
    passphrase
  });
}

export function parseNonogramBackup(rawText: string, passphrase?: string): PlayerProfile {
  const res = restorePortableBackup<Record<string, unknown>>({
    rawText,
    expectedAppId: APP_ID,
    passphrase
  });
  return hydrateProfile(res.data as Partial<PlayerProfile>);
}

export function estimateBackupHealth(profile: PlayerProfile): BackupHealthReport {
  const approxBytes = new TextEncoder().encode(JSON.stringify(profile)).length + 16_384;
  return checkAndroidAutoBackupHealth(approxBytes);
}
