# Emperor Smart Solutions (ESS) — Master AI Handover & New App / APK Starter Prompt

> **HOW TO USE THIS DOCUMENT:**
> Whenever you start a brand-new standalone Android APK, iOS app, Unity game, or web game from scratch in a new chat or new repository, **paste or attach this entire file as your first message to the AI** (and fill in the 6 lines in Section 0).
> It gives the AI every architectural law, AWS Platform Core integration endpoint, data storage boundary, visual realism rule, AdMob policy rule, and Play Store zero-crash gate used across the Emperor Smart Solutions `AdMob100` empire.

---

## 0. New App Brief (Fill In Before Handing To AI)

- **App / Game Name:** `<e.g., Ludo Royal Clash>`
- **Unique `gameId`:** `<slug_nnn, e.g., ludo_royal_023>`
- **Android Package / Bundle ID:** `com.emperorsmartsolutions.<slug>`
- **Category / Engine:** `<Unity 6.3 (6000.3.x) | Flutter | React Native | WebGL>`
- **Mode Architecture:** `<Mode A: Platform Core Only (Single-Player / Casual / Utility) | Mode B: Isolated Real-Time Multiplayer Pod + Platform Core>`
- **Target Visual World Theme:** `<Describe bespoke tactile visual theme — MUST be visually distinct from Carrom Clash (Royal Arcade Sapphire) & InkClash Nonogram (Sunlit Kyoto Washi)>`

---

## 1. Where All Data Lives (Our Live AWS Empire Architecture)

Do **NOT** invent a separate random Firebase/Supabase/custom admin backend unless explicitly instructed. Every ESS app plugs into **ONE unified AWS Platform Core + Master Super Admin**:

### Live Production AWS Infrastructure (`aws-prod-survival`, `ap-southeast-2` Sydney)
- **Host:** Single hardened ARM64 EC2 (`t4g.small`, Static IP `13.54.107.62`) running Docker Compose + **Caddy 2.9 Auto-HTTPS** (Let's Encrypt TLS). Only TCP ports `80` and `443` are public — SSH (`22`), PostgreSQL (`5432`), and Redis (`6379`) are completely closed to the internet (managed strictly via AWS SSM Session Manager).
- **Root Domain & `app-ads.txt` (Hostinger DNS):** `https://emperorsmartsolutions.com/app-ads.txt` (`google.com, pub-9661048212416719, DIRECT, f08c47fec0942fa0`).
- **Live Endpoints:**
  - **ONE Master Super Admin Dashboard:** `https://admin.emperorsmartsolutions.com` (`ess-super-admin:3300`)
  - **ONE Shared Platform Core API:** `https://api.emperorsmartsolutions.com` (`ess-platform-core-api:4250`)
  - **Isolated Multiplayer Game Pods:** `https://<game>.emperorsmartsolutions.com` (e.g., `carrom.emperorsmartsolutions.com:4201`, `flipora.emperorsmartsolutions.com:4202`)
- **Permanent Data Storage (PostgreSQL 16 on encrypted `gp3` volume `pg_data`):**
  - Single PostgreSQL cluster (`ess_platform`) with **strict per-service schema isolation**:
    - `?schema=platform_core` — Shared accounts, OAuth identities, Admin RBAC, Game Registry, Live Game Bibles, Wallets, Double-Entry Coin Ledger, Daily Hooks (Spin/Bucket/Chests), Audio Meme Studio, Chat Logs/Reports, Global Bans, Audit Logs, Analytics Events.
    - `?schema=<game_slug>` (e.g., `?schema=carrom_021`) — Isolated per-game tables when a game has its own real-time pod.
- **Fast Ephemeral Cache & Rate Limits (Redis 7, `192 MB` `allkeys-lru`):**
  - Distributed sliding-window rate limits, short-lived single-use OAuth exchange tickets (`60s`), matchmaking / room state coordination. Namespaced strictly as `ess:core:*` or `game:<gameId>:*`.
- **Automated Backups & Disaster Recovery (AWS S3):**
  - Nightly `03:00 UTC` verified gzipped `pg_dump` uploaded with `AES-256` server-side encryption to private versioned S3 bucket (`ess-prod-survival-backups-*`, 30-day rolling retention).
  - Encrypted Terraform remote state in S3 (`ess-prod-tfstate-772530610652`).
- **Local Phone Storage (`Application.persistentDataPath`):**
  - Stores offline settings (sound/music/vibration), offline progress cache, and portable `.essbackup` v2 files encrypted/checksummed locally.
  - **CRITICAL ANTI-CHEAT LAW:** The phone is **NEVER** the source of truth for online coins, gems, trophies, unlocks, or purchases. Offline modes cap Practice XP only; online currency lives strictly inside AWS PostgreSQL `double_entry_ledger`.
- **Enterprise Scale-Up Ready:** `infrastructure/ess-aws-terraform/` already defines our zero-code-change scale-up path to Multi-AZ ECS Fargate + Aurora PostgreSQL + ElastiCache Valkey + CloudFront CDN + WAFv2 once traffic exceeds ~5,000 CCU.

---

## 2. Rule #1 — NEVER Rebuild Shared Systems (Plug Into Platform Core!)

Before writing a single line of backend code, choose the right architecture mode:

- **Mode A — Single-Player Game / Casual Puzzle / Utility App (No Custom Server Needed):**
  Connect your APK directly to `https://api.emperorsmartsolutions.com` (`ess-platform-core-api`). You immediately get Auth, Cloud Profiles, Double-Entry Wallets, Live Game Bible, Remote AdMob Config, Daily Lucky Spinner, Coin Bucket, Win Chests, Push Notifications, Global Ban checks, Analytics, and full Super Admin control with **zero extra AWS servers**.
- **Mode B — Real-Time Multiplayer Game (WebSockets / Authoritative Physics / Card Rooms):**
  Create a lean, fault-isolated `<game>-pod` (Node/Fastify/TS or lightweight WS server) that handles ONLY real-time match rooms and game-specific logic, while syncing heartbeats, bans, settlements, social reports, and offline XP to `PLATFORM_CORE_URL` (`http://platform_core:4250`) signed with `ESS_INTERNAL_SERVICE_KEY`.

### Platform Core Integration Endpoints (`https://api.emperorsmartsolutions.com`)
- **App Startup Bootstrap & Remote Config:**
  - `GET /v1/public/games/:gameId/bootstrap` — Fetches Live Game Bible, feature flags, AdMob policy/unit IDs, and approved audio clips.
  - `GET /v1/public/games/:gameId/remote-config` — Maintenance mode, `minSupportedVersionCode` (force-update gate), event multipliers, announcement banner.
- **Auth & Account Deletion (Play Policy Mandatory):**
  - `POST /v1/auth/guest` / `POST /v1/auth/refresh` / OAuth linking (Google, Apple on iOS, Facebook, Snapchat).
  - `DELETE /v1/auth/account` — Mandatory in-app Account & Data Deletion flow.
- **Retention Hooks & Economy (Server-Authoritative):**
  - `POST /v1/games/:gameId/hooks/spinner/spin` — Server-weighted Lucky Spinner.
  - `GET|POST /v1/games/:gameId/hooks/bucket/*` — Timed Coin Bucket (`3–4h` + `2x` rewarded boost).
  - `GET|POST /v1/games/:gameId/hooks/chests/*` — 4-Slot Win Chests & Golden Keys.
  - `POST /v1/games/:gameId/offline/sync-xp` — Capped offline Practice XP sync (zero unlimited coin minting).
- **Social, Push & Analytics:**
  - `GET|POST /v1/games/:gameId/social/*` — Chat moderation (EN/HI/GU/Hinglish profanity & scam filter), Mute, Report.
  - `POST /v1/push/register` — Register FCM push token (`gameId`, `userId`, `platform`, `countryCode`, `fcmToken`).
- **Internal Pod-to-Core Sync (Mode B Only, authenticated via `x-ess-internal-key`):**
  - `POST /v1/internal/pods/heartbeat`
  - `GET /v1/internal/bans/check`
  - `POST /v1/internal/matches/settle`
  - `POST /v1/internal/social/report`
  - `DELETE /v1/internal/users/:userId`

---

## 3. Step-by-Step Plug-In Checklist for Any New Separate APK / Game

### Step 1: Register Your Manifest (`registry/games/<gameId>.manifest.json`)
Create a manifest file matching this contract so **Super Admin (`admin.emperorsmartsolutions.com`)** automatically discovers your new game and adapts its sidebar tabs to your `capabilities[]`:

```json
{
  "gameId": "your_game_023",
  "registrySlot": "023",
  "displayName": "Your Game Name",
  "shortName": "ShortName",
  "genre": "PUZZLE | PHYSICS_BOARD | CARD_PARTY | ARCADE",
  "engine": "unity6",
  "podService": "your-game-pod",
  "podProdUrl": "https://yourgame.emperorsmartsolutions.com",
  "podLocalUrl": "http://127.0.0.1:4203",
  "worldTheme": {
    "name": "Bespoke Distinct Visual World",
    "bgPrimary": "#0A193C",
    "bgSurface": "#16306B",
    "accentPrimary": "#2EE66B",
    "accentSecondary": "#FFD54F",
    "accentDanger": "#F43F5E",
    "textPrimary": "#FFFFFF"
  },
  "capabilities": [
    "LIVE_GAME_BIBLE",
    "ADMOB_POLICY",
    "RETENTION_HOOKS",
    "LIVE_TABLES",
    "LIVE_CHAT",
    "BOT_MATCHMAKING",
    "ANTI_CHEAT"
  ],
  "defaultBible": {
    "bibleVersion": 1,
    "admob": {
      "enabled": true,
      "bannerInGameplay": false,
      "adFreeFirstNGames": 3,
      "interstitialCooldownSec": 180,
      "interstitialEveryNMatches": 2,
      "suppressInterstitialAfterRewardedSec": 120
    }
  }
}
```

### Step 2: If Mode B (Custom Multiplayer Pod), Wire Into AWS Survival Stack
1. Assign next free local/container port (`:4203`, `:4204`, etc.) and update `docs/ESS_INFRA_REGISTRY.md`.
2. Add ECR repo + service block in `infrastructure/ess-aws-survival/main.tf` with its own isolated schema: `DATABASE_URL=${DATABASE_URL}?schema=<game_slug>`.
3. Add domain block in `/opt/ess/Caddyfile` (`<game>.emperorsmartsolutions.com { reverse_proxy <game>_pod:4203 }`).
4. Add Hostinger DNS `A` record (`<game>` -> `13.54.107.62`, TTL `300`) — Caddy provisions Let's Encrypt HTTPS + `wss://` automatically.
5. Push ARM64 Docker image to ECR and `docker compose up -d <game>_pod caddy`.

### Step 3: Build Independent Project Memory Map Inside the New Repo
Every new project repo MUST create and maintain:
- `AGENTS.md` (stack, exact build/test commands, non-negotiable local boundaries)
- `docs/00-MEMORY-MAP.md` (routes, API/WS contracts, DB tables, single-source constants)
- `docs/01-SCOPE-AND-SOP.md` (locked scope, Non-Goals, acceptance criteria)
- `docs/02-ARCHITECTURE-AND-DATA.md` (directory tree, ER schema, state machines)
- `docs/03-DESIGN-AND-GEOMETRY.md` (visual tokens, UI hierarchy, single-source `WorldGeometry`)
- `docs/04-DECISIONS-AND-FIX-LOG.md` (ADRs + Anti-Loophole Bug Ledger)
- **2-Failure Circuit Breaker:** If any bug or alignment defect fails 2 fix attempts, STOP guessing — inspect the single source of truth, write a failing automated regression test reproducing it, fix the root cause once, verify green, and log it in `04-DECISIONS-AND-FIX-LOG.md`.

---

## 4. Hard Visual Realism, UX & Gameplay Rules (Zero Exceptions!)

1. **Phase 0 Visual Sign-Off First:** NEVER jump straight into full UI code. First lock a bespoke **Visual Direction Spec** (research Top 5–10 category leaders), generate actual 3D studio assets, build an interactive Phase 0 visual showcase board, capture renders, and get user sign-off BEFORE writing full screens.
2. **ZERO Raw Unicode Emojis:** Never render `🪙`, `🏆`, `🔥`, `👑`, `🎁`, `⚡`, `🎯`, etc. anywhere in UI, HUD, emotes, buttons, or notifications.
3. **ZERO Flat Clipart SVGs for Game Art:** All coins, chests, trophies, flames, crowns, avatars, emotes, boards, cards, and pieces MUST be photorealistic studio-lit 3D PBR transparent PNGs (processed cleanly with zero white alpha halos and zero baked-in AI text). Limit thin monochrome vector icons strictly to system utility chrome (back arrow, close `X`, settings gear, sound toggle, share/copy, lock).
4. **Typography & Plain Human Copy:** Strictly `Outfit` (Display), `Plus Jakarta Sans` (UI/Body), and `JetBrains Mono` (Tabular Telemetry). NEVER expose engineering jargon (`JWT`, `Prisma`, `Redis`, `API`, `RBAC`, `AES-256`, `SQLite`) in user-facing UI text. Use pure ASCII (`+/-`, `DEG`, `->`) in static baked TMP SDF fonts to avoid missing glyphs.
5. **Single-Source `WorldGeometry` & 60–120 FPS:** All hitboxes, board coordinates, layouts, and animations MUST read from ONE mathematical `WorldGeometry` class mirrored 1:1 between Client (C#) and Server (TS) with automated unit assertions. Keep resting pieces matte-satin (`_SpecBoost <= 0.30`) with dynamic specular shine strictly during motion.
6. **Mandatory Lobby & Social Standards:** ONE dominant Hero `PLAY` CTA, clear `PLAY ONLINE` (`1v1`/`2v2`/Private Friends) AND `PLAY OFFLINE` (`Pass & Play` / `vs AI Bot`), zero duplicate selector controls, and universal in-match chat/soundboard/gifts with 1-tap Mute & Report.

---

## 5. Hard Security, Economy & AdMob Fortress Laws

1. **Zero Plaintext Secrets:** NEVER commit passwords, API keys, OAuth secrets, `.jks` keystores, `.terraform/`, or `terraform.tfstate*` into Git or Markdown docs. Store local keystores/credentials in `C:\Users\SYSTEM3\.ess-vault\` and cloud secrets in AWS Secrets Manager / KMS SSM.
2. **Server-Authoritative Economy & Financial Locks:** All coin/gem/reward mutations run inside PostgreSQL ACID transactions with `SELECT ... FOR UPDATE`, integer `BIGINT` minor units (never floats), DB `CHECK` constraints, and unique `idempotencyKey`.
3. **Authoritative Turn & Bot Timers (Multiplayer):** Always broadcast server `turnDurationMs` & `turnRemainingMs`; cancel ALL pending bot aim/action timers on every turn transition; always guard shots against stale `turnNumber` and `activeSeat`; provide a guaranteed-safe fallback shot so bots never stall.
4. **Policy-Safe AdMob (`bannerInGameplay = false` HARD-LOCKED):**
   - ZERO banner ads during active gameplay or while ANY modal is open.
   - NEVER show a post-match interstitial before the player sees and explicitly clicks out of the Victory/Result screen (`HOME` / `REMATCH` / `NEXT`).
   - Skip Match 1 interstitials, enforce `>= 180s` interstitial cooldown and `>= 120s` suppression after any rewarded video.
   - Always pass `ServerSideVerificationOptions` (`userId`, `customData`) on rewarded ads and verify Google ECDSA-SHA256 SSV callbacks server-side before minting rewards.
   - Always initialize Google UMP Consent first, expose an **Ad Privacy (UMP)** button in Settings, and keep `#if UNITY_IOS || UNITY_EDITOR` around Apple Sign-In UI.
5. **Google Play Privacy Essentials:** Every app MUST ship with an in-app **Delete Account & Data** confirmation flow (`DELETE /v1/auth/account`), public Privacy Policy URL (`/privacy`), and Data Deletion URL (`/account-deletion`).

---

## 6. Unity 6 (6000.x) Android Play Store Zero-Crash Build Checklist

Before exporting ANY Android `.aab` or `.apk`:
- [ ] **Unity 6 `GameActivity` Manifest Invariant:** `Assets/Plugins/Android/AndroidManifest.xml` MUST preserve `android:theme="@style/BaseUnityGameActivityTheme"`, `<meta-data android:name="android.app.lib_name" android:value="game" />`, `<meta-data android:name="unityplayer.UnityActivity" android:value="true" />`, and `android:hardwareAccelerated="true"` on `<application>`.
- [ ] **Unity 6 `mainTemplate.gradle` Invariant:** Keep `apply from: '../shared/common.gradle'` and `**DEFAULT_CONFIG_SETUP**` (prevents `CXX1212` Swappy STL failures).
- [ ] **Pipeline-Safe Shaders & Strip Safety:** Zero `GameObject.CreatePrimitive` in runtime code (causes `MeshCollider` stripped errors); zero URP-locked shaders if running Built-in RP; pre-include custom shaders in `GraphicsSettings.asset`.
- [ ] **Permanent Upload Keystore:** Sign with a permanent `.jks` stored in `C:\Users\SYSTEM3\.ess-vault\` via environment variables (never lost debug keys, never committed to Git).
- [ ] **16KB Android 15/16 Page Alignment + IL2CPP ARM64:** Build IL2CPP `ARM64` (+ `ARMv7` if required), target latest Play API level (`API 35/36`), minSdk `25+`.
- [ ] **Pre-Upload Automated Verification Gate:**
  1. Run backend unit/integration/security tests (report exact pass/fail counts — NEVER fabricate!).
  2. Run Unity EditMode NUnit tests (`0` failures, `0` console errors).
  3. Capture & visually inspect desktop/mobile GPU screenshots across EVERY screen & modal (check clipping, overlaps, contrast, alpha halos, missing glyphs).
  4. Assert merged `bundle_manifest/.../AndroidManifest.xml` contains all Unity 6 `GameActivity` tags + real AdMob App ID + correct `versionCode`, and verify signature via `jarsigner -verify`.
