import type { ParsedScriptLine } from "./types";

const CUE_TAG_REGEX = /\[([^\]]+)\]/g;
const PAUSE_CUE_REGEX = /^pause\s*(\d+(?:\.\d+)?)s?$/i;

/**
 * Counts purely spoken words, excluding Markdown heading hashes and bracketed director cues
 * like [PAUSE 2s], [SMILE], [B-ROLL: desk], so WPM duration estimates stay mathematically true.
 */
export function countSpokenWords(body: string): number {
  const cleaned = body
    .replace(CUE_TAG_REGEX, " ")
    .replace(/^#{1,3}\s+.*$/gm, " ")
    .trim();
  if (!cleaned) return 0;
  return cleaned.split(/\s+/).filter(Boolean).length;
}

/**
 * Counts total bracketed director cues in a script (e.g. [SMILE], [PAUSE 2s]).
 */
export function countDirectorCues(body: string): number {
  const matches = body.match(CUE_TAG_REGEX);
  return matches ? matches.length : 0;
}

/**
 * Sums explicit [PAUSE Xs] cues in seconds.
 */
export function sumExplicitPauseSeconds(body: string): number {
  let total = 0;
  for (const match of body.matchAll(CUE_TAG_REGEX)) {
    const inner = (match[1] ?? "").trim();
    const pm = inner.match(PAUSE_CUE_REGEX);
    if (pm) {
      total += Math.min(30, Math.max(0, Number(pm[1]) || 0));
    }
  }
  return total;
}

/**
 * Estimates total spoken read duration in seconds at a given WPM,
 * including explicit [PAUSE Xs] director beats.
 */
export function estimateDurationSec(body: string, wpm: number): number {
  const safeWpm = Math.max(40, Math.min(300, wpm));
  const words = countSpokenWords(body);
  const pauseSec = sumExplicitPauseSeconds(body);
  if (words === 0) return Math.round(pauseSec);
  return Math.max(1, Math.round((words / safeWpm) * 60 + pauseSec));
}

/**
 * Formats seconds into cinema broadcast timecode (MM:SS or H:MM:SS).
 */
export function formatTimecode(totalSec: number): string {
  const sec = Math.max(0, Math.floor(totalSec));
  const h = Math.floor(sec / 3600);
  const m = Math.floor((sec % 3600) / 60);
  const s = sec % 60;
  if (h > 0) {
    return `${h}:${String(m).padStart(2, "0")}:${String(s).padStart(2, "0")}`;
  }
  return `${String(m).padStart(2, "0")}:${String(s).padStart(2, "0")}`;
}

export function formatShortDuration(totalSec: number): string {
  const sec = Math.max(0, Math.round(totalSec));
  const m = Math.floor(sec / 60);
  const s = sec % 60;
  if (m === 0) return `${s}s`;
  return `${m}m ${String(s).padStart(2, "0")}s`;
}

/**
 * Computes physically accurate vertical scroll velocity (pixels/second) calibrated to
 * target WPM, rendered font size, line height, and usable horizontal reading column width.
 */
export function computeScrollSpeedPxPerSec(params: {
  wpm: number;
  fontSize: number;
  lineHeightMultiplier: number;
  viewportWidth: number;
  marginHorizontal: number;
}): number {
  const safeWpm = Math.max(50, Math.min(260, params.wpm));
  const usableWidth = Math.max(160, params.viewportWidth - params.marginHorizontal * 2);
  // Average proportional glyph width in Plus Jakarta Sans is ~0.52 * fontSize, avg English word + space is ~5.8 chars
  const avgWordWidthPx = params.fontSize * 0.52 * 5.8;
  const wordsPerLine = Math.max(2.2, usableWidth / avgWordWidthPx);
  const linesPerSecond = safeWpm / 60 / wordsPerLine;
  const lineHeightPx = params.fontSize * params.lineHeightMultiplier;
  return Math.max(14, Math.min(360, linesPerSecond * lineHeightPx));
}

/**
 * Parses script text into structured lines (headings, standalone director cues, speech paragraphs)
 * so the prompter monitor renders high-legibility typography + highlighted tungsten cue pills.
 */
export function parseScriptLines(body: string): ParsedScriptLine[] {
  const rawLines = body.replace(/\r\n/g, "\n").split("\n");
  return rawLines.map((raw) => {
    const trimmed = raw.trim();
    if (!trimmed) {
      return { kind: "blank", raw, displayText: "" };
    }
    if (/^#{1,3}\s+/.test(trimmed)) {
      return {
        kind: "heading",
        raw,
        displayText: trimmed.replace(/^#{1,3}\s+/, "").trim()
      };
    }
    if (/^\[[^\]]+\]$/.test(trimmed)) {
      const inner = trimmed.slice(1, -1).trim();
      const pm = inner.match(PAUSE_CUE_REGEX);
      return {
        kind: "cue",
        raw,
        displayText: inner.toUpperCase(),
        pauseSec: pm ? Number(pm[1]) || 1 : undefined
      };
    }
    return { kind: "speech", raw, displayText: trimmed };
  });
}

/**
 * Computes live scroll progress percentage and remaining read seconds.
 */
export function computeLiveProgress(
  scrollY: number,
  maxScrollY: number,
  totalDurationSec: number
): { pct: number; remainingSec: number } {
  if (maxScrollY <= 1) {
    return { pct: 0, remainingSec: totalDurationSec };
  }
  const ratio = Math.max(0, Math.min(1, scrollY / maxScrollY));
  return {
    pct: Math.round(ratio * 100),
    remainingSec: Math.max(0, Math.round(totalDurationSec * (1 - ratio)))
  };
}

/**
 * Extracts a clean title and normalized script body from imported .txt or .md files.
 */
export function parseImportedTextFile(filename: string, rawText: string): {
  title: string;
  body: string;
} {
  const normalized = rawText.replace(/\r\n/g, "\n").trim();
  const baseTitle = filename
    .replace(/\.(txt|md|markdown)$/i, "")
    .replace(/[_-]+/g, " ")
    .trim();

  const lines = normalized.split("\n");
  const firstHeading = lines[0]?.match(/^#\s+(.+)$/);
  if (firstHeading && firstHeading[1].trim().length >= 3) {
    return {
      title: firstHeading[1].trim().slice(0, 64),
      body: lines.slice(1).join("\n").trim() || normalized
    };
  }

  return {
    title: (baseTitle || "Imported Script").slice(0, 64),
    body: normalized || "Start typing your script here..."
  };
}
