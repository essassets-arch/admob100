# Repository Memory Map — `d:\projects\admob100`

This document is the single-glance mental model of the entire **Project AdMob 100** monorepo. Keep it updated whenever folders, engines, packages, or CLI commands change.

## 1. Directory Topology

```text
d:\projects\admob100\
├── docs/                                   # Architecture, Stack ADRs, Brand System, Retention & Release Runbooks
├── registry/
│   ├── portfolio_config.json               # Studio domain, AdMob Pub ID, Play/Apple Org settings
│   ├── schema/app_manifest.schema.json     # Draft 2020-12 strict schema (engine, retentionProfile, store limits)
│   └── apps/001_..100_*.json               # 100 single-source-of-truth app manifests
├── assets_store/                           # 100 bespoke vector SVGs + 1024x1024 PNG app icons
├── design_specs/                           # Master UI specs (Wave 1+)
├── site/dist/                              # Generated 203-URL static compliance site (app-ads.txt, privacy, sitemap)
├── secrets/                                # GIT-IGNORED upload keystores (*.keystore) & signing.json (NEVER COMMIT)
├── .cxx/                                   # GIT-IGNORED short Android CMake staging dir (avoids Windows 260-char limit)
├── packages/                               # Shared Expo/TypeScript Core Packages (pnpm workspace)
│   ├── core-ads/                           # Pure AdMob test-ID guard, cooldowns, banner spacing rules
│   ├── core-ads-rn/                        # Preloaded, listener-leak-free RN AdMob controller + GDPR Privacy Options
│   ├── core-audio/                         # Shared tactile audio pool utilities
│   ├── core-backup/                        # v2 real AES-256-GCM + PBKDF2 `.essbackup` (backward reads v1) + 25MB monitor
│   ├── core-consent/                       # Strict Google UMP -> iOS ATT -> getUserChoices() orchestrator
│   ├── core-crosspromo/                    # emperorsmartsolutions.com/portfolio/feed.json recommender
│   ├── core-notifications/                 # v2 Rolling 7-Day Smart Local Notification Planner (Android 14/15 safe)
│   ├── core-retention/                     # 4-Pillar Retention Core (Rewards, Wallet, Rival/Domain Queue, Customize, Levels)
│   ├── core-review/                        # Positive-moment store review gate (race-safe pure evaluation)
│   ├── core-storage/                       # Versioned SQLite migration runner + OS-Auto-Backup-safe DB naming
│   └── ui-kit/                             # Shared Crisp Editorial White UI primitives (modals, tab bar, cards)
├── apps/                                   # Expo SDK 53 (React Native 0.79 + TS) Utilities, Studios & Grid Apps (88 apps)
│   ├── app_001_nonogram_studio_offline/    # Flagship Brain/Logic Studio (Expo + 4-tab Brand Shell + 1,000+ levels)
│   └── app_091_creator_teleprompter_studio/# Flagship Creator Studio (Crisp White Editorial + Shoot Queue + Takes)
├── unity/                                  # Unity 6.0 LTS Track (12 high-juice Physics/3D/Saga Games — strictly on D:\)
│   ├── packages/com.emperorsmartsolutions.core/ # Shared C# UPM package (Retention, Chests, Season, CloudSync, LiveDuelWS, Ads & Backup)
│   └── games/game_011_block_grid_zen_offline/   # Flagship Unity 6 Game (#011 Block Grid Zen: Live 1v1 Battle + Solo Saga)
├── services/
│   └── game-server-cf/                     # Cloudflare Workers + Durable Objects (WebSockets) + D1 + R2 Live 1v1 Backend
├── .agents/skills/                         # Custom Studio Skills (`emperor-global-ui-director`, `emperor-game-psychology`)
└── tools/
    ├── cli/                                # Seed, Ajv validate, 24-point Brand+Store audit, logo/site gen, scaffolder
    ├── duel-qa-harness/                    # Live 2-Player WebSocket Split-Screen QA Harness (http://127.0.0.1:4173)
    ├── expo-plugins/                       # Shared Expo config plugins (withShortCxxDir, withReleaseSigning)
    └── ops-dashboard/                      # Local Node + Vite Command Center (http://localhost:4100 + /play/<id>/)
```

## 2. Portfolio Engine & Wave Allocation (100 Apps)

| Track | Engine | Count | Assigned Categories / IDs |
| :--- | :--- | :---: | :--- |
| **Track A (Flagship Juice Games)** | **Unity 6.0 LTS (`unity/`)** | **12** | `#006`, `#011`, `#012`, `#013`, `#014`, `#015`, `#016`, `#017`, `#018`, `#019`, `#020`, `#093` (physics, 3D dice/board, tile-matching, rhythm, liquid shaders) |
| **Track B (Apps, Studios & Logic Grids)** | **Upgraded Expo SDK 53 (`apps/`)** | **88** | `#001–#005`, `#007–#010` (deterministic logic/word puzzles) + `#021–#092`, `#094–#100` (PDF, Finance, Device, Productivity, Fitness, Edu, DIY, Creator Studios) |

## 3. Canonical Data & Retention Persistence Flow

```mermaid
flowchart LR
    Action["User Play / Session Action"] --> Engine["Domain Engine + @emperor/core-retention (or Unity Core)"]
    Engine --> DB["Local SQLite / Encrypted JSON (OS Auto Backup <=25MB)"]
    Engine --> Notif["Rolling 7-Day Local Notification Queue (No SCHEDULE_EXACT_ALARM)"]
    Engine --> Ads["Preloaded AdMob Controller (UMP -> ATT -> Test Guard)"]
    DB --> Vault["1-Tap Portable .essbackup v2 (AES-256-GCM + PBKDF2)"]
```

## 4. Essential Monorepo Commands

| Command | Action |
| :--- | :--- |
| `pnpm run validate` | Validate all 100 manifests against Draft 2020-12 schema + anti-collision checks |
| `pnpm run audit:app <id>` | Run the **24-Point Brand + Store Readiness Gate** on app `<id>` (e.g. `001`, `011`, `091`) |
| `pnpm run typecheck` | Strict `tsc --noEmit` across all workspace packages, tools & Expo apps |
| `pnpm run test` | Run all Vitest unit suites across core packages and apps |
| `pnpm run gen:site` | Regenerate 203-URL static compliance site (`site/dist/`) |
| `pnpm run ops` | Start local Ops Command Center & live `/play/<id>/` server on `http://localhost:4100` |
| `pnpm run verify:all` | Full CI gate (`validate` + `typecheck` + `test` + `ops:build`) |
| `pnpm run scaffold:app <id>` | Scaffold a new Expo or Unity app directory from its registry manifest |
