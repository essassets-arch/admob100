import React, { useMemo, useState } from "react";
import { Modal, Pressable, StyleSheet, Text, View } from "react-native";
import { playSfx } from "../audio/soundEngine";
import { CrossToolIcon, HankoSeal, InkTileIcon, SparkleIcon } from "./KyotoIcons";
import { TYPOGRAPHY, type KyotoPalette } from "../theme";

interface Props {
  visible: boolean;
  palette: KyotoPalette;
  soundEnabled: boolean;
  alreadyCompleted: boolean;
  onFinish: (grantStarterBonus: boolean) => void;
  onClose: () => void;
}

// Mini 3x3 Kyoto Torii-Gate / Cup interactive tutorial pattern:
// Row 0: [1, 1, 1] -> clue "3"
// Row 1: [1, 0, 1] -> clue "1  1"
// Row 2: [0, 1, 0] -> clue "1"
// Col 0: "2", Col 1: "1 1", Col 2: "2"
const TUTORIAL_ROW_CLUES = [[3], [1, 1], [1]];
const TUTORIAL_COL_CLUES = [[2], [1, 1], [2]];

type TutCell = 0 | 1 | 2;

export const InteractiveTutorialModal: React.FC<Props> = ({
  visible,
  palette,
  soundEnabled,
  alreadyCompleted,
  onFinish,
  onClose
}) => {
  const [step, setStep] = useState<1 | 2 | 3 | 4>(1);
  const [tool, setTool] = useState<1 | 2>(1);
  const [grid, setGrid] = useState<TutCell[][]>([
    [0, 0, 0],
    [0, 0, 0],
    [0, 0, 0]
  ]);
  const [feedback, setFeedback] = useState<string | null>(null);

  const resetTutorial = () => {
    setStep(1);
    setTool(1);
    setGrid([
      [0, 0, 0],
      [0, 0, 0],
      [0, 0, 0]
    ]);
    setFeedback(null);
  };

  const targetCoords = useMemo(() => {
    if (step === 1) return new Set(["0,0", "0,1", "0,2"]);
    if (step === 2) return new Set(["1,0", "1,2"]);
    if (step === 3) return new Set(["1,1"]);
    return new Set<string>();
  }, [step]);

  const handleTapCell = (r: number, c: number) => {
    const key = `${r},${c}`;
    if (step === 4) return;

    if (step === 1) {
      if (r !== 0) {
        playSfx("mistake", soundEnabled);
        setFeedback("Tap the 3 glowing cells in Row 1 (clue says 3)!");
        return;
      }
      if (grid[r][c] === 1) return;
      const next = grid.map((row) => [...row]) as TutCell[][];
      next[r][c] = 1;
      setGrid(next);
      setFeedback(null);
      const row0Done = next[0].every((v) => v === 1);
      if (row0Done) {
        playSfx("line_complete", soundEnabled);
        setStep(2);
      } else {
        playSfx("fill", soundEnabled, next[0].filter((v) => v === 1).length - 1);
      }
      return;
    }

    if (step === 2) {
      if (!targetCoords.has(key)) {
        playSfx("mistake", soundEnabled);
        setFeedback("Clue '1  1' needs a blank space in the middle — tap the left & right glowing cells!");
        return;
      }
      if (grid[r][c] === 1) return;
      const next = grid.map((row) => [...row]) as TutCell[][];
      next[r][c] = 1;
      setGrid(next);
      setFeedback(null);
      if (next[1][0] === 1 && next[1][2] === 1) {
        playSfx("line_complete", soundEnabled);
        setStep(3);
      } else {
        playSfx("fill", soundEnabled);
      }
      return;
    }

    if (step === 3) {
      if (tool !== 2) {
        playSfx("mistake", soundEnabled);
        setFeedback("First tap the red '× Cross' button below to switch tools!");
        return;
      }
      if (key !== "1,1") {
        playSfx("mistake", soundEnabled);
        setFeedback("Mark the empty glowing center cell with ×!");
        return;
      }
      const next = grid.map((row) => [...row]) as TutCell[][];
      next[1][1] = 2;
      next[2][0] = 2;
      next[2][1] = 1;
      next[2][2] = 2;
      setGrid(next);
      setFeedback(null);
      playSfx("victory", soundEnabled);
      setStep(4);
    }
  };

  const stepMeta = {
    1: {
      tag: "STEP 1 OF 3 · READ THE CLUE",
      title: "Numbers = Connected Ink Blocks",
      desc: "Row 1 says 3 — so all 3 cells in Row 1 are filled ink. Tap the 3 glowing squares!"
    },
    2: {
      tag: "STEP 2 OF 3 · SPLIT NUMBERS",
      title: "Two Numbers Leave a Gap",
      desc: "Row 2 says 1  1 — two single ink blocks with at least 1 empty gap between them. Tap the left & right cells!"
    },
    3: {
      tag: "STEP 3 OF 3 · MARK EMPTY CELLS",
      title: "Use × Cross to Rule Out Blanks",
      desc: "Switch to × Cross below and tap the empty center square. Crossing blanks makes big puzzles effortless!"
    },
    4: {
      tag: "TRAINING COMPLETE!",
      title: "Mini Kyoto Trophy Revealed",
      desc: "You just learned 100% of Nonogram! Every puzzle in this studio is mathematically guaranteed zero-guess."
    }
  }[step];

  return (
    <Modal visible={visible} transparent animationType="fade">
      <View style={styles.backdrop}>
        <View
          style={[
            styles.card,
            {
              backgroundColor: palette.surface,
              borderColor: palette.borderStrong
            }
          ]}
        >
          {/* Top Bar */}
          <View style={styles.topRow}>
            <View style={{ flexDirection: "row", alignItems: "center", gap: 6 }}>
              <HankoSeal palette={palette} size={24} glyph="教" />
              <Text style={[styles.stepTag, { color: step === 4 ? palette.success : palette.fillCell }]}>
                {stepMeta.tag}
              </Text>
            </View>
            {step < 4 && (
              <Pressable
                onPress={() => {
                  playSfx("tap", soundEnabled);
                  resetTutorial();
                  onClose();
                }}
              >
                <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, fontSize: 12, color: palette.inkMuted }}>
                  Skip
                </Text>
              </Pressable>
            )}
          </View>

          {/* Progress Dots */}
          <View style={styles.progressDots}>
            {[1, 2, 3].map((n) => (
              <View
                key={n}
                style={[
                  styles.dotBar,
                  {
                    backgroundColor:
                      step > n
                        ? palette.success
                        : step === n
                          ? palette.fillCell
                          : palette.surfaceMuted
                  }
                ]}
              />
            ))}
          </View>

          <Text style={[styles.title, { color: palette.ink }]}>{stepMeta.title}</Text>
          <Text style={[styles.desc, { color: palette.inkMuted }]}>{stepMeta.desc}</Text>

          {/* Playable 3x3 Mini Kyoto Board */}
          <View
            style={[
              styles.miniBoard,
              { backgroundColor: palette.canvas, borderColor: palette.borderStrong }
            ]}
          >
            {/* Column Clues */}
            <View style={{ flexDirection: "row" }}>
              <View style={{ width: 52, height: 42, alignItems: "center", justifyContent: "center" }}>
                <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 10, color: palette.inkMuted }}>3×3</Text>
              </View>
              {TUTORIAL_COL_CLUES.map((clues, c) => (
                <View key={c} style={styles.colClueCell}>
                  {clues.map((num, idx) => (
                    <Text key={idx} style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 12, color: palette.ink, lineHeight: 14 }}>
                      {num}
                    </Text>
                  ))}
                </View>
              ))}
            </View>

            {/* Rows */}
            {[0, 1, 2].map((r) => (
              <View key={r} style={{ flexDirection: "row", alignItems: "center" }}>
                <View style={styles.rowClueCell}>
                  {TUTORIAL_ROW_CLUES[r].map((num, idx) => (
                    <Text
                      key={idx}
                      style={{
                        fontFamily: TYPOGRAPHY.monoBold,
                        fontSize: 13,
                        color:
                          (step === 1 && r === 0) || (step === 2 && r === 1)
                            ? palette.fillCell
                            : palette.ink
                      }}
                    >
                      {num}
                    </Text>
                  ))}
                </View>

                {[0, 1, 2].map((c) => {
                  const val = grid[r][c];
                  const isTarget = targetCoords.has(`${r},${c}`) && val === 0;
                  const revealedColor = step === 4 && val === 1 ? palette.accentGold : palette.fillCell;
                  return (
                    <Pressable
                      key={c}
                      onPress={() => handleTapCell(r, c)}
                      style={[
                        styles.gridCell,
                        {
                          backgroundColor: isTarget ? palette.warningBg : palette.surface,
                          borderColor: isTarget ? palette.crossMark : palette.borderStrong,
                          borderWidth: isTarget ? 2.2 : 1
                        }
                      ]}
                    >
                      {val === 1 && (
                        <View
                          style={{
                            width: "84%",
                            height: "84%",
                            borderRadius: 5,
                            backgroundColor: revealedColor,
                            borderTopWidth: 2,
                            borderLeftWidth: 2,
                            borderTopColor: "rgba(255,255,255,0.35)",
                            borderLeftColor: "rgba(255,255,255,0.35)"
                          }}
                        />
                      )}
                      {val === 2 && <CrossToolIcon color={palette.crossMark} size={22} />}
                      {isTarget && (
                        <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 10, color: palette.crossMark }}>
                          TAP
                        </Text>
                      )}
                    </Pressable>
                  );
                })}
              </View>
            ))}
          </View>

          {feedback && (
            <Text style={[styles.feedbackText, { color: palette.crossMark }]}>{feedback}</Text>
          )}

          {/* Tool Selector during Step 3 */}
          {step < 4 ? (
            <View style={styles.toolRow}>
              <Pressable
                onPress={() => {
                  playSfx("tap", soundEnabled);
                  setTool(1);
                }}
                style={[
                  styles.toolBtn,
                  {
                    backgroundColor: tool === 1 ? palette.fillCell : palette.surfaceMuted,
                    borderColor: tool === 1 ? palette.fillCellDeep : palette.border
                  }
                ]}
              >
                <InkTileIcon color={tool === 1 ? palette.onPrimary : palette.fillCell} size={14} />
                <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13, color: tool === 1 ? palette.onPrimary : palette.ink }}>
                  Ink Fill
                </Text>
              </Pressable>

              <Pressable
                onPress={() => {
                  playSfx("tap", soundEnabled);
                  setTool(2);
                  setFeedback(null);
                }}
                style={[
                  styles.toolBtn,
                  {
                    backgroundColor: tool === 2 ? palette.crossMark : palette.surfaceMuted,
                    borderColor: step === 3 && tool !== 2 ? palette.crossMark : palette.border,
                    borderWidth: step === 3 && tool !== 2 ? 2.5 : 1.5
                  }
                ]}
              >
                <CrossToolIcon color={tool === 2 ? palette.onCross : palette.crossMark} size={14} />
                <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13, color: tool === 2 ? palette.onCross : palette.ink }}>
                  × Cross {step === 3 && tool !== 2 ? "← TAP!" : ""}
                </Text>
              </Pressable>
            </View>
          ) : (
            <Pressable
              onPress={() => {
                playSfx("line_complete", soundEnabled);
                const shouldBonus = !alreadyCompleted;
                resetTutorial();
                onFinish(shouldBonus);
              }}
              style={[styles.finishBtn, { backgroundColor: palette.fillCell }]}
            >
              <SparkleIcon color={palette.onPrimary} size={15} />
              <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 14.5, color: palette.onPrimary }}>
                {alreadyCompleted ? "Back to Playing →" : "Claim +2 Bonus Hints & Play →"}
              </Text>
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
    backgroundColor: "rgba(9, 13, 22, 0.76)",
    alignItems: "center",
    justifyContent: "center",
    padding: 18
  },
  card: {
    width: "100%",
    maxWidth: 380,
    borderWidth: 2,
    borderRadius: 18,
    padding: 18
  },
  topRow: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    marginBottom: 10
  },
  stepTag: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 10.5, letterSpacing: 0.9 },
  progressDots: { flexDirection: "row", gap: 6, marginBottom: 12 },
  dotBar: { flex: 1, height: 5, borderRadius: 99 },
  title: { fontFamily: TYPOGRAPHY.display, fontSize: 20, lineHeight: 25 },
  desc: { fontFamily: TYPOGRAPHY.sansMedium, fontSize: 13, lineHeight: 19, marginTop: 4, marginBottom: 14 },
  miniBoard: {
    alignSelf: "center",
    borderWidth: 1.8,
    borderRadius: 12,
    padding: 10,
    marginBottom: 12
  },
  colClueCell: { width: 52, height: 42, alignItems: "center", justifyContent: "flex-end", paddingBottom: 4 },
  rowClueCell: {
    width: 52,
    height: 52,
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "flex-end",
    paddingRight: 10,
    gap: 6
  },
  gridCell: {
    width: 52,
    height: 52,
    alignItems: "center",
    justifyContent: "center",
    borderRadius: 4,
    margin: 1
  },
  feedbackText: {
    fontFamily: TYPOGRAPHY.sansSemi,
    fontSize: 12,
    textAlign: "center",
    marginBottom: 10
  },
  toolRow: { flexDirection: "row", gap: 9 },
  toolBtn: {
    flex: 1,
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "center",
    gap: 7,
    borderWidth: 1.5,
    borderRadius: 11,
    paddingVertical: 11
  },
  finishBtn: {
    width: "100%",
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "center",
    gap: 8,
    borderRadius: 12,
    paddingVertical: 13
  }
});
