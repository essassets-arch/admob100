import React, { useMemo, useState } from "react";
import { Pressable, ScrollView, StyleSheet, Text, View } from "react-native";
import { SafeAdBanner } from "../ads/AdController";
import { PixelArtworkPreview } from "../components/PixelArtworkPreview";
import { generateDailyPuzzle, getTodayDateKey } from "../engine/dailyGenerator";
import { formatDuration } from "../engine/gameState";
import { CURATED_PUZZLES, getPuzzlesByPack, PACK_METADATA } from "../engine/puzzles";
import type { NonogramPuzzle, PackId, PlayerProfile } from "../engine/types";
import { TYPOGRAPHY, type KyotoPalette } from "../theme";

interface Props {
  profile: PlayerProfile;
  palette: KyotoPalette;
  onStartPuzzle: (puzzle: NonogramPuzzle) => void;
  onOpenSettings: () => void;
}

export const HomeScreen: React.FC<Props> = ({
  profile,
  palette,
  onStartPuzzle,
  onOpenSettings
}) => {
  const [selectedPack, setSelectedPack] = useState<Exclude<PackId, "daily"> | null>(null);
  const todayKey = getTodayDateKey();
  const dailyPuzzle = useMemo(() => generateDailyPuzzle(todayKey, 10), [todayKey]);
  const dailySolved = profile.solvedDailyDates.includes(todayKey);

  const totalSolved = Object.keys(profile.solvedRecords).filter((id) => !id.startsWith("daily_")).length;

  const packPuzzles = useMemo(
    () => (selectedPack ? getPuzzlesByPack(selectedPack) : []),
    [selectedPack]
  );

  // Resume the most recently touched unfinished puzzle if one exists
  const resumable = useMemo(() => {
    const entries = Object.values(profile.activeSessions)
      .filter((s) => !s.completed && !s.failed && s.undoStack.length > 0)
      .sort((a, b) => b.updatedAt.localeCompare(a.updatedAt));
    if (entries.length === 0) return null;
    const session = entries[0];
    if (session.puzzleId === dailyPuzzle.id) return { puzzle: dailyPuzzle, session };
    const found = CURATED_PUZZLES.find((p) => p.id === session.puzzleId);
    return found ? { puzzle: found, session } : null;
  }, [profile.activeSessions, dailyPuzzle]);

  return (
    <View style={[styles.container, { backgroundColor: palette.canvas }]}>
      {/* Kyoto Editorial Masthead */}
      <View style={[styles.masthead, { borderBottomColor: palette.borderStrong }]}>
        <View style={{ flex: 1 }}>
          <Text style={[styles.eyebrow, { color: palette.inkMuted }]}>
            KYOTO INK EDITION · 100% OFFLINE
          </Text>
          <Text style={[styles.brand, { color: palette.ink }]}>Nonogram Studio</Text>
        </View>
        <View style={{ flexDirection: "row", gap: 8, alignItems: "center" }}>
          <View style={[styles.chip, { backgroundColor: palette.surfaceMuted, borderColor: palette.border }]}>
            <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 12, color: palette.fillCell }}>
              ✦ {profile.hintsBalance}
            </Text>
          </View>
          <Pressable
            onPress={onOpenSettings}
            style={[styles.settingsBtn, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}
          >
            <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13, color: palette.ink }}>Settings</Text>
          </Pressable>
        </View>
      </View>

      <ScrollView contentContainerStyle={styles.scrollContent} showsVerticalScrollIndicator={false}>
        {selectedPack === null ? (
          <>
            {/* Daily Guaranteed-Solvable Challenge Card */}
            <Pressable
              onPress={() => onStartPuzzle(dailyPuzzle)}
              style={[
                styles.dailyCard,
                { backgroundColor: palette.surface, borderColor: palette.borderStrong }
              ]}
            >
              <View style={{ flex: 1 }}>
                <View style={{ flexDirection: "row", gap: 8, alignItems: "center" }}>
                  <Text style={[styles.dailyTag, { color: dailySolved ? palette.success : palette.crossMark }]}>
                    {dailySolved ? "✓ DAILY COMPLETED" : "● TODAY'S DAILY FOLIO"}
                  </Text>
                  <Text style={[styles.dailyDate, { color: palette.inkMuted }]}>{todayKey}</Text>
                </View>
                <Text style={[styles.dailyTitle, { color: palette.ink }]}>
                  {dailySolved ? dailyPuzzle.title : "10×10 Zero-Guess Daily"}
                </Text>
                <Text style={[styles.dailySub, { color: palette.inkMuted }]}>
                  Streak: {profile.currentStreak}d (Best {profile.longestStreak}d) · {totalSolved}/{CURATED_PUZZLES.length} Folio Solved
                </Text>
              </View>
              <View style={[styles.playBadge, { backgroundColor: dailySolved ? palette.success : palette.fillCell }]}>
                <Text style={{ color: "#FFFFFF", fontFamily: TYPOGRAPHY.sansBold, fontSize: 13 }}>
                  {dailySolved ? "Replay" : "Play →"}
                </Text>
              </View>
            </Pressable>

            {/* Quick Resume Banner */}
            {resumable && (
              <Pressable
                onPress={() => onStartPuzzle(resumable.puzzle)}
                style={[styles.resumeBar, { backgroundColor: palette.surfaceMuted, borderColor: palette.border }]}
              >
                <View>
                  <Text style={[styles.eyebrow, { color: palette.inkMuted }]}>CONTINUE IN PROGRESS</Text>
                  <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 14, color: palette.ink, marginTop: 2 }}>
                    #{String(resumable.puzzle.number || 0).padStart(3, "0")} · {resumable.puzzle.size}×{resumable.puzzle.size} ({formatDuration(resumable.session.elapsedSec)})
                  </Text>
                </View>
                <Text style={{ fontFamily: TYPOGRAPHY.sansBold, color: palette.fillCell, fontSize: 13.5 }}>Resume →</Text>
              </Pressable>
            )}

            {/* Curated Puzzle Folios */}
            <Text style={[styles.sectionHeading, { color: palette.inkMuted }]}>CURATED FOLIO EDITIONS</Text>

            {PACK_METADATA.map((pack) => {
              const items = getPuzzlesByPack(pack.id);
              const done = items.filter((p) => Boolean(profile.solvedRecords[p.id])).length;
              const pct = items.length > 0 ? Math.round((done / items.length) * 100) : 0;
              return (
                <Pressable
                  key={pack.id}
                  onPress={() => setSelectedPack(pack.id)}
                  style={[styles.packCard, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}
                >
                  <View style={[styles.gridPill, { backgroundColor: pack.accent }]}>
                    <Text style={{ color: "#FFFFFF", fontFamily: TYPOGRAPHY.monoBold, fontSize: 13 }}>{pack.gridLabel}</Text>
                  </View>
                  <View style={{ flex: 1 }}>
                    <Text style={[styles.packTitle, { color: palette.ink }]}>{pack.title}</Text>
                    <Text style={[styles.packSub, { color: palette.inkMuted }]}>{pack.subtitle}</Text>
                    <View style={[styles.progressTrack, { backgroundColor: palette.surfaceMuted }]}>
                      <View style={[styles.progressFill, { width: `${pct}%`, backgroundColor: pack.accent }]} />
                    </View>
                  </View>
                  <View style={{ alignItems: "flex-end" }}>
                    <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 13, color: palette.ink }}>
                      {done}/{items.length}
                    </Text>
                    <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, fontSize: 12, color: palette.fillCell, marginTop: 4 }}>
                      Open →
                    </Text>
                  </View>
                </Pressable>
              );
            })}
          </>
        ) : (
          /* Inside a Selected Folio Pack — 2-Column Artwork Gallery */
          <>
            <View style={{ flexDirection: "row", alignItems: "center", justifyContent: "space-between", marginBottom: 14 }}>
              <Pressable
                onPress={() => setSelectedPack(null)}
                style={[styles.settingsBtn, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}
              >
                <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13, color: palette.ink }}>← All Folios</Text>
              </Pressable>
              <Text style={[styles.packTitle, { color: palette.ink }]}>
                {PACK_METADATA.find((m) => m.id === selectedPack)?.title}
              </Text>
            </View>

            <View style={styles.folioGrid}>
              {packPuzzles.map((p) => {
                const rec = profile.solvedRecords[p.id];
                const inProg = profile.activeSessions[p.id];
                return (
                  <Pressable
                    key={p.id}
                    onPress={() => onStartPuzzle(p)}
                    style={[
                      styles.puzzleTile,
                      {
                        backgroundColor: palette.surface,
                        borderColor: rec ? palette.success : palette.borderStrong
                      }
                    ]}
                  >
                    <View style={styles.tileHeader}>
                      <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 11, color: palette.inkMuted }}>
                        #{String(p.number).padStart(3, "0")}
                      </Text>
                      <Text style={{ fontFamily: TYPOGRAPHY.mono, fontSize: 10.5, color: rec ? palette.success : palette.inkMuted }}>
                        {rec ? `✓ ${formatDuration(rec.bestTimeSec)}` : inProg && !inProg.completed && inProg.undoStack.length > 0 ? "IN PROG" : "★".repeat(p.difficulty)}
                      </Text>
                    </View>

                    <View style={{ marginVertical: 10, alignItems: "center" }}>
                      {rec ? (
                        <PixelArtworkPreview
                          solution={p.solution}
                          color={p.revealColor}
                          emptyColor={palette.surfaceMuted}
                          sizePx={74}
                        />
                      ) : (
                        <View style={[styles.mysteryBox, { backgroundColor: palette.surfaceMuted, borderColor: palette.border }]}>
                          <Text style={{ fontFamily: TYPOGRAPHY.display, fontSize: 24, color: palette.inkMuted }}>?</Text>
                        </View>
                      )}
                    </View>

                    <Text numberOfLines={1} style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13, color: palette.ink, textAlign: "center" }}>
                      {rec ? p.title : `Kyoto Study #${p.number}`}
                    </Text>
                  </Pressable>
                );
              })}
            </View>
          </>
        )}
      </ScrollView>

      <SafeAdBanner palette={palette} />
    </View>
  );
};

const styles = StyleSheet.create({
  container: { flex: 1 },
  masthead: {
    flexDirection: "row",
    alignItems: "center",
    paddingHorizontal: 18,
    paddingVertical: 14,
    borderBottomWidth: 2
  },
  eyebrow: { fontFamily: TYPOGRAPHY.mono, fontSize: 10.5, letterSpacing: 1 },
  brand: { fontFamily: TYPOGRAPHY.display, fontSize: 25, marginTop: 1 },
  chip: { borderWidth: 1, borderRadius: 9, paddingHorizontal: 10, paddingVertical: 6 },
  settingsBtn: { borderWidth: 1.5, borderRadius: 9, paddingHorizontal: 12, paddingVertical: 7 },
  scrollContent: { padding: 16, paddingBottom: 24 },
  dailyCard: {
    borderWidth: 2,
    borderRadius: 14,
    padding: 16,
    flexDirection: "row",
    alignItems: "center",
    gap: 12,
    marginBottom: 14
  },
  dailyTag: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 10.5, letterSpacing: 0.7 },
  dailyDate: { fontFamily: TYPOGRAPHY.mono, fontSize: 10.5 },
  dailyTitle: { fontFamily: TYPOGRAPHY.display, fontSize: 20, marginTop: 4 },
  dailySub: { fontFamily: TYPOGRAPHY.sans, fontSize: 12.5, marginTop: 3 },
  playBadge: { paddingHorizontal: 14, paddingVertical: 10, borderRadius: 10 },
  resumeBar: {
    borderWidth: 1,
    borderRadius: 12,
    padding: 13,
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    marginBottom: 18
  },
  sectionHeading: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 11,
    letterSpacing: 1.1,
    marginBottom: 10
  },
  packCard: {
    borderWidth: 1.5,
    borderRadius: 13,
    padding: 14,
    flexDirection: "row",
    alignItems: "center",
    gap: 13,
    marginBottom: 11
  },
  gridPill: {
    width: 54,
    height: 54,
    borderRadius: 11,
    alignItems: "center",
    justifyContent: "center"
  },
  packTitle: { fontFamily: TYPOGRAPHY.displaySemi, fontSize: 17 },
  packSub: { fontFamily: TYPOGRAPHY.sans, fontSize: 12.5, marginTop: 2 },
  progressTrack: { height: 6, borderRadius: 99, marginTop: 8, overflow: "hidden" },
  progressFill: { height: "100%", borderRadius: 99 },
  folioGrid: {
    flexDirection: "row",
    flexWrap: "wrap",
    gap: 10,
    justifyContent: "space-between"
  },
  puzzleTile: {
    width: "48%",
    borderWidth: 1.5,
    borderRadius: 12,
    padding: 12
  },
  tileHeader: {
    flexDirection: "row",
    justifyContent: "space-between",
    alignItems: "center"
  },
  mysteryBox: {
    width: 74,
    height: 74,
    borderRadius: 8,
    borderWidth: 1,
    alignItems: "center",
    justifyContent: "center"
  }
});
