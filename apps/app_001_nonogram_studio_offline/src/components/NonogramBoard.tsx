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

interface Props {
  puzzle: NonogramPuzzle;
  board: CellState[][];
  tool: 1 | 2;
  palette: KyotoPalette;
  activeHint: DeductiveHint | null;
  revealed: boolean;
  onCellInteract: (row: number, col: number, forcedValue?: CellState) => void;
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
  const { width: winWidth } = useWindowDimensions();
  const [activeCoord, setActiveCoord] = useState<{ row: number; col: number } | null>(null);
  const gridOriginRef = useRef<{ x: number; y: number }>({ x: 0, y: 0 });
  const gridViewRef = useRef<View | null>(null);
  const dragPaintValueRef = useRef<CellState | null>(null);
  const visitedInGestureRef = useRef<Set<string>>(new Set());

  const n = puzzle.size;
  const maxBoardWidth = Math.min(winWidth - 28, 420);
  const rowClueWidth = n === 5 ? 54 : n === 10 ? 74 : 84;
  const colClueHeight = n === 5 ? 50 : n === 10 ? 72 : 84;
  const gridPixelSize = Math.max(180, maxBoardWidth - rowClueWidth - 14);
  const cellSize = Math.floor(gridPixelSize / n);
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

  // Keep latest props in refs for PanResponder without re-creating responder mid-gesture
  const latestRef = useRef({ board, tool, onCellInteract, cellSize, n, revealed });
  latestRef.current = { board, tool, onCellInteract, cellSize, n, revealed };

  const hitTestAndPaint = (pageX: number, pageY: number, isStart: boolean) => {
    const { board: curBoard, tool: curTool, onCellInteract: cb, cellSize: cs, n: sz, revealed: rev } = latestRef.current;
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
    cb(row, col, paintVal);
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

  const clueFontSize = n === 5 ? 12.5 : n === 10 ? 10.5 : 8.5;

  return (
    <View
      style={[
        styles.boardFrame,
        {
          backgroundColor: palette.surface,
          borderColor: palette.borderStrong
        }
      ]}
    >
      {/* Top Row: Corner seal + Column Clues */}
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
          <Text style={[styles.cornerText, { color: palette.inkMuted }]}>{n}×{n}</Text>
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
                      : "transparent"
                }}
              >
                {clues.map((num, idx) => (
                  <Text
                    key={idx}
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
                  paddingRight: 7,
                  gap: n === 15 ? 3 : 5,
                  borderRightWidth: 1.5,
                  borderRightColor: palette.borderStrong,
                  borderBottomWidth: isMajorBottom ? 1.5 : 0.5,
                  borderBottomColor: isMajorBottom ? palette.borderStrong : palette.border,
                  backgroundColor: isHintRow
                    ? palette.warningBg
                    : isActiveRow
                      ? palette.surfaceMuted
                      : "transparent"
                }}
              >
                {clues.map((num, idx) => (
                  <Text
                    key={idx}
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

        {/* Interactive Swipeable Puzzle Canvas */}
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

                  const bgColor =
                    val === 1
                      ? revealed
                        ? puzzle.revealColor
                        : palette.fillCell
                      : isHintCell
                        ? palette.warningBg
                        : isCrosshair && !revealed
                          ? palette.surfaceMuted
                          : palette.surface;

                  return (
                    <View
                      key={c}
                      style={{
                        width: cellSize,
                        height: cellSize,
                        backgroundColor: bgColor,
                        borderRightWidth: revealed ? 0 : isMajorRight ? 1.5 : 0.5,
                        borderBottomWidth: revealed ? 0 : isMajorBottom ? 1.5 : 0.5,
                        borderRightColor: isMajorRight ? palette.borderStrong : palette.border,
                        borderBottomColor: isMajorBottom ? palette.borderStrong : palette.border,
                        alignItems: "center",
                        justifyContent: "center",
                        padding: revealed ? 0 : 2
                      }}
                    >
                      {isHintCell && !revealed && (
                        <View
                          style={[
                            StyleSheet.absoluteFillObject,
                            { borderWidth: 2.5, borderColor: palette.crossMark, borderRadius: 3 }
                          ]}
                        />
                      )}
                      {val === 2 && !revealed && (
                        <Text
                          style={{
                            color: palette.crossMark,
                            fontSize: Math.max(10, Math.floor(cellSize * 0.52)),
                            fontWeight: "800",
                            lineHeight: Math.max(12, Math.floor(cellSize * 0.56))
                          }}
                        >
                          ×
                        </Text>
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
    borderRadius: 12,
    overflow: "hidden",
    alignSelf: "center",
    shadowColor: "#161614",
    shadowOffset: { width: 0, height: 4 },
    shadowOpacity: 0.1,
    shadowRadius: 8,
    elevation: 4
  },
  cornerText: {
    fontFamily: TYPOGRAPHY.monoBold,
    fontSize: 11,
    letterSpacing: 0.5
  }
});
