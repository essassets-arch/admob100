export type CellMark = 0 | 1 | 2; // 0 = Blank, 1 = InkFill, 2 = CrossOut

export interface PublicPuzzlePayload {
  puzzleId: string;
  title: string;
  size: number;
  totalInkCells: number;
  logicPasses: number;
  difficultyScore: number;
  difficultyTier: string;
  revealAccentHex: string;
  rowClues: number[][];
  colClues: number[][];
  rowCluesSerialized: string[];
  colCluesSerialized: string[];
}

export interface AuthoritativePuzzle extends PublicPuzzlePayload {
  /** Strictly server-only! NEVER serialized to clients in Ranked 1v1 or Room Race. */
  solution: number[][];
}

export interface MoveOutcome {
  accepted: boolean;
  boardChanged: boolean;
  isMistake: boolean;
  appliedMark: CellMark;
  newlyClearedRows: number;
  newlyClearedCols: number;
  clearedRowIndices: number[];
  clearedColIndices: number[];
  triggeredCrossClearInkSplash: boolean;
  pointsEarned: number;
  progressPct: number;
  completedBoard: boolean;
}

export interface BrainSpeedReport {
  bsiScore: number;
  globalTopPercent: number;
  estimatedGlobalRank: number;
  speedBadge: string;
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

const REVEAL_PALETTE = [
  "#2563EB",
  "#059669",
  "#F59E0B",
  "#EC4899",
  "#7C3AED",
  "#0284C7",
  "#F97316",
  "#DC2626",
  "#0D9488",
  "#4338CA",
];

function fnv1a(input: string, salt = 0): number {
  let h = (2166136261 ^ salt) >>> 0;
  for (let i = 0; i < input.length; i++) {
    h ^= input.charCodeAt(i);
    h = Math.imul(h, 16777619) >>> 0;
  }
  return h >>> 0;
}

function mulberry32(seed: number): () => number {
  let state = seed >>> 0;
  return () => {
    state = (state + 0x6d2b79f5) >>> 0;
    let t = Math.imul(state ^ (state >>> 15), 1 | state);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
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

export function deduceLineForcedCells(
  clues: number[],
  currentLine: CellMark[],
): { possible: boolean; forced: CellMark[] } {
  const n = currentLine.length;
  const eff = clues.length === 1 && clues[0] === 0 ? [] : clues;
  const k = eff.length;

  const crossPre = new Int32Array(n + 1);
  const fillPre = new Int32Array(n + 1);
  for (let i = 0; i < n; i++) {
    crossPre[i + 1] = crossPre[i] + (currentLine[i] === 2 ? 1 : 0);
    fillPre[i + 1] = fillPre[i] + (currentLine[i] === 1 ? 1 : 0);
  }
  const hasCross = (l: number, r: number) => crossPre[r] - crossPre[l] > 0;
  const hasFill = (l: number, r: number) => fillPre[r] - fillPre[l] > 0;

  const memo = Array.from({ length: n + 2 }, () => new Int8Array(k + 1));
  const canFill = new Uint8Array(n);
  const canEmpty = new Uint8Array(n);

  function solve(pos: number, ci: number): boolean {
    if (pos > n) pos = n;
    const cached = memo[pos][ci];
    if (cached !== 0) return cached === 1;
    if (ci === k) {
      const okEnd = !hasFill(pos, n);
      memo[pos][ci] = okEnd ? 1 : -1;
      return okEnd;
    }
    const len = eff[ci];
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
  function mark(pos: number, ci: number): void {
    if (pos > n) pos = n;
    if (visited[pos][ci]) return;
    visited[pos][ci] = 1;
    if (ci === k) {
      for (let i = pos; i < n; i++) canEmpty[i] = 1;
      return;
    }
    const len = eff[ci];
    if (pos < n && currentLine[pos] !== 1 && solve(pos + 1, ci)) {
      canEmpty[pos] = 1;
      mark(pos + 1, ci);
    }
    if (pos + len <= n && !hasCross(pos, pos + len)) {
      const nextPos = pos + len;
      if (nextPos === n && solve(n, ci + 1)) {
        for (let i = pos; i < nextPos; i++) canFill[i] = 1;
        mark(n, ci + 1);
      } else if (nextPos < n && currentLine[nextPos] !== 1 && solve(nextPos + 1, ci + 1)) {
        for (let i = pos; i < nextPos; i++) canFill[i] = 1;
        canEmpty[nextPos] = 1;
        mark(nextPos + 1, ci + 1);
      }
    }
  }

  mark(0, 0);
  const forced: CellMark[] = currentLine.map((cur, i) => {
    if (cur !== 0) return cur;
    if (canFill[i] && !canEmpty[i]) return 1;
    if (canEmpty[i] && !canFill[i]) return 2;
    return 0;
  });
  return { possible: true, forced };
}

export function measureZeroGuessDepth(rowClues: number[][], colClues: number[][]): number {
  const n = rowClues.length;
  const board: CellMark[][] = Array.from({ length: n }, () => Array.from({ length: n }, () => 0 as CellMark));
  let changed = true;
  let iter = 0;

  while (changed && iter < n * n + 8) {
    changed = false;
    iter++;
    for (let r = 0; r < n; r++) {
      const res = deduceLineForcedCells(rowClues[r], board[r]);
      if (!res.possible) return 0;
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
      if (!res.possible) return 0;
      for (let r = 0; r < n; r++) {
        if (board[r][c] === 0 && res.forced[r] !== 0) {
          board[r][c] = res.forced[r];
          changed = true;
        }
      }
    }
  }

  for (let r = 0; r < n; r++) {
    for (let c = 0; c < n; c++) {
      if (board[r][c] === 0) return 0;
    }
  }
  return Math.max(1, iter - 1);
}

export function isZeroGuessSolvable(rowClues: number[][], colClues: number[][]): boolean {
  return measureZeroGuessDepth(rowClues, colClues) > 0;
}

export function gradeDifficulty(
  size: number,
  logicPasses: number,
  rowClues: number[][],
  colClues: number[][],
): { score: number; tier: string } {
  let splitClues = 0;
  for (const r of rowClues) if (r.length >= 2) splitClues++;
  for (const c of colClues) if (c.length >= 2) splitClues++;

  const baseSizeScore = size <= 5 ? 10 : size <= 7 ? 28 : size <= 10 ? 48 : size <= 15 ? 72 : 86;
  const score = Math.max(1, Math.min(100, baseSizeScore + Math.max(1, logicPasses) * 4 + splitClues));
  const tier =
    score <= 24
      ? "Novice"
      : score <= 42
        ? "Adept"
        : score <= 60
          ? "Tactician"
          : score <= 76
            ? "Master"
            : score <= 90
              ? "Grandmaster"
              : "Emperor";
  return { score, tier };
}

function buildAuthoritativePuzzle(
  id: string,
  title: string,
  size: number,
  grid: number[][],
  rowClues: number[][],
  colClues: number[][],
): AuthoritativePuzzle {
  let totalInkCells = 0;
  for (let r = 0; r < size; r++) {
    for (let c = 0; c < size; c++) {
      if (grid[r][c] === 1) totalInkCells++;
    }
  }
  const logicPasses = Math.max(1, measureZeroGuessDepth(rowClues, colClues));
  const { score, tier } = gradeDifficulty(size, logicPasses, rowClues, colClues);
  const revealAccentHex = REVEAL_PALETTE[fnv1a(id, 31) % REVEAL_PALETTE.length];

  return {
    puzzleId: id,
    title,
    size,
    totalInkCells,
    logicPasses,
    difficultyScore: score,
    difficultyTier: tier,
    revealAccentHex,
    rowClues,
    colClues,
    rowCluesSerialized: rowClues.map((r) => r.join(",")),
    colCluesSerialized: colClues.map((c) => c.join(",")),
    solution: grid,
  };
}

/**
 * 1:1 deterministic parity with Unity C# `NonogramSolver.GenerateDeterministicDuelPuzzle`.
 */
export function generateDeterministicDuelPuzzle(matchSeed: string, boardSize = 5): AuthoritativePuzzle {
  const density = boardSize <= 5 ? 0.62 : 0.65;
  const title = DUEL_TITLES[fnv1a(matchSeed, 17) % DUEL_TITLES.length];

  for (let attempt = 0; attempt < 96; attempt++) {
    const nextRand = mulberry32(fnv1a(matchSeed, (attempt * 9973 + boardSize * 41) >>> 0));
    const grid: number[][] = Array.from({ length: boardSize }, () => Array.from({ length: boardSize }, () => 0));
    const useSym = attempt % 3 !== 2;
    const half = Math.floor((boardSize + 1) / 2);

    for (let r = 0; r < boardSize; r++) {
      for (let c = 0; c < (useSym ? half : boardSize); c++) {
        const v = nextRand() < density ? 1 : 0;
        grid[r][c] = v;
        if (useSym) grid[r][boardSize - 1 - c] = v;
      }
    }

    let allValid = true;
    for (let r = 0; r < boardSize && allValid; r++) {
      if (!grid[r].some((v) => v === 1)) allValid = false;
    }
    for (let c = 0; c < boardSize && allValid; c++) {
      let any = false;
      for (let r = 0; r < boardSize; r++) if (grid[r][c] === 1) any = true;
      if (!any) allValid = false;
    }
    if (!allValid) continue;

    const { rowClues, colClues } = computeBoardClues(grid);
    if (isZeroGuessSolvable(rowClues, colClues)) {
      return buildAuthoritativePuzzle(matchSeed, title, boardSize, grid, rowClues, colClues);
    }
  }

  const fb: number[][] = Array.from({ length: boardSize }, (_, r) =>
    Array.from({ length: boardSize }, (__, c) =>
      (r === 0 || r === boardSize - 1) && (c === 0 || c === boardSize - 1) ? 0 : 1,
    ),
  );
  const { rowClues, colClues } = computeBoardClues(fb);
  return buildAuthoritativePuzzle(matchSeed, title, boardSize, fb, rowClues, colClues);
}

export function stripSolutionForClient(puzzle: AuthoritativePuzzle): PublicPuzzlePayload {
  const { solution: _hidden, ...publicOnly } = puzzle;
  return publicOnly;
}

export function applyAuthoritativeMove(
  puzzle: AuthoritativePuzzle,
  board: CellMark[],
  clearedRows: Set<number>,
  clearedCols: Set<number>,
  row: number,
  col: number,
  isFill: boolean,
  scoredCrossCells?: Set<number>,
): MoveOutcome {
  const n = puzzle.size;
  if (row < 0 || row >= n || col < 0 || col >= n) {
    return {
      accepted: false,
      boardChanged: false,
      isMistake: false,
      appliedMark: 0,
      newlyClearedRows: 0,
      newlyClearedCols: 0,
      clearedRowIndices: [],
      clearedColIndices: [],
      triggeredCrossClearInkSplash: false,
      pointsEarned: 0,
      progressPct: 0,
      completedBoard: false,
    };
  }

  const idx = row * n + col;
  const prevMark = board[idx];
  let isMistake = false;
  let pts = 0;

  if (isFill) {
    if (puzzle.solution[row][col] === 1) {
      if (board[idx] !== 1) {
        board[idx] = 1;
        pts += 25;
      }
    } else if (board[idx] !== 2) {
      isMistake = true;
      board[idx] = 2;
      pts -= 20;
    }
  } else {
    if (board[idx] !== 1) {
      if (puzzle.solution[row][col] === 1) {
        isMistake = true;
        board[idx] = 1;
        pts -= 15;
      } else {
        board[idx] = board[idx] === 2 ? 0 : 2;
        if (board[idx] === 2 && (!scoredCrossCells || !scoredCrossCells.has(idx))) {
          scoredCrossCells?.add(idx);
          pts += 5;
        }
      }
    }
  }

  const boardChanged = board[idx] !== prevMark;
  let newRows = 0;
  let newCols = 0;
  const clearedRowIndices: number[] = [];
  const clearedColIndices: number[] = [];
  for (let r = 0; r < n; r++) {
    if (clearedRows.has(r)) continue;
    let done = true;
    for (let c = 0; c < n; c++) {
      if (puzzle.solution[r][c] === 1 && board[r * n + c] !== 1) {
        done = false;
        break;
      }
    }
    if (done) {
      clearedRows.add(r);
      clearedRowIndices.push(r);
      newRows++;
      pts += 65;
      for (let c = 0; c < n; c++) {
        if (puzzle.solution[r][c] === 0 && board[r * n + c] === 0) board[r * n + c] = 2;
      }
    }
  }

  for (let c = 0; c < n; c++) {
    if (clearedCols.has(c)) continue;
    let done = true;
    for (let r = 0; r < n; r++) {
      if (puzzle.solution[r][c] === 1 && board[r * n + c] !== 1) {
        done = false;
        break;
      }
    }
    if (done) {
      clearedCols.add(c);
      clearedColIndices.push(c);
      newCols++;
      pts += 65;
      for (let r = 0; r < n; r++) {
        if (puzzle.solution[r][c] === 0 && board[r * n + c] === 0) board[r * n + c] = 2;
      }
    }
  }

  const crossSplash = newRows > 0 && newCols > 0;
  if (crossSplash) pts += 90;

  let filled = 0;
  for (let r = 0; r < n; r++) {
    for (let c = 0; c < n; c++) {
      if (puzzle.solution[r][c] === 1 && board[r * n + c] === 1) filled++;
    }
  }
  const pct = Math.min(100, Math.round((filled * 100) / Math.max(1, puzzle.totalInkCells)));
  if (pct === 100 && boardChanged) pts += 200;

  return {
    accepted: true,
    boardChanged,
    isMistake,
    appliedMark: board[idx],
    newlyClearedRows: newRows,
    newlyClearedCols: newCols,
    clearedRowIndices,
    clearedColIndices,
    triggeredCrossClearInkSplash: crossSplash,
    pointsEarned: pts,
    progressPct: pct,
    completedBoard: pct === 100,
  };
}

export function buildBrainSpeedReportFromScore(bsiScore: number, speedBadgeOverride?: string): BrainSpeedReport {
  const bsi = Math.round(Math.max(55, Math.min(198, bsiScore)));
  const z = (bsi - 105) / 22;
  const topPctRaw = 50 * Math.exp(-0.72 * Math.max(0, z) * Math.max(0, z) - 0.55 * z);
  const globalTopPercent = Math.round(Math.max(0.1, Math.min(99, topPctRaw)) * 10) / 10;
  const estimatedGlobalRank = Math.max(1, Math.round(globalTopPercent * 1240));
  const speedBadge =
    speedBadgeOverride ??
    (bsi >= 165
      ? "GENIUS LIGHTNING"
      : bsi >= 145
        ? "GRANDMASTER MIND"
        : bsi >= 125
          ? "SHARP TACTICIAN"
          : bsi >= 105
            ? "RISING THINKER"
            : "WARMING UP");

  return { bsiScore: bsi, globalTopPercent, estimatedGlobalRank, speedBadge };
}

export function evaluateBrainSpeed(
  boardSize: number,
  difficultyScore: number,
  solveTimeSeconds: number,
  mistakes: number,
  totalInkCells: number,
  crossClears: number,
): BrainSpeedReport {
  const parSec =
    boardSize <= 5
      ? 22 + difficultyScore * 0.25
      : boardSize <= 10
        ? 68 + difficultyScore * 0.65
        : 150 + difficultyScore * 1.1;

  const effSec = Math.max(3.5, solveTimeSeconds);
  const mistakeRate = mistakes / Math.max(1, totalInkCells);
  const rawBsi = 100 + 38 * Math.log2(parSec / effSec) - 60 * mistakeRate + 4.5 * Math.min(8, crossClears);
  return buildBrainSpeedReportFromScore(rawBsi);
}

export function computeEloDelta(playerElo: number, rivalElo: number, won: boolean, kFactor = 32): number {
  const expected = 1 / (1 + Math.pow(10, (rivalElo - playerElo) / 400));
  return Math.round(kFactor * ((won ? 1 : 0) - expected));
}
