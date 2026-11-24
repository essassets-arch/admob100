import { describe, expect, it } from "vitest";
import {
  awardActivityProgress,
  buildSevenDayChallengeQueue,
  buildWeeklyRivalLeague,
  canClaimDailyReward,
  claimDailyReward,
  completeHeadDomainQueueItem,
  createDefaultRetentionState,
  enqueueDomainItem,
  getRankInfo,
  grantCosmeticRewardedTrial,
  isCosmeticUsable,
  moveDomainQueueItem,
  rolloverWeeklyLeagueIfNeeded,
  unlockCosmeticWithCoins,
  updatePlayerProfile,
  type CosmeticItem
} from "./index.js";

describe("@emperor/core-retention", () => {
  const now = new Date(2026, 10, 24, 14, 0, 0); // Tue Nov 24 2026

  it("handles 7-day escalating rewards, 2x rewarded multiplier, and automatic Streak-Freeze", () => {
    let state = createDefaultRetentionState({
      appId: "001",
      defaultThemeId: "kyoto_washi",
      now
    });

    expect(canClaimDailyReward(state, "2026-11-24")).toBe(true);
    const day1 = claimDailyReward(state, "2026-11-24", { doubledByRewardedAd: true });
    expect(day1.claimedDay).toBe(1);
    expect(day1.coinsAwarded).toBe(80); // 40 * 2
    expect(day1.doubled).toBe(true);
    expect(day1.state.dailyRewards.streakCount).toBe(1);
    expect(canClaimDailyReward(day1.state, "2026-11-24")).toBe(false);

    // Miss Nov 25 -> return Nov 26: automatic Streak Freeze saves streak!
    const day2Saved = claimDailyReward(day1.state, "2026-11-26");
    expect(day2Saved.streakFreezeUsed).toBe(true);
    expect(day2Saved.state.dailyRewards.streakCount).toBe(2);
    expect(day2Saved.state.wallet.streakFreezes).toBe(0);
  });

  it("builds a deterministic 30-name Weekly Rival League and settles promotions on week rollover", () => {
    let state = createDefaultRetentionState({ appId: "001", defaultThemeId: "kyoto_washi", now });
    state = updatePlayerProfile(state, { displayName: "Akira" });
    state = awardActivityProgress(state, { xp: 200, coins: 150, leaguePoints: 999 });

    const board1 = buildWeeklyRivalLeague(state, now);
    const board2 = buildWeeklyRivalLeague(state, now);
    expect(board1.standings.length).toBe(30);
    expect(board1.standings.map((s) => s.displayName)).toEqual(board2.standings.map((s) => s.displayName));
    expect(board1.playerRank).toBe(1);
    expect(board1.standings[0].displayName).toBe("Akira");

    // Advance to next week -> promotes Bronze (0) to Silver (1) + awards #1 podium chest (400 coins)
    const nextWeek = new Date(2026, 11, 2, 10, 0, 0);
    const rolled = rolloverWeeklyLeagueIfNeeded(state, nextWeek);
    expect(rolled.rolledOver).toBe(true);
    expect(rolled.state.league.divisionIndex).toBe(1);
    expect(rolled.state.league.lastPromotionDelta).toBe(1);
    expect(rolled.state.league.lastWeekRewardCoins).toBe(400);
    expect(rolled.state.league.playerWeeklyScore).toBe(0);
  });

  it("supports Customize UI Studio coin unlocks, 24h rewarded trials, and rank progression", () => {
    let state = createDefaultRetentionState({ appId: "091", defaultThemeId: "editorial_white", now });
    const themeItem: CosmeticItem = {
      id: "warm_sand",
      kind: "theme",
      name: "Warm Sand Studio",
      subtitle: "Soft editorial paper tone",
      costCoins: 200,
      previewColors: ["#F6F1E7", "#FFFFFF", "#B45309"],
      trialAllowed: true
    };

    // Insufficient coins initially (starts at 120)
    const failUnlock = unlockCosmeticWithCoins(state, themeItem);
    expect(failUnlock.ok).toBe(false);

    // 24h rewarded trial equips immediately
    state = grantCosmeticRewardedTrial(state, themeItem, now, 24);
    expect(isCosmeticUsable(state, themeItem, now)).toBe(true);
    expect(state.customize.equippedThemeId).toBe("warm_sand");

    // Earn coins & permanently unlock
    state = awardActivityProgress(state, { coins: 150, xp: 300 });
    expect(getRankInfo(state.profile.xp).level).toBeGreaterThanOrEqual(2);
    const okUnlock = unlockCosmeticWithCoins(state, themeItem);
    expect(okUnlock.ok).toBe(true);
    expect(okUnlock.state.customize.unlockedIds).toContain("warm_sand");
  });

  it("manages 7-day up-next queue and ordered domain queues (e.g. Shoot Playlist)", () => {
    const drops = buildSevenDayChallengeQueue({
      todayIso: "2026-11-24",
      appId: "001",
      completedDates: ["2026-11-23"]
    });
    expect(drops.length).toBe(7);
    expect(drops[0].status).toBe("completed");
    expect(drops[1].dayLabel).toBe("Today");
    expect(drops[1].status).toBe("active");

    let state = createDefaultRetentionState({ appId: "091", defaultThemeId: "editorial_white", now });
    state = enqueueDomainItem(state, { refId: "s1", label: "Hook Intro" }, now);
    state = enqueueDomainItem(state, { refId: "s2", label: "Product Demo" }, now);
    const secondId = state.domainQueue.items[1].id;
    state = moveDomainQueueItem(state, secondId, "up");
    expect(state.domainQueue.items[0].refId).toBe("s2");
    state = completeHeadDomainQueueItem(state);
    expect(state.domainQueue.items.length).toBe(1);
    expect(state.domainQueue.completedCount).toBe(1);
  });
});
