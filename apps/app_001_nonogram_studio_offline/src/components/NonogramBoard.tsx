import React, { useMemo, useRef, useState } from "react";
import {
  PanResponder,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  useWindowDimensions,
  View
} from "react-native";
import { isLineSatisfied } from "../engine/solver";
import type { CellState, DeductiveHint, NonogramPuzzle } from "../engine/types";
import { TYPOGRAPHY, type KyotoPalette } from "../theme";
import { CrossToolIcon } from "./KyotoIcons";

interface Props {
  puzzle: NonogramPuzzle;
  board: CellState[][];
  tool: 1 | 2;
  palette: KyotoPalette;
  activeHint: DeductiveHint | null;
  revealed: boolean;
  hudStyle?: string;
  onCellInteract: (row: number, col: number, forcedValue?: CellState, streakStep?: number) => void;
}

const ZOOM_STEPS = [1, 1.35, 1.75] as const;

export const NonogramBoard: React.FC<Props> = ({
  puzzle,
  board,
  tool,
  palette,
  activeHint,
  revealed,
  hudStyle = "standard_hud",
  onCellInteract
}) => {
  const { width: winWidth, height: winHeight } = useWindowDimensions();
  const [activeCoord, setActiveCoord] = useState<{ row: number; col: number } | null>(null);
  const [zoomScale, setZoomScale] = useState<number>(() => (puzzle.size === 20 ? 1.35 : 1));
  const gridOriginRef = useRef<{ x: number; y: number }>({ x: 0, y: 0 });
  const gridViewRef = useRef<View | null>(null);
  const dragPaintValueRef = useRef<CellState | null>(null);
  const visitedInGestureRef = useRef<Set<string>>(new Set());

  const n = puzzle.size;
  const allowZoom = n >= 15;
  const effectiveZoom = allowZoom ? zoomScale : 1;

  const maxRowClues = useMemo(
    () => Math.max(1, ...puzzle.rowClues.map((c) => c.length)),
    [puzzle.rowClues]
  );
  const maxColClues = useMemo(
    () => Math.max(1, ...puzzle.colClues.map((c) => c.length)),
    [puzzle.colClues]
  );

  const clueFontSize = n === 5 ? 12.5 : n === 10 ? 10.5 : n === 15 ? 8.5 : 8;
  const rowClueWidth = Math.max(
    n === 5 ? 48 : n === 20 ? 64 : 58,
    Math.min(118, Math.ceil(maxRowClues * (clueFontSize + 5) + 12))
  );
  const colClueHeight = Math.max(
    n === 5 ? 46 : n === 20 ? 62 : 56,
    Math.min(114, Math.ceil(maxColClues * (clueFontSize + 3.8) + 10))
  );

  const maxBoardWidth = Math.min(winWidth - 24, 436);
  const maxBoardHeight = Math.max(240, winHeight - 290);
  const cellFromWidth = Math.floor((maxBoardWidth - rowClueWidth - 6) / n);
  const cellFromHeight = Math.floor((maxBoardHeight - colClueHeight - 6) / n);
  const baseCellSize = Math.max(n === 20 ? 13 : 14, Math.min(cellFromWidth, cellFromHeight, n === 5 ? 52 : 34));
  const cellSize = Math.round(baseCellSize * effectiveZoom);
  const exactGridSize = cellSize * n;

  const isCeramic = hudStyle === "ceramic_pill";
  const isGoldTrim = hudStyle === "gold_kintsugi";
  const frameBorderColor = isGoldTrim ? palette.accentGold : palette.borderStrong;

  const rowDoneFlags = useMemo(
    () => puzzle.rowClues.map((clues, r) => isLineSatisfied(board[r], clues)),
    [board, puzzle.rowClues]
  );
  const colDoneFlags = useMemo(
    () =>
      puzzle.colClues.map((clues, c) =>
        isLineSatisfied(
          board.map((row) => row[c]),
          clues
        )
      ),
    [board, puzzle.colClues]
  );

  const latestRef = useRef({ board, tool, onCellInteract, cellSize, n, revealed });
  latestRef.current = { board, tool, onCellInteract, cellSize, n, revealed };

  const hitTestAndPaint = (pageX: number, pageY: number, isStart: boolean) => {
    const {
      board: curBoard,
      tool: curTool,
      onCellInteract: cb,
      cellSize: cs,
      n: sz,
      revealed: rev
    } = latestRef.current;
    if (rev) return;
    const relX = pageX - gridOriginRef.current.x;
    const relY = pageY - gridOriginRef.current.y;
    const col = Math.floor(relX / cs);
    const row = Math.floor(relY / cs);
    if (row < 0 || row >= sz || col < 0 || col >= sz) return;

    setActiveCoord({ row, col });
    const key = `${row},${col}`;
    if (isStart) {
      visitedInGestureRef.current.clear();
      const prev = curBoard[row][col];
      dragPaintValueRef.current = prev === curTool ? 0 : curTool;
    }
    if (visitedInGestureRef.current.has(key)) return;
    visitedInGestureRef.current.add(key);

    const paintVal = dragPaintValueRef.current ?? curTool;
    const streakStep = Math.max(0, visitedInGestureRef.current.size - 1);
    cb(row, col, paintVal, streakStep);
  };

  const panResponder = useRef(
    PanResponder.create({
      onStartShouldSetPanResponder: () => true,
      onMoveShouldSetPanResponder: () => true,
      onPanResponderGrant: (evt) => {
        const { pageX, pageY } = evt.nativeEvent;
        if (gridViewRef.current && "measureInWindow" in gridViewRef.current) {
          gridViewRef.current.measureInWindow((x, y) => {
            gridOriginRef.current = { x, y };
            hitTestAndPaint(pageX, pageY, true);
          });
        } else {
          hitTestAndPaint(pageX, pageY, true);
        }
      },
      onPanResponderMove: (evt) => {
        hitTestAndPaint(evt.nativeEvent.pageX, evt.nativeEvent.pageY, false);
      },
      onPanResponderRelease: () => {
        dragPaintValueRef.current = null;
        visitedInGestureRef.current.clear();
        setActiveCoord(null);
      },
      onPanResponderTerminate: () => {
        dragPaintValueRef.current = null;
        visitedInGestureRef.current.clear();
        setActiveCoord(null);
      }
    })
  ).current;

  const boardElement = (
    <View
      style={[
        styles.boardFrame,
        {
          backgroundColor: palette.surface,
          borderColor: frameBorderColor,
          shadowColor: palette.cardShadow
        }
      ]}
    >
      {/* Top Row: Corner Kyoto Grid Seal + Column Clues */}
      <View style={{ flexDirection: "row" }}>
        <View
          style={{
            width: rowClueWidth,
            height: colClueHeight,
            borderRightWidth: 1.5,
            borderBottomWidth: 1.5,
            borderColor: frameBorderColor,
            alignItems: "center",
            justifyContent: "center",
            backgroundColor: palette.surfaceMuted
          }}
        >
          <View style={[styles.cornerBadge, { borderColor: palette.border, backgroundColor: palette.surface }]}>
            <Text style={[styles.cornerText, { color: palette.ink }]}>{n}×{n}</Text>
          </View>
        </View>

        <View style={{ flexDirection: "row", width: exactGridSize, height: colClueHeight }}>
          {puzzle.colClues.map((clues, c) => {
            const isActiveCol = activeCoord?.col === c;
            const isHintCol = activeHint?.axis === "col" && activeHint.lineIndex === c;
            const done = colDoneFlags[c];
            const isMajorRight = (c + 1) % 5 === 0 && c < n - 1;
            return (
              <View
                key={c}
                style={{
                  width: cellSize,
                  height: colClueHeight,
                  justifyContent: "flex-end",
                  alignItems: "center",
                  paddingBottom: 3,
                  borderBottomWidth: 1.5,
                  borderBottomColor: frameBorderColor,
                  borderRightWidth: isMajorRight ? 1.5 : 0.5,
                  borderRightColor: isMajorRight ? frameBorderColor : palette.border,
                  backgroundColor: isHintCol
                    ? palette.warningBg
                    : isActiveCol
                      ? palette.surfaceMuted
                      : done
                        ? palette.clueDoneBg
                        : "transparent"
                }}
              >
                {clues.map((num, idx) => (
                  <Text
                    key={idx}
                    numberOfLines={1}
                    style={{
                      fontFamily: TYPOGRAPHY.monoBold,
                      fontSize: clueFontSize,
                      lineHeight: clueFontSize + 3,
                      color: done ? palette.clueDone : palette.ink,
                      textDecorationLine: done ? "line-through" : "none"
                    }}
                  >
                    {num}
                  </Text>
                ))}
              </View>
            );
          })}
        </View>
      </View>

      {/* Main Area: Row Clues + Interactive Swipeable Grid */}
      <View style={{ flexDirection: "row" }}>
        <View style={{ width: rowClueWidth }}>
          {puzzle.rowClues.map((clues, r) => {
            const isActiveRow = activeCoord?.row === r;
            const isHintRow = activeHint?.axis === "row" && activeHint.lineIndex === r;
            const done = rowDoneFlags[r];
            const isMajorBottom = (r + 1) % 5 === 0 && r < n - 1;
            return (
              <View
                key={r}
                style={{
                  height: cellSize,
                  flexDirection: "row",
                  alignItems: "center",
                  justifyContent: "flex-end",
                  paddingRight: 5,
                  paddingLeft: 4,
                  gap: n >= 15 ? 2.5 : 4.5,
                  borderRightWidth: 1.5,
                  borderRightColor: frameBorderColor,
                  borderBottomWidth: isMajorBottom ? 1.5 : 0.5,
                  borderBottomColor: isMajorBottom ? frameBorderColor : palette.border,
                  backgroundColor: isHintRow
                    ? palette.warningBg
                    : isActiveRow
                      ? palette.surfaceMuted
                      : done
                        ? palette.clueDoneBg
                        : "transparent"
                }}
              >
                {clues.map((num, idx) => (
                  <Text
                    key={idx}
                    numberOfLines={1}
                    style={{
                      fontFamily: TYPOGRAPHY.monoBold,
                      fontSize: clueFontSize,
                      color: done ? palette.clueDone : palette.ink,
                      textDecorationLine: done ? "line-through" : "none"
                    }}
                  >
                    {num}
                  </Text>
                ))}
              </View>
            );
          })}
        </View>

        <View
          ref={gridViewRef}
          style={{ width: exactGridSize, height: exactGridSize }}
          onLayout={() => {
            if (gridViewRef.current && "measureInWindow" in gridViewRef.current) {
              gridViewRef.current.measureInWindow((x, y) => {
                gridOriginRef.current = { x, y };
              });
            }
          }}
          {...panResponder.panHandlers}
        >
          {board.map((row, r) => {
            const isMajorBottom = (r + 1) % 5 === 0 && r < n - 1;
            return (
              <View key={r} style={{ flexDirection: "row", height: cellSize }}>
                {row.map((val, c) => {
                  const isMajorRight = (c + 1) % 5 === 0 && c < n - 1;
                  const isHintCell = activeHint?.row === r && activeHint?.col === c;
                  const isCrosshair = activeCoord?.row === r || activeCoord?.col === c;
                  const isAltQuadrant = (Math.floor(r / 5) + Math.floor(c / 5)) % 2 === 1;

                  const cellBaseBg = isHintCell
                    ? palette.warningBg
                    : isCrosshair && !revealed
                      ? palette.surfaceMuted
                      : isAltQuadrant && !revealed
                        ? palette.quadrantTint
                        : palette.surface;

                  const tileInset = revealed ? 0 : cellSize >= 22 ? 1.5 : 1;

                  return (
                    <View
                      key={c}
                      style={{
                        width: cellSize,
                        height: cellSize,
                        backgroundColor: val === 1 && revealed ? puzzle.revealColor : cellBaseBg,
                        borderRightWidth: revealed ? 0 : isMajorRight ? 1.5 : 0.5,
                        borderBottomWidth: revealed ? 0 : isMajorBottom ? 1.5 : 0.5,
                        borderRightColor: isMajorRight ? frameBorderColor : palette.border,
                        borderBottomColor: isMajorBottom ? frameBorderColor : palette.border,
                        alignItems: "center",
                        justifyContent: "center",
                        padding: tileInset
                      }}
                    >
                      {val === 1 && !revealed && (
                        <View
                          style={{
                            width: "100%",
                            height: "100%",
                            borderRadius: isCeramic ? Math.max(4, Math.floor(cellSize * 0.34)) : cellSize >= 24 ? 3 : 2,
                            backgroundColor: palette.fillCell,
                            borderWidth: 1.4,
                            borderTopColor: isGoldTrim ? palette.accentGold : palette.fillCellHighlight,
                            borderLeftColor: isGoldTrim ? palette.accentGold : palette.fillCellHighlight,
                            borderBottomColor: palette.fillCellDeep,
                            borderRightColor: palette.fillCellDeep
                          }}
                        />
                      )}

                      {isHintCell && !revealed && (
                        <View
                          style={[
                            StyleSheet.absoluteFillObject,
                            {
                              borderWidth: 2.5,
                              borderColor: palette.crossMark,
                              borderRadius: 3
                            }
                          ]}
                        />
                      )}

                      {val === 2 && !revealed && (
                        <CrossToolIcon
                          color={palette.crossMark}
                          size={Math.max(8, Math.floor(cellSize * 0.52))}
                        />
                      )}
                    </View>
                  );
                })}
              </View>
            );
          })}
        </View>
      </View>
    </View>
  );

  return (
    <View style={{ width: "100%", alignItems: "center", gap: 8 }}>
      {allowZoom && (
        <View style={[styles.zoomBar, { backgroundColor: palette.surface, borderColor: palette.border }]}>
          <Text style={[styles.zoomLabel, { color: palette.inkMuted }]}>
            {n === 20 ? "20×20 Zoom & Pan" : "Grid Zoom"}
          </Text>
          <View style={styles.zoomBtns}>
            {ZOOM_STEPS.map((z) => {
              const active = zoomScale === z;
              return (
                <Pressable
                  key={z}
                  onPress={() => setZoomScale(z)}
                  style={[
                    styles.zoomPill,
                    { backgroundColor: active ? palette.fillCell : palette.surfaceMuted }
                  ]}
                >
                  <Text
                    style={{
                      fontFamily: TYPOGRAPHY.monoBold,
                      fontSize: 11,
                      color: active ? palette.onPrimary : palette.ink
                    }}
                  >
                    {z}×
                  </Text>
                </Pressable>
              );
            })}
          </View>
        </View>
      )}

      {allowZoom && effectiveZoom > 1 ? (
        <ScrollView
          horizontal
          showsHorizontalScrollIndicator
          style={{ maxWidth: winWidth - 16 }}
          contentContainerStyle={{ paddingHorizontal: 8, paddingBottom: 4 }}
        >
          {boardElement}
        </ScrollView>
      ) : (
        boardElement
      )}
    </View>
  );
};

const styles = StyleSheet.create({
  zoomBar: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    width: "100%",
    maxWidth: 432,
    borderWidth: 1,
    borderRadius: 12,
    paddingHorizontal: 12,
    paddingVertical: 6
  },
  zoomLabel: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 11,
    letterSpacing: 0.4
  },
  zoomBtns: {
    flexDirection: "row",
    gap: 6
  },
  zoomPill: {
    paddingHorizontal: 10,
    paddingVertical: 4,
    borderRadius: 8
  },
  boardFrame: {
    borderWidth: 2,
    borderRadius: 14,
    overflow: "hidden",
    alignSelf: "center",
    shadowOffset: { width: 0, height: 6 },
    shadowOpacity: 0.12,
    shadowRadius: 12,
    elevation: 5
  },
  cornerBadge: {
    borderWidth: 1,
    borderRadius: 6,
    paddingHorizontal: 6,
    paddingVertical: 2
  },
  cornerText: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 10.5,
    letterSpacing: 0.4
  }
});
