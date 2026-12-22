import {
  CarromMode,
  PieceKind,
  QueenState,
  createStandardMatch,
  createTrickShotMatch,
  executeShot,
  computeStateHash,
  findNearestValidStrikerSlide,
  ShotCommand,
  CarromMatchState,
} from "./carromEngine.js";
import { getTrickShotById } from "./trickShotCatalog.js";

export interface ParityShotRecord {
  shotIndex: number;
  accepted: boolean;
  rejectReason: number;
  substepsSimulated: number;
  pieceCollisions: number;
  wallBounces: number;
  maxImpactSpeed: string;
  pockets: Array<{ substep: number; pieceId: number; kind: number; pocketIndex: number }>;
  strikerFouled: boolean;
  queenPocketedThisShot: boolean;
  queenCoveredThisShot: boolean;
  queenReturnedToCenter: boolean;
  penaltyPiecesReturned: number;
  extraTurnAwarded: boolean;
  nextSeat: number;
  queenState: number;
  team0Score: number;
  team1Score: number;
  team2Score: number;
  matchFinished: boolean;
  winnerTeam: number;
  trickStarsEarned: number;
  stateHash: string;
}

export interface ParityScenarioReport {
  name: string;
  initialHash: string;
  shots: ParityShotRecord[];
  finalHash: string;
}

function runRecordedShot(
  state: CarromMatchState,
  shotIndex: number,
  cmd: ShotCommand
): ParityShotRecord {
  const out = executeShot(state, cmd, false);
  return {
    shotIndex,
    accepted: out.accepted,
    rejectReason: out.rejectReason,
    substepsSimulated: out.substepsSimulated,
    pieceCollisions: out.pieceCollisions,
    wallBounces: out.wallBounces,
    maxImpactSpeed: out.maxImpactSpeed.toString(),
    pockets: out.pocketEvents.map((e) => ({
      substep: e.substep,
      pieceId: e.pieceId,
      kind: e.kind,
      pocketIndex: e.pocketIndex,
    })),
    strikerFouled: out.strikerFouled,
    queenPocketedThisShot: out.queenPocketedThisShot,
    queenCoveredThisShot: out.queenCoveredThisShot,
    queenReturnedToCenter: out.queenReturnedToCenter,
    penaltyPiecesReturned: out.penaltyPiecesReturned,
    extraTurnAwarded: out.extraTurnAwarded,
    nextSeat: out.nextSeat,
    queenState: state.queenState,
    team0Score: state.team0Score,
    team1Score: state.team1Score,
    team2Score: state.team2Score,
    matchFinished: out.matchFinished,
    winnerTeam: out.winnerTeam,
    trickStarsEarned: state.trickStarsEarned,
    stateHash: out.stateHash,
  };
}

/**
 * Deterministic Xorshift64* PRNG (identical 64-bit unsigned arithmetic in TS BigInt and C# ulong).
 */
class DeterministicRng64 {
  private s: bigint;
  constructor(seed: bigint) {
    this.s = BigInt.asUintN(64, seed === 0n ? 0x9e3779b97f4a7c15n : seed);
  }
  nextU64(): bigint {
    let x = this.s;
    x = BigInt.asUintN(64, x ^ (x >> 12n));
    x = BigInt.asUintN(64, x ^ BigInt.asUintN(64, x << 25n));
    x = BigInt.asUintN(64, x ^ (x >> 27n));
    this.s = x;
    return BigInt.asUintN(64, x * 0x2545f4914f6cdd1dn);
  }
  nextRange(minInclusive: bigint, maxInclusive: bigint): bigint {
    const span = maxInclusive - minInclusive + 1n;
    return minInclusive + (this.nextU64() % span);
  }
}

export function runAllParityScenarios(): ParityScenarioReport[] {
  const reports: ParityScenarioReport[] = [];

  // 1. Disc Pool 1v1 Full Break + Multi-Turn Exchange
  {
    const st = createStandardMatch(CarromMode.DiscPool, 2);
    const initialHash = computeStateHash(st);
    const shots: ParityShotRecord[] = [];
    const seq: Array<{ slide: bigint; dx: bigint; dy: bigint; power: bigint }> = [
      { slide: 150_000n, dx: -140_000n, dy: 990_000n, power: 950_000n },
      { slide: -200_000n, dx: 220_000n, dy: -975_000n, power: 820_000n },
      { slide: 0n, dx: 450_000n, dy: 890_000n, power: 760_000n },
      { slide: 300_000n, dx: -620_000n, dy: -780_000n, power: 680_000n },
      { slide: -400_000n, dx: 710_000n, dy: 700_000n, power: 910_000n },
    ];
    for (let i = 0; i < seq.length && !st.isFinished; i++) {
      const safeSlide = findNearestValidStrikerSlide(st, st.activeSeat, seq[i].slide);
      shots.push(
        runRecordedShot(st, i, {
          seat: st.activeSeat,
          strikerSlideMicro: safeSlide,
          aimDirXMicro: seq[i].dx,
          aimDirYMicro: seq[i].dy,
          powerMicro: seq[i].power,
        })
      );
    }
    reports.push({ name: "disc_pool_break_sequence", initialHash, shots, finalHash: computeStateHash(st) });
  }

  // 2. Classic Queen Same-Shot Cover (Queen + White pocketed together)
  {
    const st = createStandardMatch(CarromMode.ClassicQueen, 2);
    // Clear all pieces except Queen (id 0) and White (id 1) + spare White/Black so match stays active
    for (const p of st.pieces) {
      if (p.kind === PieceKind.Striker) continue;
      if (p.id === 0) {
        p.pocketed = false; p.x = 390_000n; p.y = 390_000n; // Queen right at TR pocket mouth
      } else if (p.id === 1) {
        p.pocketed = false; p.x = 335_000n; p.y = 335_000n; // White immediately behind Queen -> double drop!
      } else if (p.id === 3) {
        p.pocketed = false; p.x = -250_000n; p.y = 0n; // Keep 1 White on board so game doesn't end yet
      } else if (p.id === 5) {
        p.pocketed = false; p.x = -380_000n; p.y = 250_000n; // 2nd spare White: 7 own + Covered Queen must NOT win yet
      } else if (p.id === 2) {
        p.pocketed = false; p.x = -250_000n; p.y = 180_000n; // Keep 1 Black on board
      } else {
        p.pocketed = true; p.x = 456_000n; p.y = 456_000n;
      }
    }
    const initialHash = computeStateHash(st);
    // Ghost contact behind White (335k, 335k) along 45 deg = (296_109, 296_109); from (-285k, -345k) -> dx=581_109, dy=641_109
    const shots = [
      runRecordedShot(st, 0, {
        seat: 0,
        strikerSlideMicro: -1_000_000n,
        aimDirXMicro: 581_109n,
        aimDirYMicro: 641_109n,
        powerMicro: 420_000n,
      }),
    ];
    reports.push({ name: "classic_queen_same_shot_cover", initialHash, shots, finalHash: computeStateHash(st) });
  }

  // 3. Classic Queen Pending Cover -> Next Shot Cover
  {
    const st = createStandardMatch(CarromMode.ClassicQueen, 2);
    for (const p of st.pieces) {
      if (p.kind === PieceKind.Striker) continue;
      if (p.id === 0) {
        p.pocketed = false; p.x = 310_000n; p.y = 310_000n; // Queen toward TR
      } else if (p.id === 1) {
        p.pocketed = false; p.x = -310_000n; p.y = 310_000n; // White toward TL
      } else if (p.id === 3) {
        p.pocketed = false; p.x = 0n; p.y = 120_000n; // Extra White
      } else if (p.id === 5) {
        p.pocketed = false; p.x = -420_000n; p.y = -250_000n; // 2nd spare White: 7 own + Covered Queen must NOT win yet
      } else if (p.id === 2) {
        p.pocketed = false; p.x = -120_000n; p.y = -50_000n; // Extra Black
      } else {
        p.pocketed = true; p.x = 456_000n; p.y = 456_000n;
      }
    }
    const initialHash = computeStateHash(st);
    const shots: ParityShotRecord[] = [];
    // Shot 0: Pocket Queen into Top-Right (456k, 456k) from baseline (x=-345k? Wait: slide=-1_000_000 -> x=-285k, y=-345k)
    // Better: vector from (310k,310k) back from (456k,456k) has dir (146,146)=(1,1). Line through (310k,310k) hits y=-345k at x=-345k (out of baseline),
    // so place Queen at (350k, 230k) or shoot from slide=0 (0,-345k) aiming slightly below Queen!
    // Actually: line from (456k, 456k) through (310k, 310k) is x = y; at y = -345k, x = -345k. Wait — let's aim directly at (310k, 310k) from x = -285k, y = -345k -> slight cut puts Queen right in TR pocket!
    shots.push(
      runRecordedShot(st, 0, {
        seat: 0,
        strikerSlideMicro: 300_000n,
        aimDirXMicro: 185_609n,
        aimDirYMicro: 616_109n,
        powerMicro: 420_000n,
      })
    );
    // Shot 1: Cover Queen by pocketing White (-310k, 310k) into Top-Left (-456k, 456k) from (+285k, -345k)
    shots.push(
      runRecordedShot(st, 1, {
        seat: st.activeSeat,
        strikerSlideMicro: 1_000_000n,
        aimDirXMicro: -556_109n,
        aimDirYMicro: 616_109n,
        powerMicro: 350_000n,
      })
    );
    reports.push({ name: "classic_queen_pending_then_cover", initialHash, shots, finalHash: computeStateHash(st) });
  }

  // 4. Classic Queen Pending Cover -> Missed Cover -> Returns To Center
  {
    const st = createStandardMatch(CarromMode.ClassicQueen, 2);
    for (const p of st.pieces) {
      if (p.kind === PieceKind.Striker) continue;
      if (p.id === 0) {
        p.pocketed = false; p.x = 310_000n; p.y = 310_000n;
      } else if (p.id === 1) {
        p.pocketed = false; p.x = 0n; p.y = 0n; // Occupies exact center so spiral placement triggers!
      } else if (p.id === 2) {
        p.pocketed = false; p.x = -200_000n; p.y = 100_000n;
      } else {
        p.pocketed = true; p.x = 456_000n; p.y = 456_000n;
      }
    }
    const initialHash = computeStateHash(st);
    const shots: ParityShotRecord[] = [];
    // Pocket Queen from x=+85_500 (slide=+300_000) cleanly bypassing center puck (0,0)
    shots.push(
      runRecordedShot(st, 0, {
        seat: 0,
        strikerSlideMicro: 300_000n,
        aimDirXMicro: 185_609n,
        aimDirYMicro: 616_109n,
        powerMicro: 420_000n,
      })
    );
    // Deliberately miss cover shot gently to the left wall
    shots.push(
      runRecordedShot(st, 1, {
        seat: st.activeSeat,
        strikerSlideMicro: 0n,
        aimDirXMicro: -1_000_000n,
        aimDirYMicro: 100_000n,
        powerMicro: 100_000n,
      })
    );
    reports.push({ name: "classic_queen_uncovered_return", initialHash, shots, finalHash: computeStateHash(st) });
  }

  // 5. Striker Foul -> Returns Pocketed Piece to Center Spiral + Passes Turn
  {
    const st = createStandardMatch(CarromMode.DiscPool, 2);
    // Mark White id=1 already pocketed so foul has a piece to return; clear pieces along path to BR pocket
    for (const p of st.pieces) {
      if (p.kind === PieceKind.Striker) continue;
      if (p.id === 1) {
        p.pocketed = true; p.x = 456_000n; p.y = 456_000n;
      }
    }
    const initialHash = computeStateHash(st);
    // Aim striker straight from (+285_000, -345_000) into Bottom-Right pocket (+456_000, -456_000)
    const shots = [
      runRecordedShot(st, 0, {
        seat: 0,
        strikerSlideMicro: 1_000_000n,
        aimDirXMicro: 171_000n,
        aimDirYMicro: -111_000n,
        powerMicro: 450_000n,
      }),
    ];
    reports.push({ name: "striker_foul_and_return", initialHash, shots, finalHash: computeStateHash(st) });
  }

  // 6. Freestyle Scoring + Cushion Double Bank
  {
    const st = createStandardMatch(CarromMode.Freestyle, 2, 120);
    const initialHash = computeStateHash(st);
    const shots = [
      // Hard multi-cushion bank shot into rack
      runRecordedShot(st, 0, {
        seat: 0,
        strikerSlideMicro: 700_000n,
        aimDirXMicro: -850_000n,
        aimDirYMicro: 526_000n,
        powerMicro: 1_000_000n,
      }),
      runRecordedShot(st, 1, {
        seat: st.activeSeat,
        strikerSlideMicro: findNearestValidStrikerSlide(st, st.activeSeat, -500_000n),
        aimDirXMicro: 420_000n,
        aimDirYMicro: -907_000n,
        powerMicro: 880_000n,
      }),
    ];
    reports.push({ name: "freestyle_cushion_bank", initialHash, shots, finalHash: computeStateHash(st) });
  }

  // 7. 2v2 Teams Full 4-Seat Rotation
  {
    const st = createStandardMatch(CarromMode.ClassicQueen, 4);
    const initialHash = computeStateHash(st);
    const shots: ParityShotRecord[] = [];
    // Soft non-pocketing shots from all 4 baselines (Bottom -> Right -> Top -> Left -> Bottom)
    const dirs: Array<{ dx: bigint; dy: bigint }> = [
      { dx: 300_000n, dy: 950_000n },
      { dx: -950_000n, dy: 300_000n },
      { dx: -300_000n, dy: -950_000n },
      { dx: 950_000n, dy: -300_000n },
      { dx: 0n, dy: 1_000_000n },
    ];
    for (let i = 0; i < dirs.length && !st.isFinished; i++) {
      const safeSlide = findNearestValidStrikerSlide(st, st.activeSeat, 250_000n);
      shots.push(
        runRecordedShot(st, i, {
          seat: st.activeSeat,
          strikerSlideMicro: safeSlide,
          aimDirXMicro: dirs[i].dx,
          aimDirYMicro: dirs[i].dy,
          powerMicro: 350_000n,
        })
      );
    }
    reports.push({ name: "teams_2v2_4seat_rotation", initialHash, shots, finalHash: computeStateHash(st) });
  }

  // 8. Trick-Shot Level 1 (Solved in 1 shot -> 3 Stars)
  {
    const def = getTrickShotById(1)!;
    const st = createTrickShotMatch(def);
    const initialHash = computeStateHash(st);
    // White puck at (250k, 250k). Ghost ball contact point along 45 deg toward TR pocket (456k, 456k) is (211_109, 211_109).
    // From striker (-285k, -345k): dx = 496_109, dy = 556_109 -> exact center-to-center 45 deg impulse into TR pocket!
    const shots = [
      runRecordedShot(st, 0, {
        seat: 0,
        strikerSlideMicro: -1_000_000n,
        aimDirXMicro: 496_109n,
        aimDirYMicro: 556_109n,
        powerMicro: 350_000n,
      }),
    ];
    reports.push({ name: "trick_shot_level1_3star", initialHash, shots, finalHash: computeStateHash(st) });
  }

  // 9. Deterministic 50-Shot Stress Fuzz (ClassicQueen 2v2)
  {
    const st = createStandardMatch(CarromMode.ClassicQueen, 4);
    const initialHash = computeStateHash(st);
    const rng = new DeterministicRng64(0x2026_0021_c4220a1n);
    const shots: ParityShotRecord[] = [];
    for (let i = 0; i < 50 && !st.isFinished; i++) {
      const desiredSlide = rng.nextRange(-1_000_000n, 1_000_000n);
      const safeSlide = findNearestValidStrikerSlide(st, st.activeSeat, desiredSlide);
      let dx = rng.nextRange(-1_000_000n, 1_000_000n);
      let dy = rng.nextRange(-1_000_000n, 1_000_000n);
      if (dx === 0n && dy === 0n) dy = 1_000_000n;
      const power = rng.nextRange(150_000n, 1_000_000n);
      shots.push(
        runRecordedShot(st, i, {
          seat: st.activeSeat,
          strikerSlideMicro: safeSlide,
          aimDirXMicro: dx,
          aimDirYMicro: dy,
          powerMicro: power,
        })
      );
    }
    reports.push({ name: "stress_fuzz_50_shots_2v2", initialHash, shots, finalHash: computeStateHash(st) });
  }

  // 10. Classic Queen: 8 own coins + Covered Queen does NOT end early; clearing 9th own coin wins with 0 coins left!
  {
    const st = createStandardMatch(CarromMode.ClassicQueen, 2);
    for (const p of st.pieces) {
      if (p.kind === PieceKind.Striker) continue;
      if (p.id === 0) {
        p.pocketed = true; p.x = 456_000n; p.y = 456_000n; // Queen already pocketed & covered by Team 0
      } else if (p.id === 1) {
        p.pocketed = false; p.x = 335_000n; p.y = 335_000n; // Team 0's 8th White at TR pocket mouth
      } else if (p.id === 3) {
        p.pocketed = false; p.x = -335_000n; p.y = 335_000n; // Team 0's 9th (final) White at TL pocket mouth
      } else if (p.id === 2) {
        p.pocketed = false; p.x = -250_000n; p.y = 0n; // Black still on board
      } else if (p.id === 4) {
        p.pocketed = false; p.x = 120_000n; p.y = -60_000n; // 2nd Black still on board
      } else {
        p.pocketed = true; p.x = 456_000n; p.y = 456_000n;
      }
    }
    st.queenState = QueenState.CoveredTeam0;
    const initialHash = computeStateHash(st);
    const shots = [
      // Shot 0: 8th White drops -> 9th White still on board, so match stays active!
      runRecordedShot(st, 0, {
        seat: 0,
        strikerSlideMicro: -1_000_000n,
        aimDirXMicro: 581_109n,
        aimDirYMicro: 641_109n,
        powerMicro: 340_000n,
      }),
      // Shot 1: 9th White drops -> all 9 Whites cleared + Covered Queen = clean win (0 coins left)!
      runRecordedShot(st, 1, {
        seat: st.activeSeat,
        strikerSlideMicro: 1_000_000n,
        aimDirXMicro: -581_109n,
        aimDirYMicro: 641_109n,
        powerMicro: 340_000n,
      }),
    ];
    reports.push({ name: "classic_queen_requires_all_9_coins_after_cover", initialHash, shots, finalHash: computeStateHash(st) });
  }

  // 11. Classic Queen: Sinking 9th own coin while Queen is still OnBoard -> foul returns 1 coin to center (no sudden finish)
  {
    const st = createStandardMatch(CarromMode.ClassicQueen, 2);
    for (const p of st.pieces) {
      if (p.kind === PieceKind.Striker) continue;
      if (p.id === 0) {
        p.pocketed = false; p.x = -200_000n; p.y = 120_000n; // Queen still on board
      } else if (p.id === 1) {
        p.pocketed = false; p.x = 335_000n; p.y = 335_000n; // Team 0's ONLY remaining (9th) White
      } else if (p.id === 2) {
        p.pocketed = false; p.x = 0n; p.y = 0n; // Center occupied to exercise spiral placement
      } else if (p.id === 4) {
        p.pocketed = false; p.x = -250_000n; p.y = -100_000n;
      } else {
        p.pocketed = true; p.x = 456_000n; p.y = 456_000n;
      }
    }
    const initialHash = computeStateHash(st);
    const shots = [
      runRecordedShot(st, 0, {
        seat: 0,
        strikerSlideMicro: 0n,
        aimDirXMicro: 296_109n,
        aimDirYMicro: 641_109n,
        powerMicro: 360_000n,
      }),
    ];
    reports.push({ name: "classic_queen_last_coin_before_queen_foul_return", initialHash, shots, finalHash: computeStateHash(st) });
  }

  // 12. True 3-Player Free-For-All (Seats 0 -> 1 -> 2 -> 0, Queen cover by Seat 2 -> CoveredTeam2 + Team2Score)
  {
    const st = createStandardMatch(CarromMode.ClassicQueen, 3);
    for (const p of st.pieces) {
      if (p.kind === PieceKind.Striker) continue;
      if (p.id === 0) { p.pocketed = false; p.x = -390_000n; p.y = -390_000n; } // Queen near BL pocket
      else if (p.id === 1) { p.pocketed = false; p.x = -335_000n; p.y = -335_000n; } // White near BL pocket
      else if (p.id === 2) { p.pocketed = false; p.x = 180_000n; p.y = -120_000n; }
      else if (p.id === 4) { p.pocketed = false; p.x = -120_000n; p.y = 180_000n; }
      else { p.pocketed = true; p.x = 456_000n; p.y = 456_000n; }
    }
    const initialHash = computeStateHash(st);
    const shots = [
      // Seat 0 gentle shot missing pocket -> advances to Seat 1
      runRecordedShot(st, 0, {
        seat: st.activeSeat,
        strikerSlideMicro: 250_000n,
        aimDirXMicro: 300_000n,
        aimDirYMicro: 950_000n,
        powerMicro: 260_000n,
      }),
      // Seat 1 gentle shot missing pocket -> advances to Seat 2 (North)
      runRecordedShot(st, 1, {
        seat: st.activeSeat,
        strikerSlideMicro: 250_000n,
        aimDirXMicro: -950_000n,
        aimDirYMicro: 300_000n,
        powerMicro: 260_000n,
      }),
      // Seat 2 (North, corner/top-left side) lines up White+Queen into BL (-456k, -456k)
      runRecordedShot(st, 2, {
        seat: st.activeSeat,
        strikerSlideMicro: 1_000_000n,
        aimDirXMicro: -100_000n,
        aimDirYMicro: -995_000n,
        powerMicro: 420_000n,
      }),
      // Rotate through back to Seat 0 cleanly
      runRecordedShot(st, 3, {
        seat: st.activeSeat,
        strikerSlideMicro: 0n,
        aimDirXMicro: 0n,
        aimDirYMicro: 1_000_000n,
        powerMicro: 240_000n,
      }),
    ];
    reports.push({ name: "three_player_ffa_rotation_and_scoring", initialHash, shots, finalHash: computeStateHash(st) });
  }

  return reports;
}
