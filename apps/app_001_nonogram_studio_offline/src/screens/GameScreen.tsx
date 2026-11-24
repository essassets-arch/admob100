import React, { useEffect, useMemo, useState } from "react";
import {
  Modal,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  View
} from "react-native";
import { SafeAdBanner, showRewardedHintAd, tryShowPostWinInterstitial } from "../ads/AdController";
import { playSfx } from "../audio/soundEngine";
import {
  CrossToolIcon,
  HankoSeal,
  InkTileIcon,
  SoundIcon,
  SparkleIcon,
  UndoIcon
} from "../components/KyotoIcons";
import { NonogramBoard } from "../components/NonogramBoard";
import { PaperBackdrop } from "../components/PaperBackdrop";
import { PixelArtworkPreview } from "../components/PixelArtworkPreview";
import {
  applyCellTap,
  applyUndo,
  countInkProgress,
  createGameSession,
  formatDuration
} from "../engine/gameState";
import { recordMissionDelta } from "../engine/missions";
import { findSmartDeductiveHint } from "../engine/solver";
import type {
  CellState,
  DeductiveHint,
  GameSession,
  NonogramPuzzle,
  PlayerProfile
} from "../engine/types";
import { TYPOGRAPHY, type KyotoPalette } from "../theme";

interface Props {
  puzzle: NonogramPuzzle;
  profile: PlayerProfile;
  palette: KyotoPalette;
  onBack: () => void;
  onToggleSound: () => void;
  onOpenTutorial: () => void;
  onNextPuzzle?: () => void;
  onUpdateProfile: (updater: (prev: PlayerProfile) => PlayerProfile) => void;
  onPuzzleSolved: (puzzle: NonogramPuzzle, elapsedSec: number, mistakes: number) => void;
}

async function triggerHaptic(enabled: boolean, kind: "light" | "success" | "error") {
  if (!enabled || Platform.OS === "web") return;
  try {
    const Haptics = await import("expo-haptics");
    if (kind === "light") await Haptics.impactAsync(Haptics.ImpactFeedbackStyle.Light);
    else if (kind === "success") await Haptics.notificationAsync(Haptics.NotificationFeedbackType.Success);
    else await Haptics.notificationAsync(Haptics.NotificationFeedbackType.Error);
  } catch {
    // Ignore on unsupported devices
  }
}

export const GameScreen: React.FC<Props> = ({
  puzzle,
  profile,
  palette,
  onBack,
  onToggleSound,
  onOpenTutorial,
  onNextPuzzle,
  onUpdateProfile,
  onPuzzleSolved
}) => {
  const existingSession = profile.activeSessions[puzzle.id];
  const [session, setSession] = useState<GameSession>(() =>
    existingSession && !existingSession.completed && !existingSession.failed
      ? existingSession
      : createGameSession(puzzle, profile.assistMode)
  );
  const [tool, setTool] = useState<1 | 2>(1);
  const [activeHint, setActiveHint] = useState<DeductiveHint | null>(null);
  const [showHintModal, setShowHintModal] = useState(false);
  const [rewardStatusMsg, setRewardStatusMsg] = useState<string | null>(null);

  // Reset cleanly if user advances directly to next puzzle
  useEffect(() => {
    const saved = profile.activeSessions[puzzle.id];
    setSession(
      saved && !saved.completed && !saved.failed
        ? saved
        : createGameSession(puzzle, profile.assistMode)
    );
    setActiveHint(null);
    setShowHintModal(false);
    setRewardStatusMsg(null);
  }, [puzzle.id]);

  // Live solve timer (pauses cleanly when completed, failed, or modal open)
  useEffect(() => {
    if (session.completed || session.failed || showHintModal) return;
    const timer = setInterval(() => {
      setSession((prev) => ({ ...prev, elapsedSec: prev.elapsedSec + 1 }));
    }, 1000);
    return () => clearInterval(timer);
  }, [session.completed, session.failed, showHintModal]);

  // Persist active mid-game session automatically
  useEffect(() => {
    onUpdateProfile((prev) => ({
      ...prev,
      activeSessions: { ...prev.activeSessions, [puzzle.id]: session }
    }));
  }, [session.board, session.mistakes, session.completed, session.failed]);

  const progress = useMemo(() => countInkProgress(session.board, puzzle), [session.board, puzzle]);
  const progressPct =
    progress.totalInk > 0 ? Math.min(100, Math.round((progress.filledCorrect / progress.totalInk) * 100)) : 0;

  const handleCellInteract = (
    row: number,
    col: number,
    forcedValue?: CellState,
    streakStep = 0
  ) => {
    const prevCell = session.board[row][col];
    const res = applyCellTap({
      session,
      puzzle,
      row,
      col,
      tool,
      autoCrossCompleted: profile.autoCrossCompleted,
      forcedValue
    });
    if (res.outcome === "noop") return;

    const nextCell = res.session.board[row][col];
    setSession(res.session);
    if (activeHint && activeHint.row === row && activeHint.col === col) {
      setActiveHint(null);
    }

    if (res.outcome === "completed") {
      onUpdateProfile((prev) =>
        recordMissionDelta(prev, {
          inkStamped: nextCell === 1 ? 1 : 0,
          linesCompleted: res.lineCompleted ? 1 : 0
        })
      );
      playSfx("victory", profile.soundEnabled);
      triggerHaptic(profile.hapticsEnabled, "success");
      onPuzzleSolved(puzzle, res.session.elapsedSec, res.session.mistakes);
    } else if (res.outcome === "mistake" || res.outcome === "failed") {
      playSfx("mistake", profile.soundEnabled);
      triggerHaptic(profile.hapticsEnabled, "error");
    } else if (res.lineCompleted) {
      onUpdateProfile((prev) =>
        recordMissionDelta(prev, {
          inkStamped: nextCell === 1 ? 1 : 0,
          crossPlaced: nextCell === 2 ? 1 : 0,
          linesCompleted: 1
        })
      );
      playSfx("line_complete", profile.soundEnabled);
      triggerHaptic(profile.hapticsEnabled, "success");
    } else if (nextCell === 0 && prevCell !== 0) {
      playSfx("erase", profile.soundEnabled);
      triggerHaptic(profile.hapticsEnabled, "light");
    } else if (nextCell === 2) {
      onUpdateProfile((prev) => recordMissionDelta(prev, { crossPlaced: 1 }));
      playSfx("cross", profile.soundEnabled, streakStep);
      triggerHaptic(profile.hapticsEnabled, "light");
    } else {
      onUpdateProfile((prev) => recordMissionDelta(prev, { inkStamped: 1 }));
      playSfx("fill", profile.soundEnabled, streakStep);
      triggerHaptic(profile.hapticsEnabled, "light");
    }
  };

  const handleUseSmartHint = () => {
    if (session.completed || session.failed) return;
    if (profile.hintsBalance <= 0) {
      playSfx("tap", profile.soundEnabled);
      setShowHintModal(true);
      return;
    }
    const hint = findSmartDeductiveHint(session.board, puzzle.solution, puzzle.rowClues, puzzle.colClues);
    if (!hint) return;
    setActiveHint(hint);
    onUpdateProfile((prev) =>
      recordMissionDelta(
        { ...prev, hintsBalance: Math.max(0, prev.hintsBalance - 1) },
        { hintUsed: 1 }
      )
    );
    playSfx("hint", profile.soundEnabled);
    triggerHaptic(profile.hapticsEnabled, "light");
  };

  const handleApplyHintCell = () => {
    if (!activeHint) return;
    const res = applyCellTap({
      session,
      puzzle,
      row: activeHint.row,
      col: activeHint.col,
      tool: activeHint.expectedState,
      autoCrossCompleted: profile.autoCrossCompleted,
      forcedValue: activeHint.expectedState
    });
    setSession({ ...res.session, hintsUsed: res.session.hintsUsed + 1 });
    setActiveHint(null);
    if (res.outcome === "completed") {
      playSfx("victory", profile.soundEnabled);
      triggerHaptic(profile.hapticsEnabled, "success");
      onPuzzleSolved(puzzle, res.session.elapsedSec, res.session.mistakes);
    } else if (res.lineCompleted) {
      playSfx("line_complete", profile.soundEnabled);
      triggerHaptic(profile.hapticsEnabled, "success");
    } else {
      playSfx(activeHint.expectedState === 1 ? "fill" : "cross", profile.soundEnabled);
      triggerHaptic(profile.hapticsEnabled, "light");
    }
  };

  const handleUndo = () => {
    if (session.undoStack.length === 0) return;
    playSfx("undo", profile.soundEnabled);
    triggerHaptic(profile.hapticsEnabled, "light");
    setSession((prev) => applyUndo(prev));
  };

  const handleRewardedHints = async () => {
    playSfx("tap", profile.soundEnabled);
    setRewardStatusMsg("Loading optional rewarded video…");
    const status = await showRewardedHintAd();
    if (status === "rewarded") {
      playSfx("hint", profile.soundEnabled);
      onUpdateProfile((prev) => ({ ...prev, hintsBalance: prev.hintsBalance + 3 }));
      setRewardStatusMsg("Thank you! +3 Smart Logic Hints added.");
      setTimeout(() => {
        setShowHintModal(false);
        setRewardStatusMsg(null);
      }, 900);
    } else if (status === "offline_fallback") {
      playSfx("hint", profile.soundEnabled);
      onUpdateProfile((prev) => ({ ...prev, hintsBalance: prev.hintsBalance + 1 }));
      setRewardStatusMsg("Offline mode — granted +1 courtesy logic hint!");
      setTimeout(() => {
        setShowHintModal(false);
        setRewardStatusMsg(null);
      }, 1100);
    } else {
      setRewardStatusMsg("Video dismissed before completion.");
    }
  };

  const handleReviveWithAd = async () => {
    playSfx("tap", profile.soundEnabled);
    const status = await showRewardedHintAd();
    if (status === "rewarded" || status === "offline_fallback") {
      playSfx("line_complete", profile.soundEnabled);
      setSession((prev) => ({
        ...prev,
        failed: false,
        mistakes: Math.max(0, (prev.maxMistakes ?? 3) - 2)
      }));
    }
  };

  const handleNextAfterVictory = async () => {
    playSfx("tap", profile.soundEnabled);
    await tryShowPostWinInterstitial();
    if (onNextPuzzle) onNextPuzzle();
    else onBack();
  };

  const heartsLeft = session.maxMistakes !== null ? Math.max(0, session.maxMistakes - session.mistakes) : null;

  return (
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <PaperBackdrop palette={palette} />

      <View style={styles.shell}>
        {/* Kyoto Magazine Game Header */}
        <View style={[styles.header, { borderBottomColor: palette.borderStrong }]}>
          <Pressable
            onPress={() => {
              playSfx("tap", profile.soundEnabled);
              onBack();
            }}
            style={[
              styles.backBtn,
              {
                borderColor: palette.secondaryBtnBorder,
                backgroundColor: palette.secondaryBtnBg
              }
            ]}
          >
            <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 12.5, color: palette.secondaryBtnText }}>
              ← Folio
            </Text>
          </Pressable>

          <View style={{ flex: 1, minWidth: 0, marginHorizontal: 8 }}>
            <Text numberOfLines={1} style={[styles.metaLabel, { color: palette.inkMuted }]}>
              {puzzle.pack === "daily"
                ? puzzle.subtitle.toUpperCase()
                : `STUDY #${String(puzzle.number).padStart(3, "0")} · ${puzzle.size}×${puzzle.size}`}
            </Text>
            <Text numberOfLines={1} style={[styles.title, { color: palette.ink }]}>
              {session.completed ? puzzle.title : "Mystery Ink Study"}
            </Text>
          </View>

          <Pressable
            onPress={() => {
              playSfx("tap", profile.soundEnabled);
              onOpenTutorial();
            }}
            accessibilityLabel="How to Play"
            style={[
              styles.soundBtn,
              {
                backgroundColor: palette.surfaceElevated,
                borderColor: palette.border
              }
            ]}
          >
            <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 13.5, color: palette.ink }}>?</Text>
          </Pressable>

          <Pressable
            onPress={onToggleSound}
            accessibilityLabel="Toggle Sound Effects"
            style={[
              styles.soundBtn,
              {
                backgroundColor: palette.surfaceElevated,
                borderColor: profile.soundEnabled ? palette.fillCell : palette.border
              }
            ]}
          >
            <SoundIcon
              enabled={profile.soundEnabled}
              color={profile.soundEnabled ? palette.fillCell : palette.inkMuted}
              size={16}
            />
          </Pressable>

          <View style={{ alignItems: "flex-end", marginLeft: 4 }}>
            <Text style={[styles.monoStat, { color: palette.ink }]}>
              {formatDuration(session.elapsedSec)}
            </Text>
            <Text
              style={[
                styles.monoSub,
                { color: heartsLeft !== null ? palette.crossMark : palette.accentGold }
              ]}
            >
              {heartsLeft !== null
                ? `${"♥".repeat(heartsLeft)}${"♡".repeat(Math.max(0, 3 - heartsLeft))}`
                : "PURE"}
            </Text>
          </View>
        </View>

        {/* Smooth Ink Progress Strip */}
        <View style={[styles.progressStrip, { backgroundColor: palette.surfaceMuted }]}>
          <View
            style={[
              styles.progressFill,
              { width: `${progressPct}%`, backgroundColor: palette.fillCell }
            ]}
          />
        </View>

        {/* Main Playable Area (Scrollable safety on ultra-short viewports, fits cleanly in 1 view) */}
        <ScrollView
          contentContainerStyle={styles.scrollBody}
          showsVerticalScrollIndicator={false}
          bounces={false}
        >
          <View style={styles.boardCenterWrap}>
            <NonogramBoard
              puzzle={puzzle}
              board={session.board}
              tool={tool}
              palette={palette}
              activeHint={activeHint}
              revealed={session.completed}
              hudStyle={profile.retention.customize.equippedHudId}
              onCellInteract={handleCellInteract}
            />
          </View>

          {/* Deductive Hint Explanation Banner */}
          {activeHint && !session.completed && (
            <View
              style={[
                styles.hintCard,
                {
                  backgroundColor: palette.surfaceElevated,
                  borderColor: palette.crossMark
                }
              ]}
            >
              <View style={{ flex: 1, minWidth: 0 }}>
                <Text style={[styles.hintTag, { color: palette.crossMark }]}>LOGICAL DEDUCTION</Text>
                <Text style={[styles.hintBody, { color: palette.ink }]}>{activeHint.explanation}</Text>
              </View>
              <Pressable
                onPress={handleApplyHintCell}
                style={[styles.applyHintBtn, { backgroundColor: palette.fillCell }]}
              >
                <Text style={{ color: palette.onPrimary, fontFamily: TYPOGRAPHY.sansBold, fontSize: 12.5 }}>
                  Apply
                </Text>
              </Pressable>
            </View>
          )}

          {/* Ergonomic Tactile Kyoto Drafting Thumb-Dock */}
          <View
            style={[
              styles.dockTray,
              {
                backgroundColor: palette.surfaceElevated,
                borderColor: palette.border
              }
            ]}
          >
            <Pressable
              onPress={() => {
                playSfx("tap", profile.soundEnabled);
                setTool(1);
              }}
              style={[
                styles.toolBtn,
                {
                  borderColor: tool === 1 ? palette.fillCellDeep : palette.border,
                  backgroundColor: tool === 1 ? palette.fillCell : palette.surface
                }
              ]}
            >
              <InkTileIcon color={tool === 1 ? palette.onPrimary : palette.fillCell} size={15} />
              <Text
                style={[
                  styles.toolBtnText,
                  { color: tool === 1 ? palette.onPrimary : palette.ink }
                ]}
              >
                Ink
              </Text>
            </Pressable>

            <Pressable
              onPress={() => {
                playSfx("tap", profile.soundEnabled);
                setTool(2);
              }}
              style={[
                styles.toolBtn,
                {
                  borderColor: tool === 2 ? palette.crossMark : palette.border,
                  backgroundColor: tool === 2 ? palette.crossMark : palette.surface
                }
              ]}
            >
              <CrossToolIcon color={tool === 2 ? palette.onCross : palette.crossMark} size={15} />
              <Text
                style={[
                  styles.toolBtnText,
                  { color: tool === 2 ? palette.onCross : palette.ink }
                ]}
              >
                Cross
              </Text>
            </Pressable>

            <Pressable
              onPress={handleUndo}
              disabled={session.undoStack.length === 0}
              style={[
                styles.iconToolBtn,
                {
                  borderColor: palette.border,
                  backgroundColor: palette.surface,
                  opacity: session.undoStack.length === 0 ? 0.42 : 1
                }
              ]}
            >
              <UndoIcon color={palette.ink} size={16} />
              <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 9.5, color: palette.inkMuted, marginTop: 2 }}>
                Undo
              </Text>
            </Pressable>

            <Pressable
              onPress={handleUseSmartHint}
              style={[
                styles.iconToolBtn,
                {
                  borderColor: palette.accentGold,
                  backgroundColor: palette.surfaceMuted
                }
              ]}
            >
              <View style={{ flexDirection: "row", alignItems: "center", gap: 3 }}>
                <SparkleIcon color={palette.accentGold} size={13} />
                <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 12.5, color: palette.ink }}>
                  {profile.hintsBalance}
                </Text>
              </View>
              <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 9.5, color: palette.inkMuted, marginTop: 1 }}>
                Hint
              </Text>
            </Pressable>
          </View>
        </ScrollView>

        <SafeAdBanner palette={palette} />
      </View>

      {/* Victory Celebration Modal */}
      <Modal visible={session.completed} transparent animationType="fade">
        <View style={styles.modalBackdrop}>
          <View style={[styles.modalCard, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}>
            <View style={{ flexDirection: "row", alignItems: "center", gap: 8 }}>
              <HankoSeal palette={palette} size={28} glyph="印" />
              <Text style={[styles.modalEyebrow, { color: palette.success }]}>ARTWORK REVEALED</Text>
            </View>
            <Text style={[styles.modalTitle, { color: palette.ink }]}>{puzzle.title}</Text>
            <Text style={[styles.modalSub, { color: palette.inkMuted }]}>{puzzle.subtitle}</Text>

            <View
              style={{
                marginVertical: 16,
                padding: 10,
                borderRadius: 14,
                borderWidth: 1.5,
                borderColor: palette.border,
                backgroundColor: palette.surfaceMuted
              }}
            >
              <PixelArtworkPreview
                solution={puzzle.solution}
                color={puzzle.revealColor}
                emptyColor={palette.surface}
                sizePx={136}
              />
            </View>

            <View style={[styles.statRow, { borderColor: palette.border }]}>
              <View style={styles.statBox}>
                <Text style={[styles.statLabel, { color: palette.inkMuted }]}>TIME</Text>
                <Text style={[styles.statVal, { color: palette.ink }]}>{formatDuration(session.elapsedSec)}</Text>
              </View>
              <View style={styles.statBox}>
                <Text style={[styles.statLabel, { color: palette.inkMuted }]}>MISTAKES</Text>
                <Text style={[styles.statVal, { color: palette.ink }]}>{session.mistakes}</Text>
              </View>
              <View style={styles.statBox}>
                <Text style={[styles.statLabel, { color: palette.inkMuted }]}>GRID</Text>
                <Text style={[styles.statVal, { color: palette.ink }]}>{puzzle.size}×{puzzle.size}</Text>
              </View>
            </View>

            <Pressable
              onPress={handleNextAfterVictory}
              style={[styles.primaryModalBtn, { backgroundColor: palette.fillCell }]}
            >
              <Text style={[styles.primaryModalBtnText, { color: palette.onPrimary }]}>
                {onNextPuzzle ? "Next Puzzle →" : "Back to Folio"}
              </Text>
            </Pressable>
            <Pressable
              onPress={() => {
                playSfx("tap", profile.soundEnabled);
                onBack();
              }}
              style={{ paddingVertical: 11 }}
            >
              <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, color: palette.inkMuted }}>Return to Folio</Text>
            </Pressable>
          </View>
        </View>
      </Modal>

      {/* Out of Hearts Modal (Assisted Mode) */}
      <Modal visible={session.failed} transparent animationType="fade">
        <View style={styles.modalBackdrop}>
          <View style={[styles.modalCard, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}>
            <Text style={[styles.modalEyebrow, { color: palette.crossMark }]}>OUT OF HEARTS</Text>
            <Text style={[styles.modalTitle, { color: palette.ink }]}>Keep Your Progress?</Text>
            <Text style={[styles.modalSub, { color: palette.inkMuted, textAlign: "center", marginBottom: 16 }]}>
              Restore +2 hearts with an optional short video, or restart this board cleanly.
            </Text>
            <Pressable
              onPress={handleReviveWithAd}
              style={[styles.primaryModalBtn, { backgroundColor: palette.fillCell }]}
            >
              <Text style={[styles.primaryModalBtnText, { color: palette.onPrimary }]}>
                ▶ Watch 1 Video → +2 Hearts
              </Text>
            </Pressable>
            <Pressable
              onPress={() => {
                playSfx("undo", profile.soundEnabled);
                setSession(createGameSession(puzzle, profile.assistMode));
              }}
              style={{ paddingVertical: 12 }}
            >
              <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, color: palette.inkMuted }}>Restart Board</Text>
            </Pressable>
          </View>
        </View>
      </Modal>

      {/* Rewarded Hints Modal (Fixed Contrast!) */}
      <Modal visible={showHintModal} transparent animationType="fade">
        <View style={styles.modalBackdrop}>
          <View style={[styles.modalCard, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}>
            <Text style={[styles.modalEyebrow, { color: palette.accentGold }]}>SMART LOGIC HINTS</Text>
            <Text style={[styles.modalTitle, { color: palette.ink }]}>Out of Hints</Text>
            <Text style={[styles.modalSub, { color: palette.inkMuted, textAlign: "center", marginBottom: 16 }]}>
              Every hint teaches the exact row/column overlap deduction so you sharpen your logic.
            </Text>
            {rewardStatusMsg && (
              <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, color: palette.success, marginBottom: 12, textAlign: "center" }}>
                {rewardStatusMsg}
              </Text>
            )}
            <Pressable
              onPress={handleRewardedHints}
              style={[styles.primaryModalBtn, { backgroundColor: palette.fillCell }]}
            >
              <Text style={[styles.primaryModalBtnText, { color: palette.onPrimary }]}>
                ▶ Watch 1 Short Ad → +3 Hints
              </Text>
            </Pressable>
            <Pressable
              onPress={() => {
                playSfx("tap", profile.soundEnabled);
                setShowHintModal(false);
              }}
              style={{ paddingVertical: 12 }}
            >
              <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, color: palette.inkMuted }}>Not Now</Text>
            </Pressable>
          </View>
        </View>
      </Modal>
    </View>
  );
};

const styles = StyleSheet.create({
  root: { flex: 1 },
  shell: { flex: 1, width: "100%", maxWidth: 480, alignSelf: "center" },
  header: {
    flexDirection: "row",
    alignItems: "center",
    paddingHorizontal: 12,
    paddingVertical: 10,
    borderBottomWidth: 1.5,
    gap: 6
  },
  backBtn: {
    borderWidth: 1.2,
    borderRadius: 9,
    paddingHorizontal: 10,
    paddingVertical: 7
  },
  soundBtn: {
    width: 34,
    height: 34,
    borderWidth: 1.4,
    borderRadius: 9,
    alignItems: "center",
    justifyContent: "center"
  },
  metaLabel: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 9.5,
    letterSpacing: 0.9
  },
  title: {
    fontFamily: TYPOGRAPHY.display,
    fontSize: 17.5,
    lineHeight: 22
  },
  monoStat: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 12.5
  },
  monoSub: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 12,
    letterSpacing: 1
  },
  progressStrip: {
    width: "100%",
    height: 4,
    overflow: "hidden"
  },
  progressFill: {
    height: "100%"
  },
  scrollBody: {
    flexGrow: 1,
    justifyContent: "space-between",
    paddingHorizontal: 12,
    paddingTop: 12,
    paddingBottom: 6
  },
  boardCenterWrap: {
    alignItems: "center",
    justifyContent: "center",
    flexGrow: 1
  },
  hintCard: {
    marginTop: 10,
    borderWidth: 1.6,
    borderRadius: 12,
    padding: 12,
    flexDirection: "row",
    alignItems: "center",
    gap: 10
  },
  hintTag: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 10,
    letterSpacing: 0.8
  },
  hintBody: {
    fontFamily: TYPOGRAPHY.sansMedium,
    fontSize: 12.5,
    marginTop: 2,
    lineHeight: 17.5
  },
  applyHintBtn: {
    paddingHorizontal: 13,
    paddingVertical: 9,
    borderRadius: 9
  },
  dockTray: {
    flexDirection: "row",
    gap: 8,
    marginTop: 12,
    padding: 8,
    borderWidth: 1.4,
    borderRadius: 15
  },
  toolBtn: {
    flex: 2,
    flexDirection: "row",
    gap: 7,
    borderWidth: 1.6,
    borderRadius: 11,
    paddingVertical: 12,
    alignItems: "center",
    justifyContent: "center"
  },
  toolBtnText: {
    fontFamily: TYPOGRAPHY.sansBold,
    fontSize: 14
  },
  iconToolBtn: {
    flex: 1.15,
    borderWidth: 1.3,
    borderRadius: 11,
    paddingVertical: 7,
    alignItems: "center",
    justifyContent: "center"
  },
  modalBackdrop: {
    flex: 1,
    backgroundColor: "rgba(9, 13, 22, 0.72)",
    alignItems: "center",
    justifyContent: "center",
    padding: 20
  },
  modalCard: {
    width: "100%",
    maxWidth: 360,
    borderWidth: 2,
    borderRadius: 18,
    padding: 22,
    alignItems: "center"
  },
  modalEyebrow: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 11,
    letterSpacing: 1.2
  },
  modalTitle: {
    fontFamily: TYPOGRAPHY.display,
    fontSize: 24,
    marginTop: 6,
    textAlign: "center"
  },
  modalSub: {
    fontFamily: TYPOGRAPHY.sans,
    fontSize: 13.5,
    marginTop: 3
  },
  statRow: {
    flexDirection: "row",
    width: "100%",
    borderTopWidth: 1,
    borderBottomWidth: 1,
    paddingVertical: 10,
    marginBottom: 16
  },
  statBox: { flex: 1, alignItems: "center" },
  statLabel: { fontFamily: TYPOGRAPHY.mono, fontSize: 10 },
  statVal: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 15, marginTop: 2 },
  primaryModalBtn: {
    width: "100%",
    paddingVertical: 13,
    borderRadius: 11,
    alignItems: "center"
  },
  primaryModalBtnText: {
    fontFamily: TYPOGRAPHY.sansBold,
    fontSize: 15
  }
});
