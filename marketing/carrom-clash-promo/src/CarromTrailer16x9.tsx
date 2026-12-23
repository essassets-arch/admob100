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
import { BODY_FONT, DISPLAY_FONT, MONO_FONT, useCarromFontsLoaded } from "./Fonts";

export interface Trailer16x9Props {
  audioMixFile?: string;
}

const PhoneMockup: React.FC<{
  children: React.ReactNode;
  width?: number;
  borderColor?: string;
  glowColor?: string;
  tiltDeg?: number;
}> = ({
  children,
  width = 450,
  borderColor = "rgba(245, 184, 65, 0.85)",
  glowColor = "rgba(245, 184, 65, 0.25)",
  tiltDeg = 0,
}) => {
  const innerWidth = width - 16;
  const innerHeight = Math.round((innerWidth * 16) / 9);
  const height = innerHeight + 16;
  return (
    <div
      style={{
        width,
        height,
        borderRadius: 30,
        padding: 8,
        background: "linear-gradient(155deg, #274B9E 0%, #0A173B 55%, #1A377C 100%)",
        border: `3px solid ${borderColor}`,
        boxShadow: `0 30px 70px rgba(0,0,0,0.85), 0 0 48px ${glowColor}, inset 0 1px 0 rgba(255,255,255,0.28)`,
        transform: tiltDeg !== 0 ? `perspective(1200px) rotateY(${tiltDeg}deg)` : undefined,
        flexShrink: 0,
      }}
    >
      <div
        style={{
          width: innerWidth,
          height: innerHeight,
          borderRadius: 18,
          overflow: "hidden",
          backgroundColor: "#06102B",
          position: "relative",
        }}
      >
        {children}
      </div>
    </div>
  );
};

const MacroCalloutPlate: React.FC<{
  kicker: string;
  headline: string;
  accentHex?: string;
  relFrame: number;
  fps: number;
}> = ({ kicker, headline, accentHex = "#F5B841", relFrame, fps }) => {
  const pop = spring({
    frame: Math.max(0, relFrame),
    fps,
    config: { damping: 14, stiffness: 220 },
  });
  return (
    <div
      style={{
        position: "absolute",
        left: 72,
        bottom: 64,
        zIndex: 40,
        transform: `translateY(${interpolate(pop, [0, 1], [34, 0])}px) scale(${interpolate(pop, [0, 1], [0.92, 1])})`,
        opacity: interpolate(Math.max(0, relFrame), [0, 6], [0, 1], { extrapolateRight: "clamp" }),
      }}
    >
      <div
        style={{
          display: "inline-flex",
          flexDirection: "column",
          gap: 6,
          background: "linear-gradient(135deg, rgba(6, 16, 43, 0.90) 0%, rgba(12, 30, 74, 0.86) 100%)",
          borderLeft: `6px solid ${accentHex}`,
          borderTop: "1px solid rgba(255,255,255,0.18)",
          borderRight: "1px solid rgba(255,255,255,0.12)",
          borderBottom: "1px solid rgba(255,255,255,0.08)",
          borderRadius: "6px 20px 20px 6px",
          padding: "18px 34px 20px 28px",
          boxShadow: "0 20px 44px rgba(0,0,0,0.72)",
          backdropFilter: "blur(8px)",
        }}
      >
        <span
          style={{
            fontFamily: MONO_FONT,
            fontSize: 19,
            letterSpacing: "0.18em",
            color: accentHex,
          }}
        >
          {kicker}
        </span>
        <span
          style={{
            fontFamily: DISPLAY_FONT,
            fontSize: 48,
            lineHeight: 1.05,
            color: "#FFFFFF",
            letterSpacing: "0.015em",
            textShadow: "0 4px 16px rgba(0,0,0,0.8)",
          }}
        >
          {headline}
        </span>
      </div>
    </div>
  );
};

export const CarromTrailer16x9: React.FC<Trailer16x9Props> = ({
  audioMixFile = "audio/carrom_trailer_16x9_mix.wav",
}) => {
  useCarromFontsLoaded();
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const nowSec = frame / fps;

  // 8 Precision-Engineered Beats (52.00s total = 3,120 frames @ 60fps)
  // Beat 1: 0.00 - 4.20s  (0..252)    Full-bleed 1920x1080 Break Shot
  // Beat 2: 4.20 - 11.20s (252..672)  Full-bleed 1920x1080 Dubai Majlis Queen + Cover
  // Beat 3: 11.20 - 17.50s (672..1050) Zero Pay-to-Win Armory Showcase
  // Beat 4: 17.50 - 24.50s (1050..1470) World Club Tour (Mumbai -> Dubai 1,00,000)
  // Beat 5: 24.50 - 32.00s (1470..1920) Online & Offline Play Anywhere (Pass & Play, AI, CAR-XXXX)
  // Beat 6: 32.00 - 39.00s (1920..2340) 20 Trick Shots · Zero Energy Walls
  // Beat 7: 39.00 - 45.80s (2340..2748) Club Social Chai, Lucky Wheel & Victory Crown
  // Beat 8: 45.80 - 52.00s (2748..3120) Championship Finale & Store CTA

  const beat1End = 252;
  const beat2Start = 252;
  const beat2End = 672;
  const beat3Start = 672;
  const beat3End = 1050;
  const beat4Start = 1050;
  const beat4End = 1470;
  const beat5Start = 1470;
  const beat5End = 1920;
  const beat6Start = 1920;
  const beat6SplitStart = 2148; // 35.80s
  const beat6End = 2340;
  const beat7Start = 2340;
  const beat7End = 2748;
  const beat8Start = 2748;

  const isBeat1 = frame < beat1End;
  const isBeat2 = frame >= beat2Start && frame < beat2End;
  const isBeat3 = frame >= beat3Start && frame < beat3End;
  const isBeat4 = frame >= beat4Start && frame < beat4End;
  const isBeat5 = frame >= beat5Start && frame < beat5End;
  const isBeat6Macro = frame >= beat6Start && frame < beat6SplitStart;
  const isBeat6Ui = frame >= beat6SplitStart && frame < beat6End;
  const isBeat7 = frame >= beat7Start && frame < beat7End;
  const isBeat8 = frame >= beat8Start;

  const glowPulse = 0.85 + 0.15 * Math.sin(nowSec * 2.6);

  return (
    <AbsoluteFill style={{ backgroundColor: "#06102B", overflow: "hidden" }}>
      {/* Single Mastered Instrumental + Authentic Carrom SFX Stem (Zero Voiceover) */}
      <Audio src={staticFile(audioMixFile)} volume={1} />

      {/* Global Subtle Ambient Backdrop (visible behind UI studio compositions Beats 3,4,5,6b,7,8) */}
      {!(isBeat1 || isBeat2 || isBeat6Macro) && (
        <AbsoluteFill>
          <Img
            src={staticFile("art/bg_royal_lobby.png")}
            style={{
              width: "100%",
              height: "100%",
              objectFit: "cover",
              opacity: 0.34,
              transform: `scale(${1.04 + 0.015 * Math.sin(nowSec * 0.6)})`,
            }}
          />
          <div
            style={{
              position: "absolute",
              inset: 0,
              background:
                "radial-gradient(circle at 52% 45%, rgba(25, 70, 178, 0.32) 0%, rgba(6, 16, 43, 0.90) 74%, rgba(3, 9, 26, 0.97) 100%)",
            }}
          />
        </AbsoluteFill>
      )}

      {/* Subtle Top-Right Persistent Brand Crest Bug on Gameplay Beats (Beats 1–7) */}
      {!isBeat8 && (
        <div
          style={{
            position: "absolute",
            top: 34,
            right: 48,
            zIndex: 60,
            display: "flex",
            alignItems: "center",
            gap: 12,
            background: "rgba(6, 16, 43, 0.78)",
            border: "1.5px solid rgba(245, 184, 65, 0.55)",
            borderRadius: 999,
            padding: "8px 20px 8px 12px",
            boxShadow: "0 10px 26px rgba(0,0,0,0.5)",
          }}
        >
          <Img src={staticFile("art/icon_club_crest.png")} style={{ width: 34, height: 34, objectFit: "contain" }} />
          <span style={{ fontFamily: MONO_FONT, fontSize: 17, letterSpacing: "0.14em", color: "#FFE26B" }}>
            CARROM CLASH
          </span>
        </div>
      )}

      {/* ========================================================================
          BEAT 1 (0.00s - 4.20s): FULL-BLEED 1920x1080 THUNDER BREAK HOOK
         ======================================================================== */}
      {isBeat1 && (
        <AbsoluteFill>
          <Sequence from={0} durationInFrames={beat1End}>
            <OffthreadVideo
              src={staticFile("clips16x9/macro_01_power_break.mp4")}
              playbackRate={216 / 252}
              style={{
                width: "100%",
                height: "100%",
                objectFit: "cover",
                transform: `scale(${interpolate(frame, [0, 58, 120, 252], [1.03, 1.07, 1.02, 1.0])})`,
              }}
              muted
            />
          </Sequence>
          {/* Impact Kinetic Title after Break Collision (~0.85s) */}
          {frame >= 48 && (
            <MacroCalloutPlate
              kicker="REALISTIC TABLETOP PHYSICS · MUMBAI GYMKHANA"
              headline={frame < 138 ? "STRIKE PURE." : "CLEAR THE BOARD."}
              accentHex="#F5B841"
              relFrame={frame - (frame < 138 ? 48 : 138)}
              fps={fps}
            />
          )}
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 2 (4.20s - 11.20s): DUBAI MAJLIS — PRECISION AIM & QUEEN COVER
         ======================================================================== */}
      {isBeat2 && (
        <AbsoluteFill>
          <Sequence from={beat2Start} durationInFrames={beat2End - beat2Start}>
            <OffthreadVideo
              src={staticFile("clips16x9/macro_02_cut_queen_cover.mp4")}
              playbackRate={336 / 420}
              style={{
                width: "100%",
                height: "100%",
                objectFit: "cover",
                transform: `scale(${interpolate(frame - beat2Start, [0, 120, 250, 420], [1.0, 1.05, 1.03, 1.01])})`,
              }}
              muted
            />
          </Sequence>
          <MacroCalloutPlate
            kicker="DUBAI MAJLIS · 24K BLACK WALNUT"
            headline={
              frame < 362
                ? "LOCK THE CUT ANGLE."
                : frame < 520
                  ? "POCKET THE RED QUEEN."
                  : "COVER TO CLAIM +3."
            }
            accentHex={frame >= 362 && frame < 520 ? "#FF5277" : frame >= 520 ? "#30E682" : "#22D3EE"}
            relFrame={
              frame < 362 ? frame - beat2Start : frame < 520 ? frame - 362 : frame - 520
            }
            fps={fps}
          />
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 3 (11.20s - 17.50s): ZERO PAY-TO-WIN ARMORY SHOWCASE
         ======================================================================== */}
      {isBeat3 && (
        <AbsoluteFill style={{ flexDirection: "row", alignItems: "center", padding: "0 92px", gap: 72 }}>
          {/* Sunburst glow seamlessly spanning canvas behind 3D Strikers */}
          <Img
            src={staticFile("art/bg_victory_sunburst.png")}
            style={{
              position: "absolute",
              inset: 0,
              width: "100%",
              height: "100%",
              objectFit: "cover",
              opacity: 0.18 * glowPulse,
              mixBlendMode: "screen",
              pointerEvents: "none",
            }}
          />

          {/* Left: Real Armory Live Scroll Showcase Phone */}
          <div
            style={{
              transform: `translateY(${interpolate(
                spring({ frame: frame - beat3Start, fps, config: { damping: 14, stiffness: 160 } }),
                [0, 1],
                [50, 0]
              )}px)`,
              zIndex: 10,
            }}
          >
            <PhoneMockup width={440} borderColor="rgba(48, 230, 130, 0.85)" glowColor="rgba(48, 230, 130, 0.22)">
              <Sequence from={beat3Start} durationInFrames={beat3End - beat3Start}>
                <OffthreadVideo
                  src={staticFile("clips16x9/ui_03_armory_equal.mp4")}
                  playbackRate={252 / 378}
                  style={{ width: "100%", height: "100%", objectFit: "contain" }}
                  muted
                />
              </Sequence>
            </PhoneMockup>
          </div>

          {/* Right: Editorial Statement + 4 Real 3D Striker Cutouts */}
          <div style={{ flex: 1, display: "flex", flexDirection: "column", zIndex: 10 }}>
            <div
              style={{
                display: "inline-flex",
                alignSelf: "flex-start",
                background: "rgba(18, 92, 54, 0.45)",
                border: "2px solid #30E682",
                borderRadius: 999,
                padding: "9px 24px",
                marginBottom: 24,
              }}
            >
              <span style={{ fontFamily: MONO_FONT, fontSize: 20, letterSpacing: "0.14em", color: "#58F59D" }}>
                100% COSMETIC · FAIR CLUB RULES
              </span>
            </div>

            <div style={{ fontFamily: DISPLAY_FONT, fontSize: 78, lineHeight: 0.98, color: "#FFFFFF" }}>
              6 ARTISANAL STRIKERS.
            </div>
            <div style={{ fontFamily: DISPLAY_FONT, fontSize: 82, lineHeight: 1.04, color: "#FFE26B", marginTop: 8 }}>
              EQUAL WEIGHT.
            </div>
            <div style={{ fontFamily: DISPLAY_FONT, fontSize: 66, lineHeight: 1.05, color: "#30E682", marginTop: 6 }}>
              ZERO PAY-TO-WIN.
            </div>
            <div style={{ fontFamily: BODY_FONT, fontSize: 28, color: "#ADD0FF", marginTop: 18 }}>
              Unlock custom strikers &amp; 6 hardwood boards with earned coins or 24H trials. Only your precision wins.
            </div>

            {/* 4 Real Staggered 3D Striker Showpieces */}
            <div style={{ display: "flex", alignItems: "center", gap: 26, marginTop: 34 }}>
              {[
                { img: "art/striker_cobalt_comet.png", name: "Classic Ivory" },
                { img: "art/striker_crimson_lotus.png", name: "Ruby Queen" },
                { img: "art/striker_kintsugi_sovereign.png", name: "Mother-of-Pearl" },
                { img: "art/striker_obsidian_crown.png", name: "Onyx Grandmaster" },
              ].map((s, idx) => {
                const stPop = spring({
                  frame: Math.max(0, frame - beat3Start - idx * 8),
                  fps,
                  config: { damping: 13, stiffness: 190 },
                });
                return (
                  <div
                    key={s.name}
                    style={{
                      display: "flex",
                      flexDirection: "column",
                      alignItems: "center",
                      gap: 10,
                      padding: "16px 18px",
                      borderRadius: 24,
                      background: "linear-gradient(180deg, rgba(24,52,120,0.86) 0%, rgba(10,24,62,0.92) 100%)",
                      border: "1.5px solid rgba(245, 184, 65, 0.50)",
                      boxShadow: "0 16px 32px rgba(0,0,0,0.55)",
                      transform: `translateY(${interpolate(stPop, [0, 1], [32, 0]) + Math.sin(nowSec * 3 + idx) * 5}px)`,
                      width: 215,
                    }}
                  >
                    <Img src={staticFile(s.img)} style={{ width: 128, height: 128, objectFit: "contain" }} />
                    <span style={{ fontFamily: BODY_FONT, fontSize: 18, color: "#FFFFFF", textAlign: "center" }}>
                      {s.name}
                    </span>
                  </div>
                );
              })}
            </div>
          </div>
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 4 (17.50s - 24.50s): WORLD CLUB TOUR (6 PAINTED HERITAGE ARENAS)
         ======================================================================== */}
      {isBeat4 && (
        <AbsoluteFill>
          {/* Dynamic Full-Bleed Painted City Backdrops synced with Carousel Swipe */}
          {(() => {
            const rel = frame - beat4Start;
            const arenaList = [
              { img: "art/arena_mumbai.png", title: "MUMBAI GYMKHANA", prize: "100 COINS", lvl: "ARENA 1" },
              { img: "art/arena_jaipur.png", title: "JAIPUR HAVELI", prize: "400 COINS", lvl: "ARENA 2" },
              { img: "art/arena_london.png", title: "LONDON CLUB", prize: "12,000 COINS", lvl: "ARENA 5" },
              { img: "art/arena_dubai.png", title: "DUBAI MAJLIS", prize: "1,00,000 COINS", lvl: "ARENA 6 · FINALE" },
            ];
            const activeIdx = rel < 84 ? 0 : rel < 174 ? 1 : rel < 264 ? 2 : 3;
            const curArena = arenaList[activeIdx];

            return (
              <>
                <Img
                  src={staticFile(curArena.img)}
                  style={{
                    position: "absolute",
                    inset: 0,
                    width: "100%",
                    height: "100%",
                    objectFit: "cover",
                    transform: `scale(${1.04 + 0.03 * (rel / 420)})`,
                  }}
                />
                <div
                  style={{
                    position: "absolute",
                    inset: 0,
                    background:
                      "linear-gradient(90deg, rgba(5,13,36,0.94) 0%, rgba(7,18,48,0.84) 48%, rgba(7,18,48,0.52) 100%)",
                  }}
                />

                <div
                  style={{
                    position: "absolute",
                    inset: 0,
                    zIndex: 10,
                    display: "flex",
                    alignItems: "center",
                    padding: "0 96px",
                    gap: 80,
                  }}
                >
                  {/* Left: Editorial Club Progression & 4 Rulesets */}
                  <div style={{ flex: 1 }}>
                    <span style={{ fontFamily: MONO_FONT, fontSize: 22, letterSpacing: "0.2em", color: "#22D3EE" }}>
                      {curArena.lvl} · GLOBAL PROGRESSION
                    </span>
                    <div
                      style={{
                        fontFamily: DISPLAY_FONT,
                        fontSize: 82,
                        lineHeight: 0.98,
                        color: "#FFFFFF",
                        marginTop: 14,
                        textShadow: "0 8px 28px rgba(0,0,0,0.85)",
                      }}
                    >
                      MUMBAI TO DUBAI.
                    </div>
                    <div
                      style={{
                        fontFamily: DISPLAY_FONT,
                        fontSize: 58,
                        lineHeight: 1.06,
                        color: "#FFE26B",
                        marginTop: 10,
                      }}
                    >
                      {curArena.title}
                    </div>

                    {/* Escalating Winner Pot Plaque */}
                    <div
                      style={{
                        display: "inline-flex",
                        alignItems: "center",
                        gap: 16,
                        marginTop: 28,
                        padding: "16px 30px",
                        borderRadius: 22,
                        background: "linear-gradient(135deg, rgba(250, 204, 21, 0.22) 0%, rgba(16, 39, 96, 0.92) 100%)",
                        border: "2px solid #F5B841",
                        boxShadow: "0 16px 34px rgba(0,0,0,0.6)",
                      }}
                    >
                      <Img src={staticFile("art/icon_coin_gold.png")} style={{ width: 52, height: 52, objectFit: "contain" }} />
                      <div>
                        <div style={{ fontFamily: MONO_FONT, fontSize: 16, color: "#ADD0FF", letterSpacing: "0.14em" }}>
                          WINNER PRIZE POT
                        </div>
                        <div style={{ fontFamily: DISPLAY_FONT, fontSize: 38, color: "#FFE26B" }}>{curArena.prize}</div>
                      </div>
                    </div>

                    {/* All 4 Verified Modes Strip */}
                    <div style={{ display: "flex", flexWrap: "wrap", gap: 14, marginTop: 34 }}>
                      {["CLASSIC QUEEN", "DISC POOL", "FREESTYLE", "2v2 PAIRS"].map((m, idx) => (
                        <div
                          key={m}
                          style={{
                            fontFamily: BODY_FONT,
                            fontSize: 22,
                            color: idx === activeIdx ? "#081436" : "#FFFFFF",
                            background: idx === activeIdx ? "#F5B841" : "rgba(10, 26, 70, 0.88)",
                            border: "2px solid rgba(245, 184, 65, 0.72)",
                            padding: "11px 22px",
                            borderRadius: 999,
                          }}
                        >
                          {m}
                        </div>
                      ))}
                    </div>
                  </div>

                  {/* Right: Live World Club Tour Carousel Phone */}
                  <PhoneMockup width={445} borderColor="#F5B841" glowColor="rgba(245, 184, 65, 0.32)">
                    <Sequence from={beat4Start} durationInFrames={beat4End - beat4Start}>
                      <OffthreadVideo
                        src={staticFile("clips16x9/ui_02_world_tour.mp4")}
                        playbackRate={252 / 420}
                        style={{ width: "100%", height: "100%", objectFit: "contain" }}
                        muted
                      />
                    </Sequence>
                  </PhoneMockup>
                </div>
              </>
            );
          })()}
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 5 (24.50s - 32.00s): ONLINE OR OFFLINE — PLAY ANYWHERE
         ======================================================================== */}
      {isBeat5 && (
        <AbsoluteFill style={{ padding: "54px 86px", justifyContent: "space-between", alignItems: "center" }}>
          {/* Top Centered Command Header */}
          <div style={{ textAlign: "center", zIndex: 10 }}>
            <div style={{ fontFamily: MONO_FONT, fontSize: 20, letterSpacing: "0.2em", color: "#30E682" }}>
              ZERO INTERNET REQUIRED OFFLINE · CROSS-PLAY ONLINE
            </div>
            <div style={{ fontFamily: DISPLAY_FONT, fontSize: 64, color: "#FFFFFF", marginTop: 6 }}>
              PLAY <span style={{ color: "#FFE26B" }}>EVERY WAY.</span> ANYWHERE.
            </div>
          </div>

          {/* Symmetric Studio Grid: Left Phone (Lobby Modes) + Center Feature Badges + Right Phone (Pass & Play Dual Board) */}
          <div style={{ display: "flex", alignItems: "center", justifyContent: "center", gap: 38, zIndex: 10 }}>
            <PhoneMockup width={372} tiltDeg={5} borderColor="rgba(56, 168, 255, 0.85)" glowColor="rgba(56, 168, 255, 0.25)">
              <Sequence from={beat5Start} durationInFrames={beat5End - beat5Start}>
                <OffthreadVideo
                  src={staticFile("clips16x9/ui_01_lobby_modes.mp4")}
                  playbackRate={252 / 450}
                  style={{ width: "100%", height: "100%", objectFit: "contain" }}
                  muted
                />
              </Sequence>
              <AnimatedCursorTap x={186} y={460} tapAtSec={25.55} accentColor="#30E682" />
            </PhoneMockup>

            {/* Center Studio Feature Cards Stack */}
            <div style={{ width: 576, display: "flex", flexDirection: "column", gap: 20 }}>
              {[
                {
                  icon: "art/icon_offline_passplay.png",
                  title: "PASS & PLAY (1v1 & 2v2)",
                  sub: "Face-to-face single device with Flip 180",
                  accent: "#30E682",
                },
                {
                  icon: "art/icon_vs_clash_emblem.png",
                  title: "PLAY VS COMPUTER",
                  sub: "5 smart AI tiers & 100 club rivals",
                  accent: "#38A8FF",
                },
                {
                  icon: "art/icon_friends_club_3d.png",
                  title: "PRIVATE TABLE · CAR-XXXX",
                  sub: "Android, iOS & Web cross-play by code",
                  accent: "#FFE26B",
                },
              ].map((card) => (
                <div
                  key={card.title}
                  style={{
                    display: "flex",
                    alignItems: "center",
                    gap: 18,
                    padding: "20px 24px",
                    borderRadius: 24,
                    background: "linear-gradient(135deg, rgba(20, 46, 112, 0.92) 0%, rgba(8, 20, 56, 0.95) 100%)",
                    border: `2px solid ${card.accent}`,
                    boxShadow: "0 18px 40px rgba(0,0,0,0.65)",
                  }}
                >
                  <Img src={staticFile(card.icon)} style={{ width: 78, height: 78, objectFit: "contain", flexShrink: 0 }} />
                  <div>
                    <div style={{ fontFamily: DISPLAY_FONT, fontSize: 25, color: card.accent, whiteSpace: "nowrap" }}>
                      {card.title}
                    </div>
                    <div style={{ fontFamily: BODY_FONT, fontSize: 18, color: "#D9E6FF", marginTop: 4, whiteSpace: "nowrap" }}>
                      {card.sub}
                    </div>
                  </div>
                </div>
              ))}
            </div>

            <PhoneMockup width={372} tiltDeg={-5} borderColor="#FFE26B" glowColor="rgba(245, 184, 65, 0.28)">
              {/* Show live Pass & Play Dual Rail gameplay starting at frame 132 of ui_04 */}
              <Sequence from={beat5Start} durationInFrames={beat5End - beat5Start}>
                <OffthreadVideo
                  src={staticFile("clips16x9/ui_04_tricks_and_passplay.mp4")}
                  trimBefore={132}
                  playbackRate={120 / 450}
                  style={{ width: "100%", height: "100%", objectFit: "contain" }}
                  muted
                />
              </Sequence>
            </PhoneMockup>
          </div>
          <div style={{ height: 6 }} />
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 6 (32.00s - 39.00s): 20 TRICK SHOTS · ZERO ENERGY WALLS
         ======================================================================== */}
      {isBeat6Macro && (
        <AbsoluteFill>
          <Sequence from={beat6Start} durationInFrames={beat6SplitStart - beat6Start}>
            <OffthreadVideo
              src={staticFile("clips16x9/macro_03_trickshot_solo.mp4")}
              playbackRate={180 / (beat6SplitStart - beat6Start)}
              style={{
                width: "100%",
                height: "100%",
                objectFit: "cover",
                transform: `scale(${interpolate(frame - beat6Start, [0, 120, 228], [1.02, 1.06, 1.0])})`,
              }}
              muted
            />
          </Sequence>
          <MacroCalloutPlate
            kicker="SOLO MASTERY MODE · 3 CHAPTERS · 60 STARS"
            headline={frame < 2010 ? "20 TRICK SHOTS." : "PURE ANGLE PRECISION."}
            accentHex="#30E682"
            relFrame={frame < 2010 ? frame - beat6Start : frame - 2010}
            fps={fps}
          />
        </AbsoluteFill>
      )}

      {isBeat6Ui && (
        <AbsoluteFill style={{ flexDirection: "row", alignItems: "center", padding: "0 96px", gap: 80 }}>
          <div style={{ flex: 1, zIndex: 10 }}>
            <span style={{ fontFamily: MONO_FONT, fontSize: 22, letterSpacing: "0.2em", color: "#30E682" }}>
              ZERO ENERGY BARS · UNLIMITED RETRIES
            </span>
            <div style={{ fontFamily: DISPLAY_FONT, fontSize: 82, lineHeight: 0.98, color: "#FFFFFF", marginTop: 14 }}>
              3 CHAPTERS.
            </div>
            <div style={{ fontFamily: DISPLAY_FONT, fontSize: 78, lineHeight: 1.04, color: "#FFE26B", marginTop: 8 }}>
              60 STARS TO EARN.
            </div>
            <div style={{ fontFamily: BODY_FONT, fontSize: 28, color: "#ADD0FF", marginTop: 22, lineHeight: 1.4 }}>
              Practice bank shots, splits, and Queen covers across 20 custom boards — zero wait timers.
            </div>
            <div style={{ display: "flex", gap: 18, marginTop: 34 }}>
              {[
                "CH 1 · FUNDAMENTALS",
                "CH 2 · CUSHION MASTERY",
                "CH 3 · GRANDMASTER FINALE",
              ].map((ch) => (
                <div
                  key={ch}
                  style={{
                    fontFamily: MONO_FONT,
                    fontSize: 18,
                    color: "#FFE26B",
                    background: "rgba(13, 35, 88, 0.92)",
                    border: "2px solid rgba(245, 184, 65, 0.65)",
                    padding: "12px 18px",
                    borderRadius: 14,
                  }}
                >
                  {ch}
                </div>
              ))}
            </div>
          </div>

          <PhoneMockup width={445} borderColor="#30E682" glowColor="rgba(48, 230, 130, 0.28)">
            <Sequence from={beat6SplitStart} durationInFrames={beat6End - beat6SplitStart}>
              <OffthreadVideo
                src={staticFile("clips16x9/ui_04_tricks_and_passplay.mp4")}
                playbackRate={132 / (beat6End - beat6SplitStart)}
                style={{ width: "100%", height: "100%", objectFit: "contain" }}
                muted
              />
            </Sequence>
          </PhoneMockup>
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 7 (39.00s - 45.80s): CLUB CHAT, 3D CHAI, LUCKY WHEEL & VICTORY
         ======================================================================== */}
      {isBeat7 && (
        <AbsoluteFill style={{ flexDirection: "row", alignItems: "center", padding: "0 92px", gap: 76 }}>
          {(() => {
            const rel = frame - beat7Start;
            const phase = rel < 119 ? 0 : rel < 255 ? 1 : 2;
            const phases = [
              {
                kicker: "CLUB CHAT · VOICE PACKS · 3D GIFTS",
                headline: "SEND CHAI AT THE TABLE.",
                sub: "\"Wah Ustad!\", \"Jordaar Shot!\" & real table banter across 8 languages.",
                icon: "art/icon_gift_chai.png",
                badge: "CUTTING CHAI GIFT",
                badgeSub: "3D TABLE GIFTS & VOICE PACKS",
                color: "#22D3EE",
              },
              {
                kicker: "DAILY REWARDS · WHEEL · CHESTS · BUCKET",
                headline: "SPIN FOR 1,500 JACKPOTS.",
                sub: "Collect Golden Keys, Crack Vault Chests & keep 7-Day Streaks alive.",
                icon: "art/icon_lucky_spinner.png",
                badge: "8-WEDGE LUCKY WHEEL",
                badgeSub: "FREE DAILY SPINS & VAULT KEYS",
                color: "#FFE26B",
              },
              {
                kicker: "CLIMB RANKINGS · WEEKLY LEAGUES",
                headline: "CLAIM THE CLUB CROWN.",
                sub: "Re-rack for instant rematches & climb your club pot.",
                icon: "art/icon_trophy_arena.png",
                badge: "+2,000 VICTORY POT",
                badgeSub: "ZERO GAMEPLAY BANNER ADS",
                color: "#30E682",
              },
            ];
            const cur = phases[phase];

            return (
              <>
                <Img
                  src={staticFile("art/bg_victory_sunburst.png")}
                  style={{
                    position: "absolute",
                    inset: 0,
                    width: "100%",
                    height: "100%",
                    objectFit: "cover",
                    opacity: phase === 2 ? 0.34 : 0.14,
                    mixBlendMode: "screen",
                    pointerEvents: "none",
                  }}
                />

                <PhoneMockup width={445} borderColor={cur.color} glowColor={`${cur.color}55`}>
                  <Sequence from={beat7Start} durationInFrames={beat7End - beat7Start}>
                    <OffthreadVideo
                      src={staticFile("clips16x9/ui_05_social_wheel_victory.mp4")}
                      playbackRate={288 / (beat7End - beat7Start)}
                      style={{ width: "100%", height: "100%", objectFit: "contain" }}
                      muted
                    />
                  </Sequence>
                </PhoneMockup>

                <div style={{ flex: 1, zIndex: 10 }}>
                  <div style={{ fontFamily: MONO_FONT, fontSize: 22, letterSpacing: "0.18em", color: cur.color }}>
                    {cur.kicker}
                  </div>
                  <div style={{ fontFamily: DISPLAY_FONT, fontSize: 78, lineHeight: 1.0, color: "#FFFFFF", marginTop: 14 }}>
                    {cur.headline}
                  </div>
                  <div style={{ fontFamily: BODY_FONT, fontSize: 28, color: "#ADD0FF", marginTop: 18 }}>
                    {cur.sub}
                  </div>

                  {/* Hero 3D Prop Pop Card */}
                  <div
                    style={{
                      display: "inline-flex",
                      alignItems: "center",
                      gap: 24,
                      marginTop: 34,
                      padding: "20px 34px",
                      borderRadius: 28,
                      background: "linear-gradient(135deg, rgba(22, 52, 126, 0.94) 0%, rgba(9, 22, 58, 0.96) 100%)",
                      border: `2px solid ${cur.color}`,
                      boxShadow: "0 20px 44px rgba(0,0,0,0.68)",
                    }}
                  >
                    <Img
                      src={staticFile(cur.icon)}
                      style={{
                        width: 112,
                        height: 112,
                        objectFit: "contain",
                        transform: `scale(${1 + 0.04 * Math.sin(nowSec * 5)})`,
                      }}
                    />
                    <div>
                      <div style={{ fontFamily: DISPLAY_FONT, fontSize: 34, color: cur.color }}>{cur.badge}</div>
                      <div style={{ fontFamily: MONO_FONT, fontSize: 18, color: "#D9E6FF", marginTop: 6 }}>
                        {cur.badgeSub}
                      </div>
                    </div>
                  </div>
                </div>
              </>
            );
          })()}
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 8 (45.80s - 52.00s): GRAND CHAMPIONSHIP FINALE & STORE CTA
         ======================================================================== */}
      {isBeat8 && (
        <AbsoluteFill style={{ justifyContent: "center", alignItems: "center" }}>
          <Img
            src={staticFile("art/hero_carrom_club_angled.png")}
            style={{
              position: "absolute",
              width: "100%",
              height: "100%",
              objectFit: "cover",
              opacity: 0.48,
              transform: `scale(${1.02 + 0.04 * ((frame - beat8Start) / 372)})`,
            }}
          />
          <Img
            src={staticFile("art/bg_victory_sunburst.png")}
            style={{
              position: "absolute",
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
                "radial-gradient(circle at 50% 48%, rgba(12, 30, 82, 0.56) 0%, rgba(5, 12, 33, 0.92) 85%)",
            }}
          />

          {/* Left Pair of 3D Club Figurines (Arjun & Meera) */}
          <Img
            src={staticFile("art/char_01_arjun_striker.png")}
            style={{
              position: "absolute",
              left: 34,
              bottom: 24,
              height: 495,
              objectFit: "contain",
              filter: "drop-shadow(0 28px 46px rgba(0,0,0,0.85))",
              transform: `translateY(${Math.sin(nowSec * 2.1) * 6}px)`,
            }}
          />
          <Img
            src={staticFile("art/char_02_meera_queen.png")}
            style={{
              position: "absolute",
              left: 226,
              bottom: 10,
              height: 432,
              objectFit: "contain",
              filter: "drop-shadow(0 24px 40px rgba(0,0,0,0.85))",
              transform: `translateY(${Math.cos(nowSec * 2.3) * 6}px)`,
            }}
          />

          {/* Right Pair of 3D Club Figurines (Kenji & Zara) */}
          <Img
            src={staticFile("art/char_03_kenji_master.png")}
            style={{
              position: "absolute",
              right: 248,
              bottom: 10,
              height: 432,
              objectFit: "contain",
              filter: "drop-shadow(0 24px 40px rgba(0,0,0,0.85))",
              transform: `translateY(${Math.sin(nowSec * 2.2 + 1) * 6}px)`,
            }}
          />
          <Img
            src={staticFile("art/char_04_zara_blitz.png")}
            style={{
              position: "absolute",
              right: 34,
              bottom: 24,
              height: 495,
              objectFit: "contain",
              filter: "drop-shadow(0 28px 46px rgba(0,0,0,0.85))",
              transform: `translateY(${Math.cos(nowSec * 2.0 + 1) * 6}px)`,
            }}
          />

          {/* Center Monumental Brand & CTA Lockup */}
          {(() => {
            const cPop = spring({
              frame: Math.max(0, frame - beat8Start),
              fps,
              config: { damping: 14, stiffness: 185 },
            });
            return (
              <div
                style={{
                  position: "relative",
                  zIndex: 20,
                  display: "flex",
                  flexDirection: "column",
                  alignItems: "center",
                  maxWidth: 980,
                  transform: `scale(${interpolate(cPop, [0, 1], [0.84, 1])})`,
                }}
              >
                <div style={{ display: "flex", alignItems: "center", gap: 22 }}>
                  <Img
                    src={staticFile("art/icon_crown_queen.png")}
                    style={{ width: 92, height: 92, objectFit: "contain", transform: "rotate(-10deg)" }}
                  />
                  <Img
                    src={staticFile("art/icon_trophy_arena.png")}
                    style={{
                      width: 210,
                      height: 210,
                      objectFit: "contain",
                      filter: "drop-shadow(0 22px 44px rgba(0,0,0,0.8))",
                    }}
                  />
                  <Img
                    src={staticFile("art/icon_coin_gold.png")}
                    style={{ width: 92, height: 92, objectFit: "contain", transform: "rotate(10deg)" }}
                  />
                </div>

                <div
                  style={{
                    fontFamily: DISPLAY_FONT,
                    fontSize: 98,
                    lineHeight: 0.96,
                    color: "#FFFFFF",
                    letterSpacing: "0.02em",
                    textShadow: "0 10px 30px rgba(0,0,0,0.9)",
                    marginTop: 8,
                  }}
                >
                  CARROM CLASH
                </div>
                <div
                  style={{
                    fontFamily: MONO_FONT,
                    fontSize: 30,
                    letterSpacing: "0.32em",
                    color: "#FFE26B",
                    marginTop: 8,
                  }}
                >
                  CLUB TOUR
                </div>

                <div style={{ display: "flex", gap: 12, marginTop: 26, flexWrap: "nowrap", justifyContent: "center" }}>
                  {[
                    "EQUAL WEIGHT PHYSICS",
                    "ONLINE & OFFLINE",
                    "20 TRICK SHOTS",
                    "8 LANGUAGES",
                  ].map((chip) => (
                    <div
                      key={chip}
                      style={{
                        fontFamily: BODY_FONT,
                        fontSize: 18,
                        color: "#FFFFFF",
                        background: "rgba(11, 30, 80, 0.92)",
                        border: "2px solid rgba(245, 184, 65, 0.72)",
                        padding: "9px 16px",
                        borderRadius: 999,
                        whiteSpace: "nowrap",
                      }}
                    >
                      {chip}
                    </div>
                  ))}
                </div>

                <div
                  style={{
                    marginTop: 28,
                    padding: "20px 58px",
                    borderRadius: 26,
                    background: "linear-gradient(180deg, #32D577 0%, #1CA352 100%)",
                    border: "2px solid #80F2AD",
                    boxShadow: "0 10px 0 #106A34, 0 24px 48px rgba(0,0,0,0.72)",
                    transform: `scale(${1 + 0.025 * Math.sin(nowSec * 6)})`,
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

                <div style={{ display: "flex", gap: 18, marginTop: 22 }}>
                  {["GET IT ON GOOGLE PLAY", "DOWNLOAD ON APP STORE"].map((store) => (
                    <div
                      key={store}
                      style={{
                        background: "rgba(7, 17, 46, 0.95)",
                        border: "2px solid rgba(255,255,255,0.45)",
                        borderRadius: 14,
                        padding: "10px 22px",
                        fontFamily: MONO_FONT,
                        fontSize: 19,
                        color: "#FFFFFF",
                      }}
                    >
                      {store}
                    </div>
                  ))}
                </div>
              </div>
            );
          })()}
        </AbsoluteFill>
      )}
    </AbsoluteFill>
  );
};
