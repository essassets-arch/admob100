import React from "react";
import { AbsoluteFill, Img, staticFile } from "remotion";
import { BODY_FONT, DISPLAY_FONT, MONO_FONT, useCarromFontsLoaded } from "./Fonts";

export const CarromThumbnail16x9: React.FC = () => {
  useCarromFontsLoaded();
  return (
    <AbsoluteFill style={{ backgroundColor: "#06102B", overflow: "hidden" }}>
      {/* Angled 3D Walnut Carrom Hero Backdrop */}
      <Img
        src={staticFile("art/hero_carrom_club_angled.png")}
        style={{
          position: "absolute",
          right: -60,
          width: 1120,
          height: "100%",
          objectFit: "cover",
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
          opacity: 0.34,
          mixBlendMode: "screen",
        }}
      />

      {/* Strong Left-Side Readability Scrim */}
      <div
        style={{
          position: "absolute",
          inset: 0,
          background:
            "linear-gradient(96deg, rgba(5,13,36,0.98) 0%, rgba(7,19,54,0.90) 44%, rgba(7,19,54,0.22) 78%, rgba(5,13,36,0.52) 100%)",
        }}
      />

      {/* High-Impact Left Third CTR Typography */}
      <div
        style={{
          position: "absolute",
          left: 64,
          top: 62,
          bottom: 58,
          width: 640,
          display: "flex",
          flexDirection: "column",
          justifyContent: "space-between",
          zIndex: 20,
        }}
      >
        <div
          style={{
            display: "inline-flex",
            alignSelf: "flex-start",
            alignItems: "center",
            gap: 12,
            background: "rgba(18, 92, 54, 0.72)",
            border: "2.5px solid #30E682",
            borderRadius: 999,
            padding: "9px 22px",
            boxShadow: "0 10px 26px rgba(0,0,0,0.65)",
          }}
        >
          <span style={{ fontFamily: MONO_FONT, fontSize: 19, letterSpacing: "0.14em", color: "#58F59D" }}>
            EQUAL WEIGHT · ZERO PAY-TO-WIN
          </span>
        </div>

        <div>
          <div
            style={{
              fontFamily: DISPLAY_FONT,
              fontSize: 96,
              lineHeight: 0.92,
              color: "#FFFFFF",
              textShadow: "0 8px 28px rgba(0,0,0,0.92)",
            }}
          >
            PURE SKILL
          </div>
          <div
            style={{
              fontFamily: DISPLAY_FONT,
              fontSize: 112,
              lineHeight: 0.95,
              color: "#FFE26B",
              textShadow: "0 8px 28px rgba(0,0,0,0.92)",
              marginTop: 4,
            }}
          >
            CARROM
          </div>
          <div
            style={{
              fontFamily: BODY_FONT,
              fontSize: 25,
              lineHeight: 1.3,
              whiteSpace: "nowrap",
              color: "#D9E6FF",
              marginTop: 14,
              textShadow: "0 4px 12px rgba(0,0,0,0.9)",
            }}
          >
            Online 1v1 &amp; 2v2 · Pass &amp; Play · 20 Trick Shots
          </div>
        </div>

        <div style={{ display: "flex", alignItems: "center", gap: 18 }}>
          <div
            style={{
              background: "linear-gradient(180deg, #32D577 0%, #1CA352 100%)",
              border: "2px solid #80F2AD",
              borderRadius: 18,
              padding: "12px 28px",
              boxShadow: "0 7px 0 #106A34, 0 18px 34px rgba(0,0,0,0.7)",
              flexShrink: 0,
            }}
          >
            <span style={{ fontFamily: DISPLAY_FONT, fontSize: 27, color: "#FFFFFF", whiteSpace: "nowrap" }}>
              PLAY FREE NOW
            </span>
          </div>
          <span
            style={{
              fontFamily: MONO_FONT,
              fontSize: 20,
              color: "#FFE26B",
              letterSpacing: "0.10em",
              whiteSpace: "nowrap",
            }}
          >
            CARROM CLASH
          </span>
        </div>
      </div>

      {/* Foreground 3D Heroes, Onyx Striker & Crimson Queen Sightline */}
      <Img
        src={staticFile("art/striker_obsidian_crown.png")}
        style={{
          position: "absolute",
          left: 694,
          bottom: 50,
          width: 150,
          height: 150,
          objectFit: "contain",
          zIndex: 15,
          filter: "drop-shadow(0 18px 32px rgba(0,0,0,0.85))",
        }}
      />
      <Img
        src={staticFile("art/piece_queen_crimson.png")}
        style={{
          position: "absolute",
          right: 292,
          top: 132,
          width: 132,
          height: 132,
          objectFit: "contain",
          zIndex: 15,
          filter: "drop-shadow(0 16px 32px rgba(255,23,68,0.65))",
        }}
      />
      <Img
        src={staticFile("art/char_01_arjun_striker.png")}
        style={{
          position: "absolute",
          right: 176,
          bottom: -22,
          height: 438,
          objectFit: "contain",
          zIndex: 16,
          filter: "drop-shadow(0 24px 44px rgba(0,0,0,0.9))",
        }}
      />
      <Img
        src={staticFile("art/char_02_meera_queen.png")}
        style={{
          position: "absolute",
          right: 2,
          bottom: -24,
          height: 430,
          objectFit: "contain",
          zIndex: 17,
          filter: "drop-shadow(0 24px 44px rgba(0,0,0,0.9))",
        }}
      />
    </AbsoluteFill>
  );
};
