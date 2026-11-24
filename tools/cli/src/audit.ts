import fs from "node:fs";
import path from "node:path";
import { loadAllManifests, loadPortfolioConfig, REPO_ROOT, SITE_DIST_DIR } from "./catalog-data.js";
import type { AppManifest, PortfolioConfig } from "./types.js";

export interface CheckItem {
  key: string;
  group: "brand" | "compliance" | "store";
  label: string;
  passed: boolean;
  detail: string;
}

export function getAppProjectDir(app: AppManifest): { relPath: string; absPath: string } {
  const slugSnake = app.slug.replace(/-/g, "_");
  if (app.engine === "unity") {
    const relPath = `unity/games/game_${app.id}_${slugSnake}`;
    return { relPath, absPath: path.join(REPO_ROOT, relPath) };
  }
  const relPath = `apps/app_${app.id}_${slugSnake}`;
  return { relPath, absPath: path.join(REPO_ROOT, relPath) };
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
  const { relPath, absPath } = getAppProjectDir(app);
  const projectExists = fs.existsSync(absPath);

  const rp = app.retentionProfile ?? {
    multiTabShellReady: false,
    interactiveOnboardingReady: false,
    actionSfxReady: false,
    dailyNotificationsReady: false,
    dailyRewardsReady: false,
    namesQueueReady: false,
    customizeStudioReady: false,
    levelsOrRanksReady: false
  };

  // Static safety verification: no unimplemented Layer-3 Drive claim in store copy
  const claimsDirectDrive =
    /direct google drive app folder/i.test(app.storeListing.fullDescription) ||
    /direct icloud drive sync/i.test(app.storeListing.fullDescription);
  const truthfulBackupCopy = !claimsDirectDrive || app.backupStrategy.directDriveAppData;

  // Static safety verification: ensure Expo app.config.ts does not declare SCHEDULE_EXACT_ALARM
  let noExactAlarm = true;
  if (app.engine !== "unity" && projectExists) {
    const appCfgPath = path.join(absPath, "app.config.ts");
    if (fs.existsSync(appCfgPath)) {
      const cfgSource = fs.readFileSync(appCfgPath, "utf8");
      if (cfgSource.includes("SCHEDULE_EXACT_ALARM")) {
        noExactAlarm = false;
      }
    }
  }

  return [
    // === BRAND & DAILY RETENTION (8) ===
    {
      key: "multi_tab_shell",
      group: "brand",
      label: "Multi-Tab Brand Shell (3-5 Tabs)",
      passed: Boolean(rp.multiTabShellReady),
      detail: app.designIdentity.navigationPattern
    },
    {
      key: "interactive_onboarding",
      group: "brand",
      label: "Day-1 Interactive Onboarding",
      passed: Boolean(rp.interactiveOnboardingReady),
      detail: "Interactive tutorial / first-win guide"
    },
    {
      key: "action_sfx",
      group: "brand",
      label: "Tactile Action SFX & Haptics",
      passed: Boolean(rp.actionSfxReady),
      detail: "Synthesized/pooled SFX + haptics"
    },
    {
      key: "daily_notifications",
      group: "brand",
      label: "Rolling 7-Day Daily Notifications",
      passed: Boolean(rp.dailyNotificationsReady) && noExactAlarm,
      detail: noExactAlarm ? "Inexact Android 14/15-safe schedule" : "FORBIDDEN SCHEDULE_EXACT_ALARM detected"
    },
    {
      key: "daily_rewards",
      group: "brand",
      label: "Daily Login Rewards & Soft Economy",
      passed: Boolean(rp.dailyRewardsReady),
      detail: "7-day rewards + coins/XP + 2x rewarded"
    },
    {
      key: "names_queue",
      group: "brand",
      label: "Names in Queue (Rival / Domain Queue)",
      passed: Boolean(rp.namesQueueReady),
      detail: "Player handle + Weekly Rival / Domain Queue"
    },
    {
      key: "customize_studio",
      group: "brand",
      label: "Design Customize UI Studio",
      passed: Boolean(rp.customizeStudioReady),
      detail: "Earnable themes, frames, skins/HUDs"
    },
    {
      key: "levels_or_ranks",
      group: "brand",
      label: "Multi-Chapter Levels or Mastery Ranks",
      passed: Boolean(rp.levelsOrRanksReady),
      detail: app.retentionHook
    },

    // === COMPLIANCE & TECHNICAL (8) ===
    {
      key: "project_scaffold",
      group: "compliance",
      label: `Project Scaffolded (${app.engine.toUpperCase()})`,
      passed: projectExists,
      detail: relPath
    },
    {
      key: "offline_qa",
      group: "compliance",
      label: "Airplane Mode Offline QA Passed",
      passed: Boolean(app.compliance.offlineCoreVerified),
      detail: "Zero network errors offline"
    },
    {
      key: "ump_and_att",
      group: "compliance",
      label: "Google UMP -> iOS ATT Consent Wired",
      passed: Boolean(app.compliance.umpConsentWired && app.compliance.iosAttWired),
      detail: "Strict UMP -> ATT -> getUserChoices()"
    },
    {
      key: "gdpr_privacy_options",
      group: "compliance",
      label: "GDPR Privacy Options Button in Settings",
      passed: Boolean(app.compliance.gdprPrivacyOptionsReady),
      detail: "showPrivacyOptionsForm() entry point"
    },
    {
      key: "aes256_backup",
      group: "compliance",
      label: "AES-256-GCM .essbackup v2 Ready",
      passed: Boolean(app.compliance.aes256BackupReady),
      detail: "PBKDF2-SHA256 + AES-256-GCM"
    },
    {
      key: "truthful_backup_copy",
      group: "compliance",
      label: "Truthful Store Backup Description",
      passed: truthfulBackupCopy,
      detail: app.backupStrategy.tier
    },
    {
      key: "target_sdk_36",
      group: "compliance",
      label: "Android Target SDK 36 & Safe Alarms",
      passed: app.compliance.targetSdkVersion >= 36 && noExactAlarm,
      detail: `targetSdkVersion=${app.compliance.targetSdkVersion}`
    },
    {
      key: "page_size_16kb",
      group: "compliance",
      label: "16 KB ELF Page Alignment Verified",
      passed: Boolean(app.compliance.pageSize16kbVerified),
      detail: "zipalign -c -P 16 / arm64-v8a"
    },

    // === STORE CONSOLE ASSETS & SIGNING (8) ===
    {
      key: "icon_png",
      group: "store",
      label: "1024x1024 PNG & Adaptive Logo",
      passed: pngExists && app.assets.iconReady && app.assets.adaptiveIconReady,
      detail: app.assets.iconPngPath
    },
    {
      key: "compliance_pages",
      group: "store",
      label: "Privacy Policy & Landing HTML Built",
      passed: privacyGenerated && landingGenerated,
      detail: app.storeListing.privacyPolicyUrl
    },
    {
      key: "admob_ids",
      group: "store",
      label: "Real AdMob Pub + Android/iOS Unit IDs",
      passed: isProdPub && androidAdMobReady && iosAdMobReady,
      detail: `${cfg.admob.publisherId} (${app.admob.android.appId})`
    },
    {
      key: "app_ads_txt",
      group: "store",
      label: "app-ads.txt Verified on Domain",
      passed: Boolean(app.compliance.appAdsTxtVerified),
      detail: `${cfg.websiteUrl}/app-ads.txt`
    },
    {
      key: "feature_graphic",
      group: "store",
      label: "Play Store Feature Graphic (1024x500)",
      passed: Boolean(app.assets.featureGraphicReady),
      detail: "Required for Play Store"
    },
    {
      key: "screenshots_both",
      group: "store",
      label: "Android & iOS Screenshots (>= 6 each)",
      passed: app.assets.androidScreenshotsCount >= 6 && app.assets.iosScreenshotsCount >= 6,
      detail: `Android ${app.assets.androidScreenshotsCount}/6 | iOS ${app.assets.iosScreenshotsCount}/6`
    },
    {
      key: "store_forms",
      group: "store",
      label: "Play Data Safety & iOS Privacy Forms",
      passed: Boolean(app.compliance.playDataSafetyDone && app.compliance.iosPrivacyNutritionDone),
      detail: "Both stores declared"
    },
    {
      key: "keystore_backup",
      group: "store",
      label: "Release Keystore Signed & Backed Up",
      passed: Boolean(app.compliance.keystoreBackedUp),
      detail: `${app.release.keystoreAlias} (secrets/)`
    }
  ];
}

const isMain = process.argv[1]?.endsWith("audit.ts") || process.argv[1]?.endsWith("audit.js");
if (isMain) {
  const cliArgs = process.argv.slice(2).filter((a) => a !== "--");
  const target = cliArgs[0] ?? "--summary";
  const cfg = loadPortfolioConfig();
  const apps = loadAllManifests();

  if (target === "--summary" || target === "--all") {
    const rows = apps.map((a) => {
      const checks = auditApp(a, cfg);
      const passed = checks.filter((c) => c.passed).length;
      return {
        id: a.id,
        engine: a.engine,
        name: a.shortName,
        wave: a.wave,
        status: a.status,
        score: `${passed}/${checks.length}`
      };
    });
    const unityCount = apps.filter((a) => a.engine === "unity").length;
    console.log(
      `[audit] Portfolio 24-Point Readiness Summary (${apps.length} apps: ${apps.length - unityCount} Expo + ${unityCount} Unity 6):`
    );
    for (const r of rows.slice(0, 20)) {
      console.log(
        `  #${r.id} [${r.wave}] [${r.engine.padEnd(5)}] ${r.name.padEnd(18)} | ${r.status.padEnd(12)} | Ready: ${r.score}`
      );
    }
    console.log(`  ... run "pnpm run audit:app 001" for detailed 24-point checklist of any app 001..100.`);
  } else {
    const padded = /^\d+$/.test(target) ? target.padStart(3, "0") : target;
    const app = apps.find((a) => a.id === padded || a.slug === target);
    if (!app) {
      console.error(`[audit] App "${target}" not found.`);
      process.exit(1);
    }
    const checks = auditApp(app, cfg);
    const passed = checks.filter((c) => c.passed).length;
    const brandPassed = checks.filter((c) => c.group === "brand" && c.passed).length;
    const compPassed = checks.filter((c) => c.group === "compliance" && c.passed).length;
    const storePassed = checks.filter((c) => c.group === "store" && c.passed).length;

    console.log(
      `\n=== 24-Point Brand + Store Gate: #${app.id} ${app.name} [${app.engine.toUpperCase()} · ${app.wave} · ${app.status}] ===`
    );
    console.log(
      `Score: ${passed}/${checks.length} (${Math.round((passed / checks.length) * 100)}%) | Brand: ${brandPassed}/8 | Compliance: ${compPassed}/8 | Store: ${storePassed}/8\n`
    );
    for (const grp of ["brand", "compliance", "store"] as const) {
      const heading =
        grp === "brand"
          ? "--- Brand & Daily Retention (8) ---"
          : grp === "compliance"
            ? "--- Compliance & Technical (8) ---"
            : "--- Store Console Assets & Signing (8) ---";
      console.log(heading);
      for (const c of checks.filter((x) => x.group === grp)) {
        console.log(`  ${c.passed ? "[PASS]" : "[TODO]"} ${c.label.padEnd(42)} -> ${c.detail}`);
      }
      console.log("");
    }
  }
}
