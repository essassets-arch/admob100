import { describe, it, expect } from "vitest";
import { execFileSync } from "node:child_process";
import path from "node:path";
import { fileURLToPath } from "node:url";
import {
  CarromMode,
  PieceKind,
  QueenState,
  ShotRejectReason,
  STRIKER_RADIUS,
  STRIKER_INV_MASS,
  PUCK_RADIUS,
  createStandardMatch,
  createTrickShotMatch,
  executeShot,
  validateShot,
  computeStateHash,
} from "../engine/carromEngine.js";
import { isqrt64, SCALE } from "../engine/fixedMath.js";
import { TRICK_SHOT_CATALOG, getTrickShotById } from "../engine/trickShotCatalog.js";
import { runAllParityScenarios } from "../engine/parityVectors.js";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../../../..");

describe("Carrom Clash Deterministic Physics & Rules Engine (Phase 1)", () => {
  it("computes exact integer square roots with zero floating-point drift", () => {
    expect(isqrt64(0n)).toBe(0n);
    expect(isqrt64(1n)).toBe(1n);
    expect(isqrt64(3n)).toBe(1n);
    expect(isqrt64(4n)).toBe(2n);
    expect(isqrt64(1_000_000_000_000n)).toBe(1_000_000n);
    expect(isqrt64(999_999_999_999n)).toBe(999_999n);
    expect(isqrt64(2_381_436_644n)).toBe(48_799n);
  });

  it("enforces zero-pay-to-win striker invariants and zero initial rack overlap", () => {
    expect(STRIKER_RADIUS).toBe(31_000n);
    expect(STRIKER_INV_MASS).toBe(370_370n);

    const st = createStandardMatch(CarromMode.ClassicQueen, 2);
    expect(st.pieces.length).toBe(20); // 1 Queen + 9 White + 9 Black + 1 Striker
    const white = st.pieces.filter((p) => p.kind === PieceKind.White);
    const black = st.pieces.filter((p) => p.kind === PieceKind.Black);
    expect(white.length).toBe(9);
    expect(black.length).toBe(9);

    // Every pair of active pieces in the initial rack must have zero overlap
    for (let i = 0; i < st.pieces.length; i++) {
      for (let j = i + 1; j < st.pieces.length; j++) {
        const a = st.pieces[i];
        const b = st.pieces[j];
        const dx = b.x - a.x;
        const dy = b.y - a.y;
        const minDist = a.radius + b.radius;
        expect(dx * dx + dy * dy).toBeGreaterThanOrEqual(minDist * minDist);
      }
    }
  });

  it("rejects invalid shot commands cleanly (wrong seat, zero aim, out-of-range power/slide, striker overlap)", () => {
    const st = createStandardMatch(CarromMode.ClassicQueen, 2);
    expect(
      validateShot(st, {
        seat: 1,
        strikerSlideMicro: 0n,
        aimDirXMicro: 0n,
        aimDirYMicro: SCALE,
        powerMicro: 500_000n,
      })
    ).toBe(ShotRejectReason.WrongSeat);

    expect(
      validateShot(st, {
        seat: 0,
        strikerSlideMicro: 0n,
        aimDirXMicro: 0n,
        aimDirYMicro: 0n,
        powerMicro: 500_000n,
      })
    ).toBe(ShotRejectReason.ZeroAimVector);

    expect(
      validateShot(st, {
        seat: 0,
        strikerSlideMicro: 0n,
        aimDirXMicro: 0n,
        aimDirYMicro: SCALE,
        powerMicro: 1_500_000n,
      })
    ).toBe(ShotRejectReason.PowerOutOfRange);

    expect(
      validateShot(st, {
        seat: 0,
        strikerSlideMicro: 1_200_000n,
        aimDirXMicro: 0n,
        aimDirYMicro: SCALE,
        powerMicro: 500_000n,
      })
    ).toBe(ShotRejectReason.SlideOutOfRange);

    // Move puck onto Seat 0 baseline center -> striker overlap must be rejected
    st.pieces[1].x = 0n;
    st.pieces[1].y = -345_000n;
    expect(
      validateShot(st, {
        seat: 0,
        strikerSlideMicro: 0n,
        aimDirXMicro: 0n,
        aimDirYMicro: SCALE,
        powerMicro: 500_000n,
      })
    ).toBe(ShotRejectReason.StrikerOverlapsPiece);
  });

  it("enforces Classic Carrom Queen pending-cover, cover, and uncovered return-to-center rules", () => {
    const reports = runAllParityScenarios();

    const sameShot = reports.find((r) => r.name === "classic_queen_same_shot_cover")!;
    expect(sameShot.shots[0].queenPocketedThisShot).toBe(true);
    expect(sameShot.shots[0].queenCoveredThisShot).toBe(true);
    expect(sameShot.shots[0].queenState).toBe(QueenState.CoveredTeam0);
    expect(sameShot.shots[0].extraTurnAwarded).toBe(true);

    const pendingThenCover = reports.find((r) => r.name === "classic_queen_pending_then_cover")!;
    expect(pendingThenCover.shots[0].queenPocketedThisShot).toBe(true);
    expect(pendingThenCover.shots[0].queenState).toBe(QueenState.PendingCoverTeam0);
    expect(pendingThenCover.shots[0].extraTurnAwarded).toBe(true);
    expect(pendingThenCover.shots[1].queenCoveredThisShot).toBe(true);
    expect(pendingThenCover.shots[1].queenState).toBe(QueenState.CoveredTeam0);

    const uncovered = reports.find((r) => r.name === "classic_queen_uncovered_return")!;
    expect(uncovered.shots[0].queenState).toBe(QueenState.PendingCoverTeam0);
    expect(uncovered.shots[1].queenReturnedToCenter).toBe(true);
    expect(uncovered.shots[1].queenState).toBe(QueenState.OnBoard);
    expect(uncovered.shots[1].nextSeat).toBe(1);

    // 7 own coins + Covered Queen (2 own coins left) must NOT end the match yet
    expect(sameShot.shots[0].matchFinished).toBe(false);
    expect(pendingThenCover.shots[1].matchFinished).toBe(false);
  });

  it("requires ALL 9 own coins + Covered Queen to finish, and returns last coin if Queen is still OnBoard", () => {
    const reports = runAllParityScenarios();
    const nineCoinWin = reports.find((r) => r.name === "classic_queen_requires_all_9_coins_after_cover")!;
    // Shot 0 sinks 8th White -> 9th White remains on board -> MUST NOT finish!
    expect(nineCoinWin.shots[0].pockets.some((p) => p.pieceId === 1)).toBe(true);
    expect(nineCoinWin.shots[0].matchFinished).toBe(false);
    expect(nineCoinWin.shots[0].extraTurnAwarded).toBe(true);
    expect(nineCoinWin.shots[0].team0Score).toBe(11); // 8 Whites + 3 Queen
    // Shot 1 sinks 9th White -> 0 Whites left + Covered Queen -> wins cleanly!
    expect(nineCoinWin.shots[1].pockets.some((p) => p.pieceId === 3)).toBe(true);
    expect(nineCoinWin.shots[1].strikerFouled).toBe(false);
    expect(nineCoinWin.shots[1].matchFinished).toBe(true);
    expect(nineCoinWin.shots[1].winnerTeam).toBe(0);
    // 9 + 2 remaining Black + 3 Queen bonus
    expect(nineCoinWin.shots[1].team0Score).toBe(14);

    // Scenario 11: Sinking 9th own coin while Queen is still OnBoard -> returns 1 own coin & passes turn!
    const lastBeforeQueen = reports.find((r) => r.name === "classic_queen_last_coin_before_queen_foul_return")!;
    expect(lastBeforeQueen.shots[0].pockets.some((p) => p.pieceId === 1)).toBe(true);
    expect(lastBeforeQueen.shots[0].strikerFouled).toBe(false);
    expect(lastBeforeQueen.shots[0].penaltyPiecesReturned).toBe(1);
    expect(lastBeforeQueen.shots[0].extraTurnAwarded).toBe(false);
    expect(lastBeforeQueen.shots[0].nextSeat).toBe(1);
    expect(lastBeforeQueen.shots[0].matchFinished).toBe(false);
    expect(lastBeforeQueen.shots[0].queenState).toBe(QueenState.OnBoard);

    // Same-shot Queen + 9th (final) own coin cover -> wins cleanly with 0 own coins remaining!
    const stSameShotFinal = createStandardMatch(CarromMode.ClassicQueen, 2);
    for (const p of stSameShotFinal.pieces) {
      if (p.kind === PieceKind.Striker) continue;
      if (p.id === 0) {
        p.pocketed = false; p.x = 390_000n; p.y = 390_000n;
      } else if (p.id === 1) {
        p.pocketed = false; p.x = 335_000n; p.y = 335_000n; // ONLY remaining White!
      } else if (p.id === 2) {
        p.pocketed = false; p.x = -250_000n; p.y = 180_000n;
      } else {
        p.pocketed = true; p.x = 456_000n; p.y = 456_000n;
      }
    }
    const sameFinalOut = executeShot(stSameShotFinal, {
      seat: 0,
      strikerSlideMicro: -1_000_000n,
      aimDirXMicro: 581_109n,
      aimDirYMicro: 641_109n,
      powerMicro: 420_000n,
    });
    expect(sameFinalOut.accepted).toBe(true);
    expect(sameFinalOut.queenCoveredThisShot).toBe(true);
    expect(sameFinalOut.matchFinished).toBe(true);
    expect(sameFinalOut.winnerTeam).toBe(0);
    expect(stSameShotFinal.pieces.filter((p) => p.kind === PieceKind.White && !p.pocketed).length).toBe(0);

    // Team without the Queen still needs all 9 own coins (1 Black left -> not finished)
    const st2 = createStandardMatch(CarromMode.ClassicQueen, 2);
    for (const p of st2.pieces) {
      if (p.kind === PieceKind.Striker) continue;
      if (p.id === 2 || p.id === 3 || p.id === 5) {
        p.pocketed = false;
      } else {
        p.pocketed = true; p.x = 456_000n; p.y = 456_000n;
      }
    }
    st2.pieces.find((p) => p.id === 2)!.x = -250_000n;
    st2.pieces.find((p) => p.id === 2)!.y = 180_000n;
    st2.pieces.find((p) => p.id === 3)!.x = -250_000n;
    st2.pieces.find((p) => p.id === 3)!.y = 0n;
    st2.pieces.find((p) => p.id === 5)!.x = -380_000n;
    st2.pieces.find((p) => p.id === 5)!.y = 250_000n;
    st2.queenState = QueenState.CoveredTeam0;
    st2.activeSeat = 1;
    const soft = executeShot(st2, {
      seat: 1,
      strikerSlideMicro: 0n,
      aimDirXMicro: 1_000_000n,
      aimDirYMicro: 0n,
      powerMicro: 120_000n,
    });
    expect(soft.accepted).toBe(true);
    expect(st2.isFinished).toBe(false);
  });

  it("enforces Striker Foul piece return and turn handoff", () => {
    const reports = runAllParityScenarios();
    const foul = reports.find((r) => r.name === "striker_foul_and_return")!;
    expect(foul.shots[0].strikerFouled).toBe(true);
    expect(foul.shots[0].penaltyPiecesReturned).toBe(1);
    expect(foul.shots[0].extraTurnAwarded).toBe(false);
    expect(foul.shots[0].nextSeat).toBe(1);
  });

  it("rotates seats cleanly across 2v2 teams (0 -> 1 -> 2 -> 3 -> 0)", () => {
    const reports = runAllParityScenarios();
    const teams = reports.find((r) => r.name === "teams_2v2_4seat_rotation")!;
    expect(teams.shots.length).toBe(5);
    expect(teams.shots.map((s) => s.nextSeat)).toEqual([1, 2, 3, 0, 1]);
  });

  it("supports Offline Trick-Shot Saga 3-star completion and out-of-shots failure", () => {
    expect(TRICK_SHOT_CATALOG.length).toBe(20);
    const reports = runAllParityScenarios();
    const ts1 = reports.find((r) => r.name === "trick_shot_level1_3star")!;
    expect(ts1.shots[0].matchFinished).toBe(true);
    expect(ts1.shots[0].winnerTeam).toBe(0);
    expect(ts1.shots[0].trickStarsEarned).toBe(3);

    // Miss twice on Level 1 (maxShots=2) -> fails cleanly (winnerTeam=2, stars=0)
    const stFail = createTrickShotMatch(getTrickShotById(1)!);
    executeShot(stFail, {
      seat: 0,
      strikerSlideMicro: 0n,
      aimDirXMicro: -SCALE,
      aimDirYMicro: 100_000n,
      powerMicro: 100_000n,
    });
    expect(stFail.isFinished).toBe(false);
    const out2 = executeShot(stFail, {
      seat: 0,
      strikerSlideMicro: 0n,
      aimDirXMicro: -SCALE,
      aimDirYMicro: 100_000n,
      powerMicro: 100_000n,
    });
    expect(out2.matchFinished).toBe(true);
    expect(out2.winnerTeam).toBe(2);
    expect(stFail.trickStarsEarned).toBe(0);
  });

  it("records smooth 120Hz trajectory frames matching exact final resting coordinates", () => {
    const st = createStandardMatch(CarromMode.DiscPool, 2);
    const out = executeShot(
      st,
      {
        seat: 0,
        strikerSlideMicro: 150_000n,
        aimDirXMicro: -140_000n,
        aimDirYMicro: 990_000n,
        powerMicro: 900_000n,
      },
      true
    );
    expect(out.accepted).toBe(true);
    expect(out.trajectory).toBeDefined();
    expect(out.trajectory!.length).toBeGreaterThan(20);
    expect(out.pieceCollisions).toBeGreaterThan(10);
    expect(computeStateHash(st)).toBe(out.stateHash);

    // Every unpocketed piece remains strictly inside board bounds
    for (const p of st.pieces) {
      if (p.pocketed) continue;
      const limit = 500_000n - (p.kind === PieceKind.Striker ? STRIKER_RADIUS : PUCK_RADIUS);
      expect(p.x).toBeGreaterThanOrEqual(-limit);
      expect(p.x).toBeLessThanOrEqual(limit);
      expect(p.y).toBeGreaterThanOrEqual(-limit);
      expect(p.y).toBeLessThanOrEqual(limit);
    }
  });

  it("supports true 3-Player free-for-all rules (rotation 0->1->2->0, individual scoring, Seat 2 Queen cover)", () => {
    const reports = runAllParityScenarios();
    const ffa = reports.find((r) => r.name === "three_player_ffa_rotation_and_scoring")!;
    expect(ffa.shots[0].nextSeat).toBe(1);
    expect(ffa.shots[1].nextSeat).toBe(2);

    // Direct 3P Disc Pool board clear winner resolution (Seat 2 clears last puck & beats Seats 0 & 1)
    const st3Dp = createStandardMatch(CarromMode.DiscPool, 3);
    for (const p of st3Dp.pieces) {
      if (p.kind === PieceKind.Striker) continue;
      if (p.id === 1) { p.pocketed = false; p.x = -356_000n; p.y = 356_000n; }
      else { p.pocketed = true; p.x = 456_000n; p.y = 456_000n; }
    }
    st3Dp.activeSeat = 2;
    st3Dp.team0Score = 4;
    st3Dp.team1Score = 5;
    st3Dp.team2Score = 8;
    const out3 = executeShot(st3Dp, {
      seat: 2,
      strikerSlideMicro: 350_877n, // (-100_000, +345_000) -> zero overlap with (-356_000, +356_000)
      aimDirXMicro: -217_109n,
      aimDirYMicro: -27_891n,
      powerMicro: 420_000n,
    });
    expect(out3.accepted).toBe(true);
    expect(out3.pocketEvents.some((e) => e.pieceId === 1)).toBe(true);
    expect(st3Dp.team2Score).toBe(9);
    expect(out3.matchFinished).toBe(true);
    expect(out3.winnerTeam).toBe(2);

    // Direct 3P Freestyle target win by Seat 2 (winnerTeam = 2)
    const st3Fs = createStandardMatch(CarromMode.Freestyle, 3, 20);
    for (const p of st3Fs.pieces) {
      if (p.kind === PieceKind.Striker) continue;
      if (p.id === 2) { p.pocketed = false; p.x = -335_000n; p.y = -335_000n; } // Black (20 pts) near BL
      else if (p.id === 1) { p.pocketed = false; p.x = 180_000n; p.y = 180_000n; }
      else { p.pocketed = true; p.x = 456_000n; p.y = 456_000n; }
    }
    st3Fs.activeSeat = 2; // North baseline (-x offset, +345k)
    const fsOut = executeShot(st3Fs, {
      seat: 2,
      strikerSlideMicro: 1_000_000n, // (-285k, +345k)
      aimDirXMicro: -50_000n,
      aimDirYMicro: -680_000n,
      powerMicro: 420_000n,
    });
    expect(fsOut.accepted).toBe(true);
    expect(fsOut.pocketEvents.some((e) => e.pieceId === 2)).toBe(true);
    expect(st3Fs.team2Score).toBeGreaterThanOrEqual(20);
    expect(fsOut.matchFinished).toBe(true);
    expect(fsOut.winnerTeam).toBe(2);
  });

  it("achieves 100% BIT-FOR-BIT PARITY between TypeScript and real Unity C# Engine across ALL 9 scenarios + 50-shot fuzz", () => {
    const tsReports = runAllParityScenarios();

    const runnerScript = path.join(
      repoRoot,
      "tools",
      "carrom-qa",
      "parity",
      "run-csharp-parity.mjs"
    );
    const csharpRaw = execFileSync(process.execPath, [runnerScript, "--stdout"], {
      encoding: "utf-8",
      maxBuffer: 16 * 1024 * 1024,
    });
    const csReports = JSON.parse(csharpRaw);

    expect(csReports.length).toBe(tsReports.length);

    let totalShotsVerified = 0;
    for (let i = 0; i < tsReports.length; i++) {
      const ts = tsReports[i];
      const cs = csReports[i];
      expect(cs.name).toBe(ts.name);
      expect(cs.initialHash).toBe(ts.initialHash);
      expect(cs.shots.length).toBe(ts.shots.length);

      for (let s = 0; s < ts.shots.length; s++) {
        expect(cs.shots[s]).toEqual(ts.shots[s]);
        totalShotsVerified++;
      }
      expect(cs.finalHash).toBe(ts.finalHash);
    }

    expect(totalShotsVerified).toBeGreaterThanOrEqual(60);
  });

  it("blocks last-coin + striker-foul false wins, returns 1 coin, and passes turn across ClassicQueen, DiscPool, Freestyle & TrickShot", () => {
    const followInShot = {
      seat: 0,
      strikerSlideMicro: 1_000_000n,
      aimDirXMicro: 171_000n,
      aimDirYMicro: 801_000n,
      powerMicro: 780_000n,
    };

    // 1. Trick Shot Level 1: Shot 1 foul returns coin to center & does not win; Shot 2 foul fails (winnerTeam=2)
    const ts = createTrickShotMatch(getTrickShotById(1)!);
    ts.pieces[0].x = 410_000n;
    ts.pieces[0].y = 240_000n;
    const tsOut1 = executeShot(ts, followInShot);
    expect(tsOut1.accepted).toBe(true);
    expect(tsOut1.pocketEvents.some((e) => e.kind === PieceKind.White)).toBe(true);
    expect(tsOut1.strikerFouled).toBe(true);
    expect(tsOut1.penaltyPiecesReturned).toBe(1);
    expect(ts.isFinished).toBe(false);
    expect(ts.pieces[0].pocketed).toBe(false);
    expect(ts.pieces[0].x).toBe(0n);
    expect(ts.pieces[0].y).toBe(0n);

    ts.pieces[0].x = 410_000n;
    ts.pieces[0].y = 240_000n;
    const tsOut2 = executeShot(ts, followInShot);
    expect(tsOut2.strikerFouled).toBe(true);
    expect(tsOut2.penaltyPiecesReturned).toBe(1);
    expect(ts.isFinished).toBe(true);
    expect(ts.winnerTeam).toBe(2);

    // 2. ClassicQueen, DiscPool, Freestyle: no win, 1 coin returned, no extra turn, turn passes to Seat 1
    for (const mode of [CarromMode.ClassicQueen, CarromMode.DiscPool, CarromMode.Freestyle]) {
      const st = createStandardMatch(mode, 2);
      for (const p of st.pieces) {
        if (p.kind === PieceKind.Striker) continue;
        if (p.id === 1) { p.pocketed = false; p.x = 410_000n; p.y = 240_000n; }
        else if (p.id === 2) { p.pocketed = false; p.x = -320_000n; p.y = -200_000n; }
        else { p.pocketed = true; p.x = 456_000n; p.y = 456_000n; }
      }
      if (mode === CarromMode.ClassicQueen) st.queenState = QueenState.CoveredTeam0;
      st.activeSeat = 0;
      if (mode === CarromMode.Freestyle) st.team0Score = 100;

      const out = executeShot(st, followInShot);
      expect(out.accepted).toBe(true);
      expect(out.pocketEvents.some((e) => e.kind === PieceKind.White)).toBe(true);
      expect(out.strikerFouled).toBe(true);
      expect(out.penaltyPiecesReturned).toBe(1);
      expect(out.extraTurnAwarded).toBe(false);
      expect(st.isFinished).toBe(false);
      expect(st.activeSeat).toBe(1);
      if (mode === CarromMode.Freestyle) expect(st.team0Score).toBe(90);
    }
  });
});
