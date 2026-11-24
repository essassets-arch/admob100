export type WaveId = "W1" | "W2" | "W3" | "W4" | "W5";

export type AppEngine = "expo" | "unity";

export interface RetentionProfile {
  multiTabShellReady: boolean;
  interactiveOnboardingReady: boolean;
  actionSfxReady: boolean;
  dailyNotificationsReady: boolean;
  dailyRewardsReady: boolean;
  namesQueueReady: boolean;
  customizeStudioReady: boolean;
  levelsOrRanksReady: boolean;
}

export type AppStatus =
  | "planned"
  | "spec"
  | "building"
  | "qa"
  | "review_android"
  | "live_android"
  | "review_ios"
  | "live_both"
  | "iterating"
  | "archived";

export type AdFormat = "banner" | "interstitial" | "rewarded" | "native" | "app_open";

export type BackupTier = "os_plus_export" | "os_plus_export_plus_drive";

export interface MonthlyMetricPoint {
  month: string;
  dau: number;
  impressions: number;
  ecpmUsd: number;
  androidRevenueUsd: number;
  iosRevenueUsd: number;
  totalRevenueUsd: number;
}

export interface AppManifest {
  id: string;
  slug: string;
  name: string;
  shortName: string;
  category: string;
  categoryIndex: number;
  wave: WaveId;
  engine: AppEngine;
  status: AppStatus;
  androidPackage: string;
  iosBundleId: string;
  tier1Potential: "High" | "Medium";
  competition: "Low" | "Medium" | "High";
  tagline: string;
  summary: string;
  realUseCases: string[];
  coreFeatures: string[];
  retentionHook: string;
  retentionProfile: RetentionProfile;
  optionalAiAddon: {
    enabled: boolean;
    description: string;
    rewardedAdGated: boolean;
  };
  backupStrategy: {
    tier: BackupTier;
    osAutoBackup: boolean;
    portableEncryptedExport: boolean;
    directDriveAppData: boolean;
    icloudDriveSync: boolean;
  };
  designIdentity: {
    archetype: string;
    primaryColor: string;
    secondaryColor: string;
    accentColor: string;
    surfaceTheme: "light" | "dark" | "adaptive";
    iconMotif: string;
    navigationPattern: string;
  };
  admob: {
    formats: AdFormat[];
    rewardedHook: string;
    interstitialTrigger: string;
    interstitialCooldownSec: number;
    mediationEnabled: boolean;
    android: {
      appId: string;
      bannerUnitId: string;
      interstitialUnitId: string;
      rewardedUnitId: string;
      appOpenUnitId: string;
    };
    ios: {
      appId: string;
      bannerUnitId: string;
      interstitialUnitId: string;
      rewardedUnitId: string;
      appOpenUnitId: string;
    };
  };
  storeListing: {
    playTitle: string;
    playShortDescription: string;
    appStoreSubtitle: string;
    fullDescription: string;
    keywords: string[];
    playCategory: string;
    iosCategory: string;
    privacyPolicyUrl: string;
    landingPageUrl: string;
    playStoreUrl: string;
    appStoreUrl: string;
  };
  assets: {
    iconPngPath: string;
    iconSvgPath: string;
    iconReady: boolean;
    adaptiveIconReady: boolean;
    featureGraphicReady: boolean;
    androidScreenshotsCount: number;
    iosScreenshotsCount: number;
  };
  compliance: {
    targetAudience13Plus: boolean;
    offlineCoreVerified: boolean;
    umpConsentWired: boolean;
    iosAttWired: boolean;
    appAdsTxtVerified: boolean;
    playDataSafetyDone: boolean;
    iosPrivacyNutritionDone: boolean;
    keystoreBackedUp: boolean;
    gdprPrivacyOptionsReady?: boolean;
    aes256BackupReady?: boolean;
    pageSize16kbVerified?: boolean;
    targetSdkVersion: number;
  };
  release: {
    versionName: string;
    versionCode: number;
    keystoreAlias: string;
    androidReleasedAt: string | null;
    iosReleasedAt: string | null;
  };
  metrics: {
    dau: number;
    mau: number;
    installsTotal: number;
    avgEcpmUsd: number;
    arpdauUsd: number;
    androidRevenue30dUsd: number;
    iosRevenue30dUsd: number;
    totalRevenue30dUsd: number;
    lifetimeRevenueUsd: number;
    storeRating: number;
    crashFreePct: number;
    history: MonthlyMetricPoint[];
  };
}

export interface PortfolioConfig {
  studioName: string;
  domain: string;
  websiteUrl: string;
  supportEmail: string;
  packagePrefix: string;
  accountType: {
    googlePlay: string;
    appleDeveloper: string;
    exemptFromPersonal12TesterGate: boolean;
  };
  admob: {
    publisherId: string;
    adMobDirectEntry: string;
    defaultInterstitialCooldownSec: number;
    defaultAppOpenCooldownSec: number;
    minBannerSpacingPx: number;
    mediationThresholdDau: number;
  };
  cadencePolicy: {
    phase0WarmupGapDays: number;
    phase1RampGapDays: number;
    phase2FactoryGapDays: number;
    iosStaggerAfterAndroidDays: number;
    maxFreeEasIosBuildsPerMonth: number;
  };
  backupPolicy: {
    androidAutoBackupLimitMb: number;
    portableExtension: string;
    googleDriveScope: string;
  };
}

export interface CatalogSeedInput {
  id: string;
  slug: string;
  name: string;
  shortName: string;
  category: string;
  categoryIndex: number;
  wave: WaveId;
  tier1Potential: "High" | "Medium";
  competition: "Low" | "Medium" | "High";
  playTitle: string;
  playShortDescription: string;
  appStoreSubtitle: string;
  tagline: string;
  summary: string;
  realUseCases: string[];
  coreFeatures: string[];
  retentionHook: string;
  playCategory: string;
  iosCategory: string;
  keywords: string[];
  formats: AdFormat[];
  rewardedHook: string;
  interstitialTrigger: string;
  backupTier: BackupTier;
  archetype: string;
  primaryColor: string;
  secondaryColor: string;
  accentColor: string;
  surfaceTheme: "light" | "dark" | "adaptive";
  iconMotif: string;
  navigationPattern: string;
  optionalAi?: { description: string };
}
