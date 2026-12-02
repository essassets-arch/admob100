---
name: unity-playstore-release
description: >-
  End-to-end Unity 6 (6000.x) Android Play Store packaging, GameActivity manifest,
  AdMob/UMP native bridge hardening, signed AAB build, merged-manifest verification,
  and Google Play Console release runbook. Use whenever configuring AndroidManifest.xml,
  mainTemplate.gradle, AdMob Android plugins, building release AAB/APK bundles, or
  debugging Android Play Store startup crashes.
---

# Unity 6 Android & Google Play Store Release Runbook (`admob100`)

Use this skill for all 100 Unity 6 (`6000.x`) Android games in `admob100`.

## 1. Golden `AndroidManifest.xml` for Unity 6 `GameActivity` + AdMob
When `Application Entry` is `GameActivity` (`androidApplicationEntry: 2`), `UnityPlayerGameActivity` extends `androidx.appcompat.app.AppCompatActivity`. Any custom `Assets/Plugins/Android/AndroidManifest.xml` **MUST** include all four required elements:

- `<application android:hardwareAccelerated="true" ...>` (required for AdMob WebViews; let Unity manage the activity-level attribute).
- `<activity android:name="com.unity3d.player.UnityPlayerGameActivity" android:theme="@style/BaseUnityGameActivityTheme" android:exported="true" android:launchMode="singleTask">`
- `<meta-data android:name="unityplayer.UnityActivity" android:value="true" />`
- `<meta-data android:name="android.app.lib_name" android:value="game" />`
- Do **not** set deprecated `package="..."` on `<manifest>` or conflicting `android:extractNativeLibs="false"` (AGP 8 + Unity manage both).

## 2. Golden `mainTemplate.gradle` (16KB Compliant + Zero `CXX1212`)
- Always start from Unity's installed template (`<UnityDir>\Editor\Data\PlaybackEngines\AndroidPlayer\Tools\GradleTemplates\mainTemplate.gradle`).
- Keep `apply from: '../shared/common.gradle'` and `**DEFAULT_CONFIG_SETUP**` intact so Swappy uses `c++_shared`.
- Add 16KB-aligned AdMob + UMP dependencies:
  - `implementation 'com.google.android.gms:play-services-ads:23.6.0'`
  - `implementation 'com.google.android.ump:user-messaging-platform:3.1.0'`

## 3. Native Java AdMob/UMP Bridge Safety
Every static method in `<Game>AdMobBridge.java` MUST:
- Check `activity != null && !activity.isFinishing() && !activity.isDestroyed()` before UI/view/ad operations.
- Wrap `UserMessagingPlatform`, `MobileAds.initialize`, `AdView.loadAd`, `InterstitialAd.load`, `RewardedAd.load`, `ad.show`, and `setBannerVisible` in `try { ... } catch (Throwable t)` so Play Services or OEM issues never crash the game.
- Enforce Google Test Ad Unit IDs automatically whenever `Application.isEditor || Debug.isDebugBuild`.

### 3b. Native AdMob SSV, Real Impressions, Retry Backoff & Banner Safety
- **Exponential Retry Backoff:** Retry failed interstitial/rewarded loads with capped backoff (`5s → 15s → 30s`) rather than tight loops or giving up permanently.
- **Server-Side Verification (SSV):** Expose `showRewardedWithSsv(userId, customData)` setting `ServerSideVerificationOptions` on `RewardedAd` before `show()`, and pass `(userId, placementTag)` from `AdMobManager.ShowRewardedAd(cb, ssvUserId, ssvCustomData)`.
- **Real Impressions Only:** Never emit `AD_IMPRESSION` telemetry when toggling banner visibility; forward exclusively from real `AdListener.onAdImpression()` / `FullScreenContentCallback.onAdImpression()` via `OnNativeAdImpression(format)`.
- **Zero-Overlap Adaptive Banners:** Measure native banner height post-layout (`view.post` + `OnLayoutChangeListener` + `WindowInsets` bottom system bar inset) and push `OnNativeBannerHeightPx` to Unity `SafeAreaFitter` + non-clickable bottom safety strip. Hide banners whenever `IsGameplayActive || IsModalOverlayOpen`.
- **Post-Result Acknowledgement Interstitials:** Defer `RecordCompletedMatchAndTryShowInterstitial()` strictly until the player taps out of the Victory/Result screen (`CLUB LOUNGE` / `NEXT` / `REMATCH`) — never before the player reads their score. Skip Match 1, enforce `>= 180s` cooldown and `>= 120s` post-rewarded suppression.

## 4. Signed `.aab` Build & Mandatory Verification Gate
1. **Keystore Hygiene:** Keep permanent Play Upload Keystore strictly outside Git (`~/.ess-vault/<game>_upload.jks`), pass credentials only via environment variables (`*_KEYSTORE_PATH`, `*_KEYSTORE_PASS`, `*_KEY_ALIAS`, `*_KEY_PASS`), and never print secrets.
2. **Windows Unity Batch Build Gotcha:** In PowerShell, invoke `Unity.exe -batchmode -nographics -quit ...` via `Start-Process -Wait -PassThru -NoNewWindow` (direct `& Unity.exe` detaches immediately without waiting for completion).
3. **Pre-Build Hard Gate:** Call `ValidateAndroidManifestOrThrow()` inside the Android build script before `BuildPipeline.BuildPlayer`.
4. **Post-Build Verification (Before Every Play Upload):**
   - Inspect `Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/intermediates/bundle_manifest/release/processApplicationManifestReleaseForBundle/AndroidManifest.xml` and assert:
     - incremented `versionCode` & `versionName`
     - `android:theme="@style/BaseUnityGameActivityTheme"`
     - `android.app.lib_name` = `"game"` and `unityplayer.UnityActivity` = `"true"`
     - `com.google.android.gms.ads.APPLICATION_ID` matches the game's AdMob App ID
   - Run `jarsigner -verify <Game>.aab` and confirm `jar verified.`.
   - When a physical Android device is connected (`adb devices`), install & launch an `.apk` and verify `0` `FATAL EXCEPTION` entries in `adb logcat`.

### 4b. Automated 15-Point Hard Pre-AAB Release Gate
Before uploading ANY Android `.aab` to Google Play, execute the automated gate script:
```powershell
powershell -ExecutionPolicy Bypass -File "scripts/release/PreAabReleaseGate.ps1" -GameDir "unity\games\<game_folder>"
```
Verify all 15 gates pass: backend tests, live pod health, 0 URP-locked shaders on Built-in pipeline, 7 source manifest tokens, 3 launcher icon sources, `>= 4` rewarded ad sites, canonical telemetry events, 0 Unicode emojis, bumped `versionName`/`versionCode`, signed `.aab` build, `6/6` merged `bundle_manifest` invariants, `jarsigner -verify`, `>= 24` icon mipmaps, Win64 QA harness present, and `PlayStoreReady/<Game>_vX_bY_VERIFIED.aab` + `release_gate_receipt.json` emitted.

## 5. Google Play & AdMob Live Checklist
- Store Settings Website = root domain serving `https://<root-domain>/app-ads.txt` (`200 OK`, `text/plain`).
- Privacy Policy + Data Safety Account Deletion URLs verified live (`200 OK` HTTPS).
- **In-App Account & Data Deletion:** Include a dedicated **Delete Account & Data** confirmation modal inside Settings calling `DELETE /v1/auth/account` (erasing OAuth links, avatars, leaderboards, revoking refresh tokens, disconnecting WS, and resetting local save) — never rely solely on an external web link.
- **UMP Privacy Options Button:** Expose an **Ad Privacy** button in Settings wired to `AdMobManager.OpenPrivacyOptionsForm()`.
- **Platform Sign-In Hygiene:** Wrap Sign in with Apple UI in `#if UNITY_IOS || UNITY_EDITOR` so Android builds never render non-functional Apple login buttons.
- **AdMob SSV Console Verification:** Configure each Rewarded Ad Unit's SSV callback URL (`https://<game-host>/v1/admob/ssv-callback`) and verify Google ECDSA signature checks pass.
- Target Audience = `13+` (unless built specifically for Families/COPPA AdMob compliance).
- After Google Play approval, link the live Play Store listing inside **AdMob → App settings → App store**.
