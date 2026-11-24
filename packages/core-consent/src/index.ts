export type TrackingStatus = "granted" | "denied" | "restricted" | "undetermined" | "not_applicable";

export interface ConsentResult {
  canRequestAds: boolean;
  requestNonPersonalizedAdsOnly: boolean;
  attStatus: TrackingStatus;
  umpPrivacyOptionsRequired: boolean;
}

export interface ConsentNativeBridge {
  platform: "android" | "ios";
  requestIosAttPermission(): Promise<TrackingStatus>;
  gatherUmpConsent(): Promise<{
    canRequestAds: boolean;
    personalizedAllowed: boolean;
    privacyOptionsRequired: boolean;
  }>;
}

/**
 * Runs Apple iOS ATT + Google UMP GDPR/CCPA in the strict legal sequence
 * required before initializing Google Mobile Ads SDK.
 */
export async function initializeAdConsent(bridge: ConsentNativeBridge): Promise<ConsentResult> {
  let attStatus: TrackingStatus = "not_applicable";

  if (bridge.platform === "ios") {
    try {
      attStatus = await bridge.requestIosAttPermission();
    } catch {
      attStatus = "denied";
    }
  }

  try {
    const ump = await bridge.gatherUmpConsent();
    const iosBlocksPersonalization = bridge.platform === "ios" && attStatus !== "granted";
    return {
      canRequestAds: ump.canRequestAds,
      requestNonPersonalizedAdsOnly: !ump.personalizedAllowed || iosBlocksPersonalization,
      attStatus,
      umpPrivacyOptionsRequired: ump.privacyOptionsRequired
    };
  } catch {
    // Offline-first fallback: allow contextual/non-personalized ad request once network returns
    return {
      canRequestAds: true,
      requestNonPersonalizedAdsOnly: true,
      attStatus,
      umpPrivacyOptionsRequired: false
    };
  }
}
