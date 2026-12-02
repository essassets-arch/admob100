# Emperor Smart Solutions — Global Game Visual Realism Standard (`admob100`)

These studio visual standards are mandatory for **every game and consumer app** built in this workspace.

## 1. Load Visual Director Skill First
Before designing or implementing any game screen, icon, emote, board, tile, playing piece, avatar, Phase 0 design board, or Unity/mobile UI, you MUST read:
- `.agents/skills/emperor-global-ui-director/SKILL.md`
- `.agents/skills/emperor-global-ui-director/references/realistic-3d-asset-pipeline.md`

## 2. Hard Visual Realism Rules (Zero Exceptions Across All Games)
1. **ZERO Unicode Emojis:** Never render raw Unicode emojis (`🪙`, `🏆`, `🔥`, `👑`, `🎁`, `⚡`, `🎯`, `👏`, `✨`, etc.) anywhere in UI chrome, buttons, HUD pills, emotes, notifications, or design boards.
2. **ZERO Flat Clipart / Emoji-Style SVGs for Game Art:** Never draw flat 2D vector clipart or plain colored geometric circles/boxes for coins, chests, trophies, flames, crowns, powerups, reaction emotes, avatars, boards, tiles, pucks, strikers, or game pieces. Restrict monochrome thin-stroke SVGs strictly to minimal system utility chrome (back arrow, close `X`, settings gear, sound toggle, share/copy, lock, simple nav outlines).
3. **Mandatory Nonogram `#001` Photorealistic 3D Studio Pipeline:** Every game-world object, reward icon, reaction medallion, board/tile surface, playing piece, and avatar MUST be produced as a photorealistic, studio-lit 3D PBR transparent/flush PNG (via `image-generator` + the C# `LockBits` cutout pipeline in `assets_store/<id>_<slug>/scripts/process-3d-assets.ps1`), mirrored into Unity `Assets/Resources/Art/`.
4. **Real 3D Assets in Phase 0 Sign-Off:** Phase 0 `design-board.html` and captured screenshots MUST render the **actual processed 3D PNGs** — never submit flat SVG placeholders for visual approval.
5. **Tactile Unity URP Surface Stack:** Frame game UI with the custom URP SDF shader (`Emperor/UI/StudioGradientCard` — gradient, top specular sheen, physical bottom bevel lip) + `StudioCardSurface` + `TactileBevelButton`, and apply real studio-lit 3D sprites with subtle directional contact shadows on all gameplay boards and pieces.
6. **Mandatory Visual Inspection Before Delivery:** Visually inspect processed PNG cutouts and rendered screenshots (`read_file`) before presenting work to the user. Reject and regenerate any asset with flat clipart/emoji vibes, white alpha halos, baked-in AI text, or clipped UI.
7. **Typography & Ad Hygiene:** Use strictly `Outfit` (Display), `Plus Jakarta Sans` (UI/Body), and `JetBrains Mono` (Tabular Telemetry); zero curly serifs; zero developer jargon in consumer UI; zero banner ads during active gameplay.

## 3. Hard Android / Play Store & Live Cutover Guardrails (Unity 6+)
Before modifying Android manifests/Gradle templates or publishing any Android `.aab` build, activate the `unity-playstore-release` skill (`.agents/skills/unity-playstore-release/SKILL.md`).
1. **Unity 6 `GameActivity` Manifest Invariant:** Any custom `Assets/Plugins/Android/AndroidManifest.xml` declaring `com.unity3d.player.UnityPlayerGameActivity` MUST preserve `android:theme="@style/BaseUnityGameActivityTheme"`, `<meta-data android:name="android.app.lib_name" android:value="game" />`, `<meta-data android:name="unityplayer.UnityActivity" android:value="true" />`, and `android:hardwareAccelerated="true"` on `<application>`. Never omit them — doing so causes an instant `AppCompat` / native launch crash on Play Store installs.
2. **Unity 6 `mainTemplate.gradle` Invariant:** Always base custom `mainTemplate.gradle` on the installed Unity 6 template keeping `apply from: '../shared/common.gradle'` and `**DEFAULT_CONFIG_SETUP**` to avoid `CXX1212` Swappy STL build failures.
3. **Pre-Upload Bundle Verification Gate:** Every Android release builder MUST enforce a pre-build manifest assertion (`ValidateAndroidManifestOrThrow()`) AND post-build verification of the **merged** `bundle_manifest/.../AndroidManifest.xml` + `jarsigner -verify` before uploading any `.aab` to Google Play.
4. **Same-Origin SPA Proxy Check:** Whenever deploying a Vite/React admin or web app behind Caddy/Nginx that calls relative `/v1/*` APIs, route `handle /v1/*` to the backend API on the SPA host and smoke-test `POST https://<spa-host>/v1/...` directly (not only `api.*`) to prevent static-server `405 Not Allowed`.

## 4. Real-Device Tactile Craft, Balanced AdMob & Fortress Security Guardrails
1. **Calm Resting Pieces & Motion-Only Specular Shine:** Keep resting boards, tokens, coins, and strikers in a refined matte-satin finish (`_SpecBoost <= 0.30`). Drive bright specular sheen dynamically (e.g., per-piece `MaterialPropertyBlock` `_MotionShine`) strictly while pieces or strikers are sliding, aiming, or in motion — never permanently glossy or loud hyper-casual cartoon colors.
2. **Balanced AdMob Timing & Zero Overlap:** NEVER show a post-match interstitial before the player sees and explicitly acknowledges the match result (`CLUB LOUNGE` / `REMATCH` / `NEXT`). Skip Match 1, enforce `>= 180s` cooldown and `>= 120s` post-rewarded suppression, hide adaptive banners whenever ANY modal or active match is open, and pass `ServerSideVerificationOptions` (`userId`, `customData`) on every rewarded ad.
3. **Unity uGUI Layout & Static SDF Font Safety:**
   - Never attach `AspectRatioFitter.FitInParent` to corner-anchored modal close (`X`) buttons (overrides anchors to parent center); use explicit `sizeDelta` + corner anchors (`(1,1)`).
   - Never pass translucent border colors (`alpha < 0.90`) into opaque shader `_LipColor` (causes white bottom stripes on dark buttons); derive dark lips from `bottom * 0.48`.
   - Use pure ASCII (`+/-`, `DEG`, `->`) instead of rare Unicode symbols (`±`, `°`, `→`) in static baked TMP SDF fonts (`JetBrainsMono-Bold SDF`) and assert zero missing glyphs in EditMode tests.
4. **Fair Gameplay & Play Policy Essentials:** Use CSPRNG 50/50 first-turn break (alternating on rematch), clear non-overlapping Foul/Objective callout banners, visible opponent aim/turn transitions, an in-app **Delete Account & Data** confirmation flow (`DELETE /v1/auth/account`), a Settings **Ad Privacy (UMP)** button, and `#if UNITY_IOS || UNITY_EDITOR` gating around Apple Sign-In UI.
5. **Production Fortress & Secret Hygiene:** Before launching any game backend, load `.agents/skills/ess-game-fortress-launch/SKILL.md`. NEVER commit `.terraform/` or `terraform.tfstate*`, never echo or store plaintext secrets (use encrypted S3 state + AWS KMS SSM), gate all dev admin accounts/sample data/fake CCU out of `NODE_ENV === "production"`, and keep all reward hooks/stakes/trials server-authoritative with `SELECT ... FOR UPDATE` locks and deterministic idempotency keys.
