import {
  checkAndroidAutoBackupHealth,
  createPortableBackup,
  restorePortableBackup,
  type BackupHealthReport
} from "@emperor/core-backup";
import { createStarterScripts } from "../engine/starterScripts";
import type { MonitorThemeId, PrompterSettings, StudioProfile } from "../engine/types";

const APP_ID = "091";
const APP_SLUG = "creator-teleprompter-studio";
const WEB_STORAGE_KEY = `emperor_${APP_ID}_studio_v2`;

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
  return {
    settings: createDefaultSettings(),
    scripts,
    lastOpenedScriptId: scripts[0]?.id ?? null,
    takesHistory: [],
    guideCompleted: false,
    cameraOverlayUnlockedUntilMs: null,
    installedAtMs: nowMs,
    lastReviewPromptAtMs: null
  };
}

function normalizeThemeId(raw: unknown): MonitorThemeId {
  if (raw === "studio" || raw === "cinema" || raw === "amber") return raw;
  return "studio";
}

function mergeProfile(raw: Partial<StudioProfile>): StudioProfile {
  const fallback = createDefaultStudioProfile();
  return {
    ...fallback,
    ...raw,
    settings: {
      ...fallback.settings,
      ...(raw.settings ?? {}),
      themeId: normalizeThemeId(raw.settings?.themeId)
    },
    scripts: Array.isArray(raw.scripts) && raw.scripts.length > 0 ? raw.scripts : fallback.scripts,
    takesHistory: Array.isArray(raw.takesHistory) ? raw.takesHistory : []
  };
}

export async function loadStudioProfile(): Promise<StudioProfile> {
  const fallback = createDefaultStudioProfile();
  try {
    const raw = typeof localStorage !== "undefined" ? localStorage.getItem(WEB_STORAGE_KEY) : null;
    if (!raw) return fallback;
    return mergeProfile(JSON.parse(raw) as Partial<StudioProfile>);
  } catch {
    return fallback;
  }
}

export async function saveStudioProfile(profile: StudioProfile): Promise<void> {
  try {
    if (typeof localStorage !== "undefined") {
      localStorage.setItem(WEB_STORAGE_KEY, JSON.stringify(profile));
    }
  } catch {
    // Non-fatal
  }
}

export function serializeStudioBackup(profile: StudioProfile, passphrase?: string): string {
  return createPortableBackup({
    appId: APP_ID,
    appSlug: APP_SLUG,
    schemaVersion: 1,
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
