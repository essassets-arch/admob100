import React from "react";
import { interpolate, spring, useCurrentFrame, useVideoConfig } from "remotion";
import { BODY_FONT, DISPLAY_FONT } from "./Fonts";

export interface StickyHookStickerProps {
  lines: string[];
  accentWord?: string;
  startSec?: number;
  endSec?: number;
  topPx?: number;
}

/**
 * Native social-first Instagram Reels / TikTok rounded white hook sticker
 * anchored cleanly inside the upper safe zone above the talking creator's head.
 */
export const StickyHookSticker: React.FC<StickyHookStickerProps> = ({
  lines,
  accentWord,
  startSec = 0,
  endSec = 4.15,
  topPx = 128,
}) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const nowSec = frame / fps;

  if (nowSec < startSec || nowSec > endSec + 0.16) {
    return null;
  }

  const enter = spring({
    frame: Math.max(0, Math.round((nowSec - startSec) * fps)),
    fps,
    config: { damping: 14, stiffness: 260, mass: 0.7 },
  });

  const exitProgress = interpolate(nowSec, [endSec - 0.15, endSec + 0.12], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });

  const scale = interpolate(enter, [0, 1], [0.84, 1]) * interpolate(exitProgress, [0, 1], [0.92, 1]);
  const translateY = interpolate(enter, [0, 1], [-18, 0]) + interpolate(exitProgress, [0, 1], [-16, 0]);
  const opacity = Math.min(1, enter * 1.35) * exitProgress;

  return (
    <div
      style={{
        position: "absolute",
        top: topPx,
        left: 0,
        right: 0,
        zIndex: 60,
        display: "flex",
        justifyContent: "center",
        pointerEvents: "none",
        opacity,
        transform: `translateY(${translateY}px) scale(${scale})`,
      }}
    >
      <div
        style={{
          maxWidth: 820,
          backgroundColor: "#FFFFFF",
          borderRadius: 24,
          padding: "16px 30px 18px 30px",
          boxShadow: "0 16px 38px rgba(0, 0, 0, 0.42), 0 2px 6px rgba(0, 0, 0, 0.18)",
          border: "2px solid rgba(11, 21, 48, 0.08)",
          display: "flex",
          flexDirection: "column",
          alignItems: "center",
          gap: 3,
        }}
      >
        {lines.map((line, i) => {
          const isAccent = accentWord && line.toLowerCase().includes(accentWord.toLowerCase());
          return (
            <div
              key={i}
              style={{
                fontFamily: i === 0 ? BODY_FONT : DISPLAY_FONT,
                fontSize: i === 0 ? 31 : 36,
                fontWeight: 900,
                lineHeight: 1.14,
                letterSpacing: "-0.015em",
                color: isAccent ? "#D92D20" : "#0B1530",
                textAlign: "center",
              }}
            >
              {line}
            </div>
          );
        })}
      </div>
    </div>
  );
};
