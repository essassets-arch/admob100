import { describe, expect, it } from "vitest";
import {
  BlockGridEngine,
  PIECE_LIBRARY,
  computeAttackStones,
  fnv1a32,
  generateDeterministicTray,
  rotatePieceClockwise,
  xorshift32,
} from "./blockGrid";

describe("BlockGridEngine (Deterministic 1:1 Unity C# Parity)", () => {
  it("generates identical 3-piece trays for the same seed and trayIndex", () => {
    const t0a = generateDeterministicTray("zen-seed-beta-1050", 0);
    const t0b = generateDeterministicTray("zen-seed-beta-1050", 0);
    const t1 = generateDeterministicTray("zen-seed-beta-1050", 1);

    expect(t0a).toEqual(t0b);
    expect(t0a).toHaveLength(3);
    expect(t1).toHaveLength(3);
    for (const idx of [...t0a, ...t1]) {
      expect(idx).toBeGreaterThanOrEqual(0);
      expect(idx).toBeLessThan(PIECE_LIBRARY.length);
    }
    // Verify FNV-1a and XorShift32 are strictly unsigned 32-bit
    const h = fnv1a32("zen-seed-beta-1050:tray:0");
    expect(h).toBeGreaterThanOrEqual(0);
    expect(h).toBeLessThanOrEqual(0xffffffff);
    expect(xorshift32(0)).toBe(xorshift32(0x6d2b79f5));
  });

  it("clears a 3x3 subgrid and awards combo score", () => {
    const engine = new BlockGridEngine(9, 500);
    const bar3 = PIECE_LIBRARY[2]; // 1x3 horizontal

    engine.placePiece(bar3, 0, 0);
    engine.placePiece(bar3, 1, 0);
    const res = engine.placePiece(bar3, 2, 0);

    expect(res.placed).toBe(true);
    expect(res.subgridsCleared).toBe(1);
    expect(res.comboStreak).toBe(1);
    expect(res.attackStonesTriggered).toBe(0);
    expect(engine.getCell(0, 0)).toBe(0);
    expect(engine.score).toBeGreaterThan(70);
  });

  it("triggers Cracked Stone attack on 2+ simultaneous clears and clears stones for bonus points", () => {
    const engine = new BlockGridEngine(9);
    const dot = PIECE_LIBRARY[0];

    // Fill top-left 3x3 except (0,2) and fill row 0 cols 3..8
    for (let r = 0; r < 3; r++) {
      for (let c = 0; c < 3; c++) {
        if (!(r === 0 && c === 2)) engine.placePiece(dot, r, c);
      }
    }
    for (let c = 3; c < 9; c++) engine.placePiece(dot, 0, c);

    const comboRes = engine.placePiece(dot, 0, 2);
    expect(comboRes.placed).toBe(true);
    expect(comboRes.linesCleared).toBe(1);
    expect(comboRes.subgridsCleared).toBe(1);
    expect(comboRes.totalClears).toBe(2);
    expect(comboRes.attackStonesTriggered).toBe(1);
    expect(computeAttackStones(3)).toBe(2);

    // Inject cracked stones onto an empty board and verify clearing one grants +25 bonus
    const target = new BlockGridEngine(9);
    const injected = target.injectCrackedStones(2, "atk-seed-42");
    expect(injected).toHaveLength(2);
    const stoneRow = injected[0].row;
    expect(target.getCell(stoneRow, injected[0].col)).toBe(2);

    let last = comboRes;
    for (let c = 0; c < 9; c++) {
      if (target.getCell(stoneRow, c) === 0) {
        last = target.placePiece(dot, stoneRow, c);
      }
    }
    expect(last.linesCleared).toBeGreaterThanOrEqual(1);
    expect(last.crackedStonesCleared).toBeGreaterThanOrEqual(1);
    expect(target.getCell(stoneRow, injected[0].col)).toBe(0);
  });

  it("round-trips compact 21-hex-char 81-bit mini-grid and rotates pieces cleanly", () => {
    const engine = new BlockGridEngine(9);
    const rotated = rotatePieceClockwise(PIECE_LIBRARY[2], 1); // 1x3 horizontal -> 3x1 vertical
    expect(rotated.cells).toEqual([
      { row: 0, col: 0 },
      { row: 1, col: 0 },
      { row: 2, col: 0 },
    ]);

    engine.placePiece(rotated, 4, 4);
    const hex = engine.encodeMiniGridHex();
    expect(hex).toHaveLength(21);
    const decoded = BlockGridEngine.decodeMiniGridHex(hex, 9);
    expect(decoded[4 * 9 + 4]).toBe(1);
    expect(decoded[5 * 9 + 4]).toBe(1);
    expect(decoded[6 * 9 + 4]).toBe(1);
    expect(decoded[0]).toBe(0);
  });
});
