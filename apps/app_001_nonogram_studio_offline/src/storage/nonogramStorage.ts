import { Platform } from "react-native";
import {
  checkAndroidAutoBackupHealth,
  createPortableBackup,
  restorePortableBackup,
  type BackupHealthReport
} from "@emperor/core-backup";
import { getStandardDatabaseName, runSqliteMigrations } from "@emperor/core-storage";
import { getTodayDateKey } from "../engine/dailyGenerator";
import type { PlayerProfile } from "../engine/types";

const APP_ID = "001";
const APP_SLUG = "nonogram-studio-offline";
const DB_NAME = getStandardDatabaseName(APP_ID, APP_SLUG);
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
    tutorialCompleted: false,
    claimedMissionIds: [],
    missionProgress: {
      totalCrossMarksPlaced: 0,
      totalHintsUsed: 0,
      totalFlawlessWins: 0,
      dailyDateKey: getTodayDateKey(new Date(nowMs)),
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
    activeSessions: {}
  };
}

function hydrateProfile(raw: Partial<PlayerProfile>): PlayerProfile {
  const fallback = createDefaultProfile();
  return {
    ...fallback,
    ...raw,
    claimedMissionIds: Array.isArray(raw.claimedMissionIds) ? raw.claimedMissionIds : [],
    missionProgress: {
      ...fallback.missionProgress,
      ...(raw.missionProgress ?? {})
    }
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
      const raw = typeof localStorage !== "undefined" ? localStorage.getItem(WEB_STORAGE_KEY) : null;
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
  return hydrateProfile(res.data as Partial<PlayerProfile>);
}

export function estimateBackupHealth(profile: PlayerProfile): BackupHealthReport {
  const approxBytes = new TextEncoder().encode(JSON.stringify(profile)).length + 16_384;
  return checkAndroidAutoBackupHealth(approxBytes);
}
