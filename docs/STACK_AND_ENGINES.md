# Tech Stack & Dual-Engine Architecture Decision Record (ADR)

## Decision Summary

Project AdMob 100 operates a **Dual-Engine Studio Factory** capped strictly at **two runtimes** (TypeScript/Expo + C#/Unity 6), sharing one canonical JSON data contract for retention, rewards, rival queues, backups, and AdMob monetization.

| Track | Engine & Version | Target Apps | Why This Engine |
| :--- | :--- | :--- | :--- |
| **Track A: Games Studio** | **Unity 6.0 LTS (`6000.0.xxf1`, URP 2D/3D, C#)** | 12 physics, 3D, shader, particle & tactile board/arcade games (`#006`, `#011–#020`, `#093`) | Unmatched 60–120fps physics/particle juice, native shader graphs, free Personal license under \$200k USD with **splash screen removal**, native 16 KB page alignment on latest LTS patches |
| **Track B: Apps & Creator Studios** | **Expo SDK 53 (`~53.0.20`, RN `0.79.5`, React `19`, TS)** | 88 utilities, PDF, finance, productivity, fitness, education, DIY, creator studios & crisp grid puzzles (`#001`, `#091`, etc.) | Native text input, file pickers, camera, PDF, SQLite, OS share sheets, instant Expo Web previews on `localhost:4100/play/<id>/`, free local Android builds, EAS Cloud iOS builds without a Mac |

### Why NOT Flutter (3rd Engine Rejected)
Even though Flutter `3.47.2` is installed locally on `C:\src\flutter`, adding a third language and runtime (Dart + TypeScript + C#) fractures shared packages (`core-retention`, `core-backup`, `core-consent`, `core-notifications`) and slows shipping velocity across 100 apps. Two engines is our strict ceiling.

---

## Mandatory Expo Studio Upgrades (Track B)
To eliminate "basic single-page APK" quality across all 88 Expo apps:
1. **Shared Core Packages (`packages/`)**: `@emperor/core-retention`, `@emperor/core-notifications` (v2 rolling 7-day), `@emperor/core-ads-rn` (preloaded + leak-free), `@emperor/core-consent` (UMP → ATT), `@emperor/core-backup` (v2 AES-256-GCM), `@emperor/core-audio`, `@emperor/ui-kit`.
2. **Smooth UI & Motion**: Use crisp native transitions, spring micro-interactions (`react-native-reanimated` + `react-native-gesture-handler` where pinch/pan physics are needed), bundled Google Fonts, vector SVG craft (`react-native-svg`), and pooled offline `.wav` SFX (`expo-audio` + Web Audio API).
3. **Opt-In Skia Rule**: Only add `@shopify/react-native-skia` on graphics-heavy custom-canvas utilities (e.g., `#041 Sound Meter Spectrum`, `#095 Vector Studio`), never globally on lightweight apps (`librnskia.so` adds ~10–15 MB and requires strict 16 KB ELF verification).

---

## Hardware & Windows Storage Allocation Rules (Verified)

| Resource | Verified Host Spec | Mandatory Rule |
| :--- | :--- | :--- |
| **CPU / RAM / GPU** | Intel Core Ultra 7 265K (20 cores), 31.4 GB RAM, NVIDIA RTX 3050 (4 GB) | Handles concurrent Gradle, Metro, and Unity 6 URP/IL2CPP builds effortlessly |
| **`C:` Drive** | **~42 GB free** (constrained) | **NEVER** install Unity Editors, Unity projects, `.NET` NuGet caches, or Android Emulators onto `C:\` |
| **`D:` Drive** | **~532 GB free** (primary workspace) | Install Unity Editors (`D:\Unity\Editors`), Unity games (`D:\projects\admob100\unity\`), `.NET` caches (`D:\.nuget`), and AVDs (`D:\Android\avd`) exclusively on `D:\` |
| **Shared Android SDK & JDK** | `C:\Android\Sdk` (API 34–37, NDK 27.1/28.2) & `C:\tools\jdk-17` | Point Unity External Tools directly at existing `C:\Android\Sdk` and `C:\tools\jdk-17` to save ~5 GB |
| **Windows MAX_PATH (260-char)** | Affects React Native CMake/Ninja | Every Expo app MUST register `withShortCxxDir` staging `.cxx/<id>` inside repo root + `.npmrc` `node-linker=hoisted` |
| **Android 16 KB Memory Pages** | Mandatory for Google Play API 35+ uploads | Verify all `arm64-v8a` `.so` libraries align to `16384` bytes (`p_align = 0x4000`) before Play Console upload |
