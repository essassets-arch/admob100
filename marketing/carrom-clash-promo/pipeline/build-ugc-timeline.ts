import * as fs from "node:fs";
import * as path from "node:path";
import { AUDIO_DIR, FFMPEG_BIN, FFPROBE_BIN, OUT_DIR, QA_DIR, runCommand, WordTiming } from "./common.ts";

export interface UgcBeatSpec {
  id: string;
  label: string;
  mode: "creator-full" | "split-armory" | "broll-full" | "creator-cta" | "endcard";
  clipFile?: string;
  clipStartSec?: number;
  clipRate?: number;
  featurePill: string;
  captionPlacement: "lower-safe" | "chin-clear-high" | "upper-demo" | "split-seam" | "center-hero";
  startSec: number;
  endSec: number;
  spokenText: string;
  words: WordTiming[];
}

export interface UgcTimelineManifest {
  totalDurationSec: number;
  hookStartSec: number;
  midStartSec: number;
  ctaStartSec: number;
  endcardStartSec: number;
  voiceMasterFile: string;
  audioMixFile: string;
  beats: UgcBeatSpec[];
}

const HOOK_START = 0.0;
const MID_START = 7.22;
const CTA_START = 15.98;
const ENDCARD_START = 18.42;
const TOTAL_DURATION = 22.0;

/**
 * Exact 25ms-PCM verified word boundaries (all calibrated directly against
 * ugc_hook_voice.wav, ugc_mid_voice.wav, and ugc_cta_voice.wav envelopes).
 */
function buildVerifiedWords(): {
  b1Hook: WordTiming[];
  b2Split: WordTiming[];
  b3Break: WordTiming[];
  b4Queen: WordTiming[];
  b5Dubai: WordTiming[];
  b6Offline: WordTiming[];
  b7Tricks: WordTiming[];
  b8Cta: WordTiming[];
} {
  // Beat 1: Talking Hook (0.00 -> 4.18s)
  const b1Hook: WordTiming[] = [
    { word: "Still", startSec: 0.1, endSec: 0.38 },
    { word: "upgrading", startSec: 0.38, endSec: 0.9 },
    { word: "boosted", startSec: 0.9, endSec: 1.35 },
    { word: "strikers", startSec: 1.35, endSec: 1.86 },
    { word: "in", startSec: 1.88, endSec: 2.02 },
    { word: "Carrom", startSec: 2.02, endSec: 2.28 },
    { word: "apps?", startSec: 2.28, endSec: 2.5 },
    // 2.50..2.79s natural pause -> chunk splits cleanly here (> 0.25s threshold!)
    { word: "Stop", startSec: 2.8, endSec: 2.98 },
    { word: "wasting", startSec: 2.98, endSec: 3.4 },
    { word: "coins.", startSec: 3.4, endSec: 3.96 },
  ];

  // Beat 2: 40/60 Split-Screen Equal Weight Armory (4.18 -> 7.22s)
  const b2Split: WordTiming[] = [
    { word: "Here,", startSec: 4.33, endSec: 4.72 },
    { word: "every", startSec: 4.88, endSec: 5.26 },
    { word: "striker", startSec: 5.3, endSec: 5.82 },
    { word: "has", startSec: 5.88, endSec: 6.15 },
    { word: "exact", startSec: 6.15, endSec: 6.48 },
    { word: "equal", startSec: 6.48, endSec: 6.8 },
    { word: "weight.", startSec: 6.8, endSec: 7.13 },
  ];

  const m = (t: number) => Number((MID_START + t).toFixed(3));
  // Beat 3: Mumbai Break (7.22 -> 8.66s)
  const b3Break: WordTiming[] = [
    { word: "Only", startSec: m(0.05), endSec: m(0.3) },
    { word: "your", startSec: m(0.3), endSec: m(0.47) },
    { word: "cut", startSec: m(0.54), endSec: m(0.66) },
    { word: "angle", startSec: m(0.68), endSec: m(1.02) },
    { word: "wins.", startSec: m(1.04), endSec: m(1.38) },
  ];

  // Beat 4: Queen & Clean Cover (8.66 -> 10.88s)
  const b4Queen: WordTiming[] = [
    { word: "Pocket", startSec: m(1.48), endSec: m(1.72) },
    { word: "the", startSec: m(1.72), endSec: m(1.85) },
    { word: "crimson", startSec: m(1.86), endSec: m(2.22) },
    { word: "queen,", startSec: m(2.24), endSec: m(2.58) },
    { word: "cover", startSec: m(2.7), endSec: m(3.03) },
    { word: "it", startSec: m(3.05), endSec: m(3.16) },
    { word: "clean,", startSec: m(3.17), endSec: m(3.48) },
  ];

  // Beat 5: World Club Tour Dubai (10.88 -> 12.34s)
  const b5Dubai: WordTiming[] = [
    { word: "and", startSec: m(3.73), endSec: m(3.89) },
    { word: "climb", startSec: m(3.94), endSec: m(4.32) },
    { word: "straight", startSec: m(4.36), endSec: m(4.63) },
    { word: "to", startSec: m(4.66), endSec: m(4.82) },
    { word: "Dubai.", startSec: m(4.83), endSec: m(5.06) },
  ];

  // Beat 6: Offline Pass & Play / Bot Modes (12.34 -> 13.44s)
  const b6Offline: WordTiming[] = [
    { word: "Play", startSec: m(5.15), endSec: m(5.4) },
    { word: "friends", startSec: m(5.4), endSec: m(5.74) },
    { word: "offline,", startSec: m(5.79), endSec: m(6.16) },
  ];

  // Beat 7: 20 Trick Shots + Victory (13.44 -> 15.98s)
  const b7Tricks: WordTiming[] = [
    { word: "crush", startSec: m(6.25), endSec: m(6.51) },
    { word: "20", startSec: m(6.58), endSec: m(6.84) },
    { word: "trick", startSec: m(6.85), endSec: m(7.13) },
    { word: "shots", startSec: m(7.17), endSec: m(7.56) },
    { word: "with", startSec: m(7.63), endSec: m(7.83) },
    { word: "zero", startSec: m(7.83), endSec: m(8.16) },
    { word: "timers.", startSec: m(8.18), endSec: m(8.68) },
  ];

  const c = (t: number) => Number((CTA_START + t).toFixed(3));
  // Beat 8: Returning Lip-Synced Creator Close (15.98 -> 18.42s)
  const b8Cta: WordTiming[] = [
    { word: "Download", startSec: c(0.18), endSec: c(0.68) },
    { word: "Carrom", startSec: c(0.72), endSec: c(1.04) },
    { word: "Clash", startSec: c(1.07), endSec: c(1.41) },
    { word: "free", startSec: c(1.49), endSec: c(1.69) },
    { word: "today.", startSec: c(1.7), endSec: c(1.99) },
  ];

  return { b1Hook, b2Split, b3Break, b4Queen, b5Dubai, b6Offline, b7Tricks, b8Cta };
}

function fmtSrtTime(sec: number): string {
  const s = Math.max(0, sec);
  const h = Math.floor(s / 3600);
  const m = Math.floor((s % 3600) / 60);
  const ss = Math.floor(s % 60);
  const ms = Math.round((s - Math.floor(s)) * 1000);
  return `${String(h).padStart(2, "0")}:${String(m).padStart(2, "0")}:${String(ss).padStart(2, "0")},${String(ms).padStart(3, "0")}`;
}

function buildSrt(beats: UgcBeatSpec[]): string {
  const chunks: Array<{ startSec: number; endSec: number; text: string }> = [];
  for (const beat of beats) {
    let cur: WordTiming[] = [];
    for (const w of beat.words) {
      const gap = cur.length > 0 ? w.startSec - cur[cur.length - 1].endSec : 0;
      const endedSentence = cur.length > 0 && /[.?!,]$/.test(cur[cur.length - 1].word);
      if (cur.length >= 3 || gap >= 0.24 || (endedSentence && cur.length >= 2)) {
        chunks.push({
          startSec: cur[0].startSec,
          endSec: cur[cur.length - 1].endSec + 0.08,
          text: cur.map((x) => x.word).join(" "),
        });
        cur = [];
      }
      cur.push(w);
    }
    if (cur.length > 0) {
      chunks.push({
        startSec: cur[0].startSec,
        endSec: cur[cur.length - 1].endSec + 0.08,
        text: cur.map((x) => x.word).join(" "),
      });
    }
  }
  return chunks
    .map((c, idx) => {
      const next = chunks[idx + 1];
      const clampedEnd = next ? Math.min(c.endSec, Math.max(c.startSec + 0.05, next.startSec - 0.015)) : c.endSec;
      return `${idx + 1}\n${fmtSrtTime(c.startSec)} --> ${fmtSrtTime(clampedEnd)}\n${c.text}\n`;
    })
    .join("\n");
}

async function main(): Promise<void> {
  const hookWav = path.join(AUDIO_DIR, "ugc_hook_voice.wav");
  const midWav = path.join(AUDIO_DIR, "ugc_mid_voice.wav");
  const ctaWav = path.join(AUDIO_DIR, "ugc_cta_voice.wav");
  for (const f of [hookWav, midWav, ctaWav]) {
    if (!fs.existsSync(f)) throw new Error(`Missing exported voice stem: ${f}`);
  }

  // Create exact unified dialogue voice master across 22.00s for caption QA & mixing
  const voiceMaster = path.join(AUDIO_DIR, "ugc_voice_master.wav");
  const midMs = Math.round(MID_START * 1000);
  const ctaMs = Math.round(CTA_START * 1000);
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    hookWav,
    "-i",
    midWav,
    "-i",
    ctaWav,
    "-filter_complex",
    `[0:a]apad=whole_dur=${TOTAL_DURATION}[h];[1:a]adelay=${midMs}|${midMs},apad=whole_dur=${TOTAL_DURATION}[m];[2:a]adelay=${ctaMs}|${ctaMs},apad=whole_dur=${TOTAL_DURATION}[c];[h][m][c]amix=inputs=3:duration=first:normalize=0[out]`,
    "-map",
    "[out]",
    "-ar",
    "48000",
    "-ac",
    "2",
    voiceMaster,
  ]);

  const { stdout: durOut } = await runCommand(FFPROBE_BIN, [
    "-v",
    "error",
    "-show_entries",
    "format=duration",
    "-of",
    "default=noprint_wrappers=1:nokey=1",
    voiceMaster,
  ]);

  const w = buildVerifiedWords();
  const beats: UgcBeatSpec[] = [
    {
      id: "ugc-hook",
      label: "Creator Hook",
      mode: "creator-full",
      clipFile: "clips9x16/ugc_hook_talk.mp4",
      clipStartSec: 0,
      clipRate: 1,
      featurePill: "REAL SKILL ONLY",
      captionPlacement: "lower-safe",
      startSec: HOOK_START,
      endSec: 4.18,
      spokenText: "Still upgrading boosted strikers in Carrom apps? Stop wasting coins.",
      words: w.b1Hook,
    },
    {
      id: "ugc-split-armory",
      label: "40/60 Equal Weight Split",
      mode: "split-armory",
      clipFile: "clips16x9/ui_03_armory_equal.mp4",
      clipStartSec: 0,
      clipRate: 0.52,
      featurePill: "EQUAL STRIKER WEIGHT",
      captionPlacement: "lower-safe",
      startSec: 4.18,
      endSec: MID_START,
      spokenText: "Here, every striker has exact equal weight.",
      words: w.b2Split,
    },
    {
      id: "ugc-break",
      label: "Power Break",
      mode: "broll-full",
      clipFile: "clips9x16/v_01_power_break.mp4",
      clipStartSec: 0.3,
      clipRate: 1.0,
      featurePill: "PURE PHYSICS BREAK",
      captionPlacement: "upper-demo",
      startSec: MID_START,
      endSec: 8.66,
      spokenText: "Only your cut angle wins.",
      words: w.b3Break,
    },
    {
      id: "ugc-queen-cover",
      label: "Queen & Cover",
      mode: "broll-full",
      clipFile: "clips9x16/v_02_cut_queen_cover.mp4",
      clipStartSec: 0.45,
      clipRate: 1.78,
      featurePill: "POCKET QUEEN • COVER CLEAN",
      captionPlacement: "upper-demo",
      startSec: 8.66,
      endSec: 10.88,
      spokenText: "Pocket the crimson queen, cover it clean,",
      words: w.b4Queen,
    },
    {
      id: "ugc-dubai-tour",
      label: "Dubai Majlis World Tour",
      mode: "broll-full",
      clipFile: "clips16x9/ui_02_world_tour.mp4",
      clipStartSec: 2.15,
      clipRate: 1.0,
      featurePill: "CLIMB TO DUBAI • 1,00,000",
      captionPlacement: "upper-demo",
      startSec: 10.88,
      endSec: 12.34,
      spokenText: "and climb straight to Dubai.",
      words: w.b5Dubai,
    },
    {
      id: "ugc-offline-modes",
      label: "Offline & Pass Play",
      mode: "broll-full",
      clipFile: "clips16x9/ui_01_lobby_modes.mp4",
      clipStartSec: 1.02,
      clipRate: 1.0,
      featurePill: "OFFLINE MODES • PASS & PLAY",
      captionPlacement: "upper-demo",
      startSec: 12.34,
      endSec: 13.44,
      spokenText: "Play friends offline,",
      words: w.b6Offline,
    },
    {
      id: "ugc-trickshots",
      label: "20 Trick Shots + Victory",
      mode: "broll-full",
      clipFile: "clips9x16/v_03_trickshot_solo.mp4",
      clipStartSec: 0.0,
      clipRate: 1.12,
      featurePill: "20 TRICK SHOTS • ZERO TIMERS",
      captionPlacement: "upper-demo",
      startSec: 13.44,
      endSec: CTA_START,
      spokenText: "crush 20 trick shots with zero timers.",
      words: w.b7Tricks,
    },
    {
      id: "ugc-creator-cta",
      label: "Creator Closing CTA",
      mode: "creator-cta",
      clipFile: "clips9x16/ugc_cta_talk.mp4",
      clipStartSec: 0,
      clipRate: 1.0,
      featurePill: "FREE ON ANDROID & IOS",
      captionPlacement: "lower-safe",
      startSec: CTA_START,
      endSec: ENDCARD_START,
      spokenText: "Download Carrom Clash free today.",
      words: w.b8Cta,
    },
    {
      id: "ugc-endcard",
      label: "Hero Store Endcard",
      mode: "endcard",
      featurePill: "PLAY FREE NOW",
      captionPlacement: "center-hero",
      startSec: ENDCARD_START,
      endSec: TOTAL_DURATION,
      spokenText: "",
      words: [],
    },
  ];

  const manifest: UgcTimelineManifest = {
    totalDurationSec: TOTAL_DURATION,
    hookStartSec: HOOK_START,
    midStartSec: MID_START,
    ctaStartSec: CTA_START,
    endcardStartSec: ENDCARD_START,
    voiceMasterFile: "audio/ugc_voice_master.wav",
    audioMixFile: "audio/ugc_music_and_sfx.wav",
    beats,
  };

  const qaSub = path.join(QA_DIR, "ugc9x16");
  fs.mkdirSync(qaSub, { recursive: true });
  fs.mkdirSync(OUT_DIR, { recursive: true });

  const timelinePath = path.join(qaSub, "timeline.json");
  const srtPath = path.join(OUT_DIR, "CarromClash_Mobile_Marketing_Ad_9x16.srt");
  fs.writeFileSync(timelinePath, JSON.stringify(manifest, null, 2));
  fs.writeFileSync(srtPath, buildSrt(beats));

  console.log(`Built UGC Timeline -> ${timelinePath}`);
  console.log(`Built Unified Voice Master -> ${voiceMaster} (${parseFloat(durOut.trim()).toFixed(3)}s)`);
  console.log(`Built Subtitles SRT -> ${srtPath}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
