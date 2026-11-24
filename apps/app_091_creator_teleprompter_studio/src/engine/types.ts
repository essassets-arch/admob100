export type ScriptFolder = "youtube" | "reels" | "pitch" | "podcast" | "custom";

export type MonitorThemeId = "studio" | "cinema" | "amber";

export interface TeleprompterScript {
  id: string;
  title: string;
  folder: ScriptFolder;
  body: string;
  targetWpm: number;
  takesCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface PrompterSettings {
  themeId: MonitorThemeId;
  defaultWpm: number; // 60 - 240 WPM
  fontSize: number; // 24 - 64 pt
  lineHeightMultiplier: number; // 1.25 - 1.75
  marginHorizontal: number; // 12 - 56 px
  eyeLinePct: number; // 18 - 38 % from top
  mirrorX: boolean; // Horizontal flip for beam-splitter glass rig
  mirrorY: boolean; // Vertical flip for upside-down rigs
  countdownSec: 0 | 3 | 5;
  cameraOverlayEnabled: boolean;
  cameraDimOpacity: number; // 0.35 - 0.85 dark scrim over live camera
  soundEnabled: boolean;
  muteWhileRolling: boolean; // Auto-mute audio cues while actively scrolling (mic-safe)
  hapticsEnabled: boolean;
}

export interface TakeRecord {
  id: string;
  scriptId: string;
  scriptTitle: string;
  durationSec: number;
  wpmUsed: number;
  mirrorRigUsed: boolean;
  recordedAt: string;
}

export interface StudioProfile {
  settings: PrompterSettings;
  scripts: TeleprompterScript[];
  lastOpenedScriptId: string | null;
  takesHistory: TakeRecord[];
  guideCompleted: boolean;
  cameraOverlayUnlockedUntilMs: number | null;
  installedAtMs: number;
  lastReviewPromptAtMs: number | null;
}

export interface ParsedScriptLine {
  kind: "heading" | "cue" | "speech" | "blank";
  raw: string;
  displayText: string;
  pauseSec?: number;
}
