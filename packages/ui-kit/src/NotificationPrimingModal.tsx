import React from "react";
import { Modal, Pressable, StyleSheet, Text, View } from "react-native";
import { DEFAULT_EDITORIAL_PALETTE, EDITORIAL_SHADOW, type EditorialPalette } from "./tokens";

export interface NotificationPrimingModalProps {
  visible: boolean;
  appShortName: string;
  headline?: string;
  description?: string;
  onEnable: () => void;
  onSkip: () => void;
  palette?: EditorialPalette;
}

export const NotificationPrimingModal: React.FC<NotificationPrimingModalProps> = ({
  visible,
  appShortName,
  headline = "Keep Your Daily Streak Alive",
  description,
  onEnable,
  onSkip,
  palette = DEFAULT_EDITORIAL_PALETTE
}) => {
  const body =
    description ??
    `Get one crisp morning reminder for your ${appShortName} daily reward and weekly queue updates. Quiet-hours protected (10 PM–8 AM), 100% offline.`;

  return (
    <Modal visible={visible} transparent animationType="fade" onRequestClose={onSkip}>
      <View style={styles.backdrop}>
        <View style={[styles.card, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
          <View style={[styles.iconBadge, { backgroundColor: palette.accentSoft }]}>
            <Text style={[styles.iconSymbol, { color: palette.accent }]}>🔔</Text>
          </View>
          <Text style={[styles.title, { color: palette.ink }]}>{headline}</Text>
          <Text style={[styles.body, { color: palette.inkSecondary }]}>{body}</Text>

          <View style={[styles.bulletBox, { backgroundColor: palette.canvas }]}>
            <Text style={[styles.bullet, { color: palette.ink }]}>• Fresh Daily Drop & Login Coins at 9:00 AM</Text>
            <Text style={[styles.bullet, { color: palette.ink }]}>• Streak-Protection alert only if you haven't played</Text>
            <Text style={[styles.bullet, { color: palette.ink }]}>• Silence anytime in Studio Settings</Text>
          </View>

          <Pressable
            onPress={onEnable}
            style={[styles.primaryBtn, { backgroundColor: palette.accent }]}
          >
            <Text style={[styles.primaryText, { color: palette.accentOn }]}>Enable Daily Reminders</Text>
          </Pressable>
          <Pressable onPress={onSkip} style={styles.skipBtn}>
            <Text style={[styles.skipText, { color: palette.inkMuted }]}>Not Now</Text>
          </Pressable>
        </View>
      </View>
    </Modal>
  );
};

const styles = StyleSheet.create({
  backdrop: {
    flex: 1,
    backgroundColor: "rgba(15, 23, 42, 0.52)",
    alignItems: "center",
    justifyContent: "center",
    padding: 20
  },
  card: {
    width: "100%",
    maxWidth: 400,
    borderRadius: 24,
    padding: 22,
    alignItems: "center",
    gap: 12
  },
  iconBadge: {
    width: 56,
    height: 56,
    borderRadius: 28,
    alignItems: "center",
    justifyContent: "center"
  },
  iconSymbol: {
    fontSize: 26
  },
  title: {
    fontSize: 20,
    fontWeight: "800",
    textAlign: "center"
  },
  body: {
    fontSize: 13.5,
    lineHeight: 20,
    textAlign: "center"
  },
  bulletBox: {
    width: "100%",
    borderRadius: 14,
    padding: 12,
    gap: 5
  },
  bullet: {
    fontSize: 12.5,
    fontWeight: "600"
  },
  primaryBtn: {
    width: "100%",
    borderRadius: 14,
    paddingVertical: 14,
    alignItems: "center",
    marginTop: 4
  },
  primaryText: {
    fontSize: 14.5,
    fontWeight: "800"
  },
  skipBtn: {
    paddingVertical: 8,
    paddingHorizontal: 16
  },
  skipText: {
    fontSize: 13,
    fontWeight: "700"
  }
});
