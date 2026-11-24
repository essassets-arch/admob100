import React from "react";
import { Pressable, StyleSheet, Text, View } from "react-native";
import { DEFAULT_EDITORIAL_PALETTE, type EditorialPalette } from "./tokens";

export interface PrivacyOptionsRowProps {
  onPress: () => void;
  palette?: EditorialPalette;
  subtitle?: string;
}

/**
 * Mandatory EEA / UK / Switzerland (GDPR) & US State (CCPA) Privacy Preferences entry point
 * placed inside every Emperor Smart Solutions Settings screen.
 */
export const PrivacyOptionsRow: React.FC<PrivacyOptionsRowProps> = ({
  onPress,
  palette = DEFAULT_EDITORIAL_PALETTE,
  subtitle = "Update GDPR / CCPA ad consent preferences anytime"
}) => (
  <Pressable
    onPress={onPress}
    style={[styles.row, { backgroundColor: palette.surfaceSoft }]}
    accessibilityRole="button"
  >
    <View style={{ flex: 1 }}>
      <Text style={[styles.title, { color: palette.ink }]}>Ad & Privacy Preferences (UMP)</Text>
      <Text style={[styles.sub, { color: palette.inkMuted }]}>{subtitle}</Text>
    </View>
    <Text style={[styles.arrow, { color: palette.accent }]}>Manage →</Text>
  </Pressable>
);

const styles = StyleSheet.create({
  row: {
    flexDirection: "row",
    alignItems: "center",
    gap: 12,
    borderRadius: 14,
    paddingVertical: 12,
    paddingHorizontal: 14
  },
  title: {
    fontSize: 13.5,
    fontWeight: "700"
  },
  sub: {
    fontSize: 11.5,
    marginTop: 2
  },
  arrow: {
    fontSize: 12.5,
    fontWeight: "800"
  }
});
