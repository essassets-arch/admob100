import express from "express";
import fs from "node:fs";
import path from "node:path";
import { execSync } from "node:child_process";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const REPO_ROOT = path.resolve(__dirname, "../..");
const REGISTRY_DIR = path.join(REPO_ROOT, "registry");
const APPS_DIR = path.join(REGISTRY_DIR, "apps");
const ASSETS_STORE_DIR = path.join(REPO_ROOT, "assets_store");
const SITE_DIST_DIR = path.join(REPO_ROOT, "site", "dist");
const UI_DIST_DIR = path.join(__dirname, "dist");

const app = express();
app.use(express.json({ limit: "2mb" }));

function loadConfig() {
  return JSON.parse(fs.readFileSync(path.join(REGISTRY_DIR, "portfolio_config.json"), "utf8"));
}

function findManifestFile(id: string): string | null {
  const padded = id.padStart(3, "0");
  const files = fs.readdirSync(APPS_DIR).filter((f) => f.startsWith(`${padded}_`) && f.endsWith(".json"));
  return files[0] ? path.join(APPS_DIR, files[0]) : null;
}

function computeReadiness(manifest: any, cfg: any) {
  const isProdPub = !cfg.admob.publisherId.includes("XXXX");
  const androidAdMob =
    !manifest.admob.android.appId.includes("PLACEHOLDER") &&
    !manifest.admob.android.bannerUnitId.includes("PLACEHOLDER");
  const iosAdMob =
    !manifest.admob.ios.appId.includes("PLACEHOLDER") &&
    !manifest.admob.ios.bannerUnitId.includes("PLACEHOLDER");
  const pngExists = fs.existsSync(path.join(REPO_ROOT, manifest.assets.iconPngPath));
  const privacyExists = fs.existsSync(path.join(SITE_DIST_DIR, "privacy", manifest.slug, "index.html"));
  const landingExists = fs.existsSync(path.join(SITE_DIST_DIR, "apps", manifest.slug, "index.html"));

  const slugSnake = manifest.slug.replace(/-/g, "_");
  const isUnity = manifest.engine === "unity";
  const projectAbs = isUnity
    ? path.join(REPO_ROOT, "unity", "games", `game_${manifest.id}_${slugSnake}`)
    : path.join(REPO_ROOT, "apps", `app_${manifest.id}_${slugSnake}`);
  const projectExists = fs.existsSync(projectAbs);

  const rp = manifest.retentionProfile ?? {};
  const fullDesc = String(manifest.storeListing?.fullDescription ?? "");
  const claimsDirectDrive =
    /direct google drive app folder/i.test(fullDesc) || /direct icloud drive sync/i.test(fullDesc);
  const truthfulBackupCopy = !claimsDirectDrive || Boolean(manifest.backupStrategy?.directDriveAppData);

  let noExactAlarm = true;
  if (!isUnity && projectExists) {
    const appCfgPath = path.join(projectAbs, "app.config.ts");
    if (fs.existsSync(appCfgPath) && fs.readFileSync(appCfgPath, "utf8").includes("SCHEDULE_EXACT_ALARM")) {
      noExactAlarm = false;
    }
  }

  const checks = [
    // Brand & Daily Retention (8)
    { key: "multiTabShell", label: "Multi-Tab Brand Shell", ok: Boolean(rp.multiTabShellReady) },
    { key: "interactiveOnboarding", label: "Day-1 Onboarding", ok: Boolean(rp.interactiveOnboardingReady) },
    { key: "actionSfx", label: "Action SFX + Haptics", ok: Boolean(rp.actionSfxReady) },
    { key: "dailyNotifications", label: "Rolling 7-Day Notifications", ok: Boolean(rp.dailyNotificationsReady) && noExactAlarm },
    { key: "dailyRewards", label: "Daily Login Rewards", ok: Boolean(rp.dailyRewardsReady) },
    { key: "namesQueue", label: "Names in Queue", ok: Boolean(rp.namesQueueReady) },
    { key: "customizeStudio", label: "Customize UI Studio", ok: Boolean(rp.customizeStudioReady) },
    { key: "levelsOrRanks", label: "Levels / Mastery Ranks", ok: Boolean(rp.levelsOrRanksReady) },

    // Compliance & Technical (8)
    { key: "scaffold", label: isUnity ? "Unity 6 Project Scaffolded" : "Expo Project Scaffolded", ok: projectExists },
    { key: "offlineQa", label: "Offline QA Passed", ok: Boolean(manifest.compliance.offlineCoreVerified) },
    {
      key: "umpAndAtt",
      label: "UMP -> iOS ATT Wired",
      ok: Boolean(manifest.compliance.umpConsentWired && manifest.compliance.iosAttWired)
    },
    { key: "gdprPrivacy", label: "GDPR Privacy Options Btn", ok: Boolean(manifest.compliance.gdprPrivacyOptionsReady) },
    { key: "aes256Backup", label: "AES-256-GCM Backup v2", ok: Boolean(manifest.compliance.aes256BackupReady) },
    { key: "truthfulBackup", label: "Truthful Backup Copy", ok: truthfulBackupCopy },
    { key: "targetSdk36", label: "Target SDK 36 & Safe Alarms", ok: Number(manifest.compliance.targetSdkVersion) >= 36 && noExactAlarm },
    { key: "pageSize16kb", label: "16 KB Page Size Verified", ok: Boolean(manifest.compliance.pageSize16kbVerified) },

    // Store Console Assets & Signing (8)
    { key: "iconPng", label: "1024px PNG & Adaptive Logo", ok: pngExists && manifest.assets.iconReady && manifest.assets.adaptiveIconReady },
    { key: "compliancePages", label: "Privacy + Landing HTML", ok: privacyExists && landingExists },
    { key: "admobIds", label: "Real AdMob Pub + Unit IDs", ok: isProdPub && androidAdMob && iosAdMob },
    { key: "appAdsTxt", label: "app-ads.txt Verified", ok: Boolean(manifest.compliance.appAdsTxtVerified) },
    { key: "featureGraphic", label: "Feature Graphic (1024x500)", ok: Boolean(manifest.assets.featureGraphicReady) },
    {
      key: "screenshotsBoth",
      label: "Android + iOS Screenshots (6+)",
      ok: manifest.assets.androidScreenshotsCount >= 6 && manifest.assets.iosScreenshotsCount >= 6
    },
    {
      key: "storeForms",
      label: "Data Safety + iOS Privacy",
      ok: Boolean(manifest.compliance.playDataSafetyDone && manifest.compliance.iosPrivacyNutritionDone)
    },
    { key: "keystore", label: "Release Keystore Backed Up", ok: Boolean(manifest.compliance.keystoreBackedUp) }
  ];

  const passed = checks.filter((c) => c.ok).length;
  return {
    passed,
    total: checks.length,
    pct: Math.round((passed / checks.length) * 100),
    checks
  };
}

function loadAllApps(cfg: any) {
  const files = fs.readdirSync(APPS_DIR).filter((f) => f.endsWith(".json")).sort();
  return files.map((file) => {
    const manifest = JSON.parse(fs.readFileSync(path.join(APPS_DIR, file), "utf8"));
    return {
      ...manifest,
      readiness: computeReadiness(manifest, cfg)
    };
  });
}

// Serve rendered 1024x1024 PNG & SVG logos directly
app.use("/assets_store", express.static(ASSETS_STORE_DIR));

// Serve generated emperorsmartsolutions.com static compliance site preview
app.use("/site-preview", express.static(SITE_DIST_DIR));

// Dynamically serve every exported Expo Web build under /play/<id>/ with Referer-scoped /_expo & /assets routing
const APPS_WORKSPACES_DIR = path.join(REPO_ROOT, "apps");
const exportedAppDistMap = new Map<string, string>();
if (fs.existsSync(APPS_WORKSPACES_DIR)) {
  for (const entry of fs.readdirSync(APPS_WORKSPACES_DIR)) {
    const match = entry.match(/^app_(\d{3})_/);
    if (!match) continue;
    const appId = match[1];
    const distDir = path.join(APPS_WORKSPACES_DIR, entry, "dist");
    if (!fs.existsSync(distDir)) continue;
    exportedAppDistMap.set(appId, distDir);
    app.use(`/play/${appId}`, express.static(distDir));
  }
}

function serveScopedExpoAsset(prefix: string) {
  return (req: express.Request, res: express.Response, next: express.NextFunction) => {
    const referer = req.get("referer") ?? "";
    const refMatch = referer.match(/\/play\/(\d{3})\b/);
    const orderedDirs: string[] = [];
    if (refMatch && exportedAppDistMap.has(refMatch[1])) {
      orderedDirs.push(exportedAppDistMap.get(refMatch[1])!);
    }
    for (const dir of exportedAppDistMap.values()) {
      if (!orderedDirs.includes(dir)) orderedDirs.push(dir);
    }

    const relSubPath = req.path.replace(/^\/+/, "");
    for (const distDir of orderedDirs) {
      const candidate = path.resolve(distDir, prefix, relSubPath);
      if (candidate.startsWith(path.resolve(distDir)) && fs.existsSync(candidate) && fs.statSync(candidate).isFile()) {
        return res.sendFile(candidate);
      }
    }
    return next();
  };
}

app.use("/_expo", serveScopedExpoAsset("_expo"));
app.use("/assets", serveScopedExpoAsset("assets"));

// Dynamically serve Unity 6 WebGL builds under /play-unity/<id>/
const UNITY_GAMES_DIR = path.join(REPO_ROOT, "unity", "games");
if (fs.existsSync(UNITY_GAMES_DIR)) {
  for (const entry of fs.readdirSync(UNITY_GAMES_DIR)) {
    const match = entry.match(/^game_(\d{3})_/);
    if (!match) continue;
    const appId = match[1];
    const webglDir = path.join(UNITY_GAMES_DIR, entry, "WebGLDist");
    if (!fs.existsSync(webglDir)) continue;
    app.use(
      `/play-unity/${appId}`,
      express.static(webglDir, {
        setHeaders(res, filePath) {
          if (filePath.endsWith(".wasm")) res.setHeader("Content-Type", "application/wasm");
          if (filePath.endsWith(".br")) res.setHeader("Content-Encoding", "br");
          if (filePath.endsWith(".gz")) res.setHeader("Content-Encoding", "gzip");
        }
      })
    );
  }
}

// Main portfolio payload
app.get("/api/portfolio", (_req, res) => {
  try {
    const config = loadConfig();
    const apps = loadAllApps(config);
    const sitemapPath = path.join(SITE_DIST_DIR, "sitemap-index.json");
    const appAdsPath = path.join(SITE_DIST_DIR, "app-ads.txt");
    const feedPath = path.join(SITE_DIST_DIR, "portfolio", "feed.json");

    const sitemap = fs.existsSync(sitemapPath) ? JSON.parse(fs.readFileSync(sitemapPath, "utf8")) : null;
    const appAdsTxt = fs.existsSync(appAdsPath) ? fs.readFileSync(appAdsPath, "utf8") : "";
    const crossPromoFeed = fs.existsSync(feedPath) ? JSON.parse(fs.readFileSync(feedPath, "utf8")) : null;

    res.json({ config, apps, sitemap, appAdsTxt, crossPromoFeed });
  } catch (err: any) {
    res.status(500).json({ error: err?.message ?? "Failed to load portfolio" });
  }
});

// Update an individual app manifest
app.patch("/api/apps/:id", (req, res) => {
  try {
    const file = findManifestFile(req.params.id);
    if (!file) return res.status(404).json({ error: "App manifest not found" });

    const current = JSON.parse(fs.readFileSync(file, "utf8"));
    const body = req.body ?? {};

    const updated = {
      ...current,
      engine: body.engine === "expo" || body.engine === "unity" ? body.engine : current.engine,
      status: body.status ?? current.status,
      wave: body.wave ?? current.wave,
      retentionProfile: body.retentionProfile
        ? { ...(current.retentionProfile ?? {}), ...body.retentionProfile }
        : current.retentionProfile,
      admob: body.admob
        ? {
            ...current.admob,
            ...body.admob,
            android: { ...current.admob.android, ...(body.admob.android ?? {}) },
            ios: { ...current.admob.ios, ...(body.admob.ios ?? {}) }
          }
        : current.admob,
      storeListing: body.storeListing ? { ...current.storeListing, ...body.storeListing } : current.storeListing,
      assets: body.assets ? { ...current.assets, ...body.assets } : current.assets,
      compliance: body.compliance ? { ...current.compliance, ...body.compliance } : current.compliance,
      release: body.release ? { ...current.release, ...body.release } : current.release
    };

    fs.writeFileSync(file, JSON.stringify(updated, null, 2) + "\n", "utf8");
    const cfg = loadConfig();
    res.json({ ...updated, readiness: computeReadiness(updated, cfg) });
  } catch (err: any) {
    res.status(500).json({ error: err?.message ?? "Failed to save app manifest" });
  }
});

// Log / Update live earnings & DAU metrics for an app
app.post("/api/apps/:id/metrics", (req, res) => {
  try {
    const file = findManifestFile(req.params.id);
    if (!file) return res.status(404).json({ error: "App manifest not found" });

    const current = JSON.parse(fs.readFileSync(file, "utf8"));
    const m = req.body ?? {};

    const dau = Math.max(0, Number(m.dau ?? current.metrics.dau));
    const mau = Math.max(0, Number(m.mau ?? current.metrics.mau));
    const installsTotal = Math.max(0, Number(m.installsTotal ?? current.metrics.installsTotal));
    const androidRev = Math.max(0, Number(m.androidRevenue30dUsd ?? current.metrics.androidRevenue30dUsd));
    const iosRev = Math.max(0, Number(m.iosRevenue30dUsd ?? current.metrics.iosRevenue30dUsd));
    const totalRev = Number((androidRev + iosRev).toFixed(2));
    const avgEcpmUsd = Math.max(0, Number(m.avgEcpmUsd ?? current.metrics.avgEcpmUsd));
    const arpdauUsd = dau > 0 ? Number((totalRev / (dau * 30)).toFixed(4)) : 0;
    const storeRating = Math.min(5, Math.max(0, Number(m.storeRating ?? current.metrics.storeRating)));
    const crashFreePct = Math.min(100, Math.max(0, Number(m.crashFreePct ?? current.metrics.crashFreePct)));
    const month = typeof m.month === "string" && /^\d{4}-\d{2}$/.test(m.month)
      ? m.month
      : new Date().toISOString().slice(0, 7);

    const history = Array.isArray(current.metrics.history) ? [...current.metrics.history] : [];
    const idx = history.findIndex((h: any) => h.month === month);
    const point = {
      month,
      dau,
      impressions: Math.max(0, Number(m.impressions ?? Math.round(dau * 30 * 4))),
      ecpmUsd: avgEcpmUsd,
      androidRevenueUsd: androidRev,
      iosRevenueUsd: iosRev,
      totalRevenueUsd: totalRev
    };
    if (idx >= 0) history[idx] = point;
    else history.push(point);
    history.sort((a: any, b: any) => a.month.localeCompare(b.month));

    const lifetimeRevenueUsd = Number(
      history.reduce((sum: number, p: any) => sum + Number(p.totalRevenueUsd || 0), 0).toFixed(2)
    );

    current.metrics = {
      dau,
      mau,
      installsTotal,
      avgEcpmUsd,
      arpdauUsd,
      androidRevenue30dUsd: androidRev,
      iosRevenue30dUsd: iosRev,
      totalRevenue30dUsd: totalRev,
      lifetimeRevenueUsd: Math.max(lifetimeRevenueUsd, totalRev),
      storeRating,
      crashFreePct,
      history
    };

    fs.writeFileSync(file, JSON.stringify(current, null, 2) + "\n", "utf8");
    const cfg = loadConfig();
    res.json({ ...current, readiness: computeReadiness(current, cfg) });
  } catch (err: any) {
    res.status(500).json({ error: err?.message ?? "Failed to save metrics" });
  }
});

// Update global portfolio_config.json (e.g., real AdMob Publisher ID & support email)
app.patch("/api/config", (req, res) => {
  try {
    const cfgPath = path.join(REGISTRY_DIR, "portfolio_config.json");
    const current = loadConfig();
    const { publisherId, supportEmail, domain, studioName } = req.body ?? {};
    if (publisherId) {
      current.admob.publisherId = publisherId.trim();
      current.admob.adMobDirectEntry = `google.com, ${publisherId.trim()}, DIRECT, f08c47fec0942fa0`;
    }
    if (supportEmail) current.supportEmail = supportEmail.trim();
    if (domain) {
      const cleanDomain = domain.trim().replace(/^https?:\/\//i, "").replace(/\/+$/, "");
      current.domain = cleanDomain;
      current.websiteUrl = `https://${cleanDomain}`;

      const files = fs.readdirSync(APPS_DIR).filter((f) => f.endsWith(".json"));
      for (const file of files) {
        const full = path.join(APPS_DIR, file);
        const manifest = JSON.parse(fs.readFileSync(full, "utf8"));
        manifest.storeListing.privacyPolicyUrl = `${current.websiteUrl}/privacy/${manifest.slug}/`;
        manifest.storeListing.landingPageUrl = `${current.websiteUrl}/apps/${manifest.slug}/`;
        fs.writeFileSync(full, JSON.stringify(manifest, null, 2) + "\n", "utf8");
      }
    }
    if (studioName) current.studioName = studioName.trim();
    fs.writeFileSync(cfgPath, JSON.stringify(current, null, 2) + "\n", "utf8");
    res.json(current);
  } catch (err: any) {
    res.status(500).json({ error: err?.message ?? "Failed to update config" });
  }
});

// Trigger CLI static site regeneration
app.post("/api/actions/regen-site", (_req, res) => {
  try {
    const out = execSync("pnpm --filter @emperor/cli run gen:site", {
      cwd: REPO_ROOT,
      encoding: "utf8"
    });
    res.json({ ok: true, output: out.trim() });
  } catch (err: any) {
    res.status(500).json({ error: err?.message ?? "Site generation failed" });
  }
});

// Export all 100 apps earnings as CSV
app.get("/api/export/earnings.csv", (_req, res) => {
  const cfg = loadConfig();
  const apps = loadAllApps(cfg);
  const header = [
    "ID",
    "Engine",
    "Name",
    "Category",
    "Wave",
    "Status",
    "DAU",
    "MAU",
    "Installs",
    "eCPM_USD",
    "ARPDAU_USD",
    "Android_30d_USD",
    "iOS_30d_USD",
    "Total_30d_USD",
    "Lifetime_USD",
    "Rating",
    "Readiness_Pct"
  ].join(",");

  const lines = apps.map((a: any) =>
    [
      a.id,
      a.engine ?? "expo",
      `"${a.name.replace(/"/g, '""')}"`,
      `"${a.category.replace(/"/g, '""')}"`,
      a.wave,
      a.status,
      a.metrics.dau,
      a.metrics.mau,
      a.metrics.installsTotal,
      a.metrics.avgEcpmUsd,
      a.metrics.arpdauUsd,
      a.metrics.androidRevenue30dUsd,
      a.metrics.iosRevenue30dUsd,
      a.metrics.totalRevenue30dUsd,
      a.metrics.lifetimeRevenueUsd,
      a.metrics.storeRating,
      a.readiness.pct
    ].join(",")
  );

  res.setHeader("Content-Type", "text/csv; charset=utf-8");
  res.setHeader("Content-Disposition", `attachment; filename="emperor-admob100-earnings.csv"`);
  res.send([header, ...lines].join("\n"));
});

// Serve built production UI bundle
if (fs.existsSync(UI_DIST_DIR)) {
  app.use(express.static(UI_DIST_DIR));
  app.get("*", (_req, res) => {
    res.sendFile(path.join(UI_DIST_DIR, "index.html"));
  });
} else {
  app.get("/", (_req, res) => {
    res.send(
      `<h1>Ops Dashboard API running on :4100</h1><p>Run <code>pnpm run ops:build</code> first, or run Vite dev UI on :4101.</p>`
    );
  });
}

const PORT = Number(process.env.PORT || 4100);
app.listen(PORT, () => {
  console.log(`[ops-dashboard] Emperor Smart Solutions AdMob 100 Command Center -> http://localhost:${PORT}`);
});
