import React from "react";
import { interpolate, spring, useCurrentFrame, useVideoConfig } from "remotion";

export interface AnimatedCursorTapProps {
  /** Coordinates relative to the inner 1080x1920 stage or viewport */
  x: number;
  y: number;
  /** Timeline seconds when the pointer glides in & taps */
  tapAtSec: number;
  accentColor?: string;
}

export const AnimatedCursorTap: React.FC<AnimatedCursorTapProps> = ({
  x,
  y,
  tapAtSec,
  accentColor = "#F5B841",
}) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const tapFrame = Math.round(tapAtSec * fps);
  const rel = frame - tapFrame;

  if (rel < -18 || rel > 36) return null;

  const entry = interpolate(rel, [-18, -2], [0, 1], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });
  const fadeOut = interpolate(rel, [22, 36], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });
  const clickPress =
    rel >= -2 && rel <= 10
      ? interpolate(rel, [-2, 3, 10], [1, 0.84, 1], {
          extrapolateLeft: "clamp",
          extrapolateRight: "clamp",
        })
      : 1;

  const ripple = spring({
    frame: Math.max(0, rel),
    fps,
    config: { damping: 14, stiffness: 160 },
  });

  const cx = interpolate(entry, [0, 1], [x + 85, x]);
  const cy = interpolate(entry, [0, 1], [y + 95, y]);

  return (
    <div
      style={{
        position: "absolute",
        left: 0,
        top: 0,
        pointerEvents: "none",
        opacity: Math.min(entry, fadeOut),
      }}
    >
      {rel >= 0 && (
        <div
          style={{
            position: "absolute",
            left: x - 44,
            top: y - 44,
            width: 88,
            height: 88,
            borderRadius: "50%",
            border: `4px solid ${accentColor}`,
            boxShadow: `0 0 22px ${accentColor}`,
            transform: `scale(${0.35 + ripple * 1.15})`,
            opacity: interpolate(rel, [0, 20], [0.95, 0], {
              extrapolateLeft: "clamp",
              extrapolateRight: "clamp",
            }),
          }}
        />
      )}
      <div
        style={{
          position: "absolute",
          left: cx - 8,
          top: cy - 4,
          transform: `scale(${clickPress})`,
          transformOrigin: "8px 4px",
          filter: "drop-shadow(0 8px 14px rgba(0,0,0,0.65))",
        }}
      >
        <svg width="56" height="56" viewBox="0 0 56 56" fill="none">
          <path
            d="M12 6L44 26L28 30L21 46L12 6Z"
            fill="#FFFFFF"
            stroke="#09173D"
            strokeWidth="3.5"
            strokeLinejoin="round"
          />
          <circle cx="12" cy="6" r="5" fill={accentColor} />
        </svg>
      </div>
    </div>
  );
};
