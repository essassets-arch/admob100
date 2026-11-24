import React, { useMemo, useRef, useState } from "react";
import {
  PanResponder,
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
  onCellInteract: (row: number, col: number, forcedValue?: CellState, streakStep?: number) => void;
}

export const NonogramBoard: React.FC<Props> = ({
  puzzle,
  board,
  tool,
  palette,
  activeHint,
  revealed,
  onCellInteract
}) => {
  const { width: winWidth, height: winHeight } = useWindowDimensions();
  const [activeCoord, setActiveCoord] = useState<{ row: number; col: number } | null>(null);
  const gridOriginRef = useRef<{ x: number; y: number }>({ x: 0, y: 0 });
  const gridViewRef = useRef<View | null>(null);
  const dragPaintValueRef = useRef<CellState | null>(null);
  const visitedInGestureRef = useRef<Set<string>>(new Set());

  const n = puzzle.size;

  // Dynamic zero-overflow geometry computed from ACTUAL clue counts & both viewport width and height
  const maxRowClues = useMemo(
    () => Math.max(1, ...puzzle.rowClues.map((c) => c.length)),
    [puzzle.rowClues]
  );
  const maxColClues = useMemo(
    () => Math.max(1, ...puzzle.colClues.map((c) => c.length)),
    [puzzle.colClues]
  );

  const clueFontSize = n === 5 ? 12.5 : n === 10 ? 10.5 : 8.5;
  const rowClueWidth = Math.max(
    n === 5 ? 48 : 58,
    Math.min(112, Math.ceil(maxRowClues * (clueFontSize + 5.2) + 12))
  );
  const colClueHeight = Math.max(
    n === 5 ? 46 : 56,
    Math.min(108, Math.ceil(maxColClues * (clueFontSize + 3.8) + 10))
  );

  const maxBoardWidth = Math.min(winWidth - 24, 432);
  const maxBoardHeight = Math.max(230, winHeight - 280);
  const cellFromWidth = Math.floor((maxBoardWidth - rowClueWidth - 6) / n);
  const cellFromHeight = Math.floor((maxBoardHeight - colClueHeight - 6) / n);
  const cellSize = Math.max(14, Math.min(cellFromWidth, cellFromHeight, n === 5 ? 52 : 34));
  const exactGridSize = cellSize * n;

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

  // Keep latest props in refs for PanResponder without recreating responder mid-gesture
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

  return (
    <View
      style={[
        styles.boardFrame,
        {
          backgroundColor: palette.surface,
          borderColor: palette.borderStrong,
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
            borderColor: palette.borderStrong,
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
                  paddingBottom: 4,
                  borderBottomWidth: 1.5,
                  borderBottomColor: palette.borderStrong,
                  borderRightWidth: isMajorRight ? 1.5 : 0.5,
                  borderRightColor: isMajorRight ? palette.borderStrong : palette.border,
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
                      lineHeight: clueFontSize + 3.2,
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
        {/* Left Row Clues */}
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
                  paddingRight: 6,
                  paddingLeft: 4,
                  gap: n === 15 ? 2.5 : 4.5,
                  borderRightWidth: 1.5,
                  borderRightColor: palette.borderStrong,
                  borderBottomWidth: isMajorBottom ? 1.5 : 0.5,
                  borderBottomColor: isMajorBottom ? palette.borderStrong : palette.border,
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

        {/* Interactive Swipeable Woodblock Puzzle Canvas */}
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

                  const tileInset = revealed ? 0 : cellSize >= 24 ? 1.5 : 1;

                  return (
                    <View
                      key={c}
                      style={{
                        width: cellSize,
                        height: cellSize,
                        backgroundColor: val === 1 && revealed ? puzzle.revealColor : cellBaseBg,
                        borderRightWidth: revealed ? 0 : isMajorRight ? 1.5 : 0.5,
                        borderBottomWidth: revealed ? 0 : isMajorBottom ? 1.5 : 0.5,
                        borderRightColor: isMajorRight ? palette.borderStrong : palette.border,
                        borderBottomColor: isMajorBottom ? palette.borderStrong : palette.border,
                        alignItems: "center",
                        justifyContent: "center",
                        padding: tileInset
                      }}
                    >
                      {/* Tactile Raised Carved Ink Block Tile */}
                      {val === 1 && !revealed && (
                        <View
                          style={{
                            width: "100%",
                            height: "100%",
                            borderRadius: cellSize >= 24 ? 3 : 2,
                            backgroundColor: palette.fillCell,
                            borderTopWidth: 1.5,
                            borderLeftWidth: 1.5,
                            borderBottomWidth: 1.5,
                            borderRightWidth: 1.5,
                            borderTopColor: palette.fillCellHighlight,
                            borderLeftColor: palette.fillCellHighlight,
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
                          size={Math.max(9, Math.floor(cellSize * 0.52))}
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
};

const styles = StyleSheet.create({
  boardFrame: {
    borderWidth: 2,
    borderRadius: 14,
    overflow: "hidden",
    alignSelf: "center",
    shadowOffset: { width: 0, height: 6 },
    shadowOpacity: 0.18,
    shadowRadius: 12,
    elevation: 6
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
