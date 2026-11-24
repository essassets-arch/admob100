import React from "react";
import { Pressable, StyleSheet, Text, View } from "react-native";
import { CameraView, useCameraPermissions } from "expo-camera";
import { STUDIO_FONTS, type MonitorPalette } from "../theme";

interface Props {
  enabled: boolean;
  dimOpacity: number;
  palette: MonitorPalette;
}

export const CameraBackdrop: React.FC<Props> = ({ enabled, dimOpacity, palette }) => {
  const [permission, requestPermission] = useCameraPermissions();

  if (!enabled) return null;

  if (!permission?.granted) {
    return (
      <View style={[StyleSheet.absoluteFill, styles.permWrap]}>
        <View
          style={[
            styles.permCard,
            { backgroundColor: palette.surfaceElevated, borderColor: palette.tungsten }
          ]}
        >
          <Text style={[styles.permTitle, { color: palette.ink }]}>Front-Camera Framing Preview</Text>
          <Text style={[styles.permSub, { color: palette.inkMuted }]}>
            Preview your eye-line and lighting right behind your script. Zero footage leaves your device.
          </Text>
          <Pressable
            onPress={() => void requestPermission()}
            style={[styles.permBtn, { backgroundColor: palette.tungsten }]}
          >
            <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13, color: palette.onTungsten }}>
              Enable Front Camera
            </Text>
          </Pressable>
        </View>
      </View>
    );
  }

  return (
    <View pointerEvents="none" style={StyleSheet.absoluteFill}>
      <CameraView style={StyleSheet.absoluteFill} facing="front" />
      {/* Rule-of-Thirds Cinema Framing Guides */}
      <View style={styles.thirdsRow1} />
      <View style={styles.thirdsRow2} />
      <View style={styles.thirdsCol1} />
      <View style={styles.thirdsCol2} />
      {/* Adjustable Contrast Scrim so Script Stays 100% Razor-Sharp */}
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
  permWrap: {
    alignItems: "center",
    justifyContent: "flex-end",
    paddingBottom: 155,
    paddingHorizontal: 20,
    zIndex: 5
  },
  permCard: {
    borderWidth: 1.5,
    borderRadius: 14,
    padding: 14,
    maxWidth: 340,
    alignItems: "center"
  },
  permTitle: { fontFamily: STUDIO_FONTS.displaySemi, fontSize: 15 },
  permSub: { fontFamily: STUDIO_FONTS.sans, fontSize: 12, textAlign: "center", marginTop: 4, lineHeight: 17 },
  permBtn: { marginTop: 10, borderRadius: 9, paddingHorizontal: 14, paddingVertical: 8 },
  thirdsRow1: { position: "absolute", left: 0, right: 0, top: "33.3%", height: 1, backgroundColor: "rgba(255,255,255,0.16)" },
  thirdsRow2: { position: "absolute", left: 0, right: 0, top: "66.6%", height: 1, backgroundColor: "rgba(255,255,255,0.16)" },
  thirdsCol1: { position: "absolute", top: 0, bottom: 0, left: "33.3%", width: 1, backgroundColor: "rgba(255,255,255,0.16)" },
  thirdsCol2: { position: "absolute", top: 0, bottom: 0, left: "66.6%", width: 1, backgroundColor: "rgba(255,255,255,0.16)" }
});
