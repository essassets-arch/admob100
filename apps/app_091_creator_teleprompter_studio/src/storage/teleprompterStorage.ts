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
import { createStarterScripts } from "../engine/starterScripts";
import type { MonitorThemeId, PrompterSettings, StudioProfile } from "../engine/types";

const APP_ID = "091";
const APP_SLUG = "creator-teleprompter-studio";
const DB_NAME = getStandardDatabaseName(APP_ID, APP_SLUG);
const WEB_STORAGE_KEY = `emperor_${APP_ID}_studio_v3`;
const LEGACY_STORAGE_KEY = `emperor_${APP_ID}_studio_v2`;

export function createDefaultSettings(): PrompterSettings {
  return {
    themeId: "studio",
    defaultWpm: 140,
    fontSize: 34,
    lineHeightMultiplier: 1.45,
    marginHorizontal: 22,
    eyeLinePct: 26,
    mirrorX: false,
    mirrorY: false,
    countdownSec: 3,
    cameraOverlayEnabled: false,
    cameraDimOpacity: 0.62,
    soundEnabled: true,
    muteWhileRolling: false,
    hapticsEnabled: true
  };
}

export function createDefaultStudioProfile(nowMs = Date.now()): StudioProfile {
  const scripts = createStarterScripts();
  const now = new Date(nowMs);
  const retention = createDefaultRetentionState({
    appId: APP_ID,
    defaultDisplayName: "Creator",
    defaultAvatarId: "camera",
    defaultThemeId: "studio",
    defaultHudId: "standard_hud",
    defaultSfxPackId: "broadcast_slate",
    now
  });

  // Pre-seed the Shoot Queue with the first 2 starter scripts so users see Playlist Mode immediately!
  if (scripts.length >= 2) {
    retention.domainQueue.items = [
      { id: "sq_init_1", refId: scripts[0].id, label: scripts[0].title, subtitle: `${scripts[0].targetWpm} WPM`, addedAt: now.toISOString() },
      { id: "sq_init_2", refId: scripts[1].id, label: scripts[1].title, subtitle: `${scripts[1].targetWpm} WPM`, addedAt: now.toISOString() }
    ];
  }

  return {
    settings: createDefaultSettings(),
    scripts,
    lastOpenedScriptId: scripts[0]?.id ?? null,
    takesHistory: [],
    guideCompleted: false,
    dailyReminderEnabled: false,
    cameraOverlayUnlockedUntilMs: null,
    installedAtMs: nowMs,
    lastReviewPromptAtMs: null,
    retention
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
          name: "create_teleprompter_kv",
          upSql: `CREATE TABLE IF NOT EXISTS teleprompter_kv (key TEXT PRIMARY KEY NOT NULL, json TEXT NOT NULL, updated_at TEXT NOT NULL);`
        }
      ]);
      return db;
    })();
  }
  return sqliteDbPromise;
}

function normalizeThemeId(raw: unknown): MonitorThemeId {
  if (
    raw === "studio" ||
    raw === "editorial_sand" ||
    raw === "cinema" ||
    raw === "amber" ||
    raw === "broadcast_mint"
  ) {
    return raw;
  }
  return "studio";
}

function mergeProfile(raw: Partial<StudioProfile>): StudioProfile {
  const fallback = createDefaultStudioProfile();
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
    settings: {
      ...fallback.settings,
      ...(raw.settings ?? {}),
      themeId: normalizeThemeId(raw.settings?.themeId)
    },
    scripts: Array.isArray(raw.scripts) && raw.scripts.length > 0 ? raw.scripts : fallback.scripts,
    takesHistory: Array.isArray(raw.takesHistory) ? raw.takesHistory : [],
    retention: rolled.state
  };
}

export async function loadStudioProfile(): Promise<StudioProfile> {
  const fallback = createDefaultStudioProfile();
  try {
    if (Platform.OS === "web") {
      if (typeof localStorage === "undefined") return fallback;
      const raw = localStorage.getItem(WEB_STORAGE_KEY) ?? localStorage.getItem(LEGACY_STORAGE_KEY);
      if (!raw) return fallback;
      return mergeProfile(JSON.parse(raw) as Partial<StudioProfile>);
    }
    const db = await getNativeDb();
    const row = await db.getFirstAsync(`SELECT json FROM teleprompter_kv WHERE key = 'studio_profile';`);
    if (!row?.json) return fallback;
    return mergeProfile(JSON.parse(row.json) as Partial<StudioProfile>);
  } catch {
    return fallback;
  }
}

export async function saveStudioProfile(profile: StudioProfile): Promise<void> {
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
      `INSERT OR REPLACE INTO teleprompter_kv (key, json, updated_at) VALUES ('studio_profile', ?, ?);`,
      [payload, new Date().toISOString()]
    );
  } catch {
    // Non-fatal persistence safeguard
  }
}

export async function serializeStudioBackupAsync(
  profile: StudioProfile,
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

export async function parseStudioBackupAsync(
  rawText: string,
  passphrase?: string
): Promise<StudioProfile> {
  const res = await restorePortableBackupAsync<Record<string, unknown>>({
    rawText,
    expectedAppId: APP_ID,
    passphrase
  });
  return mergeProfile(res.data as Partial<StudioProfile>);
}

export function serializeStudioBackup(profile: StudioProfile, passphrase?: string): string {
  return createPortableBackup({
    appId: APP_ID,
    appSlug: APP_SLUG,
    schemaVersion: 2,
    data: profile as unknown as Record<string, unknown>,
    passphrase
  });
}

export function parseStudioBackup(rawText: string, passphrase?: string): StudioProfile {
  const res = restorePortableBackup<Record<string, unknown>>({
    rawText,
    expectedAppId: APP_ID,
    passphrase
  });
  return mergeProfile(res.data as Partial<StudioProfile>);
}

export function estimateStudioBackupHealth(profile: StudioProfile): BackupHealthReport {
  const approxBytes = new TextEncoder().encode(JSON.stringify(profile)).length + 16_384;
  return checkAndroidAutoBackupHealth(approxBytes);
}
