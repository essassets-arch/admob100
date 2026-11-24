import React from "react";
import { Pressable, StyleSheet, Text, View } from "react-native";
import {
  isCosmeticTrialActive,
  isCosmeticUnlocked,
  type CosmeticItem,
  type RetentionState
} from "@emperor/core-retention";
import { DEFAULT_EDITORIAL_PALETTE, EDITORIAL_SHADOW, type EditorialPalette } from "./tokens";

export interface CustomizeStudioGridProps {
  title: string;
  subtitle?: string;
  items: readonly CosmeticItem[];
  equippedId: string;
  state: RetentionState;
  onEquip: (item: CosmeticItem) => void;
  onUnlockWithCoins: (item: CosmeticItem) => void;
  onTryWithRewardedAd?: (item: CosmeticItem) => void;
  palette?: EditorialPalette;
}

export const CustomizeStudioGrid: React.FC<CustomizeStudioGridProps> = ({
  title,
  subtitle,
  items,
  equippedId,
  state,
  onEquip,
  onUnlockWithCoins,
  onTryWithRewardedAd,
  palette = DEFAULT_EDITORIAL_PALETTE
}) => {
  return (
    <View style={styles.section}>
      <View style={styles.header}>
        <Text style={[styles.title, { color: palette.ink }]}>{title}</Text>
        {subtitle ? <Text style={[styles.sub, { color: palette.inkMuted }]}>{subtitle}</Text> : null}
      </View>

      <View style={styles.grid}>
        {items.map((item) => {
          const unlocked = isCosmeticUnlocked(state, item);
          const trialActive = !unlocked && isCosmeticTrialActive(state, item.id);
          const usable = unlocked || trialActive;
          const equipped = equippedId === item.id;
          const canAfford = state.wallet.coins >= item.costCoins;

          return (
            <View
              key={item.id}
              style={[
                styles.card,
                {
                  backgroundColor: palette.surface,
                  borderColor: equipped ? palette.accent : "transparent",
                  borderWidth: equipped ? 2 : 0
                },
                EDITORIAL_SHADOW
              ]}
            >
              <View style={styles.swatches}>
                {item.previewColors.map((hex, i) => (
                  <View
                    key={`${item.id}_c${i}`}
                    style={[styles.swatchDot, { backgroundColor: hex, borderColor: palette.hairline }]}
                  />
                ))}
                {trialActive ? (
                  <View style={[styles.trialBadge, { backgroundColor: palette.goldSoft }]}>
                    <Text style={[styles.trialText, { color: palette.gold }]}>24h Trial</Text>
                  </View>
                ) : null}
              </View>

              <Text style={[styles.itemName, { color: palette.ink }]} numberOfLines={1}>
                {item.name}
              </Text>
              <Text style={[styles.itemSub, { color: palette.inkMuted }]} numberOfLines={2}>
                {item.subtitle}
              </Text>

              {usable ? (
                <Pressable
                  onPress={() => onEquip(item)}
                  style={[
                    styles.actionBtn,
                    { backgroundColor: equipped ? palette.successSoft : palette.accentSoft }
                  ]}
                >
                  <Text
                    style={[
                      styles.actionText,
                      { color: equipped ? palette.success : palette.accent }
                    ]}
                  >
                    {equipped ? "✓ Equipped" : "Equip"}
                  </Text>
                </Pressable>
              ) : (
                <View style={styles.lockedBtns}>
                  <Pressable
                    onPress={() => onUnlockWithCoins(item)}
                    style={[
                      styles.actionBtn,
                      {
                        backgroundColor: canAfford ? palette.ink : palette.surfaceSoft,
                        flex: 1
                      }
                    ]}
                  >
                    <Text
                      style={[
                        styles.actionText,
                        { color: canAfford ? "#FFFFFF" : palette.inkMuted }
                      ]}
                    >
                      🪙 {item.costCoins}
                    </Text>
                  </Pressable>
                  {item.trialAllowed && onTryWithRewardedAd ? (
                    <Pressable
                      onPress={() => onTryWithRewardedAd(item)}
                      style={[styles.trialBtn, { backgroundColor: palette.goldSoft }]}
                    >
                      <Text style={[styles.trialBtnText, { color: palette.gold }]}>▶ Try</Text>
                    </Pressable>
                  ) : null}
                </View>
              )}
            </View>
          );
        })}
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  section: {
    gap: 10
  },
  header: {
    gap: 2
  },
  title: {
    fontSize: 16,
    fontWeight: "800"
  },
  sub: {
    fontSize: 12.5
  },
  grid: {
    flexDirection: "row",
    flexWrap: "wrap",
    gap: 10
  },
  card: {
    width: "48%",
    borderRadius: 18,
    padding: 13,
    gap: 6
  },
  swatches: {
    flexDirection: "row",
    alignItems: "center",
    gap: 5,
    marginBottom: 2
  },
  swatchDot: {
    width: 18,
    height: 18,
    borderRadius: 9,
    borderWidth: 1
  },
  trialBadge: {
    marginLeft: "auto",
    paddingHorizontal: 6,
    paddingVertical: 2,
    borderRadius: 6
  },
  trialText: {
    fontSize: 9.5,
    fontWeight: "800"
  },
  itemName: {
    fontSize: 14,
    fontWeight: "800"
  },
  itemSub: {
    fontSize: 11.5,
    lineHeight: 15,
    minHeight: 30
  },
  lockedBtns: {
    flexDirection: "row",
    gap: 6,
    marginTop: 4
  },
  actionBtn: {
    borderRadius: 10,
    paddingVertical: 8,
    paddingHorizontal: 10,
    alignItems: "center",
    justifyContent: "center",
    marginTop: 4
  },
  actionText: {
    fontSize: 12,
    fontWeight: "800"
  },
  trialBtn: {
    borderRadius: 10,
    paddingVertical: 8,
    paddingHorizontal: 10,
    alignItems: "center",
    justifyContent: "center",
    marginTop: 4
  },
  trialBtnText: {
    fontSize: 11.5,
    fontWeight: "800"
  }
});
