import React from "react";
import { Pressable, StyleSheet, Text, View } from "react-native";
import { DEFAULT_EDITORIAL_PALETTE, type EditorialPalette } from "./tokens";

export interface BrandTabItem {
  key: string;
  label: string;
  icon: string;
  badgeCount?: number;
  badgeDot?: boolean;
}

export interface BrandTabBarProps {
  tabs: readonly BrandTabItem[];
  activeKey: string;
  onSelect: (key: string) => void;
  palette?: EditorialPalette;
  centerAction?: {
    label: string;
    icon: string;
    onPress: () => void;
  };
}

export const BrandTabBar: React.FC<BrandTabBarProps> = ({
  tabs,
  activeKey,
  onSelect,
  palette = DEFAULT_EDITORIAL_PALETTE,
  centerAction
}) => {
  const splitIdx = centerAction ? Math.ceil(tabs.length / 2) : tabs.length;
  const leftTabs = tabs.slice(0, splitIdx);
  const rightTabs = tabs.slice(splitIdx);

  const renderTab = (tab: BrandTabItem) => {
    const active = tab.key === activeKey;
    return (
      <Pressable
        key={tab.key}
        onPress={() => onSelect(tab.key)}
        style={styles.tabBtn}
        accessibilityRole="tab"
        accessibilityState={{ selected: active }}
      >
        <View style={[styles.iconPill, active && { backgroundColor: palette.accentSoft }]}>
          <Text style={[styles.iconText, { color: active ? palette.accent : palette.inkMuted }]}>
            {tab.icon}
          </Text>
          {tab.badgeCount && tab.badgeCount > 0 ? (
            <View style={[styles.badgeCount, { backgroundColor: palette.danger }]}>
              <Text style={styles.badgeCountText}>
                {tab.badgeCount > 9 ? "9+" : tab.badgeCount}
              </Text>
            </View>
          ) : tab.badgeDot ? (
            <View style={[styles.badgeDot, { backgroundColor: palette.danger }]} />
          ) : null}
        </View>
        <Text
          numberOfLines={1}
          style={[
            styles.tabLabel,
            { color: active ? palette.accent : palette.inkMuted, fontWeight: active ? "700" : "600" }
          ]}
        >
          {tab.label}
        </Text>
      </Pressable>
    );
  };

  return (
    <View
      style={[
        styles.bar,
        {
          backgroundColor: palette.surface,
          borderTopColor: palette.hairline
        }
      ]}
    >
      {leftTabs.map(renderTab)}
      {centerAction ? (
        <Pressable
          onPress={centerAction.onPress}
          style={[styles.centerFab, { backgroundColor: palette.accent }]}
          accessibilityRole="button"
          accessibilityLabel={centerAction.label}
        >
          <Text style={[styles.centerFabIcon, { color: palette.accentOn }]}>{centerAction.icon}</Text>
        </Pressable>
      ) : null}
      {rightTabs.map(renderTab)}
    </View>
  );
};

const styles = StyleSheet.create({
  bar: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-around",
    paddingTop: 8,
    paddingBottom: 10,
    paddingHorizontal: 8,
    borderTopWidth: 1
  },
  tabBtn: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    gap: 3,
    minHeight: 48
  },
  iconPill: {
    paddingHorizontal: 14,
    paddingVertical: 4,
    borderRadius: 999,
    position: "relative",
    alignItems: "center",
    justifyContent: "center"
  },
  iconText: {
    fontSize: 16,
    fontWeight: "700"
  },
  tabLabel: {
    fontSize: 11,
    letterSpacing: 0.1
  },
  badgeDot: {
    position: "absolute",
    top: 3,
    right: 9,
    width: 8,
    height: 8,
    borderRadius: 99
  },
  badgeCount: {
    position: "absolute",
    top: 0,
    right: 4,
    minWidth: 16,
    height: 16,
    borderRadius: 99,
    paddingHorizontal: 4,
    alignItems: "center",
    justifyContent: "center"
  },
  badgeCountText: {
    color: "#FFFFFF",
    fontSize: 9.5,
    fontWeight: "800"
  },
  centerFab: {
    width: 48,
    height: 48,
    borderRadius: 24,
    alignItems: "center",
    justifyContent: "center",
    marginHorizontal: 6,
    elevation: 4,
    shadowColor: "#0F172A",
    shadowOpacity: 0.16,
    shadowRadius: 10,
    shadowOffset: { width: 0, height: 4 }
  },
  centerFabIcon: {
    fontSize: 22,
    fontWeight: "700",
    lineHeight: 24
  }
});
