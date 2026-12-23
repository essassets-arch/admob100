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

export interface AlignedBeatProp {
  id: string;
  label: string;
  clipFile: string;
  captionPlacement: "lower-safe" | "chin-clear-high" | "upper-demo" | "split-seam" | "center-hero";
  stickyHookText?: string;
  featurePill: string;
  ttsText: string;
  captionText: string;
  startSec: number;
  endSec: number;
  durationSec: number;
  words: WordTiming[];
}

export interface PromoCompositionProps {
  lang?: "en" | "hi";
  brandName: string;
  shortName: string;
  totalDurationSec: number;
  voiceoverFile: string;
  musicAndSfxFile: string;
  accentColor: string;
  secondaryAccentColor: string;
  emeraldCtaColor: string;
  stageBgColor: string;
  tagline?: string;
  ctaTitle?: string;
  ctaSubtitle?: string;
  ctaChips?: string[];
  ctaButtonText?: string;
  ctaStoreBadges?: string[];
  captionStyle: CaptionStylePreset;
  beats: AlignedBeatProp[];
}

export const CarromPromoComposition: React.FC<PromoCompositionProps> = ({
  lang = "en",
  captionStyle,
  voiceoverFile,
  musicAndSfxFile,
  accentColor,
  tagline = "CARROM CLASH • 8 LANGUAGES • ONLINE & OFFLINE",
  ctaTitle = "CARROM CLASH",
  ctaSubtitle = "CLUB TOUR",
  ctaChips = ["1v1 & 2v2 ONLINE", "PLAY VS COMPUTER", "20 TRICK SHOTS"],
  ctaButtonText = "PLAY FREE NOW",
  ctaStoreBadges = ["GET IT ON GOOGLE PLAY", "DOWNLOAD ON APP STORE"],
  beats,
}) => {
  useCarromFontsLoaded();
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const nowSec = frame / fps;

  const b1 = beats[0];
  const b2 = beats[1];
  const b3 = beats[2];
  const b4 = beats[3];
  const b5 = beats[4];

  const activeBeat =
    beats.find((b) => nowSec >= b.startSec && nowSec < b.endSec) ?? beats[beats.length - 1];

  const inCta = activeBeat.id === "cta-store";

  // Subtle ambient background glow rotation/drift
  const glowPulse = 0.85 + 0.15 * Math.sin(nowSec * 2.4);

  // Beat-reactive subtle viewport scale push-in (never static dead frame!)
  let viewportScale = 1.0;
  let viewportOrigin = "50% 48%";
  if (activeBeat.id === "hook-break") {
    const p = Math.min(1, Math.max(0, (nowSec - b1.startSec) / b1.durationSec));
    viewportScale = interpolate(p, [0, 0.25, 1], [1.0, 1.06, 1.02]);
  } else if (activeBeat.id === "how-aim-queen") {
    const p = Math.min(1, Math.max(0, (nowSec - b2.startSec) / b2.durationSec));
    viewportScale = interpolate(p, [0, 0.3, 0.65, 1], [1.01, 1.08, 1.06, 1.02]);
    viewportOrigin = "50% 46%";
  } else if (activeBeat.id === "modes-tour") {
    const p = Math.min(1, Math.max(0, (nowSec - b3.startSec) / b3.durationSec));
    viewportScale = interpolate(p, [0, 0.5, 1], [1.0, 1.03, 1.0]);
  } else if (activeBeat.id === "rewards-victory") {
    const p = Math.min(1, Math.max(0, (nowSec - b4.startSec) / b4.durationSec));
    viewportScale = interpolate(p, [0, 0.72, 1], [1.0, 1.02, 1.06]);
  }

  const headerSpring = spring({
    frame: Math.max(0, frame - Math.round(activeBeat.startSec * fps)),
    fps,
    config: { damping: 16, stiffness: 220 },
  });

  const ctaRelFrame = Math.max(0, frame - Math.round(b5.startSec * fps));
  const ctaPop = spring({
    frame: ctaRelFrame,
    fps,
    config: { damping: 14, stiffness: 180 },
  });

  const allGroups = beats.map((b) => b.words);

  return (
    <AbsoluteFill style={{ backgroundColor: "#06102B", overflow: "hidden" }}>
      {/* Audio Track 1: Pre-ducked Club Groove + 23 Frame-Synced Carrom Studio SFX */}
      <Audio src={staticFile(musicAndSfxFile)} volume={1} />
      {/* Audio Track 2: Studio Indian English Male Voiceover offset +0.30s so Break Snap lands first */}
      <Sequence from={Math.round(0.3 * fps)}>
        <Audio src={staticFile(voiceoverFile)} volume={1} />
      </Sequence>

      {/* Atmospheric Royal Sapphire Stage Backdrop */}
      <AbsoluteFill>
        <Img
          src={staticFile("art/bg_royal_lobby.png")}
          style={{
            width: "100%",
            height: "100%",
            objectFit: "cover",
            opacity: 0.42,
            transform: `scale(${1.04 + 0.02 * Math.sin(nowSec * 0.7)})`,
          }}
        />
        <div
          style={{
            position: "absolute",
            inset: 0,
            background:
              "radial-gradient(circle at 46% 42%, rgba(28, 72, 178, 0.35) 0%, rgba(7, 17, 46, 0.88) 72%, rgba(4, 9, 28, 0.96) 100%)",
          }}
        />
        <div
          style={{
            position: "absolute",
            top: 260,
            left: 160,
            width: 680,
            height: 680,
            borderRadius: "50%",
            background: `radial-gradient(circle, rgba(245, 184, 65, ${0.14 * glowPulse}) 0%, transparent 70%)`,
          }}
        />
      </AbsoluteFill>

      {/* Top Sticky Hook / Feature Banner (inside 9:16 top safe zone y=112..182px) */}
      {!inCta && (
        <div
          style={{
            position: "absolute",
            top: 110,
            left: 56,
            right: 112,
            display: "flex",
            justifyContent: "center",
            zIndex: 45,
            transform: `translateY(${interpolate(headerSpring, [0, 1], [-14, 0])}px) scale(${interpolate(
              headerSpring,
              [0, 1],
              [0.92, 1]
            )})`,
          }}
        >
          {activeBeat.stickyHookText ? (
            <div
              style={{
                background: "linear-gradient(180deg, #FBD262 0%, #DB9B1A 100%)",
                color: "#081436",
                fontFamily: DISPLAY_FONT,
                fontSize: lang === "hi" ? 30 : 34,
                lineHeight: lang === "hi" ? 1.35 : 1.15,
                letterSpacing: "0.02em",
                padding: "10px 28px",
                borderRadius: 999,
                border: "2px solid #FFEAA3",
                boxShadow: "0 6px 0 #8E5E05, 0 14px 32px rgba(0,0,0,0.65)",
              }}
            >
              {activeBeat.stickyHookText}
            </div>
          ) : (
            <div
              style={{
                background: "linear-gradient(180deg, rgba(19, 49, 122, 0.94) 0%, rgba(10, 26, 70, 0.96) 100%)",
                color: accentColor,
                fontFamily: MONO_FONT,
                fontSize: 22,
                letterSpacing: "0.06em",
                padding: "10px 26px",
                borderRadius: 999,
                border: "1.5px solid rgba(245, 184, 65, 0.55)",
                boxShadow: "0 5px 0 #050E26, 0 12px 26px rgba(0,0,0,0.55)",
              }}
            >
              {activeBeat.featurePill}
            </div>
          )}
        </div>
      )}

      {/* Word-Locked Kinetic Captions (always cleanly above the gameplay bezel!) */}
      <CapCutCaptions
        groups={allGroups}
        lang={lang}
        stylePreset={captionStyle}
        placement="upper-demo"
        highlightColor="#FACC15"
        emphasisColor="#22D3EE"
      />

      {/* Active Gameplay Frame (Beats 1–4): Positioned inside Reels/Shorts Safe Zone */}
      {!inCta && (
        <div
          style={{
            position: "absolute",
            top: 344,
            left: 120,
            width: 738,
            height: 1312,
            borderRadius: 40,
            overflow: "hidden",
            border: "4px solid rgba(245, 184, 65, 0.72)",
            boxShadow:
              "0 0 0 1px rgba(255,255,255,0.14), 0 32px 80px rgba(0,0,0,0.85), 0 0 42px rgba(245,184,65,0.16)",
            backgroundColor: "#081436",
            zIndex: 20,
          }}
        >
          <div
            style={{
              width: "100%",
              height: "100%",
              transform: `scale(${viewportScale})`,
              transformOrigin: viewportOrigin,
            }}
          >
            {/* Clip 1: Hook Break Shot */}
            <Sequence from={Math.round(b1.startSec * fps)} durationInFrames={Math.ceil(b1.durationSec * fps)}>
              <OffthreadVideo
                src={staticFile(`clips/${b1.clipFile}`)}
                style={{ width: "100%", height: "100%", objectFit: "cover" }}
                muted
              />
            </Sequence>

            {/* Clip 2: Slide, Aim & Queen Cover */}
            <Sequence from={Math.round(b2.startSec * fps)} durationInFrames={Math.ceil(b2.durationSec * fps)}>
              <OffthreadVideo
                src={staticFile(`clips/${b2.clipFile}`)}
                style={{ width: "100%", height: "100%", objectFit: "cover" }}
                muted
              />
            </Sequence>

            {/* Clip 3: Online 1v1/2v2 Clubs, Play vs Computer & Trick Shots */}
            <Sequence from={Math.round(b3.startSec * fps)} durationInFrames={Math.ceil(b3.durationSec * fps)}>
              <OffthreadVideo
                src={staticFile(`clips/${b3.clipFile}`)}
                style={{ width: "100%", height: "100%", objectFit: "cover" }}
                muted
              />
            </Sequence>

            {/* Clip 4: Lucky Wheel, Armory, Live Chat & Victory */}
            <Sequence from={Math.round(b4.startSec * fps)} durationInFrames={Math.ceil(b4.durationSec * fps)}>
              <OffthreadVideo
                src={staticFile(`clips/${b4.clipFile}`)}
                style={{ width: "100%", height: "100%", objectFit: "cover" }}
                muted
              />
            </Sequence>
          </div>

          {/* Animated Tap Accent right onto PLAY VS COMPUTER button on Lobby */}
          <AnimatedCursorTap
            x={370}
            y={972}
            tapAtSec={b3.startSec + (lang === "hi" ? 2.45 * (5.25 / 6.40) : 2.45)}
            accentColor="#22D3EE"
          />

          {/* Subtle Inner Top Glare Bevel */}
          <div
            style={{
              position: "absolute",
              inset: 0,
              borderRadius: 38,
              border: "2px solid rgba(255,255,255,0.12)",
              pointerEvents: "none",
            }}
          />
        </div>
      )}

      {/* Side Feature Badge Rail along subtle right breathing margin during Beat 3 & 4 */}
      {!inCta && (
        <div
          style={{
            position: "absolute",
            bottom: 162,
            left: 56,
            right: 112,
            display: "flex",
            justifyContent: "center",
            alignItems: "center",
            gap: 14,
            zIndex: 35,
          }}
        >
          <Img src={staticFile("art/icon_club_crest.png")} style={{ width: 42, height: 42, objectFit: "contain" }} />
          <span
            style={{
              fontFamily: BODY_FONT,
              fontSize: 22,
              lineHeight: 1.35,
              color: "#D9E6FF",
              letterSpacing: "0.03em",
            }}
          >
            {tagline}
          </span>
        </div>
      )}

      {/* ========================================================================
          BEAT 5: Hero Store CTA End Card (20.56s -> 23.92s)
         ======================================================================== */}
      {inCta && (
        <AbsoluteFill
          style={{
            justifyContent: "center",
            alignItems: "center",
            padding: "130px 92px 260px 64px",
            zIndex: 30,
          }}
        >
          {/* Cinematic Angled Carrom Hero Photo Background (strict zIndex: 0 behind foreground) */}
          <AbsoluteFill style={{ zIndex: 0, pointerEvents: "none" }}>
            <Img
              src={staticFile("art/hero_carrom_club_angled.png")}
              style={{ width: "100%", height: "100%", objectFit: "cover", opacity: 0.42 }}
            />
            <Img
              src={staticFile("art/bg_victory_sunburst.png")}
              style={{
                width: "100%",
                height: "100%",
                objectFit: "cover",
                opacity: 0.38,
                mixBlendMode: "screen",
              }}
            />
            <div
              style={{
                position: "absolute",
                inset: 0,
                background:
                  "linear-gradient(180deg, rgba(6,16,43,0.88) 0%, rgba(11,29,76,0.58) 46%, rgba(5,12,33,0.92) 100%)",
              }}
            />
          </AbsoluteFill>

          {/* Foreground CTA Stack (strictly zIndex: 5 above all background overlays) */}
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
            {/* 3D Trophy & Floating Queen + Coin Halo */}
            <div
              style={{
                position: "relative",
                width: 520,
                height: 390,
                marginTop: 150,
                display: "flex",
                justifyContent: "center",
                alignItems: "center",
                transform: `scale(${interpolate(ctaPop, [0, 1], [0.76, 1])})`,
              }}
            >
              <Img
                src={staticFile("art/icon_crown_queen.png")}
                style={{
                  position: "absolute",
                  left: 14,
                  top: 38,
                  width: 132,
                  height: 132,
                  objectFit: "contain",
                  transform: `rotate(-12deg) translateY(${Math.sin(nowSec * 3.2) * 8}px)`,
                  filter: "drop-shadow(0 16px 24px rgba(0,0,0,0.65))",
                }}
              />
              <Img
                src={staticFile("art/icon_coin_gold.png")}
                style={{
                  position: "absolute",
                  right: 18,
                  top: 52,
                  width: 126,
                  height: 126,
                  objectFit: "contain",
                  transform: `rotate(10deg) translateY(${Math.cos(nowSec * 3.0) * 8}px)`,
                  filter: "drop-shadow(0 16px 24px rgba(0,0,0,0.65))",
                }}
              />
              <Img
                src={staticFile("art/icon_trophy_arena.png")}
                style={{
                  width: 340,
                  height: 340,
                  objectFit: "contain",
                  filter: "drop-shadow(0 28px 46px rgba(0,0,0,0.8))",
                }}
              />
            </div>

            {/* Brand Display Title */}
            <div
              style={{
                marginTop: 10,
                textAlign: "center",
                transform: `translateY(${interpolate(ctaPop, [0, 1], [24, 0])}px)`,
              }}
            >
              <div
                style={{
                  fontFamily: DISPLAY_FONT,
                  fontSize: 84,
                  lineHeight: 1.0,
                  color: "#FFFFFF",
                  letterSpacing: "0.02em",
                  textShadow: "0 8px 26px rgba(0,0,0,0.85)",
                }}
              >
                {ctaTitle}
              </div>
              <div
                style={{
                  marginTop: 10,
                  fontFamily: MONO_FONT,
                  fontSize: 30,
                  letterSpacing: "0.26em",
                  color: accentColor,
                  textShadow: "0 4px 14px rgba(0,0,0,0.7)",
                }}
              >
                {ctaSubtitle}
              </div>
            </div>

            {/* Mode Chips */}
            <div
              style={{
                marginTop: 28,
                display: "flex",
                flexWrap: "wrap",
                justifyContent: "center",
                gap: 12,
              }}
            >
              {ctaChips.map((label) => (
                <div
                  key={label}
                  style={{
                    fontFamily: BODY_FONT,
                    fontSize: 22,
                    lineHeight: 1.35,
                    color: "#FFFFFF",
                    background: "rgba(13, 35, 88, 0.94)",
                    border: "2px solid rgba(245, 184, 65, 0.72)",
                    padding: "9px 20px",
                    borderRadius: 999,
                    boxShadow: "0 8px 18px rgba(0,0,0,0.45)",
                  }}
                >
                  {label}
                </div>
              ))}
            </div>

            {/* Hero Tactile Emerald CTA Button */}
            <div
              style={{
                marginTop: 34,
                width: "100%",
                maxWidth: 660,
                padding: "22px 36px",
                borderRadius: 28,
                background: "linear-gradient(180deg, #32D577 0%, #1CA352 100%)",
                border: "2px solid #80F2AD",
                boxShadow: "0 10px 0 #106A34, 0 24px 48px rgba(0,0,0,0.68)",
                textAlign: "center",
                transform: `scale(${1 + 0.025 * Math.sin(nowSec * 6)})`,
              }}
            >
              <div
                style={{
                  fontFamily: DISPLAY_FONT,
                  fontSize: 44,
                  lineHeight: 1.3,
                  color: "#FFFFFF",
                  letterSpacing: "0.03em",
                  textShadow: "0 3px 0 #0D572A",
                }}
              >
                {ctaButtonText}
              </div>
            </div>

            {/* Dual Store Availability Badges (High Contrast Clear of Bottom Chrome) */}
            <div
              style={{
                marginTop: 28,
                display: "flex",
                gap: 16,
                justifyContent: "center",
                alignItems: "center",
                flexWrap: "wrap",
              }}
            >
              {ctaStoreBadges.map((store) => (
                <div
                  key={store}
                  style={{
                    background: "rgba(9, 20, 52, 0.96)",
                    border: "2px solid rgba(255, 255, 255, 0.48)",
                    borderRadius: 16,
                    padding: "12px 20px",
                    fontFamily: MONO_FONT,
                    fontSize: lang === "hi" ? 18 : 20,
                    lineHeight: 1.35,
                    color: "#FFFFFF",
                    letterSpacing: "0.03em",
                    boxShadow: "0 8px 22px rgba(0,0,0,0.55)",
                  }}
                >
                  {store}
                </div>
              ))}
            </div>
          </div>
        </AbsoluteFill>
      )}
    </AbsoluteFill>
  );
};
