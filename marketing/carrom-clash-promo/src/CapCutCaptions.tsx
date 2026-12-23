import React from "react";
import { interpolate, spring, useCurrentFrame, useVideoConfig } from "remotion";
import { BODY_FONT, DISPLAY_FONT } from "./Fonts";

export interface WordTiming {
  word: string;
  startSec: number;
  endSec: number;
}

export type CaptionStylePreset = "highlight-box" | "frosted-glass-pill" | "kinetic-duo" | "indic-dual-tone";
export type CaptionPlacementZone = "lower-safe" | "chin-clear-high" | "upper-demo" | "split-seam" | "center-hero";

export interface CapCutCaptionsProps {
  groups: WordTiming[][];
  lang?: "en" | "hi";
  stylePreset: CaptionStylePreset;
  placement?: CaptionPlacementZone;
  highlightColor?: string;
  emphasisColor?: string;
  maxWordsPerChunk?: number;
  pauseThresholdSec?: number;
  maxHoldAfterSpeechSec?: number;
  previewTimeSec?: number;
}

interface CaptionChunk {
  words: WordTiming[];
  startSec: number;
  endSec: number;
}

const CLAUSE_END_REGEX = /[.,?!:;]$/;

function chunkWords(
  words: WordTiming[],
  lang: "en" | "hi",
  pauseThresholdSec: number,
  maxWords: number
): CaptionChunk[] {
  const maxChars = lang === "hi" ? 21 : 25;
  const chunks: CaptionChunk[] = [];
  let cur: WordTiming[] = [];
  let charCount = 0;

  for (let i = 0; i < words.length; i++) {
    const token = words[i];
    const prev = cur[cur.length - 1];
    const gap = prev ? token.startSec - prev.endSec : 0;
    const prevEndedClause = prev ? CLAUSE_END_REGEX.test(prev.word.trim()) : false;
    const nextLen = (cur.length > 0 ? charCount + 1 : 0) + token.word.length;
    const nextTok = words[i + 1];
    const keepTogether =
      prev &&
      ((/^carrom$/i.test(prev.word) && /^clash/i.test(token.word)) ||
        (/^vs$/i.test(prev.word) && /^computer/i.test(token.word)) ||
        (/^trick$/i.test(prev.word) && /^shots/i.test(token.word))) &&
      nextLen <= 28;
    const wouldSplitBrand =
      nextTok &&
      ((/^carrom$/i.test(token.word) && /^clash/i.test(nextTok.word)) ||
        (/^vs$/i.test(token.word) && /^computer/i.test(nextTok.word)) ||
        (/^trick$/i.test(token.word) && /^shots/i.test(nextTok.word))) &&
      cur.length >= 2;

    if (
      cur.length > 0 &&
      !keepTogether &&
      (wouldSplitBrand || gap >= pauseThresholdSec || prevEndedClause || cur.length >= maxWords || nextLen > maxChars)
    ) {
      chunks.push({
        words: cur,
        startSec: cur[0].startSec,
        endSec: cur[cur.length - 1].endSec,
      });
      cur = [];
      charCount = 0;
    }

    cur.push(token);
    charCount = cur.map((w) => w.word).join(" ").length;
  }

  if (cur.length > 0) {
    chunks.push({
      words: cur,
      startSec: cur[0].startSec,
      endSec: cur[cur.length - 1].endSec,
    });
  }
  return chunks;
}

const POWER_WORD_RE = /^(clear|carrom|clash|queen|cover|1v1|2v2|computer|20|trick|shots|rewards|strikers|victory|free|today|aim|fire|physics|बोर्ड|साफ़|स्वागत|स्लाइड|निशाना|क्वीन|पॉकेट|कवर|ऑनलाइन|ऑफलाइन|स्पिन|लाइव|चैट|जीतें|फ्री|डाउनलोड)\b/i;

export const CapCutCaptions: React.FC<CapCutCaptionsProps> = ({
  groups,
  lang = "en",
  stylePreset,
  placement = "upper-demo",
  highlightColor = "#FACC15",
  emphasisColor = "#22D3EE",
  maxWordsPerChunk = 3,
  pauseThresholdSec = 0.25,
  maxHoldAfterSpeechSec = 0.08,
  previewTimeSec,
}) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const nowSec = previewTimeSec !== undefined ? previewTimeSec : frame / fps;

  const chunks: CaptionChunk[] = [];
  for (const g of groups) {
    chunks.push(...chunkWords(g, lang, pauseThresholdSec, maxWordsPerChunk));
  }

  const activeChunk = chunks.find(
    (c, idx) => {
      const nextStart = chunks[idx + 1]?.startSec ?? Infinity;
      const hardEnd = Math.min(nextStart - 0.02, c.endSec + maxHoldAfterSpeechSec);
      return nowSec >= c.startSec - 0.03 && nowSec <= hardEnd;
    }
  );

  if (!activeChunk) return null;

  const popScale =
    previewTimeSec !== undefined
      ? 1
      : spring({
          frame: Math.max(0, frame - Math.round(activeChunk.startSec * fps)),
          fps,
          config: { damping: 16, stiffness: 260 },
        });

  const zonePosition: React.CSSProperties =
    placement === "upper-demo"
      ? { top: 204 }
      : placement === "center-hero"
      ? { top: "45%" }
      : placement === "chin-clear-high"
      ? { bottom: 560 }
      : { bottom: 340 };

  const containerStyle: React.CSSProperties = {
    position: "absolute",
    left: 56,
    right: 112,
    ...zonePosition,
    display: "flex",
    justifyContent: "center",
    alignItems: "center",
    pointerEvents: "none",
    transform: `scale(${interpolate(popScale, [0, 1], [0.92, 1])})`,
    zIndex: 40,
  };

  if (stylePreset === "frosted-glass-pill") {
    return (
      <div style={containerStyle}>
        <div
          style={{
            display: "inline-flex",
            flexWrap: "wrap",
            justifyContent: "center",
            alignItems: "center",
            gap: "10px 14px",
            padding: "16px 28px",
            borderRadius: 24,
            background: "rgba(9, 23, 61, 0.88)",
            border: "2px solid rgba(245, 184, 65, 0.48)",
            boxShadow: "0 14px 36px rgba(0, 0, 0, 0.55)",
          }}
        >
          {activeChunk.words.map((w, i) => {
            const isActive = nowSec >= w.startSec - 0.03 && nowSec <= w.endSec + 0.04;
            const isPast = nowSec > w.endSec + 0.04;
            const isPower = POWER_WORD_RE.test(w.word.replace(/[.,!?]/g, ""));
            return (
              <span
                key={`${w.startSec}-${i}`}
                style={{
                  fontFamily: DISPLAY_FONT,
                  fontSize: 48,
                  lineHeight: 1.15,
                  letterSpacing: "-0.01em",
                  color: isActive ? highlightColor : isPower ? emphasisColor : isPast ? "#FFFFFF" : "rgba(255,255,255,0.72)",
                  transform: isActive ? "scale(1.07)" : "scale(1)",
                  transition: "transform 80ms ease",
                  textShadow: "0 3px 8px rgba(0,0,0,0.65)",
                }}
              >
                {w.word}
              </span>
            );
          })}
        </div>
      </div>
    );
  }

  if (stylePreset === "kinetic-duo") {
    return (
      <div style={containerStyle}>
        <div
          style={{
            display: "inline-flex",
            flexWrap: "wrap",
            justifyContent: "center",
            alignItems: "baseline",
            gap: "8px 14px",
          }}
        >
          {activeChunk.words.map((w, i) => {
            const isActive = nowSec >= w.startSec - 0.03 && nowSec <= w.endSec + 0.04;
            const isPower = POWER_WORD_RE.test(w.word.replace(/[.,!?]/g, ""));
            return (
              <span
                key={`${w.startSec}-${i}`}
                style={{
                  fontFamily: isPower || isActive ? DISPLAY_FONT : BODY_FONT,
                  fontSize: isPower || isActive ? 58 : 44,
                  fontStyle: isPower ? "italic" : "normal",
                  lineHeight: 1.12,
                  color: isActive ? highlightColor : isPower ? emphasisColor : "#FFFFFF",
                  textShadow:
                    "0 4px 0 #040B1F, 0 -2px 0 #040B1F, 3px 0 0 #040B1F, -3px 0 0 #040B1F, 0 10px 24px rgba(0,0,0,0.75)",
                  transform: isActive ? "scale(1.08)" : "scale(1)",
                }}
              >
                {w.word}
              </span>
            );
          })}
        </div>
      </div>
    );
  }

  if (stylePreset === "indic-dual-tone") {
    return (
      <div style={containerStyle}>
        <div
          style={{
            display: "inline-flex",
            flexWrap: "wrap",
            justifyContent: "center",
            alignItems: "center",
            gap: "8px 14px",
            padding: "8px 14px",
          }}
        >
          {activeChunk.words.map((w, i) => {
            const isActive = nowSec >= w.startSec - 0.03 && nowSec <= w.endSec + 0.04;
            const isNumberOrBrand = /\d|carrom|clash|queen|striker|trick|computer|victory/i.test(w.word);
            return (
              <span
                key={`${w.startSec}-${i}`}
                style={{
                  fontFamily: DISPLAY_FONT,
                  fontSize: 48,
                  lineHeight: 1.44,
                  padding: "4px 10px",
                  borderRadius: 12,
                  backgroundColor: isActive ? highlightColor : "transparent",
                  color: isActive ? "#09173D" : isNumberOrBrand ? emphasisColor : "#FFFFFF",
                  textShadow: isActive
                    ? "none"
                    : "0 3px 0 #040B1F, 0 -2px 0 #040B1F, 3px 0 0 #040B1F, -3px 0 0 #040B1F, 0 8px 18px rgba(0,0,0,0.85)",
                  transform: isActive ? "scale(1.06)" : "scale(1)",
                }}
              >
                {w.word}
              </span>
            );
          })}
        </div>
      </div>
    );
  }

  // Default: "highlight-box"
  return (
    <div style={containerStyle}>
      <div
        style={{
          display: "inline-flex",
          flexWrap: "wrap",
          justifyContent: "center",
          alignItems: "center",
          gap: "8px 12px",
        }}
      >
        {activeChunk.words.map((w, i) => {
          const isActive = nowSec >= w.startSec - 0.03 && nowSec <= w.endSec + 0.04;
          const isPower = POWER_WORD_RE.test(w.word.replace(/[.,!?]/g, ""));
          return (
            <span
              key={`${w.startSec}-${i}`}
              style={{
                fontFamily: DISPLAY_FONT,
                fontSize: lang === "hi" ? 46 : 50,
                lineHeight: lang === "hi" ? 1.42 : 1.16,
                padding: isActive ? "6px 16px" : "6px 6px",
                borderRadius: 14,
                backgroundColor: isActive ? highlightColor : "transparent",
                color: isActive ? "#09173D" : isPower ? emphasisColor : "#FFFFFF",
                boxShadow: isActive ? "0 8px 20px rgba(250, 204, 21, 0.42)" : "none",
                textShadow: isActive
                  ? "none"
                  : "0 3px 0 #040B1F, 0 -2px 0 #040B1F, 3px 0 0 #040B1F, -3px 0 0 #040B1F, 0 8px 18px rgba(0,0,0,0.8)",
                transform: isActive ? "scale(1.06)" : "scale(1)",
              }}
            >
              {w.word}
            </span>
          );
        })}
      </div>
    </div>
  );
};
