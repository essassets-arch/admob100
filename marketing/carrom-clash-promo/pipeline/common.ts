import { execFile } from "node:child_process";
import * as fs from "node:fs";
import * as path from "node:path";
import { promisify } from "node:util";
import { GoogleGenAI } from "@google/genai";
import ffmpegStatic from "ffmpeg-static";
import ffprobeStatic from "ffprobe-static";

export const execFileAsync = promisify(execFile);

export const ROOT_DIR = path.resolve(import.meta.dirname, "..");
export const PUBLIC_DIR = path.join(ROOT_DIR, "public");
export const CLIPS_DIR = path.join(PUBLIC_DIR, "clips");
export const AUDIO_DIR = path.join(PUBLIC_DIR, "audio");
export const ART_DIR = path.join(PUBLIC_DIR, "art");
export const FONTS_DIR = path.join(PUBLIC_DIR, "fonts");
export const BUILD_DIR = path.join(ROOT_DIR, "build");
export const OUT_DIR = path.join(ROOT_DIR, "out");
export const QA_DIR = path.join(ROOT_DIR, "qa");
export const BLUEPRINT_PATH = path.join(ROOT_DIR, "script-blueprint.json");

export type PromoLang = "en" | "hi";

export function parseLangArg(): PromoLang {
  const arg = process.argv.find((a) => a.startsWith("--lang="));
  if (arg === "--lang=hi") return "hi";
  if (process.argv.includes("hi")) return "hi";
  return "en";
}

export function getLangPaths(lang: PromoLang) {
  const isHi = lang === "hi";
  const qaSub = isHi ? path.join(QA_DIR, "hi") : QA_DIR;
  return {
    lang,
    blueprintPath: isHi ? path.join(ROOT_DIR, "script-blueprint.hi.json") : BLUEPRINT_PATH,
    qaDir: qaSub,
    timelinePath: path.join(qaSub, "timeline.json"),
    asrPath: path.join(qaSub, "asr_transcript.json"),
    voMetaPath: path.join(qaSub, "voiceover_meta.json"),
    lookbookPng: path.join(qaSub, "caption_style_lookbook_3tries.png"),
    contactSheetPng: path.join(qaSub, "contact_sheet_8frames.png"),
    qaReportJson: path.join(qaSub, "qa_report.json"),
    voRel: isHi ? "audio/voiceover_master_hi.wav" : "audio/voiceover_master.wav",
    bedRel: isHi ? "audio/carrom_bed_and_sfx_hi.wav" : "audio/carrom_bed_and_sfx.wav",
    rawRenderMp4: path.join(BUILD_DIR, isHi ? "CarromClash_RawRender_hi.mp4" : "CarromClash_RawRender.mp4"),
    finalMp4: path.join(OUT_DIR, isHi ? "CarromClash_Promo_24s_Hindi_9x16.mp4" : "CarromClash_Promo_24s_9x16.mp4"),
    finalSrt: path.join(OUT_DIR, isHi ? "CarromClash_Promo_24s_Hindi_9x16.srt" : "CarromClash_Promo_24s_9x16.srt"),
  };
}

export const REPO_ROOT = path.resolve(ROOT_DIR, "../..");
export const CARROM_RESOURCES_AUDIO = path.join(
  REPO_ROOT,
  "unity",
  "games",
  "game_021_carrom_clash",
  "Assets",
  "Resources",
  "Audio"
);
export const CARROM_RESOURCES_ART = path.join(
  REPO_ROOT,
  "unity",
  "games",
  "game_021_carrom_clash",
  "Assets",
  "Resources",
  "Art"
);
export const CARROM_FONTS_SRC = path.join(
  REPO_ROOT,
  "unity",
  "games",
  "game_021_carrom_clash",
  "Assets",
  "Fonts"
);

export const FFMPEG_BIN: string = ffmpegStatic || "ffmpeg";
export const FFPROBE_BIN: string = ffprobeStatic.path || "ffprobe";

export interface WordTiming {
  word: string;
  startSec: number;
  endSec: number;
}

export interface BlueprintBeat {
  id: string;
  label: string;
  clipFile: string;
  captionPlacement: "lower-safe" | "chin-clear-high" | "upper-demo" | "split-seam" | "center-hero";
  stickyHookText?: string;
  featurePill: string;
  ttsText: string;
  captionText: string;
}

export interface ScriptBlueprint {
  campaign: {
    brandName: string;
    shortName: string;
    niche: string;
    aspectRatio: string;
    width: number;
    height: number;
    fps: number;
    targetMinSec: number;
    targetMaxSec: number;
    audioContinuityMode: string;
    language: string;
    voiceStyle: string;
    accentColor: string;
    secondaryAccentColor: string;
    emeraldCtaColor: string;
    stageBgColor: string;
    tagline?: string;
    ctaTitle?: string;
    ctaSubtitle?: string;
    ctaChips?: string[];
    ctaButtonText?: string;
    ctaStoreBadges?: string[];
  };
  beats: BlueprintBeat[];
}

export interface AlignedBeat extends BlueprintBeat {
  startSec: number;
  endSec: number;
  durationSec: number;
  words: WordTiming[];
}

export interface TimelineManifest {
  lang?: PromoLang;
  brandName: string;
  shortName: string;
  width: number;
  height: number;
  fps: number;
  totalDurationSec: number;
  voiceoverFile: string;
  musicAndSfxFile: string;
  accentColor: string;
  secondaryAccentColor: string;
  emeraldCtaColor: string;
  stageBgColor: string;
  tagline?: string;
  ctaTitle?: string;
  ctaSubtitle?: string;
  ctaChips?: string[];
  ctaButtonText?: string;
  ctaStoreBadges?: string[];
  beats: AlignedBeat[];
}

export function loadBlueprint(lang: PromoLang = "en"): ScriptBlueprint {
  const { blueprintPath } = getLangPaths(lang);
  return JSON.parse(fs.readFileSync(blueprintPath, "utf8")) as ScriptBlueprint;
}

export function getGeminiClient(apiVersion?: "v1" | "v1beta"): GoogleGenAI {
  const apiKey = process.env.GEMINI_API_KEY;
  if (!apiKey) {
    throw new Error("GEMINI_API_KEY environment variable is not set.");
  }
  return apiVersion ? new GoogleGenAI({ apiKey, httpOptions: { apiVersion } }) : new GoogleGenAI({ apiKey });
}

export async function runCommand(bin: string, args: string[]): Promise<{ stdout: string; stderr: string }> {
  return execFileAsync(bin, args, { maxBuffer: 64 * 1024 * 1024 });
}

export async function getMediaDuration(mediaPath: string): Promise<number> {
  const { stdout } = await runCommand(FFPROBE_BIN, [
    "-v",
    "error",
    "-show_entries",
    "format=duration",
    "-of",
    "default=noprint_wrappers=1:nokey=1",
    mediaPath,
  ]);
  const val = parseFloat(stdout.trim());
  if (!Number.isFinite(val) || val <= 0) {
    throw new Error(`Invalid duration from ffprobe for ${mediaPath}: ${stdout}`);
  }
  return val;
}

export function sleep(ms: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, ms));
}
