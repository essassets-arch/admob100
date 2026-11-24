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
  const androidAdMob = !manifest.admob.android.appId.includes("PLACEHOLDER");
  const iosAdMob = !manifest.admob.ios.appId.includes("PLACEHOLDER");
  const pngExists = fs.existsSync(path.join(REPO_ROOT, manifest.assets.iconPngPath));
  const privacyExists = fs.existsSync(path.join(SITE_DIST_DIR, "privacy", manifest.slug, "index.html"));
  const landingExists = fs.existsSync(path.join(SITE_DIST_DIR, "apps", manifest.slug, "index.html"));
  const appScaffoldExists = fs.existsSync(
    path.join(REPO_ROOT, "apps", `app_${manifest.id}_${manifest.slug.replace(/-/g, "_")}`)
  );

  const checks = [
    { key: "iconPng", label: "1024px PNG Logo", ok: pngExists && manifest.assets.iconReady },
    { key: "privacyHtml", label: "Privacy Policy HTML", ok: privacyExists },
    { key: "landingHtml", label: "App Landing Page", ok: landingExists },
    { key: "scaffold", label: "Expo App Scaffolded", ok: appScaffoldExists },
    { key: "pubId", label: "Real AdMob Pub ID", ok: isProdPub },
    { key: "androidAdMob", label: "Android AdMob IDs", ok: androidAdMob },
    { key: "iosAdMob", label: "iOS AdMob IDs", ok: iosAdMob },
    { key: "appAdsTxt", label: "app-ads.txt Verified", ok: Boolean(manifest.compliance.appAdsTxtVerified) },
    { key: "ump", label: "UMP Consent Wired", ok: Boolean(manifest.compliance.umpConsentWired) },
    { key: "att", label: "iOS ATT Wired", ok: Boolean(manifest.compliance.iosAttWired) },
    { key: "offlineQa", label: "Offline QA Passed", ok: Boolean(manifest.compliance.offlineCoreVerified) },
    { key: "featureGraphic", label: "Feature Graphic", ok: Boolean(manifest.assets.featureGraphicReady) },
    { key: "androidShots", label: "Android Screenshots (6+)", ok: manifest.assets.androidScreenshotsCount >= 6 },
    { key: "iosShots", label: "iOS Screenshots (6+)", ok: manifest.assets.iosScreenshotsCount >= 6 },
    {
      key: "storeForms",
      label: "Data Safety + iOS Privacy",
      ok: Boolean(manifest.compliance.playDataSafetyDone && manifest.compliance.iosPrivacyNutritionDone)
    },
    { key: "keystore", label: "Keystore Backed Up", ok: Boolean(manifest.compliance.keystoreBackedUp) }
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

// Dynamically serve every exported Expo Web build under /play/<id>/ (e.g. /play/001/, /play/091/)
const APPS_WORKSPACES_DIR = path.join(REPO_ROOT, "apps");
if (fs.existsSync(APPS_WORKSPACES_DIR)) {
  for (const entry of fs.readdirSync(APPS_WORKSPACES_DIR)) {
    const match = entry.match(/^app_(\d{3})_/);
    if (!match) continue;
    const appId = match[1];
    const distDir = path.join(APPS_WORKSPACES_DIR, entry, "dist");
    if (!fs.existsSync(distDir)) continue;
    app.use(`/play/${appId}`, express.static(distDir));
    app.use("/_expo", express.static(path.join(distDir, "_expo")));
    app.use(
      "/assets/__node_modules",
      express.static(path.join(distDir, "assets", "__node_modules"))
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
      status: body.status ?? current.status,
      wave: body.wave ?? current.wave,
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

      // Keep all 100 app manifests' privacyPolicyUrl & landingPageUrl synced to the new domain/subdomain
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
