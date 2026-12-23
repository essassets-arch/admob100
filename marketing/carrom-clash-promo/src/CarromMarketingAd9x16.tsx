import React from "react";
import {
  AbsoluteFill,
  Audio,
  Img,
  interpolate,
  OffthreadVideo,
  Sequence,
  spring,
  staticFile,
  useCurrentFrame,
  useVideoConfig,
} from "remotion";
import { AnimatedCursorTap } from "./AnimatedCursorTap";
import { CapCutCaptions, CaptionStylePreset, WordTiming } from "./CapCutCaptions";
import { BODY_FONT, DISPLAY_FONT, MONO_FONT, useCarromFontsLoaded } from "./Fonts";
import { StickyHookSticker } from "./StickyHookSticker";

export interface UgcBeatProp {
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

export interface CarromMarketingAd9x16Props {
  totalDurationSec: number;
  audioMixFile: string;
  captionStyle: CaptionStylePreset;
  beats: UgcBeatProp[];
}

const MythBusterBadge: React.FC<{ relSec: number; fps: number }> = ({ relSec, fps }) => {
  const showMyth = relSec < 1.38;
  const f = Math.max(0, Math.round(relSec * fps));
  const fFlip = Math.max(0, Math.round((relSec - 1.38) * fps));
  const enter = spring({ frame: f, fps, config: { damping: 14, stiffness: 250 } });
  const flipPop = spring({ frame: fFlip, fps, config: { damping: 13, stiffness: 260 } });

  return (
    <div
      style={{
        position: "absolute",
        left: 28,
        right: 28,
        top: 718,
        zIndex: 32,
        display: "flex",
        justifyContent: "center",
        pointerEvents: "none",
      }}
    >
      {showMyth ? (
        <div
          style={{
            display: "flex",
            alignItems: "center",
            gap: 12,
            background: "rgba(32, 10, 18, 0.94)",
            border: "2.5px solid #F04438",
            borderRadius: 18,
            padding: "12px 24px",
            boxShadow: "0 14px 32px rgba(0,0,0,0.72)",
            transform: `scale(${interpolate(enter, [0, 1], [0.85, 1])})`,
          }}
        >
          <svg width="30" height="30" viewBox="0 0 24 24" fill="none">
            <circle cx="12" cy="12" r="10" fill="#F04438" />
            <path d="M8 8L16 16M16 8L8 16" stroke="#FFFFFF" strokeWidth="2.6" strokeLinecap="round" />
          </svg>
          <span
            style={{
              fontFamily: DISPLAY_FONT,
              fontSize: 27,
              color: "#FDA29B",
              textDecoration: "line-through",
              textDecorationThickness: "3px",
              letterSpacing: "0.02em",
            }}
          >
            PAY-TO-WIN BOOSTED STATS
          </span>
        </div>
      ) : (
        <div
          style={{
            display: "flex",
            alignItems: "center",
            gap: 12,
            background: "linear-gradient(180deg, rgba(16, 128, 74, 0.96) 0%, rgba(9, 86, 48, 0.98) 100%)",
            border: "2.5px solid #6CE9A6",
            borderRadius: 18,
            padding: "12px 26px",
            boxShadow: "0 16px 36px rgba(0,0,0,0.78), 0 0 28px rgba(50, 213, 119, 0.25)",
            transform: `scale(${interpolate(flipPop, [0, 1], [0.82, 1])})`,
          }}
        >
          <svg width="30" height="30" viewBox="0 0 24 24" fill="none">
            <circle cx="12" cy="12" r="10" fill="#32D577" />
            <path d="M7.5 12.2L10.6 15.2L16.8 8.8" stroke="#062815" strokeWidth="2.8" strokeLinecap="round" strokeLinejoin="round" />
          </svg>
          <span
            style={{
              fontFamily: DISPLAY_FONT,
              fontSize: 28,
              color: "#FFFFFF",
              letterSpacing: "0.03em",
            }}
          >
            100% EQUAL WEIGHT • PURE SKILL
          </span>
        </div>
      )}
    </div>
  );
};

export const CarromMarketingAd9x16: React.FC<CarromMarketingAd9x16Props> = ({
  audioMixFile,
  captionStyle,
  beats,
}) => {
  useCarromFontsLoaded();
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const nowSec = frame / fps;

  const activeBeat =
    beats.find((b) => nowSec >= b.startSec && nowSec < b.endSec) ?? beats[beats.length - 1];

  const hookBeat = beats[0];
  const splitBeat = beats[1];
  const brollBeats = beats.filter((b) => b.mode === "broll-full");
  const ctaTalkBeat = beats.find((b) => b.mode === "creator-cta")!;
  const endcardBeat = beats.find((b) => b.mode === "endcard")!;

  const allGroups = beats.filter((b) => b.words.length > 0).map((b) => b.words);

  // Beat transitions & micro zooms
  const relInBeat = Math.max(0, nowSec - activeBeat.startSec);
  const punchZoom =
    activeBeat.id === "ugc-hook"
      ? interpolate(nowSec, [0, 2.7, 2.95, 4.18], [1.0, 1.03, 1.1, 1.07], {
          extrapolateLeft: "clamp",
          extrapolateRight: "clamp",
        })
      : activeBeat.id === "ugc-break"
      ? interpolate(relInBeat, [0, 0.42, 0.85, 1.4], [1.0, 1.02, 1.1, 1.03], {
          extrapolateRight: "clamp",
        })
      : activeBeat.id === "ugc-queen-cover"
      ? interpolate(relInBeat, [0, 0.65, 1.25, 2.2], [1.0, 1.08, 1.02, 1.08], {
          extrapolateRight: "clamp",
        })
      : 1.0 + Math.min(0.05, relInBeat * 0.02);

  const glowPulse = 0.85 + 0.15 * Math.sin(nowSec * 2.8);
  const pillSpring = spring({
    frame: Math.max(0, frame - Math.round(activeBeat.startSec * fps)),
    fps,
    config: { damping: 16, stiffness: 230 },
  });

  const endRelFrame = Math.max(0, frame - Math.round(endcardBeat.startSec * fps));
  const ctaPop = spring({
    frame: endRelFrame,
    fps,
    config: { damping: 14, stiffness: 185 },
  });

  return (
    <AbsoluteFill style={{ backgroundColor: "#06102B", overflow: "hidden" }}>
      {/* Unified 4-Track Master Mix (Voice + Sidechain Club Groove + Carrom SFX + Room Tone) */}
      <Audio src={staticFile(audioMixFile)} volume={1} />

      {/* 1. SCENE: CREATOR HOOK FULL-SCREEN (0.00 -> 4.18s) */}
      <Sequence
        from={Math.round(hookBeat.startSec * fps)}
        durationInFrames={Math.ceil((hookBeat.endSec - hookBeat.startSec) * fps)}
      >
        <AbsoluteFill style={{ backgroundColor: "#090B12", overflow: "hidden" }}>
          <OffthreadVideo
            src={staticFile("clips9x16/ugc_hook_talk.mp4")}
            muted
            style={{
              width: "100%",
              height: "100%",
              objectFit: "cover",
              objectPosition: "50% 24%",
              transform: `scale(${punchZoom})`,
              transformOrigin: "50% 34%",
            }}
          />
          <div
            style={{
              position: "absolute",
              inset: 0,
              background:
                "linear-gradient(180deg, rgba(6,10,24,0.28) 0%, transparent 26%, transparent 68%, rgba(6,12,30,0.72) 100%)",
              pointerEvents: "none",
            }}
          />
        </AbsoluteFill>
      </Sequence>

      {/* Native Reels Top Sticky Hook Sticker over Scene 1 */}
      <StickyHookSticker
        lines={["Stop buying boosted strikers", "in Carrom apps"]}
        accentWord="boosted"
        startSec={0.04}
        endSec={4.06}
        topPx={128}
      />

      {/* 2. SCENE: 40/60 SPLIT-SCREEN MYTH-BUSTER (4.18 -> 7.22s) */}
      <Sequence
        from={Math.round(splitBeat.startSec * fps)}
        durationInFrames={Math.ceil((splitBeat.endSec - splitBeat.startSec) * fps)}
      >
        <AbsoluteFill style={{ backgroundColor: "#06102B", overflow: "hidden" }}>
          {/* Top 40%: Lip-synced Creator continuing seamlessly from Hook */}
          <div
            style={{
              position: "absolute",
              top: 0,
              left: 0,
              right: 0,
              height: 750,
              overflow: "hidden",
              borderBottom: "4px solid #F5B841",
              boxShadow: "0 12px 30px rgba(0,0,0,0.72)",
              zIndex: 10,
            }}
          >
            <OffthreadVideo
              src={staticFile("clips9x16/ugc_hook_talk.mp4")}
              startFrom={Math.round(splitBeat.startSec * 60)}
              muted
              style={{
                width: "100%",
                height: "100%",
                objectFit: "cover",
                objectPosition: "50% 13%",
                transform: `scale(${1.03 + Math.max(0, nowSec - splitBeat.startSec) * 0.01})`,
                transformOrigin: "50% 22%",
              }}
            />
            <div
              style={{
                position: "absolute",
                top: 96,
                left: 44,
                background: "rgba(6, 16, 43, 0.86)",
                border: "1.5px solid rgba(245, 184, 65, 0.72)",
                borderRadius: 999,
                padding: "7px 20px",
                fontFamily: MONO_FONT,
                fontSize: 20,
                color: "#F5B841",
                letterSpacing: "0.08em",
              }}
            >
              FAIR PLAY CHECK
            </div>
          </div>

          {/* Seam-Locked Red-X Myth Buster -> Emerald Equal Weight Verification Pill */}
          <MythBusterBadge relSec={Math.max(0, nowSec - splitBeat.startSec)} fps={fps} />

          {/* Middle Panel: Live Equal-Weight Armory Footage cleanly clear of bottom lower-safe captions */}
          <div
            style={{
              position: "absolute",
              top: 754,
              left: 0,
              right: 0,
              bottom: 0,
              background: "linear-gradient(180deg, #09173E 0%, #050C22 100%)",
              display: "flex",
              justifyContent: "center",
              alignItems: "flex-start",
              paddingTop: 34,
              zIndex: 8,
            }}
          >
            <div
              style={{
                position: "relative",
                width: 780,
                height: 670,
                borderRadius: 34,
                overflow: "hidden",
                border: "3px solid rgba(50, 213, 119, 0.75)",
                boxShadow: "0 24px 60px rgba(0,0,0,0.86), 0 0 38px rgba(50,213,119,0.20)",
              }}
            >
              <OffthreadVideo
                src={staticFile("clips16x9/ui_03_armory_equal.mp4")}
                startFrom={Math.round((splitBeat.clipStartSec ?? 0) * 60)}
                playbackRate={splitBeat.clipRate ?? 0.52}
                muted
                style={{
                  width: "100%",
                  height: "1170px",
                  objectFit: "cover",
                  objectPosition: "50% 0%",
                }}
              />
            </div>
          </div>
        </AbsoluteFill>
      </Sequence>

      {/* 3-7. SCENES: LIVE FRAMED MOBILE GAMEPLAY PROOF (7.22 -> 15.98s) */}
      {activeBeat.mode === "broll-full" && (
        <AbsoluteFill style={{ zIndex: 12 }}>
          {/* Royal Sapphire Arena Backdrop */}
          <AbsoluteFill>
            <Img
              src={staticFile("art/bg_royal_lobby.png")}
              style={{
                width: "100%",
                height: "100%",
                objectFit: "cover",
                opacity: 0.45,
                transform: `scale(${1.05 + 0.02 * Math.sin(nowSec * 0.9)})`,
              }}
            />
            <div
              style={{
                position: "absolute",
                inset: 0,
                background:
                  "radial-gradient(circle at 48% 44%, rgba(28, 72, 178, 0.36) 0%, rgba(6, 16, 43, 0.92) 74%, rgba(4, 9, 26, 0.98) 100%)",
              }}
            />
            <div
              style={{
                position: "absolute",
                top: 280,
                left: 140,
                width: 720,
                height: 720,
                borderRadius: "50%",
                background: `radial-gradient(circle, rgba(245, 184, 65, ${0.14 * glowPulse}) 0%, transparent 72%)`,
              }}
            />
          </AbsoluteFill>

          {/* Compact High-Contrast Top Feature Pill (Safe y=108px) */}
          <div
            style={{
              position: "absolute",
              top: 108,
              left: 56,
              right: 110,
              display: "flex",
              justifyContent: "center",
              zIndex: 42,
              transform: `translateY(${interpolate(pillSpring, [0, 1], [-12, 0])}px) scale(${interpolate(
                pillSpring,
                [0, 1],
                [0.92, 1]
              )})`,
            }}
          >
            <div
              style={{
                background: "linear-gradient(180deg, rgba(19, 49, 122, 0.95) 0%, rgba(9, 24, 66, 0.97) 100%)",
                color: "#F5B841",
                fontFamily: MONO_FONT,
                fontSize: 22,
                letterSpacing: "0.08em",
                padding: "10px 28px",
                borderRadius: 999,
                border: "2px solid rgba(245, 184, 65, 0.65)",
                boxShadow: "0 6px 0 #050D24, 0 14px 28px rgba(0,0,0,0.62)",
              }}
            >
              {activeBeat.featurePill}
            </div>
          </div>

          {/* Crisp Framed 2:3 Portrait Gameplay Container inside TikTok/Reels Safe Bounds */}
          <div
            style={{
              position: "absolute",
              top: 342,
              left: 66,
              width: 870,
              height: 1305,
              borderRadius: 38,
              overflow: "hidden",
              border: "4px solid rgba(245, 184, 65, 0.78)",
              boxShadow:
                "0 0 0 1.5px rgba(255,255,255,0.14), 0 30px 76px rgba(0,0,0,0.88), 0 0 42px rgba(245,184,65,0.18)",
              backgroundColor: "#081436",
              zIndex: 20,
            }}
          >
            <div
              style={{
                width: "100%",
                height: "100%",
                transform: `scale(${punchZoom})`,
                transformOrigin: "50% 48%",
              }}
            >
              {brollBeats.map((b) => (
                <Sequence
                  key={b.id}
                  from={Math.round(b.startSec * fps)}
                  durationInFrames={Math.ceil((b.endSec - b.startSec) * fps)}
                >
                  <OffthreadVideo
                    src={staticFile(b.clipFile!)}
                    startFrom={Math.round((b.clipStartSec ?? 0) * 60)}
                    playbackRate={b.clipRate ?? 1}
                    muted
                    style={{ width: "100%", height: "100%", objectFit: "cover" }}
                  />
                </Sequence>
              ))}
            </div>

            {/* Cyan Cursor Tap over PASS & PLAY 1v1 inside Offline Modes Modal */}
            <AnimatedCursorTap x={435} y={495} tapAtSec={12.6} accentColor="#22D3EE" />
          </div>

          {/* Subtle Compact Club Watermark Strip Safely Below Bezel */}
          <div
            style={{
              position: "absolute",
              bottom: 112,
              left: 66,
              right: 124,
              display: "flex",
              justifyContent: "space-between",
              alignItems: "center",
              zIndex: 35,
            }}
          >
            <div style={{ display: "flex", alignItems: "center", gap: 12 }}>
              <Img
                src={staticFile("art/piece_queen_crimson.png")}
                style={{ width: 42, height: 42, objectFit: "contain" }}
              />
              <span style={{ fontFamily: DISPLAY_FONT, fontSize: 26, color: "#FFFFFF", letterSpacing: "0.02em" }}>
                CARROM CLASH
              </span>
            </div>
            <div
              style={{
                background: "rgba(50, 213, 119, 0.16)",
                border: "1.5px solid #32D577",
                borderRadius: 999,
                padding: "6px 16px",
                fontFamily: MONO_FONT,
                fontSize: 18,
                color: "#6CE9A6",
              }}
            >
              FREE TO PLAY
            </div>
          </div>
        </AbsoluteFill>
      )}

      {/* 8. SCENE: RETURNING LIP-SYNCED CREATOR CLOSE (15.98 -> 18.42s) */}
      <Sequence
        from={Math.round(ctaTalkBeat.startSec * fps)}
        durationInFrames={Math.ceil((ctaTalkBeat.endSec - ctaTalkBeat.startSec) * fps)}
      >
        <AbsoluteFill style={{ backgroundColor: "#080C18", overflow: "hidden", zIndex: 18 }}>
          <OffthreadVideo
            src={staticFile("clips9x16/ugc_cta_talk.mp4")}
            muted
            style={{
              width: "100%",
              height: "100%",
              objectFit: "cover",
              objectPosition: "50% 22%",
              transform: `scale(${1.02 + Math.max(0, nowSec - ctaTalkBeat.startSec) * 0.025})`,
              transformOrigin: "50% 34%",
            }}
          />
          <div
            style={{
              position: "absolute",
              inset: 0,
              background:
                "linear-gradient(180deg, rgba(6,16,43,0.38) 0%, transparent 25%, transparent 66%, rgba(6,16,43,0.84) 100%)",
              pointerEvents: "none",
            }}
          />
          {/* Clean authentic native top pill matching Hook styling (no pasted ceiling props) */}
          <div
            style={{
              position: "absolute",
              top: 118,
              left: 0,
              right: 0,
              display: "flex",
              justifyContent: "center",
              pointerEvents: "none",
            }}
          >
            <div
              style={{
                display: "flex",
                alignItems: "center",
                gap: 12,
                background: "rgba(6, 16, 43, 0.88)",
                border: "2px solid rgba(245, 184, 65, 0.82)",
                borderRadius: 999,
                padding: "10px 26px",
                boxShadow: "0 12px 30px rgba(0,0,0,0.58)",
              }}
            >
              <span style={{ fontFamily: DISPLAY_FONT, fontSize: 26, color: "#FFFFFF", letterSpacing: "0.03em" }}>
                CARROM CLASH
              </span>
              <span style={{ fontFamily: MONO_FONT, fontSize: 20, color: "#32D577" }}>
                FREE • ANDROID & IOS
              </span>
            </div>
          </div>
        </AbsoluteFill>
      </Sequence>

      {/* WORD-LOCKED CAPCUT CAPTIONS ACROSS SCENES 1-8 */}
      {activeBeat.mode !== "endcard" && (
        <CapCutCaptions
          groups={allGroups}
          lang="en"
          stylePreset={captionStyle}
          placement={activeBeat.captionPlacement}
          highlightColor="#FACC15"
          emphasisColor="#22D3EE"
        />
      )}

      {/* 9. SCENE: HERO STORE ENDCARD (18.42 -> 22.00s) */}
      <Sequence
        from={Math.round(endcardBeat.startSec * fps)}
        durationInFrames={Math.ceil((endcardBeat.endSec - endcardBeat.startSec) * fps)}
      >
        <AbsoluteFill
          style={{
            backgroundColor: "#06102B",
            display: "flex",
            flexDirection: "column",
            alignItems: "center",
            justifyContent: "center",
            zIndex: 35,
          }}
        >
          <AbsoluteFill style={{ zIndex: 0, pointerEvents: "none" }}>
            <Img
              src={staticFile("art/hero_carrom_club_angled.png")}
              style={{ width: "100%", height: "100%", objectFit: "cover", opacity: 0.44 }}
            />
            <Img
              src={staticFile("art/bg_victory_sunburst.png")}
              style={{
                width: "100%",
                height: "100%",
                objectFit: "cover",
                opacity: 0.42,
                mixBlendMode: "screen",
              }}
            />
            <div
              style={{
                position: "absolute",
                inset: 0,
                background:
                  "linear-gradient(180deg, rgba(6,16,43,0.90) 0%, rgba(11,29,76,0.52) 45%, rgba(5,12,33,0.94) 100%)",
              }}
            />
          </AbsoluteFill>

          <div
            style={{
              position: "relative",
              zIndex: 5,
              width: "100%",
              display: "flex",
              flexDirection: "column",
              alignItems: "center",
            }}
          >
            {/* 3D Trophy & Striker Duet */}
            <div
              style={{
                position: "relative",
                width: 680,
                height: 410,
                display: "flex",
                justifyContent: "center",
                alignItems: "center",
                transform: `scale(${interpolate(ctaPop, [0, 1], [0.76, 1])})`,
              }}
            >
              <Img
                src={staticFile("art/char_01_arjun_striker.png")}
                style={{
                  position: "absolute",
                  left: 16,
                  bottom: 10,
                  width: 190,
                  height: 280,
                  objectFit: "contain",
                  transform: `translateY(${Math.sin(nowSec * 3.0) * 6}px)`,
                  filter: "drop-shadow(0 20px 30px rgba(0,0,0,0.8))",
                }}
              />
              <Img
                src={staticFile("art/char_04_zara_blitz.png")}
                style={{
                  position: "absolute",
                  right: 16,
                  bottom: 10,
                  width: 190,
                  height: 280,
                  objectFit: "contain",
                  transform: `translateY(${Math.cos(nowSec * 3.0) * 6}px)`,
                  filter: "drop-shadow(0 20px 30px rgba(0,0,0,0.8))",
                }}
              />
              <Img
                src={staticFile("art/icon_trophy_arena.png")}
                style={{
                  width: 340,
                  height: 340,
                  objectFit: "contain",
                  filter: "drop-shadow(0 26px 46px rgba(0,0,0,0.88))",
                }}
              />
            </div>

            <div
              style={{
                fontFamily: DISPLAY_FONT,
                fontSize: 94,
                lineHeight: 0.96,
                color: "#FFFFFF",
                textAlign: "center",
                marginTop: 14,
                textShadow: "0 10px 28px rgba(0,0,0,0.92)",
              }}
            >
              CARROM CLASH
            </div>
            <div
              style={{
                fontFamily: MONO_FONT,
                fontSize: 28,
                letterSpacing: "0.28em",
                color: "#FFE26B",
                marginTop: 10,
              }}
            >
              CLUB TOUR
            </div>

            <div style={{ display: "flex", flexWrap: "wrap", justifyContent: "center", gap: 12, marginTop: 26, maxWidth: 880 }}>
              {["EQUAL STRIKER WEIGHT", "1v1 & 2v2 ONLINE", "20 TRICK SHOTS", "PLAY VS COMPUTER"].map((chip) => (
                <div
                  key={chip}
                  style={{
                    fontFamily: BODY_FONT,
                    fontSize: 20,
                    color: "#FFFFFF",
                    background: "rgba(11, 30, 80, 0.92)",
                    border: "2px solid rgba(245, 184, 65, 0.72)",
                    padding: "9px 18px",
                    borderRadius: 999,
                  }}
                >
                  {chip}
                </div>
              ))}
            </div>

            <div
              style={{
                marginTop: 34,
                padding: "22px 72px",
                borderRadius: 28,
                background: "linear-gradient(180deg, #32D577 0%, #1CA352 100%)",
                border: "2px solid #80F2AD",
                boxShadow: "0 10px 0 #106A34, 0 24px 48px rgba(0,0,0,0.74)",
                transform: `scale(${1 + 0.024 * Math.sin(nowSec * 6.5)})`,
              }}
            >
              <span
                style={{
                  fontFamily: DISPLAY_FONT,
                  fontSize: 44,
                  color: "#FFFFFF",
                  letterSpacing: "0.04em",
                  textShadow: "0 3px 0 #0D572A",
                }}
              >
                PLAY FREE NOW
              </span>
            </div>

            <div style={{ display: "flex", gap: 16, marginTop: 24 }}>
              {["GET IT ON GOOGLE PLAY", "DOWNLOAD ON APP STORE"].map((store) => (
                <div
                  key={store}
                  style={{
                    background: "rgba(7, 17, 46, 0.95)",
                    border: "2px solid rgba(255,255,255,0.48)",
                    borderRadius: 14,
                    padding: "11px 22px",
                    fontFamily: MONO_FONT,
                    fontSize: 18,
                    color: "#FFFFFF",
                  }}
                >
                  {store}
                </div>
              ))}
            </div>
          </div>
        </AbsoluteFill>
      </Sequence>
    </AbsoluteFill>
  );
};
