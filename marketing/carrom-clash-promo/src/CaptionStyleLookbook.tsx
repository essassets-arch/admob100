import React from "react";
import { AbsoluteFill, staticFile, Video } from "remotion";
import { CapCutCaptions, CaptionStylePreset, WordTiming } from "./CapCutCaptions";
import { BODY_FONT, DISPLAY_FONT, useCarromFontsLoaded } from "./Fonts";

export interface LookbookSampleProps {
  lang?: "en" | "hi";
  groups: WordTiming[][];
  sampleTimeSec: number;
  clipFile: string;
  stickyHookText?: string;
}

const PRESETS: { id: CaptionStylePreset; title: string; subtitle: string }[] = [
  { id: "highlight-box", title: "TRY A · HIGHLIGHT BOX", subtitle: "Gold Word-Snap Box" },
  { id: "frosted-glass-pill", title: "TRY B · FROSTED GLASS PILL", subtitle: "Royal Sapphire Pill" },
  { id: "kinetic-duo", title: "TRY C · KINETIC DUO", subtitle: "2-Scale Bold Editorial" },
];

export const CaptionStyleLookbook: React.FC<LookbookSampleProps> = ({
  lang = "en",
  groups,
  sampleTimeSec,
  clipFile,
  stickyHookText = "CAN YOU CLEAR THE BOARD?",
}) => {
  useCarromFontsLoaded();
  const activePresets =
    lang === "hi"
      ? [
          { id: "indic-dual-tone" as CaptionStylePreset, title: "TRY A · INDIC DUAL TONE", subtitle: "Devanagari Matra-Safe Gold" },
          { id: "highlight-box" as CaptionStylePreset, title: "TRY B · HIGHLIGHT BOX", subtitle: "Gold Word-Snap Box" },
          { id: "frosted-glass-pill" as CaptionStylePreset, title: "TRY C · FROSTED GLASS PILL", subtitle: "Royal Sapphire Pill" },
        ]
      : PRESETS;

  return (
    <AbsoluteFill
      style={{
        backgroundColor: "#060F28",
        display: "flex",
        flexDirection: "row",
        alignItems: "center",
        justifyContent: "space-evenly",
        padding: 36,
      }}
    >
      {activePresets.map((p) => (
        <div
          key={p.id}
          style={{
            width: 560,
            height: 996,
            borderRadius: 28,
            overflow: "hidden",
            position: "relative",
            border: "2px solid rgba(245, 184, 65, 0.4)",
            background: "linear-gradient(180deg, #0D2056 0%, #071230 100%)",
            boxShadow: "0 20px 50px rgba(0,0,0,0.65)",
          }}
        >
          <div
            style={{
              position: "relative",
              width: 1080,
              height: 1920,
              transform: "scale(0.5185)",
              transformOrigin: "top left",
            }}
          >
            {/* Top Sticky Hook Badge */}
            <div
              style={{
                position: "absolute",
                top: 112,
                left: 56,
                right: 112,
                display: "flex",
                justifyContent: "center",
              }}
            >
              <div
                style={{
                  background: "linear-gradient(180deg, #F8CA57 0%, #D99B1D 100%)",
                  color: "#09173D",
                  fontFamily: DISPLAY_FONT,
                  fontSize: lang === "hi" ? 30 : 32,
                  lineHeight: lang === "hi" ? 1.35 : 1.15,
                  padding: "10px 28px",
                  borderRadius: 999,
                  boxShadow: "0 6px 0 #8F6109",
                }}
              >
                {stickyHookText}
              </div>
            </div>

            <CapCutCaptions
              groups={groups}
              lang={lang}
              stylePreset={p.id}
              placement="upper-demo"
              previewTimeSec={sampleTimeSec}
            />

            {/* Mocked Game Bezel Position matching Master Composition */}
            <div
              style={{
                position: "absolute",
                top: 344,
                left: 120,
                width: 738,
                height: 1312,
                borderRadius: 38,
                overflow: "hidden",
                border: "4px solid rgba(245, 184, 65, 0.65)",
                boxShadow: "0 24px 64px rgba(0,0,0,0.75)",
              }}
            >
              <Video
                src={staticFile(`clips/${clipFile}`)}
                style={{ width: "100%", height: "100%", objectFit: "cover" }}
                muted
              />
            </div>
          </div>

          <div
            style={{
              position: "absolute",
              bottom: 14,
              left: 16,
              right: 16,
              background: "rgba(5, 12, 34, 0.92)",
              borderRadius: 14,
              padding: "10px 14px",
              border: "1px solid rgba(255,255,255,0.18)",
            }}
          >
            <div style={{ fontFamily: DISPLAY_FONT, fontSize: 18, color: "#F5B841" }}>{p.title}</div>
            <div style={{ fontFamily: BODY_FONT, fontSize: 13, color: "#C5D4F6" }}>{p.subtitle}</div>
          </div>
        </div>
      ))}
    </AbsoluteFill>
  );
};
