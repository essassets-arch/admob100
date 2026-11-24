# Monetization, Privacy, Security & Store Compliance Standard

This document codifies every hard lesson and policy safeguard required to keep our Google Play Organization, Apple Developer Organization, and Google AdMob accounts 100% healthy at 100-app scale.

---

## 1. Google AdMob & Consent Lifecycle (Strictly Enforced)

### Mandatory Boot Sequence
```text
App Launch
  └─► 1. Google UMP Consent (AdsConsent.gatherConsent())
        └─► 2. iOS ATT Prompt (iOS 14.5+ ONLY, after UMP finishes)
              └─► 3. Read AdsConsent.getUserChoices().selectPersonalisedAds
                    └─► 4. mobileAds().initialize()
                          └─► 5. Preload Banner / Interstitial / Rewarded
```
- **Mandatory GDPR/EEA Settings Control**: Every app MUST display a **"Privacy & Ad Preferences"** row inside Settings calling `AdsConsent.showPrivacyOptionsForm()` whenever `privacyOptionsRequirementStatus === "REQUIRED"`.
- **Preloaded, Leak-Free Ads Only (`@emperor/core-ads-rn` & Unity `AdMobManager`)**:
  - Never load an interstitial on-demand with a floating timeout that forgets to unsubscribe its `LOADED` listener (causes delayed mid-gameplay popups → **AdMob Unexpected Interstitial violation**).
  - Preload quietly in background; at a natural transition (post-victory / post-take exit), ONLY show if `isLoaded === true` AND cooldown floor (`≥150–180s`, max daily cap) passes!
- **Zero-Ad Sacred Zones**: Never show banners or popups during live Teleprompter filming (`#091`), active HIIT intervals (`#061`), or mid-turn gameplay. Always enforce `≥16–20dp` solid spacing between interactive thumb controls and bottom adaptive banners.
- **IVT & Test-ID Guard**: `@emperor/core-ads` automatically substitutes Google's official Test Ad Unit IDs whenever `APP_ENV !== "production"`, `__DEV__ === true`, or any unit ID contains `PLACEHOLDER`.

---

## 2. Backup Security & Truthful Store Claims
- **`.essbackup` v2 Encryption Standard**: All passphrase-protected backups use **AES-256-GCM + PBKDF2-SHA256 (100,000 iterations)** with random 128-bit salt & 96-bit IV (replacing v1 XOR while keeping backward-compatible v1 decryption).
- **Truthful Store Listings (No Unimplemented Claims)**:
  - Layer 1 (`allowBackup: true` OS Auto Backup <=25 MB) + Layer 2 (1-tap AES-256-GCM `.essbackup` export/share/restore) ship in **100% of apps**.
  - Layer 3 (direct Google Drive `appDataFolder` OAuth / iCloud CloudKit sync) is ONLY advertised in Play/App Store descriptions for apps where `UserCloudDriveAdapter` is actually implemented and tested.

---

## 3. Release Signing, Keystores & 16 KB Page Alignment
- **Zero Debug-Signed Releases**: Production `bundleRelease` / `assembleRelease` builds MUST sign using dedicated upload keystores stored inside git-ignored `d:\projects\admob100\secrets\` via `tools/expo-plugins/withReleaseSigning.js` (Expo) or Unity Keystore Manager. Back up `secrets/` offline in an encrypted password manager.
- **Google Play 16 KB Memory Page Size Gate (API 35+)**:
  - All compiled `arm64-v8a` `.so` binaries inside release `.aab`/`.apk` archives must align to `16384` bytes (`0x4000`).
  - Always verify before Play Console upload using `llvm-objdump -p` or `zipalign -c -P 16 4 <apk>`.
- **`app-ads.txt` & Privacy URLs**: Every app links cleanly to `https://emperorsmartsolutions.com/privacy/<slug>/` and declares `emperorsmartsolutions.com` in Play Console / App Store Connect so Google verifies `/app-ads.txt`.
