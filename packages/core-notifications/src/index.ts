export interface QuietHoursConfig {
  startHour: number; // e.g., 22 (10 PM)
  endHour: number;   // e.g., 8  (8 AM)
}

export const DEFAULT_QUIET_HOURS: QuietHoursConfig = {
  startHour: 22,
  endHour: 8
};

export type NotificationChannelId = "daily_drops" | "streak_guard" | "weekly_league";

export interface AndroidNotificationChannelSpec {
  id: NotificationChannelId;
  name: string;
  description: string;
  importance: "default" | "high";
  vibration: boolean;
}

/**
 * Mandatory Android 8+ Notification Channels registered on app launch before
 * scheduling any local retention alerts. Never uses SCHEDULE_EXACT_ALARM.
 */
export const EMPEROR_NOTIFICATION_CHANNELS: readonly AndroidNotificationChannelSpec[] = [
  {
    id: "daily_drops",
    name: "Daily Drops & Rewards",
    description: "Morning daily puzzle, script queue, and 7-day login reward reminders.",
    importance: "default",
    vibration: true
  },
  {
    id: "streak_guard",
    name: "Streak & Rival Queue Alerts",
    description: "Evening streak protection and Weekly Rival League rank updates.",
    importance: "high",
    vibration: true
  },
  {
    id: "weekly_league",
    name: "Weekly League Finale",
    description: "Sunday league promotion results and bonus comeback chests.",
    importance: "default",
    vibration: false
  }
] as const;

export type ScheduledNotificationKind =
  | "morning_daily_drop"
  | "evening_streak_rival"
  | "comeback_gift"
  | "sunday_league_finale";

export interface PlannedNotification {
  id: string;
  channelId: NotificationChannelId;
  kind: ScheduledNotificationKind;
  triggerAt: Date;
  title: string;
  body: string;
  deepLinkRoute: string;
  /** Always false: Android 14/15 prohibits SCHEDULE_EXACT_ALARM for non-alarm apps */
  exact: false;
}

export interface RollingNotificationPlanInput {
  now: Date;
  appId: string;
  appShortName: string;
  playerName: string;
  streakCount: number;
  hasPlayedToday: boolean;
  nextRewardDay: number;
  nextRewardCoins: number;
  rivalAheadName?: string | null;
  rivalPointsGap?: number;
  divisionName?: string;
  morningHour?: number; // default 9 AM
  eveningHour?: number; // default 20 (8 PM)
  quietHours?: QuietHoursConfig;
  customActionNoun?: string; // e.g. "Daily Puzzle" or "Shoot Queue"
}

/**
 * Shifts any scheduled local reminder that lands during quiet sleep hours
 * to the next morning's wake hour so reminders boost retention instead of causing uninstalls.
 */
export function adjustForQuietHours(
  target: Date,
  quiet: QuietHoursConfig = DEFAULT_QUIET_HOURS
): Date {
  const result = new Date(target.getTime());
  const hour = result.getHours();

  const inQuietWindow =
    quiet.startHour > quiet.endHour
      ? hour >= quiet.startHour || hour < quiet.endHour
      : hour >= quiet.startHour && hour < quiet.endHour;

  if (!inQuietWindow) return result;

  if (quiet.startHour > quiet.endHour && hour >= quiet.startHour) {
    result.setDate(result.getDate() + 1);
  }
  result.setHours(quiet.endHour, 0, 0, 0);
  return result;
}

function dayKey(d: Date): string {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
}

/**
 * Generates an Android 14/15-safe, anti-spam capped rolling 7-day schedule of local
 * retention notifications whenever the user opens or backgrounds the app.
 *
 * Rules enforced:
 * - Zero `SCHEDULE_EXACT_ALARM` (`exact: false` always)
 * - Quiet hours respected (`22:00 - 08:00` default)
 * - Strict anti-spam cap: maximum 2 notifications per calendar day
 */
export function buildRollingNotificationPlan(
  input: RollingNotificationPlanInput
): PlannedNotification[] {
  const quiet = input.quietHours ?? DEFAULT_QUIET_HOURS;
  const morningHour = Math.max(quiet.endHour, Math.min(11, input.morningHour ?? 9));
  const eveningHour = Math.max(17, Math.min(quiet.startHour - 1, input.eveningHour ?? 20));
  const actionNoun = input.customActionNoun ?? "Daily Challenge";
  const name = input.playerName.trim() || "Player";

  const candidates: PlannedNotification[] = [];

  // 1. Conditional Evening Streak / Rival Overtake Alert (ONLY if user hasn't played today & evening hasn't passed)
  if (!input.hasPlayedToday) {
    const eveningTarget = new Date(input.now.getTime());
    eveningTarget.setHours(eveningHour, 0, 0, 0);
    if (eveningTarget.getTime() > input.now.getTime() + 10 * 60 * 1000) {
      const safeTrigger = adjustForQuietHours(eveningTarget, quiet);
      const rivalSnippet =
        input.rivalAheadName && typeof input.rivalPointsGap === "number"
          ? `${input.rivalAheadName} is just ${input.rivalPointsGap} pts ahead in ${input.divisionName ?? "your league"}!`
          : `Claim Day ${input.nextRewardDay} (+${input.nextRewardCoins} coins) before midnight.`;
      candidates.push({
        id: `emperor_${input.appId}_evening_streak`,
        channelId: "streak_guard",
        kind: "evening_streak_rival",
        triggerAt: safeTrigger,
        title:
          input.streakCount > 0
            ? `Protect your ${input.streakCount}-day streak, ${name}!`
            : `${input.appShortName}: Ready for a quick win?`,
        body: rivalSnippet,
        deepLinkRoute: "daily_queue",
        exact: false
      });
    }
  }

  // 2. Rolling Morning Daily Drops (Days +1, +2, +3)
  const morningCopies = [
    `Day ${input.nextRewardDay} Reward (+${input.nextRewardCoins} coins) & fresh ${actionNoun} are live.`,
    input.rivalAheadName
      ? `${input.rivalAheadName} climbed the queue overnight — play today's ${actionNoun} to overtake!`
      : `Your next ${actionNoun} in ${input.appShortName} is waiting for you.`,
    `Keep your rhythm alive, ${name}! Open ${input.appShortName} for bonus coins & XP.`
  ];

  for (let offset = 1; offset <= 3; offset++) {
    const t = new Date(input.now.getTime());
    t.setDate(t.getDate() + offset);
    t.setHours(morningHour, 0, 0, 0);
    candidates.push({
      id: `emperor_${input.appId}_morning_d${offset}`,
      channelId: "daily_drops",
      kind: "morning_daily_drop",
      triggerAt: adjustForQuietHours(t, quiet),
      title: `${input.appShortName} · Fresh ${actionNoun}`,
      body: morningCopies[offset - 1],
      deepLinkRoute: "daily_queue",
      exact: false
    });
  }

  // 3. Comeback Gift Nudges (+48h, +96h, +7d — auto-cancelled whenever user returns!)
  const comebackOffsets = [
    { days: 2, title: `A welcome-back gift awaits, ${name}`, body: `Claim bonus coins + a fresh ${actionNoun} in ${input.appShortName}.` },
    { days: 4, title: `Your ${input.appShortName} queue misses you`, body: `Jump back in for a 2-minute session & unlock new Customize Studio styles.` },
    { days: 7, title: `7-Day Return Chest unlocked!`, body: `Open ${input.appShortName} to collect your comeback coins & reset your weekly league push.` }
  ];
  for (const cb of comebackOffsets) {
    const t = new Date(input.now.getTime() + cb.days * 24 * 60 * 60 * 1000);
    t.setHours(18, 30, 0, 0);
    candidates.push({
      id: `emperor_${input.appId}_comeback_d${cb.days}`,
      channelId: "weekly_league",
      kind: "comeback_gift",
      triggerAt: adjustForQuietHours(t, quiet),
      title: cb.title,
      body: cb.body,
      deepLinkRoute: "daily_rewards",
      exact: false
    });
  }

  // 4. Next Sunday 18:00 Weekly League Finale Alert
  const daysUntilSunday = (7 - input.now.getDay()) % 7;
  const sunday = new Date(input.now.getTime());
  sunday.setDate(sunday.getDate() + daysUntilSunday);
  sunday.setHours(18, 0, 0, 0);
  if (sunday.getTime() <= input.now.getTime() + 60 * 60 * 1000) {
    sunday.setDate(sunday.getDate() + 7);
  }
  candidates.push({
    id: `emperor_${input.appId}_sunday_finale`,
    channelId: "weekly_league",
    kind: "sunday_league_finale",
    triggerAt: adjustForQuietHours(sunday, quiet),
    title: `${input.divisionName ?? "Weekly"} League closes tonight!`,
    body: `Final 6 hours to lock in a Top 10 promotion spot and collect your weekly chest.`,
    deepLinkRoute: "rival_queue",
    exact: false
  });

  // Sort chronologically and enforce strict anti-spam cap: max 2 alerts per calendar day
  candidates.sort((a, b) => a.triggerAt.getTime() - b.triggerAt.getTime());
  const perDayCount = new Map<string, number>();
  const finalPlan: PlannedNotification[] = [];

  for (const item of candidates) {
    if (item.triggerAt.getTime() <= input.now.getTime()) continue;
    const dk = dayKey(item.triggerAt);
    const count = perDayCount.get(dk) ?? 0;
    if (count >= 2) continue;
    perDayCount.set(dk, count + 1);
    finalPlan.push(item);
  }

  return finalPlan;
}

/**
 * Determines whether to present our custom friendly Notification Priming modal
 * BEFORE triggering the OS permission prompt (never cold-prompt on Launch #1).
 */
export function shouldShowNotificationPriming(params: {
  completedCoreActions: number;
  alreadyPrimed: boolean;
  notificationsEnabled: boolean;
}): boolean {
  if (params.notificationsEnabled || params.alreadyPrimed) return false;
  return params.completedCoreActions >= 1;
}
