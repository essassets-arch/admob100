export type PlatformOS = "android" | "ios";
export type AdEnvironment = "development" | "preview" | "production";

export interface PlatformAdUnits {
  bannerUnitId: string;
  interstitialUnitId: string;
  rewardedUnitId: string;
  appOpenUnitId: string;
}

export interface AdConfig {
  env: AdEnvironment;
  isDevRuntime: boolean;
  platform: PlatformOS;
  interstitialCooldownSec: number;
  appOpenCooldownSec: number;
  android: PlatformAdUnits;
  ios: PlatformAdUnits;
}

/**
 * Official Google AdMob Test Unit IDs.
 * Automatically enforced whenever running in dev/preview or when a placeholder unit ID is detected.
 */
export const GOOGLE_TEST_UNITS: Record<PlatformOS, PlatformAdUnits> = {
  android: {
    bannerUnitId: "ca-app-pub-3940256099942544/9214589741",
    interstitialUnitId: "ca-app-pub-3940256099942544/1033173712",
    rewardedUnitId: "ca-app-pub-3940256099942544/5224354917",
    appOpenUnitId: "ca-app-pub-3940256099942544/9257395921"
  },
  ios: {
    bannerUnitId: "ca-app-pub-3940256099942544/2435281174",
    interstitialUnitId: "ca-app-pub-3940256099942544/4411468910",
    rewardedUnitId: "ca-app-pub-3940256099942544/1712485313",
    appOpenUnitId: "ca-app-pub-3940256099942544/5575463023"
  }
};

export const BANNER_SAFETY_RULES = {
  minVerticalMarginPx: 16,
  minDistanceFromPrimaryCtaPx: 20,
  requireAdDividerBorder: true
} as const;

export function isValidProductionUnitId(unitId: string): boolean {
  if (!unitId || unitId.includes("PLACEHOLDER") || unitId.includes("XXXX")) return false;
  return /^ca-app-pub-\d{16}\/\d{10}$/.test(unitId);
}

/**
 * Resolves the safe Ad Unit ID. NEVER returns a production AdMob ID in debug/dev mode
 * to prevent accidental self-click Invalid Traffic (IVT) account suspensions.
 */
export function resolveSafeAdUnitId(
  config: AdConfig,
  slot: keyof PlatformAdUnits
): { unitId: string; isTestMode: boolean } {
  const testUnit = GOOGLE_TEST_UNITS[config.platform][slot];
  if (config.isDevRuntime || config.env !== "production") {
    return { unitId: testUnit, isTestMode: true };
  }
  const candidate = config[config.platform][slot];
  if (!isValidProductionUnitId(candidate)) {
    return { unitId: testUnit, isTestMode: true };
  }
  return { unitId: candidate, isTestMode: false };
}

export class InterstitialCooldownGuard {
  private lastShownAtMs = 0;
  private shownCountInSession = 0;
  private readonly minCooldownMs: number;
  private readonly maxPerSession: number;

  constructor(cooldownSec = 150, maxPerSession = 8) {
    // Hard floor at 90s to protect user retention and prevent AdMob spam flags
    this.minCooldownMs = Math.max(90, cooldownSec) * 1000;
    this.maxPerSession = Math.max(1, maxPerSession);
  }

  canShow(nowMs = Date.now()): boolean {
    if (this.shownCountInSession >= this.maxPerSession) return false;
    if (this.lastShownAtMs === 0) return true;
    return nowMs - this.lastShownAtMs >= this.minCooldownMs;
  }

  remainingCooldownSec(nowMs = Date.now()): number {
    if (this.lastShownAtMs === 0) return 0;
    const diff = this.minCooldownMs - (nowMs - this.lastShownAtMs);
    return diff > 0 ? Math.ceil(diff / 1000) : 0;
  }

  markShown(nowMs = Date.now()): void {
    this.lastShownAtMs = nowMs;
    this.shownCountInSession += 1;
  }

  resetSession(): void {
    this.lastShownAtMs = 0;
    this.shownCountInSession = 0;
  }
}

export interface RewardedAdDriver {
  isLoaded(): boolean;
  load(): Promise<void>;
  show(): Promise<{ rewarded: boolean; amount?: number; type?: string }>;
}

export async function runRewardedUnlock(
  driver: RewardedAdDriver,
  onRewardEarned: () => void | Promise<void>
): Promise<{ status: "rewarded" | "dismissed" | "unavailable" }> {
  if (!driver.isLoaded()) {
    try {
      await driver.load();
    } catch {
      return { status: "unavailable" };
    }
  }
  if (!driver.isLoaded()) {
    return { status: "unavailable" };
  }
  const result = await driver.show();
  if (result.rewarded) {
    await onRewardEarned();
    return { status: "rewarded" };
  }
  return { status: "dismissed" };
}
