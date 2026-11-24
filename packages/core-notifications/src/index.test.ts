import { describe, expect, it } from "vitest";
import {
  adjustForQuietHours,
  buildRollingNotificationPlan,
  EMPEROR_NOTIFICATION_CHANNELS,
  shouldShowNotificationPriming
} from "./index.js";

describe("@emperor/core-notifications (v2 Rolling Planner)", () => {
  it("moves late-night reminders to 8:00 AM next morning", () => {
    const late = new Date(2026, 10, 24, 23, 30, 0);
    const shifted = adjustForQuietHours(late);
    expect(shifted.getDate()).toBe(25);
    expect(shifted.getHours()).toBe(8);
    expect(shifted.getMinutes()).toBe(0);
  });

  it("keeps daytime reminders untouched", () => {
    const noon = new Date(2026, 10, 24, 14, 15, 0);
    const shifted = adjustForQuietHours(noon);
    expect(shifted.getTime()).toBe(noon.getTime());
  });

  it("defines 3 Android notification channels and generates an inexact rolling 7-day schedule", () => {
    expect(EMPEROR_NOTIFICATION_CHANNELS.length).toBe(3);

    const plan = buildRollingNotificationPlan({
      now: new Date(2026, 10, 24, 11, 0, 0), // Tuesday 11 AM
      appId: "001",
      appShortName: "Nonogram Studio",
      playerName: "Sora",
      streakCount: 5,
      hasPlayedToday: false,
      nextRewardDay: 4,
      nextRewardCoins: 120,
      rivalAheadName: "Haruto K.",
      rivalPointsGap: 35,
      divisionName: "Silver League"
    });

    expect(plan.length).toBeGreaterThanOrEqual(5);
    expect(plan.every((n) => n.exact === false)).toBe(true);
    expect(plan.some((n) => n.kind === "evening_streak_rival")).toBe(true);
    expect(plan.some((n) => n.kind === "morning_daily_drop")).toBe(true);
    expect(plan.some((n) => n.kind === "sunday_league_finale")).toBe(true);

    // Anti-spam verification: never more than 2 notifications per calendar day & never in quiet hours
    const byDay = new Map<string, number>();
    for (const item of plan) {
      const hr = item.triggerAt.getHours();
      expect(hr >= 8 && hr < 22).toBe(true);
      const dk = item.triggerAt.toISOString().slice(0, 10);
      byDay.set(dk, (byDay.get(dk) ?? 0) + 1);
      expect(byDay.get(dk)!).toBeLessThanOrEqual(2);
    }
  });

  it("omits today's evening streak alert when user already played today", () => {
    const plan = buildRollingNotificationPlan({
      now: new Date(2026, 10, 24, 11, 0, 0),
      appId: "091",
      appShortName: "Teleprompter Studio",
      playerName: "Alex",
      streakCount: 3,
      hasPlayedToday: true,
      nextRewardDay: 2,
      nextRewardCoins: 65
    });
    expect(plan.some((n) => n.kind === "evening_streak_rival")).toBe(false);
  });

  it("only primes notifications after first core action", () => {
    expect(
      shouldShowNotificationPriming({ completedCoreActions: 0, alreadyPrimed: false, notificationsEnabled: false })
    ).toBe(false);
    expect(
      shouldShowNotificationPriming({ completedCoreActions: 1, alreadyPrimed: false, notificationsEnabled: false })
    ).toBe(true);
    expect(
      shouldShowNotificationPriming({ completedCoreActions: 3, alreadyPrimed: true, notificationsEnabled: false })
    ).toBe(false);
  });
});
