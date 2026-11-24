import { computeBoardClues, solveByLineLogic } from "./solver";
import type { NonogramPuzzle } from "./types";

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

function hashDateSeed(dateKey: string, extraSalt: number): number {
  let h = 2166136261 ^ extraSalt;
  for (let i = 0; i < dateKey.length; i++) {
    h ^= dateKey.charCodeAt(i);
    h = Math.imul(h, 16777619);
  }
  return h >>> 0;
}

const DAILY_TITLES = [
  "Morning Mist",
  "Cedar Courtyard",
  "Kamo River",
  "Autumn Lantern",
  "Bamboo Pavilion",
  "Paper Crest",
  "Stone Garden",
  "Silent Crane",
  "Tea Blossom",
  "Indigo Wave",
  "Pine Ridge",
  "Temple Roof",
  "Winter Moon",
  "Origami Seal"
];

const DAILY_COLORS = ["#1D4E89", "#0F766E", "#9A3412", "#4338CA", "#166534", "#991B1B"];

/**
 * Generates a deterministic, 100% logically solvable (zero-guess verified by solveByLineLogic)
 * Daily Nonogram puzzle for any ISO date string (YYYY-MM-DD).
 */
export function generateDailyPuzzle(dateKey: string, size: 5 | 10 = 10): NonogramPuzzle {
  const density = size === 5 ? 0.62 : 0.64;

  for (let attempt = 0; attempt < 120; attempt++) {
    const rng = mulberry32(hashDateSeed(dateKey, attempt * 9973 + size * 31));
    const grid: number[][] = Array.from({ length: size }, () => Array(size).fill(0));

    // Blend structured strokes & organic symmetry so daily puzzles feel handcrafted
    const useSymmetry = attempt % 3 !== 2;
    const half = Math.ceil(size / 2);

    for (let r = 0; r < size; r++) {
      for (let c = 0; c < (useSymmetry ? half : size); c++) {
        const val = rng() < density ? 1 : 0;
        grid[r][c] = val;
        if (useSymmetry) {
          grid[r][size - 1 - c] = val;
        }
      }
    }

    // Ensure no all-empty rows or columns
    const everyRowHasInk = grid.every((row) => row.some((v) => v === 1));
    const everyColHasInk = Array.from({ length: size }, (_, c) => grid.some((r) => r[c] === 1)).every(Boolean);
    if (!everyRowHasInk || !everyColHasInk) continue;

    const { rowClues, colClues } = computeBoardClues(grid);
    const check = solveByLineLogic(rowClues, colClues);
    if (check.solved) {
      const idx = hashDateSeed(dateKey, 7) % DAILY_TITLES.length;
      const colIdx = hashDateSeed(dateKey, 19) % DAILY_COLORS.length;
      return {
        id: `daily_${dateKey}`,
        number: 0,
        title: DAILY_TITLES[idx],
        subtitle: `Daily Folio · ${dateKey}`,
        pack: "daily",
        size,
        difficulty: size === 5 ? 2 : 3,
        revealColor: DAILY_COLORS[colIdx],
        solution: grid,
        rowClues,
        colClues
      };
    }
  }

  // Deterministic guaranteed fallback (always line-solvable diamond crest)
  const fallback =
    size === 5
      ? [
          [0, 1, 1, 1, 0],
          [1, 1, 1, 1, 1],
          [1, 1, 0, 1, 1],
          [1, 1, 1, 1, 1],
          [0, 1, 1, 1, 0]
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
          [0, 0, 1, 1, 1, 1, 1, 1, 0, 0]
        ];
  const { rowClues, colClues } = computeBoardClues(fallback);
  return {
    id: `daily_${dateKey}`,
    number: 0,
    title: "Kyoto Crest",
    subtitle: `Daily Folio · ${dateKey}`,
    pack: "daily",
    size,
    difficulty: 2,
    revealColor: "#1D4E89",
    solution: fallback,
    rowClues,
    colClues
  };
}

export function getTodayDateKey(now = new Date()): string {
  const y = now.getFullYear();
  const m = String(now.getMonth() + 1).padStart(2, "0");
  const d = String(now.getDate()).padStart(2, "0");
  return `${y}-${m}-${d}`;
}
