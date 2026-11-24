import { isLineSatisfied } from "./solver";
import type { CellState, GameSession, NonogramPuzzle, UndoDelta } from "./types";

export function createEmptyBoard(size: number): CellState[][] {
  return Array.from({ length: size }, () => Array.from({ length: size }, () => 0 as CellState));
}

export function createGameSession(
  puzzle: NonogramPuzzle,
  assistMode: boolean
): GameSession {
  return {
    puzzleId: puzzle.id,
    board: createEmptyBoard(puzzle.size),
    undoStack: [],
    mistakes: 0,
    maxMistakes: assistMode ? 3 : null,
    elapsedSec: 0,
    hintsUsed: 0,
    completed: false,
    failed: false,
    updatedAt: new Date().toISOString()
  };
}

export function isPuzzleCompleted(board: CellState[][], puzzle: NonogramPuzzle): boolean {
  for (let r = 0; r < puzzle.size; r++) {
    for (let c = 0; c < puzzle.size; c++) {
      const shouldBeFilled = puzzle.solution[r][c] === 1;
      const isFilled = board[r][c] === 1;
      if (shouldBeFilled !== isFilled) return false;
    }
  }
  return true;
}

export function countInkProgress(board: CellState[][], puzzle: NonogramPuzzle): {
  filledCorrect: number;
  totalInk: number;
} {
  let filledCorrect = 0;
  let totalInk = 0;
  for (let r = 0; r < puzzle.size; r++) {
    for (let c = 0; c < puzzle.size; c++) {
      if (puzzle.solution[r][c] === 1) {
        totalInk++;
        if (board[r][c] === 1) filledCorrect++;
      }
    }
  }
  return { filledCorrect, totalInk };
}

export function applyAutoCross(
  board: CellState[][],
  puzzle: NonogramPuzzle,
  changes: UndoDelta["changes"]
): void {
  const n = puzzle.size;
  for (let r = 0; r < n; r++) {
    if (isLineSatisfied(board[r], puzzle.rowClues[r])) {
      for (let c = 0; c < n; c++) {
        if (board[r][c] === 0) {
          changes.push({ row: r, col: c, prev: 0, next: 2 });
          board[r][c] = 2;
        }
      }
    }
  }
  for (let c = 0; c < n; c++) {
    const colLine = board.map((row) => row[c]);
    if (isLineSatisfied(colLine, puzzle.colClues[c])) {
      for (let r = 0; r < n; r++) {
        if (board[r][c] === 0) {
          changes.push({ row: r, col: c, prev: 0, next: 2 });
          board[r][c] = 2;
        }
      }
    }
  }
}

export interface CellActionResult {
  session: GameSession;
  outcome: "filled" | "crossed" | "cleared" | "mistake" | "completed" | "failed" | "noop";
  lineCompleted: boolean;
}

export function applyCellTap(params: {
  session: GameSession;
  puzzle: NonogramPuzzle;
  row: number;
  col: number;
  tool: 1 | 2;
  autoCrossCompleted: boolean;
  forcedValue?: CellState; // used during drag-painting so dragging paints consistently
}): CellActionResult {
  const { session, puzzle, row, col, tool, autoCrossCompleted, forcedValue } = params;
  if (session.completed || session.failed) {
    return { session, outcome: "noop", lineCompleted: false };
  }

  const prev = session.board[row][col];
  const desired: CellState = forcedValue !== undefined ? forcedValue : prev === tool ? 0 : tool;
  if (desired === prev) {
    return { session, outcome: "noop", lineCompleted: false };
  }

  const nextBoard = session.board.map((r) => [...r]);
  const changes: UndoDelta["changes"] = [];
  let mistakes = session.mistakes;
  let outcome: CellActionResult["outcome"] =
    desired === 1 ? "filled" : desired === 2 ? "crossed" : "cleared";

  // In Assisted (3-Heart) mode, validate ink fills & crosses immediately against true solution
  const assistEnabled = session.maxMistakes !== null;
  if (assistEnabled && desired !== 0) {
    const isActuallyInk = puzzle.solution[row][col] === 1;
    const isWrongFill = desired === 1 && !isActuallyInk;
    const isWrongCross = desired === 2 && isActuallyInk;

    if (isWrongFill || isWrongCross) {
      mistakes += 1;
      const corrected: CellState = isActuallyInk ? 1 : 2;
      nextBoard[row][col] = corrected;
      changes.push({ row, col, prev, next: corrected });
      outcome = "mistake";
    } else {
      nextBoard[row][col] = desired;
      changes.push({ row, col, prev, next: desired });
    }
  } else {
    nextBoard[row][col] = desired;
    changes.push({ row, col, prev, next: desired });
  }

  const wasRowDone = isLineSatisfied(session.board[row], puzzle.rowClues[row]);
  const wasColDone = isLineSatisfied(
    session.board.map((r) => r[col]),
    puzzle.colClues[col]
  );

  if (autoCrossCompleted && outcome !== "cleared") {
    applyAutoCross(nextBoard, puzzle, changes);
  }

  const isRowDoneNow = isLineSatisfied(nextBoard[row], puzzle.rowClues[row]);
  const isColDoneNow = isLineSatisfied(
    nextBoard.map((r) => r[col]),
    puzzle.colClues[col]
  );
  const lineCompleted = (!wasRowDone && isRowDoneNow) || (!wasColDone && isColDoneNow);

  const failed = session.maxMistakes !== null && mistakes >= session.maxMistakes;
  const completed = !failed && isPuzzleCompleted(nextBoard, puzzle);

  if (completed) {
    // Auto-cross any remaining blank squares cleanly on victory
    for (let r = 0; r < puzzle.size; r++) {
      for (let c = 0; c < puzzle.size; c++) {
        if (nextBoard[r][c] === 0) nextBoard[r][c] = 2;
      }
    }
    outcome = "completed";
  } else if (failed) {
    outcome = "failed";
  }

  const nextUndo =
    changes.length > 0 ? [...session.undoStack.slice(-99), { changes }] : session.undoStack;

  return {
    session: {
      ...session,
      board: nextBoard,
      undoStack: nextUndo,
      mistakes,
      completed,
      failed,
      updatedAt: new Date().toISOString()
    },
    outcome,
    lineCompleted
  };
}

export function applyUndo(session: GameSession): GameSession {
  if (session.undoStack.length === 0 || session.completed || session.failed) return session;
  const last = session.undoStack[session.undoStack.length - 1];
  const nextBoard = session.board.map((r) => [...r]);
  for (let i = last.changes.length - 1; i >= 0; i--) {
    const ch = last.changes[i];
    nextBoard[ch.row][ch.col] = ch.prev;
  }
  return {
    ...session,
    board: nextBoard,
    undoStack: session.undoStack.slice(0, -1),
    updatedAt: new Date().toISOString()
  };
}

export function formatDuration(totalSec: number): string {
  const mins = Math.floor(totalSec / 60);
  const secs = totalSec % 60;
  return `${String(mins).padStart(2, "0")}:${String(secs).padStart(2, "0")}`;
}
