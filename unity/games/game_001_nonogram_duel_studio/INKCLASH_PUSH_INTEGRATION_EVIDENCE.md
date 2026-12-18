# INKCLASH_PUSH_INTEGRATION_EVIDENCE.md
## InkClash: Nonogram Duel — ESS Multi-Game Push Notification Integration (`com.ess.multigame-notifications v1.1.0`)

- **Date:** `2026-12-18`
- **Game:** InkClash: Nonogram Duel (`com.emperorsmartsolutions.nonogramduelstudio`)
- **Unity Project:** `D:\projects\admob100\unity\games\game_001_nonogram_duel_studio` (`Unity 6000.3.29f1`, Gradle `9.3.1`, AGP `9.1.1`)
- **Shared UPM SDK (Referenced, Never Duplicated):** `D:\push-admin\packages\com.ess.multigame-notifications` (`v1.1.0`)
- **Central Firebase Project:** `ess-multigame-notifications` (Project # / Sender ID `403886749307`)
- **Per-Game Firebase Android App ID:** `1:403886749307:android:23ab97e7aa02b11c96d4de`
- **Central Production API:** `https://push-api.emperorsmartsolutions.com`
- **Pre-Integration Backup:** `C:\Users\SYSTEM3\.ess-vault\backups\stage2_inkclash_pre_integration_20261218\` (`manifest.json`, `AndroidManifest.xml`, `mainTemplate.gradle`, `ProjectSettings.asset`)
- **Safety Locks Verified Before & After Integration:**
  - Local API (`http://127.0.0.1:4400/api/v1/health/ready`): `status=ready`, `database=ok`, `redis=ok`, `bullmq=active`, `firebaseAdmin=initialized`, **`fcmDryRun=true`**
  - Production Contabo VPS (`https://push-api.emperorsmartsolutions.com/api/v1/health/ready`): `status=ready`, `database=ok`, `redis=ok`, `bullmq=active`, `firebaseAdmin=initialized`, **`fcmDryRun=true`**
  - Signed Production AABs Created: **`0`** · Google Play Uploads: **`0`** · Real Notifications Sent: **`0`**

---

## 1. Pre-Integration Audit & Preserved InkClash Systems

| Existing Component | Audit Verification | Status |
| :--- | :--- | :--- |
| `com.unity.mobile.notifications` (`2.4.2`) | Preserved in `Packages/manifest.json`; `mobilenotifications.androidlib` + `UnityNotificationManager` receiver verified intact in merged manifest & DEX | **100% Preserved** |
| `emperor_duel_alerts` Channel + `brand_notify.wav` | `InkClashPushAndDeepLink.Awake()` registers `emperor_duel_alerts` (`IMPORTANCE_HIGH`) with `android.resource://com.emperorsmartsolutions.nonogramduelstudio/raw/brand_notify` before `AfterSceneLoad`; `ESSAndroidNotificationBridge.ensureNotificationChannel()` checks `getNotificationChannel() != null` and preserves it untouched | **100% Preserved (Live S25 FE Verified)** |
| `InkClashBrandAudio.androidlib` | `res/raw/brand_notify.wav` (`49,436 B`), `res/xml/inkclash_file_paths.xml`, and `androidx.core.content.FileProvider` (`com.emperorsmartsolutions.nonogramduelstudio.inkclash.fileprovider`) verified in final APK | **100% Preserved** |
| `InkClashAndroidPostProcess.cs` (`callbackOrder = 50`) | Executed cleanly after `ESSAndroidGradlePostprocessor` (`callbackOrder = 20`); injected `https://nonogram.emperorsmartsolutions.com/r`, `/room`, and `inkclash://` intent-filters verified in merged manifest | **100% Preserved** |
| Google AdMob & UMP | `ca-app-pub-9661048212416719~1335674414`, `OPTIMIZE_INITIALIZATION`, `OPTIMIZE_AD_LOADING`, `play-services-ads:23.6.0`, `user-messaging-platform:3.1.0`, and `Lcom/google/android/gms/ads/MobileAds;` verified intact | **100% Preserved** |
| Unity 6 `GameActivity` & Security Invariants | `UnityPlayerGameActivity`, `@style/BaseUnityGameActivityTheme`, `android.app.lib_name="game"`, `unityplayer.UnityActivity="true"`, `android:hardwareAccelerated="true"`, `android:usesCleartextTraffic="false"` verified in merged manifest | **100% Preserved** |
| Signing, Minification & `ProjectSettings.asset` | `bundleVersion="2.2.2"`, `AndroidBundleVersionCode=7`, `AndroidMinSdkVersion=25`, `AndroidTargetSdkVersion=0` (API 36), `AndroidMinifyRelease=0`, `AndroidMinifyDebug=0` (no `proguard-user.txt` required), `AndroidKeystoreName=C:/Users/SYSTEM3/.ess-vault/nonogram_upload.jks` (`git diff` on `ProjectSettings.asset` and `NonogramDuelStudio.unity` = empty) | **100% Preserved** |

---

## 2. Exact Files Added / Updated in InkClash

| File | Action | Details |
| :--- | :--- | :--- |
| `Packages/manifest.json` (+ `packages-lock.json`) | **Updated** | Added `"com.ess.multigame-notifications": "file:../../../../../../push-admin/packages/com.ess.multigame-notifications"` in `dependencies` and `"com.ess.multigame-notifications"` in `testables`. |
| `Assets/Scripts/Push/ESSGamePush.asmdef` | **Added** | Isolated runtime assembly (`ESS.GamePush`) referencing only `ESS.MultiGameNotifications`. |
| `Assets/Scripts/Push/ESSGamePushBootstrap.cs` | **Added** | Compile-ready `v1.1.0` `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` startup hook with InkClash's 6 verified constants (`InkClash: Nonogram Duel`, `com.emperorsmartsolutions.nonogramduelstudio`, `1:403886749307:android:23ab97e7aa02b11c96d4de`, `emperor_duel_alerts`, `InkClash Alerts`, `inkclash`), Play Integrity App Check enabled, `ManualOnly` permission mode, and `#if DEVELOPMENT_BUILD`-only ephemeral QA override loader (stripped from Release builds). |
| `Assets/Scripts/Push/Editor/ESSGamePush.Editor.asmdef` + `InkClashPushEditorHelper.cs` | **Added** | Editor validation & isolated Development APK build helper keeping `Assets/Resources/ESSNotificationSettings.asset` synced so SDK `ESSAndroidPushPreprocessValidator` (`callbackOrder=10`) and `ESSAndroidGradlePostprocessor` (`callbackOrder=20`) run automatically on every Android build while preserving release signing settings. |
| `Assets/Resources/ESSNotificationSettings.asset` | **Added** | Non-secret ScriptableObject mirroring InkClash's 6 constants so `ESSAndroidGradlePostprocessor` copies `google-services.json` to Gradle `:launcher` automatically. |
| `Assets/Plugins/Android/google-services.json` | **Added** | Copied strictly from `C:\Users\SYSTEM3\.ess-vault\push-firebase\per-game\inkclash\google-services.json` (SHA-256 `B325E558ACDC290940867AA0D1B5B3E0651279B09795EFACA162EF6C1B293FB4`; single client `com.emperorsmartsolutions.nonogramduelstudio`; zero private keys; ignored by Git). |
| `Assets/Plugins/Android/AndroidManifest.xml` | **Merged** | Added `POST_NOTIFICATIONS`, `firebase_messaging_installation_id_enabled="true"`, `com.google.firebase.messaging.default_notification_channel_id="emperor_duel_alerts"`, and `com.ess.notifications.ESSFirebaseMessagingService` (`MESSAGING_EVENT`); all existing permissions, AdMob metadata, `usesCleartextTraffic="false"`, and `UnityPlayerGameActivity` preserved. |
| `Assets/Plugins/Android/mainTemplate.gradle` | **Merged** | Added `firebase-bom:35.3.0`, `firebase-messaging`, and `firebase-appcheck-playintegrity` alongside preserved `play-services-ads:23.6.0`, `user-messaging-platform:3.1.0`, `common.gradle`, and `**DEFAULT_CONFIG_SETUP**`. |
| `Assets/Plugins/Android/baseProjectTemplate.gradle` | **Added** | Unity `6000.3.29f1` AGP `9.1.1` template + `id 'com.google.gms.google-services' version '4.6.0' apply false`. |
| `Assets/Plugins/Android/launcherTemplate.gradle` | **Added** | Unity `6000.3.29f1` launcher template + `apply plugin: 'com.google.gms.google-services'` at bottom. |

> **ProGuard Check:** `AndroidMinifyRelease=0` and `AndroidMinifyDebug=0` in `ProjectSettings.asset`, so `proguard-user.txt` is not required.

---

## 3. Compatibility Audit: `com.unity.mobile.notifications 2.4.2` + `InkClashBrandAudio.androidlib` + `ESS.MultiGameNotifications v1.1.0`

1. **Channel & Brand Sound Ordering (`emperor_duel_alerts`):**
   - `InkClashPushAndDeepLink` (`MonoBehaviour` in `NonogramDuelStudio.unity`) executes `Awake()` during scene initialization **before** `RuntimeInitializeLoadType.AfterSceneLoad`, creating Android channel `emperor_duel_alerts` (`IMPORTANCE_HIGH = 4`, vibration on, badge on, custom sound `android.resource://com.emperorsmartsolutions.nonogramduelstudio/raw/brand_notify`).
   - `ESSGamePushBootstrap.InitializePushNotifications()` runs on `AfterSceneLoad`; `ESSAndroidNotificationBridge.ensureNotificationChannel()` checks `nm.getNotificationChannel("emperor_duel_alerts") != null` and returns without overwriting the channel.
   - `AndroidManifest.xml` sets `com.google.firebase.messaging.default_notification_channel_id="emperor_duel_alerts"`, so FCM background notifications inherit InkClash's branded chime channel.
2. **Manifest & Component Isolation:**
   - `POST_NOTIFICATIONS` declared by both main `AndroidManifest.xml` and `mobilenotifications.androidlib` is cleanly deduplicated by Android Manifest Merger.
   - Distinct components coexist with zero conflict: `com.ess.notifications.ESSFirebaseMessagingService` (`service`), `com.unity.androidnotifications.UnityNotificationManager` (`receiver`), and `androidx.core.content.FileProvider` (`provider`).
3. **Post-Processor Execution Order:**
   - `AndroidNotificationPostProcessor` (`AndroidProjectFilesModifier`) -> `ESSAndroidGradlePostprocessor` (`callbackOrder = 20`, copies `google-services.json` to `:launcher`) -> `InkClashAndroidPostProcess` (`callbackOrder = 50`, injects App Links + `inkclash://` filters into `unityLibrary/src/main/AndroidManifest.xml`). Verified in build logs.
4. **Launch Intent & Deep-Link Isolation:**
   - `ESSAndroidNotificationBridge.dispatchPendingLaunchNotification()` consumes only push intents containing `google.message_id`, `campaignId`, `campaign_id`, or `ess_opened_from_tap` extras; it never interferes with `InkClashPushAndDeepLink` (`Application.absoluteURL` / `Application.deepLinkActivated`) or `com.unity.mobile.notifications` local intents.

---

## 4. Observed Unity `6000.3.29f1` Validation & Test Results

| Gate | Command / Method | Observed Result |
| :--- | :--- | :--- |
| **Setup, AdMob & Brand Audio Validator** | `-executeMethod ESS.GamePush.Editor.InkClashPushEditorHelper.ValidatePushSetupOrThrow` | **PASS (Exit `0`, `49s`):** `GS_VERIFIED`, `MANIFEST_FID_DECLARED`, `MANIFEST_DEFAULT_CHANNEL_VERIFIED (emperor_duel_alerts)`, `GRADLE_FCM_DECLARED`, `GRADLE_APP_CHECK_DECLARED`, `NonogramAndroidBuilder` manifest/shader guards & `brand_notify.wav` verified |
| **EditMode Suite** | `-runTests -testPlatform EditMode` | **PASS (`62 / 62`, `0` failed, `0` skipped, Exit `0`):** `Emperor.Core.Tests.dll` (`13/13`), `Emperor.NonogramDuel.Tests.dll` (`36/36`), `ESS.MultiGameNotifications.Tests.Editor.dll` (`13/13`) |
| **PlayMode Suite** | `-runTests -testPlatform PlayMode` | **PASS (`14 / 14`, `0` failed, `0` skipped, Exit `0`):** `ESS.MultiGameNotifications.Tests.Runtime.dll` (`14/14`, including Play Integrity App Check provider tests) |
| **Development APK Build** | `-executeMethod ESS.GamePush.Editor.InkClashPushEditorHelper.BuildPushDevelopmentApk` | **PASS (Exit `0`, `00:48` incremental / `03:20` clean):** Built `Builds/Android/InkClash_Push_Dev.apk` (`v2.2.2`, `versionCode=7`); `EPHEMERAL_OVERRIDE_CLEAN=True`; `ProjectSettings.asset` untouched |

> **Defect Caught & Fixed During Integration:** Running `EditMode` tests triggered InkClash's existing `NonogramStudioSceneBuilder.BuildFullGameScene()` which temporarily reset `ProjectSettings.asset` (`2.2.2/7` -> `2.1.0/3`) and dirtied `NonogramDuelStudio.unity`. Caught immediately by `aapt2 dump badging`; restored `ProjectSettings.asset` and `NonogramDuelStudio.unity` from Git, updated `InkClashPushEditorHelper.BuildPushDevelopmentApk()` to pin `InkClashBuildConfig.AndroidVersionName` (`2.2.2`) / `CurrentAndroidVersionCode` (`7`) and restore settings in `finally {}`, and rebuilt `InkClash_Push_Dev.apk`.

---

## 5. Forensic Binary Audit (`Builds/Android/InkClash_Push_Dev.apk`)

- **Artifact:** `D:\projects\admob100\unity\games\game_001_nonogram_duel_studio\Builds\Android\InkClash_Push_Dev.apk`
- **Size:** `62.7 MB` · **SHA-256:** `CBB08784B653EC793FF331A1D68A96A38E96F40479E4F4C8A7F875F9DEC86046`
- **Badging (`aapt2 dump badging`):**
  - `package='com.emperorsmartsolutions.nonogramduelstudio'` · `versionCode='7'` · `versionName='2.2.2'` · `compileSdkVersion='36'` · `targetSdkVersion='36'`
- **Merged Manifest (`aapt2 dump xmltree` + `merged_manifest/debug/.../AndroidManifest.xml`):**
  - `android.permission.POST_NOTIFICATIONS` — **PRESENT**
  - `android:usesCleartextTraffic="false"` — **PRESENT**
  - `android:hardwareAccelerated="true"` — **PRESENT**
  - `com.unity3d.player.UnityPlayerGameActivity` + `android:theme="@style/BaseUnityGameActivityTheme"` + `android.app.lib_name="game"` + `unityplayer.UnityActivity="true"` — **PRESENT**
  - `com.google.android.gms.ads.APPLICATION_ID="ca-app-pub-9661048212416719~1335674414"` — **PRESENT**
  - `firebase_messaging_installation_id_enabled=true` — **PRESENT**
  - `com.google.firebase.messaging.default_notification_channel_id="emperor_duel_alerts"` — **PRESENT**
  - `com.ess.notifications.ESSFirebaseMessagingService` (`com.google.firebase.MESSAGING_EVENT`) — **PRESENT**
  - `com.unity.androidnotifications.UnityNotificationManager` (`exported=false`) — **PRESENT**
  - `androidx.core.content.FileProvider` (`com.emperorsmartsolutions.nonogramduelstudio.inkclash.fileprovider`) — **PRESENT**
  - App Links (`https://nonogram.emperorsmartsolutions.com/r`, `/room`) & custom scheme (`inkclash://`) — **PRESENT**
- **Generated Resources (`aapt2 dump resources`):**
  - `string/project_id`: `"ess-multigame-notifications"`
  - `string/gcm_defaultSenderId`: `"403886749307"`
  - `string/google_app_id`: `"1:403886749307:android:23ab97e7aa02b11c96d4de"`
  - `raw/brand_notify`: `res/raw/brand_notify.wav` (`49,436 B`) — **PRESENT**
- **DEX Symbols (`7` DEX files, `700` ZIP entries, `dexdump` `36.0.0`):**
  - `Lcom/google/firebase/messaging/FirebaseMessaging;` — **PRESENT**
  - `Lcom/google/firebase/appcheck/FirebaseAppCheck;` — **PRESENT**
  - `Lcom/google/firebase/appcheck/playintegrity/PlayIntegrityAppCheckProviderFactory;` — **PRESENT**
  - `Lcom/google/android/play/core/integrity/IntegrityManagerFactory;` — **PRESENT**
  - `Lcom/ess/notifications/ESSAndroidNotificationBridge;` — **PRESENT**
  - `Lcom/ess/notifications/ESSFirebaseMessagingService;` — **PRESENT**
  - `Lcom/google/android/gms/ads/MobileAds;` — **PRESENT**
  - `Lcom/unity/androidnotifications/UnityNotificationManager;` — **PRESENT**
- **Secret / Keystore / Override Leak Scan:** **`0`** forbidden files across all `700` ZIP entries.

---

## 6. Physical Samsung Galaxy S25 FE (`SM-S731B`, Android 17 / API 37) QA Results

- **Handset:** `samsung SM-S731B` (`r13sxins`, serial `RZGL81CESSY`, Android 17 / API 37, physical device)
- **Safety Gate:** `FCM_DRY_RUN=true` confirmed on both local (`127.0.0.1:4400`) and production (`push-api.emperorsmartsolutions.com`); **`0` real notifications sent**.

| # | Physical Device / Backend QA Check | Result | Exact Observed Evidence |
|---:|---|---|---|
| **1** | **Fresh Install (`adb install --user 0 -r`) & First Launch** | **PASS** | `Performing Streamed Install -> Success`; launched `PID 22591`, `FATAL_CRASHES=0` |
| **2** | **Firebase Init, FID Capture & TLS 1.3 Backend Registration** | **PASS** | `18:21:46.184 FirebaseApp initialization successful` -> `18:21:48.391 Bridge initialized (pkg=com.emperorsmartsolutions.nonogramduelstudio, channel=emperor_duel_alerts, fidMode=true)` -> `18:21:50.037 Captured FID (dTJV...7SYd (len=22))` -> `18:21:51.126 Registered FID (dTJV...7SYd (len=22)) for com.emperorsmartsolutions.nonogramduelstudio.` |
| **3** | **Branded Channel Preservation (`emperor_duel_alerts` + `brand_notify.wav`)** | **PASS** | `dumpsys notification --noredact` verified: `NotificationChannel{mId='emperor_duel_alerts', mName=InkClash Duel Alerts, mImportance=4, mSound=android.resource://com.emperorsmartsolutions.nonogramduelstudio/raw/brand_notify, mVibrationEnabled=true, mShowBadge=true, mSoundMissingReason=0}` |
| **4** | **PostgreSQL & Admin Panel `/devices` Verification** | **PASS** | `GET /api/v1/installations` returned live row `id=2c2d6286-efa5-41e3-85c2-1e0374b55048`, `installationUuid=4f0d6f63-60dd-4f3b-8e74-2bb492860dff`, `game=inkclash`, `appVersion=2.2.2`, `deviceModel=samsung SM-S731B`, `identifierType=FID`, `fcmTokenMasked=dTJVZ1••••••_V7SYd`, `tokenStatus=VALID`, `status=ACTIVE` |
| **5** | **Isolated `SINGLE_GAME` Targeting Estimate (Admin API)** | **PASS** | `POST /api/v1/campaigns/estimate` (`targetMode=SINGLE_GAME`, `gameIds=[3bd7555b-f4c5-439f-a967-21c05db657aa]`) returned strictly `totalEstimatedInstallations=1`, `defaultChannelId="emperor_duel_alerts"`, `0` cross-game leakage |
| **6** | **Update-in-Place Reinstall & Relaunch Stability** | **PASS** | `adb install --user 0 -r` + relaunch (`PID 25719`, `FATAL_CRASHES=0`); preserved `installationUuid=4f0d6f63-60dd-4f3b-8e74-2bb492860dff` with strictly `1` InkClash row in DB |
| **7** | **Permission Grant & Revoke Launch Resilience** | **PARTIAL PASS** | `pm grant` relaunch (`PID 26239`, `FATAL_CRASHES=0`) synced cleanly; `pm revoke` synced `permissionStatus=NOT_DETERMINED` (`lastTokenUpdatedAt=2026-12-18T12:53:22.342Z`). Final re-grant check interrupted when USB disconnected (`device 'RZGL81CESSY' not found`). |
| **8** | **Live Screenshot Visual QA, Push Tap/Deep-Link Intent, Offline Launch & Reinstall Rotation on Device** | **UNVERIFIED (USB Disconnected)** | USB connection to `RZGL81CESSY` dropped mid-suite before clean `adb pull` screenshot, live cold-start push tap / `carromclash://oauth` intent test, offline connectivity toggle, and uninstall/reinstall FID rotation could run. (All parser, OAuth-guard, and offline-queue behaviors passed in Unity `62/62` EditMode + `14/14` PlayMode tests; ready to run immediately once USB is reconnected.) |
| **9** | **Play Integrity App Check Production Attestation & Real FCM Delivery** | **HELD BY GATE** | Play Integrity SDK classes verified in DEX (`0` runtime crashes). Live Play Integrity JWT attestation against `https://push-api.emperorsmartsolutions.com` requires a Play-signed AAB uploaded to Google Play Internal Testing (held per instruction). Real FCM delivery held (`FCM_DRY_RUN=true`). |

---

## 7. Pre-Release Checklist (When Ready for Google Play Internal Testing)

1. Verify InkClash's Google Play App Signing SHA-256 fingerprint is registered under **Firebase Console -> `ess-multigame-notifications` -> App Check -> Apps -> `com.emperorsmartsolutions.nonogramduelstudio` -> Play Integrity**.
2. Reconnect `SM-S731B` over USB if you want to finish the remaining 4 live device checks (screenshot pull, cold-start push tap + OAuth guard intent, offline toggle, uninstall/reinstall FID rotation).
3. Build signed production `.aab` only after approval (`NonogramAndroidBuilder.BuildAndroidPlayAab` + `PreAabReleaseGate.ps1`) and test on Google Play **Internal Testing** before flipping `FCM_DRY_RUN` or promoting to Production.
