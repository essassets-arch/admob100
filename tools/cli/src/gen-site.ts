import fs from "node:fs";
import path from "node:path";
import {
  loadAllManifests,
  loadPortfolioConfig,
  REPO_ROOT,
  SITE_DIST_DIR
} from "./catalog-data.js";
import { renderAppIconSvg } from "./icon-engine.js";
import type { AppManifest, PortfolioConfig } from "./types.js";

function esc(str: string): string {
  return str
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
}

function pageShell(title: string, description: string, body: string, cfg: PortfolioConfig): string {
  return `<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>${esc(title)} — ${esc(cfg.studioName)}</title>
  <meta name="description" content="${esc(description)}" />
  <link rel="preconnect" href="https://fonts.googleapis.com" />
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin />
  <link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&family=Plus+Jakarta+Sans:wght@600;700;800&display=swap" rel="stylesheet" />
  <style>
    :root { --bg: #f8fafc; --card: #ffffff; --border: #e2e8f0; --text: #0f172a; --muted: #475569; --accent: #1d4ed8; }
    * { box-sizing: border-box; }
    body { margin: 0; font-family: "Inter", system-ui, -apple-system, Segoe UI, Roboto, sans-serif; background: var(--bg); color: var(--text); font-size: 15.5px; line-height: 1.7; -webkit-font-smoothing: antialiased; }
    h1, h2, h3, .brand { font-family: "Plus Jakarta Sans", "Inter", system-ui, sans-serif; letter-spacing: -0.02em; color: var(--text); }
    a { color: var(--accent); text-decoration: none; font-weight: 500; }
    a:hover { text-decoration: underline; }
    code { font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace; font-size: 13px; background: #f1f5f9; color: #0f172a; padding: 2px 6px; border-radius: 6px; border: 1px solid #e2e8f0; }
    header { border-bottom: 1px solid var(--border); padding: 16px 24px; background: rgba(255,255,255,0.96); position: sticky; top: 0; backdrop-filter: blur(8px); z-index: 10; }
    .wrap { max-width: 1120px; margin: 0 auto; padding: 30px 24px 68px; }
    .nav { max-width: 1120px; margin: 0 auto; display: flex; justify-content: space-between; align-items: center; gap: 16px; flex-wrap: wrap; }
    .brand { font-weight: 800; font-size: 18px; color: var(--text); }
    .nav-links { display: flex; gap: 20px; font-size: 14.5px; }
    .card { background: var(--card); border: 1px solid var(--border); border-radius: 16px; padding: 24px; box-shadow: 0 1px 3px rgba(15,23,42,0.05); }
    .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(300px, 1fr)); gap: 18px; }
    .badge { display: inline-block; padding: 4px 11px; border-radius: 999px; font-size: 12.5px; font-weight: 700; background: #eff6ff; color: var(--accent); border: 1px solid #bfdbfe; }
    .muted { color: var(--muted); }
    footer { border-top: 1px solid var(--border); background: #ffffff; padding: 28px 24px; text-align: center; font-size: 13.5px; color: var(--muted); }
    ul { padding-left: 22px; }
  </style>
</head>
<body>
  <header>
    <div class="nav">
      <a class="brand" href="/">${esc(cfg.studioName)}</a>
      <div class="nav-links">
        <a href="/">All 100 Apps</a>
        <a href="/support/">Support</a>
        <a href="/delete-account/">Data &amp; Deletion</a>
        <a href="/app-ads.txt">app-ads.txt</a>
        <a href="/sitemap.xml">Sitemap</a>
      </div>
    </div>
  </header>
  <main class="wrap">
    ${body}
  </main>
  <footer>
    &copy; ${new Date().getFullYear()} ${esc(cfg.studioName)} (${esc(cfg.domain)}) &middot; Offline-First Android &amp; iOS Apps &middot; Contact: <a href="mailto:${esc(cfg.supportEmail)}">${esc(cfg.supportEmail)}</a>
  </footer>
</body>
</html>
`;
}

function buildAppLandingHtml(app: AppManifest, cfg: PortfolioConfig): string {
  const backupDesc = app.backupStrategy.directDriveAppData
    ? "Automatic Android Google Drive & iOS iCloud backup, 1-tap encrypted .essbackup export/import, plus optional direct backup to your own Google Drive App Folder / iCloud Drive."
    : "Automatic Android Google Drive & iOS iCloud backup plus 1-tap portable encrypted .essbackup export & restore.";

  const body = `
    <p><a href="/">&larr; Back to All 100 Offline Apps</a></p>
    <div class="card" style="display:flex;gap:24px;align-items:center;flex-wrap:wrap;margin-bottom:24px;">
      <img src="/icons/${esc(app.slug)}.svg" alt="${esc(app.name)} logo" width="112" height="112" style="border-radius:24px;" />
      <div style="flex:1;min-width:240px;">
        <div style="display:flex;gap:8px;flex-wrap:wrap;margin-bottom:8px;">
          <span class="badge">#${esc(app.id)}</span>
          <span class="badge">${esc(app.category)}</span>
          <span class="badge">Wave ${esc(app.wave)}</span>
          <span class="badge">100% Offline-First</span>
        </div>
        <h1 style="margin:4px 0 6px;">${esc(app.name)}</h1>
        <p class="muted" style="margin:0;">${esc(app.tagline)}</p>
      </div>
    </div>

    <div class="grid" style="grid-template-columns: repeat(auto-fit, minmax(320px, 1fr));">
      <div class="card">
        <h2>About This App</h2>
        <p>${esc(app.summary)}</p>
        <h3>Real-World Use Cases</h3>
        <ul>${app.realUseCases.map((u) => `<li>${esc(u)}</li>`).join("")}</ul>
      </div>
      <div class="card">
        <h2>Key Offline Features</h2>
        <ul>${app.coreFeatures.map((f) => `<li>${esc(f)}</li>`).join("")}</ul>
        <h3>Your Data &amp; Cloud Backup</h3>
        <p class="muted">${esc(backupDesc)}</p>
        <p style="margin-top:16px;">
          <a class="badge" href="/privacy/${esc(app.slug)}/">Read App Privacy Policy</a>
        </p>
      </div>
    </div>

    <div class="card" style="margin-top:20px;">
      <h3>Technical Identifiers</h3>
      <p class="muted">Android Package: <code>${esc(app.androidPackage)}</code> &middot; iOS Bundle ID: <code>${esc(app.iosBundleId)}</code> &middot; Support: <a href="mailto:${esc(cfg.supportEmail)}">${esc(cfg.supportEmail)}</a></p>
    </div>
  `;
  return pageShell(app.name, app.storeListing.playShortDescription || app.tagline, body, cfg);
}

function buildPrivacyPolicyHtml(app: AppManifest, cfg: PortfolioConfig, today: string): string {
  const driveSection = app.backupStrategy.directDriveAppData
    ? `<li><strong>Optional User-Owned Google Drive / iCloud Sync:</strong> If you explicitly enable cloud backup, the app uses Google's non-sensitive <code>drive.appdata</code> scope (Android) or your private iCloud container (iOS) strictly to store and restore your own backup file inside your personal cloud storage. ${esc(cfg.studioName)} has zero access to your cloud files.</li>`
    : "";

  const aiSection = app.optionalAiAddon.enabled
    ? `<h2>Optional AI Assist Feature</h2><p>This app operates 100% offline for all core features. If you voluntarily tap the optional AI Assist action (gated behind an optional rewarded ad), only the specific text snippet you submit is forwarded transiently to generate your suggestion and is never stored on our servers or used for profiling.</p>`
    : "";

  const body = `
    <p><a href="/apps/${esc(app.slug)}/">&larr; Back to ${esc(app.name)}</a></p>
    <div class="card">
      <span class="badge">Privacy Policy &middot; Updated ${today}</span>
      <h1>Privacy Policy for ${esc(app.name)}</h1>
      <p class="muted">Published by <strong>${esc(cfg.studioName)}</strong> &middot; Package: <code>${esc(app.androidPackage)}</code> &middot; iOS Bundle: <code>${esc(app.iosBundleId)}</code></p>

      <h2>1. Offline-First &amp; Zero-Account Design</h2>
      <p>${esc(app.name)} is engineered as an offline-first application. You do not need to create an account, register an email address, or upload personal files to ${esc(cfg.studioName)} servers to use this application. All records, settings, and documents created inside the app are stored locally on your device.</p>

      <h2>2. Your Backups &amp; Cloud Storage</h2>
      <ul>
        <li><strong>OS Auto Backup:</strong> On Android (Google Auto Backup) and iOS (iCloud Backup), your operating system may back up your local app database to your personal account according to your device settings.</li>
        <li><strong>Portable Encrypted Backups:</strong> You can export and import your own encrypted <code>${esc(cfg.backupPolicy.portableExtension)}</code> backup files at any time and store them wherever you choose.</li>
        ${driveSection}
      </ul>

      <h2>3. Advertising &amp; Consent (Google AdMob)</h2>
      <p>To keep ${esc(app.name)} free without subscriptions, we display advertisements served by <strong>Google AdMob</strong>. Depending on your region and consent choices:</p>
      <ul>
        <li><strong>EEA / UK / Switzerland (GDPR) &amp; US States (CCPA/CPRA):</strong> We use Google's User Messaging Platform (UMP) SDK to request your consent before loading personalized ads. You can update or withdraw consent anytime inside the app's Settings &rarr; Privacy Preferences.</li>
        <li><strong>iOS App Tracking Transparency (ATT):</strong> On iOS devices, we request explicit permission via Apple's ATT prompt before accessing the Identifier for Advertisers (IDFA). If declined, only non-personalized contextual ads are requested.</li>
        <li>Google AdMob may process device identifiers, coarse IP-derived location, and ad interaction diagnostics as described in <a href="https://policies.google.com/technologies/ads" rel="noopener noreferrer" target="_blank">Google's Advertising Privacy Policy</a>.</li>
      </ul>

      ${aiSection}

      <h2>4. Children's Privacy</h2>
      <p>This application is intended for a general audience aged 13 and older and is not directed to children under 13. We do not knowingly collect personal information from children.</p>

      <h2>5. Data Deletion &amp; Your Rights</h2>
      <p>Because your core app data resides exclusively on your device (and any personal backup you chose to export), you can erase all data immediately via in-app Settings &rarr; Clear All Data or by uninstalling the app. See our <a href="/delete-account/">Data &amp; Deletion Guide</a> for details.</p>

      <h2>6. Contact Us</h2>
      <p>Questions about this Privacy Policy? Email <a href="mailto:${esc(cfg.supportEmail)}">${esc(cfg.supportEmail)}</a> or visit <a href="${esc(cfg.websiteUrl)}">${esc(cfg.websiteUrl)}</a>.</p>
    </div>
  `;
  return pageShell(`Privacy Policy — ${app.name}`, `Privacy policy for ${app.name} by ${cfg.studioName}.`, body, cfg);
}

const cfg = loadPortfolioConfig();
const apps = loadAllManifests();
const today = new Date().toISOString().slice(0, 10);

fs.rmSync(SITE_DIST_DIR, { recursive: true, force: true });
fs.mkdirSync(path.join(SITE_DIST_DIR, "icons"), { recursive: true });
fs.mkdirSync(path.join(SITE_DIST_DIR, "portfolio"), { recursive: true });
fs.mkdirSync(path.join(SITE_DIST_DIR, "support"), { recursive: true });
fs.mkdirSync(path.join(SITE_DIST_DIR, "delete-account"), { recursive: true });

// 1. app-ads.txt & robots.txt
fs.writeFileSync(
  path.join(SITE_DIST_DIR, "app-ads.txt"),
  `# ${cfg.studioName} — Authorized Digital Sellers for AdMob\n${cfg.admob.adMobDirectEntry}\n`,
  "utf8"
);

fs.writeFileSync(
  path.join(SITE_DIST_DIR, "robots.txt"),
  `User-agent: *\nAllow: /\nSitemap: ${cfg.websiteUrl}/sitemap.xml\n`,
  "utf8"
);

interface SitemapEntry {
  loc: string;
  path: string;
  type: "home" | "support" | "deletion" | "app_landing" | "privacy_policy";
  appId?: string;
  appName?: string;
  category?: string;
  lastmod: string;
  priority: string;
}

const sitemapEntries: SitemapEntry[] = [
  { loc: `${cfg.websiteUrl}/`, path: "/", type: "home", lastmod: today, priority: "1.0" },
  { loc: `${cfg.websiteUrl}/support/`, path: "/support/", type: "support", lastmod: today, priority: "0.7" },
  { loc: `${cfg.websiteUrl}/delete-account/`, path: "/delete-account/", type: "deletion", lastmod: today, priority: "0.6" }
];

// 2. Per-app icons, showcase landing pages & privacy policies
for (const app of apps) {
  const iconSrc = path.join(REPO_ROOT, app.assets.iconSvgPath);
  const svgContent = fs.existsSync(iconSrc) ? fs.readFileSync(iconSrc, "utf8") : renderAppIconSvg(app);
  fs.writeFileSync(path.join(SITE_DIST_DIR, "icons", `${app.slug}.svg`), svgContent, "utf8");

  const appDir = path.join(SITE_DIST_DIR, "apps", app.slug);
  fs.mkdirSync(appDir, { recursive: true });
  fs.writeFileSync(path.join(appDir, "index.html"), buildAppLandingHtml(app, cfg), "utf8");

  const privDir = path.join(SITE_DIST_DIR, "privacy", app.slug);
  fs.mkdirSync(privDir, { recursive: true });
  fs.writeFileSync(path.join(privDir, "index.html"), buildPrivacyPolicyHtml(app, cfg, today), "utf8");

  sitemapEntries.push({
    loc: `${cfg.websiteUrl}/apps/${app.slug}/`,
    path: `/apps/${app.slug}/`,
    type: "app_landing",
    appId: app.id,
    appName: app.name,
    category: app.category,
    lastmod: today,
    priority: app.wave === "W1" ? "0.9" : "0.8"
  });
  sitemapEntries.push({
    loc: `${cfg.websiteUrl}/privacy/${app.slug}/`,
    path: `/privacy/${app.slug}/`,
    type: "privacy_policy",
    appId: app.id,
    appName: app.name,
    category: app.category,
    lastmod: today,
    priority: "0.5"
  });
}

// 3. Support & Data Deletion pages
fs.writeFileSync(
  path.join(SITE_DIST_DIR, "support", "index.html"),
  pageShell(
    "App Support",
    `Official support for all ${cfg.studioName} offline-first apps.`,
    `<div class="card"><h1>${esc(cfg.studioName)} Support</h1>
    <p>Need help with backups, restores, or reporting a bug in any of our offline Android or iOS apps?</p>
    <ul>
      <li>Email us at <a href="mailto:${esc(cfg.supportEmail)}">${esc(cfg.supportEmail)}</a> with the app name and device model.</li>
      <li>Tip: Use Settings &rarr; Backup &amp; Restore inside every app to export an encrypted <code>${esc(cfg.backupPolicy.portableExtension)}</code> file before switching devices.</li>
    </ul></div>`,
    cfg
  ),
  "utf8"
);

fs.writeFileSync(
  path.join(SITE_DIST_DIR, "delete-account", "index.html"),
  pageShell(
    "Data & Account Deletion",
    `How user data and deletion work across ${cfg.studioName} apps.`,
    `<div class="card"><h1>Data Ownership &amp; Deletion</h1>
    <p>All ${apps.length} ${esc(cfg.studioName)} offline-first apps store your records strictly on your own device and your optional personal cloud backup (Google Drive / iCloud). We do not require accounts or keep your private app records on our servers.</p>
    <ul>
      <li><strong>Erase Local Data:</strong> Open Settings &rarr; Clear All Data inside any app, or uninstall the app.</li>
      <li><strong>Erase Personal Cloud Backup:</strong> Remove the app backup file directly in your own Google Drive / iCloud storage settings.</li>
      <li><strong>Future Opt-In Cloud Sync Requests:</strong> Contact <a href="mailto:${esc(cfg.supportEmail)}">${esc(cfg.supportEmail)}</a> for verification &amp; purge within 72 hours.</li>
    </ul></div>`,
    cfg
  ),
  "utf8"
);

// 4. Portfolio directory home page (all 100 apps with bespoke logos!)
const indexCards = apps
  .map(
    (app) => `
  <div class="card" style="display:flex;flex-direction:column;gap:12px;">
    <div style="display:flex;gap:14px;align-items:center;">
      <img src="/icons/${esc(app.slug)}.svg" alt="${esc(app.name)}" width="58" height="58" style="border-radius:14px;flex-shrink:0;" loading="lazy" />
      <div>
        <div style="font-size:12px;color:var(--muted);">#${esc(app.id)} &middot; ${esc(app.category)} &middot; ${esc(app.wave)}</div>
        <a href="/apps/${esc(app.slug)}/" style="font-weight:700;font-size:16px;color:var(--text);">${esc(app.name)}</a>
      </div>
    </div>
    <p class="muted" style="margin:0;font-size:13.5px;">${esc(app.tagline)}</p>
    <div style="display:flex;justify-content:space-between;align-items:center;font-size:12.5px;margin-top:auto;padding-top:8px;border-top:1px solid var(--border);">
      <a href="/apps/${esc(app.slug)}/">Use Cases &amp; Specs</a>
      <a href="/privacy/${esc(app.slug)}/">Privacy Policy</a>
    </div>
  </div>`
  )
  .join("\n");

fs.writeFileSync(
  path.join(SITE_DIST_DIR, "index.html"),
  pageShell(
    "100 Offline-First Apps",
    `Official portfolio of 100 privacy-first offline Android & iOS apps by ${cfg.studioName}.`,
    `<div style="margin-bottom:28px;">
      <span class="badge">100 Offline-First Android &amp; iOS Apps</span>
      <h1 style="margin:10px 0 8px;">${esc(cfg.studioName)} App Portfolio</h1>
      <p class="muted" style="max-width:740px;">Useful, fast, zero-login offline apps across 10 categories — with automatic device backup and encrypted user-owned cloud export.</p>
    </div>
    <div class="grid">${indexCards}</div>`,
    cfg
  ),
  "utf8"
);

// 5. Cross-Promo Live Feed JSON (consumed by @emperor/core-crosspromo)
const liveApps = apps.filter((a) => a.status === "live_android" || a.status === "live_both" || a.status === "iterating");
const feedPayload = {
  generatedAt: new Date().toISOString(),
  studio: cfg.studioName,
  domain: cfg.domain,
  remoteConfig: {
    defaultInterstitialCooldownSec: cfg.admob.defaultInterstitialCooldownSec,
    defaultAppOpenCooldownSec: cfg.admob.defaultAppOpenCooldownSec,
    crossPromoEnabled: true
  },
  liveCount: liveApps.length,
  apps: liveApps.map((a) => ({
    id: a.id,
    slug: a.slug,
    name: a.name,
    shortName: a.shortName,
    category: a.category,
    tagline: a.tagline,
    iconUrl: `${cfg.websiteUrl}/icons/${a.slug}.svg`,
    playStoreUrl: a.storeListing.playStoreUrl,
    appStoreUrl: a.storeListing.appStoreUrl,
    landingPageUrl: a.storeListing.landingPageUrl
  }))
};
fs.writeFileSync(path.join(SITE_DIST_DIR, "portfolio", "feed.json"), JSON.stringify(feedPayload, null, 2) + "\n", "utf8");

// 6. XML Sitemap + JSON Sitemap Index (for Ops Command Center!)
const xmlUrls = sitemapEntries
  .map(
    (u) =>
      `  <url>\n    <loc>${esc(u.loc)}</loc>\n    <lastmod>${u.lastmod}</lastmod>\n    <priority>${u.priority}</priority>\n  </url>`
  )
  .join("\n");

fs.writeFileSync(
  path.join(SITE_DIST_DIR, "sitemap.xml"),
  `<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n${xmlUrls}\n</urlset>\n`,
  "utf8"
);

fs.writeFileSync(
  path.join(SITE_DIST_DIR, "sitemap-index.json"),
  JSON.stringify(
    {
      generatedAt: new Date().toISOString(),
      domain: cfg.domain,
      totalUrls: sitemapEntries.length,
      countsByType: {
        home: 1,
        support: 1,
        deletion: 1,
        app_landing: apps.length,
        privacy_policy: apps.length
      },
      entries: sitemapEntries
    },
    null,
    2
  ) + "\n",
  "utf8"
);

console.log(
  `[gen:site] Generated ${cfg.domain} static bundle in site/dist/ -> ${sitemapEntries.length} sitemap URLs (100 app pages + 100 privacy policies + app-ads.txt + portfolio/feed.json)`
);
