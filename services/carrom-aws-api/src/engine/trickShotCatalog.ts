import { PieceKind, TrickShotDefinition } from "./carromEngine.js";

/**
 * 20 Curated Deterministic Offline Trick-Shot Saga Puzzles
 * 1:1 Parity with Unity C# `CarromTrickShotCatalog.cs`.
 */
export const TRICK_SHOT_CATALOG: ReadonlyArray<TrickShotDefinition> = [
  // Chapter 1: Fundamentals & Clean Cuts (Levels 1-7)
  {
    id: 1, chapter: 1, title: "Direct Top-Right", parShots: 1, maxShots: 2, coinReward: 60, requireQueenCover: false,
    pieces: [{ kind: PieceKind.White, x: 250_000n, y: 250_000n }],
  },
  {
    id: 2, chapter: 1, title: "Mirror Diagonal", parShots: 1, maxShots: 2, coinReward: 60, requireQueenCover: false,
    pieces: [{ kind: PieceKind.White, x: -240_000n, y: 240_000n }],
  },
  {
    id: 3, chapter: 1, title: "Center Tap Cut", parShots: 1, maxShots: 2, coinReward: 75, requireQueenCover: false,
    pieces: [{ kind: PieceKind.White, x: 140_000n, y: 140_000n }],
  },
  {
    id: 4, chapter: 1, title: "Twin Corner Sweep", parShots: 2, maxShots: 3, coinReward: 90, requireQueenCover: false,
    pieces: [
      { kind: PieceKind.White, x: -250_000n, y: 250_000n },
      { kind: PieceKind.White, x: 250_000n, y: 250_000n },
    ],
  },
  {
    id: 5, chapter: 1, title: "Straight Train", parShots: 1, maxShots: 2, coinReward: 100, requireQueenCover: false,
    pieces: [
      { kind: PieceKind.White, x: 260_000n, y: 260_000n },
      { kind: PieceKind.White, x: 320_000n, y: 320_000n },
    ],
  },
  {
    id: 6, chapter: 1, title: "Back-Pocket Cut", parShots: 1, maxShots: 3, coinReward: 110, requireQueenCover: false,
    pieces: [{ kind: PieceKind.White, x: 330_000n, y: -330_000n }],
  },
  {
    id: 7, chapter: 1, title: "Triad Formation", parShots: 2, maxShots: 4, coinReward: 120, requireQueenCover: false,
    pieces: [
      { kind: PieceKind.White, x: -220_000n, y: 220_000n },
      { kind: PieceKind.White, x: 0n, y: 180_000n },
      { kind: PieceKind.White, x: 220_000n, y: 220_000n },
    ],
  },

  // Chapter 2: Cushion Mastery & Queen Covers (Levels 8-14)
  {
    id: 8, chapter: 2, title: "Top Rail Rebound", parShots: 1, maxShots: 3, coinReward: 130, requireQueenCover: false,
    pieces: [{ kind: PieceKind.White, x: 350_000n, y: -220_000n }],
  },
  {
    id: 9, chapter: 2, title: "Queen First Cover", parShots: 2, maxShots: 3, coinReward: 140, requireQueenCover: true,
    pieces: [
      { kind: PieceKind.Queen, x: -240_000n, y: 240_000n },
      { kind: PieceKind.White, x: 240_000n, y: 240_000n },
    ],
  },
  {
    id: 10, chapter: 2, title: "Side Wall Bank", parShots: 1, maxShots: 3, coinReward: 150, requireQueenCover: false,
    pieces: [{ kind: PieceKind.White, x: -340_000n, y: -200_000n }],
  },
  {
    id: 11, chapter: 2, title: "Bank Shot Basics", parShots: 1, maxShots: 3, coinReward: 150, requireQueenCover: false,
    pieces: [{ kind: PieceKind.White, x: 310_000n, y: 80_000n }],
  },
  {
    id: 12, chapter: 2, title: "Corner Cut Pocket", parShots: 2, maxShots: 4, coinReward: 160, requireQueenCover: false,
    pieces: [
      { kind: PieceKind.White, x: 340_000n, y: 310_000n },
      { kind: PieceKind.White, x: -340_000n, y: 310_000n },
    ],
  },
  {
    id: 13, chapter: 2, title: "Crimson Cover Drill", parShots: 2, maxShots: 4, coinReward: 180, requireQueenCover: true,
    pieces: [
      { kind: PieceKind.Queen, x: 0n, y: 0n },
      { kind: PieceKind.White, x: 200_000n, y: 200_000n },
      { kind: PieceKind.White, x: -200_000n, y: 200_000n },
    ],
  },
  {
    id: 14, chapter: 2, title: "Double Cushion Cover", parShots: 2, maxShots: 4, coinReward: 200, requireQueenCover: true,
    pieces: [
      { kind: PieceKind.Queen, x: 180_000n, y: 180_000n },
      { kind: PieceKind.White, x: 300_000n, y: -260_000n },
    ],
  },

  // Chapter 3: Grandmaster Splits & Cascades (Levels 15-20)
  {
    id: 15, chapter: 3, title: "Twin Split Pocket", parShots: 1, maxShots: 3, coinReward: 220, requireQueenCover: false,
    pieces: [
      { kind: PieceKind.White, x: -28_000n, y: 140_000n },
      { kind: PieceKind.White, x: 28_000n, y: 140_000n },
    ],
  },
  {
    id: 16, chapter: 3, title: "Club Ustad Queen", parShots: 2, maxShots: 4, coinReward: 250, requireQueenCover: true,
    pieces: [
      { kind: PieceKind.Queen, x: 0n, y: 120_000n },
      { kind: PieceKind.White, x: -160_000n, y: 280_000n },
      { kind: PieceKind.White, x: 160_000n, y: 280_000n },
    ],
  },
  {
    id: 17, chapter: 3, title: "Four-Corner Compass", parShots: 3, maxShots: 5, coinReward: 280, requireQueenCover: false,
    pieces: [
      { kind: PieceKind.White, x: -290_000n, y: -290_000n },
      { kind: PieceKind.White, x: 290_000n, y: -290_000n },
      { kind: PieceKind.White, x: 290_000n, y: 290_000n },
      { kind: PieceKind.White, x: -290_000n, y: 290_000n },
    ],
  },
  {
    id: 18, chapter: 3, title: "Center Rose Break", parShots: 3, maxShots: 5, coinReward: 320, requireQueenCover: true,
    pieces: [
      { kind: PieceKind.Queen, x: 0n, y: 0n },
      { kind: PieceKind.White, x: 0n, y: -55_000n },
      { kind: PieceKind.White, x: 48_000n, y: 28_000n },
      { kind: PieceKind.White, x: -48_000n, y: 28_000n },
    ],
  },
  {
    id: 19, chapter: 3, title: "Diagonal Gauntlet", parShots: 3, maxShots: 5, coinReward: 350, requireQueenCover: false,
    pieces: [
      { kind: PieceKind.White, x: -260_000n, y: 260_000n },
      { kind: PieceKind.White, x: -120_000n, y: 120_000n },
      { kind: PieceKind.White, x: 120_000n, y: 120_000n },
      { kind: PieceKind.White, x: 260_000n, y: 260_000n },
    ],
  },
  {
    id: 20, chapter: 3, title: "Championship Break Finale", parShots: 3, maxShots: 6, coinReward: 500, requireQueenCover: true,
    pieces: [
      { kind: PieceKind.Queen, x: 0n, y: 0n },
      { kind: PieceKind.White, x: -240_000n, y: 240_000n },
      { kind: PieceKind.White, x: 240_000n, y: 240_000n },
      { kind: PieceKind.White, x: -240_000n, y: -240_000n },
      { kind: PieceKind.White, x: 240_000n, y: -240_000n },
    ],
  },
];

export function getTrickShotById(id: number): TrickShotDefinition | undefined {
  return TRICK_SHOT_CATALOG.find((t) => t.id === id);
}
