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
import type { StudioProfile } from "../engine/types";

let handlerConfigured = false;

export async function ensureStudioNotificationChannels(): Promise<void> {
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
    // Graceful simulator no-op
  }
}

export async function requestFilmingReminderPermission(): Promise<boolean> {
  if (Platform.OS === "web") return true;
  try {
    await ensureStudioNotificationChannels();
    const Notifications = await import("expo-notifications");
    const cur = await Notifications.getPermissionsAsync();
    if (cur.granted) return true;
    const req = await Notifications.requestPermissionsAsync();
    return Boolean(req.granted);
  } catch {
    return false;
  }
}

export async function syncCreatorNotifications(profile: StudioProfile): Promise<number> {
  if (Platform.OS === "web") return 0;
  try {
    await ensureStudioNotificationChannels();
    const Notifications = await import("expo-notifications");
    await Notifications.cancelAllScheduledNotificationsAsync();

    if (!profile.dailyReminderEnabled) return 0;
    const perm = await Notifications.getPermissionsAsync();
    if (!perm.granted) return 0;

    const now = new Date();
    const todayIso = toIsoDate(now);
    const tier = getActiveDailyRewardTier(profile.retention);
    const board = buildWeeklyRivalLeague(profile.retention, now);
    const filmedToday = profile.takesHistory.some((t) => t.recordedAt.startsWith(todayIso));

    const plan = buildRollingNotificationPlan({
      now,
      appId: "091",
      appShortName: "Teleprompter Studio",
      playerName: profile.retention.profile.displayName,
      streakCount: profile.retention.dailyRewards.streakCount,
      hasPlayedToday: filmedToday || profile.retention.dailyRewards.lastClaimDate === todayIso,
      nextRewardDay: tier.day,
      nextRewardCoins: tier.coins,
      rivalAheadName: board.rivalDirectlyAhead?.displayName ?? null,
      rivalPointsGap: board.pointsToOvertakeNext,
      divisionName: board.division.name,
      customActionNoun:
        profile.retention.domainQueue.items.length > 0
          ? `Shoot Queue (${profile.retention.domainQueue.items.length} scripts)`
          : "One-Take Filming Session"
    });

    let count = 0;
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
      count += 1;
    }
    return count;
  } catch {
    return 0;
  }
}
