export interface ReadinessCheck {
  key: string;
  label: string;
  ok: boolean;
}

export interface MonthlyMetricPoint {
  month: string;
  dau: number;
  impressions: number;
  ecpmUsd: number;
  androidRevenueUsd: number;
  iosRevenueUsd: number;
  totalRevenueUsd: number;
}

export interface AppRecord {
  id: string;
  slug: string;
  name: string;
  shortName: string;
  category: string;
  categoryIndex: number;
  wave: "W1" | "W2" | "W3" | "W4" | "W5";
  engine?: "expo" | "unity";
  status: string;
  androidPackage: string;
  iosBundleId: string;
  tier1Potential: "High" | "Medium";
  competition: "Low" | "Medium" | "High";
  tagline: string;
  summary: string;
  realUseCases: string[];
  coreFeatures: string[];
  retentionHook: string;
  retentionProfile?: {
    multiTabShellReady: boolean;
    interactiveOnboardingReady: boolean;
    actionSfxReady: boolean;
    dailyNotificationsReady: boolean;
    dailyRewardsReady: boolean;
    namesQueueReady: boolean;
    customizeStudioReady: boolean;
    levelsOrRanksReady: boolean;
  };
  optionalAiAddon: {
    enabled: boolean;
    description: string;
    rewardedAdGated: boolean;
  };
  backupStrategy: {
    tier: "os_plus_export" | "os_plus_export_plus_drive";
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
    formats: string[];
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
  readiness: {
    passed: number;
    total: number;
    pct: number;
    checks: ReadinessCheck[];
  };
}

export interface SitemapEntry {
  loc: string;
  path: string;
  type: "home" | "support" | "deletion" | "app_landing" | "privacy_policy";
  appId?: string;
  appName?: string;
  category?: string;
  lastmod: string;
  priority: string;
}

export interface PortfolioPayload {
  config: {
    studioName: string;
    domain: string;
    websiteUrl: string;
    supportEmail: string;
    packagePrefix: string;
    admob: {
      publisherId: string;
      adMobDirectEntry: string;
      defaultInterstitialCooldownSec: number;
    };
  };
  apps: AppRecord[];
  sitemap: {
    generatedAt: string;
    domain: string;
    totalUrls: number;
    countsByType: Record<string, number>;
    entries: SitemapEntry[];
  } | null;
  appAdsTxt: string;
  crossPromoFeed: {
    liveCount: number;
    generatedAt: string;
    apps: Array<{ id: string; slug: string; name: string }>;
  } | null;
}
