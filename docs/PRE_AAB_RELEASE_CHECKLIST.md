# ESS Mandatory 15-Point Hard Pre-AAB Release Gate

Every Android game in `admob100` **MUST** pass `scripts/release/PreAabReleaseGate.ps1` before any `.aab` is promoted to `Builds/PlayStoreReady/` or uploaded to Google Play Console.

## Release Cadence Rule (Zero Emergency Play Store Spam)
1. **Never push unverified hotfixes straight to Production every 2 hours.**
2. Always upload a newly gated `.aab` to **Google Play Internal Testing** (or install the signed `.apk` on a physical Android phone via USB) first, play 1 full live online match + test Google Sign-In + test Banner/Rewarded Ads, and **only then** promote to Production.
3. Use **ESS Command OS v2 → Remote Config** for economy, banner, bot-timer, or maintenance changes — zero Play Store upload required.

## The 15 Hard Automated Gates
1. **Backend Unit & Red-Team Tests** (`pnpm --filter @emperor/carrom-aws-api test` & `@emperor/ess-platform-core-api test`)
2. **Live AWS WebSocket Match E2E** (`WELCOME → QUEUE_JOINED → MATCH_STARTED → SHOT_RESULT → MATCH_FINISHED`)
3. **Shader Pipeline Guard** (zero `RenderPipeline=UniversalPipeline` locks on Built-in projects)
4. **Unity 6 `GameActivity` Manifest Guard** (`BaseUnityGameActivityTheme`, `lib_name=game`, `UnityActivity=true`, `hardwareAccelerated=true`, AdMob App ID)
5. **Custom Android Launcher Icon Assets** (`carrom_launcher_icon_512.png`, `carrom_adaptive_fg_432.png`, `carrom_adaptive_bg_432.png`)
6. **Rewarded Ad Wiring Guard** (verifies `ShowRewardedAd` is wired to all opt-in bonus/trial buttons)
7. **Telemetry Schema Parity Guard** (verifies no mismatched event strings like `SOCIAL_AUTH_SUCCESS`)
8. **Zero Raw Unicode Emoji Guard** (`AGENTS.md` visual realism standard)
9. **Version Increment Check** (`bundleVersion` + `bundleVersionCode`)
10. **Signed Unity Release `.aab` Build** (`exitCode == 0`)
11. **Merged `bundle_manifest/AndroidManifest.xml` Verification** (`10/10` token checks)
12. **`jarsigner -verify`** (`jar verified.`)
13. **AAB Custom Mipmap Verification** (`>= 24` custom `mipmap-*` icon entries inside `.aab`)
14. **12-Screen Mobile-Portrait Visual QA Capture** (`540×960` zero-clip UI verification)
15. **Signed Release Gate Receipt** (`Builds/PlayStoreReady/release_gate_receipt.json` + optional Command OS POST)

## How to Run
```powershell
# Full build + all 15 gates (blocks PlayStoreReady export on any failure):
.\scripts\release\PreAabReleaseGate.ps1 -GameDir "unity\games\game_021_carrom_clash"

# Verify an already-built AAB without re-running Unity IL2CPP:
.\scripts\release\PreAabReleaseGate.ps1 -GameDir "unity\games\game_021_carrom_clash" -SkipUnityRebuild
```
