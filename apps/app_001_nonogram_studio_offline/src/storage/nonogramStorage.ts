import { Platform } from "react-native";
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
import { getStandardDatabaseName, runSqliteMigrations } from "@emperor/core-storage";
import { getTodayDateKey } from "../engine/dailyGenerator";
import type { PlayerProfile } from "../engine/types";

const APP_ID = "001";
const APP_SLUG = "nonogram-studio-offline";
const DB_NAME = getStandardDatabaseName(APP_ID, APP_SLUG);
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

let sqliteDbPromise: Promise<any> | null = null;

async function getNativeDb() {
  if (Platform.OS === "web") return null;
  if (!sqliteDbPromise) {
    sqliteDbPromise = (async () => {
      const SQLite = await import("expo-sqlite");
      const db = await SQLite.openDatabaseAsync(DB_NAME);
      await runSqliteMigrations(db, [
        {
          version: 1,
          name: "create_profile_kv",
          upSql: `CREATE TABLE IF NOT EXISTS nonogram_kv (key TEXT PRIMARY KEY NOT NULL, json TEXT NOT NULL, updated_at TEXT NOT NULL);`
        }
      ]);
      return db;
    })();
  }
  return sqliteDbPromise;
}

export async function loadPlayerProfile(): Promise<PlayerProfile> {
  const fallback = createDefaultProfile();
  try {
    if (Platform.OS === "web") {
      if (typeof localStorage === "undefined") return fallback;
      const raw = localStorage.getItem(WEB_STORAGE_KEY) ?? localStorage.getItem(LEGACY_STORAGE_KEY);
      if (!raw) return fallback;
      return hydrateProfile(JSON.parse(raw) as Partial<PlayerProfile>);
    }
    const db = await getNativeDb();
    const row = await db.getFirstAsync(`SELECT json FROM nonogram_kv WHERE key = 'profile';`);
    if (!row?.json) return fallback;
    return hydrateProfile(JSON.parse(row.json) as Partial<PlayerProfile>);
  } catch {
    return fallback;
  }
}

export async function savePlayerProfile(profile: PlayerProfile): Promise<void> {
  const payload = JSON.stringify(profile);
  try {
    if (Platform.OS === "web") {
      if (typeof localStorage !== "undefined") {
        localStorage.setItem(WEB_STORAGE_KEY, payload);
      }
      return;
    }
    const db = await getNativeDb();
    await db.runAsync(
      `INSERT OR REPLACE INTO nonogram_kv (key, json, updated_at) VALUES ('profile', ?, ?);`,
      [payload, new Date().toISOString()]
    );
  } catch {
    // Non-fatal local storage guard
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
