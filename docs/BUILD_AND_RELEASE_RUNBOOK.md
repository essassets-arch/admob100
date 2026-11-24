# Build, QA & Store Release Runbook

## 1. Local Full Monorepo Verification
Run before every commit or release candidate:
```powershell
Set-Location d:\projects\admob100
pnpm run verify:all
pnpm run audit:app 001
pnpm run audit:app 091
```

## 2. Expo App Builds (Track B — Local Free Android + Cloud iOS)

### Live Browser Preview (Served at `http://localhost:4100/play/<id>/`)
```powershell
Set-Location d:\projects\admob100\apps\app_001_nonogram_studio_offline
npx expo export --platform web --clear
```

### Local Android Release APK (Physical Phone QA)
```powershell
$env:JAVA_HOME='C:\tools\jdk-17'
$env:ANDROID_HOME='C:\Android\Sdk'
Set-Location d:\projects\admob100\apps\app_001_nonogram_studio_offline
npx expo prebuild --platform android --no-install
Set-Location android
.\gradlew.bat assembleRelease "-PreactNativeArchitectures=arm64-v8a,armeabi-v7a" --no-daemon
```

### Signed Google Play Production AAB (Requires `secrets/<slug>.keystore` & `secrets/signing.json`)
```powershell
$env:APP_ENV='production'
$env:JAVA_HOME='C:\tools\jdk-17'
$env:ANDROID_HOME='C:\Android\Sdk'
Set-Location d:\projects\admob100\apps\app_001_nonogram_studio_offline
npx expo prebuild --platform android --clean --no-install
Set-Location android
.\gradlew.bat bundleRelease --no-daemon
```

### Verify 16 KB Memory Page Alignment (Mandatory for Play Store API 35+)
```powershell
& "C:\Android\Sdk\build-tools\36.0.0\zipalign.exe" -c -P 16 -v 4 app\build\outputs\apk\release\app-release.apk
```

### iOS App Store IPA (EAS Cloud — Save 15 Free Builds/Month Strictly for iOS!)
```powershell
Set-Location d:\projects\admob100\apps\app_001_nonogram_studio_offline
npx eas build --platform ios --profile production
```

## 3. Unity 6 Game Builds (Track A)
- Open game project from `D:\projects\admob100\unity\games\game_<id>_<slug>` in Unity 6.0 LTS.
- Run **EditMode & PlayMode tests** via Unity Test Runner (`Window > General > Test Runner`).
- Build signed `.aab` (`Build App Bundle (Google Play) = ON`, IL2CPP `ARM64` + `ARMv7`, release keystore from `secrets/`).
- Optional browser preview: Export WebGL build to `unity/games/game_<id>_<slug>/WebGLDist/` (auto-mounted at `http://localhost:4100/play-unity/<id>/`).

## 4. 24-Point Pre-Submission Readiness Gate
An app may move from `qa` → `review_android` / `review_ios` ONLY when `pnpm run audit:app <id>` passes:
- **Brand & Retention Checks (8)**: Multi-tab shell, Day-1 interactive onboarding, tactile SFX, Daily Rewards/Economy, Names in Queue, Design Customize UI, Rolling 7-Day Local Notifications (inexact, channel registered), Levels/Progression.
- **Compliance & Technical Checks (8)**: Offline Airplane Mode QA, Preloaded leak-free AdMob, UMP → ATT → `getUserChoices()`, GDPR Privacy Options button in Settings, AES-256-GCM `.essbackup` v2, truthful store backup copy, `targetSdk 36`, 16 KB ELF verified.
- **Store Console Assets & Signing (8)**: 1024px PNG + Adaptive Icon, Privacy & Landing HTML, Real AdMob Pub & Unit IDs, Verified `app-ads.txt`, Feature Graphic, 6+ Android/iOS Screenshots, Play Data Safety + iOS Privacy Nutrition, Backed-up Release Keystore in `secrets/`.
