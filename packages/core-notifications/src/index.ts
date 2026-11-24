export interface QuietHoursConfig {
  startHour: number; // e.g., 22 (10 PM)
  endHour: number;   // e.g., 8  (8 AM)
}

export const DEFAULT_QUIET_HOURS: QuietHoursConfig = {
  startHour: 22,
  endHour: 8
};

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
