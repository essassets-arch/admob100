import type { CellState, DeductiveHint } from "./types";

/**
 * Computes classic Nonogram clues for a single binary row or column.
 * Returns [0] for a completely blank line.
 */
export function computeLineClues(line: number[]): number[] {
  const clues: number[] = [];
  let run = 0;
  for (let i = 0; i < line.length; i++) {
    if (line[i] === 1) {
      run++;
    } else if (run > 0) {
      clues.push(run);
      run = 0;
    }
  }
  if (run > 0) clues.push(run);
  return clues.length > 0 ? clues : [0];
}

export function computeBoardClues(solution: number[][]): {
  rowClues: number[][];
  colClues: number[][];
} {
  const rows = solution.length;
  const cols = solution[0]?.length ?? 0;
  const rowClues = solution.map((r) => computeLineClues(r));
  const colClues: number[][] = [];
  for (let c = 0; c < cols; c++) {
    const col: number[] = [];
    for (let r = 0; r < rows; r++) col.push(solution[r][c]);
    colClues.push(computeLineClues(col));
  }
  return { rowClues, colClues };
}

/**
 * Checks if a player's current line (CellState[]) matches the target clues.
 */
export function isLineSatisfied(line: CellState[], clues: number[]): boolean {
  const filledRuns = computeLineClues(line.map((v) => (v === 1 ? 1 : 0)));
  if (filledRuns.length !== clues.length) return false;
  for (let i = 0; i < clues.length; i++) {
    if (filledRuns[i] !== clues[i]) return false;
  }
  return true;
}

/**
 * Uses dynamic-programming reachability to compute all mathematically forced cells
 * on a single line given its clues and already-known cells (0 unknown, 1 filled, 2 empty).
 * Runs in O(N * K) — instant even on 15x15 and 20x20 boards!
 */
export function deduceLineForcedCells(
  clues: number[],
  currentLine: CellState[]
): { possible: boolean; forced: CellState[] } {
  const n = currentLine.length;
  const effectiveClues = clues.length === 1 && clues[0] === 0 ? [] : clues;
  const k = effectiveClues.length;

  // Prefix sums for fast range checks: can place filled block [a..b] if no 2 inside;
  // can place empty gap [a..b] if no 1 inside.
  const crossPrefix = new Int32Array(n + 1);
  const fillPrefix = new Int32Array(n + 1);
  for (let i = 0; i < n; i++) {
    crossPrefix[i + 1] = crossPrefix[i] + (currentLine[i] === 2 ? 1 : 0);
    fillPrefix[i + 1] = fillPrefix[i] + (currentLine[i] === 1 ? 1 : 0);
  }
  const hasCross = (l: number, r: number) => crossPrefix[r] - crossPrefix[l] > 0;
  const hasFill = (l: number, r: number) => fillPrefix[r] - fillPrefix[l] > 0;

  // memo[pos][clueIdx]: 0 unknown, 1 possible, -1 impossible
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

    // Option A: leave pos empty (if pos < n and not forced fill)
    if (pos < n && currentLine[pos] !== 1) {
      if (solve(pos + 1, ci)) ok = true;
    }

    // Option B: place block ci starting at pos
    if (pos + len <= n && !hasCross(pos, pos + len)) {
      const nextPos = pos + len;
      if (nextPos === n) {
        if (solve(n, ci + 1)) ok = true;
      } else if (currentLine[nextPos] !== 1) {
        if (solve(nextPos + 1, ci + 1)) ok = true;
      }
    }

    memo[pos][ci] = ok ? 1 : -1;
    return ok;
  }

  if (!solve(0, 0)) {
    return { possible: false, forced: [...currentLine] };
  }

  // Reconstruct reachability to mark which cells can be empty or filled in at least one valid solution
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

/**
 * Verifies whether a puzzle is 100% logically solvable by iterative line deduction
 * without ANY guessing or bifurcation.
 */
export function solveByLineLogic(
  rowClues: number[][],
  colClues: number[][]
): { solved: boolean; board: CellState[][]; iterations: number } {
  const rows = rowClues.length;
  const cols = colClues.length;
  const board: CellState[][] = Array.from({ length: rows }, () =>
    Array.from({ length: cols }, () => 0 as CellState)
  );

  let changed = true;
  let iterations = 0;
  const maxIterations = rows * cols + 10;

  while (changed && iterations < maxIterations) {
    changed = false;
    iterations++;

    for (let r = 0; r < rows; r++) {
      const res = deduceLineForcedCells(rowClues[r], board[r]);
      if (!res.possible) return { solved: false, board, iterations };
      for (let c = 0; c < cols; c++) {
        if (board[r][c] === 0 && res.forced[c] !== 0) {
          board[r][c] = res.forced[c];
          changed = true;
        }
      }
    }

    for (let c = 0; c < cols; c++) {
      const colLine = board.map((row) => row[c]);
      const res = deduceLineForcedCells(colClues[c], colLine);
      if (!res.possible) return { solved: false, board, iterations };
      for (let r = 0; r < rows; r++) {
        if (board[r][c] === 0 && res.forced[r] !== 0) {
          board[r][c] = res.forced[r];
          changed = true;
        }
      }
    }
  }

  const solved = board.every((row) => row.every((cell) => cell !== 0));
  return { solved, board, iterations };
}

/**
 * Finds the best mathematically forced next cell on the player's live board
 * and generates a clear Kyoto-magazine-style logical explanation.
 */
export function findSmartDeductiveHint(
  currentBoard: CellState[][],
  solution: number[][],
  rowClues: number[][],
  colClues: number[][]
): DeductiveHint | null {
  const rows = solution.length;
  const cols = solution[0].length;

  // Prefer finding a forced INK FILL (1) first, then forced CROSS (2)
  let fallbackCross: DeductiveHint | null = null;

  for (let r = 0; r < rows; r++) {
    const res = deduceLineForcedCells(rowClues[r], currentBoard[r]);
    if (!res.possible) continue;
    for (let c = 0; c < cols; c++) {
      if (currentBoard[r][c] === 0 && res.forced[c] !== 0) {
        const clueText = rowClues[r].join(" ");
        const hint: DeductiveHint = {
          row: r,
          col: c,
          expectedState: res.forced[c] as 1 | 2,
          axis: "row",
          lineIndex: r,
          clueText,
          explanation:
            res.forced[c] === 1
              ? `Row ${r + 1} (clue "${clueText}") mathematically guarantees square (R${r + 1}, C${c + 1}) must be Ink Filled by overlap deduction.`
              : `Row ${r + 1} (clue "${clueText}") rules out square (R${r + 1}, C${c + 1}) — it must be Crossed Out.`
        };
        if (res.forced[c] === 1) return hint;
        if (!fallbackCross) fallbackCross = hint;
      }
    }
  }

  for (let c = 0; c < cols; c++) {
    const colLine = currentBoard.map((row) => row[c]);
    const res = deduceLineForcedCells(colClues[c], colLine);
    if (!res.possible) continue;
    for (let r = 0; r < rows; r++) {
      if (currentBoard[r][c] === 0 && res.forced[r] !== 0) {
        const clueText = colClues[c].join(" ");
        const hint: DeductiveHint = {
          row: r,
          col: c,
          expectedState: res.forced[r] as 1 | 2,
          axis: "col",
          lineIndex: c,
          clueText,
          explanation:
            res.forced[r] === 1
              ? `Column ${c + 1} (clue "${clueText}") mathematically forces square (R${r + 1}, C${c + 1}) to be Ink Filled.`
              : `Column ${c + 1} (clue "${clueText}") proves square (R${r + 1}, C${c + 1}) cannot hold ink — mark it Crossed.`
        };
        if (res.forced[r] === 1) return hint;
        if (!fallbackCross) fallbackCross = hint;
      }
    }
  }

  if (fallbackCross) return fallbackCross;

  // Fallback if user has an unmarked contradiction in pure-logic mode: guide toward the first unrevealed solution fill
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      if (solution[r][c] === 1 && currentBoard[r][c] !== 1) {
        return {
          row: r,
          col: c,
          expectedState: 1,
          axis: "row",
          lineIndex: r,
          clueText: rowClues[r].join(" "),
          explanation: `Check Row ${r + 1} ("${rowClues[r].join(" ")}") — square (R${r + 1}, C${c + 1}) belongs to the artwork.`
        };
      }
    }
  }

  return null;
}
