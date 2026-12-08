---
name: unity-appstore-release
description: >-
  End-to-end Unity 6 (6000.x) Zero-Mac Windows-to-Apple-App-Store release runbook covering
  local iOS Build Support installation, Xcode project export, TN3181 PrivacyInfo.xcprivacy
  (preventing ITMS-91064), Xcode 26 Swift stdlib & target-scoped Manual signing on GitHub
  Actions macos-26, Windows OpenSSL 3.x CSR/.p12 generation, App Store Connect REST API
  automation (certs, profiles, 6.7-inch screenshots, 2026 age rating, review submissions),
  and post-submission verification. Use whenever building, signing, debugging, or submitting
  any Unity iOS game to TestFlight or Apple App Store.
---

# Unity 6 Zero-Mac iOS & Apple App Store Release Runbook (`admob100`)

Use this skill for all 100 Unity 6 (`6000.x`) iOS games in `admob100`.

## 1. Zero-Mac Unity 6 Personal Export Architecture (Windows → GitHub `macos-26`)
- Do **not** run `game-ci/unity-builder` on `macos-*` (requires Docker) or depend on deprecated Unity Personal `.ulf` files in Linux CI.
- Install the official `iOSSupport` module into the licensed local Unity editor with zero UAC elevation:
  1. Read exact version & changeset from `ProjectSettings/ProjectVersion.txt` (e.g. `6000.3.29f1 (96d2fe17529c)`).
  2. Download `https://download.unity3d.com/download_unity/<changeset>/TargetSupportInstaller/UnitySetup-iOS-Support-for-Editor-<version>.exe`.
  3. Install silently into user-writable `D:\Unity\Editors\<version>` with `$env:__COMPAT_LAYER = "RunAsInvoker"` + `/S /D=D:\Unity\Editors\<version>`.
- Export `Builds/iOS` locally via `Unity.exe -batchmode -nographics -quit -buildTarget iOS -executeMethod <Game>IosBuilder.BuildIosXcodeProject` (always via `Start-Process -Wait -PassThru`), audit `Info.plist` / `Podfile` / `PrivacyInfo.xcprivacy` / `.entitlements`, compress with `tar -czf ... --exclude="*BurstDebugInformation_DoNotShip"`, attach to a private GitHub Release, and run `macos-26` strictly for CocoaPods + Xcode Archive + `xcrun altool --upload-app`.

## 2. Privacy Manifest (`PrivacyInfo.xcprivacy`) — Zero `ITMS-91064` (Apple TN3181)
- Apple rejects builds ~2–3 minutes **after** submission (`INVALID_BINARY` + `ITMS-91064`) if any manifest has `NSPrivacyTracking = true` with an empty/missing `NSPrivacyTrackingDomains` OR `NSPrivacyTracking = false` with an empty `<array/>`.
- Because ESS game servers do not do cross-app tracking (Google Mobile Ads ships its own SDK `PrivacyInfo.xcprivacy`), enforce on **both** `<xcode>/PrivacyInfo.xcprivacy` AND `<xcode>/UnityFramework/PrivacyInfo.xcprivacy`:
  - `NSPrivacyTracking = false`
  - **Omit `NSPrivacyTrackingDomains` completely**
  - `NSPrivacyCollectedDataTypeTracking = false` on app-owned data types (`DeviceID`, `UserID`, `Name`)
  - Deduplicate `NSPrivacyAccessedAPITypes` (`CA92.1`, `C617.1` + `0A2A.1`, `35F9.1`, `E174.1`)
- Run a post-archive Python `plistlib` audit over **every** `PrivacyInfo.xcprivacy` inside `.xcarchive/Products/Applications/` before calling `xcrun altool`.

## 3. GitHub Actions `macos-26` + Xcode 26 Signing, CocoaPods & Swift Fix
- **SDK Floor:** Use `runs-on: macos-26` and select latest `/Applications/Xcode_26*.app` (`iOS 26 SDK`; upgrade to Xcode 27 / iOS 27 SDK before April 2027; `ITMS-90725` is a future-date warning only). Never reference `${{ runner.temp }}` inside job-level `env:` — use `$RUNNER_TEMP` inside `run:` steps.
- **CocoaPods (`Podfile`):** Link `Google-Mobile-Ads-SDK` + `GoogleUserMessagingPlatform` under `target 'UnityFramework'` ONLY with `use_frameworks! :linkage => :static` (prevents duplicate ObjC symbols) and set `CODE_SIGNING_ALLOWED = 'NO'` on `com.apple.product-type.bundle` targets in `post_install`.
- **Xcode 26 Swift Compatibility Linker Fix:** `Metal.xctoolchain` lacks `libswiftCompatibility50/51/56/Concurrency/DynamicReplacements`. Always compute `SWIFT_LIB_DIR="$(xcode-select -p)/Toolchains/XcodeDefault.xctoolchain/usr/lib/swift/iphoneos"` and append `"$SWIFT_LIB_DIR"` + `"/usr/lib/swift"` to `LIBRARY_SEARCH_PATHS` with `SWIFT_VERSION = "5.0"` and `ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES = "YES"`.
- **Target-Scoped Manual Signing (Ruby `xcodeproj`):**
  - Auto-detect `SIGN_IDENTITY` via `security find-identity -v -p codesigning "$KEYCHAIN_PATH"` (works for both `Apple Distribution` and `iPhone Distribution` certificates).
  - Set `ProvisioningStyle = Manual`, `CODE_SIGN_STYLE = Manual`, `CODE_SIGN_IDENTITY = $SIGN_IDENTITY`, `PROVISIONING_PROFILE_SPECIFIER = $PROFILE_NAME` on **`Unity-iPhone`** ONLY.
  - Set `ProvisioningStyle = Manual`, `CODE_SIGN_STYLE = Manual`, `CODE_SIGN_IDENTITY = $SIGN_IDENTITY`, `PROVISIONING_PROFILE_SPECIFIER = ""` on **`UnityFramework`** (avoids both `does not support provisioning profiles` and `conflicting provisioning settings`).

## 4. Windows PowerShell 5.1, OpenSSL 3.x & Git Safety
- Invoke scripts via `powershell -ExecutionPolicy Bypass -File ...` (`pwsh` is not installed on standard Windows).
- Pass an explicit minimal `-config` file to `openssl req` (overrides broken system `OPENSSL_CONF` env vars from PostgreSQL/ODBC).
- Export `.p12` with `-certpbe PBE-SHA1-3DES -keypbe PBE-SHA1-3DES -macalg sha1` (works with OpenSSL 3.x default provider without `legacy.dll` AND imports cleanly into macOS Keychain).
- Store all private keys, `.cer`, `.p12`, `.mobileprovision`, and `.p8` strictly in `C:\Users\SYSTEM3\.ess-vault\ios\` (outside Git).
- Keep `!**/Plugins/iOS/`, `!**/Plugins/Android/`, and `!scripts/ios/` negated in root `.gitignore` if `ios/`/`android/` are ignored.

## 5. App Store Guidelines, App Store Connect API & Final Verification Gate
- **Code Compliance:** Gate all `play.google.com` / `GOOGLE PLAY` copy out of `#if UNITY_IOS` (Guideline 2.3.10); use native `ASAuthorizationAppleIDProvider` (Guideline 4.8), `ASWebAuthenticationSession` (Guideline 4.0), and `UIActivityViewController`; lock Release iOS (`UNITY_ANDROID || UNITY_IOS`) to production API URL; ensure `1024×1024` icon & `1290×2796` screenshots are opaque 24-bit RGB (`PNG ColorType = 2`, zero alpha).
- **Backend Activation:** Set `APPLE_CLIENT_IDS=<bundleId>` on live AWS backend and verify `/health` returns `200 OK`.
- **App Store Connect REST API (`ES256` JWT with `.p8` Admin key):** Automate `POST /v1/certificates` (`IOS_DISTRIBUTION`), `POST /v1/profiles` (`IOS_APP_STORE`), `PATCH /v1/appInfos/{id}` (categories + 2026 `ageRatingDeclarations` including `advertising`, `messagingAndChat`, `lootBox`, `parentalControls`, `gunsOrOtherWeapons`, `ageAssurance`), `POST /v1/appScreenshots` (bypasses browser `<input type="file">` limits), `PATCH /v1/appStoreVersions/{id}/relationships/build`, and `reviewSubmissions` (when resubmitting after `UNRESOLVED_ISSUES`, `PATCH /v1/reviewSubmissionItems/{itemId}` with `resolved: true` before `submitted: true`).
- **Mandatory Post-Submission Wait Gate:** Always re-query `GET /v1/appStoreVersions/{versionId}` and `GET /v1/reviewSubmissions/{subId}` **3+ minutes after submitting** to confirm `appStoreState == WAITING_FOR_REVIEW` holds past Apple's delayed automated ITMS validator.
