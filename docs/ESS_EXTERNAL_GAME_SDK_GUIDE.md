# ESS External Game Developer Integration Standard (`Hub-and-Spoke`)

Any developer building an independent game for **Emperor Smart Solutions** (e.g., Flipora, Carrom Clash, Nonogram, or Games `#001..#100`) works in their **own clean Git repository** — you do **not** need access to `admob100`, Super Admin, or AWS Terraform.

## 1. Install the ESS Core Unity SDK (1 Line in `Packages/manifest.json`)

```json
{
  "dependencies": {
    "com.emperorsmartsolutions.core": "https://github.com/<your-org>/ess-unity-core-sdk.git#v1.1.0"
  }
}
```
*(For local offline workstation testing alongside `admob100`, you can temporarily point to `"file:../../admob100/unity/packages/com.emperorsmartsolutions.core"`.)*

## 2. Boot Once in Your First Scene (`00_Boot`)

Request your unique `gameId` (e.g. `flipora_022`) from the studio lead, then call `EssPlatformHub.Boot(...)` once on launch:

```csharp
using Emperor.Core;

EssPlatformHub.Boot("flipora_022", onReady: boot =>
{
    if (EssPlatformHub.Instance.IsMaintenanceMode)
    {
        // Show clean maintenance notice using EssPlatformHub.Instance.RemoteConfig.announcementBanner
        return;
    }

    string liveWsServer = EssPlatformHub.Instance.ActivePodUrl;
    // Pass liveWsServer to your multiplayer client if online
});
```

## 3. Centralized AdMob Rules ("When to Show Which Ad")

**NEVER hardcode AdMob Unit IDs, match counters, or cooldown timers inside game code.** Call ONLY semantic hooks on `EssPlatformHub.Instance.AdMob`:

| Moment in Your Game | Exact SDK Call | What Super Admin Controls Live (Zero APK Update) |
| :--- | :--- | :--- |
| Enter Lobby / Shop / Ranks | `adMob.SetScreenContext(EssAdScreen.Lobby);` | Shows/hides Adaptive Banner (`lobby_banner` + allowed screens) |
| Open ANY Popup / Settings Modal | `adMob.SetModalOverlayOpen(true);` / `false` | Auto-hides Banner so zero ads overlap modals |
| Start Active Gameplay | `adMob.SetScreenContext(EssAdScreen.Gameplay);` | **Hard-locked ZERO banners in gameplay** |
| Player taps **Play Again** or **Home** AFTER viewing Match Results | `adMob.OnMatchResultAcknowledged("post_match_interstitial");` | Honeymoon matches, cooldown (`>=180s`), every N matches, session cap, post-rewarded suppression |
| Render an Opt-In Rewarded Button | `if (adMob.IsPlacementEnabled("rewarded_double_coins")) ...` | Turn individual rewarded buttons ON/OFF + daily cap live |
| Player taps Opt-In Rewarded Button | `adMob.ShowRewardedPlacement("rewarded_double_coins", userId, earned => { ... });` | UMP consent, SSV tagging, automatic 120s interstitial suppression |
| Settings **"Ad Privacy"** Button | `adMob.OpenPrivacyOptionsForm();` | Mandatory Google UMP GDPR/CCPA compliance |

## 4. Unity 6 Android Play Store Standards (Enforced Automatically!)

Run **`ESS -> Validate Platform & AdMob Readiness`** before building any `.aab`:
1. Unique Android Package ID (`com.emperorsmartsolutions.<game>` — never `com.DefaultCompany.*`).
2. `Assets/Plugins/Android/AndroidManifest.xml` MUST preserve Unity 6 `GameActivity` attributes (`@style/BaseUnityGameActivityTheme`, `android.app.lib_name="game"`, `unityplayer.UnityActivity="true"`, `android:hardwareAccelerated="true"`) + `com.google.android.gms.ads.APPLICATION_ID`.
3. `Assets/Plugins/Android/mainTemplate.gradle` MUST keep `apply from: '../shared/common.gradle'`, `**DEFAULT_CONFIG_SETUP**`, `com.google.android.gms:play-services-ads:23.6.0`, and `com.google.android.ump:user-messaging-platform:3.1.0`.
4. `com.emperorsmartsolutions.core` ships `EssAdMobBridge.java` automatically — do **not** duplicate native AdMob Java bridges inside your game repo.

## 5. Multiplayer Game Pod Contract (Only If Your Game Has a Live Server)

Offline/single-player games do **not** need a server Pod. If your game has real-time multiplayer rooms, include a `Server/Dockerfile` exposing:
1. `GET /health` -> `200 OK` JSON (`{ status: "ok", service: "<game>-pod", onlinePlayers, activeRooms }`).
2. Periodic 30s heartbeat: `POST ${PLATFORM_CORE_URL}/v1/internal/pods/heartbeat` with header `x-ess-internal-key: ${ESS_INTERNAL_SERVICE_KEY}` and JSON `{ gameId, ccu, activeTables, mode1v1Tables, mode2v2Tables, privateRooms }`.
3. Optional pre-match global ban check: `GET ${PLATFORM_CORE_URL}/v1/internal/bans/check?userId=<id>` (fail-open on timeout so gameplay never stalls).
4. Submit a 1-file `registry/games/<gameId>.manifest.json` PR to `admob100` to appear in Master Super Admin.
