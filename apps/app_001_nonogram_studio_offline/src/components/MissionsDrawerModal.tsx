import React from "react";
import { Modal, Pressable, ScrollView, StyleSheet, Text, View } from "react-native";
import { playSfx } from "../audio/soundEngine";
import type { ArtistRankInfo, StudioMission } from "../engine/missions";
import { TYPOGRAPHY, type KyotoPalette } from "../theme";
import { HankoSeal, SparkleIcon } from "./KyotoIcons";

interface Props {
  visible: boolean;
  palette: KyotoPalette;
  soundEnabled: boolean;
  starter: StudioMission[];
  daily: StudioMission[];
  rank: ArtistRankInfo;
  onClaim: (missionId: string) => void;
  onStartTutorial: () => void;
  onClose: () => void;
}

export const MissionsDrawerModal: React.FC<Props> = ({
  visible,
  palette,
  soundEnabled,
  starter,
  daily,
  rank,
  onClaim,
  onStartTutorial,
  onClose
}) => {
  const rankPct = Math.min(100, Math.round((rank.points / Math.max(1, rank.nextPoints)) * 100));

  const renderMissionCard = (m: StudioMission) => {
    const pct = Math.min(100, Math.round((m.current / Math.max(1, m.target)) * 100));
    const canClaim = m.completed && !m.claimed;

    return (
      <View
        key={m.id}
        style={[
          styles.missionCard,
          {
            backgroundColor: palette.surfaceElevated,
            borderColor: canClaim ? palette.accentGold : m.claimed ? palette.success : palette.border
          }
        ]}
      >
        <View style={{ flex: 1, minWidth: 0, paddingRight: 10 }}>
          <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13.5, color: palette.ink }}>
            {m.title}
          </Text>
          <Text style={{ fontFamily: TYPOGRAPHY.sans, fontSize: 12, color: palette.inkMuted, marginTop: 2 }}>
            {m.subtitle}
          </Text>

          <View style={styles.progRow}>
            <View style={[styles.progTrack, { backgroundColor: palette.surfaceMuted }]}>
              <View
                style={[
                  styles.progFill,
                  {
                    width: `${pct}%`,
                    backgroundColor: m.completed ? palette.success : palette.fillCell
                  }
                ]}
              />
            </View>
            <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 10.5, color: palette.inkMuted }}>
              {m.current}/{m.target}
            </Text>
          </View>
        </View>

        {canClaim ? (
          <Pressable
            onPress={() => {
              playSfx("victory", soundEnabled);
              onClaim(m.id);
            }}
            style={[styles.claimBtn, { backgroundColor: palette.fillCell }]}
          >
            <SparkleIcon color={palette.onPrimary} size={12} />
            <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 12, color: palette.onPrimary }}>
              +{m.rewardHints}
            </Text>
          </Pressable>
        ) : m.claimed ? (
          <View style={[styles.donePill, { backgroundColor: palette.successBg }]}>
            <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 10.5, color: palette.success }}>
              ✓ DONE
            </Text>
          </View>
        ) : m.id === "starter_tutorial" ? (
          <Pressable
            onPress={() => {
              playSfx("tap", soundEnabled);
              onClose();
              onStartTutorial();
            }}
            style={[
              styles.goBtn,
              { backgroundColor: palette.secondaryBtnBg, borderColor: palette.secondaryBtnBorder }
            ]}
          >
            <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 11.5, color: palette.secondaryBtnText }}>
              Start →
            </Text>
          </Pressable>
        ) : (
          <View style={[styles.rewardTag, { backgroundColor: palette.surfaceMuted, borderColor: palette.border }]}>
            <SparkleIcon color={palette.accentGold} size={11} />
            <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 11, color: palette.ink }}>
              +{m.rewardHints}
            </Text>
          </View>
        )}
      </View>
    );
  };

  return (
    <Modal visible={visible} transparent animationType="slide">
      <View style={styles.backdrop}>
        <View
          style={[
            styles.sheet,
            { backgroundColor: palette.surface, borderColor: palette.borderStrong }
          ]}
        >
          {/* Sheet Header */}
          <View style={[styles.header, { borderBottomColor: palette.border }]}>
            <View style={{ flexDirection: "row", alignItems: "center", gap: 9 }}>
              <HankoSeal palette={palette} size={30} glyph="任" />
              <View>
                <Text style={[styles.eyebrow, { color: palette.accentGold }]}>
                  RANK {rank.level} · {rank.title.toUpperCase()}
                </Text>
                <Text style={[styles.title, { color: palette.ink }]}>Studio Quests &amp; Tasks</Text>
              </View>
            </View>

            <Pressable
              onPress={() => {
                playSfx("tap", soundEnabled);
                onClose();
              }}
              style={[
                styles.closeBtn,
                { backgroundColor: palette.secondaryBtnBg, borderColor: palette.secondaryBtnBorder }
              ]}
            >
              <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 12.5, color: palette.secondaryBtnText }}>
                Done
              </Text>
            </Pressable>
          </View>

          {/* Artist Rank Progress Bar */}
          <View style={[styles.rankBar, { backgroundColor: palette.surfaceMuted }]}>
            <View style={{ flexDirection: "row", justifyContent: "space-between", marginBottom: 5 }}>
              <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 10.5, color: palette.ink }}>
                ARTIST MASTERY XP
              </Text>
              <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 10.5, color: palette.fillCell }}>
                {rank.points} / {rank.nextPoints} XP
              </Text>
            </View>
            <View style={[styles.progTrack, { backgroundColor: palette.surface, height: 7 }]}>
              <View style={[styles.progFill, { width: `${rankPct}%`, backgroundColor: palette.accentGold }]} />
            </View>
          </View>

          <ScrollView contentContainerStyle={styles.scrollBody} showsVerticalScrollIndicator={false}>
            <Text style={[styles.secTitle, { color: palette.inkMuted }]}>DAILY QUESTS (RESETS EVERY DAY)</Text>
            {daily.map(renderMissionCard)}

            <Text style={[styles.secTitle, { color: palette.inkMuted, marginTop: 14 }]}>
              STARTER TASKS &amp; MILESTONES
            </Text>
            {starter.map(renderMissionCard)}
          </ScrollView>
        </View>
      </View>
    </Modal>
  );
};

const styles = StyleSheet.create({
  backdrop: {
    flex: 1,
    backgroundColor: "rgba(9, 13, 22, 0.72)",
    justifyContent: "flex-end",
    alignItems: "center"
  },
  sheet: {
    width: "100%",
    maxWidth: 480,
    maxHeight: "86%",
    borderTopLeftRadius: 20,
    borderTopRightRadius: 20,
    borderTopWidth: 2,
    borderLeftWidth: 1.5,
    borderRightWidth: 1.5,
    overflow: "hidden"
  },
  header: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingHorizontal: 16,
    paddingVertical: 14,
    borderBottomWidth: 1
  },
  eyebrow: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 10, letterSpacing: 0.9 },
  title: { fontFamily: TYPOGRAPHY.display, fontSize: 19 },
  closeBtn: { borderWidth: 1.2, borderRadius: 9, paddingHorizontal: 13, paddingVertical: 7 },
  rankBar: { paddingHorizontal: 16, paddingVertical: 11 },
  scrollBody: { padding: 15, paddingBottom: 30 },
  secTitle: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 10.5, letterSpacing: 1, marginBottom: 8 },
  missionCard: {
    borderWidth: 1.4,
    borderRadius: 13,
    padding: 12,
    flexDirection: "row",
    alignItems: "center",
    marginBottom: 9
  },
  progRow: { flexDirection: "row", alignItems: "center", gap: 8, marginTop: 8 },
  progTrack: { flex: 1, height: 6, borderRadius: 99, overflow: "hidden" },
  progFill: { height: "100%", borderRadius: 99 },
  claimBtn: {
    flexDirection: "row",
    alignItems: "center",
    gap: 4,
    borderRadius: 9,
    paddingHorizontal: 12,
    paddingVertical: 9
  },
  donePill: { borderRadius: 8, paddingHorizontal: 9, paddingVertical: 6 },
  goBtn: { borderWidth: 1.2, borderRadius: 9, paddingHorizontal: 11, paddingVertical: 8 },
  rewardTag: {
    flexDirection: "row",
    alignItems: "center",
    gap: 3,
    borderWidth: 1,
    borderRadius: 8,
    paddingHorizontal: 9,
    paddingVertical: 6
  }
});
