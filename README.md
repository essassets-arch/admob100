# Project AdMob 100 — Emperor Smart Solutions (`emperorsmartsolutions.com`)

Structured end-to-end **100 Offline-First Mobile App Factory** built on an **Expo (React Native + TypeScript) `pnpm` Monorepo** for **Google Play Store (Android)** and **Apple App Store (iOS)**.

## Quick Commands

```powershell
# 1. Seed / refresh all 100 JSON app manifests (preserves live status & revenue metrics)
pnpm --filter @emperor/cli run seed

# 2. Generate all 100 bespoke SVG + 1024x1024 PNG logos into assets_store/
pnpm run gen:logos

# 3. Generate complete emperorsmartsolutions.com static site (203 sitemap URLs + app-ads.txt + 100 privacy policies + cross-promo feed)
pnpm run gen:site

# 4. Validate all 100 manifests (strict JSON Schema + zero duplicate IDs/titles/motifs + Play/AppStore char limits)
pnpm run validate

# 5. Run 16-point pre-submission store readiness gate for any app (e.g. #001 or #021)
pnpm run audit:app 001

# 6. Scaffold a new Expo TypeScript app in apps/ wired to all 7 headless @emperor/core-* packages
pnpm run scaffold:app 001

# 7. Run all typechecks, unit tests, and Ops Dashboard production build
pnpm run verify:all

# 8. Launch the Local 100-App Ops Command Center Web Dashboard (http://localhost:4100)
pnpm run ops
```

## Workspace Map

- `registry/portfolio_config.json` — Global studio defaults (`Emperor Smart Solutions`, `emperorsmartsolutions.com`, AdMob `pub-` ID).
- `registry/apps/001..100_*.json` — Single source of truth for all 100 apps (real use cases, offline features, AdMob IDs, store copy, assets, compliance & live monthly earnings).
- `assets_store/001..100_*/` — 100 bespoke SVG + 1024×1024 PNG app icons.
- `site/dist/` — Ready-to-deploy static site for `emperorsmartsolutions.com` (`app-ads.txt`, `sitemap.xml`, `sitemap-index.json`, `robots.txt`, `portfolio/feed.json`, 100 `/apps/<slug>/` pages, 100 `/privacy/<slug>/` policies).
- `packages/core-*` — 7 headless Expo packages (`core-ads`, `core-consent`, `core-storage`, `core-backup`, `core-notifications`, `core-crosspromo`, `core-review`).
- `tools/ops-dashboard/` — Visual local web dashboard for all 100 apps, logos, sitemap, and "Who Is Earning How Much" AdMob tracking.
- `secrets/` — **Git-ignored** vault for Android release keystores & store API keys.
