/**
 * Carrom Clash — Deterministic 2D Circle-Physics & Rules Engine (TypeScript)
 * 1:1 Bit-Exact Parity with Unity C# `Emperor.CarromClash.Core.CarromEngine`.
 *
 * Modes:
 * - DiscPool (0): 9 White vs 9 Black (no Queen); first team to clear all 9 wins.
 * - ClassicQueen (1): 9 White vs 9 Black + Crimson Queen (+3 pts with mandatory cover).
 * - Freestyle (2): White=10, Black=20, Covered Queen=50; target 120 pts or board clear.
 * - TrickShot (3): Offline curated puzzle boards with Par / Max shot stars (1..3).
 *
 * Supports 1v1 (2 seats), 3-Player Free-For-All (3 seats, South/East/North), and 2v2 Teams (4 seats, partners opposite: 0&2 vs 1&3).
 * Zero Pay-To-Win: every striker shares identical physical radius, mass, restitution & friction.
 */

import {
  SCALE,
  mulFix,
  clampBigInt,
  isqrt64,
  CarromHash64,
} from "./fixedMath.js";

export enum CarromMode {
  DiscPool = 0,
  ClassicQueen = 1,
  Freestyle = 2,
  TrickShot = 3,
}

export enum PieceKind {
  White = 0,
  Black = 1,
  Queen = 2,
  Striker = 3,
}

export enum QueenState {
  OnBoard = 0,
  PendingCoverTeam0 = 1,
  PendingCoverTeam1 = 2,
  CoveredTeam0 = 3,
  CoveredTeam1 = 4,
  Removed = 5,
  PendingCoverTeam2 = 6,
  CoveredTeam2 = 7,
}

export enum ShotRejectReason {
  None = 0,
  MatchFinished = 1,
  WrongSeat = 2,
  ZeroAimVector = 3,
  PowerOutOfRange = 4,
  SlideOutOfRange = 5,
  StrikerOverlapsPiece = 6,
  BoostAlreadyUsed = 7,
}

export const BOARD_HALF = 500_000n;
export const POCKET_OFFSET = 456_000n;
export const POCKET_RADIUS = 44_000n;
export const POCKET_RADIUS_SQ = POCKET_RADIUS * POCKET_RADIUS;

export const PUCK_RADIUS = 24_000n;
export const QUEEN_RADIUS = 24_000n;
export const STRIKER_RADIUS = 31_000n;

export const PUCK_INV_MASS = 1_000_000n;
export const QUEEN_INV_MASS = 1_000_000n;
export const STRIKER_INV_MASS = 370_370n; // 1 / 2.7 (Equal physics across ALL cosmetic strikers)

export const BASELINE_COORD = 345_000n;
export const BASELINE_HALF_SPAN = 285_000n;

export const MIN_LAUNCH_SPEED = 290_000n;
export const MAX_LAUNCH_SPEED = 2_820_000n;
export const POWER_SHOT_SPEED_NUM = 1_350_000n; // 1.35x one-time Thunder Break impulse

export const SUBSTEPS_PER_SEC = 240n;
export const MAX_SIM_SUBSTEPS = 3360; // 14.0 seconds max shot duration
export const FRICTION_DECEL_PER_SUBSTEP = 1_750n;
export const FRICTION_DECEL_POWDER_PER_SUBSTEP = 1_190n; // -32% friction with Boric Powder!
export const DRAG_NUM = 9994n;
export const DRAG_DEN = 10000n;
export const SLEEP_SPEED = 3_500n;
export const SLEEP_SPEED_SQ = SLEEP_SPEED * SLEEP_SPEED;

export const RESTITUTION_PIECE = 905_000n;
export const RESTITUTION_WALL = 840_000n;
export const POS_CORRECTION_NUM = 800_000n;
export const POS_SLOP = 100n;
export const SOLVER_ITERS = 3;

export const POCKETS: ReadonlyArray<{ x: bigint; y: bigint }> = [
  { x: -POCKET_OFFSET, y: -POCKET_OFFSET }, // 0: Bottom-Left
  { x: POCKET_OFFSET, y: -POCKET_OFFSET },  // 1: Bottom-Right
  { x: POCKET_OFFSET, y: POCKET_OFFSET },   // 2: Top-Right
  { x: -POCKET_OFFSET, y: POCKET_OFFSET },  // 3: Top-Left
];

const COS12: ReadonlyArray<bigint> = [
  1_000_000n, 866_025n, 500_000n, 0n, -500_000n, -866_025n,
  -1_000_000n, -866_025n, -500_000n, 0n, 500_000n, 866_025n,
];
const SIN12: ReadonlyArray<bigint> = [
  0n, 500_000n, 866_025n, 1_000_000n, 866_025n, 500_000n,
  0n, -500_000n, -866_025n, -1_000_000n, -866_025n, -500_000n,
];

export interface PieceState {
  id: number;
  kind: PieceKind;
  radius: bigint;
  invMass: bigint;
  x: bigint;
  y: bigint;
  vx: bigint;
  vy: bigint;
  pocketed: boolean;
}

export interface TrickShotPieceSpec {
  kind: PieceKind;
  x: bigint;
  y: bigint;
}

export interface TrickShotDefinition {
  id: number;
  chapter: number;
  title: string;
  parShots: number;
  maxShots: number;
  coinReward: number;
  requireQueenCover: boolean;
  pieces: ReadonlyArray<TrickShotPieceSpec>;
}

export interface CarromMatchState {
  mode: CarromMode;
  playerCount: number; // 1 (TrickShot), 2 (1v1), 3 (3P FFA), or 4 (2v2)
  activeSeat: number;
  turnNumber: number;
  shotCount: number;
  queenState: QueenState;
  team0Score: number;
  team1Score: number;
  team2Score: number;
  eliminatedMask: number;
  freestyleTarget: number;
  isFinished: boolean;
  winnerTeam: number; // -1 none, 0..2 team/seat winner, 2 draw/failed in TrickShot
  trickShotId: number;
  trickParShots: number;
  trickMaxShots: number;
  trickStarsEarned: number;
  powderTurnsRemaining: number;
  powderUsedMask: number;
  powerShotUsedMask: number;
  proSightUsedMask: number;
  pieces: PieceState[]; // 0..N-1 board pucks + final entry is Striker (id = 99)
}

export interface ShotCommand {
  seat: number;
  strikerSlideMicro: bigint; // [-1_000_000, +1_000_000]
  aimDirXMicro: bigint;      // arbitrary non-zero integer vector (normalized deterministically)
  aimDirYMicro: bigint;
  powerMicro: bigint;        // [0, 1_000_000]
  useBoricPowder?: boolean;
  usePowerShot?: boolean;
  useProSight?: boolean;
}

export interface PocketEvent {
  substep: number;
  pieceId: number;
  kind: PieceKind;
  pocketIndex: number;
}

export interface TrajectoryFrame {
  substep: number;
  positions: Array<{ id: number; x: bigint; y: bigint; pocketed: boolean }>;
}

export interface ShotOutcome {
  accepted: boolean;
  rejectReason: ShotRejectReason;
  substepsSimulated: number;
  pieceCollisions: number;
  wallBounces: number;
  maxImpactSpeed: bigint;
  pocketEvents: PocketEvent[];
  strikerFouled: boolean;
  queenPocketedThisShot: boolean;
  queenCoveredThisShot: boolean;
  queenReturnedToCenter: boolean;
  penaltyPiecesReturned: number;
  extraTurnAwarded: boolean;
  nextSeat: number;
  matchFinished: boolean;
  winnerTeam: number;
  stateHash: string;
  trajectory?: TrajectoryFrame[];
}

export function getTeamForSeat(seat: number, playerCount: number): number {
  if (playerCount <= 1) return 0;
  if (playerCount === 3) return ((seat % 3) + 3) % 3;
  return ((seat % 2) + 2) % 2; // 1v1: 0 vs 1; 2v2: (0,2) vs (1,3)
}

export function advanceToNextActiveSeat(state: CarromMatchState): void {
  if (state.playerCount <= 1) return;
  let next = state.activeSeat;
  for (let step = 0; step < state.playerCount; step++) {
    next = (next + 1) % state.playerCount;
    if ((state.eliminatedMask & (1 << (next & 3))) === 0) break;
  }
  state.activeSeat = next;
}

export function getStrikerBaselinePosition(
  seat: number,
  playerCount: number,
  slideMicro: bigint
): { x: bigint; y: bigint } {
  const clampedSlide = clampBigInt(slideMicro, -SCALE, SCALE);
  const offset = mulFix(clampedSlide, BASELINE_HALF_SPAN);

  if (playerCount >= 3) {
    switch (((seat % 4) + 4) % 4) {
      case 0: return { x: offset, y: -BASELINE_COORD }; // Bottom (South)
      case 1: return { x: BASELINE_COORD, y: offset };  // Right  (East)
      case 2: return { x: -offset, y: BASELINE_COORD }; // Top    (North)
      default: return { x: -BASELINE_COORD, y: -offset }; // Left (West)
    }
  }
  if (seat % 2 === 0) {
    return { x: offset, y: -BASELINE_COORD }; // Bottom
  }
  return { x: -offset, y: BASELINE_COORD }; // Top
}

export function createStandardMatch(
  mode: CarromMode,
  playerCount: number = 2,
  freestyleTarget: number = 120
): CarromMatchState {
  const validPlayers = playerCount === 4 ? 4 : playerCount === 3 ? 3 : 2;
  const pieces: PieceState[] = [];

  // Canonical 19-piece hexagonal Carrom rack (pitch d = 48_800 > 2 * 24_000)
  const d = 48_800n;
  const hx = 42_262n; // (48_800 * 866_025) / 1_000_000
  const hy = 24_400n; // 48_800 / 2

  // Piece 0: Queen at (0, 0)
  const includeQueen = mode !== CarromMode.DiscPool;
  pieces.push({
    id: 0,
    kind: PieceKind.Queen,
    radius: QUEEN_RADIUS,
    invMass: QUEEN_INV_MASS,
    x: 0n,
    y: 0n,
    vx: 0n,
    vy: 0n,
    pocketed: !includeQueen,
  });

  const rackCoords: Array<{ kind: PieceKind; x: bigint; y: bigint }> = [
    // Inner Ring (6 alternating pieces: 3 White, 3 Black)
    { kind: PieceKind.White, x: 0n, y: -d },
    { kind: PieceKind.Black, x: hx, y: -hy },
    { kind: PieceKind.White, x: hx, y: hy },
    { kind: PieceKind.Black, x: 0n, y: d },
    { kind: PieceKind.White, x: -hx, y: hy },
    { kind: PieceKind.Black, x: -hx, y: -hy },
    // Outer Ring (12 pieces: 6 White vertices + 6 Black edge midpoints)
    { kind: PieceKind.White, x: 0n, y: -2n * d },
    { kind: PieceKind.Black, x: hx, y: -3n * hy },
    { kind: PieceKind.White, x: 2n * hx, y: -2n * hy },
    { kind: PieceKind.Black, x: 2n * hx, y: 0n },
    { kind: PieceKind.White, x: 2n * hx, y: 2n * hy },
    { kind: PieceKind.Black, x: hx, y: 3n * hy },
    { kind: PieceKind.White, x: 0n, y: 2n * d },
    { kind: PieceKind.Black, x: -hx, y: 3n * hy },
    { kind: PieceKind.White, x: -2n * hx, y: 2n * hy },
    { kind: PieceKind.Black, x: -2n * hx, y: 0n },
    { kind: PieceKind.White, x: -2n * hx, y: -2n * hy },
    { kind: PieceKind.Black, x: -hx, y: -3n * hy },
  ];

  for (let i = 0; i < rackCoords.length; i++) {
    pieces.push({
      id: i + 1,
      kind: rackCoords[i].kind,
      radius: PUCK_RADIUS,
      invMass: PUCK_INV_MASS,
      x: rackCoords[i].x,
      y: rackCoords[i].y,
      vx: 0n,
      vy: 0n,
      pocketed: false,
    });
  }

  // Striker (id = 99) positioned on Seat 0 baseline center
  const strikerPos = getStrikerBaselinePosition(0, validPlayers, 0n);
  pieces.push({
    id: 99,
    kind: PieceKind.Striker,
    radius: STRIKER_RADIUS,
    invMass: STRIKER_INV_MASS,
    x: strikerPos.x,
    y: strikerPos.y,
    vx: 0n,
    vy: 0n,
    pocketed: false,
  });

  return {
    mode,
    playerCount: validPlayers,
    activeSeat: 0,
    turnNumber: 1,
    shotCount: 0,
    queenState: includeQueen ? QueenState.OnBoard : QueenState.Removed,
    team0Score: 0,
    team1Score: 0,
    team2Score: 0,
    eliminatedMask: 0,
    freestyleTarget,
    isFinished: false,
    winnerTeam: -1,
    trickShotId: 0,
    trickParShots: 0,
    trickMaxShots: 0,
    trickStarsEarned: 0,
    powderTurnsRemaining: 0,
    powderUsedMask: 0,
    powerShotUsedMask: 0,
    proSightUsedMask: 0,
    pieces,
  };
}

export function createTrickShotMatch(def: TrickShotDefinition): CarromMatchState {
  const pieces: PieceState[] = [];
  let hasQueen = false;
  for (let i = 0; i < def.pieces.length; i++) {
    const spec = def.pieces[i];
    if (spec.kind === PieceKind.Queen) hasQueen = true;
    pieces.push({
      id: i,
      kind: spec.kind,
      radius: spec.kind === PieceKind.Queen ? QUEEN_RADIUS : PUCK_RADIUS,
      invMass: PUCK_INV_MASS,
      x: spec.x,
      y: spec.y,
      vx: 0n,
      vy: 0n,
      pocketed: false,
    });
  }

  const strikerPos = getStrikerBaselinePosition(0, 1, 0n);
  pieces.push({
    id: 99,
    kind: PieceKind.Striker,
    radius: STRIKER_RADIUS,
    invMass: STRIKER_INV_MASS,
    x: strikerPos.x,
    y: strikerPos.y,
    vx: 0n,
    vy: 0n,
    pocketed: false,
  });

  return {
    mode: CarromMode.TrickShot,
    playerCount: 1,
    activeSeat: 0,
    turnNumber: 1,
    shotCount: 0,
    queenState: hasQueen && def.requireQueenCover ? QueenState.OnBoard : QueenState.Removed,
    team0Score: 0,
    team1Score: 0,
    team2Score: 0,
    eliminatedMask: 0,
    freestyleTarget: 0,
    isFinished: false,
    winnerTeam: -1,
    trickShotId: def.id,
    trickParShots: def.parShots,
    trickMaxShots: def.maxShots,
    trickStarsEarned: 0,
    powderTurnsRemaining: 0,
    powderUsedMask: 0,
    powerShotUsedMask: 0,
    proSightUsedMask: 0,
    pieces,
  };
}

export function cloneMatchState(state: CarromMatchState): CarromMatchState {
  return {
    ...state,
    pieces: state.pieces.map((p) => ({ ...p })),
  };
}

export function isStrikerPositionClear(
  state: CarromMatchState,
  x: bigint,
  y: bigint
): boolean {
  for (const p of state.pieces) {
    if (p.kind === PieceKind.Striker || p.pocketed) continue;
    const dx = p.x - x;
    const dy = p.y - y;
    const minDist = STRIKER_RADIUS + p.radius;
    if (dx * dx + dy * dy < minDist * minDist) {
      return false;
    }
  }
  return true;
}

export function findNearestValidStrikerSlide(
  state: CarromMatchState,
  seat: number,
  desiredSlideMicro: bigint
): bigint {
  const clamped = clampBigInt(desiredSlideMicro, -SCALE, SCALE);
  const pos0 = getStrikerBaselinePosition(seat, state.playerCount, clamped);
  if (isStrikerPositionClear(state, pos0.x, pos0.y)) return clamped;

  const step = 25_000n;
  for (let k = 1n; k <= 80n; k++) {
    const plus = clamped + k * step;
    if (plus <= SCALE) {
      const p = getStrikerBaselinePosition(seat, state.playerCount, plus);
      if (isStrikerPositionClear(state, p.x, p.y)) return plus;
    }
    const minus = clamped - k * step;
    if (minus >= -SCALE) {
      const p = getStrikerBaselinePosition(seat, state.playerCount, minus);
      if (isStrikerPositionClear(state, p.x, p.y)) return minus;
    }
  }
  const fineStep = 2_500n;
  for (let k = 1n; k <= 800n; k++) {
    const plus = clamped + k * fineStep;
    if (plus <= SCALE) {
      const p = getStrikerBaselinePosition(seat, state.playerCount, plus);
      if (isStrikerPositionClear(state, p.x, p.y)) return plus;
    }
    const minus = clamped - k * fineStep;
    if (minus >= -SCALE) {
      const p = getStrikerBaselinePosition(seat, state.playerCount, minus);
      if (isStrikerPositionClear(state, p.x, p.y)) return minus;
    }
  }
  return clamped;
}

function isSpotClearForReturn(
  pieces: PieceState[],
  ignoreId: number,
  x: bigint,
  y: bigint,
  radius: bigint
): boolean {
  const limit = BOARD_HALF - radius - 2_000n;
  if (x < -limit || x > limit || y < -limit || y > limit) return false;
  for (const p of pieces) {
    if (p.id === ignoreId || p.kind === PieceKind.Striker || p.pocketed) continue;
    const dx = p.x - x;
    const dy = p.y - y;
    const minDist = radius + p.radius + 800n;
    if (dx * dx + dy * dy < minDist * minDist) return false;
  }
  return true;
}

function placePieceAtCenterSpiral(pieces: PieceState[], piece: PieceState): void {
  piece.vx = 0n;
  piece.vy = 0n;
  piece.pocketed = false;

  if (isSpotClearForReturn(pieces, piece.id, 0n, 0n, piece.radius)) {
    piece.x = 0n;
    piece.y = 0n;
    return;
  }

  const ringStep = 26_000n;
  for (let ring = 1n; ring <= 32n; ring++) {
    const r = ring * ringStep;
    for (let dir = 0; dir < 12; dir++) {
      const cx = mulFix(r, COS12[dir]);
      const cy = mulFix(r, SIN12[dir]);
      if (isSpotClearForReturn(pieces, piece.id, cx, cy, piece.radius)) {
        piece.x = cx;
        piece.y = cy;
        return;
      }
    }
  }

  piece.x = 0n;
  piece.y = 0n;
}

export function validateShot(
  state: CarromMatchState,
  cmd: ShotCommand
): ShotRejectReason {
  if (state.isFinished) return ShotRejectReason.MatchFinished;
  if (cmd.seat !== state.activeSeat || (state.eliminatedMask & (1 << (cmd.seat & 3))) !== 0) {
    return ShotRejectReason.WrongSeat;
  }
  if (cmd.strikerSlideMicro < -SCALE || cmd.strikerSlideMicro > SCALE) {
    return ShotRejectReason.SlideOutOfRange;
  }
  if (cmd.powerMicro < 0n || cmd.powerMicro > SCALE) {
    return ShotRejectReason.PowerOutOfRange;
  }
  if (cmd.aimDirXMicro === 0n && cmd.aimDirYMicro === 0n) {
    return ShotRejectReason.ZeroAimVector;
  }
  const seatBit = 1 << (cmd.seat & 3);
  if (cmd.useBoricPowder && (state.powderUsedMask & seatBit) !== 0) {
    return ShotRejectReason.BoostAlreadyUsed;
  }
  if (cmd.usePowerShot && (state.powerShotUsedMask & seatBit) !== 0) {
    return ShotRejectReason.BoostAlreadyUsed;
  }
  if (cmd.useProSight && (state.proSightUsedMask & seatBit) !== 0) {
    return ShotRejectReason.BoostAlreadyUsed;
  }
  const strikerPos = getStrikerBaselinePosition(
    cmd.seat,
    state.playerCount,
    cmd.strikerSlideMicro
  );
  if (!isStrikerPositionClear(state, strikerPos.x, strikerPos.y)) {
    return ShotRejectReason.StrikerOverlapsPiece;
  }
  return ShotRejectReason.None;
}

export function computeStateHash(state: CarromMatchState): string {
  const h = new CarromHash64();
  h.writeInt32(state.mode);
  h.writeInt32(state.playerCount);
  h.writeInt32(state.activeSeat);
  h.writeInt32(state.turnNumber);
  h.writeInt32(state.shotCount);
  h.writeInt32(state.queenState);
  h.writeInt32(state.team0Score);
  h.writeInt32(state.team1Score);
  h.writeInt32(state.isFinished ? 1 : 0);
  h.writeInt32(state.winnerTeam);
  h.writeInt32(state.trickStarsEarned);
  if (state.playerCount === 3 || state.eliminatedMask !== 0) {
    h.writeInt32(state.team2Score);
    h.writeInt32(state.eliminatedMask);
  }
  h.writeInt32(state.pieces.length);
  for (const p of state.pieces) {
    h.writeInt32(p.id);
    h.writeInt32(p.kind);
    h.writeInt32(p.pocketed ? 1 : 0);
    h.writeInt64(p.x);
    h.writeInt64(p.y);
    h.writeInt64(p.vx);
    h.writeInt64(p.vy);
  }
  return h.toHex();
}

function countRemaining(state: CarromMatchState, kind: PieceKind): number {
  let count = 0;
  for (const p of state.pieces) {
    if (p.kind === kind && !p.pocketed) count++;
  }
  return count;
}

function returnOnePocketedPiece(state: CarromMatchState, kind: PieceKind): boolean {
  for (const p of state.pieces) {
    if (p.kind === kind && p.pocketed) {
      placePieceAtCenterSpiral(state.pieces, p);
      return true;
    }
  }
  return false;
}

function returnQueenToBoard(state: CarromMatchState): boolean {
  const queen = state.pieces.find((p) => p.kind === PieceKind.Queen);
  if (!queen) return false;
  placePieceAtCenterSpiral(state.pieces, queen);
  state.queenState = QueenState.OnBoard;
  return true;
}

function getTeamScore(state: CarromMatchState, team: number): number {
  if (team === 0) return state.team0Score;
  if (team === 1) return state.team1Score;
  return state.team2Score;
}

function addTeamScore(state: CarromMatchState, team: number, delta: number): void {
  const next = Math.max(0, getTeamScore(state, team) + delta);
  if (team === 0) state.team0Score = next;
  else if (team === 1) state.team1Score = next;
  else state.team2Score = next;
}

function isQueenPendingForTeam(state: CarromMatchState, team: number): boolean {
  return (
    (team === 0 && state.queenState === QueenState.PendingCoverTeam0) ||
    (team === 1 && state.queenState === QueenState.PendingCoverTeam1) ||
    (team === 2 && state.queenState === QueenState.PendingCoverTeam2)
  );
}

function setQueenPendingForTeam(state: CarromMatchState, team: number): void {
  state.queenState =
    team === 0
      ? QueenState.PendingCoverTeam0
      : team === 1
        ? QueenState.PendingCoverTeam1
        : QueenState.PendingCoverTeam2;
}

function setQueenCoveredForTeam(state: CarromMatchState, team: number): void {
  state.queenState =
    team === 0
      ? QueenState.CoveredTeam0
      : team === 1
        ? QueenState.CoveredTeam1
        : QueenState.CoveredTeam2;
}

function isQueenCovered(state: CarromMatchState): boolean {
  return (
    state.queenState === QueenState.CoveredTeam0 ||
    state.queenState === QueenState.CoveredTeam1 ||
    state.queenState === QueenState.CoveredTeam2
  );
}

function isQueenPending(state: CarromMatchState): boolean {
  return (
    state.queenState === QueenState.PendingCoverTeam0 ||
    state.queenState === QueenState.PendingCoverTeam1 ||
    state.queenState === QueenState.PendingCoverTeam2
  );
}

function returnOneFirstAvailable(state: CarromMatchState): boolean {
  return (
    returnOnePocketedPiece(state, PieceKind.White) ||
    returnOnePocketedPiece(state, PieceKind.Black)
  );
}

function resolveFreeForAllWinnerTeam(state: CarromMatchState, tieBreakerTeam: number): number {
  let bestTeam = -1;
  let bestScore = -1;
  for (let t = 0; t < 3; t++) {
    if ((state.eliminatedMask & (1 << t)) !== 0) continue;
    const sc = getTeamScore(state, t);
    if (bestTeam === -1 || sc > bestScore) {
      bestScore = sc;
      bestTeam = t;
    }
  }
  if (
    tieBreakerTeam >= 0 &&
    tieBreakerTeam < 3 &&
    (state.eliminatedMask & (1 << tieBreakerTeam)) === 0 &&
    getTeamScore(state, tieBreakerTeam) === bestScore
  ) {
    return tieBreakerTeam;
  }
  return bestTeam >= 0 ? bestTeam : 0;
}

/**
 * Executes a deterministic shot on `state` (mutates `state` in place) and returns the full outcome.
 */
export function executeShot(
  state: CarromMatchState,
  cmd: ShotCommand,
  recordTrajectory: boolean = false
): ShotOutcome {
  const reject = validateShot(state, cmd);
  if (reject !== ShotRejectReason.None) {
    return {
      accepted: false,
      rejectReason: reject,
      substepsSimulated: 0,
      pieceCollisions: 0,
      wallBounces: 0,
      maxImpactSpeed: 0n,
      pocketEvents: [],
      strikerFouled: false,
      queenPocketedThisShot: false,
      queenCoveredThisShot: false,
      queenReturnedToCenter: false,
      penaltyPiecesReturned: 0,
      extraTurnAwarded: false,
      nextSeat: state.activeSeat,
      matchFinished: state.isFinished,
      winnerTeam: state.winnerTeam,
      stateHash: computeStateHash(state),
    };
  }

  const seatBit = 1 << (cmd.seat & 3);
  if (cmd.useBoricPowder) {
    state.powderUsedMask |= seatBit;
    state.powderTurnsRemaining = 2;
  }
  if (cmd.usePowerShot) {
    state.powerShotUsedMask |= seatBit;
  }
  if (cmd.useProSight) {
    state.proSightUsedMask |= seatBit;
  }

  const striker = state.pieces[state.pieces.length - 1];
  const strikerPos = getStrikerBaselinePosition(
    cmd.seat,
    state.playerCount,
    cmd.strikerSlideMicro
  );
  striker.x = strikerPos.x;
  striker.y = strikerPos.y;
  striker.pocketed = false;

  // Deterministic vector normalization via integer ISqrt64
  const aimMagSq = cmd.aimDirXMicro * cmd.aimDirXMicro + cmd.aimDirYMicro * cmd.aimDirYMicro;
  const aimMag = isqrt64(aimMagSq);
  const dirX = (cmd.aimDirXMicro * SCALE) / aimMag;
  const dirY = (cmd.aimDirYMicro * SCALE) / aimMag;

  let launchSpeed =
    MIN_LAUNCH_SPEED + mulFix(MAX_LAUNCH_SPEED - MIN_LAUNCH_SPEED, cmd.powerMicro);
  if (cmd.usePowerShot) {
    launchSpeed = mulFix(launchSpeed, POWER_SHOT_SPEED_NUM);
  }
  striker.vx = mulFix(dirX, launchSpeed);
  striker.vy = mulFix(dirY, launchSpeed);

  const pocketEvents: PocketEvent[] = [];
  const trajectory: TrajectoryFrame[] | undefined = recordTrajectory ? [] : undefined;
  if (trajectory) {
    trajectory.push({
      substep: 0,
      positions: state.pieces.map((p) => ({
        id: p.id,
        x: p.x,
        y: p.y,
        pocketed: p.pocketed,
      })),
    });
  }

  let substepsSimulated = 0;
  let pieceCollisions = 0;
  let wallBounces = 0;
  let maxImpactSpeed = 0n;
  const n = state.pieces.length;

  for (let step = 1; step <= MAX_SIM_SUBSTEPS; step++) {
    substepsSimulated = step;

    // 1. Integrate positions
    for (let i = 0; i < n; i++) {
      const p = state.pieces[i];
      if (p.pocketed) continue;
      p.x += p.vx / SUBSTEPS_PER_SEC;
      p.y += p.vy / SUBSTEPS_PER_SEC;
    }

    // 2. Pocket capture before wall clamp
    for (let i = 0; i < n; i++) {
      const p = state.pieces[i];
      if (p.pocketed) continue;
      for (let k = 0; k < 4; k++) {
        const dx = p.x - POCKETS[k].x;
        const dy = p.y - POCKETS[k].y;
        if (dx * dx + dy * dy <= POCKET_RADIUS_SQ) {
          p.pocketed = true;
          p.vx = 0n;
          p.vy = 0n;
          p.x = POCKETS[k].x;
          p.y = POCKETS[k].y;
          pocketEvents.push({ substep: step, pieceId: p.id, kind: p.kind, pocketIndex: k });
          break;
        }
      }
    }

    // 3. Cushion wall bounces
    for (let i = 0; i < n; i++) {
      const p = state.pieces[i];
      if (p.pocketed) continue;
      const limit = BOARD_HALF - p.radius;
      if (p.x < -limit) {
        p.x = -limit;
        if (p.vx < 0n) {
          p.vx = -mulFix(p.vx, RESTITUTION_WALL);
          wallBounces++;
        }
      } else if (p.x > limit) {
        p.x = limit;
        if (p.vx > 0n) {
          p.vx = -mulFix(p.vx, RESTITUTION_WALL);
          wallBounces++;
        }
      }
      if (p.y < -limit) {
        p.y = -limit;
        if (p.vy < 0n) {
          p.vy = -mulFix(p.vy, RESTITUTION_WALL);
          wallBounces++;
        }
      } else if (p.y > limit) {
        p.y = limit;
        if (p.vy > 0n) {
          p.vy = -mulFix(p.vy, RESTITUTION_WALL);
          wallBounces++;
        }
      }
    }

    // 4. Iterative circle-circle impulse & Baumgarte position solver
    for (let iter = 0; iter < SOLVER_ITERS; iter++) {
      for (let i = 0; i < n - 1; i++) {
        const a = state.pieces[i];
        if (a.pocketed) continue;
        for (let j = i + 1; j < n; j++) {
          const b = state.pieces[j];
          if (b.pocketed) continue;

          const dx = b.x - a.x;
          const dy = b.y - a.y;
          const minDist = a.radius + b.radius;
          const distSq = dx * dx + dy * dy;

          if (distSq < minDist * minDist) {
            let dist = isqrt64(distSq);
            let nx: bigint;
            let ny: bigint;
            if (dist === 0n) {
              nx = SCALE;
              ny = 0n;
              dist = 1n;
            } else {
              nx = (dx * SCALE) / dist;
              ny = (dy * SCALE) / dist;
            }

            const invSum = a.invMass + b.invMass;
            const pen = minDist - dist;
            if (pen > POS_SLOP) {
              const corrMag = mulFix(pen - POS_SLOP, POS_CORRECTION_NUM);
              const corrUnit = (corrMag * SCALE) / invSum;
              const corrA = mulFix(corrUnit, a.invMass);
              const corrB = mulFix(corrUnit, b.invMass);
              a.x -= mulFix(corrA, nx);
              a.y -= mulFix(corrA, ny);
              b.x += mulFix(corrB, nx);
              b.y += mulFix(corrB, ny);
            }

            const rvx = b.vx - a.vx;
            const rvy = b.vy - a.vy;
            const vn = (rvx * nx + rvy * ny) / SCALE;
            if (vn < 0n) {
              const jNum = -mulFix(SCALE + RESTITUTION_PIECE, vn);
              const jScalar = (jNum * SCALE) / invSum;
              const impX = mulFix(jScalar, nx);
              const impY = mulFix(jScalar, ny);

              a.vx -= mulFix(impX, a.invMass);
              a.vy -= mulFix(impY, a.invMass);
              b.vx += mulFix(impX, b.invMass);
              b.vy += mulFix(impY, b.invMass);

              if (iter === 0) {
                pieceCollisions++;
                const impact = -vn;
                if (impact > maxImpactSpeed) maxImpactSpeed = impact;
              }
            }
          }
        }
      }
    }

    // 5. Post-solver pocket capture + wall clamp
    for (let i = 0; i < n; i++) {
      const p = state.pieces[i];
      if (p.pocketed) continue;
      let dropped = false;
      for (let k = 0; k < 4; k++) {
        const dx = p.x - POCKETS[k].x;
        const dy = p.y - POCKETS[k].y;
        if (dx * dx + dy * dy <= POCKET_RADIUS_SQ) {
          p.pocketed = true;
          p.vx = 0n;
          p.vy = 0n;
          p.x = POCKETS[k].x;
          p.y = POCKETS[k].y;
          pocketEvents.push({ substep: step, pieceId: p.id, kind: p.kind, pocketIndex: k });
          dropped = true;
          break;
        }
      }
      if (dropped) continue;
      const limit = BOARD_HALF - p.radius;
      if (p.x < -limit) p.x = -limit;
      else if (p.x > limit) p.x = limit;
      if (p.y < -limit) p.y = -limit;
      else if (p.y > limit) p.y = limit;
    }

    // 6. Powder friction + viscous drag + sleep stop
    const activeFriction =
      state.powderTurnsRemaining > 0
        ? FRICTION_DECEL_POWDER_PER_SUBSTEP
        : FRICTION_DECEL_PER_SUBSTEP;
    let anyMoving = false;
    for (let i = 0; i < n; i++) {
      const p = state.pieces[i];
      if (p.pocketed) continue;
      const vx = (p.vx * DRAG_NUM) / DRAG_DEN;
      const vy = (p.vy * DRAG_NUM) / DRAG_DEN;
      const speedSq = vx * vx + vy * vy;
      if (speedSq <= SLEEP_SPEED_SQ) {
        p.vx = 0n;
        p.vy = 0n;
      } else {
        const speed = isqrt64(speedSq);
        const newSpeed = speed - activeFriction;
        if (newSpeed <= SLEEP_SPEED) {
          p.vx = 0n;
          p.vy = 0n;
        } else {
          p.vx = (vx * newSpeed) / speed;
          p.vy = (vy * newSpeed) / speed;
          anyMoving = true;
        }
      }
    }

    if (trajectory && (step % 2 === 0 || !anyMoving)) {
      trajectory.push({
        substep: step,
        positions: state.pieces.map((p) => ({
          id: p.id,
          x: p.x,
          y: p.y,
          pocketed: p.pocketed,
        })),
      });
    }

    if (!anyMoving) break;
  }

  // Zero out residual velocities at shot completion
  for (const p of state.pieces) {
    p.vx = 0n;
    p.vy = 0n;
  }

  state.shotCount++;
  if (state.powderTurnsRemaining > 0) {
    state.powderTurnsRemaining--;
  }

  // ==================== RULES EVALUATION ====================
  const activeTeam = getTeamForSeat(cmd.seat, state.playerCount);
  const ownKind = activeTeam === 0 ? PieceKind.White : PieceKind.Black;
  const oppKind = activeTeam === 0 ? PieceKind.Black : PieceKind.White;

  let strikerFouled = false;
  let whitePocketed = 0;
  let blackPocketed = 0;
  let queenPocketedThisShot = false;

  for (const ev of pocketEvents) {
    if (ev.kind === PieceKind.Striker) strikerFouled = true;
    else if (ev.kind === PieceKind.White) whitePocketed++;
    else if (ev.kind === PieceKind.Black) blackPocketed++;
    else if (ev.kind === PieceKind.Queen) queenPocketedThisShot = true;
  }

  const ownPocketed = activeTeam === 0 ? whitePocketed : blackPocketed;
  let queenCoveredThisShot = false;
  let queenReturnedToCenter = false;
  let penaltyPiecesReturned = 0;
  let extraTurnAwarded = false;

  if (state.playerCount === 3 && state.mode !== CarromMode.TrickShot) {
    const anyPuckCount = whitePocketed + blackPocketed;
    if (state.mode === CarromMode.DiscPool) {
      if (strikerFouled) {
        addTeamScore(state, activeTeam, -1);
        if (returnOneFirstAvailable(state)) penaltyPiecesReturned++;
      } else if (anyPuckCount > 0) {
        addTeamScore(state, activeTeam, anyPuckCount);
        extraTurnAwarded = true;
      }
      const pucksLeft =
        countRemaining(state, PieceKind.White) + countRemaining(state, PieceKind.Black);
      if (pucksLeft === 0) {
        state.isFinished = true;
        state.winnerTeam = resolveFreeForAllWinnerTeam(state, activeTeam);
      }
    } else if (state.mode === CarromMode.ClassicQueen) {
      const wasPendingOwn = isQueenPendingForTeam(state, activeTeam);
      if (strikerFouled) {
        if (queenPocketedThisShot || wasPendingOwn) {
          if (returnQueenToBoard(state)) queenReturnedToCenter = true;
        }
        if (returnOneFirstAvailable(state)) penaltyPiecesReturned++;
        addTeamScore(state, activeTeam, -1);
      } else {
        if (anyPuckCount > 0) addTeamScore(state, activeTeam, anyPuckCount);
        if (wasPendingOwn) {
          if (anyPuckCount > 0) {
            setQueenCoveredForTeam(state, activeTeam);
            addTeamScore(state, activeTeam, 3);
            queenCoveredThisShot = true;
            extraTurnAwarded = true;
          } else {
            if (returnQueenToBoard(state)) queenReturnedToCenter = true;
          }
        } else if (queenPocketedThisShot) {
          if (anyPuckCount > 0) {
            setQueenCoveredForTeam(state, activeTeam);
            addTeamScore(state, activeTeam, 3);
            queenCoveredThisShot = true;
            extraTurnAwarded = true;
          } else {
            setQueenPendingForTeam(state, activeTeam);
            extraTurnAwarded = true;
          }
        } else if (anyPuckCount > 0) {
          extraTurnAwarded = true;
        }
      }

      const pucksLeft =
        countRemaining(state, PieceKind.White) + countRemaining(state, PieceKind.Black);
      if (state.queenState === QueenState.OnBoard && pucksLeft === 0) {
        if (returnOneFirstAvailable(state)) {
          penaltyPiecesReturned++;
          if (!strikerFouled && anyPuckCount > 0) addTeamScore(state, activeTeam, -1);
        }
        extraTurnAwarded = false;
      } else if (isQueenPending(state) && pucksLeft === 0) {
        if (returnQueenToBoard(state)) queenReturnedToCenter = true;
        if (returnOneFirstAvailable(state)) {
          penaltyPiecesReturned++;
          if (!strikerFouled && anyPuckCount > 0) addTeamScore(state, activeTeam, -1);
        }
        extraTurnAwarded = false;
      }

      const pucksRemainingAfter =
        countRemaining(state, PieceKind.White) + countRemaining(state, PieceKind.Black);
      if (isQueenCovered(state) && pucksRemainingAfter === 0) {
        state.isFinished = true;
        state.winnerTeam = resolveFreeForAllWinnerTeam(state, activeTeam);
      }
    } else if (state.mode === CarromMode.Freestyle) {
      const anyPuckPocketed = anyPuckCount > 0;
      const shotPuckPoints = whitePocketed * 10 + blackPocketed * 20;
      const wasPendingOwn = isQueenPendingForTeam(state, activeTeam);

      if (strikerFouled) {
        if (queenPocketedThisShot || wasPendingOwn) {
          if (returnQueenToBoard(state)) queenReturnedToCenter = true;
        }
        if (returnOneFirstAvailable(state)) penaltyPiecesReturned++;
        addTeamScore(state, activeTeam, -10);
      } else {
        if (shotPuckPoints > 0) addTeamScore(state, activeTeam, shotPuckPoints);
        if (wasPendingOwn) {
          if (anyPuckPocketed) {
            setQueenCoveredForTeam(state, activeTeam);
            queenCoveredThisShot = true;
            addTeamScore(state, activeTeam, 50);
            extraTurnAwarded = true;
          } else {
            if (returnQueenToBoard(state)) queenReturnedToCenter = true;
          }
        } else if (queenPocketedThisShot) {
          if (anyPuckPocketed) {
            setQueenCoveredForTeam(state, activeTeam);
            queenCoveredThisShot = true;
            addTeamScore(state, activeTeam, 50);
            extraTurnAwarded = true;
          } else {
            setQueenPendingForTeam(state, activeTeam);
            extraTurnAwarded = true;
          }
        } else if (anyPuckPocketed) {
          extraTurnAwarded = true;
        }
      }

      const totalRemaining =
        countRemaining(state, PieceKind.White) +
        countRemaining(state, PieceKind.Black) +
        countRemaining(state, PieceKind.Queen);
      if (
        state.team0Score >= state.freestyleTarget ||
        state.team1Score >= state.freestyleTarget ||
        state.team2Score >= state.freestyleTarget ||
        totalRemaining === 0
      ) {
        state.isFinished = true;
        state.winnerTeam = resolveFreeForAllWinnerTeam(state, activeTeam);
      }
    }
  } else if (state.mode === CarromMode.DiscPool) {
    if (strikerFouled) {
      if (returnOnePocketedPiece(state, ownKind)) penaltyPiecesReturned++;
    } else if (ownPocketed > 0) {
      extraTurnAwarded = true;
    }

    const whiteLeft = countRemaining(state, PieceKind.White);
    const blackLeft = countRemaining(state, PieceKind.Black);
    state.team0Score = 9 - whiteLeft;
    state.team1Score = 9 - blackLeft;

    if (whiteLeft === 0 && blackLeft === 0) {
      state.isFinished = true;
      state.winnerTeam = strikerFouled ? 1 - activeTeam : activeTeam;
    } else if (whiteLeft === 0) {
      state.isFinished = true;
      state.winnerTeam = 0;
    } else if (blackLeft === 0) {
      state.isFinished = true;
      state.winnerTeam = 1;
    }
  } else if (state.mode === CarromMode.ClassicQueen) {
    const wasPendingOwn =
      (activeTeam === 0 && state.queenState === QueenState.PendingCoverTeam0) ||
      (activeTeam === 1 && state.queenState === QueenState.PendingCoverTeam1);

    if (strikerFouled) {
      if (queenPocketedThisShot || wasPendingOwn) {
        if (returnQueenToBoard(state)) queenReturnedToCenter = true;
      }
      if (returnOnePocketedPiece(state, ownKind)) penaltyPiecesReturned++;
    } else {
      if (wasPendingOwn) {
        if (ownPocketed > 0) {
          state.queenState =
            activeTeam === 0 ? QueenState.CoveredTeam0 : QueenState.CoveredTeam1;
          queenCoveredThisShot = true;
          extraTurnAwarded = true;
        } else {
          if (returnQueenToBoard(state)) queenReturnedToCenter = true;
        }
      } else if (queenPocketedThisShot) {
        if (ownPocketed > 0) {
          state.queenState =
            activeTeam === 0 ? QueenState.CoveredTeam0 : QueenState.CoveredTeam1;
          queenCoveredThisShot = true;
          extraTurnAwarded = true;
        } else {
          state.queenState =
            activeTeam === 0 ? QueenState.PendingCoverTeam0 : QueenState.PendingCoverTeam1;
          extraTurnAwarded = true;
        }
      } else if (ownPocketed > 0) {
        extraTurnAwarded = true;
      }
    }

    let ownLeft = countRemaining(state, ownKind);
    let oppLeft = countRemaining(state, oppKind);

    if (state.queenState === QueenState.OnBoard) {
      // Queen still on board: sinking the 9th/last coin before pocketing the Queen is a foul -> return 1 coin to center!
      if (ownLeft === 0) {
        if (returnOnePocketedPiece(state, ownKind)) penaltyPiecesReturned++;
        extraTurnAwarded = false;
      }
      if (oppLeft === 0) {
        if (returnOnePocketedPiece(state, oppKind)) penaltyPiecesReturned++;
        extraTurnAwarded = false;
      }
    } else if (
      state.queenState === QueenState.PendingCoverTeam0 ||
      state.queenState === QueenState.PendingCoverTeam1
    ) {
      // Queen pending cover: prevent opponent from accidentally winning on this shot, and prevent impossible 0-own-coin pending state
      if (oppLeft === 0) {
        if (returnOnePocketedPiece(state, oppKind)) penaltyPiecesReturned++;
      }
      ownLeft = countRemaining(state, ownKind);
      if (ownLeft === 0) {
        if (returnQueenToBoard(state)) queenReturnedToCenter = true;
        if (returnOnePocketedPiece(state, ownKind)) penaltyPiecesReturned++;
        extraTurnAwarded = false;
      }
    }

    const whiteLeft = countRemaining(state, PieceKind.White);
    const blackLeft = countRemaining(state, PieceKind.Black);
    const team0HasQueen = state.queenState === QueenState.CoveredTeam0;
    const team1HasQueen = state.queenState === QueenState.CoveredTeam1;
    const qBonus0 = team0HasQueen ? 3 : 0;
    const qBonus1 = team1HasQueen ? 3 : 0;
    state.team0Score = (9 - whiteLeft) + qBonus0;
    state.team1Score = (9 - blackLeft) + qBonus1;

    // Classic Queen: a team must clear ALL 9 of its own coins (0 remaining) AND the Queen must be covered.
    if ((team0HasQueen || team1HasQueen) && (whiteLeft === 0 || blackLeft === 0)) {
      state.isFinished = true;
      if (whiteLeft === 0 && blackLeft === 0) {
        state.winnerTeam = strikerFouled ? 1 - activeTeam : activeTeam;
      } else {
        state.winnerTeam = whiteLeft === 0 ? 0 : 1;
      }
      // Final authentic ICF-style board score bonus: remaining opponent pucks + Queen bonus
      if (state.winnerTeam === 0) {
        state.team0Score = 9 + blackLeft + (team0HasQueen ? 3 : 0);
      } else {
        state.team1Score = 9 + whiteLeft + (team1HasQueen ? 3 : 0);
      }
    }
  } else if (state.mode === CarromMode.Freestyle) {
    const anyPuckPocketed = whitePocketed + blackPocketed > 0;
    const shotPuckPoints = whitePocketed * 10 + blackPocketed * 20;
    const wasPendingOwn =
      (activeTeam === 0 && state.queenState === QueenState.PendingCoverTeam0) ||
      (activeTeam === 1 && state.queenState === QueenState.PendingCoverTeam1);

    if (strikerFouled) {
      if (queenPocketedThisShot || wasPendingOwn) {
        if (returnQueenToBoard(state)) queenReturnedToCenter = true;
      }
      // Return 1 White if pocketed else 1 Black, and apply -10 foul penalty
      if (returnOnePocketedPiece(state, PieceKind.White)) {
        penaltyPiecesReturned++;
      } else if (returnOnePocketedPiece(state, PieceKind.Black)) {
        penaltyPiecesReturned++;
      }
      if (activeTeam === 0) state.team0Score = Math.max(0, state.team0Score - 10);
      else state.team1Score = Math.max(0, state.team1Score - 10);
    } else {
      if (activeTeam === 0) state.team0Score += shotPuckPoints;
      else state.team1Score += shotPuckPoints;

      if (wasPendingOwn) {
        if (anyPuckPocketed) {
          state.queenState =
            activeTeam === 0 ? QueenState.CoveredTeam0 : QueenState.CoveredTeam1;
          queenCoveredThisShot = true;
          if (activeTeam === 0) state.team0Score += 50;
          else state.team1Score += 50;
          extraTurnAwarded = true;
        } else {
          if (returnQueenToBoard(state)) queenReturnedToCenter = true;
        }
      } else if (queenPocketedThisShot) {
        if (anyPuckPocketed) {
          state.queenState =
            activeTeam === 0 ? QueenState.CoveredTeam0 : QueenState.CoveredTeam1;
          queenCoveredThisShot = true;
          if (activeTeam === 0) state.team0Score += 50;
          else state.team1Score += 50;
          extraTurnAwarded = true;
        } else {
          state.queenState =
            activeTeam === 0 ? QueenState.PendingCoverTeam0 : QueenState.PendingCoverTeam1;
          extraTurnAwarded = true;
        }
      } else if (anyPuckPocketed) {
        extraTurnAwarded = true;
      }
    }

    const totalRemaining =
      countRemaining(state, PieceKind.White) +
      countRemaining(state, PieceKind.Black) +
      countRemaining(state, PieceKind.Queen);

    if (state.team0Score >= state.freestyleTarget || state.team1Score >= state.freestyleTarget || totalRemaining === 0) {
      state.isFinished = true;
      if (state.team0Score > state.team1Score) state.winnerTeam = 0;
      else if (state.team1Score > state.team0Score) state.winnerTeam = 1;
      else state.winnerTeam = activeTeam;
    }
  } else if (state.mode === CarromMode.TrickShot) {
    const anyTargetPocketed = whitePocketed + blackPocketed > 0;
    const wasPending = state.queenState === QueenState.PendingCoverTeam0;

    if (strikerFouled) {
      if (queenPocketedThisShot || wasPending) {
        if (returnQueenToBoard(state)) queenReturnedToCenter = true;
      }
      if (returnOnePocketedPiece(state, PieceKind.White)) penaltyPiecesReturned++;
      else if (returnOnePocketedPiece(state, PieceKind.Black)) penaltyPiecesReturned++;
    } else if (state.queenState !== QueenState.Removed) {
      if (wasPending) {
        if (anyTargetPocketed) {
          state.queenState = QueenState.CoveredTeam0;
          queenCoveredThisShot = true;
        } else {
          if (returnQueenToBoard(state)) queenReturnedToCenter = true;
        }
      } else if (queenPocketedThisShot) {
        if (anyTargetPocketed) {
          state.queenState = QueenState.CoveredTeam0;
          queenCoveredThisShot = true;
        } else {
          state.queenState = QueenState.PendingCoverTeam0;
        }
      }
    }

    // Guard Queen Trick Shots against unwinnable 0-puck state before Queen is covered (mirrors ClassicQueen)
    const pucksLeftTrick =
      countRemaining(state, PieceKind.White) + countRemaining(state, PieceKind.Black);
    if (state.queenState === QueenState.OnBoard && pucksLeftTrick === 0) {
      if (returnOneFirstAvailable(state)) penaltyPiecesReturned++;
    } else if (state.queenState === QueenState.PendingCoverTeam0 && pucksLeftTrick === 0) {
      if (returnQueenToBoard(state)) queenReturnedToCenter = true;
      if (returnOneFirstAvailable(state)) penaltyPiecesReturned++;
    }

    const remainingTargets =
      countRemaining(state, PieceKind.White) +
      countRemaining(state, PieceKind.Black) +
      countRemaining(state, PieceKind.Queen);

    const totalTargets = state.pieces.length - 1;
    state.team0Score = totalTargets - remainingTargets;

    const queenResolved =
      state.queenState === QueenState.Removed || state.queenState === QueenState.CoveredTeam0;

    if (remainingTargets === 0 && queenResolved) {
      state.isFinished = true;
      state.winnerTeam = 0;
      if (state.shotCount <= state.trickParShots) state.trickStarsEarned = 3;
      else if (state.shotCount <= state.trickParShots + 1) state.trickStarsEarned = 2;
      else state.trickStarsEarned = 1;
    } else if (state.shotCount >= state.trickMaxShots) {
      state.isFinished = true;
      state.winnerTeam = 2; // Out of shots
      state.trickStarsEarned = 0;
    }
    extraTurnAwarded = !state.isFinished;
  }

  // Advance turn & reposition striker cleanly on next active seat's baseline
  if (!state.isFinished) {
    if (!extraTurnAwarded) {
      advanceToNextActiveSeat(state);
    }
    state.turnNumber++;
    const safeSlide = findNearestValidStrikerSlide(state, state.activeSeat, 0n);
    const nextPos = getStrikerBaselinePosition(state.activeSeat, state.playerCount, safeSlide);
    striker.x = nextPos.x;
    striker.y = nextPos.y;
    striker.pocketed = false;
  } else {
    striker.pocketed = false;
  }

  return {
    accepted: true,
    rejectReason: ShotRejectReason.None,
    substepsSimulated,
    pieceCollisions,
    wallBounces,
    maxImpactSpeed,
    pocketEvents,
    strikerFouled,
    queenPocketedThisShot,
    queenCoveredThisShot,
    queenReturnedToCenter,
    penaltyPiecesReturned,
    extraTurnAwarded,
    nextSeat: state.activeSeat,
    matchFinished: state.isFinished,
    winnerTeam: state.winnerTeam,
    stateHash: computeStateHash(state),
    trajectory,
  };
}

/**
 * Suppress unused import warnings while keeping oppKind available for clarity.
 */
export function getOpponentKind(seat: number, playerCount: number): PieceKind {
  return getTeamForSeat(seat, playerCount) === 0 ? PieceKind.Black : PieceKind.White;
}
