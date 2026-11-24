import { describe, expect, it } from "vitest";
import { createPortableBackup, restorePortableBackup } from "@emperor/core-backup";
import { generateDailyPuzzle } from "../dailyGenerator";
import { applyCellTap, applyUndo, createGameSession } from "../gameState";
import { claimMissionReward, computeStudioMissions, recordMissionDelta } from "../missions";
import { CURATED_PUZZLES, getPuzzlesByPack } from "../puzzles";
import { computeLineClues, findSmartDeductiveHint, solveByLineLogic } from "../solver";
import { createDefaultProfile } from "../../storage/nonogramStorage.web";
import { getSagaPuzzle, SAGA_CHAPTERS, TOTAL_SAGA_LEVELS } from "../sagaCatalog";

describe("Nonogram Studio Offline — Mathematical & End-to-End Engine Suite", () => {
  it("computes exact Nikoli clues including empty rows and split runs", () => {
    expect(computeLineClues([0, 0, 0, 0, 0])).toEqual([0]);
    expect(computeLineClues([1, 1, 1, 1, 1])).toEqual([5]);
    expect(computeLineClues([1, 0, 1, 1, 0, 1])).toEqual([1, 2, 1]);
  });

  it("contains 50 curated Kyoto puzzles across 5x5, 10x10, and 15x15 with zero duplicates", () => {
    expect(CURATED_PUZZLES.length).toBe(50);
    expect(getPuzzlesByPack("warmup_5").length).toBe(20);
    expect(getPuzzlesByPack("classic_10").length).toBe(20);
    expect(getPuzzlesByPack("deep_15").length).toBe(10);

    const ids = new Set(CURATED_PUZZLES.map((p) => p.id));
    expect(ids.size).toBe(50);

    const uniqueArtworks = new Set(CURATED_PUZZLES.map((p) => JSON.stringify(p.solution)));
    expect(uniqueArtworks.size).toBe(50);
  });

  it("proves EVERY SINGLE ONE of the 50 curated puzzles is 100% logically solvable with ZERO guessing", () => {
    const unsolvable: string[] = [];
    for (const p of CURATED_PUZZLES) {
      const res = solveByLineLogic(p.rowClues, p.colClues);
      if (!res.solved) {
        unsolvable.push(`${p.id} (${p.title} ${p.size}x${p.size})`);
      } else {
        // Confirm deduced board matches exact target solution!
        for (let r = 0; r < p.size; r++) {
          for (let c = 0; c < p.size; c++) {
            const expected = p.solution[r][c] === 1 ? 1 : 2;
            if (res.board[r][c] !== expected) {
              unsolvable.push(`${p.id} mismatch at (${r},${c})`);
            }
          }
        }
      }
    }
    expect(unsolvable).toEqual([]);
  });

  it("generates deterministic, 100% zero-guess solvable Daily Challenges across 30 consecutive dates", () => {
    for (let day = 1; day <= 30; day++) {
      const key = `2026-11-${String(day).padStart(2, "0")}`;
      const daily = generateDailyPuzzle(key, 10);
      const dailyAgain = generateDailyPuzzle(key, 10);
      expect(daily.solution).toEqual(dailyAgain.solution);
      expect(solveByLineLogic(daily.rowClues, daily.colClues).solved).toBe(true);
    }
  });

  it("plays a complete end-to-end puzzle flow: tap, mistake guard, undo, smart hint, auto-cross & victory", () => {
    const puzzle = CURATED_PUZZLES[0]; // 5x5 Temple Lantern
    let session = createGameSession(puzzle, true);

    // 1. Trigger a deliberate mistake on an empty cell (0,0) -> auto-corrected & +1 mistake
    const wrong = applyCellTap({
      session,
      puzzle,
      row: 0,
      col: 0,
      tool: 1,
      autoCrossCompleted: true
    });
    expect(wrong.outcome).toBe("mistake");
    expect(wrong.session.mistakes).toBe(1);
    expect(wrong.session.board[0][0]).toBe(2);

    // 2. Undo restores empty square cleanly
    session = applyUndo(wrong.session);
    expect(session.board[0][0]).toBe(0);

    // 3. Smart Deductive Hint finds a mathematically forced cell with human explanation
    const hint = findSmartDeductiveHint(session.board, puzzle.solution, puzzle.rowClues, puzzle.colClues);
    expect(hint).not.toBeNull();
    expect(hint!.explanation.length).toBeGreaterThan(20);

    // 4. Solve every ink square -> auto-cross completes & triggers victory
    let lastOutcome = "";
    for (let r = 0; r < puzzle.size; r++) {
      for (let c = 0; c < puzzle.size; c++) {
        if (puzzle.solution[r][c] === 1) {
          const step = applyCellTap({
            session,
            puzzle,
            row: r,
            col: c,
            tool: 1,
            autoCrossCompleted: true
          });
          session = step.session;
          lastOutcome = step.outcome;
        }
      }
    }
    expect(lastOutcome).toBe("completed");
    expect(session.completed).toBe(true);
  });

  it("round-trips encrypted .essbackup profile archives cleanly", () => {
    const raw = createPortableBackup({
      appId: "001",
      appSlug: "nonogram-studio-offline",
      schemaVersion: 1,
      data: { hintsBalance: 8, currentStreak: 12 },
      passphrase: "kyoto-secret"
    });
    const restored = restorePortableBackup<{ hintsBalance: number; currentStreak: number }>({
      rawText: raw,
      expectedAppId: "001",
      passphrase: "kyoto-secret"
    });
    expect(restored.data).toEqual({ hintsBalance: 8, currentStreak: 12 });
  });

  it("tracks Candy-Crush-style starter & daily missions, prevents double claims, and rolls over daily progress cleanly", () => {
    let profile = createDefaultProfile(1763980000000);
    profile.missionProgress.dailyDateKey = "2026-11-24";

    // Stamp 20 ink cells, 8 cross marks, 5 lines, 1 hint, and 1 flawless win on Day 1
    profile = recordMissionDelta(
      profile,
      { inkStamped: 20, crossPlaced: 8, linesCompleted: 5, hintUsed: 1, flawlessWin: 1 },
      "2026-11-24"
    );

    const state = computeStudioMissions(profile, "2026-11-24");
    expect(state.claimableCount).toBe(5); // cross_master, use_hint, flawless, daily_ink, daily_lines

    const firstClaim = claimMissionReward(profile, "starter_flawless", "2026-11-24");
    expect(firstClaim.awardedHints).toBe(3);
    expect(firstClaim.profile.hintsBalance).toBe(profile.hintsBalance + 3);

    // Double-claiming same mission grants 0
    const dupClaim = claimMissionReward(firstClaim.profile, "starter_flawless", "2026-11-24");
    expect(dupClaim.awardedHints).toBe(0);

    // Next calendar day resets daily quest counters automatically while keeping starter progress
    const nextDay = computeStudioMissions(firstClaim.profile, "2026-11-25");
    const nextDayInk = nextDay.daily.find((m) => m.id === "daily_ink_2026-11-25");
    expect(nextDayInk?.current).toBe(0);
    expect(nextDayInk?.completed).toBe(false);
  });

  it("delivers 1,050 multi-chapter Saga levels including zero-guess verified 20x20 Grandmaster boards", () => {
    expect(TOTAL_SAGA_LEVELS).toBe(1050);
    expect(SAGA_CHAPTERS.length).toBe(10);

    const sampleLevels = [1, 50, 75, 220, 520, 810, 960, 1050];
    for (const lvl of sampleLevels) {
      const p = getSagaPuzzle(lvl);
      expect(p.number).toBe(lvl);
      const check = solveByLineLogic(p.rowClues, p.colClues);
      expect(check.solved).toBe(true);
    }

    const grand20 = getSagaPuzzle(810);
    expect(grand20.size).toBe(20);
  });
});
