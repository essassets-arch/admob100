export type TrackingStatus = "granted" | "denied" | "restricted" | "undetermined" | "not_applicable";

export interface UmpConsentOutcome {
  canRequestAds: boolean;
  personalizedAllowed: boolean;
  privacyOptionsRequired: boolean;
}

export interface ConsentResult {
  canRequestAds: boolean;
  requestNonPersonalizedAdsOnly: boolean;
  attStatus: TrackingStatus;
  umpPrivacyOptionsRequired: boolean;
}

export interface ConsentNativeBridge {
  platform: "android" | "ios";
  requestIosAttPermission(): Promise<TrackingStatus>;
  gatherUmpConsent(): Promise<UmpConsentOutcome>;
  showPrivacyOptionsForm?: () => Promise<UmpConsentOutcome>;
}

/**
 * Runs Google UMP GDPR/CCPA FIRST, then Apple iOS ATT SECOND — the strict
 * legal & platform-recommended sequence before initializing Google Mobile Ads SDK.
 *
 * Also respects `personalizedAllowed` (derived from `AdsConsent.getUserChoices().selectPersonalisedAds`)
 * so EEA users who consent only to basic ads never receive personalized requests.
 */
export async function initializeAdConsent(bridge: ConsentNativeBridge): Promise<ConsentResult> {
  let ump: UmpConsentOutcome = {
    canRequestAds: true,
    personalizedAllowed: false,
    privacyOptionsRequired: false
  };

  // Step 1: Google UMP Consent (GDPR / CCPA) FIRST
  try {
    ump = await bridge.gatherUmpConsent();
  } catch {
    // Offline-first fallback: allow contextual/non-personalized ads once network returns
    ump = {
      canRequestAds: true,
      personalizedAllowed: false,
      privacyOptionsRequired: false
    };
  }

  // Step 2: Apple iOS App Tracking Transparency (ATT) SECOND (never obscured by UMP dialog)
  let attStatus: TrackingStatus = "not_applicable";
  if (bridge.platform === "ios") {
    try {
      attStatus = await bridge.requestIosAttPermission();
    } catch {
      attStatus = "denied";
    }
  }

  const iosBlocksPersonalization = bridge.platform === "ios" && attStatus !== "granted";
  return {
    canRequestAds: ump.canRequestAds,
    requestNonPersonalizedAdsOnly: !ump.personalizedAllowed || iosBlocksPersonalization,
    attStatus,
    umpPrivacyOptionsRequired: ump.privacyOptionsRequired
  };
}

/**
 * Opens the mandatory GDPR/CCPA Privacy Options form from Settings
 * and returns the refreshed ConsentResult.
 */
export async function openPrivacyOptions(
  bridge: ConsentNativeBridge,
  currentAttStatus: TrackingStatus
): Promise<ConsentResult> {
  if (!bridge.showPrivacyOptionsForm) {
    return {
      canRequestAds: true,
      requestNonPersonalizedAdsOnly: true,
      attStatus: currentAttStatus,
      umpPrivacyOptionsRequired: false
    };
  }

  const ump = await bridge.showPrivacyOptionsForm();
  const iosBlocksPersonalization = bridge.platform === "ios" && currentAttStatus !== "granted";
  return {
    canRequestAds: ump.canRequestAds,
    requestNonPersonalizedAdsOnly: !ump.personalizedAllowed || iosBlocksPersonalization,
    attStatus: currentAttStatus,
    umpPrivacyOptionsRequired: ump.privacyOptionsRequired
  };
}
