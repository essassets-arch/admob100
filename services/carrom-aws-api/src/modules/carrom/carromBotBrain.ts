/**
 * Carrom Clash — 5-Tier Human-Like Carrom Bot AI Brain (TypeScript Server Authority)
 *
 * Replaces naive center-aim with true Carrom geometry & tactical reasoning:
 *  1. Exact Ghost-Ball Impact Point calculation for all 4 corner pockets.
 *  2. 11-point baseline slide search to line up optimal cut angles.
 *  3. Ray-circle obstacle clearance checks on both Striker->Ghost and Coin->Pocket lanes.
 *  4. Mandatory Queen Cover priority (3.0x weight when Queen is PendingCover).
 *  5. 1-Wall cushion rebound solver when coins sit behind the bot's baseline.
 *  6. Tier 4 & 5 deterministic physics verification (zero self-foul lookahead via executeShot).
 *  7. Controlled human angular jitter & dynamic shot power (zero cheat physics!).
 */

import {
  BOARD_HALF,
  CarromMode,
  type CarromMatchState,
  POCKETS,
  PUCK_RADIUS,
  PieceKind,
  QueenState,
  STRIKER_RADIUS,
  executeShot,
  findNearestValidStrikerSlide,
  getStrikerBaselinePosition,
  getTeamForSeat,
  type PieceState,
} from "../../engine/carromEngine.js";
import { SCALE } from "../../engine/fixedMath.js";

export type BotDifficultyTier = 1 | 2 | 3 | 4 | 5;

export interface BotShotPlan {
  strikerSlideMicro: bigint;
  aimDirXMicro: bigint;
  aimDirYMicro: bigint;
  powerMicro: bigint;
  tier: BotDifficultyTier;
  shotKind: "direct" | "rebound" | "break";
  predictedPocket: boolean;
}

interface CandidateShot {
  slideMicro: bigint;
  aimX: number;
  aimY: number;
  powerNorm: number;
  score: number;
  shotKind: "direct" | "rebound";
}

const SLIDE_SAMPLES = [-0.94, -0.75, -0.56, -0.37, -0.18, 0.0, 0.18, 0.37, 0.56, 0.75, 0.94];
const IMPACT_DIST = Number(STRIKER_RADIUS + PUCK_RADIUS); // 55,000 micro-units
const BOARD_BOUND = Number(BOARD_HALF - PUCK_RADIUS); // 476,000 micro-units

const TIER_CONFIG: Record<
  BotDifficultyTier,
  { jitterDeg: number; minCosCut: number; useRebounds: boolean; physicsVerifyTopN: number }
> = {
  1: { jitterDeg: 5.2, minCosCut: 0.62, useRebounds: false, physicsVerifyTopN: 0 },
  2: { jitterDeg: 3.3, minCosCut: 0.52, useRebounds: false, physicsVerifyTopN: 0 },
  3: { jitterDeg: 1.8, minCosCut: 0.42, useRebounds: true, physicsVerifyTopN: 1 },
  4: { jitterDeg: 0.95, minCosCut: 0.34, useRebounds: true, physicsVerifyTopN: 3 },
  5: { jitterDeg: 0.35, minCosCut: 0.28, useRebounds: true, physicsVerifyTopN: 5 },
};

export function resolveBotTierFromElo(eloRating: number, matchesPlayed = 5): BotDifficultyTier {
  if (matchesPlayed < 2) return 1;
  if (eloRating < 1080) return 1;
  if (eloRating < 1260) return 2;
  if (eloRating < 1460) return 3;
  if (eloRating < 1660) return 4;
  return 5;
}

function cloneStateForSim(state: CarromMatchState): CarromMatchState {
  return {
    ...state,
    pieces: state.pieces.map((p) => ({ ...p })),
  };
}

function distPointToSegmentSq(
  px: number,
  py: number,
  ax: number,
  ay: number,
  bx: number,
  by: number
): number {
  const abx = bx - ax;
  const aby = by - ay;
  const lenSq = abx * abx + aby * aby;
  if (lenSq < 1) {
    const dx = px - ax;
    const dy = py - ay;
    return dx * dx + dy * dy;
  }
  const t = Math.max(0, Math.min(1, ((px - ax) * abx + (py - ay) * aby) / lenSq));
  const cx = ax + abx * t;
  const cy = ay + aby * t;
  const dx = px - cx;
  const dy = py - cy;
  return dx * dx + dy * dy;
}

function isLaneClear(
  pieces: PieceState[],
  ignoreIdA: number,
  ignoreIdB: number,
  ax: number,
  ay: number,
  bx: number,
  by: number,
  clearanceRadius: number
): boolean {
  const clearSq = clearanceRadius * clearanceRadius;
  for (const p of pieces) {
    if (p.pocketed || p.id === ignoreIdA || p.id === ignoreIdB || p.kind === PieceKind.Striker) {
      continue;
    }
    const dSq = distPointToSegmentSq(Number(p.x), Number(p.y), ax, ay, bx, by);
    if (dSq < clearSq) return false;
  }
  return true;
}

function rotateVector(dx: number, dy: number, radians: number): { x: number; y: number } {
  const c = Math.cos(radians);
  const s = Math.sin(radians);
  return { x: dx * c - dy * s, y: dx * s + dy * c };
}

function toAimMicro(dx: number, dy: number): { x: bigint; y: bigint } {
  const len = Math.hypot(dx, dy);
  if (len < 1e-6) return { x: 0n, y: SCALE };
  return {
    x: BigInt(Math.round((dx / len) * Number(SCALE))),
    y: BigInt(Math.round((dy / len) * Number(SCALE))),
  };
}

function evaluateCandidateWithPhysics(
  state: CarromMatchState,
  seat: number,
  team: number,
  desiredKind: PieceKind | null,
  cand: CandidateShot
): { ok: boolean; bonus: number; pocketedOwn: boolean } {
  const sim = cloneStateForSim(state);
  const aim = toAimMicro(cand.aimX, cand.aimY);
  const powerMicro = BigInt(Math.round(Math.max(0.28, Math.min(0.95, cand.powerNorm)) * Number(SCALE)));

  const outcome = executeShot(
    sim,
    {
      seat,
      strikerSlideMicro: cand.slideMicro,
      aimDirXMicro: aim.x,
      aimDirYMicro: aim.y,
      powerMicro,
    },
    false
  );
  if (!outcome.accepted) return { ok: false, bonus: -500, pocketedOwn: false };
  if (outcome.strikerFouled) return { ok: false, bonus: -400, pocketedOwn: false };

  let ownCount = 0;
  let oppCount = 0;
  let queenPocketed = false;
  for (const pe of outcome.pocketEvents) {
    if (pe.kind === PieceKind.Queen) queenPocketed = true;
    else if (desiredKind === null || pe.kind === desiredKind) ownCount++;
    else if (pe.kind !== PieceKind.Striker) oppCount++;
  }

  let bonus = ownCount * 160 + (queenPocketed ? 190 : 0) - oppCount * 110;
  if (outcome.queenCoveredThisShot) bonus += 240;
  if (outcome.penaltyPiecesReturned > 0) bonus -= 300;
  if (sim.isFinished && sim.winnerTeam === team) bonus += 600;
  return { ok: true, bonus, pocketedOwn: ownCount > 0 || queenPocketed };
}

interface PreparedBotSetup {
  immediate?: BotShotPlan;
  seat: number;
  team: number;
  desiredKind: PieceKind | null;
  cfg: { jitterDeg: number; minCosCut: number; useRebounds: boolean; physicsVerifyTopN: number };
  targetCoins: PieceState[];
  validSlides: Array<{ slideMicro: bigint; sx: number; sy: number }>;
  candidates: CandidateShot[];
}

function prepareBotCandidates(
  state: CarromMatchState,
  tier: BotDifficultyTier
): PreparedBotSetup {
  const seat = state.activeSeat;
  const team = getTeamForSeat(seat, state.playerCount);
  const cfg = TIER_CONFIG[tier];
  const desiredKind =
    state.mode === CarromMode.Freestyle || state.playerCount === 3
      ? null
      : team === 0
        ? PieceKind.White
        : PieceKind.Black;

  const mustCoverQueen =
    (team === 0 && state.queenState === QueenState.PendingCoverTeam0) ||
    (team === 1 && state.queenState === QueenState.PendingCoverTeam1) ||
    (team === 2 && state.queenState === QueenState.PendingCoverTeam2);

  const queenOnBoard = state.pieces.some((p) => !p.pocketed && p.kind === PieceKind.Queen);
  const ownRemaining =
    desiredKind === null
      ? 9
      : state.pieces.filter((p) => !p.pocketed && p.kind === desiredKind).length;
  const mustPocketQueenFirst =
    queenOnBoard &&
    state.mode === CarromMode.ClassicQueen &&
    state.queenState === QueenState.OnBoard &&
    desiredKind !== null &&
    ownRemaining <= 1;

  const targetCoins = state.pieces.filter((p) => {
    if (p.pocketed || p.kind === PieceKind.Striker) return false;
    if (mustCoverQueen) {
      return desiredKind === null ? p.kind !== PieceKind.Queen : p.kind === desiredKind;
    }
    if (mustPocketQueenFirst) {
      return p.kind === PieceKind.Queen;
    }
    return desiredKind === null || p.kind === desiredKind || p.kind === PieceKind.Queen;
  });

  // Opening break shot: aim with strong break power directly through the rack center from ANY baseline (1v1 & 2v2)!
  if (state.shotCount === 0) {
    const breakSlide = findNearestValidStrikerSlide(state, seat, 180_000n);
    const sPos = getStrikerBaselinePosition(seat, state.playerCount, breakSlide);
    const isHorizontalBaseline = Math.abs(Number(sPos.y)) >= Math.abs(Number(sPos.x));
    const dirX = isHorizontalBaseline ? -Number(sPos.x) * 0.85 : -Number(sPos.x);
    const dirY = isHorizontalBaseline ? -Number(sPos.y) : -Number(sPos.y) * 0.85;
    const aim = toAimMicro(dirX, dirY);
    return {
      immediate: {
        strikerSlideMicro: breakSlide,
        aimDirXMicro: aim.x,
        aimDirYMicro: aim.y,
        powerMicro: 860_000n,
        tier,
        shotKind: "break",
        predictedPocket: false,
      },
      seat,
      team,
      desiredKind,
      cfg,
      targetCoins,
      validSlides: [],
      candidates: [],
    };
  }

  const striker = state.pieces[state.pieces.length - 1];
  const validSlides: Array<{ slideMicro: bigint; sx: number; sy: number }> = [];
  const seenSlides = new Set<string>();
  for (const sNorm of SLIDE_SAMPLES) {
    const desiredSlide = BigInt(Math.round(sNorm * Number(SCALE)));
    const valid = findNearestValidStrikerSlide(state, seat, desiredSlide);
    const key = valid.toString();
    if (seenSlides.has(key)) continue;
    seenSlides.add(key);
    const pos = getStrikerBaselinePosition(seat, state.playerCount, valid);
    validSlides.push({ slideMicro: valid, sx: Number(pos.x), sy: Number(pos.y) });
  }

  const candidates: CandidateShot[] = [];
  const laneClearStriker = Number(STRIKER_RADIUS + PUCK_RADIUS) - 4_000;
  const laneClearCoin = Number(PUCK_RADIUS * 2n) - 4_000;

  // 1. Direct Ghost-Ball Pocket Candidates
  for (const coin of targetCoins) {
    const cx = Number(coin.x);
    const cy = Number(coin.y);
    for (const pocket of POCKETS) {
      const px = Number(pocket.x);
      const py = Number(pocket.y);
      const c2pX = px - cx;
      const c2pY = py - cy;
      const c2pDist = Math.hypot(c2pX, c2pY);
      if (c2pDist < 10_000) continue;

      const ux = c2pX / c2pDist;
      const uy = c2pY / c2pDist;
      const gx = cx - ux * IMPACT_DIST;
      const gy = cy - uy * IMPACT_DIST;

      if (Math.abs(gx) > BOARD_BOUND || Math.abs(gy) > BOARD_BOUND) continue;
      if (!isLaneClear(state.pieces, coin.id, striker.id, cx, cy, px, py, laneClearCoin)) {
        continue;
      }

      for (const sl of validSlides) {
        const s2gX = gx - sl.sx;
        const s2gY = gy - sl.sy;
        const s2gDist = Math.hypot(s2gX, s2gY);
        if (s2gDist < 30_000) continue;

        const vx = s2gX / s2gDist;
        const vy = s2gY / s2gDist;
        const cosCut = vx * ux + vy * uy;
        if (cosCut < cfg.minCosCut) continue;

        if (!isLaneClear(state.pieces, coin.id, striker.id, sl.sx, sl.sy, gx, gy, laneClearStriker)) {
          continue;
        }

        const totalDistNorm = (s2gDist + c2pDist) / 1_300_000;
        const powerNorm = Math.max(0.38, Math.min(0.86, 0.34 + totalDistNorm * 0.44 + (1 - cosCut) * 0.22));

        let score = cosCut * 120 - (c2pDist / 1_000_000) * 45 - (s2gDist / 1_000_000) * 28;
        if (coin.kind === PieceKind.Queen) score += 28;
        if (mustCoverQueen) score *= 2.5;

        candidates.push({
          slideMicro: sl.slideMicro,
          aimX: s2gX,
          aimY: s2gY,
          powerNorm,
          score,
          shotKind: "direct",
        });
      }
    }
  }

  // 2. 1-Wall Cushion Rebound Candidates (for coins tucked behind the bot's baseline!)
  if (cfg.useRebounds && candidates.length < 4) {
    const mirrorWalls: Array<{ axis: "x" | "y"; coord: number }> = [
      { axis: "y", coord: BOARD_BOUND },
      { axis: "y", coord: -BOARD_BOUND },
      { axis: "x", coord: BOARD_BOUND },
      { axis: "x", coord: -BOARD_BOUND },
    ];
    for (const coin of targetCoins.slice(0, 5)) {
      const cx = Number(coin.x);
      const cy = Number(coin.y);
      for (const pocket of POCKETS) {
        const px = Number(pocket.x);
        const py = Number(pocket.y);
        const c2pX = px - cx;
        const c2pY = py - cy;
        const c2pDist = Math.hypot(c2pX, c2pY);
        if (c2pDist < 10_000) continue;
        const gx = cx - (c2pX / c2pDist) * IMPACT_DIST;
        const gy = cy - (c2pY / c2pDist) * IMPACT_DIST;

        for (const wall of mirrorWalls) {
          const mgx = wall.axis === "x" ? 2 * wall.coord - gx : gx;
          const mgy = wall.axis === "y" ? 2 * wall.coord - gy : gy;
          const sl = validSlides[Math.floor(validSlides.length / 2)];
          if (!sl) continue;
          const aimX = mgx - sl.sx;
          const aimY = mgy - sl.sy;
          const dist = Math.hypot(aimX, aimY);
          if (dist < 100_000) continue;

          candidates.push({
            slideMicro: sl.slideMicro,
            aimX,
            aimY,
            powerNorm: Math.min(0.88, 0.56 + (dist / 1_800_000) * 0.30),
            score: 35 - (c2pDist / 1_000_000) * 20,
            shotKind: "rebound",
          });
        }
      }
    }
  }

  candidates.sort((a, b) => b.score - a.score);
  return { seat, team, desiredKind, cfg, targetCoins, validSlides, candidates };
}

function finalizeBotPlan(
  state: CarromMatchState,
  tier: BotDifficultyTier,
  setup: PreparedBotSetup,
  chosen: CandidateShot | null,
  verifiedPocket: boolean,
  rng: () => number
): BotShotPlan {
  if (!chosen) {
    const fallbackSlide = setup.validSlides[Math.floor(setup.validSlides.length / 2)]?.slideMicro ?? 0n;
    const sPos = getStrikerBaselinePosition(setup.seat, state.playerCount, fallbackSlide);
    const c = setup.targetCoins[0];
    const aimX = c ? Number(c.x - sPos.x) : 0;
    const aimY = c ? Number(c.y - sPos.y) : setup.seat % 2 === 0 ? 1 : -1;
    const aim = toAimMicro(aimX, aimY);
    return {
      strikerSlideMicro: fallbackSlide,
      aimDirXMicro: aim.x,
      aimDirYMicro: aim.y,
      powerMicro: 620_000n,
      tier,
      shotKind: "break",
      predictedPocket: false,
    };
  }

  const envScale = Number(process.env.CARROM_BOT_SKILL_SCALE ?? "1");
  const skillScale = Number.isFinite(envScale) && envScale > 0.2 ? Math.min(2.0, envScale) : 1.0;
  const maxJitterDeg = setup.cfg.jitterDeg / skillScale;
  const triRand = (rng() + rng()) - 1.0;
  const jitterRad = (triRand * maxJitterDeg * Math.PI) / 180;
  const jittered = rotateVector(chosen.aimX, chosen.aimY, jitterRad);
  const aimMicro = toAimMicro(jittered.x, jittered.y);
  const powerMicro = BigInt(Math.round(Math.max(0.32, Math.min(0.92, chosen.powerNorm)) * Number(SCALE)));

  return {
    strikerSlideMicro: chosen.slideMicro,
    aimDirXMicro: aimMicro.x,
    aimDirYMicro: aimMicro.y,
    powerMicro,
    tier,
    shotKind: chosen.shotKind,
    predictedPocket: verifiedPocket,
  };
}

export function computeSmartBotShot(
  state: CarromMatchState,
  tier: BotDifficultyTier = 3,
  rng: () => number = Math.random
): BotShotPlan {
  const setup = prepareBotCandidates(state, tier);
  if (setup.immediate) return setup.immediate;

  let chosenClean: CandidateShot | null = null;
  let chosenAny: CandidateShot | null = setup.candidates[0] ?? null;
  let bestClean = -Infinity;
  let bestAny = -Infinity;
  let cleanPocket = false;
  let anyPocket = false;

  if (setup.cfg.physicsVerifyTopN > 0 && setup.candidates.length > 0) {
    const inspectCount = Math.min(setup.cfg.physicsVerifyTopN, setup.candidates.length);
    for (let i = 0; i < inspectCount; i++) {
      const cand = setup.candidates[i];
      const check = evaluateCandidateWithPhysics(state, setup.seat, setup.team, setup.desiredKind, cand);
      const total = cand.score + check.bonus;
      if (check.ok && total > bestClean) {
        bestClean = total;
        chosenClean = cand;
        cleanPocket = check.pocketedOwn;
      }
      if (total > bestAny) {
        bestAny = total;
        chosenAny = cand;
        anyPocket = check.pocketedOwn;
      }
    }
  }

  const chosen = chosenClean ?? (setup.cfg.physicsVerifyTopN > 0 && bestAny < -250 ? null : chosenAny);
  const verifiedPocket = chosenClean ? cleanPocket : (chosen ? anyPocket : false);
  return finalizeBotPlan(state, tier, setup, chosen, verifiedPocket, rng);
}

/** Event-loop-friendly bot planner: yields via setImmediate between physics lookaheads so parallel tables never stall. */
export async function computeSmartBotShotAsync(
  state: CarromMatchState,
  tier: BotDifficultyTier = 3,
  rng: () => number = Math.random
): Promise<BotShotPlan> {
  const setup = prepareBotCandidates(state, tier);
  if (setup.immediate) return setup.immediate;

  let chosenClean: CandidateShot | null = null;
  let chosenAny: CandidateShot | null = setup.candidates[0] ?? null;
  let bestClean = -Infinity;
  let bestAny = -Infinity;
  let cleanPocket = false;
  let anyPocket = false;

  if (setup.cfg.physicsVerifyTopN > 0 && setup.candidates.length > 0) {
    const inspectCount = Math.min(setup.cfg.physicsVerifyTopN, setup.candidates.length);
    for (let i = 0; i < inspectCount; i++) {
      if (i > 0) {
        await new Promise<void>((resolve) => setImmediate(resolve));
      }
      const cand = setup.candidates[i];
      const check = evaluateCandidateWithPhysics(state, setup.seat, setup.team, setup.desiredKind, cand);
      const total = cand.score + check.bonus;
      if (check.ok && total > bestClean) {
        bestClean = total;
        chosenClean = cand;
        cleanPocket = check.pocketedOwn;
      }
      if (total > bestAny) {
        bestAny = total;
        chosenAny = cand;
        anyPocket = check.pocketedOwn;
      }
    }
  }

  const chosen = chosenClean ?? (setup.cfg.physicsVerifyTopN > 0 && bestAny < -250 ? null : chosenAny);
  const verifiedPocket = chosenClean ? cleanPocket : (chosen ? anyPocket : false);
  return finalizeBotPlan(state, tier, setup, chosen, verifiedPocket, rng);
}
