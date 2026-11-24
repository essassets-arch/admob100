import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { CATALOG_PART_1 } from "./catalog-part1.js";
import { CATALOG_PART_2 } from "./catalog-part2.js";
import type { AppManifest, CatalogSeedInput, PortfolioConfig } from "./types.js";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
export const REPO_ROOT = path.resolve(__dirname, "../../..");
export const REGISTRY_DIR = path.join(REPO_ROOT, "registry");
export const APPS_REGISTRY_DIR = path.join(REGISTRY_DIR, "apps");
export const ASSETS_STORE_DIR = path.join(REPO_ROOT, "assets_store");
export const SITE_DIST_DIR = path.join(REPO_ROOT, "site", "dist");

export const FULL_CATALOG_SEEDS: CatalogSeedInput[] = [
  ...CATALOG_PART_1,
  ...CATALOG_PART_2
];

export function loadPortfolioConfig(): PortfolioConfig {
  const cfgPath = path.join(REGISTRY_DIR, "portfolio_config.json");
  return JSON.parse(fs.readFileSync(cfgPath, "utf8")) as PortfolioConfig;
}

export function loadAllManifests(): AppManifest[] {
  if (!fs.existsSync(APPS_REGISTRY_DIR)) return [];
  const files = fs
    .readdirSync(APPS_REGISTRY_DIR)
    .filter((f) => f.endsWith(".json"))
    .sort();
  return files.map((f) =>
    JSON.parse(fs.readFileSync(path.join(APPS_REGISTRY_DIR, f), "utf8")) as AppManifest
  );
}

export function getManifestFilename(id: string, slug: string): string {
  return `${id}_${slug.replace(/-/g, "_")}.json`;
}

export const UNITY_GAME_IDS = new Set([
  "006",
  "011",
  "012",
  "013",
  "014",
  "015",
  "016",
  "017",
  "018",
  "019",
  "020",
  "093"
]);

export function buildFullDescription(seed: CatalogSeedInput, cfg: PortfolioConfig): string {
  const useCasesBlock = seed.realUseCases.map((u) => `• ${u}`).join("\n");
  const featuresBlock = seed.coreFeatures.map((f) => `✓ ${f}`).join("\n");
  // Truthful Layers 1+2 store copy (OS Auto Backup + AES-256-GCM .essbackup) — zero unimplemented Layer-3 claims
  const backupLine =
    "Automatic OS cloud backup (Android Google Drive & iOS iCloud) plus 1-tap portable AES-256 encrypted .essbackup export and restore across phones.";

  const aiLine = seed.optionalAi
    ? `\n\nOPTIONAL AI ASSIST:\n${seed.optionalAi.description} Core app remains 100% offline.`
    : "";

  return [
    `${seed.tagline}`,
    "",
    `${seed.summary}`,
    "",
    "REAL-WORLD USE CASES:",
    useCasesBlock,
    "",
    "KEY OFFLINE FEATURES:",
    featuresBlock,
    "",
    "PRIVACY & YOUR DATA BACKUP:",
    `• 100% Offline-First — works reliably in Airplane Mode with zero mandatory sign-up.`,
    `• ${backupLine}`,
    `• Your personal records stay strictly on your device and your own cloud backup — never sold or stored on our servers.`,
    aiLine,
    "",
    `Crafted by ${cfg.studioName} (${cfg.websiteUrl}).`,
    `Support: ${cfg.supportEmail}`
  ]
    .join("\n")
    .trim();
}

export function seedToManifest(seed: CatalogSeedInput, cfg: PortfolioConfig): AppManifest {
  const pkgSlug = seed.slug.replace(/-/g, "_");
  const folderName = `${seed.id}_${pkgSlug}`;

  return {
    id: seed.id,
    slug: seed.slug,
    name: seed.name,
    shortName: seed.shortName,
    category: seed.category,
    categoryIndex: seed.categoryIndex,
    wave: seed.wave,
    engine: UNITY_GAME_IDS.has(seed.id) ? "unity" : "expo",
    status: "planned",
    androidPackage: `${cfg.packagePrefix}.${pkgSlug}`,
    iosBundleId: `${cfg.packagePrefix}.${seed.slug}`,
    tier1Potential: seed.tier1Potential,
    competition: seed.competition,
    tagline: seed.tagline,
    summary: seed.summary,
    realUseCases: seed.realUseCases,
    coreFeatures: seed.coreFeatures,
    retentionHook: seed.retentionHook,
    retentionProfile: {
      multiTabShellReady: false,
      interactiveOnboardingReady: false,
      actionSfxReady: false,
      dailyNotificationsReady: false,
      dailyRewardsReady: false,
      namesQueueReady: false,
      customizeStudioReady: false,
      levelsOrRanksReady: false
    },
    optionalAiAddon: {
      enabled: Boolean(seed.optionalAi),
      description: seed.optionalAi?.description ?? "None — 100% local deterministic engine.",
      rewardedAdGated: Boolean(seed.optionalAi)
    },
    backupStrategy: {
      tier: "os_plus_export",
      osAutoBackup: true,
      portableEncryptedExport: true,
      directDriveAppData: false,
      icloudDriveSync: false
    },
    designIdentity: {
      archetype: seed.archetype,
      primaryColor: seed.primaryColor,
      secondaryColor: seed.secondaryColor,
      accentColor: seed.accentColor,
      surfaceTheme: seed.surfaceTheme,
      iconMotif: seed.iconMotif,
      navigationPattern: seed.navigationPattern
    },
    admob: {
      formats: seed.formats,
      rewardedHook: seed.rewardedHook,
      interstitialTrigger: seed.interstitialTrigger,
      interstitialCooldownSec: cfg.admob.defaultInterstitialCooldownSec,
      mediationEnabled: false,
      android: {
        appId: "ca-app-pub-PLACEHOLDER~ANDROID_APP_ID",
        bannerUnitId: "ca-app-pub-PLACEHOLDER/ANDROID_BANNER",
        interstitialUnitId: "ca-app-pub-PLACEHOLDER/ANDROID_INTERSTITIAL",
        rewardedUnitId: "ca-app-pub-PLACEHOLDER/ANDROID_REWARDED",
        appOpenUnitId: "ca-app-pub-PLACEHOLDER/ANDROID_APP_OPEN"
      },
      ios: {
        appId: "ca-app-pub-PLACEHOLDER~IOS_APP_ID",
        bannerUnitId: "ca-app-pub-PLACEHOLDER/IOS_BANNER",
        interstitialUnitId: "ca-app-pub-PLACEHOLDER/IOS_INTERSTITIAL",
        rewardedUnitId: "ca-app-pub-PLACEHOLDER/IOS_REWARDED",
        appOpenUnitId: "ca-app-pub-PLACEHOLDER/IOS_APP_OPEN"
      }
    },
    storeListing: {
      playTitle: seed.playTitle,
      playShortDescription: seed.playShortDescription,
      appStoreSubtitle: seed.appStoreSubtitle,
      fullDescription: buildFullDescription(seed, cfg),
      keywords: seed.keywords,
      playCategory: seed.playCategory,
      iosCategory: seed.iosCategory,
      privacyPolicyUrl: `${cfg.websiteUrl}/privacy/${seed.slug}/`,
      landingPageUrl: `${cfg.websiteUrl}/apps/${seed.slug}/`,
      playStoreUrl: `https://play.google.com/store/apps/details?id=${cfg.packagePrefix}.${pkgSlug}`,
      appStoreUrl: `https://apps.apple.com/app/id0000000${seed.id}`
    },
    assets: {
      iconPngPath: `assets_store/${folderName}/icon-1024.png`,
      iconSvgPath: `assets_store/${folderName}/icon.svg`,
      iconReady: false,
      adaptiveIconReady: false,
      featureGraphicReady: false,
      androidScreenshotsCount: 0,
      iosScreenshotsCount: 0
    },
    compliance: {
      targetAudience13Plus: true,
      offlineCoreVerified: false,
      umpConsentWired: false,
      iosAttWired: false,
      appAdsTxtVerified: false,
      playDataSafetyDone: false,
      iosPrivacyNutritionDone: false,
      keystoreBackedUp: false,
      gdprPrivacyOptionsReady: false,
      aes256BackupReady: false,
      pageSize16kbVerified: false,
      targetSdkVersion: 36
    },
    release: {
      versionName: "1.0.0",
      versionCode: 1,
      keystoreAlias: `emperor_${seed.id}_${pkgSlug}`,
      androidReleasedAt: null,
      iosReleasedAt: null
    },
    metrics: {
      dau: 0,
      mau: 0,
      installsTotal: 0,
      avgEcpmUsd: 0,
      arpdauUsd: 0,
      androidRevenue30dUsd: 0,
      iosRevenue30dUsd: 0,
      totalRevenue30dUsd: 0,
      lifetimeRevenueUsd: 0,
      storeRating: 0,
      crashFreePct: 100,
      history: []
    }
  };
}
