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

export interface Trailer9x16Props {
  audioMixFile?: string;
}

const MobileCalloutRibbon: React.FC<{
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
        left: 38,
        right: 112,
        bottom: 248,
        zIndex: 45,
        display: "flex",
        justifyContent: "center",
        transform: `translateY(${interpolate(pop, [0, 1], [28, 0])}px) scale(${interpolate(pop, [0, 1], [0.92, 1])})`,
        opacity: interpolate(Math.max(0, relFrame), [0, 6], [0, 1], { extrapolateRight: "clamp" }),
      }}
    >
      <div
        style={{
          width: "100%",
          background: "linear-gradient(135deg, rgba(6, 16, 43, 0.94) 0%, rgba(12, 32, 80, 0.90) 100%)",
          borderLeft: `6px solid ${accentHex}`,
          borderTop: "1.5px solid rgba(255,255,255,0.22)",
          borderRight: "1.5px solid rgba(255,255,255,0.12)",
          borderBottom: "1.5px solid rgba(255,255,255,0.10)",
          borderRadius: 20,
          padding: "16px 26px",
          boxShadow: "0 18px 40px rgba(0,0,0,0.78)",
        }}
      >
        <div style={{ fontFamily: MONO_FONT, fontSize: 19, letterSpacing: "0.14em", color: accentHex }}>
          {kicker}
        </div>
        <div
          style={{
            fontFamily: DISPLAY_FONT,
            fontSize: 44,
            lineHeight: 1.06,
            color: "#FFFFFF",
            marginTop: 4,
            textShadow: "0 4px 12px rgba(0,0,0,0.85)",
          }}
        >
          {headline}
        </div>
      </div>
    </div>
  );
};

const VerticalShowcaseBezel: React.FC<{
  children: React.ReactNode;
  borderColor?: string;
  glowColor?: string;
}> = ({ children, borderColor = "#F5B841", glowColor = "rgba(245, 184, 65, 0.28)" }) => {
  // Exact 9:16 inner dimensions (664 x 1180) inside 1080x1920 safe viewport
  const innerW = 664;
  const innerH = 1180;
  return (
    <div
      style={{
        position: "absolute",
        left: 56,
        top: 438,
        width: innerW + 14,
        height: innerH + 14,
        padding: 7,
        borderRadius: 30,
        background: "linear-gradient(155deg, #274B9E 0%, #0A173B 55%, #1A377C 100%)",
        border: `3px solid ${borderColor}`,
        boxShadow: `0 28px 66px rgba(0,0,0,0.86), 0 0 42px ${glowColor}`,
        zIndex: 15,
      }}
    >
      <div
        style={{
          width: innerW,
          height: innerH,
          borderRadius: 21,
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

export const CarromTrailer9x16: React.FC<Trailer9x16Props> = ({
  audioMixFile = "audio/carrom_trailer_16x9_mix.wav",
}) => {
  useCarromFontsLoaded();
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const nowSec = frame / fps;

  // Identical 8-Beat Timeline (52.00s = 3,120 frames @ 60fps) locked frame-for-frame to audio mix!
  const beat1End = 252; // 4.20s
  const beat2Start = 252;
  const beat2End = 672; // 11.20s
  const beat3Start = 672;
  const beat3End = 1050; // 17.50s
  const beat4Start = 1050;
  const beat4End = 1470; // 24.50s
  const beat5Start = 1470;
  const beat5Split = 1704; // 28.40s: transition to FULL-BLEED Pass & Play live board!
  const beat5End = 1920; // 32.00s
  const beat6Start = 1920;
  const beat6Split = 2148; // 35.80s
  const beat6End = 2340; // 39.00s
  const beat7Start = 2340;
  const beat7End = 2748; // 45.80s
  const beat8Start = 2748;

  const isBeat1 = frame < beat1End;
  const isBeat2 = frame >= beat2Start && frame < beat2End;
  const isBeat3 = frame >= beat3Start && frame < beat3End;
  const isBeat4 = frame >= beat4Start && frame < beat4End;
  const isBeat5Ui = frame >= beat5Start && frame < beat5Split;
  const isBeat5Live = frame >= beat5Split && frame < beat5End;
  const isBeat6Gameplay = frame >= beat6Start && frame < beat6Split;
  const isBeat6Ui = frame >= beat6Split && frame < beat6End;
  const isBeat7 = frame >= beat7Start && frame < beat7End;
  const isBeat8 = frame >= beat8Start;

  const isFullBleedGameplay = isBeat1 || isBeat2 || isBeat5Live || isBeat6Gameplay;
  const glowPulse = 0.85 + 0.15 * Math.sin(nowSec * 2.6);

  return (
    <AbsoluteFill style={{ backgroundColor: "#06102B", overflow: "hidden" }}>
      <Audio src={staticFile(audioMixFile)} volume={1} />

      {/* Royal Sapphire Studio Backdrop for Editorial UI & Endcard Beats */}
      {!isFullBleedGameplay && (
        <AbsoluteFill>
          <Img
            src={staticFile("art/bg_royal_lobby.png")}
            style={{
              position: "absolute",
              inset: 0,
              width: "100%",
              height: "100%",
              objectFit: "cover",
              opacity: 0.36,
              transform: `scale(${1.04 + 0.015 * Math.sin(nowSec * 0.6)})`,
            }}
          />
          <div
            style={{
              position: "absolute",
              inset: 0,
              background:
                "radial-gradient(circle at 46% 36%, rgba(25, 70, 178, 0.34) 0%, rgba(6, 16, 43, 0.90) 74%, rgba(3, 9, 26, 0.97) 100%)",
            }}
          />
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 1 (0.00s - 4.20s): FULL-BLEED 9:16 NATIVE MOBILE BREAK SHOT
         ======================================================================== */}
      {isBeat1 && (
        <AbsoluteFill>
          <Sequence from={0} durationInFrames={beat1End}>
            <OffthreadVideo
              src={staticFile("clips9x16/v_01_power_break.mp4")}
              playbackRate={216 / 252}
              style={{ width: "100%", height: "100%", objectFit: "cover" }}
              muted
            />
          </Sequence>
          {frame >= 48 && (
            <MobileCalloutRibbon
              kicker="REALISTIC TABLETOP PHYSICS · MUMBAI"
              headline={frame < 138 ? "STRIKE PURE." : "CLEAR THE BOARD."}
              accentHex="#F5B841"
              relFrame={frame - (frame < 138 ? 48 : 138)}
              fps={fps}
            />
          )}
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 2 (4.20s - 11.20s): FULL-BLEED 9:16 DUBAI MAJLIS QUEEN & COVER
         ======================================================================== */}
      {isBeat2 && (
        <AbsoluteFill>
          <Sequence from={beat2Start} durationInFrames={beat2End - beat2Start}>
            <OffthreadVideo
              src={staticFile("clips9x16/v_02_cut_queen_cover.mp4")}
              playbackRate={336 / 420}
              style={{ width: "100%", height: "100%", objectFit: "cover" }}
              muted
            />
          </Sequence>
          <MobileCalloutRibbon
            kicker="DUBAI MAJLIS · 24K BLACK WALNUT"
            headline={
              frame < 362
                ? "LOCK THE CUT ANGLE."
                : frame < 520
                  ? "POCKET THE QUEEN."
                  : "COVER TO CLAIM +3."
            }
            accentHex={frame >= 362 && frame < 520 ? "#FF5277" : frame >= 520 ? "#30E682" : "#22D3EE"}
            relFrame={frame < 362 ? frame - beat2Start : frame < 520 ? frame - 362 : frame - 520}
            fps={fps}
          />
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 3 (11.20s - 17.50s): ZERO PAY-TO-WIN ARMORY (MOBILE EDITORIAL)
         ======================================================================== */}
      {isBeat3 && (
        <AbsoluteFill>
          <Img
            src={staticFile("art/bg_victory_sunburst.png")}
            style={{
              position: "absolute",
              inset: 0,
              width: "100%",
              height: "100%",
              objectFit: "cover",
              opacity: 0.22 * glowPulse,
              mixBlendMode: "screen",
            }}
          />

          {/* Top Hero Mobile Header (y = 104..415) */}
          <div style={{ position: "absolute", top: 108, left: 56, right: 112, zIndex: 20 }}>
            <div
              style={{
                display: "inline-flex",
                background: "rgba(18, 92, 54, 0.55)",
                border: "2px solid #30E682",
                borderRadius: 999,
                padding: "7px 20px",
              }}
            >
              <span style={{ fontFamily: MONO_FONT, fontSize: 19, letterSpacing: "0.12em", color: "#58F59D" }}>
                100% COSMETIC · FAIR CLUB RULES
              </span>
            </div>
            <div style={{ fontFamily: DISPLAY_FONT, fontSize: 58, lineHeight: 1.0, color: "#FFFFFF", marginTop: 14 }}>
              6 ARTISANAL STRIKERS.
            </div>
            <div style={{ fontFamily: DISPLAY_FONT, fontSize: 60, lineHeight: 1.04, color: "#FFE26B", marginTop: 4 }}>
              EQUAL WEIGHT. <span style={{ color: "#30E682" }}>ZERO PAY-TO-WIN.</span>
            </div>
          </div>

          <VerticalShowcaseBezel borderColor="#30E682" glowColor="rgba(48, 230, 130, 0.26)">
            <Sequence from={beat3Start} durationInFrames={beat3End - beat3Start}>
              <OffthreadVideo
                src={staticFile("clips16x9/ui_03_armory_equal.mp4")}
                playbackRate={252 / 378}
                style={{ width: "100%", height: "100%", objectFit: "contain" }}
                muted
              />
            </Sequence>
          </VerticalShowcaseBezel>

          {/* Right Vertical Floating 3D Strikers Column (clear of bottom/right icon rails) */}
          <div
            style={{
              position: "absolute",
              right: 48,
              top: 520,
              width: 248,
              display: "flex",
              flexDirection: "column",
              gap: 24,
              zIndex: 25,
            }}
          >
            {[
              { img: "art/striker_cobalt_comet.png", name: "Classic Ivory" },
              { img: "art/striker_crimson_lotus.png", name: "Ruby Queen" },
              { img: "art/striker_kintsugi_sovereign.png", name: "Mother of Pearl" },
              { img: "art/striker_obsidian_crown.png", name: "Onyx Master" },
            ].map((st, idx) => (
              <div
                key={st.name}
                style={{
                  display: "flex",
                  flexDirection: "column",
                  alignItems: "center",
                  padding: "14px 12px",
                  borderRadius: 22,
                  background: "linear-gradient(180deg, rgba(24,52,120,0.92) 0%, rgba(10,24,62,0.95) 100%)",
                  border: "2px solid rgba(245, 184, 65, 0.65)",
                  boxShadow: "0 14px 28px rgba(0,0,0,0.65)",
                  transform: `translateY(${Math.sin(nowSec * 3.2 + idx) * 6}px)`,
                }}
              >
                <Img src={staticFile(st.img)} style={{ width: 120, height: 120, objectFit: "contain" }} />
                <span style={{ fontFamily: BODY_FONT, fontSize: 18, color: "#FFFFFF", marginTop: 6, textAlign: "center" }}>
                  {st.name}
                </span>
              </div>
            ))}
          </div>
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 4 (17.50s - 24.50s): WORLD CLUB TOUR (MUMBAI TO DUBAI MAJLIS)
         ======================================================================== */}
      {isBeat4 && (
        <AbsoluteFill>
          {(() => {
            const rel = frame - beat4Start;
            const arenaList = [
              { img: "art/arena_mumbai.png", title: "MUMBAI GYMKHANA", prize: "100 COINS", lvl: "ARENA 1" },
              { img: "art/arena_jaipur.png", title: "JAIPUR HAVELI", prize: "400 COINS", lvl: "ARENA 2" },
              { img: "art/arena_london.png", title: "LONDON CLUB", prize: "12,000 COINS", lvl: "ARENA 5" },
              { img: "art/arena_dubai.png", title: "DUBAI MAJLIS", prize: "1,00,000 COINS", lvl: "FINALE · LV 8+" },
            ];
            const activeIdx = rel < 84 ? 0 : rel < 174 ? 1 : rel < 264 ? 2 : 3;
            const cur = arenaList[activeIdx];
            return (
              <>
                <Img
                  src={staticFile(cur.img)}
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
                      "linear-gradient(180deg, rgba(5,13,36,0.95) 0%, rgba(7,18,48,0.82) 32%, rgba(7,18,48,0.72) 100%)",
                  }}
                />

                {/* Top Mobile Header */}
                <div style={{ position: "absolute", top: 108, left: 56, right: 112, zIndex: 20 }}>
                  <div style={{ fontFamily: MONO_FONT, fontSize: 20, letterSpacing: "0.16em", color: "#22D3EE" }}>
                    {cur.lvl} · 6 WORLD CLUBS
                  </div>
                  <div style={{ fontFamily: DISPLAY_FONT, fontSize: 64, lineHeight: 1.0, color: "#FFFFFF", marginTop: 10 }}>
                    MUMBAI TO <span style={{ color: "#FFE26B" }}>DUBAI.</span>
                  </div>
                  <div style={{ fontFamily: DISPLAY_FONT, fontSize: 42, color: "#FFE26B", marginTop: 6 }}>
                    {cur.title} · {cur.prize}
                  </div>
                </div>

                <VerticalShowcaseBezel borderColor="#F5B841" glowColor="rgba(245, 184, 65, 0.34)">
                  <Sequence from={beat4Start} durationInFrames={beat4End - beat4Start}>
                    <OffthreadVideo
                      src={staticFile("clips16x9/ui_02_world_tour.mp4")}
                      playbackRate={252 / 420}
                      style={{ width: "100%", height: "100%", objectFit: "contain" }}
                      muted
                    />
                  </Sequence>
                </VerticalShowcaseBezel>

                {/* Right Vertical Mode Selector Pills Stack */}
                <div
                  style={{
                    position: "absolute",
                    right: 44,
                    top: 640,
                    width: 262,
                    display: "flex",
                    flexDirection: "column",
                    gap: 20,
                    zIndex: 25,
                  }}
                >
                  <div
                    style={{
                      display: "flex",
                      flexDirection: "column",
                      alignItems: "center",
                      padding: "18px 14px",
                      borderRadius: 22,
                      background: "linear-gradient(180deg, rgba(250,204,21,0.22) 0%, rgba(11,28,74,0.94) 100%)",
                      border: "2px solid #F5B841",
                    }}
                  >
                    <Img src={staticFile("art/icon_coin_gold.png")} style={{ width: 76, height: 76, objectFit: "contain" }} />
                    <div style={{ fontFamily: MONO_FONT, fontSize: 15, color: "#ADD0FF", marginTop: 8 }}>PRIZE POT</div>
                    <div style={{ fontFamily: DISPLAY_FONT, fontSize: 30, color: "#FFE26B", textAlign: "center" }}>
                      {cur.prize}
                    </div>
                  </div>
                  {["CLASSIC QUEEN", "DISC POOL", "FREESTYLE", "2v2 PAIRS"].map((mode, idx) => (
                    <div
                      key={mode}
                      style={{
                        fontFamily: DISPLAY_FONT,
                        fontSize: 21,
                        textAlign: "center",
                        color: idx === activeIdx ? "#081436" : "#FFFFFF",
                        background: idx === activeIdx ? "#F5B841" : "rgba(9, 22, 58, 0.92)",
                        border: "2px solid rgba(245, 184, 65, 0.78)",
                        padding: "14px 12px",
                        borderRadius: 16,
                      }}
                    >
                      {mode}
                    </div>
                  ))}
                </div>
              </>
            );
          })()}
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 5 (24.50s - 32.00s): PLAY ONLINE & OFFLINE — MODES + PASS & PLAY LIVE
         ======================================================================== */}
      {isBeat5Ui && (
        <AbsoluteFill>
          <div style={{ position: "absolute", top: 108, left: 56, right: 112, zIndex: 20 }}>
            <div style={{ fontFamily: MONO_FONT, fontSize: 20, letterSpacing: "0.14em", color: "#30E682" }}>
              NO WIFI NEEDED OFFLINE · CROSS-PLAY ONLINE
            </div>
            <div style={{ fontFamily: DISPLAY_FONT, fontSize: 60, lineHeight: 1.0, color: "#FFFFFF", marginTop: 10 }}>
              PLAY <span style={{ color: "#FFE26B" }}>EVERY WAY.</span>
            </div>
            <div style={{ fontFamily: BODY_FONT, fontSize: 26, color: "#ADD0FF", marginTop: 10 }}>
              Pass &amp; Play 1v1/2v2 · 5 AI Tiers · Private CAR-XXXX Tables
            </div>
          </div>

          <VerticalShowcaseBezel borderColor="#38A8FF" glowColor="rgba(56, 168, 255, 0.30)">
            <Sequence from={beat5Start} durationInFrames={beat5Split - beat5Start}>
              <OffthreadVideo
                src={staticFile("clips16x9/ui_01_lobby_modes.mp4")}
                playbackRate={252 / (beat5Split - beat5Start)}
                style={{ width: "100%", height: "100%", objectFit: "contain" }}
                muted
              />
            </Sequence>
            <AnimatedCursorTap x={332} y={760} tapAtSec={25.45} accentColor="#30E682" />
          </VerticalShowcaseBezel>

          <div
            style={{
              position: "absolute",
              right: 44,
              top: 620,
              width: 262,
              display: "flex",
              flexDirection: "column",
              gap: 24,
              zIndex: 25,
            }}
          >
            {[
              { icon: "art/icon_offline_passplay.png", title: "PASS & PLAY", sub: "1v1 & 2v2 Doubles", col: "#30E682" },
              { icon: "art/icon_vs_clash_emblem.png", title: "VS COMPUTER", sub: "100 Club AI Bots", col: "#38A8FF" },
              { icon: "art/icon_friends_club_3d.png", title: "CAR-XXXX ROOM", sub: "iOS, Android & Web", col: "#FFE26B" },
            ].map((b) => (
              <div
                key={b.title}
                style={{
                  display: "flex",
                  flexDirection: "column",
                  alignItems: "center",
                  padding: "16px 12px",
                  borderRadius: 22,
                  background: "linear-gradient(180deg, rgba(20,46,112,0.92) 0%, rgba(8,20,56,0.95) 100%)",
                  border: `2px solid ${b.col}`,
                  textAlign: "center",
                }}
              >
                <Img src={staticFile(b.icon)} style={{ width: 88, height: 88, objectFit: "contain" }} />
                <div style={{ fontFamily: DISPLAY_FONT, fontSize: 22, color: b.col, marginTop: 8 }}>{b.title}</div>
                <div style={{ fontFamily: BODY_FONT, fontSize: 17, color: "#D9E6FF", marginTop: 3 }}>{b.sub}</div>
              </div>
            ))}
          </div>
        </AbsoluteFill>
      )}

      {isBeat5Live && (
        <AbsoluteFill>
          <Sequence from={beat5Split} durationInFrames={beat5End - beat5Split}>
            <OffthreadVideo
              src={staticFile("clips16x9/ui_04_tricks_and_passplay.mp4")}
              trimBefore={132}
              playbackRate={120 / (beat5End - beat5Split)}
              style={{ width: "100%", height: "100%", objectFit: "cover" }}
              muted
            />
          </Sequence>
          <MobileCalloutRibbon
            kicker="FACE-TO-FACE ON ONE PHONE · FLIP 180"
            headline="PASS & PLAY 1v1 & 2v2."
            accentHex="#30E682"
            relFrame={frame - beat5Split}
            fps={fps}
          />
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 6 (32.00s - 39.00s): 20 TRICK SHOTS · ZERO ENERGY WALLS
         ======================================================================== */}
      {isBeat6Gameplay && (
        <AbsoluteFill>
          <Sequence from={beat6Start} durationInFrames={beat6Split - beat6Start}>
            <OffthreadVideo
              src={staticFile("clips9x16/v_03_trickshot_solo.mp4")}
              playbackRate={180 / (beat6Split - beat6Start)}
              style={{ width: "100%", height: "100%", objectFit: "cover" }}
              muted
            />
          </Sequence>
          <MobileCalloutRibbon
            kicker="SOLO CHALLENGE · 3 CHAPTERS · 60 STARS"
            headline="20 TRICK SHOTS."
            accentHex="#30E682"
            relFrame={frame - beat6Start}
            fps={fps}
          />
        </AbsoluteFill>
      )}

      {isBeat6Ui && (
        <AbsoluteFill>
          <div style={{ position: "absolute", top: 108, left: 56, right: 112, zIndex: 20 }}>
            <div style={{ fontFamily: MONO_FONT, fontSize: 20, letterSpacing: "0.14em", color: "#30E682" }}>
              ZERO ENERGY WALLS · UNLIMITED RETRIES
            </div>
            <div style={{ fontFamily: DISPLAY_FONT, fontSize: 60, lineHeight: 1.0, color: "#FFFFFF", marginTop: 10 }}>
              3 CHAPTERS. <span style={{ color: "#FFE26B" }}>60 STARS.</span>
            </div>
            <div style={{ fontFamily: BODY_FONT, fontSize: 26, color: "#ADD0FF", marginTop: 10 }}>
              Master bank rebounds, splits &amp; Queen covers solo.
            </div>
          </div>

          <VerticalShowcaseBezel borderColor="#30E682" glowColor="rgba(48, 230, 130, 0.28)">
            <Sequence from={beat6Split} durationInFrames={beat6End - beat6Split}>
              <OffthreadVideo
                src={staticFile("clips16x9/ui_04_tricks_and_passplay.mp4")}
                playbackRate={132 / (beat6End - beat6Split)}
                style={{ width: "100%", height: "100%", objectFit: "contain" }}
                muted
              />
            </Sequence>
          </VerticalShowcaseBezel>

          <div
            style={{
              position: "absolute",
              right: 44,
              top: 660,
              width: 262,
              display: "flex",
              flexDirection: "column",
              gap: 20,
              zIndex: 25,
            }}
          >
            {[
              { tag: "CHAPTER 1", name: "Clean Cuts" },
              { tag: "CHAPTER 2", name: "Cushion Banks" },
              { tag: "CHAPTER 3", name: "Grandmaster Finale" },
            ].map((c) => (
              <div
                key={c.tag}
                style={{
                  padding: "18px 16px",
                  borderRadius: 20,
                  background: "rgba(11, 28, 74, 0.94)",
                  border: "2px solid rgba(245, 184, 65, 0.72)",
                  textAlign: "center",
                }}
              >
                <div style={{ fontFamily: MONO_FONT, fontSize: 16, color: "#FFE26B" }}>{c.tag}</div>
                <div style={{ fontFamily: DISPLAY_FONT, fontSize: 23, color: "#FFFFFF", marginTop: 4 }}>{c.name}</div>
              </div>
            ))}
          </div>
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 7 (39.00s - 45.80s): SOCIAL CHAI, LUCKY WHEEL & VICTORY CROWN
         ======================================================================== */}
      {isBeat7 && (
        <AbsoluteFill>
          {(() => {
            const rel = frame - beat7Start;
            const phase = rel < 119 ? 0 : rel < 255 ? 1 : 2;
            const phases = [
              {
                kicker: "CLUB CHAT · VOICE PACKS · 3D GIFTS",
                headline: "SEND CHAI AT THE TABLE.",
                icon: "art/icon_gift_chai.png",
                tag: "CUTTING CHAI GIFT",
                col: "#22D3EE",
              },
              {
                kicker: "DAILY HOOKS · WHEEL · VAULTS · STREAKS",
                headline: "SPIN 1,500 JACKPOTS.",
                icon: "art/icon_lucky_spinner.png",
                tag: "LUCKY WHEEL",
                col: "#FFE26B",
              },
              {
                kicker: "CLIMB RANKINGS · WEEKLY LEAGUES",
                headline: "CLAIM THE CROWN.",
                icon: "art/icon_trophy_arena.png",
                tag: "+2,000 VICTORY POT",
                col: "#30E682",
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
                    opacity: phase === 2 ? 0.36 : 0.16,
                    mixBlendMode: "screen",
                  }}
                />
                <div style={{ position: "absolute", top: 108, left: 56, right: 112, zIndex: 20 }}>
                  <div style={{ fontFamily: MONO_FONT, fontSize: 20, letterSpacing: "0.14em", color: cur.col }}>
                    {cur.kicker}
                  </div>
                  <div style={{ fontFamily: DISPLAY_FONT, fontSize: 60, lineHeight: 1.0, color: "#FFFFFF", marginTop: 10 }}>
                    {cur.headline}
                  </div>
                </div>

                <VerticalShowcaseBezel borderColor={cur.col} glowColor={`${cur.col}55`}>
                  <Sequence from={beat7Start} durationInFrames={beat7End - beat7Start}>
                    <OffthreadVideo
                      src={staticFile("clips16x9/ui_05_social_wheel_victory.mp4")}
                      playbackRate={288 / (beat7End - beat7Start)}
                      style={{ width: "100%", height: "100%", objectFit: "contain" }}
                      muted
                    />
                  </Sequence>
                </VerticalShowcaseBezel>

                <div
                  style={{
                    position: "absolute",
                    right: 44,
                    top: 760,
                    width: 262,
                    display: "flex",
                    flexDirection: "column",
                    alignItems: "center",
                    padding: "24px 14px",
                    borderRadius: 26,
                    background: "linear-gradient(180deg, rgba(22,52,126,0.95) 0%, rgba(9,22,58,0.97) 100%)",
                    border: `2.5px solid ${cur.col}`,
                    boxShadow: "0 20px 44px rgba(0,0,0,0.72)",
                    zIndex: 25,
                    textAlign: "center",
                  }}
                >
                  <Img
                    src={staticFile(cur.icon)}
                    style={{
                      width: 146,
                      height: 146,
                      objectFit: "contain",
                      transform: `scale(${1 + 0.05 * Math.sin(nowSec * 5)})`,
                    }}
                  />
                  <div style={{ fontFamily: DISPLAY_FONT, fontSize: 25, color: cur.col, marginTop: 14 }}>{cur.tag}</div>
                  <div style={{ fontFamily: MONO_FONT, fontSize: 15, color: "#D9E6FF", marginTop: 6 }}>
                    ZERO GAMEPLAY BANNER ADS
                  </div>
                </div>
              </>
            );
          })()}
        </AbsoluteFill>
      )}

      {/* ========================================================================
          BEAT 8 (45.80s - 52.00s): GRAND MOBILE CHAMPIONSHIP ENDCARD
         ======================================================================== */}
      {isBeat8 && (
        <AbsoluteFill style={{ alignItems: "center" }}>
          <Img
            src={staticFile("art/hero_carrom_club_angled.png")}
            style={{
              position: "absolute",
              inset: 0,
              width: "100%",
              height: "100%",
              objectFit: "cover",
              opacity: 0.44,
              transform: `scale(${1.02 + 0.04 * ((frame - beat8Start) / 372)})`,
            }}
          />
          <Img
            src={staticFile("art/bg_victory_sunburst.png")}
            style={{
              position: "absolute",
              inset: 0,
              width: "100%",
              height: "100%",
              objectFit: "cover",
              opacity: 0.40,
              mixBlendMode: "screen",
            }}
          />
          <div
            style={{
              position: "absolute",
              inset: 0,
              background:
                "linear-gradient(180deg, rgba(6,16,43,0.88) 0%, rgba(11,29,76,0.56) 44%, rgba(5,12,33,0.95) 100%)",
            }}
          />

          {/* Foreground 3D Heroes Left & Right Framing Bottom */}
          <Img
            src={staticFile("art/char_01_arjun_striker.png")}
            style={{
              position: "absolute",
              left: 14,
              bottom: 118,
              height: 360,
              objectFit: "contain",
              opacity: 0.96,
              filter: "drop-shadow(0 18px 34px rgba(0,0,0,0.85))",
            }}
          />
          <Img
            src={staticFile("art/char_04_zara_blitz.png")}
            style={{
              position: "absolute",
              right: 26,
              bottom: 118,
              height: 360,
              objectFit: "contain",
              opacity: 0.96,
              filter: "drop-shadow(0 18px 34px rgba(0,0,0,0.85))",
            }}
          />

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
                  marginTop: 220,
                  width: 900,
                  display: "flex",
                  flexDirection: "column",
                  alignItems: "center",
                  transform: `scale(${interpolate(cPop, [0, 1], [0.82, 1])})`,
                }}
              >
                <div style={{ display: "flex", alignItems: "center", gap: 22 }}>
                  <Img src={staticFile("art/icon_crown_queen.png")} style={{ width: 110, height: 110, objectFit: "contain" }} />
                  <Img
                    src={staticFile("art/icon_trophy_arena.png")}
                    style={{
                      width: 280,
                      height: 280,
                      objectFit: "contain",
                      filter: "drop-shadow(0 24px 44px rgba(0,0,0,0.82))",
                    }}
                  />
                  <Img src={staticFile("art/icon_coin_gold.png")} style={{ width: 110, height: 110, objectFit: "contain" }} />
                </div>

                <div
                  style={{
                    fontFamily: DISPLAY_FONT,
                    fontSize: 96,
                    lineHeight: 0.96,
                    color: "#FFFFFF",
                    textAlign: "center",
                    marginTop: 12,
                    textShadow: "0 10px 28px rgba(0,0,0,0.9)",
                  }}
                >
                  CARROM CLASH
                </div>
                <div
                  style={{
                    fontFamily: MONO_FONT,
                    fontSize: 30,
                    letterSpacing: "0.28em",
                    color: "#FFE26B",
                    marginTop: 10,
                  }}
                >
                  CLUB TOUR
                </div>

                <div style={{ display: "flex", flexWrap: "wrap", justifyContent: "center", gap: 12, marginTop: 28 }}>
                  {["EQUAL WEIGHT PHYSICS", "ONLINE & OFFLINE", "20 TRICK SHOTS", "8 LANGUAGES"].map((chip) => (
                    <div
                      key={chip}
                      style={{
                        fontFamily: BODY_FONT,
                        fontSize: 21,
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
                    padding: "22px 68px",
                    borderRadius: 28,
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

                <div style={{ display: "flex", gap: 16, marginTop: 24 }}>
                  {["GET IT ON GOOGLE PLAY", "DOWNLOAD ON APP STORE"].map((store) => (
                    <div
                      key={store}
                      style={{
                        background: "rgba(7, 17, 46, 0.95)",
                        border: "2px solid rgba(255,255,255,0.45)",
                        borderRadius: 14,
                        padding: "11px 20px",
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
            );
          })()}
        </AbsoluteFill>
      )}
    </AbsoluteFill>
  );
};
