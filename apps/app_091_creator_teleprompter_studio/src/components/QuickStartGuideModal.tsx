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
    tag: "STEP 1 OF 3 · EYE-LINE LOCK",
    title: "Keep Natural Eye Contact on Lens",
    body: "Align the glowing Tungsten Amber eye-line band near the top of your screen, directly next to your phone's front camera lens, so viewers never notice you reading.",
    tip: "Pro Tip: Use Narrow Lens margins in Rig Settings so your eyes don't dart left to right."
  },
  {
    tag: "STEP 2 OF 3 · DIRECTOR CUES & WPM",
    title: "Pace Naturally with [PAUSE] & WPM",
    body: "Most creators sound best between 130–150 WPM. Insert [PAUSE 2s] or [SMILE] cues in the Script Editor — spoken time updates automatically before you roll.",
    tip: "Keyboard / Bluetooth Pedal: Space = Roll/Pause · ↑/↓ = Speed · R = Rewind."
  },
  {
    tag: "STEP 3 OF 3 · GLASS RIG & CAMERA OVERLAY",
    title: "Mirror H/V & Front-Camera Preview",
    body: "Using a physical beam-splitter teleprompter glass? Tap Mirror H once inside the monitor. Filming handheld? Toggle the Camera Lens icon for live Rule-of-Thirds framing behind your script.",
    tip: "Enable 'Mute Audio While Rolling' in Rig Settings when recording with a lapel mic."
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
        <View style={[styles.card, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}>
          <View style={styles.topRow}>
            <View style={{ flexDirection: "row", alignItems: "center", gap: 6 }}>
              {idx === 0 && <PlayIcon color={palette.tungsten} size={14} />}
              {idx === 1 && <ClapperIcon color={palette.tungsten} size={15} />}
              {idx === 2 && <MirrorHIcon color={palette.tungsten} size={15} />}
              <Text style={[styles.tag, { color: palette.tungsten }]}>{step.tag}</Text>
            </View>
            <Pressable
              onPress={() => {
                playStudioSfx("tap", soundEnabled);
                setIdx(0);
                onClose();
              }}
            >
              <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 12, color: palette.inkMuted }}>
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
                  { backgroundColor: i <= idx ? palette.tungsten : palette.surfaceMuted }
                ]}
              />
            ))}
          </View>

          <View
            style={[
              styles.visualBox,
              { backgroundColor: palette.prompterBg, borderColor: palette.borderStrong }
            ]}
          >
            {idx === 0 && (
              <View style={{ width: "100%", alignItems: "center", gap: 8 }}>
                <View style={[styles.eyePreview, { borderColor: palette.tungsten }]}>
                  <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: "#FFFFFF" }}>
                    ▶  Look directly at the lens here  ◀
                  </Text>
                </View>
                <Text style={{ fontFamily: STUDIO_FONTS.mono, fontSize: 10.5, color: "#94A3B8" }}>
                  TOP-THIRD EYE-LINE ALIGNMENT
                </Text>
              </View>
            )}
            {idx === 1 && (
              <View style={{ width: "100%", alignItems: "center", gap: 8 }}>
                <View style={[styles.cuePill, { backgroundColor: palette.cueBg, borderColor: palette.cueBorder }]}>
                  <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 11.5, color: palette.cueText }}>
                    ★ PAUSE 2S · SMILE AT LENS
                  </Text>
                </View>
                <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 12, color: palette.tungsten }}>
                  140 WPM · EST. 1m 06s
                </Text>
              </View>
            )}
            {idx === 2 && (
              <View style={{ flexDirection: "row", gap: 16, alignItems: "center" }}>
                <View style={{ alignItems: "center", gap: 4 }}>
                  <MirrorHIcon color={palette.tungsten} size={26} />
                  <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 10, color: "#F8FAFC" }}>MIRROR H/V</Text>
                </View>
                <View style={{ width: 1, height: 32, backgroundColor: "rgba(255,255,255,0.2)" }} />
                <View style={{ alignItems: "center", gap: 4 }}>
                  <CameraLensIcon color={palette.tallyRed} size={26} />
                  <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 10, color: "#F8FAFC" }}>CAM OVERLAY</Text>
                </View>
              </View>
            )}
          </View>

          <Text style={[styles.title, { color: palette.ink }]}>{step.title}</Text>
          <Text style={[styles.body, { color: palette.inkMuted }]}>{step.body}</Text>

          <View style={[styles.tipBox, { backgroundColor: palette.surfaceMuted, borderColor: palette.border }]}>
            <Text style={{ fontFamily: STUDIO_FONTS.mono, fontSize: 11, color: palette.ink, lineHeight: 16 }}>
              {step.tip}
            </Text>
          </View>

          <Pressable
            onPress={handleNext}
            style={[styles.nextBtn, { backgroundColor: palette.tungsten }]}
          >
            <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14, color: palette.onTungsten }}>
              {idx < STEPS.length - 1 ? "Next Step →" : "Start Filming One-Take Videos →"}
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
    backgroundColor: "rgba(5, 7, 12, 0.78)",
    alignItems: "center",
    justifyContent: "center",
    padding: 18
  },
  card: {
    width: "100%",
    maxWidth: 380,
    borderWidth: 2,
    borderRadius: 18,
    padding: 18
  },
  topRow: { flexDirection: "row", justifyContent: "space-between", alignItems: "center", marginBottom: 10 },
  tag: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 10, letterSpacing: 0.9 },
  bars: { flexDirection: "row", gap: 6, marginBottom: 14 },
  bar: { flex: 1, height: 5, borderRadius: 99 },
  visualBox: {
    borderWidth: 1.4,
    borderRadius: 12,
    paddingVertical: 18,
    paddingHorizontal: 12,
    alignItems: "center",
    justifyContent: "center",
    marginBottom: 14
  },
  eyePreview: {
    borderTopWidth: 1.5,
    borderBottomWidth: 1.5,
    paddingVertical: 8,
    paddingHorizontal: 10
  },
  cuePill: { borderWidth: 1.2, borderRadius: 8, paddingHorizontal: 10, paddingVertical: 5 },
  title: { fontFamily: STUDIO_FONTS.display, fontSize: 19, lineHeight: 24 },
  body: { fontFamily: STUDIO_FONTS.sans, fontSize: 13, lineHeight: 19, marginTop: 6, marginBottom: 12 },
  tipBox: { borderWidth: 1, borderRadius: 10, padding: 10, marginBottom: 14 },
  nextBtn: { width: "100%", borderRadius: 11, paddingVertical: 13, alignItems: "center" }
});
