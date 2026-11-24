import React, { useEffect, useRef, useState } from "react";
import { StyleSheet, Text, View } from "react-native";
import { STUDIO_FONTS, type MonitorPalette } from "../theme";

interface Props {
  enabled: boolean;
  dimOpacity: number;
  palette: MonitorPalette;
}

/**
 * Web Front-Camera Framing Preview using getUserMedia with graceful
 * Rule-of-Thirds Cinema Viewfinder fallback when webcam access is unavailable.
 */
export const CameraBackdrop: React.FC<Props> = ({ enabled, dimOpacity, palette }) => {
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const [liveReady, setLiveReady] = useState(false);

  useEffect(() => {
    if (!enabled) {
      setLiveReady(false);
      return;
    }
    let activeStream: MediaStream | null = null;
    let cancelled = false;

    if (typeof navigator !== "undefined" && navigator.mediaDevices?.getUserMedia) {
      navigator.mediaDevices
        .getUserMedia({ video: { facingMode: "user" }, audio: false })
        .then((stream) => {
          if (cancelled) {
            stream.getTracks().forEach((t) => t.stop());
            return;
          }
          activeStream = stream;
          if (videoRef.current) {
            videoRef.current.srcObject = stream;
            void videoRef.current.play().catch(() => {});
          }
          setLiveReady(true);
        })
        .catch(() => {
          setLiveReady(false);
        });
    }

    return () => {
      cancelled = true;
      if (activeStream) {
        activeStream.getTracks().forEach((t) => t.stop());
      }
    };
  }, [enabled]);

  if (!enabled) return null;

  return (
    <View pointerEvents="none" style={[StyleSheet.absoluteFill, { overflow: "hidden" }]}>
      {liveReady ? (
        <video
          ref={videoRef}
          autoPlay
          playsInline
          muted
          style={{
            position: "absolute",
            inset: 0,
            width: "100%",
            height: "100%",
            objectFit: "cover",
            transform: "scaleX(-1)"
          }}
        />
      ) : (
        <View style={[StyleSheet.absoluteFill, styles.simBackdrop]}>
          <View style={[styles.simLensHalo, { borderColor: palette.tungsten }]} />
          <Text style={[styles.simLabel, { color: palette.inkMuted }]}>
            VIEWFINDER FRAMING GUIDE · 16:9 / 9:16 SAFE ZONE
          </Text>
        </View>
      )}

      {/* Rule-of-Thirds Framing Grid */}
      <View style={styles.thirdsRow1} />
      <View style={styles.thirdsRow2} />
      <View style={styles.thirdsCol1} />
      <View style={styles.thirdsCol2} />

      {/* Contrast Dimming Scrim */}
      <View
        style={[
          StyleSheet.absoluteFill,
          { backgroundColor: `rgba(5, 7, 12, ${Math.max(0.25, Math.min(0.88, dimOpacity))})` }
        ]}
      />
    </View>
  );
};

const styles = StyleSheet.create({
  simBackdrop: {
    backgroundColor: "#0D131D",
    alignItems: "center",
    justifyContent: "center"
  },
  simLensHalo: {
    width: 180,
    height: 180,
    borderRadius: 999,
    borderWidth: 1,
    opacity: 0.28
  },
  simLabel: {
    position: "absolute",
    bottom: 130,
    fontFamily: STUDIO_FONTS.mono,
    fontSize: 10,
    letterSpacing: 1.1,
    opacity: 0.7
  },
  thirdsRow1: { position: "absolute", left: 0, right: 0, top: "33.3%", height: 1, backgroundColor: "rgba(255,255,255,0.16)" },
  thirdsRow2: { position: "absolute", left: 0, right: 0, top: "66.6%", height: 1, backgroundColor: "rgba(255,255,255,0.16)" },
  thirdsCol1: { position: "absolute", top: 0, bottom: 0, left: "33.3%", width: 1, backgroundColor: "rgba(255,255,255,0.16)" },
  thirdsCol2: { position: "absolute", top: 0, bottom: 0, left: "66.6%", width: 1, backgroundColor: "rgba(255,255,255,0.16)" }
});
