# Project Memory Map — ESS AdMob 100 Studio Platform (`d:\projects\admob100`)

- **Project Type:** `MULTI_GAME_PORTFOLIO_AND_SUPER_ADMIN`
- **Registered Live Game IDs:** `inkclash_001` (InkClash Nonogram), `carrom_clash_021` (Carrom Clash), `flipora_022` (Flipora — External Hub-and-Spoke Repo), `block_grid_011` (Block Grid Zen), + 97 portfolio manifests (`registry/apps/001..100`)
- **Primary Stack:** Unity `6000.3.29f1` LTS (IL2CPP ARM64 + WebGL) + Fastify 5 / Prisma / PostgreSQL / Valkey (`ess-platform-core-api` + isolated WS pods) + React/Vite/Tailwind (`apps/ess-super-admin`) + AWS `ap-south-1` Terraform
- **Hosting Target:** AWS Cloud `ap-south-1` (Mumbai) ECS Fargate + Multi-AZ Aurora PostgreSQL + ElastiCache Valkey + S3/CloudFront CDN + WAFv2
- **Last Updated:** `2026-12-04`
- **Active Carrom Clash Release:** `v1.0.9` (`versionCode = 10`, `com.emperorsmartsolutions.carromclash`) — Calibrated Precision Aim Sensitivity (`LOW`/`NORMAL`/`HIGH` in Club Settings + velocity-adaptive damping + 55ms release lock), Live Hold-and-Release `CANCEL SHOT` HUD Button (2nd-thumb tap + drag-to-cancel), Automatic Screen Wake-Lock (`play`/`vs`/Private Table), and Fixed `CAR-` Prefix + Smart Paste + Keyboard-Aware Lift + Inline Status in Private Friend Table Modal
- **Active InkClash Nonogram Release (`#001`):** `v2.2.0` (`versionCode = 5`, `com.emperorsmartsolutions.nonogramduelstudio`) — Unity 6.3 `GameActivity` Signed AAB (`Builds/PlayStoreReady/InkClash_v2.2.0_b5_VERIFIED.aab`), Production UX-Safe Google AdMob (`pub-9661048212416719~6979501885`, 4 live units: Banner/Interstitial/Rewarded/App Open, UMP GDPR Consent, Profile `AD PRIVACY` button, 4-game honeymoon, zero gameplay banners), Wired to ONE AWS Master Super Admin (`inkclash_001`) + Production API `https://nonogram.emperorsmartsolutions.com`
- **Active Block Grid Zen Release (`#011`):** `v1.1.0` (`versionCode = 2`, `com.emperorsmartsolutions.block_grid_zen_offline`) — Unity 6.3 Flagship 4-Tab Kyoto Tactile Craft Studio (`HOME` / `JOURNEY` 5 chapters 25 multi-objective levels / `DAILY` Calendar + 7-Day Streak + Interactive Spinning Lucky Wheel + Coin Bucket / `STUDIO` 6 3D materials + 24H trials + 8 Trophies), 3 Power-Ups (`ROTATE` / `BLAST 3x3` / `SWAP TRAY`), Zen Blitz 90s, Revive 3×3 Blast, Production UX-Safe Google AdMob (`pub-9661048212416719~3666942836`, 4 live units, UMP GDPR Consent, Settings `AD PRIVACY` button, zero gameplay banners), Wired to ONE AWS Master Super Admin (`block_grid_011`), Signed AAB (`Builds/PlayStoreReady/BlockGridZen_v1.1.0_b2_VERIFIED.aab`)
- **Unified Local Orchestrator:** `node tools/start-ess-studio.mjs` (ports `:3300`, `:4250`, `:4200`, `:4201`, `:4175`, `:4176`)

## 1. Authoritative Directory Ownership (Never Mix Layers!)

| Directory | Owns | Strictly Forbidden Here |
| :--- | :--- | :--- |
| `packages/ess-game-shared/` | Pure `WorldGeometry` math (Carrom & Nonogram), Live Game Bible Zod schemas, EN/HI/GU/Hinglish chat moderation | DOM/React UI, Prisma/DB clients, engine rendering |
| `packages/game-social-hud/` | Reusable `@ess/game-social-hud` TS/Web UI + protocol types (Chat, 3D Badges, Audio Soundboard, Gifts, Mute/Report) | Game-specific physics or direct DB access |
| `services/ess-platform-core-api/` | Shared Auth, Scoped RBAC, Double-Entry Ledger, Live Game Bible, AdMob Remote Config, Daily Hooks, Audio/Meme Approval Vault, Global Bans & Chat Mod | Game-specific 240Hz physics or puzzle room state |
| `services/carrom-aws-api/` & `services/nonogram-aws-api/` | Fault-isolated real-time `1v1`/`2v2` WebSocket room pods (physics / puzzle solver + per-socket rate limits) | Duplicated admin HTML or separate Super Admin auth systems |
| `apps/ess-super-admin/` | ONE Unified AWS Master Super Admin UI (`All 100 Games` ↔ Searchable Switcher) | Hardcoded production credentials, direct DB access, 1-page mega-dumps |
| `unity/packages/com.emperorsmartsolutions.core/` | Shared Unity 6.3 runtime (`EssPlatformCoreClient`, `EssDailyHooksController`, `EssGameSocialHud`, `AdMobManager`, `ChestSlotManager`, `RetentionManager`, `EssBackupManager`) | Single-game hardcoded art or board coordinates |
| `unity/games/game_*/` | Bespoke game worlds, 3D/2.5D renderers reading canonical `WorldGeometry`, game-specific 3D PBR art & `.wav` libraries | Raw Unicode emojis, flat clipart SVGs, active-gameplay banner ads |
| `infrastructure/ess-aws-terraform/` | ONE unified AWS `ap-south-1` Terraform stack with isolated ECS services per game pod | Plaintext secrets or credentials |

## 2. Critical Source-of-Truth Files (Read Before Editing!)
- **Carrom Geometry & Procedural 3D Art:** `packages/ess-game-shared/src/geometry/carrom.geometry.ts` ↔ `unity/games/game_021_carrom_clash/Assets/Scripts/Core/CarromWorldGeometry.cs`, `ProceduralCarromBoardBuilder.cs` (6 procedural City Boards, `0.000mm` exact), `ProceduralCarromPieces3D.cs` (6 sculpted acrylic/jewel strikers, brushed metallic rail, frosted compass aim dial)
- **Nonogram Geometry Math:** `packages/ess-game-shared/src/geometry/nonogram.geometry.ts` ↔ `unity/games/game_001_nonogram_duel_studio/Assets/Scripts/Core/NonogramWorldGeometry.cs`
- **Live Game Bible & AdMob Policy Schema:** `packages/ess-game-shared/src/liveops/gameBible.schema.ts`
- **Multi-Language Chat Moderation:** `packages/ess-game-shared/src/moderation/chatFilter.ts`
- **Platform Core Prisma Schema:** `services/ess-platform-core-api/prisma/schema.prisma`
- **Scoped Admin RBAC & Security Guards:** `services/ess-platform-core-api/src/modules/security/`
- **Universal In-Match Social HUD:** `packages/game-social-hud/` + `unity/packages/com.emperorsmartsolutions.core/Runtime/UI/EssGameSocialHud.cs`
- **Platform Core Store (Prisma ACID + RAM fallback):** `services/ess-platform-core-api/src/store/prismaPlatformStore.ts` & `platformStore.ts`
- **External Hub-and-Spoke SDK Contract:** `docs/ESS_EXTERNAL_GAME_SDK_GUIDE.md` + `scripts/publish-unity-core-sdk.ps1` (`com.emperorsmartsolutions.core` v1.1.0 with universal `EssAdMobBridge.java`, `EssPlatformHub`, live AdMob Placement Matrix & `EssSdkComplianceValidator`)
- **Infrastructure & Port Ledger:** `docs/ESS_INFRA_REGISTRY.md`
- **Anti-Loophole Bug Fix Ledger:** `docs/04-DECISIONS-AND-FIX-LOG.md`

## 3. Active Routes, Ports & WebSocket Events Index
- **Super Admin UI (`:3300`):** `/login`, `/dashboard`, `/portfolio`, `/live-tables`, `/matches`, `/players`, `/players/:id`, `/wallet-ledger`, `/anti-cheat`, `/games/:gameId/bible`, `/games/:gameId/admob`, `/games/:gameId/hooks`, `/audio-vault`, `/chat-moderation`, `/team`, `/audit-logs`
- **Platform Core API (`:4250`):** `GET /health`, `GET /ready`, `GET /v1/public/games/:gameId/bootstrap`, `GET /v1/public/games/:gameId/remote-config`, `GET /v1/public/audio/:clipId`, `POST /v1/auth/*`, `POST /v1/games/:gameId/hooks/spinner/spin`, `GET|POST /v1/games/:gameId/hooks/bucket/*`, `GET|POST /v1/games/:gameId/hooks/chests/*`, `POST /v1/games/:gameId/offline/sync-xp`, `GET|POST /v1/games/:gameId/social/*`, `GET /v1/internal/bans/check`, `POST /v1/internal/pods/heartbeat`, `POST /v1/internal/matches/settle`, `POST /v1/internal/social/report`, `POST /v1/internal/offline/sync-xp`, `DELETE /v1/internal/users/:userId`, `GET /v1/admin/live-tables`, `GET|POST /v1/admin/bans`, `POST /v1/admin/bans/:banId/revoke`, `ALL /v1/admin/*`
- **Carrom Pod (`:4201`, WebGL Proxy `:4176`):** `POST /v1/auth/guest|refresh|oauth/ticket|oauth/link|oauth/complete-session`, `DELETE /v1/auth/account`, `GET /v1/admob/ssv-callback` (Google ECDSA-SHA256 SSV), `GET /v1/clubs/live-counts`, `GET /v1/config/version`, `POST /v1/daily/claim`, `POST /v1/hooks/spin`, `GET|POST /v1/hooks/bucket[/claim]`, `POST /v1/hooks/vault/open`, `GET|POST /v1/missions/daily|/claim`, `POST /v1/matches/:matchId/double`, `POST /v1/armory/unlock|equip|trial`, `POST /v1/social/report`, `POST /v1/offline/sync-xp`, `WS /v1/ws/carrom` (`JOIN_QUEUE` with `clubId`, `CREATE_ROOM`, `JOIN_ROOM`, `REJOIN_ROOM`, `SYNC_ROOM_STATE`, `SUBMIT_SHOT` with `clientShotSeq`, `SHOT_RESULT`, `SHOT_REJECTED` with inline authoritative `state` + timing, `AIM_PREVIEW` isolated silent throttle, `PING`/`PONG` 12s keepalive, `CHAT_SEND`, `AUDIO_MEME`, `GIFT_THROW`, `REMATCH`, `FORFEIT`, `TURN_TIMEOUT`, `OPPONENT_RECONNECTING`, `OPPONENT_RECONNECTED`)
- **Nonogram Pod (`:4200`, WebGL Proxy `:4175`):** `WS /v1/ws/duel` (`JOIN_QUEUE` 1v1/2v2, `CREATE_ROOM`, `JOIN_ROOM`, `CELL_MOVE`, `CHAT_SEND`, `REACTION_3D`, `AUDIO_MEME`, `GIFT_THROW`, `REPORT_CHAT`)

## 4. Non-Negotiable Local Invariants (NEVER Break!)
1. **Zero Visual Sameness & Zero Emojis:** Carrom Clash (`#021`) = **Royal Arcade Tournament** (`#09173D`–`#163880` illuminated Royal Sapphire/Cobalt stadium backdrops + candy-glass Emerald/Sky/Champion Gold 3D beveled CTAs + 6 illustrated City Arena banners `Assets/Resources/Art/Arenas/arena_*.png` + 3 full-bleed `Backdrops/bg_*.png` + 100% procedural code-generated City Carrom Boards + calm matte-satin resting 3D pieces with motion-only specular shine, zero AI board PNGs in `Boards3D/`); InkClash Nonogram (`#001`) = Sunlit Kyoto Washi Atelier (`#F5EFE2`). ZERO raw Unicode emojis; ZERO flat clipart SVGs.
2. **Zero Gameplay Banners:** `admob.bannerInGameplay` MUST stay hard-locked `false` across Zod schemas, Platform Core API, Super Admin UI, and Unity clients.
3. **Offline vs. Online Economy Split:** Offline `Pass & Play` (`1v1`/`2v2`) and `vs Bot` NEVER mint unlimited Online Coins, Gems, Trophies, or Win Chests (strictly daily capped Practice XP only).
4. **Double-Entry Financial Integrity:** All coin/gem mutations use integer `BIGINT` minor units inside ACID transactions with ordered locks and unique `idempotencyKey`.
5. **Single-Source Geometry:** Carrom Queen spawns at exact `BOARD_CENTER (0,0)`, striker Y locked to `activeBaseline.y`, `0` initial overlap; Nonogram grid cells & clue gutters compute from `NonogramWorldGeometry` with `0.00px` drift.
6. **Zero `CreatePrimitive` in Unity Runtime:** Never attach stripped `PhysicsModule` colliders in WebGL/IL2CPP builds; use collider-free procedural meshes.
