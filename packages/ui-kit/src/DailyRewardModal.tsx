import React from "react";
import { Modal, Pressable, ScrollView, StyleSheet, Text, View } from "react-native";
import {
  canClaimDailyReward,
  DAILY_REWARD_CALENDAR,
  getActiveDailyRewardTier,
  type RetentionState
} from "@emperor/core-retention";
import { DEFAULT_EDITORIAL_PALETTE, EDITORIAL_SHADOW, type EditorialPalette } from "./tokens";

export interface DailyRewardModalProps {
  visible: boolean;
  state: RetentionState;
  todayIso: string;
  onClaim: (doubled: boolean) => void;
  onClose: () => void;
  palette?: EditorialPalette;
  busy?: boolean;
}

export const DailyRewardModal: React.FC<DailyRewardModalProps> = ({
  visible,
  state,
  todayIso,
  onClaim,
  onClose,
  palette = DEFAULT_EDITORIAL_PALETTE,
  busy = false
}) => {
  const claimable = canClaimDailyReward(state, todayIso);
  const activeTier = getActiveDailyRewardTier(state);
  const stampCount = state.dailyRewards.monthlyStampDates.length;
  const stampPct = Math.min(100, Math.round((stampCount / 25) * 100));

  return (
    <Modal visible={visible} transparent animationType="fade" onRequestClose={onClose}>
      <View style={styles.backdrop}>
        <View style={[styles.sheet, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
          <View style={styles.headerRow}>
            <View style={{ flex: 1 }}>
              <Text style={[styles.kicker, { color: palette.accent }]}>DAILY REWARD CALENDAR</Text>
              <Text style={[styles.title, { color: palette.ink }]}>
                {claimable ? `Day ${activeTier.day} Gift Ready` : "Today's Reward Claimed"}
              </Text>
            </View>
            <Pressable onPress={onClose} style={[styles.closeBtn, { backgroundColor: palette.surfaceSoft }]}>
              <Text style={[styles.closeText, { color: palette.ink }]}>✕</Text>
            </Pressable>
          </View>

          <View style={[styles.statsStrip, { backgroundColor: palette.canvas }]}>
            <View style={styles.statCell}>
              <Text style={[styles.statVal, { color: palette.ink }]}>{state.dailyRewards.streakCount}d</Text>
              <Text style={[styles.statLbl, { color: palette.inkMuted }]}>Streak</Text>
            </View>
            <View style={styles.statCell}>
              <Text style={[styles.statVal, { color: palette.gold }]}>{state.wallet.coins}</Text>
              <Text style={[styles.statLbl, { color: palette.inkMuted }]}>Coins</Text>
            </View>
            <View style={styles.statCell}>
              <Text style={[styles.statVal, { color: palette.accent }]}>{state.wallet.streakFreezes}</Text>
              <Text style={[styles.statLbl, { color: palette.inkMuted }]}>Freezes</Text>
            </View>
          </View>

          <ScrollView style={{ maxHeight: 310 }} showsVerticalScrollIndicator={false}>
            <View style={styles.grid}>
              {DAILY_REWARD_CALENDAR.map((tier) => {
                const isCurrent = claimable && tier.day === activeTier.day;
                const isDone = claimable
                  ? tier.day < activeTier.day
                  : tier.day < state.dailyRewards.cycleDay || (state.dailyRewards.cycleDay === 1 && state.dailyRewards.totalDaysClaimed > 0);

                return (
                  <View
                    key={tier.day}
                    style={[
                      styles.dayTile,
                      tier.day === 7 && styles.dayTileWide,
                      {
                        backgroundColor: isCurrent
                          ? palette.accentSoft
                          : isDone
                            ? palette.successSoft
                            : palette.canvas,
                        borderColor: isCurrent
                          ? palette.accent
                          : tier.highlight
                            ? palette.gold
                            : "transparent",
                        borderWidth: isCurrent || tier.highlight ? 1.5 : 0
                      }
                    ]}
                  >
                    <Text style={[styles.dayNum, { color: isCurrent ? palette.accent : palette.inkMuted }]}>
                      DAY {tier.day}
                    </Text>
                    <Text style={[styles.dayCoins, { color: palette.ink }]}>+{tier.coins} 🪙</Text>
                    <Text style={[styles.daySub, { color: palette.inkSecondary }]}>
                      {tier.streakFreezes > 0 ? `+${tier.streakFreezes} Freeze` : `+${tier.xp} XP`}
                    </Text>
                    {isDone ? (
                      <Text style={[styles.doneTag, { color: palette.success }]}>✓ Claimed</Text>
                    ) : isCurrent ? (
                      <Text style={[styles.doneTag, { color: palette.accent }]}>Ready</Text>
                    ) : null}
                  </View>
                );
              })}
            </View>

            <View style={[styles.stampBox, { backgroundColor: palette.canvas }]}>
              <View style={styles.stampHeader}>
                <Text style={[styles.stampTitle, { color: palette.ink }]}>
                  Monthly Stamp Card ({stampCount}/25)
                </Text>
                <Text style={[styles.stampSub, { color: palette.inkMuted }]}>
                  7d · 15d · 25d Bonus
                </Text>
              </View>
              <View style={[styles.progressTrack, { backgroundColor: palette.hairline }]}>
                <View
                  style={[styles.progressFill, { width: `${stampPct}%`, backgroundColor: palette.success }]}
                />
              </View>
            </View>
          </ScrollView>

          {claimable ? (
            <View style={styles.actions}>
              <Pressable
                disabled={busy}
                onPress={() => onClaim(false)}
                style={[styles.primaryBtn, { backgroundColor: palette.accent, opacity: busy ? 0.6 : 1 }]}
              >
                <Text style={[styles.primaryBtnText, { color: palette.accentOn }]}>
                  Claim +{activeTier.coins} Coins
                </Text>
              </Pressable>
              <Pressable
                disabled={busy}
                onPress={() => onClaim(true)}
                style={[styles.doubleBtn, { backgroundColor: palette.goldSoft, opacity: busy ? 0.6 : 1 }]}
              >
                <Text style={[styles.doubleBtnText, { color: palette.gold }]}>
                  ▶ Watch Ad for 2× (+{activeTier.coins * 2} Coins)
                </Text>
              </Pressable>
            </View>
          ) : (
            <Pressable
              onPress={onClose}
              style={[styles.primaryBtn, { backgroundColor: palette.ink }]}
            >
              <Text style={styles.primaryBtnText}>Come Back Tomorrow for Day {activeTier.day}</Text>
            </Pressable>
          )}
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
    padding: 18
  },
  sheet: {
    width: "100%",
    maxWidth: 440,
    borderRadius: 24,
    padding: 20,
    gap: 14
  },
  headerRow: {
    flexDirection: "row",
    alignItems: "center",
    gap: 12
  },
  kicker: {
    fontSize: 11,
    fontWeight: "800",
    letterSpacing: 1
  },
  title: {
    fontSize: 20,
    fontWeight: "800",
    marginTop: 2
  },
  closeBtn: {
    width: 34,
    height: 34,
    borderRadius: 17,
    alignItems: "center",
    justifyContent: "center"
  },
  closeText: {
    fontSize: 14,
    fontWeight: "800"
  },
  statsStrip: {
    flexDirection: "row",
    borderRadius: 14,
    paddingVertical: 10,
    paddingHorizontal: 12
  },
  statCell: {
    flex: 1,
    alignItems: "center"
  },
  statVal: {
    fontSize: 16,
    fontWeight: "800"
  },
  statLbl: {
    fontSize: 11,
    fontWeight: "600",
    marginTop: 1
  },
  grid: {
    flexDirection: "row",
    flexWrap: "wrap",
    gap: 8
  },
  dayTile: {
    width: "31%",
    borderRadius: 14,
    padding: 10,
    alignItems: "center",
    gap: 2
  },
  dayTileWide: {
    width: "100%",
    paddingVertical: 12
  },
  dayNum: {
    fontSize: 10,
    fontWeight: "800",
    letterSpacing: 0.6
  },
  dayCoins: {
    fontSize: 15,
    fontWeight: "800"
  },
  daySub: {
    fontSize: 11,
    fontWeight: "600"
  },
  doneTag: {
    fontSize: 10,
    fontWeight: "800",
    marginTop: 2
  },
  stampBox: {
    marginTop: 12,
    borderRadius: 14,
    padding: 12,
    gap: 8
  },
  stampHeader: {
    flexDirection: "row",
    justifyContent: "space-between",
    alignItems: "center"
  },
  stampTitle: {
    fontSize: 12.5,
    fontWeight: "700"
  },
  stampSub: {
    fontSize: 11,
    fontWeight: "600"
  },
  progressTrack: {
    height: 7,
    borderRadius: 99,
    overflow: "hidden"
  },
  progressFill: {
    height: "100%",
    borderRadius: 99
  },
  actions: {
    gap: 8
  },
  primaryBtn: {
    borderRadius: 14,
    paddingVertical: 14,
    alignItems: "center",
    justifyContent: "center"
  },
  primaryBtnText: {
    color: "#FFFFFF",
    fontSize: 14.5,
    fontWeight: "800"
  },
  doubleBtn: {
    borderRadius: 14,
    paddingVertical: 12,
    alignItems: "center",
    justifyContent: "center"
  },
  doubleBtnText: {
    fontSize: 13.5,
    fontWeight: "800"
  }
});
