import React, { useMemo, useState } from "react";
import { Pressable, ScrollView, StyleSheet, Text, View } from "react-native";
import { SafeAdBanner } from "../ads/AdController";
import { playSfx } from "../audio/soundEngine";
import { HankoSeal, SettingsIcon, SoundIcon, SparkleIcon } from "../components/KyotoIcons";
import { PaperBackdrop } from "../components/PaperBackdrop";
import { PixelArtworkPreview } from "../components/PixelArtworkPreview";
import { generateDailyPuzzle, getTodayDateKey } from "../engine/dailyGenerator";
import { formatDuration } from "../engine/gameState";
import { computeStudioMissions } from "../engine/missions";
import { CURATED_PUZZLES, getPuzzlesByPack, PACK_METADATA } from "../engine/puzzles";
import type { NonogramPuzzle, PackId, PlayerProfile } from "../engine/types";
import { KYOTO_THEMES, TYPOGRAPHY, type KyotoPalette, type ThemeId } from "../theme";

interface Props {
  profile: PlayerProfile;
  palette: KyotoPalette;
  onStartPuzzle: (puzzle: NonogramPuzzle) => void;
  onOpenSettings: () => void;
  onOpenTutorial: () => void;
  onOpenMissions: () => void;
  onToggleSound: () => void;
  onSelectTheme: (themeId: ThemeId) => void;
}

const DAILY_MINI_EMBLEM = [
  [0, 1, 1, 1, 0],
  [1, 0, 1, 0, 1],
  [1, 1, 1, 1, 1],
  [0, 1, 0, 1, 0],
  [1, 1, 0, 1, 1]
];

export const HomeScreen: React.FC<Props> = ({
  profile,
  palette,
  onStartPuzzle,
  onOpenSettings,
  onOpenTutorial,
  onOpenMissions,
  onToggleSound,
  onSelectTheme
}) => {
  const [selectedPack, setSelectedPack] = useState<Exclude<PackId, "daily"> | null>(null);
  const todayKey = getTodayDateKey();
  const dailyPuzzle = useMemo(() => generateDailyPuzzle(todayKey, 10), [todayKey]);
  const dailySolved = profile.solvedDailyDates.includes(todayKey);
  const missionState = useMemo(() => computeStudioMissions(profile, todayKey), [profile, todayKey]);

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
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <PaperBackdrop palette={palette} />

      <View style={styles.shell}>
        {/* Editorial Kyoto Masthead (Zero Wrapping, High Contrast) */}
        <View style={[styles.masthead, { borderBottomColor: palette.borderStrong }]}>
          <View style={styles.brandRow}>
            <HankoSeal palette={palette} size={36} glyph="墨" />
            <View style={{ flex: 1, minWidth: 0 }}>
              <Text numberOfLines={1} style={[styles.eyebrow, { color: palette.inkMuted }]}>
                KYOTO PAPER EDITION
              </Text>
              <Text numberOfLines={1} style={[styles.brand, { color: palette.ink }]}>
                Nonogram Studio
              </Text>
            </View>
          </View>

          <View style={styles.headerActions}>
            <Pressable
              onPress={() => {
                playSfx("tap", profile.soundEnabled);
                onOpenTutorial();
              }}
              accessibilityLabel="How to Play Interactive Guide"
              style={({ pressed }) => [
                styles.iconBtn,
                {
                  backgroundColor: palette.surfaceElevated,
                  borderColor: !profile.tutorialCompleted ? palette.accentGold : palette.border,
                  opacity: pressed ? 0.78 : 1
                }
              ]}
            >
              <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 14, color: palette.ink }}>?</Text>
            </Pressable>

            <View
              style={[
                styles.hintPill,
                { backgroundColor: palette.surfaceElevated, borderColor: palette.border }
              ]}
            >
              <SparkleIcon color={palette.accentGold} size={13} />
              <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 12, color: palette.ink }}>
                {profile.hintsBalance}
              </Text>
            </View>

            <Pressable
              onPress={onToggleSound}
              accessibilityLabel="Toggle Sound Effects"
              style={({ pressed }) => [
                styles.iconBtn,
                {
                  backgroundColor: palette.surfaceElevated,
                  borderColor: profile.soundEnabled ? palette.fillCell : palette.border,
                  opacity: pressed ? 0.78 : 1
                }
              ]}
            >
              <SoundIcon
                enabled={profile.soundEnabled}
                color={profile.soundEnabled ? palette.fillCell : palette.inkMuted}
                size={17}
              />
            </Pressable>

            <Pressable
              onPress={() => {
                playSfx("tap", profile.soundEnabled);
                onOpenSettings();
              }}
              accessibilityLabel="Open Settings and Backup"
              style={({ pressed }) => [
                styles.iconBtn,
                {
                  backgroundColor: palette.surfaceElevated,
                  borderColor: palette.borderStrong,
                  opacity: pressed ? 0.78 : 1
                }
              ]}
            >
              <SettingsIcon color={palette.ink} size={17} />
            </Pressable>
          </View>
        </View>

        <ScrollView contentContainerStyle={styles.scrollContent} showsVerticalScrollIndicator={false}>
          {selectedPack === null ? (
            <>
              {/* Instant 1-Tap Paper & Ink Theme Switcher */}
              <View style={styles.themeStrip}>
                {(Object.keys(KYOTO_THEMES) as ThemeId[]).map((tid) => {
                  const t = KYOTO_THEMES[tid];
                  const active = profile.themeId === tid;
                  return (
                    <Pressable
                      key={tid}
                      onPress={() => {
                        playSfx("tap", profile.soundEnabled);
                        onSelectTheme(tid);
                      }}
                      style={({ pressed }) => [
                        styles.themePill,
                        {
                          backgroundColor: active ? palette.surfaceElevated : palette.surfaceMuted,
                          borderColor: active ? palette.fillCell : palette.border,
                          borderWidth: active ? 1.8 : 1,
                          opacity: pressed ? 0.85 : 1
                        }
                      ]}
                    >
                      <View
                        style={[
                          styles.swatchDot,
                          { backgroundColor: t.canvas, borderColor: t.fillCell }
                        ]}
                      />
                      <Text
                        numberOfLines={1}
                        style={{
                          fontFamily: active ? TYPOGRAPHY.sansBold : TYPOGRAPHY.sansMedium,
                          fontSize: 12,
                          color: active ? palette.ink : palette.inkMuted
                        }}
                      >
                        {t.shortName}
                      </Text>
                    </Pressable>
                  );
                })}
              </View>

              {/* Candy-Crush / Subway-Surfers-Style Studio Missions & Rank Strip */}
              <Pressable
                onPress={() => {
                  playSfx("tap", profile.soundEnabled);
                  onOpenMissions();
                }}
                style={({ pressed }) => [
                  styles.missionBanner,
                  {
                    backgroundColor: palette.surfaceElevated,
                    borderColor: missionState.claimableCount > 0 ? palette.accentGold : palette.borderStrong,
                    opacity: pressed ? 0.88 : 1
                  }
                ]}
              >
                <View style={{ flex: 1, minWidth: 0, paddingRight: 10 }}>
                  <View style={{ flexDirection: "row", alignItems: "center", gap: 6 }}>
                    <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 9.5, letterSpacing: 0.9, color: palette.accentGold }}>
                      ★ RANK {missionState.rank.level} · {missionState.rank.title.toUpperCase()}
                    </Text>
                  </View>
                  <Text numberOfLines={1} style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13.5, color: palette.ink, marginTop: 2 }}>
                    {missionState.nextHighlightedMission
                      ? `Task: ${missionState.nextHighlightedMission.title} (${missionState.nextHighlightedMission.current}/${missionState.nextHighlightedMission.target})`
                      : "All Today's Studio Quests Completed!"}
                  </Text>
                </View>

                {missionState.claimableCount > 0 ? (
                  <View style={[styles.missionClaimBadge, { backgroundColor: palette.fillCell }]}>
                    <SparkleIcon color={palette.onPrimary} size={11} />
                    <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 11.5, color: palette.onPrimary }}>
                      Claim ({missionState.claimableCount})
                    </Text>
                  </View>
                ) : (
                  <View
                    style={[
                      styles.missionClaimBadge,
                      { backgroundColor: palette.secondaryBtnBg, borderColor: palette.secondaryBtnBorder, borderWidth: 1 }
                    ]}
                  >
                    <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 11.5, color: palette.secondaryBtnText }}>
                      Tasks →
                    </Text>
                  </View>
                )}
              </Pressable>

              {/* Daily Guaranteed-Solvable Folio Hero Card (Layered Editorial Layout) */}
              <View
                style={[
                  styles.dailyCard,
                  {
                    backgroundColor: palette.surface,
                    borderColor: palette.borderStrong,
                    shadowColor: palette.cardShadow
                  }
                ]}
              >
                <View style={styles.dailyTopRow}>
                  <View style={{ flex: 1, minWidth: 0 }}>
                    <View style={styles.dailyMetaRow}>
                      <View
                        style={[
                          styles.liveDot,
                          { backgroundColor: dailySolved ? palette.success : palette.sealBg }
                        ]}
                      />
                      <Text
                        numberOfLines={1}
                        style={[
                          styles.dailyTag,
                          { color: dailySolved ? palette.success : palette.sealBg }
                        ]}
                      >
                        {dailySolved ? "DAILY COMPLETED" : "TODAY'S DAILY FOLIO"}
                      </Text>
                      <Text style={[styles.dailyDate, { color: palette.inkMuted }]}>{todayKey}</Text>
                    </View>

                    <Text style={[styles.dailyTitle, { color: palette.ink }]}>
                      {dailySolved ? dailyPuzzle.title : "10×10 Zero-Guess Daily"}
                    </Text>

                    <Text style={[styles.dailySub, { color: palette.inkMuted }]}>
                      Deterministic offline ink puzzle · Streak {profile.currentStreak}d (Best {profile.longestStreak}d)
                    </Text>
                  </View>

                  <View
                    style={[
                      styles.dailySpecimenFrame,
                      { backgroundColor: palette.surfaceMuted, borderColor: palette.border }
                    ]}
                  >
                    <PixelArtworkPreview
                      solution={dailySolved ? dailyPuzzle.solution : DAILY_MINI_EMBLEM}
                      color={dailySolved ? dailyPuzzle.revealColor : palette.fillCell}
                      emptyColor={palette.surface}
                      sizePx={48}
                    />
                  </View>
                </View>

                <Pressable
                  onPress={() => {
                    playSfx("tap", profile.soundEnabled);
                    onStartPuzzle(dailyPuzzle);
                  }}
                  style={({ pressed }) => [
                    styles.dailyCta,
                    {
                      backgroundColor: dailySolved ? palette.success : palette.fillCell,
                      opacity: pressed ? 0.88 : 1
                    }
                  ]}
                >
                  <Text
                    style={{
                      color: dailySolved ? "#062111" : palette.onPrimary,
                      fontFamily: TYPOGRAPHY.sansBold,
                      fontSize: 14.5,
                      letterSpacing: 0.2
                    }}
                  >
                    {dailySolved ? "Replay Today's 10×10 Artwork →" : "Play Today's 10×10 Folio →"}
                  </Text>
                </Pressable>
              </View>

              {/* Quick Resume Banner (Fixed: Clean Daily label, never #000!) */}
              {resumable && (
                <Pressable
                  onPress={() => {
                    playSfx("tap", profile.soundEnabled);
                    onStartPuzzle(resumable.puzzle);
                  }}
                  style={({ pressed }) => [
                    styles.resumeBar,
                    {
                      backgroundColor: palette.surfaceElevated,
                      borderColor: palette.accentGold,
                      opacity: pressed ? 0.86 : 1
                    }
                  ]}
                >
                  <View style={{ flex: 1, minWidth: 0, paddingRight: 10 }}>
                    <Text style={[styles.eyebrow, { color: palette.accentGold }]}>
                      CONTINUE IN PROGRESS
                    </Text>
                    <Text
                      numberOfLines={1}
                      style={{
                        fontFamily: TYPOGRAPHY.sansBold,
                        fontSize: 14,
                        color: palette.ink,
                        marginTop: 2
                      }}
                    >
                      {resumable.puzzle.pack === "daily"
                        ? `Daily Folio · ${resumable.puzzle.size}×${resumable.puzzle.size}`
                        : `Study #${String(resumable.puzzle.number).padStart(3, "0")} · ${resumable.puzzle.size}×${resumable.puzzle.size}`}{" "}
                      ({formatDuration(resumable.session.elapsedSec)})
                    </Text>
                  </View>
                  <View
                    style={[
                      styles.resumePill,
                      {
                        backgroundColor: palette.secondaryBtnBg,
                        borderColor: palette.secondaryBtnBorder
                      }
                    ]}
                  >
                    <Text
                      style={{
                        fontFamily: TYPOGRAPHY.sansBold,
                        color: palette.secondaryBtnText,
                        fontSize: 12.5
                      }}
                    >
                      Resume →
                    </Text>
                  </View>
                </Pressable>
              )}

              {/* Curated Woodblock Folio Editions */}
              <View style={styles.sectionHeaderRow}>
                <Text style={[styles.sectionHeading, { color: palette.inkMuted }]}>
                  CURATED FOLIO EDITIONS
                </Text>
                <Text style={[styles.sectionCount, { color: palette.inkMuted }]}>
                  {totalSolved}/{CURATED_PUZZLES.length} SOLVED
                </Text>
              </View>

              {PACK_METADATA.map((pack) => {
                const items = getPuzzlesByPack(pack.id);
                const done = items.filter((p) => Boolean(profile.solvedRecords[p.id])).length;
                const pct = items.length > 0 ? Math.round((done / items.length) * 100) : 0;
                const specimen = items[0];

                return (
                  <Pressable
                    key={pack.id}
                    onPress={() => {
                      playSfx("tap", profile.soundEnabled);
                      setSelectedPack(pack.id);
                    }}
                    style={({ pressed }) => [
                      styles.packCard,
                      {
                        backgroundColor: palette.surface,
                        borderColor: palette.borderStrong,
                        shadowColor: palette.cardShadow,
                        opacity: pressed ? 0.9 : 1
                      }
                    ]}
                  >
                    {/* Authentic Mini Woodblock Specimen Stamp */}
                    <View
                      style={[
                        styles.specimenWrap,
                        { backgroundColor: palette.surfaceMuted, borderColor: pack.accent }
                      ]}
                    >
                      {specimen && (
                        <PixelArtworkPreview
                          solution={specimen.solution}
                          color={pack.accent}
                          emptyColor={palette.surface}
                          sizePx={42}
                        />
                      )}
                      <View style={[styles.sizeTag, { backgroundColor: pack.accent }]}>
                        <Text style={{ color: "#FFFFFF", fontFamily: TYPOGRAPHY.monoBold, fontSize: 9.5 }}>
                          {pack.gridLabel}
                        </Text>
                      </View>
                    </View>

                    <View style={{ flex: 1, minWidth: 0 }}>
                      <Text numberOfLines={1} style={[styles.packTitle, { color: palette.ink }]}>
                        {pack.title}
                      </Text>
                      <Text numberOfLines={2} style={[styles.packSub, { color: palette.inkMuted }]}>
                        {pack.subtitle}
                      </Text>
                      <View style={[styles.progressTrack, { backgroundColor: palette.surfaceMuted }]}>
                        <View
                          style={[
                            styles.progressFill,
                            { width: `${Math.max(pct, done > 0 ? 6 : 0)}%`, backgroundColor: pack.accent }
                          ]}
                        />
                      </View>
                    </View>

                    <View style={{ alignItems: "flex-end", justifyContent: "space-between", gap: 6 }}>
                      <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 13, color: palette.ink }}>
                        {done}/{items.length}
                      </Text>
                      <View
                        style={[
                          styles.openChip,
                          {
                            backgroundColor: palette.secondaryBtnBg,
                            borderColor: palette.secondaryBtnBorder
                          }
                        ]}
                      >
                        <Text
                          style={{
                            fontFamily: TYPOGRAPHY.sansBold,
                            fontSize: 11.5,
                            color: palette.secondaryBtnText
                          }}
                        >
                          Open →
                        </Text>
                      </View>
                    </View>
                  </Pressable>
                );
              })}

              {/* Studio Mastery Ledger — Adds Grounded Balance & Eliminates Dead Void */}
              <View
                style={[
                  styles.ledgerCard,
                  { backgroundColor: palette.surfaceElevated, borderColor: palette.border }
                ]}
              >
                <View style={styles.ledgerCell}>
                  <Text style={[styles.ledgerVal, { color: palette.fillCell }]}>{totalSolved}</Text>
                  <Text style={[styles.ledgerLabel, { color: palette.inkMuted }]}>ARTWORKS</Text>
                </View>
                <View style={[styles.ledgerDivider, { backgroundColor: palette.border }]} />
                <View style={styles.ledgerCell}>
                  <Text style={[styles.ledgerVal, { color: palette.accentGold }]}>
                    {profile.currentStreak}d
                  </Text>
                  <Text style={[styles.ledgerLabel, { color: palette.inkMuted }]}>STREAK</Text>
                </View>
                <View style={[styles.ledgerDivider, { backgroundColor: palette.border }]} />
                <View style={styles.ledgerCell}>
                  <Text style={[styles.ledgerVal, { color: palette.success }]}>
                    {profile.assistMode ? "3♥" : "PURE"}
                  </Text>
                  <Text style={[styles.ledgerLabel, { color: palette.inkMuted }]}>MODE</Text>
                </View>
                <View style={[styles.ledgerDivider, { backgroundColor: palette.border }]} />
                <View style={styles.ledgerCell}>
                  <Text style={[styles.ledgerVal, { color: palette.ink }]}>
                    {profile.soundEnabled ? "ON" : "OFF"}
                  </Text>
                  <Text style={[styles.ledgerLabel, { color: palette.inkMuted }]}>AUDIO</Text>
                </View>
              </View>
            </>
          ) : (
            /* Inside a Selected Folio Pack — 2-Column Artwork Gallery */
            <>
              <View style={styles.packHeaderRow}>
                <Pressable
                  onPress={() => {
                    playSfx("tap", profile.soundEnabled);
                    setSelectedPack(null);
                  }}
                  style={[
                    styles.backChip,
                    {
                      backgroundColor: palette.secondaryBtnBg,
                      borderColor: palette.secondaryBtnBorder
                    }
                  ]}
                >
                  <Text
                    style={{
                      fontFamily: TYPOGRAPHY.sansBold,
                      fontSize: 13,
                      color: palette.secondaryBtnText
                    }}
                  >
                    ← Folios
                  </Text>
                </Pressable>
                <Text numberOfLines={1} style={[styles.packTitle, { color: palette.ink, flex: 1, textAlign: "right" }]}>
                  {PACK_METADATA.find((m) => m.id === selectedPack)?.title}
                </Text>
              </View>

              <View style={styles.folioGrid}>
                {packPuzzles.map((p) => {
                  const rec = profile.solvedRecords[p.id];
                  const inProg = profile.activeSessions[p.id];
                  const isActiveProg = inProg && !inProg.completed && inProg.undoStack.length > 0;
                  return (
                    <Pressable
                      key={p.id}
                      onPress={() => {
                        playSfx("tap", profile.soundEnabled);
                        onStartPuzzle(p);
                      }}
                      style={({ pressed }) => [
                        styles.puzzleTile,
                        {
                          backgroundColor: palette.surface,
                          borderColor: rec
                            ? palette.success
                            : isActiveProg
                              ? palette.accentGold
                              : palette.borderStrong,
                          shadowColor: palette.cardShadow,
                          opacity: pressed ? 0.88 : 1
                        }
                      ]}
                    >
                      <View style={styles.tileHeader}>
                        <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 11, color: palette.inkMuted }}>
                          #{String(p.number).padStart(3, "0")}
                        </Text>
                        <Text
                          style={{
                            fontFamily: TYPOGRAPHY.monoBold,
                            fontSize: 10.5,
                            color: rec
                              ? palette.success
                              : isActiveProg
                                ? palette.accentGold
                                : palette.inkMuted
                          }}
                        >
                          {rec ? `✓ ${formatDuration(rec.bestTimeSec)}` : isActiveProg ? "IN PROG" : "★".repeat(p.difficulty)}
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
                          <View
                            style={[
                              styles.mysteryBox,
                              { backgroundColor: palette.surfaceMuted, borderColor: palette.border }
                            ]}
                          >
                            <Text style={{ fontFamily: TYPOGRAPHY.display, fontSize: 26, color: palette.inkMuted }}>
                              ?
                            </Text>
                          </View>
                        )}
                      </View>

                      <Text
                        numberOfLines={1}
                        style={{
                          fontFamily: TYPOGRAPHY.sansBold,
                          fontSize: 13,
                          color: palette.ink,
                          textAlign: "center"
                        }}
                      >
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
    </View>
  );
};

const styles = StyleSheet.create({
  root: { flex: 1 },
  shell: { flex: 1, width: "100%", maxWidth: 480, alignSelf: "center" },
  masthead: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingHorizontal: 14,
    paddingVertical: 12,
    borderBottomWidth: 2,
    gap: 10
  },
  brandRow: {
    flex: 1,
    flexDirection: "row",
    alignItems: "center",
    gap: 10,
    minWidth: 0
  },
  eyebrow: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 9.5, letterSpacing: 1.1 },
  brand: { fontFamily: TYPOGRAPHY.display, fontSize: 21, lineHeight: 25 },
  headerActions: {
    flexDirection: "row",
    alignItems: "center",
    gap: 7
  },
  hintPill: {
    flexDirection: "row",
    alignItems: "center",
    gap: 4,
    borderWidth: 1.2,
    borderRadius: 9,
    paddingHorizontal: 8,
    paddingVertical: 6
  },
  iconBtn: {
    width: 34,
    height: 34,
    borderWidth: 1.4,
    borderRadius: 9,
    alignItems: "center",
    justifyContent: "center"
  },
  scrollContent: { padding: 14, paddingBottom: 24 },
  themeStrip: {
    flexDirection: "row",
    gap: 8,
    marginBottom: 14
  },
  themePill: {
    flex: 1,
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "center",
    gap: 6,
    borderRadius: 10,
    paddingVertical: 8,
    paddingHorizontal: 8
  },
  swatchDot: {
    width: 13,
    height: 13,
    borderRadius: 99,
    borderWidth: 2.5
  },
  missionBanner: {
    borderWidth: 1.6,
    borderRadius: 13,
    paddingHorizontal: 13,
    paddingVertical: 11,
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    marginBottom: 12
  },
  missionClaimBadge: {
    flexDirection: "row",
    alignItems: "center",
    gap: 4,
    borderRadius: 9,
    paddingHorizontal: 10,
    paddingVertical: 7
  },
  dailyCard: {
    borderWidth: 2,
    borderRadius: 16,
    padding: 15,
    marginBottom: 14,
    shadowOffset: { width: 0, height: 5 },
    shadowOpacity: 0.16,
    shadowRadius: 10,
    elevation: 5
  },
  dailyTopRow: {
    flexDirection: "row",
    alignItems: "center",
    gap: 12,
    marginBottom: 13
  },
  dailyMetaRow: {
    flexDirection: "row",
    alignItems: "center",
    gap: 6,
    flexWrap: "wrap"
  },
  liveDot: { width: 7, height: 7, borderRadius: 99 },
  dailyTag: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 10, letterSpacing: 0.7 },
  dailyDate: { fontFamily: TYPOGRAPHY.mono, fontSize: 10 },
  dailyTitle: { fontFamily: TYPOGRAPHY.display, fontSize: 21, marginTop: 4, lineHeight: 26 },
  dailySub: { fontFamily: TYPOGRAPHY.sansMedium, fontSize: 12.5, marginTop: 4, lineHeight: 17 },
  dailySpecimenFrame: {
    padding: 6,
    borderRadius: 12,
    borderWidth: 1.2
  },
  dailyCta: {
    width: "100%",
    paddingVertical: 12,
    borderRadius: 11,
    alignItems: "center",
    justifyContent: "center"
  },
  resumeBar: {
    borderWidth: 1.5,
    borderRadius: 13,
    padding: 12,
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    marginBottom: 16
  },
  resumePill: {
    borderWidth: 1,
    borderRadius: 9,
    paddingHorizontal: 11,
    paddingVertical: 7
  },
  sectionHeaderRow: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    marginBottom: 10
  },
  sectionHeading: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 11,
    letterSpacing: 1.1
  },
  sectionCount: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 10.5
  },
  packCard: {
    borderWidth: 1.6,
    borderRadius: 14,
    padding: 13,
    flexDirection: "row",
    alignItems: "center",
    gap: 12,
    marginBottom: 11,
    shadowOffset: { width: 0, height: 4 },
    shadowOpacity: 0.12,
    shadowRadius: 8,
    elevation: 4
  },
  specimenWrap: {
    width: 60,
    height: 64,
    borderRadius: 11,
    borderWidth: 1.5,
    alignItems: "center",
    justifyContent: "center",
    paddingBottom: 8
  },
  sizeTag: {
    position: "absolute",
    bottom: -1,
    paddingHorizontal: 6,
    paddingVertical: 1.5,
    borderRadius: 5
  },
  packTitle: { fontFamily: TYPOGRAPHY.displaySemi, fontSize: 16.5 },
  packSub: { fontFamily: TYPOGRAPHY.sans, fontSize: 12, marginTop: 2, lineHeight: 16 },
  progressTrack: { height: 6, borderRadius: 99, marginTop: 8, overflow: "hidden" },
  progressFill: { height: "100%", borderRadius: 99 },
  openChip: {
    borderWidth: 1,
    borderRadius: 8,
    paddingHorizontal: 10,
    paddingVertical: 5
  },
  ledgerCard: {
    marginTop: 6,
    borderWidth: 1.2,
    borderRadius: 13,
    paddingVertical: 12,
    paddingHorizontal: 8,
    flexDirection: "row",
    alignItems: "center"
  },
  ledgerCell: { flex: 1, alignItems: "center" },
  ledgerVal: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 15 },
  ledgerLabel: { fontFamily: TYPOGRAPHY.mono, fontSize: 9.5, marginTop: 2, letterSpacing: 0.6 },
  ledgerDivider: { width: 1, height: 24 },
  packHeaderRow: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    gap: 10,
    marginBottom: 14
  },
  backChip: {
    borderWidth: 1.2,
    borderRadius: 9,
    paddingHorizontal: 12,
    paddingVertical: 7
  },
  folioGrid: {
    flexDirection: "row",
    flexWrap: "wrap",
    gap: 10,
    justifyContent: "space-between"
  },
  puzzleTile: {
    width: "48%",
    borderWidth: 1.6,
    borderRadius: 13,
    padding: 12,
    shadowOffset: { width: 0, height: 3 },
    shadowOpacity: 0.1,
    shadowRadius: 6,
    elevation: 3
  },
  tileHeader: {
    flexDirection: "row",
    justifyContent: "space-between",
    alignItems: "center"
  },
  mysteryBox: {
    width: 74,
    height: 74,
    borderRadius: 10,
    borderWidth: 1.2,
    alignItems: "center",
    justifyContent: "center"
  }
});
