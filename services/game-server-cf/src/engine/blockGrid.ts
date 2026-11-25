/**
 * 1:1 Deterministic TypeScript mirror of Unity C# `Emperor.BlockGridZen.BlockGridEngine`.
 *
 * Cross-language guarantees:
 * - Identical 12-piece library ordering & cell coordinates.
 * - Identical FNV-1a 32-bit + XorShift32 PRNG so Unity 6 and Cloudflare MatchRoomDO
 *   generate byte-for-byte identical 3-piece trays for any `matchSeed` and `trayIndex`.
 * - Cell states: 0 = empty, 1 = player block, 2 = cracked stone attack block.
 * - Clearing 2+ total units (rows + cols + 3x3 subgrids) in one move sends 1..2 Cracked Stone
 *   blocks onto the opponent's grid.
 */

export interface CellCoord {
  readonly row: number;
  readonly col: number;
}

export interface BlockPiece {
  readonly id: string;
  readonly cells: readonly CellCoord[];
}

export interface PlacementOutcome {
  readonly placed: boolean;
  readonly linesCleared: number;
  readonly subgridsCleared: number;
  readonly totalClears: number;
  readonly pointsEarned: number;
  readonly comboStreak: number;
  readonly attackStonesTriggered: number;
  readonly crackedStonesCleared: number;
  readonly sagaGoalReached: boolean;
}

export const GRID_SIZE_DUEL = 9;

export const PIECE_LIBRARY: readonly BlockPiece[] = [
  { id: "dot", cells: [{ row: 0, col: 0 }] },
  { id: "bar2h", cells: [{ row: 0, col: 0 }, { row: 0, col: 1 }] },
  { id: "bar3h", cells: [{ row: 0, col: 0 }, { row: 0, col: 1 }, { row: 0, col: 2 }] },
  { id: "bar4h", cells: [{ row: 0, col: 0 }, { row: 0, col: 1 }, { row: 0, col: 2 }, { row: 0, col: 3 }] },
  { id: "bar3v", cells: [{ row: 0, col: 0 }, { row: 1, col: 0 }, { row: 2, col: 0 }] },
  { id: "sq2", cells: [{ row: 0, col: 0 }, { row: 0, col: 1 }, { row: 1, col: 0 }, { row: 1, col: 1 }] },
  { id: "l3", cells: [{ row: 0, col: 0 }, { row: 1, col: 0 }, { row: 1, col: 1 }] },
  { id: "l4", cells: [{ row: 0, col: 0 }, { row: 1, col: 0 }, { row: 2, col: 0 }, { row: 2, col: 1 }] },
  { id: "t4", cells: [{ row: 0, col: 0 }, { row: 0, col: 1 }, { row: 0, col: 2 }, { row: 1, col: 1 }] },
  { id: "z4", cells: [{ row: 0, col: 0 }, { row: 0, col: 1 }, { row: 1, col: 1 }, { row: 1, col: 2 }] },
  {
    id: "sq3",
    cells: [
      { row: 0, col: 0 }, { row: 0, col: 1 }, { row: 0, col: 2 },
      { row: 1, col: 0 }, { row: 1, col: 1 }, { row: 1, col: 2 },
      { row: 2, col: 0 }, { row: 2, col: 1 }, { row: 2, col: 2 },
    ],
  },
  {
    id: "plus5",
    cells: [
      { row: 0, col: 1 },
      { row: 1, col: 0 }, { row: 1, col: 1 }, { row: 1, col: 2 },
      { row: 2, col: 1 },
    ],
  },
];

export function fnv1a32(input: string): number {
  let h = 2166136261 >>> 0;
  for (let i = 0; i < input.length; i++) {
    h ^= input.charCodeAt(i);
    h = Math.imul(h, 16777619) >>> 0;
  }
  return h >>> 0;
}

export function xorshift32(state: number): number {
  let x = (state >>> 0) || 0x6d2b79f5;
  x ^= (x << 13) >>> 0;
  x ^= x >>> 17;
  x ^= (x << 5) >>> 0;
  return x >>> 0;
}

export function rotatePieceClockwise(piece: BlockPiece, turns = 1): BlockPiece {
  const normTurns = ((turns % 4) + 4) % 4;
  if (normTurns === 0) return piece;
  let current: CellCoord[] = piece.cells.map((c) => ({ row: c.row, col: c.col }));
  for (let t = 0; t < normTurns; t++) {
    let maxR = 0;
    for (const c of current) if (c.row > maxR) maxR = c.row;
    const rotated = current.map((c) => ({ row: c.col, col: maxR - c.row }));
    let minR = Number.MAX_SAFE_INTEGER;
    let minC = Number.MAX_SAFE_INTEGER;
    for (const c of rotated) {
      if (c.row < minR) minR = c.row;
      if (c.col < minC) minC = c.col;
    }
    current = rotated.map((c) => ({ row: c.row - minR, col: c.col - minC }));
  }
  return { id: `${piece.id}_r${normTurns}`, cells: current };
}

/**
 * Generates an identical 3-piece tray for any (matchSeed, trayIndex) across server & Unity 6.
 */
export function generateDeterministicTray(matchSeed: string, trayIndex: number): number[] {
  let s = fnv1a32(`${matchSeed}:tray:${trayIndex}`);
  const indices: number[] = [];
  for (let i = 0; i < 3; i++) {
    s = xorshift32(s);
    indices.push(s % PIECE_LIBRARY.length);
  }
  return indices;
}

export function computeAttackStones(totalClears: number): number {
  if (totalClears >= 3) return 2;
  if (totalClears >= 2) return 1;
  return 0;
}

export class BlockGridEngine {
  readonly gridSize: number;
  readonly enableSubgrids: boolean;
  readonly sagaTargetScore: number;
  private grid: Uint8Array;
  score = 0;
  comboStreak = 0;
  totalClears = 0;
  stonesSent = 0;

  constructor(gridSize = 9, sagaTargetScore = 0) {
    this.gridSize = gridSize === 10 ? 10 : 9;
    this.enableSubgrids = this.gridSize === 9;
    this.sagaTargetScore = sagaTargetScore;
    this.grid = new Uint8Array(this.gridSize * this.gridSize);
  }

  getCell(r: number, c: number): number {
    return this.grid[r * this.gridSize + c];
  }

  setCellForTest(r: number, c: number, value: 0 | 1 | 2): void {
    this.grid[r * this.gridSize + c] = value;
  }

  exportCells(): number[] {
    return Array.from(this.grid);
  }

  loadCells(cells: readonly number[]): void {
    if (cells.length !== this.grid.length) {
      throw new Error(`Expected ${this.grid.length} cells, got ${cells.length}`);
    }
    for (let i = 0; i < cells.length; i++) {
      const v = cells[i];
      this.grid[i] = v === 2 ? 2 : v === 1 ? 1 : 0;
    }
  }

  canPlace(piece: BlockPiece, originRow: number, originCol: number): boolean {
    for (const cell of piece.cells) {
      const r = originRow + cell.row;
      const c = originCol + cell.col;
      if (r < 0 || r >= this.gridSize || c < 0 || c >= this.gridSize) return false;
      if (this.grid[r * this.gridSize + c] !== 0) return false;
    }
    return true;
  }

  hasAnyValidMove(pieces: readonly (BlockPiece | null)[]): boolean {
    for (const p of pieces) {
      if (!p) continue;
      for (let r = 0; r < this.gridSize; r++) {
        for (let c = 0; c < this.gridSize; c++) {
          if (this.canPlace(p, r, c)) return true;
        }
      }
    }
    return false;
  }

  placePiece(piece: BlockPiece, originRow: number, originCol: number): PlacementOutcome {
    if (!this.canPlace(piece, originRow, originCol)) {
      return {
        placed: false,
        linesCleared: 0,
        subgridsCleared: 0,
        totalClears: 0,
        pointsEarned: 0,
        comboStreak: this.comboStreak,
        attackStonesTriggered: 0,
        crackedStonesCleared: 0,
        sagaGoalReached: false,
      };
    }

    for (const cell of piece.cells) {
      this.grid[(originRow + cell.row) * this.gridSize + (originCol + cell.col)] = 1;
    }

    const fullRows: number[] = [];
    const fullCols: number[] = [];
    const fullBoxes: CellCoord[] = [];

    for (let r = 0; r < this.gridSize; r++) {
      let full = true;
      for (let c = 0; c < this.gridSize; c++) {
        if (this.grid[r * this.gridSize + c] === 0) {
          full = false;
          break;
        }
      }
      if (full) fullRows.push(r);
    }

    for (let c = 0; c < this.gridSize; c++) {
      let full = true;
      for (let r = 0; r < this.gridSize; r++) {
        if (this.grid[r * this.gridSize + c] === 0) {
          full = false;
          break;
        }
      }
      if (full) fullCols.push(c);
    }

    if (this.enableSubgrids) {
      for (let br = 0; br < 9; br += 3) {
        for (let bc = 0; bc < 9; bc += 3) {
          let full = true;
          for (let r = br; r < br + 3 && full; r++) {
            for (let c = bc; c < bc + 3; c++) {
              if (this.grid[r * 9 + c] === 0) {
                full = false;
                break;
              }
            }
          }
          if (full) fullBoxes.push({ row: br, col: bc });
        }
      }
    }

    let crackedStonesCleared = 0;
    const clearCell = (r: number, c: number) => {
      const idx = r * this.gridSize + c;
      if (this.grid[idx] === 2) crackedStonesCleared++;
      this.grid[idx] = 0;
    };

    for (const r of fullRows) {
      for (let c = 0; c < this.gridSize; c++) clearCell(r, c);
    }
    for (const c of fullCols) {
      for (let r = 0; r < this.gridSize; r++) clearCell(r, c);
    }
    for (const box of fullBoxes) {
      for (let r = box.row; r < box.row + 3; r++) {
        for (let c = box.col; c < box.col + 3; c++) clearCell(r, c);
      }
    }

    const totalClears = fullRows.length + fullCols.length + fullBoxes.length;
    if (totalClears > 0) {
      this.comboStreak += 1;
      this.totalClears += totalClears;
    } else {
      this.comboStreak = 0;
    }

    const basePts = piece.cells.length * 4;
    const clearBonus = totalClears > 0 ? totalClears * 36 * (1 + Math.min(this.comboStreak, 5)) : 0;
    const stoneBonus = crackedStonesCleared * 25;
    const pointsEarned = basePts + clearBonus + stoneBonus;
    this.score += pointsEarned;

    const attackStonesTriggered = computeAttackStones(totalClears);
    this.stonesSent += attackStonesTriggered;

    return {
      placed: true,
      linesCleared: fullRows.length + fullCols.length,
      subgridsCleared: fullBoxes.length,
      totalClears,
      pointsEarned,
      comboStreak: this.comboStreak,
      attackStonesTriggered,
      crackedStonesCleared,
      sagaGoalReached: this.sagaTargetScore > 0 && this.score >= this.sagaTargetScore,
    };
  }

  /**
   * Injects `count` Cracked Stone attack blocks (value `2`) deterministically into empty cells.
   * Returns exact placed coordinates so clients can animate the incoming attack arc.
   */
  injectCrackedStones(count: number, seedKey: string): CellCoord[] {
    const empty: number[] = [];
    for (let i = 0; i < this.grid.length; i++) {
      if (this.grid[i] === 0) empty.push(i);
    }
    if (empty.length === 0 || count <= 0) return [];

    let rng = fnv1a32(seedKey);
    const placed: CellCoord[] = [];
    const target = Math.min(count, empty.length);
    for (let n = 0; n < target; n++) {
      rng = xorshift32(rng);
      const pickIdx = rng % empty.length;
      const flat = empty.splice(pickIdx, 1)[0];
      this.grid[flat] = 2;
      placed.push({ row: Math.floor(flat / this.gridSize), col: flat % this.gridSize });
    }
    return placed;
  }

  /**
   * Compact 21-hex-char (84-bit) occupancy bitmask for ultra-low-bandwidth opponent mini-board rendering.
   * Bit `i` = 1 if cell `i` is occupied (either normal block or cracked stone).
   */
  encodeMiniGridHex(): string {
    const totalBits = this.grid.length;
    const hexChars: string[] = [];
    for (let i = 0; i < totalBits; i += 4) {
      let nibble = 0;
      for (let b = 0; b < 4 && i + b < totalBits; b++) {
        if (this.grid[i + b] !== 0) nibble |= 1 << b;
      }
      hexChars.push(nibble.toString(16));
    }
    return hexChars.join("");
  }

  static decodeMiniGridHex(hex: string, gridSize = 9): number[] {
    const total = gridSize * gridSize;
    const out = new Array<number>(total).fill(0);
    for (let i = 0; i < total; i += 4) {
      const ch = hex[i >> 2] ?? "0";
      const nibble = parseInt(ch, 16) || 0;
      for (let b = 0; b < 4 && i + b < total; b++) {
        out[i + b] = (nibble & (1 << b)) !== 0 ? 1 : 0;
      }
    }
    return out;
  }

  triggerCenterReviveBlast(): number {
    const center = Math.floor(this.gridSize / 2);
    let cleared = 0;
    for (let r = center - 1; r <= center + 1; r++) {
      for (let c = center - 1; c <= center + 1; c++) {
        if (r >= 0 && r < this.gridSize && c >= 0 && c < this.gridSize) {
          const idx = r * this.gridSize + c;
          if (this.grid[idx] !== 0) {
            this.grid[idx] = 0;
            cleared++;
          }
        }
      }
    }
    return cleared;
  }
}
