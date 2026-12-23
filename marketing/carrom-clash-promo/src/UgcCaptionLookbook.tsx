import React from "react";
import { AbsoluteFill, Img, OffthreadVideo, staticFile } from "remotion";
import { CapCutCaptions, CaptionStylePreset, WordTiming } from "./CapCutCaptions";
import { BODY_FONT, DISPLAY_FONT, MONO_FONT, useCarromFontsLoaded } from "./Fonts";
import { StickyHookSticker } from "./StickyHookSticker";
import type { UgcBeatProp } from "./CarromMarketingAd9x16";

export interface UgcLookbookProps {
  beats: UgcBeatProp[];
}

const PRESETS: Array<{ id: CaptionStylePreset; title: string; badge: string }> = [
  { id: "highlight-box", title: "TRY A · HIGHLIGHT BOX", badge: "Reels / Shorts Viral Punch" },
  { id: "frosted-glass-pill", title: "TRY B · FROSTED PILL", badge: "Clean Club Studio Glass" },
  { id: "kinetic-duo", title: "TRY C · KINETIC STROKE", badge: "Zero-Box Native Editorial" },
];

export const UgcCaptionLookbook: React.FC<UgcLookbookProps> = ({ beats }) => {
  useCarromFontsLoaded();
  const groups: WordTiming[][] = beats.filter((b) => b.words.length > 0).map((b) => b.words);

  // Showcase TWO signature moments per style: Talking Hook (1.60s) & Queen Gameplay Upper-Demo (9.15s)
  const hookTime = 1.6;
  const splitTime = 5.65;
  const queenTime = 9.15;

  return (
    <AbsoluteFill
      style={{
        backgroundColor: "#040919",
        padding: 34,
        display: "flex",
        flexDirection: "column",
        gap: 20,
      }}
    >
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <div>
          <div style={{ fontFamily: MONO_FONT, fontSize: 16, letterSpacing: "0.14em", color: "#F5B841" }}>
            CARROM CLASH • 3-TRY CAPTION & PLACEMENT LOOKBOOK (HOOK / SPLIT-SEAM / UPPER-DEMO)
          </div>
          <div style={{ fontFamily: DISPLAY_FONT, fontSize: 32, color: "#FFFFFF", marginTop: 4 }}>
            Side-by-Side Legibility & Safe-Zone Verification Before Full Render
          </div>
        </div>
        <div
          style={{
            fontFamily: BODY_FONT,
            fontSize: 16,
            color: "#D0DDF8",
            background: "rgba(18, 43, 107, 0.72)",
            border: "1.5px solid rgba(245, 184, 65, 0.55)",
            padding: "10px 18px",
            borderRadius: 12,
          }}
        >
          Actual AI Creator + Live Split-Screen + Real 9:16 Gameplay Stills
        </div>
      </div>

      {/* 3 Columns: Try A / Try B / Try C, each showing a 9:16 card for Talking Hook + 40/60 Split + Gameplay */}
      <div style={{ display: "flex", gap: 28, flex: 1, justifyContent: "space-between", alignItems: "stretch" }}>
        {PRESETS.map((p) => (
          <div
            key={p.id}
            style={{
              flex: 1,
              backgroundColor: "#0B1638",
              borderRadius: 24,
              border: "2px solid rgba(255,255,255,0.16)",
              padding: 16,
              display: "flex",
              flexDirection: "column",
              gap: 12,
            }}
          >
            <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
              <span style={{ fontFamily: DISPLAY_FONT, fontSize: 22, color: "#F5B841" }}>{p.title}</span>
              <span style={{ fontFamily: BODY_FONT, fontSize: 14, color: "#9BB1DC" }}>{p.badge}</span>
            </div>

            {/* Row of 2 scaled 9:16 phone viewports: Talking Hook (left) & Split/Gameplay (right) */}
            <div style={{ display: "flex", gap: 14, flex: 1, justifyContent: "center", alignItems: "center" }}>
              {/* Phone 1: Talking Hook @ 1.60s */}
              <div
                style={{
                  position: "relative",
                  width: 282,
                  height: 501,
                  borderRadius: 22,
                  overflow: "hidden",
                  border: "2px solid rgba(245,184,65,0.65)",
                  backgroundColor: "#06102B",
                }}
              >
                <div
                  style={{
                    position: "absolute",
                    left: 0,
                    top: 0,
                    width: 1080,
                    height: 1920,
                    transform: "scale(0.261)",
                    transformOrigin: "top left",
                  }}
                >
                  <OffthreadVideo
                    src={staticFile("clips9x16/ugc_hook_talk.mp4")}
                    startFrom={Math.round(hookTime * 60)}
                    muted
                    style={{ width: "100%", height: "100%", objectFit: "cover", objectPosition: "50% 24%" }}
                  />
                  <div style={{ position: "absolute", top: 128, left: 0, right: 0, display: "flex", justifyContent: "center" }}>
                    <div style={{ maxWidth: 820, backgroundColor: "#FFFFFF", borderRadius: 24, padding: "16px 30px" }}>
                      <div style={{ fontFamily: BODY_FONT, fontSize: 31, fontWeight: 900, color: "#0B1530", textAlign: "center" }}>
                        Stop buying boosted strikers
                      </div>
                      <div style={{ fontFamily: DISPLAY_FONT, fontSize: 36, fontWeight: 900, color: "#0B1530", textAlign: "center" }}>
                        in Carrom apps
                      </div>
                    </div>
                  </div>
                  <CapCutCaptions
                    groups={groups}
                    lang="en"
                    stylePreset={p.id}
                    placement="lower-safe"
                    highlightColor="#FACC15"
                    emphasisColor="#22D3EE"
                    previewTimeSec={hookTime}
                  />
                </div>
              </div>

              {/* Phone 2: 40/60 Split-Screen @ 5.65s */}
              <div
                style={{
                  position: "relative",
                  width: 282,
                  height: 501,
                  borderRadius: 22,
                  overflow: "hidden",
                  border: "2px solid rgba(50,213,119,0.65)",
                  backgroundColor: "#06102B",
                }}
              >
                <div
                  style={{
                    position: "absolute",
                    left: 0,
                    top: 0,
                    width: 1080,
                    height: 1920,
                    transform: "scale(0.261)",
                    transformOrigin: "top left",
                  }}
                >
                  <div style={{ position: "absolute", top: 0, left: 0, right: 0, height: 750, overflow: "hidden", borderBottom: "4px solid #F5B841" }}>
                    <OffthreadVideo
                      src={staticFile("clips9x16/ugc_hook_talk.mp4")}
                      startFrom={Math.round(splitTime * 60)}
                      muted
                      style={{ width: "100%", height: "100%", objectFit: "cover", objectPosition: "50% 18%" }}
                    />
                  </div>
                  <div style={{ position: "absolute", left: 28, right: 28, top: 710, zIndex: 32, display: "flex", justifyContent: "center" }}>
                    <div style={{ display: "flex", alignItems: "center", gap: 12, background: "linear-gradient(180deg, rgba(16, 128, 74, 0.96) 0%, rgba(9, 86, 48, 0.98) 100%)", border: "2.5px solid #6CE9A6", borderRadius: 18, padding: "12px 26px" }}>
                      <span style={{ fontFamily: DISPLAY_FONT, fontSize: 28, color: "#FFFFFF" }}>100% EQUAL WEIGHT • PURE SKILL</span>
                    </div>
                  </div>
                  <div style={{ position: "absolute", top: 754, left: 0, right: 0, bottom: 0, background: "#06102B", display: "flex", justifyContent: "center", paddingTop: 34 }}>
                    <div style={{ width: 780, height: 670, borderRadius: 34, overflow: "hidden", border: "3px solid #32D577" }}>
                      <OffthreadVideo
                        src={staticFile("clips16x9/ui_03_armory_equal.mp4")}
                        startFrom={24}
                        muted
                        style={{ width: "100%", height: 1170, objectFit: "cover", objectPosition: "50% 0%" }}
                      />
                    </div>
                  </div>
                  <CapCutCaptions
                    groups={groups}
                    lang="en"
                    stylePreset={p.id}
                    placement="lower-safe"
                    highlightColor="#FACC15"
                    emphasisColor="#22D3EE"
                    previewTimeSec={splitTime}
                  />
                </div>
              </div>
            </div>

            {/* Row 2: Wide center preview of Gameplay Upper-Demo @ 9.15s */}
            <div style={{ display: "flex", justifyContent: "center" }}>
              <div
                style={{
                  position: "relative",
                  width: 224,
                  height: 398,
                  borderRadius: 18,
                  overflow: "hidden",
                  border: "2px solid rgba(34,211,238,0.65)",
                  backgroundColor: "#06102B",
                }}
              >
                <div
                  style={{
                    position: "absolute",
                    left: 0,
                    top: 0,
                    width: 1080,
                    height: 1920,
                    transform: "scale(0.2074)",
                    transformOrigin: "top left",
                  }}
                >
                  <Img src={staticFile("art/bg_royal_lobby.png")} style={{ width: "100%", height: "100%", objectFit: "cover", opacity: 0.4 }} />
                  <div style={{ position: "absolute", top: 342, left: 66, width: 870, height: 1305, borderRadius: 38, overflow: "hidden", border: "4px solid rgba(245,184,65,0.78)" }}>
                    <OffthreadVideo
                      src={staticFile("clips9x16/v_02_cut_queen_cover.mp4")}
                      startFrom={72}
                      muted
                      style={{ width: "100%", height: "100%", objectFit: "cover" }}
                    />
                  </div>
                  <CapCutCaptions
                    groups={groups}
                    lang="en"
                    stylePreset={p.id}
                    placement="upper-demo"
                    highlightColor="#FACC15"
                    emphasisColor="#22D3EE"
                    previewTimeSec={queenTime}
                  />
                </div>
              </div>
            </div>
          </div>
        ))}
      </div>
    </AbsoluteFill>
  );
};
