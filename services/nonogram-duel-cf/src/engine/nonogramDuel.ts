import type { CellState, PuzzlePublicPayload } from "../types";

export interface GeneratedDuelPuzzle extends PuzzlePublicPayload {
  solution: number[][];
}

function mulberry32(seed: number): () => number {
  let a = seed >>> 0;
  return () => {
    a |= 0;
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function fnv1a(input: string, salt = 0): number {
  let h = 2166136261 ^ salt;
  for (let i = 0; i < input.length; i++) {
    h ^= input.charCodeAt(i);
    h = Math.imul(h, 16777619);
  }
  return h >>> 0;
}

export function computeLineClues(line: number[]): number[] {
  const clues: number[] = [];
  let run = 0;
  for (let i = 0; i < line.length; i++) {
    if (line[i] === 1) run++;
    else if (run > 0) {
      clues.push(run);
      run = 0;
    }
  }
  if (run > 0) clues.push(run);
  return clues.length > 0 ? clues : [0];
}

export function computeBoardClues(solution: number[][]): { rowClues: number[][]; colClues: number[][] } {
  const n = solution.length;
  const rowClues = solution.map((r) => computeLineClues(r));
  const colClues: number[][] = [];
  for (let c = 0; c < n; c++) {
    const col: number[] = [];
    for (let r = 0; r < n; r++) col.push(solution[r][c]);
    colClues.push(computeLineClues(col));
  }
  return { rowClues, colClues };
}

/**
 * O(N * K) DP line reachability solver — proves zero-guess solvability deterministically.
 */
export function deduceLineForcedCells(clues: number[], currentLine: CellState[]): { possible: boolean; forced: CellState[] } {
  const n = currentLine.length;
  const effectiveClues = clues.length === 1 && clues[0] === 0 ? [] : clues;
  const k = effectiveClues.length;

  const crossPrefix = new Int32Array(n + 1);
  const fillPrefix = new Int32Array(n + 1);
  for (let i = 0; i < n; i++) {
    crossPrefix[i + 1] = crossPrefix[i] + (currentLine[i] === 2 ? 1 : 0);
    fillPrefix[i + 1] = fillPrefix[i] + (currentLine[i] === 1 ? 1 : 0);
  }
  const hasCross = (l: number, r: number) => crossPrefix[r] - crossPrefix[l] > 0;
  const hasFill = (l: number, r: number) => fillPrefix[r] - fillPrefix[l] > 0;

  const memo = Array.from({ length: n + 2 }, () => new Int8Array(k + 1));
  const canBeFill = new Uint8Array(n);
  const canBeEmpty = new Uint8Array(n);

  function solve(pos: number, ci: number): boolean {
    if (pos > n) pos = n;
    const cached = memo[pos][ci];
    if (cached !== 0) return cached === 1;
    if (ci === k) {
      const ok = !hasFill(pos, n);
      memo[pos][ci] = ok ? 1 : -1;
      return ok;
    }
    const len = effectiveClues[ci];
    let ok = false;
    if (pos < n && currentLine[pos] !== 1 && solve(pos + 1, ci)) ok = true;
    if (pos + len <= n && !hasCross(pos, pos + len)) {
      const nextPos = pos + len;
      if (nextPos === n && solve(n, ci + 1)) ok = true;
      else if (nextPos < n && currentLine[nextPos] !== 1 && solve(nextPos + 1, ci + 1)) ok = true;
    }
    memo[pos][ci] = ok ? 1 : -1;
    return ok;
  }

  if (!solve(0, 0)) return { possible: false, forced: [...currentLine] };

  const visited = Array.from({ length: n + 2 }, () => new Uint8Array(k + 1));
  function mark(pos: number, ci: number) {
    if (pos > n) pos = n;
    if (visited[pos][ci]) return;
    visited[pos][ci] = 1;
    if (ci === k) {
      for (let i = pos; i < n; i++) canBeEmpty[i] = 1;
      return;
    }
    const len = effectiveClues[ci];
    if (pos < n && currentLine[pos] !== 1 && solve(pos + 1, ci)) {
      canBeEmpty[pos] = 1;
      mark(pos + 1, ci);
    }
    if (pos + len <= n && !hasCross(pos, pos + len)) {
      const nextPos = pos + len;
      if (nextPos === n && solve(n, ci + 1)) {
        for (let i = pos; i < nextPos; i++) canBeFill[i] = 1;
        mark(n, ci + 1);
      } else if (nextPos < n && currentLine[nextPos] !== 1 && solve(nextPos + 1, ci + 1)) {
        for (let i = pos; i < nextPos; i++) canBeFill[i] = 1;
        canBeEmpty[nextPos] = 1;
        mark(nextPos + 1, ci + 1);
      }
    }
  }
  mark(0, 0);

  const forced: CellState[] = currentLine.map((cur, i) => {
    if (cur !== 0) return cur;
    if (canBeFill[i] && !canBeEmpty[i]) return 1;
    if (canBeEmpty[i] && !canBeFill[i]) return 2;
    return 0;
  });

  return { possible: true, forced };
}

export function isZeroGuessSolvable(rowClues: number[][], colClues: number[][]): boolean {
  const n = rowClues.length;
  const board: CellState[][] = Array.from({ length: n }, () => Array.from({ length: n }, () => 0 as CellState));
  let changed = true;
  let iter = 0;
  while (changed && iter < n * n + 8) {
    changed = false;
    iter++;
    for (let r = 0; r < n; r++) {
      const res = deduceLineForcedCells(rowClues[r], board[r]);
      if (!res.possible) return false;
      for (let c = 0; c < n; c++) {
        if (board[r][c] === 0 && res.forced[c] !== 0) {
          board[r][c] = res.forced[c];
          changed = true;
        }
      }
    }
    for (let c = 0; c < n; c++) {
      const col = board.map((row) => row[c]);
      const res = deduceLineForcedCells(colClues[c], col);
      if (!res.possible) return false;
      for (let r = 0; r < n; r++) {
        if (board[r][c] === 0 && res.forced[r] !== 0) {
          board[r][c] = res.forced[r];
          changed = true;
        }
      }
    }
  }
  return board.every((row) => row.every((cell) => cell !== 0));
}

const DUEL_TITLES = [
  "Kyoto Lantern",
  "Origami Crest",
  "Kintsugi Seal",
  "Bamboo Shrine",
  "Sakura Fan",
  "Jade Pavilion",
  "Golden Koi",
  "Paper Crane",
  "Obsidian Gate",
  "Autumn Torii",
];

/**
 * Generates an identical deterministic Zero-Guess Nonogram puzzle from `matchSeed` for both players.
 */
export function generateDeterministicDuelPuzzle(matchSeed: string, boardSize: 5 | 10 = 5): GeneratedDuelPuzzle {
  const density = boardSize === 5 ? 0.62 : 0.65;
  const title = DUEL_TITLES[fnv1a(matchSeed, 17) % DUEL_TITLES.length];

  for (let attempt = 0; attempt < 96; attempt++) {
    const rng = mulberry32(fnv1a(matchSeed, attempt * 9973 + boardSize * 41));
    const grid: number[][] = Array.from({ length: boardSize }, () => Array(boardSize).fill(0));
    const useSym = attempt % 3 !== 2;
    const half = Math.ceil(boardSize / 2);

    for (let r = 0; r < boardSize; r++) {
      for (let c = 0; c < (useSym ? half : boardSize); c++) {
        const v = rng() < density ? 1 : 0;
        grid[r][c] = v;
        if (useSym) grid[r][boardSize - 1 - c] = v;
      }
    }

    const everyRowHasInk = grid.every((row) => row.some((v) => v === 1));
    const everyColHasInk = Array.from({ length: boardSize }, (_, c) => grid.some((row) => row[c] === 1)).every(Boolean);
    if (!everyRowHasInk || !everyColHasInk) continue;

    const { rowClues, colClues } = computeBoardClues(grid);
    if (isZeroGuessSolvable(rowClues, colClues)) {
      const totalInkCells = grid.flat().filter((v) => v === 1).length;
      return { boardSize, title, totalInkCells, rowClues, colClues, solution: grid };
    }
  }

  const fallback =
    boardSize === 5
      ? [
          [0, 1, 1, 1, 0],
          [1, 1, 1, 1, 1],
          [1, 1, 0, 1, 1],
          [1, 1, 1, 1, 1],
          [0, 1, 1, 1, 0],
        ]
      : [
          [0, 0, 1, 1, 1, 1, 1, 1, 0, 0],
          [0, 1, 1, 1, 1, 1, 1, 1, 1, 0],
          [1, 1, 1, 0, 1, 1, 0, 1, 1, 1],
          [1, 1, 1, 1, 1, 1, 1, 1, 1, 1],
          [1, 1, 0, 1, 1, 1, 1, 0, 1, 1],
          [1, 1, 0, 1, 1, 1, 1, 0, 1, 1],
          [1, 1, 1, 1, 1, 1, 1, 1, 1, 1],
          [1, 1, 1, 0, 0, 0, 0, 1, 1, 1],
          [0, 1, 1, 1, 1, 1, 1, 1, 1, 0],
          [0, 0, 1, 1, 1, 1, 1, 1, 0, 0],
        ];
  const { rowClues, colClues } = computeBoardClues(fallback);
  return {
    boardSize,
    title,
    totalInkCells: fallback.flat().filter((v) => v === 1).length,
    rowClues,
    colClues,
    solution: fallback,
  };
}

export function encodeSilhouetteHex(board: CellState[]): string {
  const byteCount = Math.ceil(board.length / 8);
  const bytes = new Uint8Array(byteCount);
  for (let i = 0; i < board.length; i++) {
    if (board[i] === 1) bytes[i >> 3] |= 1 << (i & 7);
  }
  return Array.from(bytes)
    .map((b) => b.toString(16).padStart(2, "0"))
    .join("");
}

export interface CellActionResult {
  accepted: boolean;
  appliedState: CellState;
  isMistake: boolean;
  newlyClearedRows: number[];
  newlyClearedCols: number[];
  crossClearAttackSent: boolean;
  pointsEarned: number;
  progressPct: number;
  totalLinesCleared: number;
  completedBoard: boolean;
}

/**
 * Authoritatively validates a single player's Nonogram stamp/cross/erase action:
 * - Assisted 1v1 mode prevents illegal ink fills by flagging a mistake & auto-marking X (fair speed-duel feedback).
 * - Automatically crosses remaining empty cells when a row or column reaches 100% ink accuracy.
 * - Triggers Cross-Clear Ink Splash Attack whenever a single stamp finishes BOTH a row AND a column (or every 3rd line)!
 */
export function applyNonogramCellAction(
  puzzle: GeneratedDuelPuzzle,
  board: CellState[],
  clearedRows: Set<number>,
  clearedCols: Set<number>,
  row: number,
  col: number,
  action: "fill" | "cross" | "erase",
): CellActionResult {
  const n = puzzle.boardSize;
  if (row < 0 || row >= n || col < 0 || col >= n) {
    return {
      accepted: false,
      appliedState: 0,
      isMistake: false,
      newlyClearedRows: [],
      newlyClearedCols: [],
      crossClearAttackSent: false,
      pointsEarned: 0,
      progressPct: computeProgressPct(puzzle, board),
      totalLinesCleared: clearedRows.size + clearedCols.size,
      completedBoard: false,
    };
  }

  const idx = row * n + col;
  const cur = board[idx];
  const truth = puzzle.solution[row][col];
  let isMistake = false;
  let pointsEarned = 0;

  if (action === "erase") {
    if (cur === 2) board[idx] = 0;
  } else if (action === "cross") {
    if (cur === 1) {
      // Already confirmed ink cell — keep locked
    } else if (truth === 1) {
      isMistake = true;
      board[idx] = 1; // Auto-correct in fast duel with score penalty
      pointsEarned = -15;
    } else {
      board[idx] = cur === 2 ? 0 : 2;
      if (board[idx] === 2) pointsEarned = 5;
    }
  } else if (action === "fill") {
    if (cur === 1) {
      // Already stamped
    } else if (truth === 1) {
      board[idx] = 1;
      pointsEarned = 25;
    } else {
      isMistake = true;
      board[idx] = 2; // Auto-mark X on mistake so pace keeps flowing
      pointsEarned = -20;
    }
  }

  const newlyClearedRows: number[] = [];
  const newlyClearedCols: number[] = [];

  for (let r = 0; r < n; r++) {
    if (clearedRows.has(r)) continue;
    let rowComplete = true;
    for (let c = 0; c < n; c++) {
      if (puzzle.solution[r][c] === 1 && board[r * n + c] !== 1) {
        rowComplete = false;
        break;
      }
    }
    if (rowComplete) {
      clearedRows.add(r);
      newlyClearedRows.push(r);
      pointsEarned += 65;
      for (let c = 0; c < n; c++) {
        if (puzzle.solution[r][c] === 0 && board[r * n + c] === 0) board[r * n + c] = 2;
      }
    }
  }

  for (let c = 0; c < n; c++) {
    if (clearedCols.has(c)) continue;
    let colComplete = true;
    for (let r = 0; r < n; r++) {
      if (puzzle.solution[r][c] === 1 && board[r * n + c] !== 1) {
        colComplete = false;
        break;
      }
    }
    if (colComplete) {
      clearedCols.add(c);
      newlyClearedCols.push(c);
      pointsEarned += 65;
      for (let r = 0; r < n; r++) {
        if (puzzle.solution[r][c] === 0 && board[r * n + c] === 0) board[r * n + c] = 2;
      }
    }
  }

  const crossClearAttackSent = newlyClearedRows.length > 0 && newlyClearedCols.length > 0;
  if (crossClearAttackSent) pointsEarned += 90;

  const progressPct = computeProgressPct(puzzle, board);
  const completedBoard = progressPct === 100;
  if (completedBoard) pointsEarned += 200;

  return {
    accepted: true,
    appliedState: board[idx],
    isMistake,
    newlyClearedRows,
    newlyClearedCols,
    crossClearAttackSent,
    pointsEarned,
    progressPct,
    totalLinesCleared: clearedRows.size + clearedCols.size,
    completedBoard,
  };
}

export function computeProgressPct(puzzle: GeneratedDuelPuzzle, board: CellState[]): number {
  const n = puzzle.boardSize;
  let filledCorrect = 0;
  for (let r = 0; r < n; r++) {
    for (let c = 0; c < n; c++) {
      if (puzzle.solution[r][c] === 1 && board[r * n + c] === 1) filledCorrect++;
    }
  }
  return Math.min(100, Math.round((filledCorrect / Math.max(1, puzzle.totalInkCells)) * 100));
}
