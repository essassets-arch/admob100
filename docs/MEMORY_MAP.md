# Repository Memory Map — `d:\projects\admob100` (Emperor Smart Solutions — Project AdMob 100)

> **Canonical 1-Page ESS Master SOP Index:** Also see [00-MEMORY-MAP.md](file:///d:/projects/admob100/docs/00-MEMORY-MAP.md) (`docs/00` through `docs/04`) and [ESS_INFRA_REGISTRY.md](file:///d:/projects/admob100/docs/ESS_INFRA_REGISTRY.md). Keep this document updated in the **same turn** whenever folders, services, ports, games, or geometry contracts change.

- **Last Updated:** `2026-11-29`
- **Architecture Pattern:** ONE AWS Master Super Admin (`apps/ess-super-admin`) + ONE Multi-Game Platform Core API (`services/ess-platform-core-api` with `PrismaPlatformCoreStore` PostgreSQL ACID + RAM fallback) + Fault-Isolated Real-Time Multiplayer Pods (`nonogram-aws-api`, `carrom-aws-api`) + Unified 6-Service Local Orchestrator (`tools/start-ess-studio.mjs`) + Shared Mathematical `WorldGeometry` & Universal `@ess/game-social-hud` + Hybrid Track A (Unity 6.3 LTS) / Track B (Expo SDK 53).

---

## 1. Directory Topology

```text
d:\projects\admob100\
├── AGENTS.md                                      # Mandatory Global 3D Photorealistic Visual Realism & ESS Rules
├── docs/
│   ├── MEMORY_MAP.md                              # This full repository map (kept 100% synced with 00-MEMORY-MAP.md)
│   ├── 00-MEMORY-MAP.md                           # 1-page ESS Master SOP index (owners, contracts, invariants)
│   ├── 01-SCOPE-AND-SOP.md                        # Locked v2.0 platform scope, RBAC matrix, acceptance criteria
│   ├── 02-ARCHITECTURE-AND-DATA.md                # Multi-game ER schema, Redis keyspaces, 5-layer security, economy split
│   ├── 03-DESIGN-AND-GEOMETRY.md                  # Distinct per-game world palettes, Admin IA & WorldGeometry math
│   ├── 04-DECISIONS-AND-FIX-LOG.md                # ADRs + Anti-Loophole Bug Fix Ledger
│   ├── ESS_INFRA_REGISTRY.md                      # Secret-free AWS/Local/Cloudflare/Vercel infrastructure & port ledger
│   └── audits/                                    # 12-Gate ESS Pre-Production & Security Audits (001, 021, platform)
├── registry/
│   ├── portfolio_config.json                      # Studio domain, AdMob Pub ID, Play/Apple Org settings
│   ├── schema/app_manifest.schema.json            # Draft 2020-12 strict schema for 100 portfolio apps
│   ├── apps/001_..100_*.json                      # 100 portfolio manifests (`pnpm run validate`)
│   └── games/*.manifest.json                      # Live multiplayer Unity flagship manifests (`capabilities[]` + Live Game Bible)
├── packages/
│   ├── ess-game-shared/                           # PURE MATH & PROTOCOL TRUTH: WorldGeometry (Carrom & Nonogram), Live Game Bible Zod schemas, EN/HI/GU/Hinglish chat filter
│   ├── game-social-hud/                           # Universal @ess/game-social-hud (In-Match Live Chat, 3D Badges, 6-Slot Approved Cultural Audio, Gifts, Mute/Report)
│   ├── core-ads/ · core-ads-rn/ · core-consent/   # AdMob test-ID guard, UMP -> ATT -> init, zero-gameplay-banner policy
│   ├── core-retention/ · core-backup/ · core-storage/ · core-audio/ · core-crosspromo/ · core-notifications/ · core-review/ · ui-kit/
├── apps/
│   ├── ess-super-admin/                           # ONE AWS Master Super Admin Control Plane (Port 3300: All-100 Switcher, Live Game Bible, AdMob, Audio/Meme Vault, Ledger, RBAC)
│   ├── app_001_nonogram_studio_offline/           # Expo Track B Nonogram Offline app
│   ├── app_091_creator_teleprompter_studio/       # Expo Track B Creator Studio
│   └── inkclash-admin/                            # [DEPRECATED] Superseded by apps/ess-super-admin
├── services/
│   ├── ess-platform-core-api/                     # ONE Multi-Game Platform Core API (Port 4250: Auth, Scoped RBAC, Double-Entry Ledger, Live Game Bible, Daily Hooks, Audio Vault, Chat Mod)
│   ├── nonogram-aws-api/                          # Isolated Real-Time Nonogram Pod (Port 4200: 1v1 & 2v2 Authoritative Puzzle Duels + Social HUD WS)
│   ├── carrom-aws-api/                            # Isolated Real-Time Carrom Pod (Port 4201: 240Hz Fixed-Point Physics 1v1 & 2v2 + Social HUD WS)
│   ├── game-server-cf/ · nonogram-duel-cf/        # Legacy Cloudflare Workers edge prototypes
├── unity/
│   ├── packages/com.emperorsmartsolutions.core/   # Shared Unity 6.3 UPM Core (EssPlatformCoreClient, EssDailyHooksController, EssGameSocialHud, Retention, Chests, AdMob, EssBackup)
│   └── games/
│       ├── game_001_nonogram_duel_studio/         # InkClash (#001) — Sunlit Kyoto Sumi & Washi Paper Atelier (1v1/2v2 Online + Pass & Play/Bot Offline + 1,050 Saga)
│       ├── game_011_block_grid_zen_offline/       # Block Grid Zen (#011) — Tactile Block Duel + Solo Saga
│       └── game_021_carrom_clash/                 # Carrom Clash (#021) — Dark Warm Heritage Club Lounge (True 3D Beveled Tabletop + 6 City Clubs + 1v1/2v2 Online + Pass & Play/Bot Offline)
├── infrastructure/
│   ├── ess-aws-terraform/                         # ONE Unified AWS ap-south-1 (Mumbai) IaC stack (VPC, Aurora, Valkey, WAF, CloudFront, Isolated ECS Services)
│   └── aws-terraform/ · carrom-terraform/         # [LEGACY] Consolidated into infrastructure/ess-aws-terraform/
├── assets_store/                                  # 3D PBR source renders, LockBits cutout pipelines & 100 portfolio icons
└── tools/
    ├── cli/                                       # Seed, Ajv validate, 24-point store audit, logo/site gen, scaffolder
    ├── carrom-qa/ · nonogram-duel-qa/ · duel-qa-harness/ # Local WebGL + API reverse proxies (ports 4176, 4175, 4173) & CDP QA scripts
    └── ops-dashboard/                             # Legacy local registry viewer (Port 4100; LiveOps consolidated into apps/ess-super-admin)
```

---

## 2. Active Flagship Games & World Identities (Zero Visual Sameness)

| Game ID | Unity Folder | Engine / Stack | Tactile World Palette | Local Ports |
| :--- | :--- | :--- | :--- | :--- |
| `inkclash_001` | `unity/games/game_001_nonogram_duel_studio` | Unity `6000.3.29f1` + Nonogram Pod (`:4200`) + Platform Core (`:4250`) | **Sunlit Kyoto Sumi & Washi Atelier** (`#F5EFE2` Washi, `#161B26` Sumi, `#1E40AF` Indigo, `#D63344` Vermilion, `#C49A6C` Hinoki) | WebGL `:4175` · Pod `:4200` |
| `carrom_clash_021` | `unity/games/game_021_carrom_clash` | Unity `6000.3.29f1` + Carrom Pod (`:4201`) + Platform Core (`:4250`) | **Dark Warm Heritage Club Lounge** (`#120A06` Espresso Walnut, `#301B10` Rosewood, `#1C6644` Baize, `#D4A54A` Brass) | WebGL `:4176` · Pod `:4201` |
| `block_grid_011` | `unity/games/game_011_block_grid_zen_offline` | Unity 6 LTS + CF Worker / Platform Core | **Warm Botanical Timber Zen** | Harness `:4173` |

---

## 3. Essential Monorepo Commands

| Command | Action |
| :--- | :--- |
| `pnpm run validate` | Validate all 100 portfolio manifests (`registry/apps/`) |
| `pnpm --filter @emperor/ess-game-shared run test` | Run Carrom & Nonogram `WorldGeometry` math tests, Live Game Bible schema & multi-lang chat filter tests |
| `pnpm --filter @emperor/ess-platform-core-api run test` | Run Platform Core API unit, double-entry ledger, daily hooks, audio vault & Red-Team security tests |
| `pnpm --filter @emperor/carrom-aws-api run test` | Run Carrom 240Hz bit-exact TS ↔ C# parity (`69` shots) & `1v1`/`2v2` WS tests |
| `pnpm --filter @emperor/nonogram-aws-api run test` | Run Nonogram `1v1`/`2v2` WS, duel coordinator & moderation tests |
| `node tools/start-ess-studio.mjs` | Launch all 6 consolidated ESS local services (`:3300`, `:4250`, `:4200`, `:4201`, `:4175`, `:4176`) |
| `pnpm --filter @emperor/ess-super-admin run dev` | Start ONE AWS Master Super Admin UI on `http://127.0.0.1:3300/` |
| `pnpm run typecheck` / `pnpm run test` | Run workspace-wide strict TypeScript checks & Vitest suites |
