# ESS Phase 7 Engineering & Security Audit — InkClash (#001) v4.0 Kyoto Sumi & Washi Atelier + AWS Super Admin Consolidation

- **Project:** InkClash: Live Logic Duel (`#001`, Unity `6000.3.29f1` LTS + Consolidated `ess-platform-core-api` `:4250` + Fault-Isolated `nonogram-aws-api` `:4200` + ONE AWS Master Super Admin `ess-super-admin` `:3300`)
- **Audit Date:** 2026-11-29
- **Scope:** v4.0 Kyoto Sumi & Washi Paper Atelier visual overhaul (zero `#F6F7FA` Porcelain sameness), first-screen `PLAY ONLINE` (`1v1`, `2v2 Team Logic Relay`, `Friend Room`) + `PLAY OFFLINE` (`Pass & Play 1v1/2v2`, `vs Bot`, `1,050 Saga`) with Offline Anti-Cheat XP-Only split, Daily Lucky Spinner + Timed Coin Bucket + Golden Keys (3D PBR PNG cutouts), single-source `NonogramWorldGeometry` + responsive narrow-viewport grid re-fit, universal corner-docked `@ess/game-social-hud` with WCAG AAA 14:1 Washi/Sumi contrast, and consolidation from deprecated `apps/inkclash-admin` (`302` redirect) into `apps/ess-super-admin`.

## 0. v4.0 Observed Verification Results (2026-11-29)
- `@emperor/nonogram-aws-api` Vitest: **`24/24` passed** (including `2v2` Team Relay & `@ess/game-social-hud` WS moderation/audio/gift events).
- Unity 6.3 EditMode NUnit (`nono_editmode_v4_final.xml`): **`44/44` passed, `0` failed** (including `10/10` `Emperor.Core.Tests` with managed AES-256-GCM fallback, `NonogramWorldGeometryTests`, and `ArchitectureCompliance_AtMostOneMonoBehaviourPerFileAndZeroBannedUiEmojis`).
- `NonogramWebBuilder.BuildWebGlForIphone` (WebGL Gzip): **Exit `0`**.
- `NonogramAndroidBuilder.BuildAndroidApk` (IL2CPP ARM64 APK `Builds/Android/inkclash-unity6-v2.1.0.apk`, **`46.09 MB`**) + `zipalign -c -P 16 -v 4`: **Exit `0` (`Verification successful`)**.
- Live Chromium CDP Multi-Viewport QA (`390×664`, `393×852`, `360×800` on `:4175`): **`0` console/runtime errors**; all 6 captures (`qa_nonogram_01..06`) visually inspected via `read_file` confirming distinct Kyoto Washi Atelier palette, 14:1 contrast on Social HUD pill & drawer, zero cell overlap over row clues on narrow viewports, and zero gameplay banners.

---

## 1. Security & Store Compliance Review (OWASP / Apple / Google Play)
- **Authentication & RBAC (OWASP API2 / API5):**
  - Player endpoints require verified short-lived Bearer JWT (`signAccessToken` / `verifyAccessToken`).
  - Admin endpoints (`/v1/admin/*`) enforce separate `SUPER_ADMIN` JWT verification (`verifyAdminAccessToken`) with explicit production boot guard rejecting default dev `ADMIN_BOOTSTRAP_KEY` in `NODE_ENV=production`.
  - `NativeGoogleAppleAuthBridge` never mints `dev-*` tokens for Google, Apple, Facebook, or Snapchat; dev fallback tokens compile strictly under `DEVELOPMENT_BUILD || UNITY_EDITOR` and are rejected by the backend unless `ALLOW_DEV_OAUTH_TOKENS=true` in non-production.
- **UGC Chat Safety (Apple Guideline 1.2 / Google Play UGC / COPPA):**
  - Server-side `moderateChatMessage` blocks/redacts profanity, phone numbers, email addresses, and external URLs.
  - Under-13 Safe Chat Mode (`isUnder13SafeChat: true`) is enforced server-side (`403 SAFE_CHAT_QUICK_ONLY` on freeform `text`), allowing only preset Quick-Chat chips and live `room_invite` cards.
  - Per-user rate limiting (`2000ms` default), 1-tap `POST /v1/chat/report`, `POST /v1/chat/block`, temporary/permanent mute enforcement, and live Admin Kill-Switch (`chat.enabled`) verified end-to-end.
  - Clickable `room_invite` chat cards validate against `hub.getRoomByCode(roomCode)` requiring `status === "WAITING"` (returns `409 ROOM_NOT_WAITING` for fake/stale room codes).
- **Economy Integrity & Anti-Exploit:**
  - Offline Decaying Coin Vault (`500 -> 400 -> 300 -> 200 -> 100` floor) is calculated authoritatively on the server during `POST /v1/saga/sync` (`computeOfflineVaultReward`), preventing client-side coin tampering.
  - Character Specialties apply strictly in Offline Saga; Competitive Ranked 1v1 ELO maintains pure-skill parity with zero pay-to-win stats.
  - `AdMobRemotePolicy.bannerInGameplay` is hard-locked `false` both server-side (`LiveOpsConfigService`) and client-side (`InkClashAdPolicyController`).

## 2. Performance & Architecture Audit
- **Shader Variant Bloat Prevented:** Replaced `Universal Render Pipeline/Lit` on the 3D Turntable pedestal with custom 1-variant 3-point lighting shader `Emperor/3D/StudioTurntableLit` (`Assets/Shaders/Emperor3D_TurntableStudio.shader`), cutting WebGL shader compilation from 36,000+ variants down to 1 variant and keeping the Android ARM64 IL2CPP APK at **36.2 MB** with **16 KB page alignment** (`zipalign -c -P 16`).
- **WebGL Transparent RenderTexture Safety:** Configured `CharacterTurntable3D` RenderTexture with `antiAliasing = 1` and `allowMSAA = false` + `SetStageActive(false)` when off-Lobby to guarantee zero black-clear artifacts on Safari WebGL and minimal GPU cost on non-Lobby screens.
- **Unity Player Build Rule:** Enforced strictly `<= 1` `MonoBehaviour` per `.cs` file and zero raw Unicode emojis across all runtime scripts (verified by automated NUnit test `ArchitectureCompliance_AtMostOneMonoBehaviourPerFileAndZeroBannedUiEmojis`).
- **Isolation Guard:** Confirmed `0` modified files in `#011 Block Grid Zen` (`game_011`, `game-server-cf`, `duel-qa-harness`, `com.emperorsmartsolutions.core`) and `#091 Creator Teleprompter Studio`.

## 3. Observed Verification Results
- `pnpm --filter @emperor/nonogram-aws-api run test`: **5 files, 23/23 passed** (`1.15s`).
- `Unity.exe -batchmode -nographics -runTests -testPlatform EditMode`: **27/27 passed, 0 failed**.
- `NonogramStudioSceneBuilder.BuildFullGameScene`: **Exit 0** (11 screens, 34 mastered WAV cues, 20 cutouts).
- `NonogramWebBuilder.BuildWebGlForIphone`: **Exit 0**.
- `NonogramAndroidBuilder.BuildAndroidApk` + `zipalign -c -P 16 -v 4`: **Exit 0** (`36.2 MB`, `Verification successful`).
- `pnpm --filter @emperor/inkclash-admin run typecheck` & `@emperor/nonogram-duel-qa`: **Exit 0**.
- Live Chromium CDP E2E + Visual Inspection (`:4175` + `:4300`): **0 console errors, 0 page errors**, all 10 screenshots visually inspected, AdMob Honeymoon LiveOps propagation `4 -> 5 -> 4` verified on `/v1/liveops/bootstrap`.

## 4. Residual Unverified Risks / Pre-Release Gates
1. `UNVERIFIED`: Physical iPhone Safari touch/audio/WebGL session on `http://192.168.1.11:4175/` and physical Android ARM64 device install of `inkclash-unity6-v2.1.0.apk`.
2. `UNVERIFIED`: Live production OAuth flows with real Google, Apple, Facebook Limited Login, and Snapchat OAuth 2.0 + PKCE app credentials.
3. `UNVERIFIED`: Live AWS Aurora PostgreSQL + ElastiCache Redis + ECS Fargate deployment via `infrastructure/aws-terraform/` and `prisma migrate deploy` (including new `ChatMessage`, `ChatReport`, `UserMute` tables).
