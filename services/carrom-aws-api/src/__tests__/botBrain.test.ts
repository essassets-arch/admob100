import { describe, expect, it } from "vitest";
import {
  CarromMode,
  PieceKind,
  QueenState,
  createStandardMatch,
  executeShot,
} from "../engine/carromEngine.js";
import { computeSmartBotShot, resolveBotTierFromElo } from "../modules/carrom/carromBotBrain.js";

function makeOpenMidgameBoard(coinPositions: Array<{ kind: PieceKind; x: bigint; y: bigint }>, activeSeat = 1) {
  const state = createStandardMatch(CarromMode.ClassicQueen, 2);
  state.activeSeat = activeSeat;
  state.shotCount = 4;
  state.turnNumber = 4;
  for (const p of state.pieces) {
    if (p.kind !== PieceKind.Striker) p.pocketed = true;
  }
  let idx = 0;
  for (const spec of coinPositions) {
    const slot = state.pieces.find((p) => p.kind === spec.kind && p.pocketed);
    if (slot) {
      slot.pocketed = false;
      slot.x = spec.x;
      slot.y = spec.y;
      slot.vx = 0n;
      slot.vy = 0n;
      idx++;
    }
  }
  return state;
}

describe("Carrom 5-Tier Human-Like Bot AI Brain", () => {
  it("maps ELO & new-player FTUE cleanly across all 5 difficulty tiers", () => {
    expect(resolveBotTierFromElo(1500, 0)).toBe(1);
    expect(resolveBotTierFromElo(950, 10)).toBe(1);
    expect(resolveBotTierFromElo(1180, 10)).toBe(2);
    expect(resolveBotTierFromElo(1380, 10)).toBe(3);
    expect(resolveBotTierFromElo(1560, 10)).toBe(4);
    expect(resolveBotTierFromElo(1800, 10)).toBe(5);
  });

  it("Tier 5 Grandmaster uses ghost-ball aiming + baseline sliding to cleanly pocket open shots with zero fouls", () => {
    const scenarios = [
      [{ kind: PieceKind.Black, x: 260_000n, y: -260_000n }],
      [{ kind: PieceKind.Black, x: -240_000n, y: -250_000n }],
      [{ kind: PieceKind.Black, x: 180_000n, y: -180_000n }],
      [{ kind: PieceKind.Black, x: -310_000n, y: -310_000n }],
      [{ kind: PieceKind.Black, x: 300_000n, y: -290_000n }],
      [{ kind: PieceKind.Black, x: -160_000n, y: -220_000n }],
    ];

    let pocketedCount = 0;
    let fouls = 0;
    for (const sc of scenarios) {
      const st = makeOpenMidgameBoard(sc, 1);
      // Fixed midpoint rng (0.5 -> 0 jitter) to verify exact geometric solver accuracy
      const shot = computeSmartBotShot(st, 5, () => 0.5);
      const outcome = executeShot(
        st,
        {
          seat: 1,
          strikerSlideMicro: shot.strikerSlideMicro,
          aimDirXMicro: shot.aimDirXMicro,
          aimDirYMicro: shot.aimDirYMicro,
          powerMicro: shot.powerMicro,
        },
        false
      );
      expect(outcome.accepted).toBe(true);
      if (outcome.strikerFouled) fouls++;
      if (outcome.pocketEvents.some((pe) => pe.kind === PieceKind.Black)) pocketedCount++;
    }

    expect(fouls).toBe(0);
    expect(pocketedCount).toBeGreaterThanOrEqual(5);
  });

  it("prioritizes covering a PendingCover Red Queen with an own-color coin", () => {
    const st = makeOpenMidgameBoard(
      [
        { kind: PieceKind.Black, x: -250_000n, y: -250_000n },
        { kind: PieceKind.White, x: 260_000n, y: -260_000n },
      ],
      1
    );
    st.queenState = QueenState.PendingCoverTeam1;
    const shot = computeSmartBotShot(st, 5, () => 0.5);
    const outcome = executeShot(
      st,
      {
        seat: 1,
        strikerSlideMicro: shot.strikerSlideMicro,
        aimDirXMicro: shot.aimDirXMicro,
        aimDirYMicro: shot.aimDirYMicro,
        powerMicro: shot.powerMicro,
      },
      false
    );
    expect(outcome.accepted).toBe(true);
    expect(outcome.queenCoveredThisShot).toBe(true);
  });
});
