export interface ReviewGateState {
  installedAtMs: number;
  positiveWinCount: number;
  lastPromptedAtMs: number | null;
}

export interface ReviewGatePolicy {
  minInstallAgeDays: number;
  minPositiveWins: number;
  cooldownDays: number;
}

export const DEFAULT_REVIEW_POLICY: ReviewGatePolicy = {
  minInstallAgeDays: 3,
  minPositiveWins: 3,
  cooldownDays: 90
};

const DAY_MS = 24 * 60 * 60 * 1000;

/**
 * Triggers native Play/App Store review dialog ONLY after genuine user wins,
 * driving organic 4.7+ ratings without nagging fresh installs.
 */
export function shouldPromptForStoreReview(
  state: ReviewGateState,
  nowMs = Date.now(),
  policy: ReviewGatePolicy = DEFAULT_REVIEW_POLICY
): boolean {
  if (state.positiveWinCount < policy.minPositiveWins) return false;
  if (nowMs - state.installedAtMs < policy.minInstallAgeDays * DAY_MS) return false;
  if (state.lastPromptedAtMs !== null && nowMs - state.lastPromptedAtMs < policy.cooldownDays * DAY_MS) {
    return false;
  }
  return true;
}
