import React, { useMemo, useState } from "react";
import { Pressable, StyleSheet, Text, TextInput, View } from "react-native";
import {
  AVATAR_FRAMES,
  buildWeeklyRivalLeague,
  type AvatarId,
  type RetentionState
} from "@emperor/core-retention";
import { AVATAR_GLYPHS, DEFAULT_EDITORIAL_PALETTE, EDITORIAL_SHADOW, type EditorialPalette } from "./tokens";

export interface WeeklyRivalQueueViewProps {
  state: RetentionState;
  onUpdateProfile: (patch: { displayName?: string; avatarId?: AvatarId }) => void;
  palette?: EditorialPalette;
  pointsLabel?: string; // e.g., "PTS" or "STUDIO PTS"
}

const AVATAR_LIST: AvatarId[] = ["crown", "lotus", "camera", "compass", "bolt", "spark", "owl", "flame"];

export const WeeklyRivalQueueView: React.FC<WeeklyRivalQueueViewProps> = ({
  state,
  onUpdateProfile,
  palette = DEFAULT_EDITORIAL_PALETTE,
  pointsLabel = "PTS"
}) => {
  const board = useMemo(() => buildWeeklyRivalLeague(state), [state]);
  const [page, setPage] = useState<number>(() => Math.floor((board.playerRank - 1) / 10));
  const [editingName, setEditingName] = useState(false);
  const [draftName, setDraftName] = useState(state.profile.displayName);

  const pageStart = page * 10;
  const pageItems = board.standings.slice(pageStart, pageStart + 10);

  const frameColorMap = useMemo(() => {
    const map: Record<string, string> = {};
    for (const f of AVATAR_FRAMES) map[f.id] = f.borderColor;
    return map;
  }, []);

  const handleSaveName = () => {
    const trimmed = draftName.trim();
    if (trimmed.length >= 2) {
      onUpdateProfile({ displayName: trimmed });
    }
    setEditingName(false);
  };

  return (
    <View style={[styles.card, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
      <View style={styles.topRow}>
        <View style={{ flex: 1 }}>
          <View style={[styles.divPill, { backgroundColor: board.division.accentBg }]}>
            <Text style={[styles.divText, { color: board.division.color }]}>
              {board.division.name.toUpperCase()}
            </Text>
          </View>
          <Text style={[styles.heading, { color: palette.ink }]}>
            Weekly Names Queue · #{board.playerRank} of 30
          </Text>
          <Text style={[styles.sub, { color: palette.inkMuted }]}>
            {board.rivalDirectlyAhead
              ? `${board.rivalDirectlyAhead.displayName} is ${board.pointsToOvertakeNext} ${pointsLabel.toLowerCase()} ahead · ${board.hoursRemainingInWeek}h left`
              : `You lead the queue! Defend #1 · ${board.hoursRemainingInWeek}h left`}
          </Text>
        </View>
        <Pressable
          onPress={() => {
            setDraftName(state.profile.displayName);
            setEditingName((v) => !v);
          }}
          style={[styles.editNameBtn, { backgroundColor: palette.surfaceSoft }]}
        >
          <Text style={[styles.editNameText, { color: palette.ink }]}>
            {editingName ? "Done" : "Edit Name"}
          </Text>
        </Pressable>
      </View>

      {editingName ? (
        <View style={[styles.editorBox, { backgroundColor: palette.canvas }]}>
          <View style={styles.inputRow}>
            <TextInput
              value={draftName}
              onChangeText={setDraftName}
              placeholder="Your queue name..."
              placeholderTextColor={palette.inkMuted}
              maxLength={18}
              style={[
                styles.nameInput,
                { backgroundColor: palette.surface, color: palette.ink, borderColor: palette.hairline }
              ]}
            />
            <Pressable
              onPress={handleSaveName}
              style={[styles.saveBtn, { backgroundColor: palette.accent }]}
            >
              <Text style={[styles.saveBtnText, { color: palette.accentOn }]}>Save</Text>
            </Pressable>
          </View>
          <View style={styles.avatarRow}>
            {AVATAR_LIST.map((av) => {
              const g = AVATAR_GLYPHS[av];
              const selected = state.profile.avatarId === av;
              return (
                <Pressable
                  key={av}
                  onPress={() => onUpdateProfile({ avatarId: av })}
                  style={[
                    styles.avatarPick,
                    {
                      backgroundColor: g.bg,
                      borderColor: selected ? palette.accent : "transparent",
                      borderWidth: 2
                    }
                  ]}
                >
                  <Text style={{ color: g.fg, fontSize: 15, fontWeight: "800" }}>{g.symbol}</Text>
                </Pressable>
              );
            })}
          </View>
        </View>
      ) : null}

      {/* Clean pagination controls (1-10 | 11-20 | 21-30) */}
      <View style={styles.pagerRow}>
        {[0, 1, 2].map((pIdx) => {
          const active = page === pIdx;
          const label = pIdx === 0 ? "Top 1–10 ▲" : pIdx === 1 ? "Mid 11–20" : "21–30";
          return (
            <Pressable
              key={pIdx}
              onPress={() => setPage(pIdx)}
              style={[
                styles.pagerChip,
                { backgroundColor: active ? palette.ink : palette.canvas }
              ]}
            >
              <Text
                style={[
                  styles.pagerText,
                  { color: active ? "#FFFFFF" : palette.inkSecondary }
                ]}
              >
                {label}
              </Text>
            </Pressable>
          );
        })}
      </View>

      <View style={styles.list}>
        {pageItems.map((row) => {
          const g = AVATAR_GLYPHS[row.avatarId] ?? AVATAR_GLYPHS.crown;
          const ringColor = frameColorMap[row.frameId] ?? "#CBD5E1";
          const isPromote = row.zone === "promote";
          const isRelegate = row.zone === "relegate";

          return (
            <View
              key={row.id}
              style={[
                styles.row,
                {
                  backgroundColor: row.isPlayer ? palette.accentSoft : "transparent",
                  borderBottomColor: palette.hairline
                }
              ]}
            >
              <Text
                style={[
                  styles.rankNum,
                  {
                    color:
                      row.rank <= 3
                        ? palette.gold
                        : isPromote
                          ? palette.success
                          : isRelegate
                            ? palette.danger
                            : palette.inkMuted
                  }
                ]}
              >
                #{row.rank}
              </Text>

              <View style={[styles.avatarCircle, { backgroundColor: g.bg, borderColor: ringColor }]}>
                <Text style={{ color: g.fg, fontSize: 13, fontWeight: "800" }}>{g.symbol}</Text>
              </View>

              <View style={{ flex: 1 }}>
                <Text
                  numberOfLines={1}
                  style={[
                    styles.rowName,
                    { color: palette.ink, fontWeight: row.isPlayer ? "800" : "600" }
                  ]}
                >
                  {row.displayName} {row.isPlayer ? "(You)" : ""}
                </Text>
              </View>

              <View style={styles.scoreWrap}>
                <Text style={[styles.rowScore, { color: row.isPlayer ? palette.accent : palette.ink }]}>
                  {row.score}
                </Text>
                <Text style={[styles.rowPts, { color: palette.inkMuted }]}>{pointsLabel}</Text>
              </View>
            </View>
          );
        })}
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  card: {
    borderRadius: 20,
    padding: 16,
    gap: 12
  },
  topRow: {
    flexDirection: "row",
    alignItems: "flex-start",
    gap: 10
  },
  divPill: {
    alignSelf: "flex-start",
    paddingHorizontal: 10,
    paddingVertical: 3,
    borderRadius: 999,
    marginBottom: 5
  },
  divText: {
    fontSize: 10.5,
    fontWeight: "800",
    letterSpacing: 0.7
  },
  heading: {
    fontSize: 16.5,
    fontWeight: "800"
  },
  sub: {
    fontSize: 12,
    marginTop: 2
  },
  editNameBtn: {
    paddingHorizontal: 11,
    paddingVertical: 7,
    borderRadius: 10
  },
  editNameText: {
    fontSize: 11.5,
    fontWeight: "700"
  },
  editorBox: {
    borderRadius: 14,
    padding: 12,
    gap: 10
  },
  inputRow: {
    flexDirection: "row",
    gap: 8
  },
  nameInput: {
    flex: 1,
    borderWidth: 1,
    borderRadius: 10,
    paddingHorizontal: 12,
    paddingVertical: 8,
    fontSize: 14,
    fontWeight: "600"
  },
  saveBtn: {
    paddingHorizontal: 16,
    borderRadius: 10,
    alignItems: "center",
    justifyContent: "center"
  },
  saveBtnText: {
    fontSize: 13,
    fontWeight: "800"
  },
  avatarRow: {
    flexDirection: "row",
    justifyContent: "space-between",
    gap: 6
  },
  avatarPick: {
    width: 34,
    height: 34,
    borderRadius: 17,
    alignItems: "center",
    justifyContent: "center"
  },
  pagerRow: {
    flexDirection: "row",
    gap: 8
  },
  pagerChip: {
    flex: 1,
    paddingVertical: 7,
    borderRadius: 10,
    alignItems: "center"
  },
  pagerText: {
    fontSize: 11.5,
    fontWeight: "700"
  },
  list: {
    gap: 2
  },
  row: {
    flexDirection: "row",
    alignItems: "center",
    gap: 10,
    paddingVertical: 8,
    paddingHorizontal: 8,
    borderRadius: 12,
    borderBottomWidth: StyleSheet.hairlineWidth
  },
  rankNum: {
    width: 34,
    fontSize: 12.5,
    fontWeight: "800"
  },
  avatarCircle: {
    width: 30,
    height: 30,
    borderRadius: 15,
    borderWidth: 2,
    alignItems: "center",
    justifyContent: "center"
  },
  rowName: {
    fontSize: 13.5
  },
  scoreWrap: {
    flexDirection: "row",
    alignItems: "baseline",
    gap: 3
  },
  rowScore: {
    fontSize: 14,
    fontWeight: "800"
  },
  rowPts: {
    fontSize: 10,
    fontWeight: "700"
  }
});
