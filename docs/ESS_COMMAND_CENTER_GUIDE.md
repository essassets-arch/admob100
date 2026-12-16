# ESS Command Center (`ESS Command OS`) — Complete Platform & Page Guide

**ESS Command Center** (`apps/ess-super-admin`, branded **ESS Command OS — AWS Master Super Admin**) is Emperor Smart Solutions' centralized live-ops, monetization, economy, moderation, and release-governance control plane for **1 to 100+ games**.

- **Production Admin URL:** `https://admin.emperorsmartsolutions.com/` (local dev `:3300`)
- **Backing Control Plane API:** `services/ess-platform-core-api` (`https://api.emperorsmartsolutions.com/`, local dev `:4250`)
- **Shared Unity Runtime SDK:** `unity/packages/com.emperorsmartsolutions.core` (`EssPlatformHub`, `EssPlatformCoreClient`, `AdMobManager`, `EssDailyHooksController`, `EssGameSocialHud`)

---

## 1. Architecture Overview (Hub-and-Spoke)

Every game runs its gameplay/physics in its **own isolated app or ECS WebSocket pod** (zero cross-game crash blast radius), while syncing live rules, AdMob settings, telemetry, bans, and approved audio packs from **ESS Command OS / Platform Core**:

```mermaid
flowchart LR
    Admin["ESS Command Center (React/Vite)\nadmin.emperorsmartsolutions.com"] -->|Bearer JWT + Scoped RBAC| Core["Platform Core API (Fastify 5)\napi.emperorsmartsolutions.com"]
    Core -->|Prisma + PostgreSQL + Redis| DB[(Aurora Postgres & Valkey)]
    Unity["Games (Carrom, InkClash, Block Grid, Flipora, Independent APKs)"] -->|GET /v1/public/games/:gameId/bootstrap| Core
    Unity -->|POST /v1/telemetry/events| Core
    Pods["Isolated Real-Time Game Pods\n(carrom / nonogram)"] -->|POST /v1/internal/pods/heartbeat\nGET /v1/internal/bans/check| Core
```

### Core Platform Capabilities
1. **Single Control Plane for 1 to 100+ Games:** Instant switching between **Global All-Games Overview** and any single `gameId` (`Ctrl + K` or Topbar switcher).
2. **Zero-Upload Live Updates:** Update AdMob rules, per-placement caps/toggles, XP curves, daily wheel odds, maintenance kill-switches, and force-update gates in live production without shipping a new APK/IPA build.
3. **Capability-Driven Sidebar:** In Single-Game view, left-sidebar items adapt dynamically to the capabilities declared in `registry/games/<gameId>.manifest.json`.
4. **Scoped Least-Privilege RBAC:** Supports 5 roles (`SUPER_ADMIN`, `LIVE_OPS`, `FINANCE`, `RISK`, `SUPPORT`) plus per-admin `allowedGameIds` scoping and permanent audit logging.
5. **Policy-Safe AdMob Guardrails:** Enforces hard-locked `bannerInGameplay = false` in schema validation (`ADMOB_POLICY_REJECTED`), Admin UI, and `AdMobManager.cs`.

---

## 2. Authentication, Navigation & RBAC Model

### Sign-In Screen (`LoginView.tsx`)
- **Auth Flow:** Studio email + password verified against OWASP `scrypt` password hashes via `POST /v1/admin/login`.
- **Session Handling:** Stores short-lived admin JWT (`ess_super_admin_jwt`) in browser `sessionStorage` and validates on load with `GET /v1/admin/me`.
- **UX Details:** Includes accessible show/hide password toggle, disabled submit lock during sign-in, and inline error banner.

### Global Header, URL Sync & Game Switcher (`App.tsx`, `GameSwitcherModal.tsx`)
- **URL State Sync:** Automatically reflects current route and selected game in URL query parameters (`?route=<route>&game=<gameId>`).
- **Quick Switcher (`Ctrl + K` / `Cmd + K`):** Opens modal searching across `displayName`, `gameId`, `#registrySlot`, or `genre`, plus a 1-click reset to **Global Portfolio**.
- **Refresh Live:** Reloads portfolio overview and paginated game list (`/v1/admin/portfolio/overview` + `/v1/admin/games`).

### Admin Roles (`securityFortress.ts`)
| Role | Intended Operator | Scope Behavior |
| :--- | :--- | :--- |
| **`SUPER_ADMIN`** | Founder / Studio Lead | Full access across all routes & `["*"]` games, including **Team & Scoped RBAC**. |
| **`LIVE_OPS`** | Live-Ops Manager | Bible, AdMob Policy, Retention Hooks, Remote Config, Push Studio, Audio Vault, Analytics. |
| **`FINANCE`** | Economy / Finance Ops | Overview, Portfolio, Players, Double-Entry Ledger adjustments, Revenue, Analytics. |
| **`RISK`** | Anti-Cheat / Safety | Global Bans (`USER` / `DEVICE` / `IP_HASH`), Chat Moderation, Live Tables, Audio Vault review, Audit Logs. |
| **`SUPPORT`** | Player Support | Overview, Players 360°, Ledger inspection, Live Tables, Chat Reports. |

---

## 3. Complete Page-by-Page Feature Reference (`18` Routes)

Routes are grouped into **5 sidebar zones** ordered by operator workflow frequency.

### Zone 1: Core (Daily Operations)

#### 1. Dashboard (`?route=dashboard`) — `App.tsx`
Global command center combining clickable KPIs, live game pod health, pending operator queues, and recent audit activity.
- **5 Clickable KPI Cards:**
  - **Portfolio Games** → opens **Games Portfolio**.
  - **Live CCU Online** (+ active tables count) → opens **Live Tables & Pods**.
  - **24h Ledger Volume** → opens **Wallet & Ledger**.
  - **Pending Audio Clips** → opens **Audio & Meme Vault**.
  - **Open Chat Reports** (red badge) → opens **Chat Moderation**.
- **Pinned Flagship Pods Table:** Shows each flagship Unity game, distinct world theme swatch, live CCU/tables, and 1-click quick-launch buttons (`Analytics`, `Bible`, `AdMob`).
- **Urgent Operator Queue:** Surfaces unreviewed Audio/Meme uploads (`PENDING_APPROVAL`) and open Chat Safety reports with direct jump links.
- **Recent Studio Audit Activity:** Latest 6 immutable admin actions with `View All →` shortcut.
- **API:** `GET /v1/admin/portfolio/overview`

#### 2. Traffic & Downloads (`?route=analytics`) — `AnalyticsAndTrafficView.tsx`
Real-time telemetry analytics and live interaction stream across Android, iOS, and WebGL (`24h`, `7d`, or `30d` window), filterable globally or per `gameId`.
- **6 Telemetry KPI Cards:** App Downloads (unique deduplicated devices), Active Sessions, Matches (`% Human` vs `% Bot Fallback`), AdMob Impressions (with Rewarded completions & Banner breakdown), Powder & Power Shot booster uses, and Chat & Voice Meme interactions.
- **Interactive SVG Area/Line Charts:**
  1. App Downloads Over Time
  2. Traffic & Active Sessions Over Time
  3. AdMob Impressions Over Time
- **Social Login & Voice Meme Breakdown:** Auth provider counts (Google, Apple, Facebook, **Snapchat Bitmoji**) + Top played voice meme clip IDs.
- **Live Paginated Player Interaction Feed (`15/page`):** Filterable by event type (`APP_INSTALL`, `SESSION_START`, `MATCH_START`, `POWDER_USED`, `POWER_SHOT_USED`, `AUDIO_MEME_PLAY`, `SOCIAL_LOGIN`, `AD_IMPRESSION`, `AD_REWARDED_COMPLETE`).
- **QA Verification Button:** **Test Telemetry Event** emits a sample multi-event telemetry batch into `POST /v1/telemetry/events` to verify ingestion live.
- **API:** `GET /v1/admin/analytics/timeseries`, `GET /v1/admin/analytics/interactions`, `POST /v1/telemetry/events`
- *Technical Note:* Telemetry events in `analyticsRoutes.ts` currently reside in a 15,000-event in-memory ring buffer (`MAX_BUFFER_EVENTS = 15_000`) and reset on API process restart.

#### 3. Games Portfolio (`?route=portfolio`) — `App.tsx`
Master searchable directory of all registered titles (`104` total right now: `4` real flagship manifests in `registry/games/` + `100` portfolio manifests in `registry/apps/`).
- **Features:** Search input filtering by name, `gameId`, or slot `#001..#100`; displays Slot, Display Name + `gameId`, Engine badge, World Palette swatch/name, Status pill (`ACTIVE`, `QA`, `PLANNED`, `MAINTENANCE`), and **`Open Admin →`** button jumping straight into that game's Live Bible.
- **API:** `GET /v1/admin/games?page=1..3&limit=50`

#### 4. Live Tables & Pods (`?route=live-tables`) — `LiveTablesAndAntiCheatView.tsx`
Real-time health & table concurrency monitor for multiplayer ECS pods. *(Hidden in single-game mode unless game has `LIVE_TABLES` or `LIVE_TABLES_REALTIME` capability.)*
- **5 Summary KPIs:** Healthy Isolated Pods (`X/Y`), Total Live CCU, Active Match Tables, `1v1` Ranked Tables, and `2v2` Team Tables.
- **Pod Telemetry Table:** Per-pod world swatch, heartbeat health badge (`HEALTHY`/`DEGRADED`) & heartbeat age (`Xs ago`), CCU, `1v1 · 2v2 · Private` breakdown, pod API URL, WebGL client quick link, and quick actions (`Bible`, `AdMob`, `Safety`).
- **APIs:** `GET /v1/admin/live-tables` (fed by pods posting signed `POST /v1/internal/pods/heartbeat`).

---

### Zone 2: Monetization & Growth

#### 5. Revenue & Recurring MRR (`?route=revenue`) — `RevenueAndSubscriptionsView.tsx`
Monetization intelligence combining subscription billing and AdMob integration status.
- **4 KPI Cards:** Monthly Recurring Revenue (`MRR $` & `ARR $`), Active VIP Subscribers & Churn %, AdMob Publisher Status (`pub-9661048212416719`), and Rewarded Video Hooks / Zero-Clip Banner Dock status.
- **Recurring Subscription Plans Table:** Plan ID, Display Name, USD Price, Cadence, and Perks (backed by Google Play Billing / Apple StoreKit verification endpoint `POST /v1/billing/verify-receipt`).
- **Subscribers Directory:** Lists active/recent subscribers, game scope, plan, amount, platform, status, and renewal date.
- **API:** `GET /v1/admin/revenue/overview`

#### 6. Push Studio (FCM) (`?route=push-studio`) — `PushStudioView.tsx`
Segmented push notification composer and campaign history via Firebase Cloud Messaging v1 (`FCM_SERVICE_ACCOUNT_JSON` toggles live vs `DRY-RUN READY` mode).
- **3 KPI Cards:** Registered FCM Devices, FCM v1 Provider Status (`LIVE FCM v1` / `DRY-RUN READY`), and Total Campaigns Sent.
- **Campaign Composer:** Target scope (`ALL` games or active single game), Audience Segment (`ALL`, `LAPSED_3D`, `VIP_SUBSCRIBERS`, `NEW_USERS`), Country Filter (`ALL`, `IN`, `AE`, `GB`, `US`), Deep Link Route (e.g., `carromclash://bucket`), Title (max 80 chars), and Body (max 240 chars).
- **Delivery History Table:** Timestamp, Scope/Country, Segment, Title/Body, Audience Count, and Status (`SENT` / dry-run).
- **APIs:** `GET /v1/admin/push/campaigns`, `POST /v1/admin/push/campaigns`

---

### Zone 3: Players & Economy

#### 7. Players 360° (`?route=players`) — `PlayersAndLedgerView.tsx`
Per-game player directory and audited support wallet adjustment tool.
- **Features:** Search players by display name or UUID (`gameScope`), inspect Status (`ACTIVE`/banned), Level & ELO/Trophies, Coins & Gems balance, and Golden Keys.
- **Audited Double-Entry Wallet Grant Modal:** Click **Adjust Wallet** on any player to credit integer coin minor units (`1–100,000`) with a mandatory audit reason and unique idempotency key — creating balanced Treasury → Player ledger rows and an immutable Audit Log entry.
- **APIs:** `GET /v1/admin/players`, `POST /v1/admin/ledger/adjust`

#### 8. Wallet & Ledger (`?route=ledger`) — `PlayersAndLedgerView.tsx`
Read-only immutable double-entry financial ledger across all games or filtered to the active game.
- **Columns:** Timestamp, Game ID, Debit Account, Credit Account, Integer Amount & Currency (`BIGINT` minor units), and Reason.
- **API:** `GET /v1/admin/ledger`

#### 9. Anti-Cheat & Bans (`?route=anti-cheat`) — `LiveTablesAndAntiCheatView.tsx`
Studio-wide global ban enforcement across all connected titles (`<5ms` lookup on pods/auth via `/v1/internal/bans/check`).
- **Controls:** Toggle between **Showing Active Bans** and **Showing All History**; **+ Issue Global Ban** modal targeting `USER` (UUID), `DEVICE` (hardware/install key), or `IP_HASH` (SHA-256) with mandatory audit reason.
- **Revocation Workflow:** Click **Revoke Ban** on any active ban and supply an audit reason to lift the ban permanently while preserving history.
- **APIs:** `GET /v1/admin/bans`, `POST /v1/admin/bans`, `POST /v1/admin/bans/:banId/revoke`

---

### Zone 4: Live-Ops

#### 10. Zero-Upload Remote Config (`?route=remote-config`) — `RemoteConfigAndGatesView.tsx`
Emergency operational kill-switches and live tuning parameters delivered inside `/v1/public/games/:gameId/bootstrap` and `/remote-config`.
- **Editable Fields:**
  - **Maintenance Mode Kill-Switch** (gracefully pauses new online matches)
  - **`bannerInGameplayEnabled`** toggle (note: core `AdMobManager.cs` and Live Game Bible lock gameplay banners OFF regardless)
  - **Force-Update Min Version Code (`1–9999`)**
  - **Bot Fallback Delay (`1,000–30,000 ms`)**
  - **Event Coin Multiplier (`1×–5×`)**
  - **Live Lobby Announcement Banner** (up to 160 chars)
- **APIs:** `GET /v1/admin/remote-config/:gameId`, `PUT /v1/admin/remote-config/:gameId`

#### 11. Live Game Bible (`?route=bible`) — `LiveGameBibleView.tsx`
*(Visible when game declares `LIVE_GAME_BIBLE` capability.)*
Publishes versioned gameplay & progression configurations served live via `/v1/public/games/:gameId/bootstrap` with full version history & 1-click rollback.
- **First-Screen Play Modes:** Toggle `online1v1`, `online2v2`, `onlinePrivateRoom`, `offlinePassAndPlay1v1`, `offlinePassAndPlay2v2`, and `offlineVsBot`.
- **Deterministic XP Curve & Anti-Cheat Caps:** Edit `baseXp`, `exponent` (`floor(baseXp * level^exponent)` with live Level 1/5/10/25/50 XP preview pills), `offlinePassPlayDailyXpCap`, and `offlineVsBotDailyXpCap`.
- **Version History & Rollback:** Lists all published versions (`PUBLISHED` / historical) with timestamp, actor, and **`Rollback to vN`** button.
- **APIs:** `GET /v1/admin/games/:gameId/bible`, `PUT /v1/admin/games/:gameId/bible`, `POST /v1/admin/games/:gameId/bible/rollback`

#### 12. Policy-Safe AdMob (`?route=admob`) — `LiveGameBibleView.tsx`
*(Visible when game declares `ADMOB_POLICY` capability.)*
Systematic per-game ad pacing, Unit ID management, and **Per-Placement Matrix** pushed live to phones without app rebuilds.
- **Policy-Safe AdMob Controls:**
  - Master **`ADMOB LIVE` / `EMERGENCY OFF`** switch (`admob.enabled`)
  - **`Active Gameplay Banner Ads: LOCKED OFF`** (`bannerInGameplay: false` enforced server-side)
  - **Ad-Free First Matches** (`adFreeFirstNGames`, `0–20`)
  - **Interstitial Cooldown** (`interstitialCooldownSec`, minimum `90s` up to `600s`)
  - **Interstitial Every N Matches** (`1–10`)
  - **Max Interstitials Per Session** (`0–12`)
  - **Pause Interstitial After Rewarded** (`suppressInterstitialAfterRewardedSec`, `60–600s`)
  - **App Open Cooldown Hours** (`1–24h`)
- **Remote AdMob Unit IDs & Future Purchase Packs:** Edit live Android Banner, Interstitial, Rewarded, App Open Unit IDs and iOS Rewarded Unit ID (while schema also stores full `iosUnitIds` and `futureIapSkus` list showing Paid Packs that keep opt-in Rewarded active).
- **Per-Placement Matrix (`When to Show Which Ad`):**
  - Configure individual placements (`id`, `label`, `format`: `banner` / `interstitial` / `rewarded` / `app_open`, ON/OFF toggle, `dailyCap`, `cooldownSec`, `unitIdOverrideAndroid`).
  - **+ Add Placement** builder (validated `^[a-z0-9_]{3,48}$`) and **Remove** button per row.
- **APIs:** `PUT /v1/admin/games/:gameId/admob`

#### 13. Spinner · Bucket · Chests (`?route=hooks`) — `LiveGameBibleView.tsx`
*(Visible when game declares `RETENTION_HOOKS` capability.)*
Live-Ops configuration for daily return retention hooks.
- **Daily Lucky Spinner:** Edit probability weights across wheel slices (`rewardType`, `amount`, `weight %`); live validation enforces **`SUM: 100%`** before allowing publish.
- **Timed Coin Bucket & 4-Slot Win Chests:** Edit Bucket Refill Duration (minutes), Base Coin Capacity, Opt-In Rewarded Boost Multiplier (`1×–3×`), and Online Wins per Golden Key (`1–10`).

#### 14. Audio & Meme Vault (`?route=audio-vault`) — `AudioVaultView.tsx`
*(Visible when game declares `AUDIO_MEME_STUDIO` or `AUDIO_MEME_VAULT` capability.)*
Zero-DMCA regional soundboard & event audio pipeline supporting Hindi, Gujarati, Hinglish, Marathi, Punjabi, Tamil, Telugu, Bengali, English, and Japanese clips.
- **Status Filters:** `ALL`, `PENDING_APPROVAL`, `APPROVED`, `MUTED`, `REJECTED`.
- **Upload to Quarantine Drawer (`+ Upload Audio Clip`):** Validates slug, game scope (`GLOBAL` or single flagship), title, in-match caption, language, trigger event (`MANUAL_SOUNDBOARD`, `ON_QUEEN_POCKET`, `ON_QUEEN_COVER`, `ON_FOUL`, `ON_CROSS_CLEAR`, `ON_WIN`), duration (`200–5000 ms`), loudness (`-24 to -6 LUFS`), and binary file (`<= 256 KB` `.wav`/`.mp3`/`.ogg`/`.webm` checked via magic bytes), plus built-in **Use Studio WAV** synthesizer for quick testing.
- **In-Browser Audio Audition & Compliance Review Drawer:** Streams audio directly from `/v1/public/audio/:clipId` (privileged preview for quarantined clips). Approval requires ticking **all 3 mandatory checkboxes**: (1) Original/licensed audio, (2) Zero hate/slurs, (3) `-14 LUFS` cleanliness + audit reason.
- **1-Click Global Mute Kill-Switch:** Instantly sets any `APPROVED` clip to `MUTED` (`POST /v1/admin/audio-vault/:clipId/kill-switch`), blocking `/v1/public/audio/:clipId` and removing it from `/bootstrap` immediately.
- **APIs:** `GET /v1/admin/audio-vault`, `POST /v1/admin/audio-vault/upload`, `POST /v1/admin/audio-vault/:clipId/review`, `POST /v1/admin/audio-vault/:clipId/kill-switch`

#### 15. Chat Moderation (`?route=chat`) — `ModerationAndSystemView.tsx`
*(Visible when game declares `LIVE_CHAT` or `SOCIAL_CHAT_HUD` capability.)*
Review player-submitted chat safety reports with the exact 15-message chat transcript snapshot captured at report time.
- **Operator Actions on Open Reports:** **`Mute 1h`**, **`Shadow-Mute`**, or **`Dismiss`**.
- **APIs:** `GET /v1/admin/chat/reports`, `POST /v1/admin/chat/moderate`

---

### Zone 5: System (Pinned Bottom)

#### 16. Pre-AAB Release Gates (`?route=release-gates`) — `RemoteConfigAndGatesView.tsx`
Audit trail of Android release verification runs (`scripts/release/PreAabReleaseGate.ps1`), logging `gameId`, `versionName`, `versionCode`, `passedCount / totalCount`, `aabSizeMb`, `PASSED` / `BLOCKED` status, and UTC timestamp.
- **API:** `GET /v1/admin/release-gates?gameId=...`

#### 17. Team & Scoped RBAC (`?route=team`) — `ModerationAndSystemView.tsx`
*(Visible exclusively to **`SUPER_ADMIN`** role.)*
Displays studio operator accounts (`displayName`, `email`, `role`, `allowedGameIds`, and `ACTIVE`/`DISABLED` status).
- **API:** `GET /v1/admin/team`

#### 18. Immutable Audit Logs (`?route=audit`) — `ModerationAndSystemView.tsx`
Permanent compliance log of the latest 50 administrative mutations across all scopes (Bible publishes, AdMob updates, Rollbacks, Audio approvals/mutes, Bans/revocations, Chat moderation, and Double-Entry Wallet grants).
- **API:** `GET /v1/admin/audit-logs?limit=50`

---

## 4. How Standalone Play Store Games Connect to ESS Command Center

Any game built independently outside `admob100` connects cleanly using the Hub-and-Spoke contract documented in [ESS_EXTERNAL_GAME_SDK_GUIDE.md](./ESS_EXTERNAL_GAME_SDK_GUIDE.md):
1. Add `com.emperorsmartsolutions.core` (`unity/packages/com.emperorsmartsolutions.core`) to the Unity project's `Packages/manifest.json`.
2. Call `EssPlatformHub.Boot("<gameId>", ...)` in the boot scene so the app automatically fetches `/v1/public/games/<gameId>/bootstrap`, applies live AdMob unit IDs & per-placement caps/toggles, initializes Google UMP consent, and reports `AD_IMPRESSION` / `AD_REWARDED_COMPLETE` telemetry.
3. Add the matching manifest JSON to `registry/games/<gameId>.manifest.json` so the game appears in ESS Command OS with its capabilities and Per-Placement AdMob matrix.

### Current Workspace Repo Connection Status (Observed in Code & Live `/bootstrap`)
| `gameId` | Title | Workspace Integration Status | Live `/v1/public/games/:id/bootstrap` AdMob State |
| :--- | :--- | :--- | :--- |
| **`carrom_clash_021`** | Carrom Clash | Connected (`EssPlatformCoreClient` + `AdMobManager`) | `bibleVersion: 2`, **9 placements**, live Android & iOS production IDs. |
| **`inkclash_001`** | InkClash | Partially connected (`EssPlatformCoreClient` + `AdMobManager`) | `bibleVersion: 1`, **0 placements**, live Android IDs, iOS Google Test IDs (`3940256099942544`). Note: client skips remote policy until `bibleVersion >= 2`. |
| **`block_grid_011`** | Block Grid Zen | Partially connected (`EssPlatformCoreClient` + `AdMobManager`) | `bibleVersion: 1`, **0 placements**, live Android IDs, iOS Google Test IDs. Note: client skips remote policy until `bibleVersion >= 2`. |
| **`flipora_022`** | Flipora | Wired via `FliporaPlatformBridge.cs` (`EssPlatformHub.Boot`) | `bibleVersion: 1`, **6 placements**, Android & iOS both Google Test IDs; `flipora.emperorsmartsolutions.com` DNS not yet live. |

*(Any additional apps built independently by external developers in Play Console must integrate `EssPlatformHub` / `/bootstrap` + `/v1/telemetry/events` and register a manifest in `registry/games/` to appear and be controlled here.)*
