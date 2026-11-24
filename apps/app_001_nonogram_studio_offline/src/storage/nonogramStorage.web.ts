import {
  checkAndroidAutoBackupHealth,
  createPortableBackup,
  restorePortableBackup,
  type BackupHealthReport
} from "@emperor/core-backup";
import type { PlayerProfile } from "../engine/types";

const APP_ID = "001";
const APP_SLUG = "nonogram-studio-offline";
const WEB_STORAGE_KEY = `emperor_${APP_ID}_profile_v1`;

export function createDefaultProfile(nowMs = Date.now()): PlayerProfile {
  return {
    themeId: "washi",
    assistMode: true,
    autoCrossCompleted: true,
    soundEnabled: true,
    hapticsEnabled: true,
    dailyReminderEnabled: false,
    hintsBalance: 5,
    installedAtMs: nowMs,
    lastReviewPromptAtMs: null,
    currentStreak: 0,
    longestStreak: 0,
    lastDailySolvedDate: null,
    solvedDailyDates: [],
    solvedRecords: {},
    activeSessions: {}
  };
}

export async function loadPlayerProfile(): Promise<PlayerProfile> {
  const fallback = createDefaultProfile();
  try {
    const raw = typeof localStorage !== "undefined" ? localStorage.getItem(WEB_STORAGE_KEY) : null;
    if (!raw) return fallback;
    return { ...fallback, ...(JSON.parse(raw) as Partial<PlayerProfile>) };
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

export function serializeNonogramBackup(profile: PlayerProfile, passphrase?: string): string {
  return createPortableBackup({
    appId: APP_ID,
    appSlug: APP_SLUG,
    schemaVersion: 1,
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
  return { ...createDefaultProfile(), ...(res.data as Partial<PlayerProfile>) };
}

export function estimateBackupHealth(profile: PlayerProfile): BackupHealthReport {
  const approxBytes = new TextEncoder().encode(JSON.stringify(profile)).length + 16_384;
  return checkAndroidAutoBackupHealth(approxBytes);
}
