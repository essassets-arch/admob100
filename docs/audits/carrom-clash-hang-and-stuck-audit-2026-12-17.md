# Carrom Clash (`carrom_clash_021`) — Forensic Hang, ANR, Memory & Softlock Audit (`2026-12-17`)

- **Target Android Release Prepared:** `v1.0.15` (`versionCode = 16`, `Builds/PlayStoreReady/CarromClash_v1.0.15_b16_VERIFIED.aab`, `73.31 MB`, `jarsigner` verified, `15/15` `PreAabReleaseGate.ps1` gates passed)
- **Live Play Store Production Context:** `v1.0.14` (`versionCode = 15`) is live on Google Play, so Play Console forbids reusing `versionCode = 15`; this release advances Android to `v1.0.15` (`16`) while leaving `iOS 1.0.12 (5)` undisturbed.

---

## 1. Root-Cause Findings & Implemented Fixes

### A. Native Android / iOS Bridges, WebView Hardware Acceleration & ANR Prevention
1. **Unity 6 `unityLibrary` `hardwareAccelerated="false"` override (`CarromAndroidBuilder.cs`, `PreAabReleaseGate.ps1`):**
   - *Cause:* Unity 6 forces `android:hardwareAccelerated="false"` onto `UnityPlayerGameActivity` inside generated `unityLibrary/src/main/AndroidManifest.xml`, forcing slow CPU software rasterization in AdMob/Unity Ads Banner WebViews.
   - *Fix:* `CarromFirebaseGradlePostProcessor.OnPostGenerateGradleAndroidProject` now rewrites `"false"` -> `"true"` during Gradle export, and `PreAabReleaseGate.ps1` Gate 11 hard-blocks any merged `bundle_manifest` containing `android:hardwareAccelerated="false"`.
2. **Android AdMob / Unity Ads JNI Churn & Threading (`EssAdMobBridge.java`, `CarromAdMobBridge.java`, `AdMobManager.cs`, `EssPlatformHub.cs`):**
   - *Cause:* Unfiltered activity callbacks, unconditional `WindowInsets` / `OnLayoutChangeListener` JNI posts back to Unity, off-main-thread Unity Ads proxy callbacks, missing rewarded in-flight locks, eager visible ad containers, and uncached `AndroidJavaClass` lookups.
   - *Fix:* Added strict `sTrackedActivityClassName` lifecycle callbacks + pending `MAIN_HANDLER` cleanup; deduplicated `sLastReportedBannerPx` and layout bounds deltas; kept hidden ad containers `View.GONE`; marshaled every Unity Ads proxy callback onto `MAIN_HANDLER`; added cooldown-gated retry recovery (`15s` init / `45s` reload); enforced single-flight `sRewardedInFlight` + `AdMobManager` `3s` focus-return / `75s` rewarded watchdog; cached `AndroidJavaClass`; and replaced `CarromAdMobBridge.java` with a thin forwarding shim.
3. **iOS Bridges, Firebase Analytics UI-Thread ANR, Auth Races & Release ProGuard (`EssAdMobBridge.mm`, `CarromGoogleAuthBridge.java`, `CarromIosAuthBridge.mm`, `CarromFirebaseAnalyticsBridge.java`, `CarromAnalytics.cs`, `proguard-user.txt`):**
   - *Fix:* Guarded `EssTopViewController()` and `CarromKeyWindow()` against `isBeingDismissed`; dispatched iOS ad delegates by `[ad isKindOfClass:...]` instead of mutable booleans; enforced single-flight `IN_FLIGHT` + `cancelInFlight()` on Android Credential Manager and prior session cancellation on iOS; offloaded `FirebaseAnalytics` initialization and `logEvent` onto a daemon `EXECUTOR` with cached JNI refs; added `proguard-user.txt` (`-keep class com.emperorsmartsolutions.** { *; }`).

### B. WebSocket Hangs, HTTP Refresh Races & Local Persistence
1. **Unbounded `ClientWebSocket` Operations & Reconnect Loops (`CarromDuelSocket.cs`, `LiveDuelWebSocketClient.cs`):**
   - *Fix:* Bounded `ConnectAsync` (`10s`) and `CloseAsync` (`1.5s` + `Abort()` fallback); invoked `EnqueueDropOnce` *before* teardown on keepalive expiry; serialized outgoing frames cleanly; added session generation checks; reset reconnect attempts cleanly on explicit connect; and deferred URL-empty reconnect retries by `2s`.
2. **HTTP Refresh Races, Storage Churn & Avatar/JSON Guards (`CarromAwsClient.cs`, `CarromSaveStore.cs`, `CarromAvatarLoader.cs`, `EssPlatformCoreClient.cs`, `CarromBuildConfig.cs`):**
   - *Fix:* Serialized concurrent token refreshes (`_isRefreshing`/`_lastRefreshSucceeded`) and cleared invalid tokens on `401/403`; escaped `\r`/`\n`/`\t`; skipped duplicate `PlayerPrefs.Save()` flushes via `_lastSavedJson`; bounded `RemoteSpriteCache` (`48` FIFO entries + texture cleanup) with null UI target guards; added `MaxDepth = 64` + `\uXXXX` validation in `MiniJsonCodec`; fixed `ExtractQueryParam` `Split('=', 2)`.

### C. Gameplay Physics, 3D Memory Leaks, UI Frame Churn & Match Softlocks
1. **Crowded Baseline & Center-Spiral Dead-Ends (`CarromEngine.cs`, `carromEngine.ts`):**
   - *Fix:* Added a `2,500`-step fine striker slide sweep (`800` iterations) and expanded center-return spiral placement to `32` rings in bit-parity across C# and TypeScript.
2. **Per-Frame UI Allocations & 3D Leaks (`StudioCardSurface.cs`, `CarromSafeAreaFitter.cs`, `CarromSwipeCarousel.cs`, `TactileBevelButton.cs`, `CarromLuckyWheelView.cs`, `CarromSoundStudio.cs`, `CarromTabletop3D.cs`):**
   - *Fix:* Early-out `StudioCardSurface.Configure()` on matching values; throttled WebGL safe-area JS reads (`0.25s`); dirty-gated stationary carousels; guarded transient `< 0.98` button rest scales; cleared spinner state in `OnDisable()` + freed wheel textures in `OnDestroy()`; deferred secondary audio clip decoding across startup frames; fixed `CarromTabletop3D` touch-loss aim deadlock, tracked/destroyed `_spawnedPieceMaterials` (`61+`/match), switched to `sharedMaterial`, cleared `_mpb`, and skipped idle piece shine updates.
3. **`CarromClashApp.cs` Online Match & Modal State:**
   - *Fix:* Eliminated per-frame HUD clock-pill `Configure()` and VS radar `GetComponent<Image>()` churn; added `OnApplicationPause` timestamp capture and WS `OnConnected` VS re-queue; tracked `_lastServerTurnNumber`/`_lastServerShotCount`; drained `_pendingRemoteShots` in `while`-loops; handled `ROOM_EXPIRED`/`ROOM_NOT_FOUND` cleanly; enforced `forceServerStrikerPos: true` on rejected shots; preserved pending `MATCH_FINISHED` across `_vsMatchLocked`; switched rematch/force-update modals to `SetModalVisible`; and guarded Lucky Wheel callbacks + OAuth polling coroutines with `finally`.

### D. Node.js Server Stalls & Matchmaking Races (`services/carrom-aws-api`)
1. **Non-Blocking Bot Lookahead (`carromBotBrain.ts`):**
   - *Fix:* Added `computeSmartBotShotAsync` yielding via `setImmediate` between Tier 3–5 physics simulations so parallel WebSocket tables never stall on one bot's turn, while keeping clean non-foul candidates strictly ahead of fouls.
2. **WebSocket Room & Rematch Integrity (`carromGateway.ts`):**
   - *Fix:* Guarded `enqueueClient` with `enqueueGen` + post-`await` validation so rapid double `JOIN_QUEUE` never self-matches; added `rematchLock` preventing concurrent debit races; emitted explicit `ROOM_EXPIRED` on `SUBMIT_SHOT` to finished rooms; wrapped `store.settleMatch` in `try/catch` so `MATCH_FINISHED` always delivers; cleared empty queue buckets; and preserved brief Victory-screen disconnect recovery before tearing down finished rematch rooms.

---

## 2. Post-Edit Verification Results

| Check | Command / Harness | Observed Result |
| :--- | :--- | :--- |
| `@emperor/carrom-aws-api` Vitest + `tsc` | `pnpm --filter @emperor/carrom-aws-api test` & `build` | **6 files / 42 tests passed**, `tsc` exit code `0` (includes double `JOIN_QUEUE`, async bot planner, `ROOM_EXPIRED` shot guard, brief `FINISHED` reconnect rematch) |
| `@emperor/ess-platform-core-api` Vitest | `pnpm --filter @emperor/ess-platform-core-api test` | **3 files / 10 tests passed** |
| Unity EditMode Suite | `Unity.exe -batchmode -runTests -testPlatform EditMode -testFilter "Emperor.CarromClash.Tests;Emperor.Core.Tests"` | **74 / 74 passed**, `0` failed, `0` skipped |
| Win64 Visual QA Build & Capture | `CarromAndroidBuilder.BuildWin64QaRunner` + `CarromQaRunner.exe -qaCaptureDir=...` | Exit code `0`, **31 PNG screenshots captured** (`01_lobby`, `06_gameplay_3d_hud`, `09_victory_podium`, `15_lucky_spin_modal`, `26_lobby_hindi`, `28_lobby_arabic_rtl` visually verified via `read_file`) |
| 15-Point Signed Release Gate | `scripts/release/PreAabReleaseGate.ps1 -GameDir unity\games\game_021_carrom_clash` | **15 / 15 passed**, **7 / 7 merged manifest invariants** (`android:versionCode="16"`, `android:versionName="1.0.15"`, zero `hardwareAccelerated="false"`), `jarsigner` verified, **26 icon mipmaps**, `CarromClash_v1.0.15_b16_VERIFIED.aab` (**73.31 MB**) |

---

## 3. Remaining External Operational Steps
1. **Deploy Updated `carrom-aws-api` to AWS EC2:** Local `aws --profile ess-prod` SSO session was expired during verification. Refresh via `aws login --profile ess-prod`, then run `powershell -ExecutionPolicy Bypass -File scripts/deploy-aws-survival.ps1` and re-verify `https://carrom.emperorsmartsolutions.com/health`.
2. **Upload `v1.0.15` (`16`) to Google Play Console:** Attach `unity\games\game_021_carrom_clash\Builds\PlayStoreReady\CarromClash_v1.0.15_b16_VERIFIED.aab` (`73.31 MB`) manually in Play Console (`1.0.14 (15)` is already live on Production; Chrome DevTools `upload_file` cannot read `.aab` binary from sandboxed automation).
