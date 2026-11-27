import fs from "node:fs";
import path from "node:path";
import { describe, expect, it } from "vitest";
import {
  applyAuthoritativeMove,
  computeEloDelta,
  evaluateBrainSpeed,
  generateDeterministicDuelPuzzle,
  isZeroGuessSolvable,
  stripSolutionForClient,
  type CellMark,
} from "../engine/nonogramEngine.js";
import { INK_MASTERS_CATALOG } from "../lib/charactersCatalog.js";
import { TokenService } from "../modules/auth/tokenService.js";
import { loadEnv } from "../config/env.js";
import { InkClashStore } from "../store/dataStore.js";

describe("InkClash Core Nonogram Engine & Catalog Parity", () => {
  it("generates deterministic zero-guess solvable 5x5, 10x10, and 15x15 puzzles", () => {
    const a = generateDeterministicDuelPuzzle("nseed-unit-01", 5);
    const b = generateDeterministicDuelPuzzle("nseed-unit-01", 5);
    expect(a.totalInkCells).toBe(b.totalInkCells);
    expect(a.rowClues).toEqual(b.rowClues);
    expect(a.colClues).toEqual(b.colClues);
    expect(a.rowCluesSerialized.length).toBe(5);
    expect(a.colCluesSerialized.length).toBe(5);
    expect(isZeroGuessSolvable(a.rowClues, a.colClues)).toBe(true);

    const p10 = generateDeterministicDuelPuzzle("nseed-ranked-10", 10);
    expect(p10.size).toBe(10);
    expect(isZeroGuessSolvable(p10.rowClues, p10.colClues)).toBe(true);
    expect(p10.difficultyScore).toBeGreaterThan(a.difficultyScore);

    const p15 = generateDeterministicDuelPuzzle("nseed-gm-15", 15);
    expect(p15.size).toBe(15);
    expect(isZeroGuessSolvable(p15.rowClues, p15.colClues)).toBe(true);
    expect(p15.difficultyScore).toBeGreaterThan(p10.difficultyScore);
  });

  it("strips solution completely from client payload (anti-cheat)", () => {
    const p = generateDeterministicDuelPuzzle("anti-cheat-seed", 5);
    const pub = stripSolutionForClient(p);
    expect("solution" in pub).toBe(false);
    expect(pub.rowClues.length).toBe(5);
    expect(pub.colClues.length).toBe(5);
    expect(pub.rowCluesSerialized.length).toBe(5);
  });

  it("blocks infinite score-farming exploit on repeated CrossOut toggling", () => {
    const p = generateDeterministicDuelPuzzle("nseed-cross-exploit", 5);
    const board: CellMark[] = Array(25).fill(0);
    const rows = new Set<number>();
    const cols = new Set<number>();
    const scoredCross = new Set<number>();

    // Find an empty cell (solution == 0)
    let er = -1;
    let ec = -1;
    for (let r = 0; r < 5 && er < 0; r++) {
      for (let c = 0; c < 5 && ec < 0; c++) {
        if (p.solution[r][c] === 0) {
          er = r;
          ec = c;
        }
      }
    }
    expect(er).toBeGreaterThanOrEqual(0);

    const first = applyAuthoritativeMove(p, board, rows, cols, er, ec, false, scoredCross);
    expect(first.appliedMark).toBe(2);
    expect(first.pointsEarned).toBe(5);

    // Untoggle -> 0 points
    const untoggle = applyAuthoritativeMove(p, board, rows, cols, er, ec, false, scoredCross);
    expect(untoggle.appliedMark).toBe(0);
    expect(untoggle.pointsEarned).toBe(0);

    // Retoggle same cell -> MUST award 0 points (exploit blocked!)
    const retoggle = applyAuthoritativeMove(p, board, rows, cols, er, ec, false, scoredCross);
    expect(retoggle.appliedMark).toBe(2);
    expect(retoggle.pointsEarned).toBe(0);
  });

  it("completes board to 100% and triggers cross-clear ink splash", () => {
    const p = generateDeterministicDuelPuzzle("nseed-cross-test", 5);
    const board: CellMark[] = Array(25).fill(0);
    const rows = new Set<number>();
    const cols = new Set<number>();
    let sawCross = false;
    let last = applyAuthoritativeMove(p, board, rows, cols, -1, -1, true);
    expect(last.accepted).toBe(false);

    for (let r = 0; r < 5; r++) {
      for (let c = 0; c < 5; c++) {
        if (p.solution[r][c] === 1) {
          last = applyAuthoritativeMove(p, board, rows, cols, r, c, true);
          if (last.triggeredCrossClearInkSplash) sawCross = true;
        }
      }
    }
    expect(last.completedBoard).toBe(true);
    expect(last.progressPct).toBe(100);
    expect(sawCross).toBe(true);
  });

  it("evaluates Brain Speed Index (BSI) and ELO deltas accurately", () => {
    const fast = evaluateBrainSpeed(5, 30, 11.5, 0, 16, 2);
    const slow = evaluateBrainSpeed(5, 30, 60, 4, 16, 0);
    expect(fast.bsiScore).toBeGreaterThan(slow.bsiScore);
    expect(fast.globalTopPercent).toBeLessThan(slow.globalTopPercent);

    expect(computeEloDelta(1200, 1200, true)).toBe(16);
    expect(computeEloDelta(1200, 1200, false)).toBe(-16);
  });

  it("matches Unity Assets/Resources/characters_catalog.json 1:1 across all 20 Ink Masters", () => {
    const unityCatalogPath = path.resolve(
      process.cwd(),
      "../../unity/games/game_001_nonogram_duel_studio/Assets/Resources/characters_catalog.json",
    );
    const raw = JSON.parse(fs.readFileSync(unityCatalogPath, "utf8")) as {
      characters: Array<{
        id: string;
        name: string;
        rarity: string;
        requiredPlayerLevel: number;
        coinCost: number;
        chapterName: string;
      }>;
    };
    expect(raw.characters.length).toBe(INK_MASTERS_CATALOG.length);
    for (let i = 0; i < INK_MASTERS_CATALOG.length; i++) {
      const serverCh = INK_MASTERS_CATALOG[i];
      const unityCh = raw.characters[i];
      expect(serverCh.id).toBe(unityCh.id);
      expect(serverCh.name).toBe(unityCh.name);
      expect(serverCh.rarity).toBe(unityCh.rarity);
      expect(serverCh.requiredPlayerLevel).toBe(unityCh.requiredPlayerLevel);
      expect(serverCh.coinCost).toBe(unityCh.coinCost);
      expect(serverCh.chapterName).toBe(unityCh.chapterName);
    }
  });

  it("tracks consecutive daily streaks, consumes Streak Freeze Shield on 1-day skip, and resets on long gap", async () => {
    const store = new InkClashStore();
    const u = await store.createUser("StreakTester", "IN");
    await store.appendWalletEntry(u.id, "freezes", 1, "test_freeze", "test-freeze-1");

    const d1 = await store.claimDailyReward(u.id, "2026-11-01", false);
    expect(d1.ok && d1.dayClaimed).toBe(1);

    // Consecutive day -> Day 2
    const d2 = await store.claimDailyReward(u.id, "2026-11-02", false);
    expect(d2.ok && d2.dayClaimed).toBe(2);

    // Skip 2026-11-03 (gap = 2 days) -> consumes Freeze Shield and advances to Day 3!
    const d3 = await store.claimDailyReward(u.id, "2026-11-04", false);
    expect(d3.ok).toBe(true);
    if (d3.ok) {
      expect(d3.dayClaimed).toBe(3);
      expect(d3.streakFreezeUsed).toBe(true);
    }
    expect(await store.getBalance(u.id, "freezes")).toBe(0);

    // Skip 5 days with 0 freezes -> resets cleanly to Day 1
    const dReset = await store.claimDailyReward(u.id, "2026-11-10", false);
    expect(dReset.ok && dReset.dayClaimed).toBe(1);
    await store.close();
  });

  it("blocks production OAuth verification if client audience allowlist is unconfigured", async () => {
    const prodEnv = loadEnv({
      NODE_ENV: "production",
      JWT_SECRET: "prod-secret-minimum-32-bytes-long-and-random-9999",
      ADMIN_BOOTSTRAP_KEY: "prod-admin-key-from-aws-secrets-999",
      ALLOW_DEV_OAUTH_TOKENS: "false",
      GOOGLE_CLIENT_IDS: "",
    });
    const tokens = new TokenService(prodEnv);
    await expect(tokens.verifyOAuthIdToken("google", "any.token.here")).rejects.toThrow("OAUTH_GOOGLE_AUDIENCE_UNCONFIGURED");
  });
});
