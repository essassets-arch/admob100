/**
 * Single-Source Mathematical WorldGeometry for InkClash Nonogram (#001).
 * Mirrored 1:1 with Unity C# `Emperor.NonogramDuel.Core.NonogramWorldGeometry`.
 * Guarantees 0.00px alignment between clue gutters and center-anchored (0.5, 0.5) grid cells
 * across 5x5, 10x10, 15x15, and 20x20 boards on every mobile viewport.
 */

export type NonogramGridSize = 5 | 10 | 15 | 20;

export interface NonogramViewport {
  width: number;
  height: number;
  hudTopFraction: number;
  hudBottomFraction: number;
  horizontalMarginFraction: number;
}

export interface RectCenter {
  cx: number;
  cy: number;
  width: number;
  height: number;
}

export interface NonogramBoardLayout {
  gridSize: NonogramGridSize;
  boardFrame: RectCenter;
  clueGutterPx: number;
  gridOriginX: number;
  gridOriginY: number;
  gridTotalPx: number;
  cellPitchPx: number;
  cellGapPx: number;
  cellSizePx: number;
  majorDividerIndices: number[];
}

export const NONOGRAM_WORLD_GEOMETRY = {
  SUPPORTED_SIZES: [5, 10, 15, 20] as readonly NonogramGridSize[],
  DEFAULT_HUD_TOP_FRACTION: 0.18,
  DEFAULT_HUD_BOTTOM_FRACTION: 0.24,
  DEFAULT_HORIZONTAL_MARGIN_FRACTION: 0.04,
  CLUE_GUTTER_RATIO_BY_SIZE: {
    5: 0.24,
    10: 0.26,
    15: 0.28,
    20: 0.30,
  } as Record<NonogramGridSize, number>,
  CELL_GAP_RATIO: 0.06,
} as const;

export function computeNonogramBoardLayout(
  gridSize: NonogramGridSize,
  vp: NonogramViewport,
): NonogramBoardLayout {
  const usableTop = vp.height * vp.hudTopFraction;
  const usableBottom = vp.height * (1 - vp.hudBottomFraction);
  const availH = Math.max(1, usableBottom - usableTop);
  const availW = Math.max(1, vp.width * (1 - vp.horizontalMarginFraction * 2));
  const boardSquarePx = Math.min(availW, availH);

  const cx = vp.width * 0.5;
  const cy = usableTop + availH * 0.5;
  const boardLeft = cx - boardSquarePx * 0.5;
  const boardTop = cy - boardSquarePx * 0.5;

  const gutterRatio = NONOGRAM_WORLD_GEOMETRY.CLUE_GUTTER_RATIO_BY_SIZE[gridSize];
  const clueGutterPx = boardSquarePx * gutterRatio;
  const gridTotalPx = boardSquarePx - clueGutterPx;
  const gridOriginX = boardLeft + clueGutterPx;
  const gridOriginY = boardTop + clueGutterPx;

  const cellPitchPx = gridTotalPx / gridSize;
  const cellGapPx = Math.max(1, cellPitchPx * NONOGRAM_WORLD_GEOMETRY.CELL_GAP_RATIO);
  const cellSizePx = Math.max(1, cellPitchPx - cellGapPx);

  const majorDividerIndices: number[] = [];
  for (let i = 5; i < gridSize; i += 5) {
    majorDividerIndices.push(i);
  }

  return {
    gridSize,
    boardFrame: { cx, cy, width: boardSquarePx, height: boardSquarePx },
    clueGutterPx,
    gridOriginX,
    gridOriginY,
    gridTotalPx,
    cellPitchPx,
    cellGapPx,
    cellSizePx,
    majorDividerIndices,
  };
}

export function getNonogramCellRect(layout: NonogramBoardLayout, row: number, col: number): RectCenter {
  if (row < 0 || row >= layout.gridSize || col < 0 || col >= layout.gridSize) {
    throw new RangeError(`Cell (${row}, ${col}) out of bounds for ${layout.gridSize}x${layout.gridSize}`);
  }
  return {
    cx: layout.gridOriginX + (col + 0.5) * layout.cellPitchPx,
    cy: layout.gridOriginY + (row + 0.5) * layout.cellPitchPx,
    width: layout.cellSizePx,
    height: layout.cellSizePx,
  };
}

export function getNonogramRowClueRect(layout: NonogramBoardLayout, row: number): RectCenter {
  const boardLeft = layout.boardFrame.cx - layout.boardFrame.width * 0.5;
  return {
    cx: boardLeft + layout.clueGutterPx * 0.5,
    cy: layout.gridOriginY + (row + 0.5) * layout.cellPitchPx,
    width: layout.clueGutterPx - 4,
    height: layout.cellSizePx,
  };
}

export function getNonogramColClueRect(layout: NonogramBoardLayout, col: number): RectCenter {
  const boardTop = layout.boardFrame.cy - layout.boardFrame.height * 0.5;
  return {
    cx: layout.gridOriginX + (col + 0.5) * layout.cellPitchPx,
    cy: boardTop + layout.clueGutterPx * 0.5,
    width: layout.cellSizePx,
    height: layout.clueGutterPx - 4,
  };
}
