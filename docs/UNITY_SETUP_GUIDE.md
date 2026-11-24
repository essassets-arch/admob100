# Unity 6.0 LTS Windows `D:\` Setup Guide (Track A Games)

This runbook configures **Unity 6.0 LTS** on this workstation (`Intel Core Ultra 7 265K`, `31.4 GB RAM`, `NVIDIA RTX 3050`, `D:\` `532 GB` free) while keeping `C:\` (`42 GB` free) protected.

---

## 1. Strict `D:\` Directory Layout
- Unity Editors: `D:\Unity\Editors\`
- Unity Hub Downloads / Temp Cache: `D:\Unity\Cache\`
- .NET SDK & NuGet Cache: `D:\Tools\dotnet\` & `D:\.nuget\packages`
- Shared Unity Core UPM Package: `D:\projects\admob100\unity\packages\com.emperorsmartsolutions.core\`
- Unity Game Projects: `D:\projects\admob100\unity\games\game_<id>_<slug>\`
- Shared Android SDK & JDK (Reused — Zero Duplication!): `C:\Android\Sdk` & `C:\tools\jdk-17`

## 2. Step-by-Step Installation

1. **Install Unity Hub**:
   - Download `UnityHubSetup.exe` from `https://public-cdn.cloud.unity3d.com/hub/prod/UnityHubSetup.exe` to `D:\Installers\`.
   - Install Unity Hub, sign in with your Unity ID, and activate a free **Unity Personal** license (free under \$200k USD annual revenue/funding; includes **full Unity Splash Screen removal** in Unity 6).
2. **Pin Editor Install Path to `D:\` (Before Installing Any Editor!)**:
   ```powershell
   New-Item -ItemType Directory -Force -Path D:\Unity\Editors, D:\Unity\Cache | Out-Null
   & "C:\Program Files\Unity Hub\Unity Hub.exe" -- --headless install-path -s "D:\Unity\Editors"
   ```
3. **Install Latest Unity 6.0 LTS + Android IL2CPP Module onto `D:\`**:
   ```powershell
   # List latest 6000.0 LTS patch
   & "C:\Program Files\Unity Hub\Unity Hub.exe" -- --headless releases -r
   # Install latest 6000.0 LTS with Android Build Support (IL2CPP)
   & "C:\Program Files\Unity Hub\Unity Hub.exe" -- --headless install --version 6000.0.xxf1 -m android
   ```
   - Inside Unity Editor (`Edit > Preferences > External Tools`):
     - Uncheck *Android SDK Tools Installed with Unity* → point to `C:\Android\Sdk`
     - Uncheck *JDK Installed with Unity* → point to `C:\tools\jdk-17`
     - Keep *Android NDK* / *Gradle* verified with API 35/36 & 16 KB page-size alignment.
4. **Lightweight C# IDE Setup (Avoids 15 GB Visual Studio Bloat on `C:\`)**:
   - Install `.NET 8/9 SDK` onto `D:\Tools\dotnet` (`DOTNET_CLI_HOME=D:\.dotnet`, `NUGET_PACKAGES=D:\.nuget\packages`).
   - Install VS Code extension **C# Dev Kit** + **Unity** (`VisualStudioToolsForUnity.vstuc`).

## 3. Mandatory Unity Project Baseline (`Project Settings`)
Every game in `unity/games/` inherits:
- **Local UPM Dependency** in `Packages/manifest.json`:
  ```json
  "com.emperorsmartsolutions.core": "file:../../../packages/com.emperorsmartsolutions.core"
  ```
- **Splash Screen**: `Player > Splash Image > Show Splash Screen = OFF` (Emperor Smart Solutions custom brand intro only).
- **Android Build Settings**: Scripting Backend = `IL2CPP`, Target Architectures = `ARM64` + `ARMv7`, Target API Level = `36`, Min API = `24`, 16 KB page alignment enabled.
- **Plugins**: Latest **Google Mobile Ads Unity Plugin** (with UMP), **Unity Mobile Notifications (`com.unity.mobile.notifications`)** with `Reschedule Notifications on Device Restart = ON` and `Exact Alarm = OFF`.
