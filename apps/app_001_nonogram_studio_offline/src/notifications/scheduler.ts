import { Platform } from "react-native";
import {
  buildRollingNotificationPlan,
  EMPEROR_NOTIFICATION_CHANNELS
} from "@emperor/core-notifications";
import {
  buildWeeklyRivalLeague,
  getActiveDailyRewardTier,
  toIsoDate
} from "@emperor/core-retention";
import type { PlayerProfile } from "../engine/types";

let handlerConfigured = false;

/**
 * Registers Android 8+ Notification Channels and foreground display behavior.
 * Safe no-op on Web; NEVER requests SCHEDULE_EXACT_ALARM (Android 14/15 compliant).
 */
export async function ensureNotificationChannelsReady(): Promise<void> {
  if (Platform.OS === "web") return;
  try {
    const Notifications = await import("expo-notifications");
    if (!handlerConfigured) {
      Notifications.setNotificationHandler({
        handleNotification: async () => ({
          shouldShowBanner: true,
          shouldShowList: true,
          shouldPlaySound: false,
          shouldSetBadge: false
        })
      });
      handlerConfigured = true;
    }

    if (Platform.OS === "android") {
      for (const ch of EMPEROR_NOTIFICATION_CHANNELS) {
        await Notifications.setNotificationChannelAsync(ch.id, {
          name: ch.name,
          description: ch.description,
          importance:
            ch.importance === "high"
              ? Notifications.AndroidImportance.HIGH
              : Notifications.AndroidImportance.DEFAULT,
          enableVibrate: ch.vibration
        });
      }
    }
  } catch {
    // Graceful fallback on simulators/unsupported devices
  }
}

/**
 * Requests OS notification permission with clean boolean outcome so callers
 * can roll back toggle state immediately if user denies permission.
 */
export async function requestDailyReminderPermission(): Promise<boolean> {
  if (Platform.OS === "web") return true;
  try {
    await ensureNotificationChannelsReady();
    const Notifications = await import("expo-notifications");
    const current = await Notifications.getPermissionsAsync();
    if (current.granted) return true;
    const requested = await Notifications.requestPermissionsAsync();
    return Boolean(requested.granted);
  } catch {
    return false;
  }
}

/**
 * Cancels stale scheduled notifications and schedules a fresh Android 14/15-safe
 * rolling 7-day retention queue whenever the player opens or completes a session.
 */
export async function syncRollingDailyNotifications(profile: PlayerProfile): Promise<number> {
  if (Platform.OS === "web") return 0;
  try {
    await ensureNotificationChannelsReady();
    const Notifications = await import("expo-notifications");
    await Notifications.cancelAllScheduledNotificationsAsync();

    if (!profile.dailyReminderEnabled) return 0;

    const perm = await Notifications.getPermissionsAsync();
    if (!perm.granted) return 0;

    const now = new Date();
    const todayIso = toIsoDate(now);
    const tier = getActiveDailyRewardTier(profile.retention);
    const board = buildWeeklyRivalLeague(profile.retention, now);

    const plan = buildRollingNotificationPlan({
      now,
      appId: "001",
      appShortName: "Nonogram Studio",
      playerName: profile.retention.profile.displayName,
      streakCount: Math.max(profile.currentStreak, profile.retention.dailyRewards.streakCount),
      hasPlayedToday:
        profile.solvedDailyDates.includes(todayIso) ||
        profile.retention.dailyRewards.lastClaimDate === todayIso,
      nextRewardDay: tier.day,
      nextRewardCoins: tier.coins,
      rivalAheadName: board.rivalDirectlyAhead?.displayName ?? null,
      rivalPointsGap: board.pointsToOvertakeNext,
      divisionName: board.division.name,
      customActionNoun: "Kyoto Daily Nonogram"
    });

    let scheduled = 0;
    for (const item of plan) {
      await Notifications.scheduleNotificationAsync({
        content: {
          title: item.title,
          body: item.body,
          data: { route: item.deepLinkRoute, kind: item.kind },
          ...(Platform.OS === "android" ? { channelId: item.channelId } : {})
        },
        trigger: {
          type: Notifications.SchedulableTriggerInputTypes.DATE,
          date: item.triggerAt
        }
      });
      scheduled += 1;
    }
    return scheduled;
  } catch {
    return 0;
  }
}
