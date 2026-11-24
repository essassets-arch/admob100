import React, { useState } from "react";
import { Modal, Pressable, StyleSheet, Text, View } from "react-native";
import { playStudioSfx } from "../audio/soundEngine";
import { CameraLensIcon, ClapperIcon, MirrorHIcon, PlayIcon } from "./StudioIcons";
import { STUDIO_FONTS, type MonitorPalette } from "../theme";

interface Props {
  visible: boolean;
  palette: MonitorPalette;
  soundEnabled: boolean;
  onFinish: () => void;
  onClose: () => void;
}

const STEPS = [
  {
    tag: "STEP 1 OF 3",
    title: "Lock Natural Eye Contact on Lens",
    body: "The prompter switches to zero-glare black when you hit Play. Keep the Tungsten eye-line band near your phone's front camera lens so you look naturally at viewers.",
    tip: "Tip: Try Narrow Lens margins in Rig settings so your eyes never drift side-to-side."
  },
  {
    tag: "STEP 2 OF 3",
    title: "Pace Naturally with WPM & Cues",
    body: "Most talking-head creators sound effortless around 130–150 WPM. Insert [PAUSE 2s] or [SMILE] markers inside the editor — spoken duration updates automatically.",
    tip: "Keyboard / Pedal: Space = Roll/Pause · ↑/↓ = Speed · R = Rewind · M = Mirror."
  },
  {
    tag: "STEP 3 OF 3",
    title: "Glass-Rig Mirror & Camera Overlay",
    body: "Using a physical beam-splitter teleprompter? Tap Mirror H once inside the prompter. Filming handheld? Toggle the Camera icon for live Rule-of-Thirds framing.",
    tip: "Turn on 'Mute Audio While Rolling' in Rig settings when recording with a lapel mic."
  }
] as const;

export const QuickStartGuideModal: React.FC<Props> = ({
  visible,
  palette,
  soundEnabled,
  onFinish,
  onClose
}) => {
  const [idx, setIdx] = useState(0);
  const step = STEPS[idx];

  const handleNext = () => {
    if (idx < STEPS.length - 1) {
      playStudioSfx("speed_tick", soundEnabled);
      setIdx((i) => i + 1);
    } else {
      playStudioSfx("take_saved", soundEnabled);
      setIdx(0);
      onFinish();
    }
  };

  return (
    <Modal visible={visible} transparent animationType="fade">
      <View style={styles.backdrop}>
        <View style={[styles.card, { backgroundColor: palette.surface }]}>
          <View style={styles.topRow}>
            <View style={{ flexDirection: "row", alignItems: "center", gap: 6 }}>
              {idx === 0 && <PlayIcon color={palette.tungsten} size={13} />}
              {idx === 1 && <ClapperIcon color={palette.tungsten} size={14} />}
              {idx === 2 && <MirrorHIcon color={palette.tungsten} size={14} />}
              <Text style={[styles.tag, { color: palette.tungsten }]}>{step.tag}</Text>
            </View>
            <Pressable
              onPress={() => {
                playStudioSfx("tap", soundEnabled);
                setIdx(0);
                onClose();
              }}
            >
              <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 13, color: palette.inkMuted }}>
                Skip
              </Text>
            </Pressable>
          </View>

          <View style={styles.bars}>
            {STEPS.map((_, i) => (
              <View
                key={i}
                style={[
                  styles.bar,
                  { backgroundColor: i <= idx ? palette.accent : palette.surfaceMuted }
                ]}
              />
            ))}
          </View>

          <View style={styles.visualBox}>
            {idx === 0 && (
              <View style={{ width: "100%", alignItems: "center", gap: 8 }}>
                <View style={styles.eyePreview}>
                  <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: "#FFFFFF" }}>
                    ▶  Look directly at the lens here  ◀
                  </Text>
                </View>
                <Text style={{ fontFamily: STUDIO_FONTS.mono, fontSize: 10.5, color: "#94A3B8" }}>
                  ZERO-GLARE BLACK PROMPTER STAGE
                </Text>
              </View>
            )}
            {idx === 1 && (
              <View style={{ width: "100%", alignItems: "center", gap: 8 }}>
                <View style={styles.cuePreview}>
                  <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 11.5, color: "#FDE68A" }}>
                    ★ PAUSE 2S · SMILE AT LENS
                  </Text>
                </View>
                <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 12, color: "#F59E0B" }}>
                  140 WPM · EST. 1m 01s
                </Text>
              </View>
            )}
            {idx === 2 && (
              <View style={{ flexDirection: "row", gap: 20, alignItems: "center" }}>
                <View style={{ alignItems: "center", gap: 5 }}>
                  <MirrorHIcon color="#F59E0B" size={26} />
                  <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 10, color: "#F8FAFC" }}>MIRROR H/V</Text>
                </View>
                <View style={{ width: 1, height: 32, backgroundColor: "rgba(255,255,255,0.2)" }} />
                <View style={{ alignItems: "center", gap: 5 }}>
                  <CameraLensIcon color="#EF4444" size={26} />
                  <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 10, color: "#F8FAFC" }}>CAM OVERLAY</Text>
                </View>
              </View>
            )}
          </View>

          <Text style={[styles.title, { color: palette.ink }]}>{step.title}</Text>
          <Text style={[styles.body, { color: palette.inkMuted }]}>{step.body}</Text>

          <View style={[styles.tipBox, { backgroundColor: palette.surfaceMuted }]}>
            <Text style={{ fontFamily: STUDIO_FONTS.sansMedium, fontSize: 12, color: palette.ink, lineHeight: 17 }}>
              {step.tip}
            </Text>
          </View>

          <Pressable
            onPress={handleNext}
            style={[styles.nextBtn, { backgroundColor: palette.accent }]}
          >
            <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14.5, color: palette.onAccent }}>
              {idx < STEPS.length - 1 ? "Next Step →" : "Start Filming →"}
            </Text>
          </Pressable>
        </View>
      </View>
    </Modal>
  );
};

const styles = StyleSheet.create({
  backdrop: {
    flex: 1,
    backgroundColor: "rgba(15, 23, 42, 0.56)",
    alignItems: "center",
    justifyContent: "center",
    padding: 20
  },
  card: {
    width: "100%",
    maxWidth: 380,
    borderRadius: 22,
    padding: 20,
    shadowColor: "#000000",
    shadowOffset: { width: 0, height: 12 },
    shadowOpacity: 0.2,
    shadowRadius: 24,
    elevation: 8
  },
  topRow: { flexDirection: "row", justifyContent: "space-between", alignItems: "center", marginBottom: 12 },
  tag: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 10.5, letterSpacing: 0.9 },
  bars: { flexDirection: "row", gap: 6, marginBottom: 16 },
  bar: { flex: 1, height: 4, borderRadius: 99 },
  visualBox: {
    backgroundColor: "#090B0F",
    borderRadius: 14,
    paddingVertical: 20,
    paddingHorizontal: 14,
    alignItems: "center",
    justifyContent: "center",
    marginBottom: 16
  },
  eyePreview: {
    borderTopWidth: 1.5,
    borderBottomWidth: 1.5,
    borderColor: "#F59E0B",
    paddingVertical: 8,
    paddingHorizontal: 12
  },
  cuePreview: {
    backgroundColor: "rgba(245, 158, 11, 0.18)",
    borderRadius: 8,
    paddingHorizontal: 11,
    paddingVertical: 6
  },
  title: { fontFamily: STUDIO_FONTS.display, fontSize: 20, lineHeight: 25 },
  body: { fontFamily: STUDIO_FONTS.sans, fontSize: 13.5, lineHeight: 20, marginTop: 6, marginBottom: 14 },
  tipBox: { borderRadius: 11, padding: 11, marginBottom: 16 },
  nextBtn: { width: "100%", borderRadius: 12, paddingVertical: 14, alignItems: "center" }
});
