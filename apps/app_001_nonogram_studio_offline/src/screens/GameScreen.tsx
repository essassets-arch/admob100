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
import { NonogramBoard } from "../components/NonogramBoard";
import { PixelArtworkPreview } from "../components/PixelArtworkPreview";
import {
  applyCellTap,
  applyUndo,
  countInkProgress,
  createGameSession,
  formatDuration
} from "../engine/gameState";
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

  const handleCellInteract = (row: number, col: number, forcedValue?: CellState) => {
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

    setSession(res.session);
    if (activeHint && activeHint.row === row && activeHint.col === col) {
      setActiveHint(null);
    }

    if (res.outcome === "completed") {
      triggerHaptic(profile.hapticsEnabled, "success");
      onPuzzleSolved(puzzle, res.session.elapsedSec, res.session.mistakes);
    } else if (res.outcome === "mistake" || res.outcome === "failed") {
      triggerHaptic(profile.hapticsEnabled, "error");
    } else if (res.lineCompleted) {
      triggerHaptic(profile.hapticsEnabled, "success");
    } else {
      triggerHaptic(profile.hapticsEnabled, "light");
    }
  };

  const handleUseSmartHint = () => {
    if (session.completed || session.failed) return;
    if (profile.hintsBalance <= 0) {
      setShowHintModal(true);
      return;
    }
    const hint = findSmartDeductiveHint(session.board, puzzle.solution, puzzle.rowClues, puzzle.colClues);
    if (!hint) return;
    setActiveHint(hint);
    onUpdateProfile((prev) => ({ ...prev, hintsBalance: Math.max(0, prev.hintsBalance - 1) }));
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
      triggerHaptic(profile.hapticsEnabled, "success");
      onPuzzleSolved(puzzle, res.session.elapsedSec, res.session.mistakes);
    }
  };

  const handleRewardedHints = async () => {
    setRewardStatusMsg("Loading optional rewarded video…");
    const status = await showRewardedHintAd();
    if (status === "rewarded") {
      onUpdateProfile((prev) => ({ ...prev, hintsBalance: prev.hintsBalance + 3 }));
      setRewardStatusMsg("Thank you! +3 Smart Logic Hints added.");
      setTimeout(() => {
        setShowHintModal(false);
        setRewardStatusMsg(null);
      }, 900);
    } else if (status === "offline_fallback") {
      // Friendly offline goodwill: grant 1 offline courtesy hint so Airplane Mode users are never stuck
      onUpdateProfile((prev) => ({ ...prev, hintsBalance: prev.hintsBalance + 1 }));
      setRewardStatusMsg("Offline mode detected — granted +1 courtesy hint!");
      setTimeout(() => {
        setShowHintModal(false);
        setRewardStatusMsg(null);
      }, 1100);
    } else {
      setRewardStatusMsg("Video dismissed before completion.");
    }
  };

  const handleReviveWithAd = async () => {
    const status = await showRewardedHintAd();
    if (status === "rewarded" || status === "offline_fallback") {
      setSession((prev) => ({
        ...prev,
        failed: false,
        mistakes: Math.max(0, (prev.maxMistakes ?? 3) - 2)
      }));
    }
  };

  const handleNextAfterVictory = async () => {
    await tryShowPostWinInterstitial();
    if (onNextPuzzle) onNextPuzzle();
    else onBack();
  };

  const heartsLeft = session.maxMistakes !== null ? Math.max(0, session.maxMistakes - session.mistakes) : null;

  return (
    <View style={[styles.container, { backgroundColor: palette.canvas }]}>
      {/* Kyoto Magazine Header */}
      <View style={[styles.header, { borderBottomColor: palette.borderStrong }]}>
        <Pressable onPress={onBack} style={[styles.backBtn, { borderColor: palette.border, backgroundColor: palette.surface }]}>
          <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13, color: palette.ink }}>← Folio</Text>
        </Pressable>

        <View style={{ flex: 1, marginHorizontal: 10 }}>
          <Text style={[styles.metaLabel, { color: palette.inkMuted }]}>
            {puzzle.pack === "daily" ? puzzle.subtitle.toUpperCase() : `NO. ${String(puzzle.number).padStart(3, "0")} · ${puzzle.size}×${puzzle.size}`}
          </Text>
          <Text numberOfLines={1} style={[styles.title, { color: palette.ink }]}>
            {session.completed ? puzzle.title : "Mystery Ink Study"}
          </Text>
        </View>

        <View style={{ alignItems: "flex-end" }}>
          <Text style={[styles.monoStat, { color: palette.fillCell }]}>
            {progress.filledCorrect}/{progress.totalInk} INK
          </Text>
          <Text style={[styles.monoSub, { color: palette.inkMuted }]}>
            {formatDuration(session.elapsedSec)} {heartsLeft !== null ? `· ${"♥".repeat(heartsLeft)}${"♡".repeat(Math.max(0, 3 - heartsLeft))}` : "· PURE"}
          </Text>
        </View>
      </View>

      {/* Main Playable Area */}
      <ScrollView
        contentContainerStyle={styles.scrollBody}
        showsVerticalScrollIndicator={false}
        scrollEnabled={false}
      >
        <NonogramBoard
          puzzle={puzzle}
          board={session.board}
          tool={tool}
          palette={palette}
          activeHint={activeHint}
          revealed={session.completed}
          onCellInteract={handleCellInteract}
        />

        {/* Deductive Hint Explanation Banner */}
        {activeHint && !session.completed && (
          <View style={[styles.hintCard, { backgroundColor: palette.surface, borderColor: palette.crossMark }]}>
            <View style={{ flex: 1 }}>
              <Text style={[styles.hintTag, { color: palette.crossMark }]}>LOGICAL DEDUCTION</Text>
              <Text style={[styles.hintBody, { color: palette.ink }]}>{activeHint.explanation}</Text>
            </View>
            <Pressable
              onPress={handleApplyHintCell}
              style={[styles.applyHintBtn, { backgroundColor: palette.fillCell }]}
            >
              <Text style={{ color: "#FFFFFF", fontFamily: TYPOGRAPHY.sansBold, fontSize: 12 }}>Apply</Text>
            </Pressable>
          </View>
        )}

        {/* Ergonomic Floating Kyoto Thumb-Dock (Strictly ≥18px above AdMob Banner!) */}
        <View style={styles.thumbDock}>
          <Pressable
            onPress={() => setTool(1)}
            style={[
              styles.toolBtn,
              {
                borderColor: palette.borderStrong,
                backgroundColor: tool === 1 ? palette.fillCell : palette.surface
              }
            ]}
          >
            <Text style={[styles.toolBtnText, { color: tool === 1 ? "#FFFFFF" : palette.ink }]}>
              ■ Ink Fill
            </Text>
          </Pressable>

          <Pressable
            onPress={() => setTool(2)}
            style={[
              styles.toolBtn,
              {
                borderColor: palette.borderStrong,
                backgroundColor: tool === 2 ? palette.crossMark : palette.surface
              }
            ]}
          >
            <Text style={[styles.toolBtnText, { color: tool === 2 ? "#FFFFFF" : palette.ink }]}>
              × Mark Out
            </Text>
          </Pressable>

          <Pressable
            onPress={() => setSession((prev) => applyUndo(prev))}
            disabled={session.undoStack.length === 0}
            style={[
              styles.iconToolBtn,
              {
                borderColor: palette.border,
                backgroundColor: palette.surface,
                opacity: session.undoStack.length === 0 ? 0.45 : 1
              }
            ]}
          >
            <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13, color: palette.ink }}>↶</Text>
            <Text style={{ fontFamily: TYPOGRAPHY.mono, fontSize: 10, color: palette.inkMuted }}>Undo</Text>
          </Pressable>

          <Pressable
            onPress={handleUseSmartHint}
            style={[
              styles.iconToolBtn,
              {
                borderColor: palette.borderStrong,
                backgroundColor: palette.surfaceMuted
              }
            ]}
          >
            <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 13, color: palette.fillCell }}>
              ✦ {profile.hintsBalance}
            </Text>
            <Text style={{ fontFamily: TYPOGRAPHY.mono, fontSize: 10, color: palette.inkMuted }}>Hint</Text>
          </Pressable>
        </View>
      </ScrollView>

      {/* Safe AdMob Adaptive Banner (16dp+ separated from thumb dock) */}
      <SafeAdBanner palette={palette} />

      {/* Victory Celebration Modal */}
      <Modal visible={session.completed} transparent animationType="fade">
        <View style={styles.modalBackdrop}>
          <View style={[styles.modalCard, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}>
            <Text style={[styles.modalEyebrow, { color: palette.success }]}>ARTWORK REVEALED</Text>
            <Text style={[styles.modalTitle, { color: palette.ink }]}>{puzzle.title}</Text>
            <Text style={[styles.modalSub, { color: palette.inkMuted }]}>{puzzle.subtitle}</Text>

            <View style={{ marginVertical: 18 }}>
              <PixelArtworkPreview
                solution={puzzle.solution}
                color={puzzle.revealColor}
                emptyColor={palette.surfaceMuted}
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
              <Text style={styles.primaryModalBtnText}>
                {onNextPuzzle ? "Next Puzzle →" : "Back to Folio"}
              </Text>
            </Pressable>
            <Pressable onPress={onBack} style={{ paddingVertical: 10 }}>
              <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, color: palette.inkMuted }}>Return to Pack</Text>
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
              <Text style={styles.primaryModalBtnText}>▶ Watch 1 Video → +2 Hearts</Text>
            </Pressable>
            <Pressable
              onPress={() => setSession(createGameSession(puzzle, profile.assistMode))}
              style={{ paddingVertical: 12 }}
            >
              <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, color: palette.inkMuted }}>Restart Board</Text>
            </Pressable>
          </View>
        </View>
      </Modal>

      {/* Rewarded Hints Modal */}
      <Modal visible={showHintModal} transparent animationType="fade">
        <View style={styles.modalBackdrop}>
          <View style={[styles.modalCard, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}>
            <Text style={[styles.modalEyebrow, { color: palette.fillCell }]}>SMART LOGIC HINTS</Text>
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
              style={[styles.primaryModalBtn, { backgroundColor: palette.ink }]}
            >
              <Text style={styles.primaryModalBtnText}>▶ Watch 1 Short Ad → +3 Hints</Text>
            </Pressable>
            <Pressable onPress={() => setShowHintModal(false)} style={{ paddingVertical: 12 }}>
              <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, color: palette.inkMuted }}>Not Now</Text>
            </Pressable>
          </View>
        </View>
      </Modal>
    </View>
  );
};

const styles = StyleSheet.create({
  container: { flex: 1 },
  header: {
    flexDirection: "row",
    alignItems: "center",
    paddingHorizontal: 14,
    paddingVertical: 10,
    borderBottomWidth: 1.5
  },
  backBtn: {
    borderWidth: 1,
    borderRadius: 8,
    paddingHorizontal: 10,
    paddingVertical: 6
  },
  metaLabel: {
    fontFamily: TYPOGRAPHY.mono,
    fontSize: 10,
    letterSpacing: 1
  },
  title: {
    fontFamily: TYPOGRAPHY.display,
    fontSize: 18
  },
  monoStat: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 12
  },
  monoSub: {
    fontFamily: TYPOGRAPHY.mono,
    fontSize: 11
  },
  scrollBody: {
    flexGrow: 1,
    justifyContent: "space-between",
    paddingHorizontal: 14,
    paddingTop: 14,
    paddingBottom: 6
  },
  hintCard: {
    marginTop: 12,
    borderWidth: 1.5,
    borderRadius: 10,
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
    lineHeight: 18
  },
  applyHintBtn: {
    paddingHorizontal: 12,
    paddingVertical: 8,
    borderRadius: 8
  },
  thumbDock: {
    flexDirection: "row",
    gap: 8,
    marginTop: 14
  },
  toolBtn: {
    flex: 2,
    borderWidth: 1.5,
    borderRadius: 11,
    paddingVertical: 13,
    alignItems: "center",
    justifyContent: "center"
  },
  toolBtnText: {
    fontFamily: TYPOGRAPHY.sansBold,
    fontSize: 14
  },
  iconToolBtn: {
    flex: 1,
    borderWidth: 1.2,
    borderRadius: 11,
    paddingVertical: 8,
    alignItems: "center",
    justifyContent: "center"
  },
  modalBackdrop: {
    flex: 1,
    backgroundColor: "rgba(15, 23, 42, 0.62)",
    alignItems: "center",
    justifyContent: "center",
    padding: 24
  },
  modalCard: {
    width: "100%",
    maxWidth: 360,
    borderWidth: 2,
    borderRadius: 16,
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
    marginTop: 4
  },
  modalSub: {
    fontFamily: TYPOGRAPHY.sans,
    fontSize: 13.5,
    marginTop: 2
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
    color: "#FFFFFF",
    fontFamily: TYPOGRAPHY.sansBold,
    fontSize: 15
  }
});
