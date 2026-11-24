import fs from "node:fs";
import path from "node:path";
import { loadAllManifests, loadPortfolioConfig, REPO_ROOT, SITE_DIST_DIR } from "./catalog-data.js";
import type { AppManifest, PortfolioConfig } from "./types.js";

interface CheckItem {
  key: string;
  label: string;
  passed: boolean;
  detail: string;
}

export function auditApp(app: AppManifest, cfg: PortfolioConfig): CheckItem[] {
  const isProdPub = !cfg.admob.publisherId.includes("XXXX");
  const androidAdMobReady =
    !app.admob.android.appId.includes("PLACEHOLDER") &&
    !app.admob.android.bannerUnitId.includes("PLACEHOLDER");
  const iosAdMobReady =
    !app.admob.ios.appId.includes("PLACEHOLDER") &&
    !app.admob.ios.bannerUnitId.includes("PLACEHOLDER");

  const pngExists = fs.existsSync(path.join(REPO_ROOT, app.assets.iconPngPath));
  const privacyGenerated = fs.existsSync(path.join(SITE_DIST_DIR, "privacy", app.slug, "index.html"));
  const landingGenerated = fs.existsSync(path.join(SITE_DIST_DIR, "apps", app.slug, "index.html"));
  const appDirExists = fs.existsSync(path.join(REPO_ROOT, "apps", `app_${app.id}_${app.slug.replace(/-/g, "_")}`));

  return [
    { key: "icon_png", label: "1024x1024 PNG Logo Rendered", passed: pngExists && app.assets.iconReady, detail: app.assets.iconPngPath },
    { key: "privacy_page", label: "Privacy Policy HTML Generated", passed: privacyGenerated, detail: app.storeListing.privacyPolicyUrl },
    { key: "landing_page", label: "App Landing Page Generated", passed: landingGenerated, detail: app.storeListing.landingPageUrl },
    { key: "expo_scaffold", label: "Expo App Project Scaffolded", passed: appDirExists, detail: `apps/app_${app.id}_${app.slug.replace(/-/g, "_")}` },
    { key: "admob_pub", label: "Real AdMob Publisher ID Configured", passed: isProdPub, detail: cfg.admob.publisherId },
    { key: "admob_android", label: "Real Android AdMob Unit IDs Set", passed: androidAdMobReady, detail: app.admob.android.appId },
    { key: "admob_ios", label: "Real iOS AdMob Unit IDs Set", passed: iosAdMobReady, detail: app.admob.ios.appId },
    { key: "app_ads_txt", label: "app-ads.txt Verified on Domain", passed: app.compliance.appAdsTxtVerified, detail: `${cfg.websiteUrl}/app-ads.txt` },
    { key: "ump_consent", label: "Google UMP GDPR/CCPA Wired", passed: app.compliance.umpConsentWired, detail: "@emperor/core-consent" },
    { key: "ios_att", label: "iOS ATT Prompt Wired", passed: app.compliance.iosAttWired, detail: "expo-tracking-transparency" },
    { key: "offline_qa", label: "Airplane Mode Offline QA Passed", passed: app.compliance.offlineCoreVerified, detail: "Zero network errors offline" },
    { key: "feature_graphic", label: "Play Store Feature Graphic (1024x500)", passed: app.assets.featureGraphicReady, detail: "Required for Play Store" },
    { key: "screenshots_android", label: "Android Screenshots (>= 6)", passed: app.assets.androidScreenshotsCount >= 6, detail: `${app.assets.androidScreenshotsCount}/6` },
    { key: "screenshots_ios", label: "iOS Screenshots (>= 6)", passed: app.assets.iosScreenshotsCount >= 6, detail: `${app.assets.iosScreenshotsCount}/6` },
    { key: "store_forms", label: "Play Data Safety & iOS Privacy Forms", passed: app.compliance.playDataSafetyDone && app.compliance.iosPrivacyNutritionDone, detail: "Both stores declared" },
    { key: "keystore_backup", label: "Encrypted Keystore Backed Up Offsite", passed: app.compliance.keystoreBackedUp, detail: app.release.keystoreAlias }
  ];
}

const cliArgs = process.argv.slice(2).filter((a) => a !== "--");
const target = cliArgs[0] ?? "--summary";
const cfg = loadPortfolioConfig();
const apps = loadAllManifests();

if (target === "--summary" || target === "--all") {
  const rows = apps.map((a) => {
    const checks = auditApp(a, cfg);
    const passed = checks.filter((c) => c.passed).length;
    return { id: a.id, name: a.shortName, wave: a.wave, status: a.status, score: `${passed}/${checks.length}` };
  });
  console.log(`[audit] Portfolio Readiness Summary (${apps.length} apps):`);
  for (const r of rows.slice(0, 15)) {
    console.log(`  #${r.id} [${r.wave}] ${r.name.padEnd(18)} | ${r.status.padEnd(12)} | Ready: ${r.score}`);
  }
  console.log(`  ... run "pnpm run audit:app 001" for detailed 16-point checklist of any app 001..100.`);
} else {
  const padded = target.padStart(3, "0");
  const app = apps.find((a) => a.id === padded || a.slug === target);
  if (!app) {
    console.error(`[audit] App "${target}" not found.`);
    process.exit(1);
  }
  const checks = auditApp(app, cfg);
  const passed = checks.filter((c) => c.passed).length;
  console.log(`\n=== Readiness Gate: #${app.id} ${app.name} (${app.wave} · ${app.status}) ===`);
  console.log(`Score: ${passed}/${checks.length} (${Math.round((passed / checks.length) * 100)}%)\n`);
  for (const c of checks) {
    console.log(`  ${c.passed ? "[PASS]" : "[TODO]"} ${c.label.padEnd(38)} -> ${c.detail}`);
  }
}
