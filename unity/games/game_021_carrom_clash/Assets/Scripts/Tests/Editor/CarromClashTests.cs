using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Emperor.CarromClash.Core;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Emperor.CarromClash.Tests
{
    public class CarromClashTests
    {
        [Test]
        public void BuildConfig_ResolvesSameOriginPort4176_AndBlocksUnsafeSchemes()
        {
            var cfg = ScriptableObject.CreateInstance<CarromBuildConfig>();
            cfg.activeEnvironment = CarromEnvironment.Dev;
            cfg.devApiUrl = "http://127.0.0.1:4201";
            cfg.allowSameOriginPort4176InWebGl = true;

            Assert.AreEqual("http://127.0.0.1:4176", cfg.ResolveBaseApiUrl("http://127.0.0.1:4176/"));
            Assert.AreEqual("http://[::1]:4176", cfg.ResolveBaseApiUrl("http://[::1]:4176/index.html"));
            Assert.AreEqual("https://api.carromclash.app", cfg.ResolveBaseApiUrl("http://127.0.0.1:4176/?api=https://api.carromclash.app/"));

            // Must reject javascript: and file: injection attempts cleanly
            Assert.AreEqual("http://127.0.0.1:4176", cfg.ResolveBaseApiUrl("http://127.0.0.1:4176/?api=javascript:alert(1)"));
            Assert.AreEqual("http://127.0.0.1:4176", cfg.ResolveBaseApiUrl("http://127.0.0.1:4176/?api=file:///etc/passwd"));

            string ws = CarromBuildConfig.BuildWebSocketUrl("http://127.0.0.1:4176", "tok123");
            Assert.AreEqual("ws://127.0.0.1:4176/v1/ws/carrom?token=tok123", ws);
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void CarromEngine_StandardRack_ZeroOverlap_AndEqualPhysicsStriker()
        {
            Assert.AreEqual(31_000L, CarromEngine.STRIKER_RADIUS);
            Assert.AreEqual(370_370L, CarromEngine.STRIKER_INV_MASS);

            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            Assert.AreEqual(20, st.Pieces.Count);

            for (int i = 0; i < st.Pieces.Count; i++)
            {
                for (int j = i + 1; j < st.Pieces.Count; j++)
                {
                    var a = st.Pieces[i];
                    var b = st.Pieces[j];
                    long dx = b.X - a.X;
                    long dy = b.Y - a.Y;
                    long minDist = a.Radius + b.Radius;
                    Assert.GreaterOrEqual(dx * dx + dy * dy, minDist * minDist);
                }
            }
        }

        [Test]
        public void CarromEngine_ClassicQueenCover_AndUncoveredReturn()
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            for (int i = 0; i < st.Pieces.Count; i++)
            {
                var p = st.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                if (p.Id == 0) { p.Pocketed = false; p.X = 310_000L; p.Y = 310_000L; }
                else if (p.Id == 1) { p.Pocketed = false; p.X = 0L; p.Y = 0L; }
                else if (p.Id == 2) { p.Pocketed = false; p.X = -200_000L; p.Y = 100_000L; }
                else { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
            }

            // Pocket Queen cleanly
            var o1 = CarromEngine.ExecuteShot(st, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 300_000L,
                AimDirXMicro = 185_609L,
                AimDirYMicro = 616_109L,
                PowerMicro = 420_000L
            });
            Assert.IsTrue(o1.Accepted);
            Assert.IsTrue(o1.QueenPocketedThisShot);
            Assert.AreEqual(QueenState.PendingCoverTeam0, st.QueenState);

            // Miss cover -> Queen returns to spiral clear spot around center & turn passes
            var o2 = CarromEngine.ExecuteShot(st, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 0L,
                AimDirXMicro = -1_000_000L,
                AimDirYMicro = 100_000L,
                PowerMicro = 100_000L
            });
            Assert.IsTrue(o2.QueenReturnedToCenter);
            Assert.AreEqual(QueenState.OnBoard, st.QueenState);
            Assert.AreEqual(1, o2.NextSeat);
        }

        [Test]
        public void CarromEngine_2v2SeatRotation_AndTrickShot3Stars()
        {
            var st2v2 = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 4);
            Assert.AreEqual(0, CarromEngine.GetTeamForSeat(0, 4));
            Assert.AreEqual(1, CarromEngine.GetTeamForSeat(1, 4));
            Assert.AreEqual(0, CarromEngine.GetTeamForSeat(2, 4));
            Assert.AreEqual(1, CarromEngine.GetTeamForSeat(3, 4));

            var ts = CarromEngine.CreateTrickShotMatch(CarromTrickShotCatalog.GetById(1));
            var outc = CarromEngine.ExecuteShot(ts, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = -1_000_000L,
                AimDirXMicro = 496_109L,
                AimDirYMicro = 556_109L,
                PowerMicro = 350_000L
            });
            Assert.IsTrue(outc.MatchFinished);
            Assert.AreEqual(0, outc.WinnerTeam);
            Assert.AreEqual(3, ts.TrickStarsEarned);
        }

        [Test]
        public void SaveStore_EssBackupV2_RoundTrip_AndTamperDetection()
        {
            var data = CarromSaveStore.CreateFresh();
            data.displayName = "Aarav_UnitTest";
            data.eloRating = 1480;
            data.coins = 2450;
            data.accessToken = "secret-must-be-stripped";
            CarromSaveStore.UpsertSagaProgress(data, 1, 3, 1);

            string backup = CarromSaveStore.ExportEssBackupJson(data);
            Assert.IsFalse(backup.Contains("secret-must-be-stripped"), "Session tokens must never be exported in backup files!");

            Assert.IsTrue(CarromSaveStore.TryImportEssBackupJson(backup, out var restored));
            Assert.AreEqual("Aarav_UnitTest", restored.displayName);
            Assert.AreEqual(1480, restored.eloRating);
            Assert.AreEqual(2450, restored.coins);
            Assert.AreEqual(3, CarromSaveStore.GetTotalSagaStars(restored));

            // Tampered backup must fail SHA-256 verification
            string tampered = backup.Replace("2450", "999999");
            Assert.IsFalse(CarromSaveStore.TryImportEssBackupJson(tampered, out _));
        }

        [Test]
        public void CosmeticsCatalog_ZeroPayToWinGuarantee_Verified()
        {
            string path = Path.Combine(Application.dataPath, "Resources", "carrom_cosmetics.json");
            Assert.IsTrue(File.Exists(path), "carrom_cosmetics.json missing from Resources");
            var catalog = JsonUtility.FromJson<CosmeticsCatalogFile>(File.ReadAllText(path));
            Assert.IsTrue(catalog.zeroPayToWinGuarantee);
            Assert.GreaterOrEqual(catalog.items.Length, 10);
            for (int i = 0; i < catalog.items.Length; i++)
            {
                Assert.IsTrue(catalog.items[i].cosmeticOnly, $"Item {catalog.items[i].id} violated cosmeticOnly");
            }
        }

        [Test]
        public void ShareCardRenderer_GeneratesValidPngWithMagicBytes()
        {
            byte[] png = CarromShareCardRenderer.RenderVictoryCardPng("Aarav", "Classic Queen", 24, 11, 28, true, 270, 480);
            Assert.IsNotNull(png);
            Assert.Greater(png.Length, 512);
            // Verify PNG signature: 89 50 4E 47 0D 0A 1A 0A
            Assert.AreEqual(0x89, png[0]);
            Assert.AreEqual(0x50, png[1]);
            Assert.AreEqual(0x4E, png[2]);
            Assert.AreEqual(0x47, png[3]);
        }

        [Test]
        public void AndroidManifest_Unity6GameActivity_HasRequiredThemeLibNameAndAdMobId()
        {
            string manifestPath = Path.Combine(Application.dataPath, "Plugins", "Android", "AndroidManifest.xml");
            Assert.IsTrue(File.Exists(manifestPath), "AndroidManifest.xml missing");
            string xml = File.ReadAllText(manifestPath);

            Assert.IsTrue(xml.Contains("com.unity3d.player.UnityPlayerGameActivity"), "Missing UnityPlayerGameActivity");
            Assert.IsTrue(xml.Contains("android:theme=\"@style/BaseUnityGameActivityTheme\""),
                "Missing AppCompat BaseUnityGameActivityTheme — causes immediate IllegalStateException crash on Android launch!");
            Assert.IsTrue(xml.Contains("android:name=\"android.app.lib_name\"") && xml.Contains("android:value=\"game\""),
                "Missing android.app.lib_name=game metadata required by Unity 6 GameActivity!");
            Assert.IsTrue(xml.Contains("android:name=\"unityplayer.UnityActivity\""),
                "Missing unityplayer.UnityActivity metadata!");
            Assert.IsTrue(xml.Contains("android:hardwareAccelerated=\"true\""),
                "Missing android:hardwareAccelerated=true required for AdMob WebView rendering!");
            Assert.IsTrue(xml.Contains("ca-app-pub-9242941777849545~8872725952"),
                "Missing official Carrom Clash Android AdMob APPLICATION_ID!");
        }

        [Test]
        public void AdMobManager_BalancedMiniclipPolicy_HidesBannerInModalsAndSkipsMatch1Interstitial()
        {
            PlayerPrefs.DeleteKey("ESS_AdMob_LifetimeMatches_V1");
            var go = new GameObject("TestAdMobBalanced");
            try
            {
                var mgr = go.AddComponent<Emperor.Core.AdMobManager>();
                mgr.InitializeConsentAndPreload();
                Assert.GreaterOrEqual(mgr.InterstitialCooldownSec, 30f, "Click interstitial policy uses >= 30s interstitial cooldown.");
                Assert.GreaterOrEqual(mgr.PostRewardedSuppressionSec, 15f, "Requires >= 15s post-rewarded suppression.");
                Assert.AreEqual(1, mgr.AdFreeFirstNGames, "Skip Match 1 only so Match 2+ can monetize cleanly.");

                // Lobby visible when idle; hidden in gameplay by default OR whenever any modal is open!
                Assert.IsTrue(mgr.IsLobbyBannerVisible);
                mgr.SetModalOverlayOpen(true);
                Assert.IsFalse(mgr.IsLobbyBannerVisible, "Banner MUST hide while Lucky Spin / Coin Bucket / Settings modal is open!");
                mgr.SetModalOverlayOpen(false);
                Assert.IsTrue(mgr.IsLobbyBannerVisible);
                mgr.SetGameplayActive(true);
                Assert.IsFalse(mgr.IsLobbyBannerVisible, "Default gameplay MUST stay banner-free unless explicitly opted into top-docked online gameplay banner!");
                mgr.SetBannerAtTop(true);
                Assert.IsTrue(mgr.BannerAtTop);
                Assert.IsFalse(mgr.IsLobbyBannerVisible, "Top banner stays off in gameplay until SetAllowTopBannerInGameplay(true) is explicitly enabled!");
                mgr.SetAllowTopBannerInGameplay(true);
                Assert.IsTrue(mgr.AllowTopBannerInGameplay);
                Assert.IsTrue(mgr.IsLobbyBannerVisible, "Online Carrom gameplay with reserved fixed top dock MUST display top banner!");
                Assert.IsFalse(mgr.CanShowInterstitialNow(), "Interstitials MUST remain blocked during active gameplay even when fixed top banner is visible!");
                mgr.SetModalOverlayOpen(true);
                Assert.IsFalse(mgr.IsLobbyBannerVisible, "Opening Settings/Leave modal during online gameplay MUST hide top banner!");
                mgr.SetModalOverlayOpen(false);
                Assert.IsTrue(mgr.IsLobbyBannerVisible, "Closing modal during online gameplay MUST restore top banner!");
                mgr.ApplyRemotePolicy(new Emperor.Core.EssRemoteAdMobPolicyDto { enabled = true, bannerInGameplay = false, bannerAllowedScreens = new[] { "LOBBY" } });
                Assert.IsTrue(mgr.IsLobbyBannerVisible, "Remote bootstrap policy refresh must NOT strip explicit online fixed-top-dock banner while ads are enabled!");
                mgr.ApplyRemotePolicy(new Emperor.Core.EssRemoteAdMobPolicyDto { enabled = false });
                Assert.IsFalse(mgr.IsLobbyBannerVisible, "Master kill-switch MUST disable online gameplay top banner immediately!");
                mgr.ApplyRemotePolicy(new Emperor.Core.EssRemoteAdMobPolicyDto { enabled = true, bannerAllowedScreens = new[] { "LOBBY" } });
                mgr.SetAllowTopBannerInGameplay(false);
                Assert.IsFalse(mgr.IsLobbyBannerVisible, "Offline gameplay MUST remain banner-free!");
                mgr.SetGameplayActive(false);

                // Dual banner contract (IVT-safe placement):
                // 1) All 4 bottom-nav tabs ("lobby", "tricks", "kitbag", "ranks") -> BOTTOM banner (hidden whenever any modal opens)
                // 2) ALL Gameplay Matches ("play" — Online & Offline vs Bot / Pass & Play / Trick Shots) -> TOP fixed banner dock (far from bottom Striker drag/aim zone!)
                // 3) ZERO banner on World Club Tour ("tour" Mumbai/Dubai), VS, Victory, or open modals!
                Assert.IsTrue(CarromClashApp.ShouldShowCarromBannerForScreen("lobby", false), "Lobby MUST show bottom banner.");
                Assert.IsFalse(CarromClashApp.ShouldBannerBeAtTopForScreen("lobby", false), "Lobby banner MUST be anchored at BOTTOM.");
                Assert.IsFalse(CarromClashApp.ShouldShowCarromBannerForScreen("lobby", true), "Modals on Lobby MUST suppress bottom banner.");
                Assert.IsTrue(CarromClashApp.ShouldShowCarromBannerForScreen("tricks", false), "Tricks tab MUST show bottom banner.");
                Assert.IsFalse(CarromClashApp.ShouldBannerBeAtTopForScreen("tricks", false), "Tricks banner MUST be anchored at BOTTOM.");
                Assert.IsFalse(CarromClashApp.ShouldShowCarromBannerForScreen("tricks", true), "Modals on Tricks MUST suppress bottom banner.");
                Assert.IsTrue(CarromClashApp.ShouldShowCarromBannerForScreen("kitbag", false), "Armory (Kit Bag) tab MUST show bottom banner.");
                Assert.IsFalse(CarromClashApp.ShouldBannerBeAtTopForScreen("kitbag", false), "Armory banner MUST be anchored at BOTTOM.");
                Assert.IsFalse(CarromClashApp.ShouldShowCarromBannerForScreen("kitbag", true), "Modals on Armory MUST suppress bottom banner.");
                Assert.IsTrue(CarromClashApp.ShouldShowCarromBannerForScreen("ranks", false), "Ranks tab MUST show bottom banner.");
                Assert.IsFalse(CarromClashApp.ShouldBannerBeAtTopForScreen("ranks", false), "Ranks banner MUST be anchored at BOTTOM.");
                Assert.IsFalse(CarromClashApp.ShouldShowCarromBannerForScreen("ranks", true), "Modals on Ranks MUST suppress bottom banner.");
                Assert.IsTrue(CarromClashApp.ShouldShowCarromBannerForScreen("play", false, isOnlineMatch: true), "Online main Carrom board MUST enable fixed top banner.");
                Assert.IsTrue(CarromClashApp.ShouldBannerBeAtTopForScreen("play", isOnlineMatch: true), "Online gameplay banner MUST be anchored at TOP.");
                Assert.IsTrue(CarromClashApp.ShouldShowCarromBannerForScreen("play", false, isOnlineMatch: false), "Offline Carrom matches MUST enable fixed top banner (IVT-safe away from Striker).");
                Assert.IsTrue(CarromClashApp.ShouldBannerBeAtTopForScreen("play", isOnlineMatch: false), "Offline gameplay banner MUST be anchored at TOP.");
                Assert.IsFalse(CarromClashApp.ShouldShowCarromBannerForScreen("tour", false), "World Club Tour (Mumbai/Dubai) MUST NOT show banner.");
                Assert.IsFalse(CarromClashApp.ShouldShowCarromBannerForScreen("vs", false), "Matchmaking VS MUST NOT show banner.");
                Assert.IsFalse(CarromClashApp.ShouldShowCarromBannerForScreen("victory", false), "Victory screen MUST NOT show banner.");
                Assert.IsFalse(CarromClashApp.ShouldShowCarromBannerForScreen("play", true, isOnlineMatch: true), "Modals during online matches MUST suppress banner.");
                Assert.IsFalse(CarromClashApp.ShouldShowCarromBannerForScreen("play", true, isOnlineMatch: false), "Modals during offline matches MUST suppress banner.");
                Assert.IsFalse(CarromClashApp.ShouldShowCarromBannerForScreen("tour", true), "Modals must suppress banner.");

                // Collapsing banner dock contract: ZERO empty space when no banner is loaded (0px), compact 320x50 (+4dp hairline) when loaded!
                Assert.IsFalse(CarromClashApp.ShouldReserveFixedTopBannerDock("play", isOnlineMatch: true));
                Assert.IsFalse(CarromClashApp.ShouldReserveFixedTopBannerDock("play", isOnlineMatch: false));
                Assert.IsFalse(CarromClashApp.ShouldReserveFixedTopBannerDock("lobby", isOnlineMatch: false));
                Assert.AreEqual(0, CarromClashApp.ComputeReservedTopBannerPx(2400, 420f), "Unloaded banner must NEVER reserve empty space.");
                Assert.AreEqual(0, CarromClashApp.ComputeEffectiveBannerInsetPx(0, 420f, 2400), "0px reported banner MUST collapse dock cleanly to 0px.");
                Assert.AreEqual(141, CarromClashApp.ComputeEffectiveBannerInsetPx(131, 420f, 2400), "420dpi compact 50dp banner (131px) + 4dp hairline (10px) = 141px.");
                Assert.AreEqual(157, CarromClashApp.ComputeEffectiveBannerInsetPx(420, 420f, 2400), "Oversized reported heights MUST clamp strictly to compact 56dp (147px) + 4dp (10px) = 157px, preventing giant ~110dp banners.");

                // SafeArea top & bottom padding shrink ComputedTopNorm / raise ComputedBottomNorm cleanly above/below banners
                var fitterGo = new GameObject("TestSafeAreaTop", typeof(RectTransform), typeof(CarromSafeAreaFitter));
                try
                {
                    var fitter = fitterGo.GetComponent<CarromSafeAreaFitter>();
                    fitter.SetExtraTopPx(160);
                    Assert.Less(fitter.ComputedTopNorm, 0.99f);
                    fitter.SetExtraTopPx(0);
                    fitter.SetExtraBottomPx(160);
                    Assert.Greater(fitter.ComputedBottomNorm, 0.05f, "Lobby bottom banner must raise safe-area bottom inset above the banner.");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(fitterGo);
                }

                // 3D Carrom board framing stays strictly between Row-2 HUD bottom (0.858) and Slider top (0.118) with fixed top banner across 16:9, 19.5:9 & 20:9!
                float[] testAspects = { 0.45f, 0.461f, 0.5625f };
                float[] testTopInsets = { 0.125f, 0.210f };
                for (int ai = 0; ai < testAspects.Length; ai++)
                {
                    for (int ti = 0; ti < testTopInsets.Length; ti++)
                    {
                        float asp = testAspects[ai];
                        float topIn = testTopInsets[ti];
                        CarromTabletop3D.ComputeBoardFraming(asp, 22f, topIn, 0f, out float dist, out float upShift);
                        Assert.Greater(upShift, 0f, $"Top banner dock (topIn={topIn}) must shift camera lookTarget along +upDir so board clears lowered HUD.");
                        float tanHalfV = Mathf.Tan(11f * Mathf.Deg2Rad);
                        float fullH = 2f * dist * tanHalfV;
                        float boardCenterY = 0.50f - (upShift / fullH);
                        float boardHalfH = 5.20f / fullH;
                        float safeTopY = 1f - topIn;
                        float safeBotY = 0.014f;
                        float safeH = safeTopY - safeBotY;
                        float hudBottomY = safeBotY + 0.858f * safeH;
                        float sliderTopY = safeBotY + 0.118f * safeH;
                        Assert.Less(boardCenterY + boardHalfH, hudBottomY, $"Board top edge must stay strictly below Row-2 HUD bottom (asp={asp}, topIn={topIn}).");
                        Assert.Greater(boardCenterY - boardHalfH, sliderTopY, $"Board bottom edge must stay strictly above Striker Slider top (asp={asp}, topIn={topIn}).");
                    }
                }

                // Native top banner bridges exist on both Android & iOS with retry, elevation, and diagnostics
                string pkgPlugins = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "packages", "com.emperorsmartsolutions.core", "Runtime", "Plugins"));
                string androidBridgeSrc = File.ReadAllText(Path.Combine(pkgPlugins, "Android", "EssAdMobBridge.java"));
                string iosBridgeSrc = File.ReadAllText(Path.Combine(pkgPlugins, "iOS", "EssAdMobBridge.mm"));
                Assert.IsTrue(androidBridgeSrc.Contains("setBannerAtTop"));
                Assert.IsTrue(androidBridgeSrc.Contains("scheduleVisibleBannerRetryLocked"));
                Assert.IsTrue(androidBridgeSrc.Contains("setElevation(64f)"));
                Assert.IsTrue(androidBridgeSrc.Contains("gma_banner_load_fail:"));
                Assert.IsTrue(androidBridgeSrc.Contains("AdSize.BANNER"), "Android banner must use compact 320x50dp AdSize.BANNER.");
                Assert.IsTrue(androidBridgeSrc.Contains("NATIVE_MEDIA_ASPECT_RATIO_ANY"), "Android Native Advanced must allow Any media aspect ratio.");
                Assert.IsTrue(iosBridgeSrc.Contains("GADAdSizeBanner"), "iOS banner must use compact 320x50pt GADAdSizeBanner.");
                Assert.IsFalse(iosBridgeSrc.Contains("GADLargeAnchoredAdaptiveBannerAdSizeWithWidth"), "iOS banner must NOT use oversized GADLargeAnchoredAdaptiveBannerAdSizeWithWidth.");
                Assert.IsTrue(iosBridgeSrc.Contains("GADMediaAspectRatioAny"), "iOS Native Advanced must allow Any media aspect ratio for higher fill.");
                Assert.IsTrue(androidBridgeSrc.Contains("gma_interstitial_load_fail:"));
                Assert.IsTrue(androidBridgeSrc.Contains("getDiagnosticSummaryJson"));
                Assert.IsTrue(iosBridgeSrc.Contains("EssIosAdMob_SetBannerAtTop"));
                Assert.IsTrue(iosBridgeSrc.Contains("[self.bannerView layoutIfNeeded]"));
                Assert.IsTrue(iosBridgeSrc.Contains("self.interstitialLoading = NO;"));

                // Google AdMob Native Advanced Full-Screen Overlay (3 -> 2 -> 1 countdown + instant X outside NativeAdView + AdChoices + Ad label + disposal)
                Assert.IsTrue(androidBridgeSrc.Contains("showNativeAdOverlay"), "Android bridge must expose showNativeAdOverlay.");
                Assert.IsTrue(androidBridgeSrc.Contains("NativeAdOptions.ADCHOICES_TOP_LEFT"), "Android Native Advanced must place AdChoices cleanly at top-left.");
                Assert.IsTrue(androidBridgeSrc.Contains("adBadge.setText(\"Ad\")"), "Android Native Advanced must show visible Ad attribution label.");
                Assert.IsTrue(androidBridgeSrc.Contains("new MediaView(activity)"), "Android Native Advanced must bind real SDK MediaView.");
                Assert.IsTrue(androidBridgeSrc.Contains("destroyAllNativeAdsLocked()"), "Android Native Advanced must dispose native resources on lifecycle teardown.");
                Assert.IsTrue(androidBridgeSrc.Contains("closeBtn.setContentDescription(\"Close ad\")"), "Android Native Advanced must provide accessible Close (X) button outside NativeAdView.");
                Assert.IsTrue(androidBridgeSrc.Contains("sNativeCloseUnlocked = true;"), "Android Native Advanced must count 3 -> 2 -> 1 then unlock X Close button.");
                Assert.IsTrue(iosBridgeSrc.Contains("EssIosAdMob_ShowNativeAdOverlay"), "iOS bridge must expose EssIosAdMob_ShowNativeAdOverlay.");
                Assert.IsTrue(iosBridgeSrc.Contains("GADAdChoicesPositionTopLeftCorner"), "iOS Native Advanced must place AdChoices cleanly at top-left.");
                Assert.IsTrue(iosBridgeSrc.Contains("adBadge.text = @\"  Ad  \""), "iOS Native Advanced must show visible Ad attribution label.");
                Assert.IsTrue(iosBridgeSrc.Contains("GADMediaView"), "iOS Native Advanced must bind real SDK GADMediaView.");
                Assert.IsTrue(iosBridgeSrc.Contains("ctaBtn.userInteractionEnabled = NO"), "iOS Native Advanced CTA button must disable direct touch so GADNativeAdView registers clicks.");
                Assert.IsTrue(iosBridgeSrc.Contains("strongSelf.nativeCloseUnlocked = YES;"), "iOS Native Advanced must count 3 -> 2 -> 1 then unlock X Close button.");
                Assert.IsTrue(iosBridgeSrc.Contains("dismissNativeAdOverlayWithReason"), "iOS Native Advanced must dispose overlay & native ad on dismiss/dealloc.");

                // Native Advanced unit configuration + Editor/Debug Test-ID guard + graceful callback execution
                mgr.ConfigureProductionNativeUnitId("ca-app-pub-9242941777849545/8401952667");
                Assert.AreEqual("ca-app-pub-9242941777849545/8401952667", mgr.ConfiguredNativeUnitId);
                Assert.AreEqual(Emperor.Core.AdMobManager.AndroidTestNativeId, mgr.ResolvePlacementUnitId("interstitial_lobby_play_online", "NATIVE", forceIosPlatform: false), "Editor/Debug must always use Google Test Native Android ID.");
                Assert.AreEqual(Emperor.Core.AdMobManager.IosTestNativeId, mgr.ResolvePlacementUnitId("interstitial_lobby_play_online", "NATIVE", forceIosPlatform: true), "Editor/Debug must always use Google Test Native iOS ID.");
                bool nativeOverlayProceeded = false;
                Assert.IsTrue(mgr.ShowNativeAdOverlayThen("interstitial_lobby_play_online", () => nativeOverlayProceeded = true, countdownSec: 3));
                Assert.IsTrue(nativeOverlayProceeded, "ShowNativeAdOverlayThen must always invoke onClosed callback cleanly.");
                mgr.SetGameplayActive(true);
                bool nativeGameplayBypass = false;
                Assert.IsFalse(mgr.ShowNativeAdOverlayThen("interstitial_lobby_play_online", () => nativeGameplayBypass = true, countdownSec: 3), "Native overlay must NEVER fire while active gameplay is running.");
                Assert.IsTrue(nativeGameplayBypass, "Gameplay guard must still invoke callback without stalling.");
                mgr.SetGameplayActive(false);
                mgr.DismissNativeAdOverlay();
                Assert.IsFalse(mgr.IsNativeOverlayBusy);

                // Match 1 NEVER shows an interstitial
                Assert.IsFalse(mgr.RecordCompletedMatchAndTryShowInterstitial(), "Match 1 must NEVER fire an interstitial.");
                Assert.AreEqual(1, mgr.CompletedMatchesThisSession);

                bool goHomeCallbackRan = false;
                Assert.IsFalse(mgr.RecordCompletedMatchAndShowInterstitialThen(() => goHomeCallbackRan = true), "Match 2 with no preloaded ad must still invoke onClosed callback cleanly.");
                Assert.IsTrue(goHomeCallbackRan, "RecordCompletedMatchAndShowInterstitialThen must ALWAYS invoke its post-ad navigation callback.");

                // Regression: tapping Go Home (CLUB LOUNGE) after winning MUST NEVER re-open Victory screen when late MATCH_FINISHED or finished ROOM_STATE_SYNC arrives during/after the ad!
                Assert.IsFalse(CarromClashApp.ShouldAcceptOnlineMatchFinished("lobby", true, true, "match_99", ""), "Late MATCH_FINISHED while on Lobby must NEVER re-open Victory!");
                Assert.IsFalse(CarromClashApp.ShouldAcceptOnlineMatchFinished("victory", true, true, "match_99", ""), "Duplicate MATCH_FINISHED while already on Victory must be ignored!");
                Assert.IsFalse(CarromClashApp.ShouldAcceptOnlineMatchFinished("play", false, true, "match_99", ""), "MATCH_FINISHED after ClearExitedMatchState (isOnlineMatch=false) must be ignored!");
                Assert.IsFalse(CarromClashApp.ShouldAcceptOnlineMatchFinished("play", true, false, "match_99", ""), "MATCH_FINISHED when _matchState is null must be ignored!");
                Assert.IsFalse(CarromClashApp.ShouldAcceptOnlineMatchFinished("play", true, true, "match_99", "match_99"), "Already-dismissed matchId must NEVER re-open Victory!");
                Assert.IsTrue(CarromClashApp.ShouldAcceptOnlineMatchFinished("play", true, true, "match_100", "match_99"), "Active online match on gameplay screen accepts new MATCH_FINISHED.");
                Assert.IsFalse(CarromClashApp.ShouldAutoRejoinFromRoomStateSync("lobby", hasMatchState: false, stateIsFinished: true), "Finished ROOM_STATE_SYNC after returning from ad must NEVER re-open gameplay/Victory!");
                Assert.IsTrue(CarromClashApp.ShouldAutoRejoinFromRoomStateSync("lobby", hasMatchState: false, stateIsFinished: false), "Unfinished active match still supports crash-recovery auto-rejoin.");
            }
            finally
            {
                PlayerPrefs.DeleteKey("ESS_AdMob_LifetimeMatches_V1");
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AcousticWavLibrary_All18RealisticCarromAudioFilesPresentAndValidRiff()
        {
            string audioDir = Path.Combine(Application.dataPath, "Resources", "Audio");
            string[] expected =
            {
                "sfx_clack_soft.wav", "sfx_clack_mid.wav", "sfx_clack_hard.wav",
                "sfx_rail_cushion_soft.wav", "sfx_rail_cushion_hard.wav",
                "sfx_pocket_drop_1.wav", "sfx_pocket_drop_2.wav",
                "sfx_powder_slide.wav", "sfx_striker_flick.wav",
                "sfx_ui_wood_tap.wav", "sfx_aim_tick.wav", "sfx_wheel_tick.wav",
                "sfx_foul_knock.wav", "sfx_queen_santoor.wav", "sfx_kitbox_open.wav",
                "sfx_victory_club.wav", "sfx_coin_fly_clink.wav", "amb_club_lounge_loop.wav"
            };
            for (int i = 0; i < expected.Length; i++)
            {
                string full = Path.Combine(audioDir, expected[i]);
                Assert.IsTrue(File.Exists(full), $"Missing studio WAV: {expected[i]}");
                byte[] bytes = File.ReadAllBytes(full);
                Assert.Greater(bytes.Length, 1024, $"Studio WAV unexpectedly small: {expected[i]}");
                Assert.AreEqual((byte)'R', bytes[0]);
                Assert.AreEqual((byte)'I', bytes[1]);
                Assert.AreEqual((byte)'F', bytes[2]);
                Assert.AreEqual((byte)'F', bytes[3]);
            }
        }

        [Test]
        public void AvatarLoader_HollowRingSprite_HasTransparentCenterAndOpaqueStroke()
        {
            Sprite ring = CarromAvatarLoader.GetHollowRingSprite(192, 0.055f);
            Assert.IsNotNull(ring);
            Assert.IsNotNull(ring.texture);
            Assert.AreEqual(192, ring.texture.width);

            // Center must be 100% transparent so VS radar rings NEVER render as foggy solid circles
            Color32 center = ring.texture.GetPixel(96, 96);
            Assert.AreEqual(0, center.a, "Hollow radar ring center pixel must have alpha == 0.");

            // Ring stroke pixel near radius ~0.935 (x = 96 + 89 = 185, y = 96) must be opaque
            Color32 stroke = ring.texture.GetPixel(185, 96);
            Assert.Greater(stroke.a, 200, "Hollow radar ring stroke pixel must have alpha > 200.");
        }

        [Test]
        public void ProceduralPieces_CoinAndQueenSprites_GenerateValidOpaqueDiscs()
        {
            Sprite white = ProceduralCarromPieces3D.GetWhiteCoinSprite();
            Sprite black = ProceduralCarromPieces3D.GetBlackCoinSprite();
            Sprite queen = ProceduralCarromPieces3D.GetQueenSprite();

            Assert.IsNotNull(white);
            Assert.IsNotNull(black);
            Assert.IsNotNull(queen);
            Assert.AreEqual(256, white.texture.width);
            Assert.Greater(white.texture.GetPixel(128, 128).a, 0.95f);
            Assert.Greater(black.texture.GetPixel(128, 128).a, 0.95f);
            Assert.Greater(queen.texture.GetPixel(128, 128).a, 0.95f);
            Assert.Less(queen.texture.GetPixel(0, 0).a, 0.01f, "Corner outside disc must stay transparent.");
        }

        [Test]
        public void SocialHud_DismissFloatingToast_HidesActiveToastImmediately()
        {
            var go = new GameObject("TestSocialHudRoot", typeof(RectTransform));
            try
            {
                var hud = go.AddComponent<Emperor.Core.UI.EssGameSocialHud>();
                hud.Initialize(
                    go.transform,
                    "carrom_clash_021",
                    new Emperor.Core.UI.EssSocialHudTheme
                    {
                        PanelBg = Color.black,
                        HeaderBg = Color.black,
                        Accent = Color.yellow,
                        AccentSecondary = Color.green,
                        TextPrimary = Color.white,
                        TextMuted = Color.gray,
                        ButtonBg = Color.gray,
                        Danger = Color.red
                    },
                    null, null, null,
                    new Vector2(0.75f, 0.13f),
                    new Vector2(0.95f, 0.18f));

                hud.ReceiveRemoteChat("rival_1", "Anjali_Pure", "Nice shot!", "quick");
                Assert.IsTrue(hud.IsToastVisible, "Remote chat should display floating toast.");

                hud.DismissFloatingToast();
                Assert.IsFalse(hud.IsToastVisible, "DismissFloatingToast() must hide active toast immediately before match callouts.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CarromEngine_ClassicQueenLastCoinWhileQueenOnBoard_ReturnsCoinAndContinuesMatch()
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            // Leave Queen on board + 1 white piece far away + 1 black piece directly in front of Pocket 0
            var sPos = CarromEngine.GetStrikerBaselinePosition(0, 2, 0L);
            long sx = sPos.X;
            long sy = sPos.Y;
            long px = CarromEngine.Pockets[0].X;
            long py = CarromEngine.Pockets[0].Y;
            long dx = px - sx;
            long dy = py - sy;

            for (int i = 0; i < st.Pieces.Count; i++)
            {
                var p = st.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                if (p.Id == 0) { p.Pocketed = false; p.X = 0L; p.Y = 0L; } // Queen still on board
                else if (p.Id == 1) { p.Pocketed = false; p.X = -260_000L; p.Y = 200_000L; } // Team 0 white
                else if (p.Id == 2)
                {
                    p.Pocketed = false;
                    p.X = sx + (dx * 9L) / 10L;
                    p.Y = sy + (dy * 9L) / 10L;
                }
                else { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
            }

            var outc = CarromEngine.ExecuteShot(st, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 0L,
                AimDirXMicro = dx,
                AimDirYMicro = dy,
                PowerMicro = 450_000L
            });

            Assert.IsTrue(outc.Accepted);
            Assert.IsFalse(outc.MatchFinished, "Clearing opponent's last coin while Queen is on board must return a penalty coin and keep the match alive.");
            Assert.GreaterOrEqual(outc.PenaltyPiecesReturned, 1, "Last Black coin must be returned to center when Queen is still OnBoard.");
            Assert.IsFalse(outc.ExtraTurnAwarded, "Foul returning last Black coin passes turn.");
            Assert.AreEqual(1, st.Pieces.FindAll(p => p.Kind == PieceKind.Black && !p.Pocketed).Count, "Black coin restored to board.");
        }

        [Test]
        public void CarromBotBrain_2v2EastAndWestSeats_BreakIntoCenterRack()
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 4);

            st.ActiveSeat = 1; // East baseline -> must aim West (AimDirXMicro < 0)
            var eastShot = CarromBotBrain.ComputeShot(st, CarromBotTier.ClubRegular);
            Assert.Less(eastShot.AimDirXMicro, -100_000L, "2v2 Seat 1 (East) opening break must aim West toward the center rack.");

            st.ActiveSeat = 3; // West baseline -> must aim East (AimDirXMicro > 0)
            var westShot = CarromBotBrain.ComputeShot(st, CarromBotTier.ClubRegular);
            Assert.Greater(westShot.AimDirXMicro, 100_000L, "2v2 Seat 3 (West) opening break must aim East toward the center rack.");
        }

        [Test]
        public void ReleaseV1042_Android44_Ios35_AndRefreshTokenStrippedFromBackup()
        {
            Assert.AreEqual(44, CarromBuildConfig.CurrentAndroidVersionCode, "v1.0.42 Android release requires versionCode 44.");
            Assert.AreEqual(35, CarromBuildConfig.CurrentIosBuildNumber, "v1.0.29 iOS release requires build number 35 (embeds dynamic FBAudienceNetwork.framework).");
            var data = CarromSaveStore.CreateFresh();
            data.accessToken = "jwt-access-secret";
            data.refreshToken = "jwt-refresh-secret";
            string backup = CarromSaveStore.ExportEssBackupJson(data);
            Assert.IsFalse(backup.Contains("jwt-access-secret"), "accessToken must never leak in .essbackup");
            Assert.IsFalse(backup.Contains("jwt-refresh-secret"), "refreshToken must never leak in .essbackup");
        }

        [Test]
        public void AdMobManager_SsvOverloadAndRealImpressionOnly()
        {
            var go = new GameObject("TestAdMobSsv");
            try
            {
                var mgr = go.AddComponent<Emperor.Core.AdMobManager>();
                int bannerImpressions = 0;
                mgr.OnAdTelemetryEvent += (ev, fmt) =>
                {
                    if (ev == "AD_IMPRESSION" && fmt == "banner") bannerImpressions++;
                };
                mgr.InitializeConsentAndPreload();
                mgr.SetModalOverlayOpen(true);
                mgr.SetModalOverlayOpen(false);
                Assert.AreEqual(0, bannerImpressions, "Toggling banner visibility must NEVER emit fake AD_IMPRESSION events.");

                mgr.OnNativeAdImpression("banner");
                Assert.AreEqual(1, bannerImpressions, "Real native onAdImpression callback must emit AD_IMPRESSION.");

                bool cbFired = false;
                mgr.ShowRewardedAd(earned => cbFired = earned, "user_test_1", "lucky_spin");
                Assert.IsTrue(cbFired, "Editor/dev SSV rewarded overload should invoke callback cleanly.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CarromClashApp_SourceContainsZeroUnsupportedDegreeGlyphs()
        {
            string appPath = Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs");
            Assert.IsTrue(File.Exists(appPath));
            string src = File.ReadAllText(appPath);
            Assert.IsFalse(src.Contains("°"), "Static JetBrainsMono-Bold SDF lacks the degree symbol; use 'DEG' instead.");
        }

        [Test]
        public void CarromBotBrain_ClutteredBaseline_AlwaysProducesAcceptedShotWithoutStalling()
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            st.ActiveSeat = 1; // North bot seat
            // Deliberately clutter center of North baseline with a coin so slide clamping MUST engage
            Vec2Micro northCenter = CarromEngine.GetStrikerBaselinePosition(1, 2, 0L);
            st.Pieces[0].X = northCenter.X;
            st.Pieces[0].Y = northCenter.Y;
            st.Pieces[0].Pocketed = false;

            ShotCommand cmd = CarromBotBrain.ComputeShot(st, CarromBotTier.ClubRegular);
            Assert.AreEqual(1, cmd.Seat);
            ShotOutcome outc = CarromEngine.ExecuteShot(st, cmd);
            Assert.IsTrue(outc.Accepted, $"Bot shot on cluttered baseline must be accepted (got {outc.RejectReason}).");
            if (!outc.ExtraTurnAwarded && !outc.MatchFinished)
            {
                Assert.AreEqual(0, st.ActiveSeat, "Non-scoring bot shot must hand turn strictly back to Seat 0.");
            }
        }

        [Test]
        public void CarromWsOutbox_PrioritizesCriticalShotsAndCoalescesAimPreviews()
        {
            var outbox = new CarromWsOutbox();
            for (int i = 0; i < 30; i++)
            {
                outbox.Enqueue($"{{\"type\":\"AIM_PREVIEW\",\"seq\":{i}}}", isCoalescedPreview: true);
            }
            outbox.Enqueue("{\"type\":\"SUBMIT_SHOT\",\"clientShotSeq\":1}", isCoalescedPreview: false);
            outbox.Enqueue("{\"type\":\"PING\"}", isCoalescedPreview: false);

            Assert.IsTrue(outbox.TryDequeue(out string first));
            Assert.AreEqual("{\"type\":\"SUBMIT_SHOT\",\"clientShotSeq\":1}", first, "Critical SUBMIT_SHOT must ALWAYS dequeue ahead of coalesced AIM_PREVIEW frames.");

            Assert.IsTrue(outbox.TryDequeue(out string second));
            Assert.AreEqual("{\"type\":\"PING\"}", second, "Critical frames must preserve strict FIFO order.");

            Assert.IsTrue(outbox.TryDequeue(out string third));
            Assert.AreEqual("{\"type\":\"AIM_PREVIEW\",\"seq\":29}", third, "Rapid AIM_PREVIEW frames must coalesce to strictly the latest frame.");

            Assert.IsFalse(outbox.TryDequeue(out _), "No stale AIM_PREVIEW backlog should remain after dequeuing the single latest frame.");
        }

        private static CarromMatchState BuildQueenEndgame(bool includeSpareWhite)
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            for (int i = 0; i < st.Pieces.Count; i++)
            {
                var p = st.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                if (p.Id == 0) { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
                else if (p.Id == 1) { p.Pocketed = false; p.X = 335_000L; p.Y = 335_000L; }
                else if (p.Id == 3) { p.Pocketed = false; p.X = -250_000L; p.Y = 0L; }
                else if (p.Id == 5 && includeSpareWhite) { p.Pocketed = false; p.X = -380_000L; p.Y = 250_000L; }
                else if (p.Id == 2) { p.Pocketed = false; p.X = -250_000L; p.Y = 180_000L; }
                else if (p.Id == 4) { p.Pocketed = false; p.X = 120_000L; p.Y = -60_000L; }
                else { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
            }
            st.QueenState = QueenState.CoveredTeam0;
            return st;
        }

        [Test]
        public void ClassicQueen_CoveredQueenRequiresAll9OwnCoins_AndLastDiscBeforeQueenReturnsCoin()
        {
            var winShot = new ShotCommand { Seat = 0, StrikerSlideMicro = -1_000_000L, AimDirXMicro = 581_109L, AimDirYMicro = 641_109L, PowerMicro = 340_000L };

            // 8th own coin + Covered Queen -> MUST NOT win early while the 9th White remains on board!
            var st8 = BuildQueenEndgame(includeSpareWhite: false);
            ShotOutcome out8 = CarromEngine.ExecuteShot(st8, winShot);
            Assert.IsTrue(out8.Accepted);
            Assert.IsFalse(out8.StrikerFouled);
            Assert.IsFalse(st8.IsFinished, "Covered Queen + 8 own coins must NOT end the match while 1 White remains.");
            Assert.AreEqual(1, st8.Pieces.FindAll(p => p.Kind == PieceKind.White && !p.Pocketed).Count, "9th own coin remains playable on board.");

            // Sinking the 9th own coin when Queen is already Covered -> wins cleanly with 0 own coins remaining!
            var st9 = BuildQueenEndgame(includeSpareWhite: false);
            st9.Pieces.Find(p => p.Id == 3).Pocketed = true;
            ShotOutcome out9 = CarromEngine.ExecuteShot(st9, winShot);
            Assert.IsTrue(out9.Accepted);
            Assert.IsTrue(st9.IsFinished, "Covered Queen + all 9 own coins pocketed must end the match immediately.");
            Assert.AreEqual(0, st9.WinnerTeam);
            Assert.AreEqual(0, st9.Pieces.FindAll(p => p.Kind == PieceKind.White && !p.Pocketed).Count, "All 9 White coins cleared.");

            // Sinking last coin while Red Queen is still OnBoard -> Foul returns 1 coin to center & continues match!
            var stLastBeforeQueen = BuildQueenEndgame(includeSpareWhite: false);
            stLastBeforeQueen.Pieces.Find(p => p.Id == 3).Pocketed = true;
            var queenPiece = stLastBeforeQueen.Pieces.Find(p => p.Kind == PieceKind.Queen);
            queenPiece.Pocketed = false;
            queenPiece.X = -420_000L;
            queenPiece.Y = 300_000L;
            stLastBeforeQueen.QueenState = QueenState.OnBoard;
            ShotOutcome outFoulQueen = CarromEngine.ExecuteShot(stLastBeforeQueen, winShot);
            Assert.IsTrue(outFoulQueen.Accepted);
            Assert.GreaterOrEqual(outFoulQueen.PenaltyPiecesReturned, 1, "Clearing last coin while Queen OnBoard must return 1 penalty coin.");
            Assert.IsFalse(stLastBeforeQueen.IsFinished, "Sinking last coin before Queen must never finish the match.");
            Assert.GreaterOrEqual(stLastBeforeQueen.Pieces.FindAll(p => p.Kind == PieceKind.White && !p.Pocketed).Count, 1);

            // Striker foul returns a penalty White -> never a false win.
            var stFoul = BuildQueenEndgame(includeSpareWhite: false);
            stFoul.Pieces.Find(p => p.Id == 1).Pocketed = true;
            ShotOutcome outFoul = CarromEngine.ExecuteShot(stFoul, new ShotCommand { Seat = 0, StrikerSlideMicro = 1_000_000L, AimDirXMicro = 171_000L, AimDirYMicro = -111_000L, PowerMicro = 450_000L });
            Assert.IsTrue(outFoul.StrikerFouled);
            Assert.AreEqual(1, outFoul.PenaltyPiecesReturned);
            Assert.IsFalse(stFoul.IsFinished, "A striker foul must never trigger a false win.");
        }

        [Test]
        public void CarromTabletop3D_StalePocketDrops_NeverHideReturnedStrikerOrPenaltyCoin()
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.DiscPool, 2);
            st.Pieces.Find(p => p.Id == 1).Pocketed = true; // own White available for penalty return
            st.Pieces.Find(p => p.Id == 2).Pocketed = true; // opponent Black stays legitimately pocketed

            ShotOutcome outcome = CarromEngine.ExecuteShot(st, new ShotCommand { Seat = 0, StrikerSlideMicro = 1_000_000L, AimDirXMicro = 171_000L, AimDirYMicro = -111_000L, PowerMicro = 450_000L });
            Assert.IsTrue(outcome.StrikerFouled, "Setup must reproduce a striker pocket foul.");
            Assert.AreEqual(1, outcome.PenaltyPiecesReturned);

            // After FinalizeLiveShot the striker (id 99) and the returned White are back on the board ->
            // their in-flight 0.38s pocket-drop animations are stale and must be cancelled, never hide them.
            Assert.IsTrue(CarromTabletop3D.IsPocketDropStale(st, 99), "Returned striker drop animation must be cancelled.");
            Assert.IsTrue(CarromTabletop3D.IsPocketDropStale(st, 1), "Returned penalty coin drop animation must be cancelled.");
            Assert.IsFalse(CarromTabletop3D.IsPocketDropStale(st, 2), "Legitimately pocketed coin keeps its drop animation.");
        }

        [Test]
        public void AimSensitivity_ProfilesAreMonotonicAndCalmerThanLegacy()
        {
            CarromAimTuning low = CarromTabletop3D.GetAimTuning(CarromAimSensitivity.Low);
            CarromAimTuning normal = CarromTabletop3D.GetAimTuning(CarromAimSensitivity.Normal);
            CarromAimTuning high = CarromTabletop3D.GetAimTuning(CarromAimSensitivity.High);

            // All profiles have wider pull travel and larger cancel deadzone than legacy (2.65f / 0.22f)
            Assert.Greater(low.MaxPullWorld, normal.MaxPullWorld);
            Assert.Greater(normal.MaxPullWorld, high.MaxPullWorld);
            Assert.Greater(high.MaxPullWorld, 2.65f);

            Assert.Greater(low.CancelDeadzoneWorld, normal.CancelDeadzoneWorld);
            Assert.Greater(normal.CancelDeadzoneWorld, high.CancelDeadzoneWorld);
            Assert.Greater(high.CancelDeadzoneWorld, 0.22f);

            // Same mid-pull magnitude (1.5 world units) produces calmer power on Low < Normal < High
            float pLow = CarromTabletop3D.EvaluateNormalizedPower(1.5f, low);
            float pNormal = CarromTabletop3D.EvaluateNormalizedPower(1.5f, normal);
            float pHigh = CarromTabletop3D.EvaluateNormalizedPower(1.5f, high);
            Assert.Less(pLow, pNormal);
            Assert.Less(pNormal, pHigh);
            Assert.Less(pNormal, 1.5f / 2.65f, "Default Normal sensitivity must be noticeably calmer than legacy linear pull.");
        }

        [Test]
        public void AimFilter_SmoothsMicroJitter_AndStabilizesThumbLiftRelease()
        {
            CarromAimTuning normal = CarromTabletop3D.GetAimTuning(CarromAimSensitivity.Normal);

            // Small 2-degree tremor over 1 frame (16ms) must be heavily damped (< 0.45 deg shift)
            float dampedMicro = CarromTabletop3D.StepSmoothedAimAngleDeg(90f, 92f, 0.016f, normal);
            Assert.Less(Mathf.Abs(dampedMicro - 90f), 0.45f, "Micro-jitter near pocket alignment should be calmly damped.");

            // Wide 45-degree board sweep over 16ms should respond significantly faster than micro-damping ratio
            float wideSweep = CarromTabletop3D.StepSmoothedAimAngleDeg(90f, 135f, 0.016f, normal);
            Assert.Greater(wideSweep - 90f, 10f, "Wide board sweeps must stay responsive without feeling sluggish.");

            // 55ms release stabilization buffer picks the steady pre-lift sample instead of the last-frame capacitive roll-off
            var ring = new AimStabilitySample[6];
            ring[0] = new AimStabilitySample { Timestamp = 10.000f, Dir = Vector2.up, Power01 = 0.65f, Valid = true };
            ring[1] = new AimStabilitySample { Timestamp = 10.052f, Dir = Vector2.up, Power01 = 0.65f, Valid = true };
            ring[2] = new AimStabilitySample { Timestamp = 10.098f, Dir = new Vector2(0.25f, 0.968f), Power01 = 0.48f, Valid = true }; // capacitive lift-off snap 2ms before release
            bool ok = CarromTabletop3D.TrySelectStabilizedReleaseSample(ring, 3, 10.100f, out Vector2 dir, out float pow);
            Assert.IsTrue(ok);
            Assert.AreEqual(0f, dir.x, 0.001f, "Release stabilization must reject the 2ms thumb-lift roll-off jitter.");
            Assert.AreEqual(0.65f, pow, 0.001f);
        }

        [Test]
        public void AimCancel_DeadzoneProducesZeroPower_AndPreventsAccidentalFire()
        {
            CarromAimTuning normal = CarromTabletop3D.GetAimTuning(CarromAimSensitivity.Normal);
            Assert.AreEqual(0f, CarromTabletop3D.EvaluateNormalizedPower(0.0f, normal));
            Assert.AreEqual(0f, CarromTabletop3D.EvaluateNormalizedPower(normal.CancelDeadzoneWorld, normal));
            Assert.Greater(CarromTabletop3D.EvaluateNormalizedPower(normal.CancelDeadzoneWorld + 0.15f, normal), 0f);
            Assert.AreEqual(1f, CarromTabletop3D.EvaluateNormalizedPower(normal.MaxPullWorld + 1.0f, normal));
        }

        [Test]
        public void ScreenWakeLock_NeverSleepInPlayVsPrivateModal_SystemSettingInIdleLobby()
        {
            Assert.AreEqual(SleepTimeout.NeverSleep, CarromClashApp.ComputeDesiredSleepTimeout("play", false), "Active gameplay must never sleep during opponent turns.");
            Assert.AreEqual(SleepTimeout.NeverSleep, CarromClashApp.ComputeDesiredSleepTimeout("vs", false), "Matchmaking screen must stay awake.");
            Assert.AreEqual(SleepTimeout.NeverSleep, CarromClashApp.ComputeDesiredSleepTimeout("lobby", true), "Waiting in Private Friend Table modal must stay awake.");
            Assert.AreEqual(SleepTimeout.SystemSetting, CarromClashApp.ComputeDesiredSleepTimeout("lobby", false), "Idle lobby restores system sleep timeout.");
            Assert.AreEqual(SleepTimeout.SystemSetting, CarromClashApp.ComputeDesiredSleepTimeout("kitbag", false));
            Assert.AreEqual(SleepTimeout.SystemSetting, CarromClashApp.ComputeDesiredSleepTimeout("ranks", false));
        }

        [Test]
        public void PrivateRoomCodeHelper_StripsCarPrefix_AndExtractsFromInviteMessage()
        {
            // Direct 4-char typing (including codes starting with C/CA/CAR!)
            Assert.AreEqual("7K9P", CarromClashApp.ExtractPrivateCodeSuffix("7k9p"));
            Assert.AreEqual("CAR-7K9P", CarromClashApp.BuildCanonicalPrivateRoomCode("7k9p"));
            Assert.AreEqual("CAR2", CarromClashApp.ExtractPrivateCodeSuffix("car2"), "Suffix starting with CAR must not be swallowed while typing 4 chars.");
            Assert.AreEqual("CAR-CAR2", CarromClashApp.BuildCanonicalPrivateRoomCode("car2"));

            // Pasted full code variants
            Assert.AreEqual("7K9P", CarromClashApp.ExtractPrivateCodeSuffix("CAR-7K9P"));
            Assert.AreEqual("7K9P", CarromClashApp.ExtractPrivateCodeSuffix("car-7k9p"));
            Assert.AreEqual("7K9P", CarromClashApp.ExtractPrivateCodeSuffix("CAR7K9P"));
            Assert.AreEqual("CAR-7K9P", CarromClashApp.BuildCanonicalPrivateRoomCode("CAR-7K9P"));

            // Pasted full WhatsApp invite text
            string waInvite = "Join my Carrom Clash table! Code: CAR-9X4M — https://play.google.com/store/apps/details?id=com.emperorsmartsolutions.carromclash";
            Assert.AreEqual("9X4M", CarromClashApp.ExtractPrivateCodeSuffix(waInvite));
            Assert.AreEqual("CAR-9X4M", CarromClashApp.BuildCanonicalPrivateRoomCode(waInvite));

            // Pasted invite/URL WITHOUT "CAR-" must extract the real 4-char code, NEVER "JOIN" / "ROMC" / "HTTP"
            Assert.AreEqual("7K9P", CarromClashApp.ExtractPrivateCodeSuffix("Join my Carrom Clash table! Code: 7K9P"));
            Assert.AreEqual("7K9P", CarromClashApp.ExtractPrivateCodeSuffix("Carrom Clash table 7K9P"));
            Assert.AreEqual("7K9P", CarromClashApp.ExtractPrivateCodeSuffix("https://carrom.emperorsmartsolutions.com/?room=7K9P"));
            Assert.AreEqual("8M3Q", CarromClashApp.ExtractPrivateCodeSuffix("https://carrom.emperorsmartsolutions.com/?room=car-8m3q"));
            Assert.AreEqual("7K9P", CarromClashApp.ExtractPrivateCodeSuffix("car 7k9p"));
            Assert.AreEqual("WXYZ", CarromClashApp.ExtractPrivateCodeSuffix("Join my game WXYZ"));
            Assert.AreEqual("", CarromClashApp.ExtractPrivateCodeSuffix("CAR-"));

            // Incomplete code rejected cleanly
            Assert.AreEqual("", CarromClashApp.BuildCanonicalPrivateRoomCode("7K9"));
        }

        [Test]
        public void PrivateJoinInput_ValidatorNormalizesUppercase_AndAvoidsImeRewrite()
        {
            Assert.AreEqual('K', CarromClashApp.ValidatePrivateCodeChar("7", 1, 'k'));
            Assert.AreEqual('9', CarromClashApp.ValidatePrivateCodeChar("7K", 2, '9'));
            Assert.AreEqual('-', CarromClashApp.ValidatePrivateCodeChar("", 0, '-'));
            Assert.AreEqual('\0', CarromClashApp.ValidatePrivateCodeChar("7K", 2, '\n'));
            Assert.AreEqual('\0', CarromClashApp.ValidatePrivateCodeChar("7K", 2, '\u2605'));

            Assert.IsTrue(CarromClashApp.IsCleanUpperAlnumMax4(""));
            Assert.IsTrue(CarromClashApp.IsCleanUpperAlnumMax4("7K9P"));
            Assert.IsTrue(CarromClashApp.IsCleanUpperAlnumMax4("CAR2"));
            Assert.IsFalse(CarromClashApp.IsCleanUpperAlnumMax4("7k9p"));
            Assert.IsFalse(CarromClashApp.IsCleanUpperAlnumMax4("CAR-"));
            Assert.IsFalse(CarromClashApp.IsCleanUpperAlnumMax4("7K9PX"));

            var host = new GameObject("TmpJoinInputTestHost");
            host.SetActive(false);
            try
            {
                var app = host.AddComponent<CarromClashApp>();
                var createField = typeof(CarromClashApp).GetMethod(
                    "CreateInputField",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(createField, "CreateInputField method must exist.");
                var inp = createField.Invoke(app, new object[] { "JoinCodeTest", host.transform, "7K9P" }) as TMPro.TMP_InputField;
                Assert.IsNotNull(inp);
                Assert.IsNotNull(inp.targetGraphic, "TMP_InputField must have a raycastTarget Graphic so mobile taps reliably focus the box.");
                Assert.IsTrue(inp.targetGraphic.raycastTarget);
                Assert.AreEqual(TMPro.TMP_InputField.LineType.SingleLine, inp.lineType);
                Assert.AreEqual(TMPro.TMP_InputField.ContentType.Custom, inp.contentType);
                Assert.AreEqual(TMPro.TMP_InputField.InputType.Standard, inp.inputType);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void PrivateTable_2P_3PTrueFriends_And_4P_HostSetupStepContract()
        {
            Assert.AreEqual(2, CarromClashApp.ResolvePrivateWirePlayerCount(2));
            Assert.AreEqual(3, CarromClashApp.ResolvePrivateWirePlayerCount(3), "3P private preset runs on true 3-seat board with 0 Bots.");
            Assert.AreEqual(4, CarromClashApp.ResolvePrivateWirePlayerCount(4));

            Assert.IsFalse(CarromClashApp.ShouldAutoStartPrivateRoomWithBots(true, 3, 1, 3));
            Assert.IsFalse(CarromClashApp.ShouldAutoStartPrivateRoomWithBots(true, 3, 2, 3));
            Assert.IsFalse(CarromClashApp.ShouldAutoStartPrivateRoomWithBots(true, 3, 3, 3), "3P must never trigger Bot fill.");

            Assert.IsTrue(CarromClashApp.ComputePrivateStartBotsAvailability(true, 1, 4));
            Assert.IsTrue(CarromClashApp.ComputePrivateStartBotsAvailability(true, 3, 4));
            Assert.IsFalse(CarromClashApp.ComputePrivateStartBotsAvailability(true, 4, 4));
            Assert.IsFalse(CarromClashApp.ComputePrivateStartBotsAvailability(true, 2, 3), "3P does not expose Start+Bot button.");
            Assert.IsFalse(CarromClashApp.ComputePrivateStartBotsAvailability(false, 2, 4));

            string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            Assert.IsTrue(
                appSrc.Contains("PrivMainView") &&
                appSrc.Contains("PrivCreateSetupView") &&
                appSrc.Contains("PrivWaitingRoomView") &&
                appSrc.Contains("PrivSeatCard_") &&
                appSrc.Contains("PrivPlayersSeg") &&
                appSrc.Contains("PrivModeSeg") &&
                appSrc.Contains("PrivConfirmCreateBtn") &&
                appSrc.Contains("OpenPrivateCreateSetup"),
                "Private Friend Table must open a clean main popup, navigate to Host Setup (2P/3P/4P + Mode), and open Multiplayer Waiting Room with live seat cards.");
        }

        [Test]
        public void PrivateWaitingRoom_3P_And_4P_ShowsAllSeatsEvenBeforeFriendsJoin()
        {
            Assert.AreEqual("main", CarromClashApp.ResolvePrivateModalViewMode(false, false));
            Assert.AreEqual("setup", CarromClashApp.ResolvePrivateModalViewMode(true, false));
            Assert.AreEqual("setup", CarromClashApp.ResolvePrivateModalViewMode(true, true));
            Assert.AreEqual("waiting", CarromClashApp.ResolvePrivateModalViewMode(false, true),
                "Active hosted or joined room must show dedicated Multiplayer Waiting Room instead of resetting to Main Host/Join screen.");

            // Verify 3-Player waiting seat anchors stack vertically with non-overlapping bands
            CarromClashApp.ComputePrivateWaitSeatAnchors(0, 3, out Vector2 min0, out Vector2 max0);
            CarromClashApp.ComputePrivateWaitSeatAnchors(1, 3, out Vector2 min1, out Vector2 max1);
            CarromClashApp.ComputePrivateWaitSeatAnchors(2, 3, out Vector2 min2, out Vector2 max2);
            Assert.Greater(min0.y, max1.y, "Seat 0 must sit cleanly above Seat 1 in 3P.");
            Assert.Greater(min1.y, max2.y, "Seat 1 must sit cleanly above Seat 2 in 3P.");

            // Verify 4-Player 2v2 seat grid forms Left (Team A) vs Right (Team B) columns
            CarromClashApp.ComputePrivateWaitSeatAnchors(0, 4, out Vector2 g0Min, out Vector2 g0Max);
            CarromClashApp.ComputePrivateWaitSeatAnchors(1, 4, out Vector2 g1Min, out Vector2 g1Max);
            Assert.Less(g0Max.x, g1Min.x, "Team A (Seat 0) and Team B (Seat 1) must occupy distinct columns.");

            // Host creates 3P room with 0 friends joined yet: Seat 0 is occupied, Seats 1 & 2 still show WAITING clearly
            var hostSeat = new WsSeatDto { seat = 0, team = 0, userId = "u_host", displayName = "Harsh", isBot = false };
            CarromClashApp.FormatPrivateWaitSeatDisplay(hostSeat, 0, 3, "u_host", "CAR-7K9P",
                out bool occ0, out string badge0, out string title0, out string sub0, out string tag0);
            Assert.IsTrue(occ0);
            Assert.AreEqual("H", badge0);
            Assert.AreEqual("HARSH", title0);
            Assert.IsTrue(sub0.Contains("HOST"));
            Assert.AreEqual("SEAT 1", tag0);

            CarromClashApp.FormatPrivateWaitSeatDisplay(null, 1, 3, "u_host", "CAR-7K9P",
                out bool occ1, out string badge1, out string title1, out string sub1, out string tag1);
            Assert.IsFalse(occ1);
            Assert.AreEqual("?", badge1);
            Assert.IsTrue(title1.Contains("SEAT 2"));
            Assert.IsTrue(sub1.Contains("CAR-7K9P"));
            Assert.AreEqual("OPEN", tag1);

            CarromClashApp.FormatPrivateWaitSeatDisplay(new WsSeatDto { seat = 2, team = 0, userId = "u_guest" }, 2, 4, "u_host", "CAR-99AB",
                out bool occ2, out _, out _, out _, out string tag4p);
            Assert.IsTrue(occ2);
            Assert.AreEqual("TEAM A", tag4p);

            string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            Assert.IsTrue(
                appSrc.Contains("HasActiveWaitingRoom()") &&
                appSrc.Contains("_ws.SendRejoinRoom()") &&
                appSrc.Contains("ROOM_EXPIRED"),
                "Host switching to WhatsApp/Share must rejoin WAITING room on reconnect and clear expired rooms cleanly.");
        }

        [Test]
        public void True3Player_EngineRules_RotationAndIndividualScores()
        {
            Assert.AreEqual(0, CarromEngine.GetTeamForSeat(0, 3));
            Assert.AreEqual(1, CarromEngine.GetTeamForSeat(1, 3));
            Assert.AreEqual(2, CarromEngine.GetTeamForSeat(2, 3));

            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 3);
            Assert.AreEqual(3, st.PlayerCount);
            Assert.AreEqual(QueenState.OnBoard, st.QueenState);

            Vec2Micro s0 = CarromEngine.GetStrikerBaselinePosition(0, 3, 0L);
            Vec2Micro s1 = CarromEngine.GetStrikerBaselinePosition(1, 3, 0L);
            Vec2Micro s2 = CarromEngine.GetStrikerBaselinePosition(2, 3, 0L);
            Assert.AreEqual(-CarromEngine.BASELINE_COORD, s0.Y, "Seat 0 must sit on South baseline.");
            Assert.AreEqual(CarromEngine.BASELINE_COORD, s1.X, "Seat 1 must sit on East baseline.");
            Assert.AreEqual(CarromEngine.BASELINE_COORD, s2.Y, "Seat 2 must sit on North baseline.");
        }

        [Test]
        public void FourPlayerHud_AllFourNamesAndNonOverlappingRow2Anchors_Verified()
        {
            for (int localSeat = 0; localSeat < 4; localSeat++)
            {
                CarromClashApp.ResolveFourPlayerHudSeats(localSeat, out int p1Seat, out int p2Seat, out int partnerSeat, out int rival2Seat);
                Assert.AreEqual(localSeat, p1Seat);
                Assert.AreEqual(CarromEngine.GetTeamForSeat(p1Seat, 4), CarromEngine.GetTeamForSeat(partnerSeat, 4),
                    $"Partner seat {partnerSeat} must share Team with local seat {p1Seat}.");
                Assert.AreEqual(CarromEngine.GetTeamForSeat(p2Seat, 4), CarromEngine.GetTeamForSeat(rival2Seat, 4),
                    $"Rival 2 seat {rival2Seat} must share Team with Rival 1 seat {p2Seat}.");
                Assert.AreNotEqual(CarromEngine.GetTeamForSeat(p1Seat, 4), CarromEngine.GetTeamForSeat(p2Seat, 4),
                    "Left HUD column Team must oppose Right HUD column Team.");
            }

            string[] seatNames = { "Harsh", "Priya_Jaipur", "Arjun_Partner", "Kabir_Rival2" };
            Assert.AreEqual("Harsh", CarromClashApp.FormatSeatHudLabel(0, 0, "Harsh", seatNames, 13));
            Assert.AreEqual("Priya_Jaipur", CarromClashApp.FormatSeatHudLabel(1, 0, "Harsh", seatNames, 13));
            Assert.AreEqual("Arjun_Partner", CarromClashApp.FormatSeatHudLabel(2, 0, "Harsh", seatNames, 13));
            Assert.AreEqual("Kabir_Rival2", CarromClashApp.FormatSeatHudLabel(3, 0, "Harsh", seatNames, 13));

            CarromClashApp.ComputeHudRow2Anchors(4, out Vector2 p3Min, out Vector2 p3Max, out Vector2 clkMin, out Vector2 clkMax, out Vector2 p4Min, out Vector2 p4Max);
            Assert.Less(p3Max.x, clkMin.x, "4P Partner card (HudP3) must not overlap center Shot Clock pill.");
            Assert.Less(clkMax.x, p4Min.x, "Center Shot Clock pill must not overlap Rival 2 card (HudP4).");

            string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            Assert.IsTrue(appSrc.Contains("\"HudP4\"") && appSrc.Contains("_hudP4Name") && appSrc.Contains("_hudP3CoinBadge"),
                "4P HUD must build HudP4 card and populate both HudP3 (Partner) and HudP4 (Rival 2) names.");
        }

        [Test]
        public void PrivateWaitingRoom4P_HostDragAndDropSwap_AuthorizesHostPreservesHostBadgeAndRejectsGuests()
        {
            var seats = new WsSeatDto[4];
            seats[0] = new WsSeatDto { seat = 0, team = 0, userId = "u_host", displayName = "Harsh" };
            seats[1] = new WsSeatDto { seat = 1, team = 1, userId = "u_friend1", displayName = "Priya" };
            seats[2] = new WsSeatDto { seat = 2, team = 0, userId = "u_friend2", displayName = "Arjun" };
            seats[3] = new WsSeatDto { seat = 3, team = 1, open = true };

            Assert.IsTrue(CarromClashApp.CanHostDragWaitingSeat(true, 4, seats, 0));
            Assert.IsTrue(CarromClashApp.CanHostDragWaitingSeat(true, 4, seats, 1));
            Assert.IsFalse(CarromClashApp.CanHostDragWaitingSeat(true, 4, seats, 3), "Empty open slot cannot originate a drag.");
            Assert.IsFalse(CarromClashApp.CanHostDragWaitingSeat(false, 4, seats, 0), "Non-host guest must never drag waiting room players.");
            Assert.IsFalse(CarromClashApp.CanHostDragWaitingSeat(true, 3, seats, 0), "3P table has no team drag-and-drop.");

            // Host swaps Seat 1 (Priya Team B) <-> Seat 2 (Arjun Team A)
            Assert.IsTrue(CarromClashApp.ApplyPrivateWaitingSwapLocal(seats, 4, 1, 2));
            Assert.AreEqual("u_friend1", seats[2].userId);
            Assert.AreEqual(0, seats[2].team, "Seat 2 must assign Team 0 (Team A).");
            Assert.AreEqual("u_friend2", seats[1].userId);
            Assert.AreEqual(1, seats[1].team, "Seat 1 must assign Team 1 (Team B).");

            // Host drags self from Seat 0 (Team A) -> empty Seat 3 (Team B) -> must STILL stay Host!
            Assert.IsTrue(CarromClashApp.ApplyPrivateWaitingSwapLocal(seats, 4, 0, 3));
            Assert.IsTrue(seats[0] == null || seats[0].open || string.IsNullOrEmpty(seats[0].userId), "Vacated Seat 0 must become OPEN.");
            Assert.AreEqual("u_host", seats[3].userId);
            Assert.AreEqual(1, seats[3].team);
            Assert.IsTrue(CarromClashApp.ResolveWaitingHostStatus("u_host", seats, "u_host", "u_host", out string resolvedHost));
            Assert.AreEqual("u_host", resolvedHost);
            Assert.IsFalse(CarromClashApp.ResolveWaitingHostStatus("u_host", seats, "u_friend1", "u_host", out _));

            CarromClashApp.FormatPrivateWaitSeatDisplay(seats[3], 3, 4, "u_host", "u_host", "CAR-99AB",
                out bool occ3, out _, out _, out string sub3, out string tag3);
            Assert.IsTrue(occ3);
            Assert.AreEqual("TEAM B", tag3);
            Assert.IsTrue(sub3.Contains("HOST"), "Moved Host on Seat 3 (Team B) must retain HOST subtitle.");

            Assert.AreEqual("{\"type\":\"SWAP_WAITING_SEATS\",\"fromSeat\":1,\"toSeat\":2}",
                CarromClashApp.BuildSwapWaitingSeatsJson(1, 2));
        }

        [Test]
        public void PrivateModalKeyboardLift_KeepsJoinRowAboveAndroidKeyboard()
        {
            // Resting state centered
            CarromClashApp.ComputePrivateModalVerticalAnchors(false, 0f, out float restMin, out float restMax);
            Assert.AreEqual(0.18f, restMin, 0.001f);
            Assert.AreEqual(0.82f, restMax, 0.001f);

            // Android GameActivity reporting area=0 -> fallback lift must keep JoinInputCard (local y=0.21..0.33) above 48% keyboard
            CarromClashApp.ComputePrivateModalVerticalAnchors(true, 0f, out float liftMin, out float liftMax);
            float joinCardScreenBottom = liftMin + 0.21f * (liftMax - liftMin);
            Assert.Greater(joinCardScreenBottom, 0.50f, "Join input & button must sit well above Android's soft keyboard even when area reports 0.");
            Assert.LessOrEqual(liftMax, 0.99f, "Lifted card must stay within safe area top.");

            // Tall 52% keyboard -> JoinInputCard still clears keyboard height
            CarromClashApp.ComputePrivateModalVerticalAnchors(true, 0.52f, out float tallMin, out float tallMax);
            float tallJoinBottom = tallMin + 0.21f * (tallMax - tallMin);
            Assert.Greater(tallJoinBottom, 0.54f, "Join input must remain visible above a tall 52% keyboard.");
        }

        [Test]
        public void CarromSaveStore_LegacySaveDefaultsAimSensitivityToNormal()
        {
            var data = CarromSaveStore.CreateFresh();
            data.aimSensitivity = ""; // simulate legacy v1.0.8 save missing field
            string backup = CarromSaveStore.ExportEssBackupJson(data);
            Assert.IsTrue(CarromSaveStore.TryImportEssBackupJson(backup, out CarromSaveData restored));
            Assert.AreEqual("normal", restored.aimSensitivity, "Legacy saves must default cleanly to 'normal' aim sensitivity.");
            Assert.AreEqual(CarromAimSensitivity.Normal, CarromTabletop3D.ParseAimSensitivity(restored.aimSensitivity));
        }

        [Test]
        public void CarromIosCompliance_NativeBridgesAndPrivacyManifestExistWithRequiredAppleApis()
        {
            string privacyPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "iOS", "PrivacyInfo.xcprivacy"));
            Assert.IsTrue(File.Exists(privacyPath), $"Missing mandatory Apple PrivacyInfo.xcprivacy at {privacyPath}");
            string privacyXml = File.ReadAllText(privacyPath);
            Assert.IsTrue(privacyXml.Contains("CA92.1"), "PrivacyInfo.xcprivacy must declare UserDefaults reason CA92.1.");
            Assert.IsTrue(privacyXml.Contains("C617.1"), "PrivacyInfo.xcprivacy must declare FileTimestamp reason C617.1.");
            Assert.IsTrue(privacyXml.Contains("35F9.1"), "PrivacyInfo.xcprivacy must declare SystemBootTime reason 35F9.1.");
            Assert.IsTrue(privacyXml.Contains("E174.1"), "PrivacyInfo.xcprivacy must declare DiskSpace reason E174.1.");
            Assert.IsFalse(privacyXml.Contains("NSPrivacyTrackingDomains"), "TN3181 / ITMS-91064: omit NSPrivacyTrackingDomains when NSPrivacyTracking is false.");
            Assert.IsTrue(privacyXml.Contains("<key>NSPrivacyTracking</key>") && privacyXml.Contains("<false/>"), "App-level PrivacyInfo.xcprivacy must set NSPrivacyTracking=false.");

            string authBridgePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "iOS", "CarromIosAuthBridge.mm"));
            Assert.IsTrue(File.Exists(authBridgePath), $"Missing CarromIosAuthBridge.mm at {authBridgePath}");
            string authSrc = File.ReadAllText(authBridgePath);
            Assert.IsTrue(authSrc.Contains("CarromIos_StartSignInWithApple"), "Auth bridge must export Sign in with Apple.");
            Assert.IsTrue(authSrc.Contains("CarromIos_StartWebOAuth"), "Auth bridge must export ASWebAuthenticationSession.");
            Assert.IsTrue(authSrc.Contains("CarromIos_ShareText"), "Auth bridge must export native UIActivityViewController share.");
            Assert.IsTrue(authSrc.Contains("self.authController = controller"), "Auth bridge must retain ASAuthorizationController strongly.");
            Assert.IsTrue(authSrc.Contains("UnitySendMessage([objCopy UTF8String]"), "Auth bridge must compute UTF8String inside dispatch_async to prevent ARC use-after-free.");

            string adBridgePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "packages", "com.emperorsmartsolutions.core", "Runtime", "Plugins", "iOS", "EssAdMobBridge.mm"));
            Assert.IsTrue(File.Exists(adBridgePath), $"Missing EssAdMobBridge.mm at {adBridgePath}");
            string adSrc = File.ReadAllText(adBridgePath);
            Assert.IsTrue(adSrc.Contains("UnitySendMessage([objCopy UTF8String]"), "AdMob bridge must compute UTF8String inside dispatch_async to prevent ARC use-after-free.");
            string[] expectedSymbols =
            {
                "EssIosAdMob_Initialize",
                "EssIosAdMob_SetBannerVisible",
                "EssIosAdMob_IsInterstitialReady",
                "EssIosAdMob_WarmUpInterstitial",
                "EssIosAdMob_ShowInterstitial",
                "EssIosAdMob_IsRewardedReady",
                "EssIosAdMob_WarmUpRewarded",
                "EssIosAdMob_ShowRewardedWithSsv",
                "EssIosAdMob_IsAppOpenReady",
                "EssIosAdMob_WarmUpAppOpen",
                "EssIosAdMob_ShowAppOpen",
                "EssIosAdMob_IsPrivacyOptionsRequired",
                "EssIosAdMob_OpenPrivacyOptionsForm"
            };
            foreach (string sym in expectedSymbols)
            {
                Assert.IsTrue(adSrc.Contains(sym), $"EssAdMobBridge.mm missing P/Invoke export {sym}.");
            }
            Assert.IsTrue(adSrc.Contains("ATTrackingManager"), "AdMob iOS bridge must request ATT after UMP.");
            Assert.IsTrue(adSrc.Contains("GADServerSideVerificationOptions"), "AdMob iOS bridge must wire Rewarded SSV.");
        }

        [Test]
        public void CarromIosCompliance_Opaque1024IconAndSix67InchScreenshotsExist()
        {
            string iconPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Art", "AppIcon", "carrom_ios_icon_1024.png"));
            Assert.IsTrue(File.Exists(iconPath), $"Missing opaque iOS App Store icon at {iconPath}");
            byte[] iconBytes = File.ReadAllBytes(iconPath);
            Assert.Greater(iconBytes.Length, 32, "PNG header truncated.");
            // PNG IHDR big-endian width (16..19), height (20..23), colorType (25: 2 = RGB opaque, 6 = RGBA)
            int w = (iconBytes[16] << 24) | (iconBytes[17] << 16) | (iconBytes[18] << 8) | iconBytes[19];
            int h = (iconBytes[20] << 24) | (iconBytes[21] << 16) | (iconBytes[22] << 8) | iconBytes[23];
            byte colorType = iconBytes[25];
            Assert.AreEqual(1024, w, "App Store icon width must be 1024px.");
            Assert.AreEqual(1024, h, "App Store icon height must be 1024px.");
            Assert.AreEqual(2, colorType, "App Store icon must be opaque 24-bit RGB (PNG colorType=2, zero alpha channel).");

            string shotsDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "AppStoreReady", "screenshots_ios_6_7"));
            Assert.IsTrue(Directory.Exists(shotsDir), $"Missing iOS 6.7-inch screenshot folder at {shotsDir}");
            string[] pngs = Directory.GetFiles(shotsDir, "*.png");
            Assert.GreaterOrEqual(pngs.Length, 6, "Expected at least 6 App Store 1290x2796 screenshots.");
            foreach (string png in pngs)
            {
                byte[] b = File.ReadAllBytes(png);
                int sw = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
                int sh = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
                Assert.AreEqual(1290, sw, $"Screenshot width mismatch in {Path.GetFileName(png)}");
                Assert.AreEqual(2796, sh, $"Screenshot height mismatch in {Path.GetFileName(png)}");
                Assert.AreEqual(2, b[25], $"Screenshot must be opaque RGB (no alpha) in {Path.GetFileName(png)}");
            }
        }

        [Test]
        public void CarromIosCompliance_BuildConfigAndCiWorkflowEnforceAppStoreRules()
        {
            Assert.GreaterOrEqual(CarromBuildConfig.CurrentIosBuildNumber, 1);

            var liveCfg = Resources.Load<CarromBuildConfig>("CarromBuildConfig");
            Assert.IsNotNull(liveCfg, "Resources/CarromBuildConfig.asset must exist.");
            Assert.AreEqual("ca-app-pub-9242941777849545~8872725952", liveCfg.androidAdMobAppId, "Serialized Android AdMob App ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545/5076262810", liveCfg.androidBannerUnitId, "Serialized Android Banner Unit ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545/3383907196", liveCfg.androidInterstitialUnitId, "Serialized Android Interstitial Unit ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545/4798070379", liveCfg.androidRewardedInterstitialUnitId, "Serialized Android Rewarded Interstitial Unit ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545/9994235932", liveCfg.androidRewardedUnitId, "Serialized Android Rewarded Unit ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545/8401952667", liveCfg.androidNativeUnitId, "Serialized Android Native Unit ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545/7731355475", liveCfg.androidAppOpenUnitId, "Serialized Android App Open Unit ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545~2247928657", liveCfg.iosAdMobAppId, "Serialized iOS AdMob App ID must match verified Carrom Clash iOS app.");
            Assert.AreEqual("ca-app-pub-9242941777849545/3389299136", liveCfg.iosBannerUnitId, "Serialized iOS Banner Unit ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545/7834288091", liveCfg.iosInterstitialUnitId, "Serialized iOS Interstitial Unit ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545/1596182806", liveCfg.iosRewardedInterstitialUnitId, "Serialized iOS Rewarded Interstitial Unit ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545/3495587832", liveCfg.iosRewardedUnitId, "Serialized iOS Rewarded Unit ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545/1413359137", liveCfg.iosNativeUnitId, "Serialized iOS Native Unit ID mismatch.");
            Assert.AreEqual("ca-app-pub-9242941777849545/1772965139", liveCfg.iosAppOpenUnitId, "Serialized iOS App Open Unit ID mismatch.");
            Assert.IsFalse(liveCfg.iosAdMobAppId.Contains("3940256099942544"), "Google Test AdMob ID forbidden in production iOS config.");

            string buildCfgSrc = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts", "CarromBuildConfig.cs")));
            Assert.IsTrue(buildCfgSrc.Contains("UNITY_ANDROID || UNITY_IOS"), "Release iOS builds must lock API URL to Production.");

            string appSrc = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs")));
            Assert.IsTrue(appSrc.Contains("CarromIos_StartSignInWithApple"), "CarromClashApp must wire native Sign in with Apple.");
            Assert.IsTrue(appSrc.Contains("CarromIos_StartWebOAuth"), "CarromClashApp must wire ASWebAuthenticationSession on iOS.");
            Assert.IsTrue(appSrc.Contains("CarromIos_ShareText"), "CarromClashApp must wire native iOS Share Sheet.");
            Assert.IsTrue(appSrc.Contains("ApplyRemotePolicy(remoteAdMob)"), "CarromClashApp must sync live Super Admin AdMob policy.");
            Assert.IsTrue(appSrc.Contains("TryShowAppOpen(\"app_open_resume\")"), "CarromClashApp must trigger App Open on warm resume.");
            Assert.IsTrue(appSrc.Contains("force_upd_btn_ios"), "Force-update modal must reference force_upd_btn_ios key on iOS.");
            string i18nSrc = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Resources", "Localization", "carrom_i18n.json")));
            Assert.IsTrue(i18nSrc.Contains("\"force_upd_btn_ios\": \"UPDATE ON APP STORE\""), "iOS localization key force_upd_btn_ios must reference App Store.");

            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", ".."));
            Assert.IsTrue(File.Exists(Path.Combine(repoRoot, ".github", "workflows", "carrom-ios-appstore.yml")), "Missing macOS GitHub Actions workflow.");
            Assert.IsTrue(File.Exists(Path.Combine(repoRoot, "scripts", "ios", "GenerateAppleCsrAndSecretsHelper.ps1")), "Missing Windows Apple CSR/Secrets helper.");

            string manifestPath = Path.Combine(repoRoot, "registry", "games", "carrom_clash_021.manifest.json");
            Assert.IsTrue(File.Exists(manifestPath), $"Missing Carrom manifest at {manifestPath}");
            string manifestJson = File.ReadAllText(manifestPath);
            Assert.IsFalse(manifestJson.Contains("3940256099942544"), "Carrom manifest must contain ZERO Google test AdMob unit IDs.");
            Assert.IsTrue(manifestJson.Contains("ca-app-pub-9242941777849545/5076262810"), "Carrom manifest must include Android Banner unit ID.");
            Assert.IsTrue(manifestJson.Contains("ca-app-pub-9242941777849545/3383907196"), "Carrom manifest must include Android Interstitial unit ID.");
            Assert.IsTrue(manifestJson.Contains("ca-app-pub-9242941777849545/9994235932"), "Carrom manifest must include Android Rewarded unit ID.");
            Assert.IsTrue(manifestJson.Contains("ca-app-pub-9242941777849545/7731355475"), "Carrom manifest must include Android App Open unit ID.");
            Assert.IsTrue(manifestJson.Contains("ca-app-pub-9242941777849545/3495587832"), "Carrom manifest must include verified iOS Rewarded unit ID.");
            Assert.IsTrue(manifestJson.Contains("ca-app-pub-9242941777849545/3389299136"), "Carrom manifest must include verified iOS Banner unit ID.");
            Assert.IsTrue(manifestJson.Contains("ca-app-pub-9242941777849545/7834288091"), "Carrom manifest must include verified iOS Interstitial unit ID.");
            Assert.IsTrue(manifestJson.Contains("ca-app-pub-9242941777849545/1772965139"), "Carrom manifest must include verified iOS App Open unit ID.");
        }

        [Test]
        public void MandatoryUpdate_ServerAndPlayStoreTriggers_AndBridgeContracts_Enforced()
        {
            Assert.IsFalse(CarromClashApp.ShouldForceMandatoryUpdate(19, 8, 18, 8, false, 0, isIos: false));
            Assert.IsFalse(CarromClashApp.ShouldForceMandatoryUpdate(19, 8, 19, 8, true, 19, isIos: false), "Equal Play versionCode must never loop-block.");
            Assert.IsTrue(CarromClashApp.ShouldForceMandatoryUpdate(17, 8, 18, 8, false, 0, isIos: false), "Backend minSupportedVersionCode > installed must force update.");
            Assert.IsTrue(CarromClashApp.ShouldForceMandatoryUpdate(19, 8, 18, 8, true, 20, isIos: false), "Play Store availableVersionCode > installed must force update automatically.");
            Assert.IsTrue(CarromClashApp.ShouldForceMandatoryUpdate(19, 8, 18, 8, true, 0, isIos: false), "In-progress Play update must resume mandatory flow.");
            Assert.IsFalse(CarromClashApp.ShouldForceMandatoryUpdate(17, 8, 18, 8, true, 20, isIos: true), "iOS gate must ignore Android versions and equal iOS builds.");
            Assert.IsTrue(CarromClashApp.ShouldForceMandatoryUpdate(17, 8, 18, 9, false, 0, isIos: true), "Backend minSupportedIosBuildNumber > installed must force iOS update.");
            Assert.IsTrue(CarromClashApp.ShouldForceMandatoryUpdate(17, 8, 18, 8, false, 0, isIos: true, iosAppStoreUpdateAvailable: true), "App Store live lookup newer version must force iOS update automatically.");

            Assert.Greater(CarromClashApp.CompareSemanticVersions("1.0.23", "1.0.22"), 0);
            Assert.Greater(CarromClashApp.CompareSemanticVersions("1.0.22", "1.0.21"), 0);
            Assert.Greater(CarromClashApp.CompareSemanticVersions("1.0.21", "1.0.20"), 0);
            Assert.Greater(CarromClashApp.CompareSemanticVersions("1.0.20", "1.0.19"), 0);
            Assert.Greater(CarromClashApp.CompareSemanticVersions("1.0.19", "1.0.18"), 0);
            Assert.AreEqual(0, CarromClashApp.CompareSemanticVersions("1.0.18", "1.0.18"));
            Assert.Less(CarromClashApp.CompareSemanticVersions("1.0.15", "1.0.18"), 0);
            Assert.AreEqual(CarromClashApp.CanonicalIosAppStoreUrl, CarromClashApp.ResolveIosAppStoreUrl("https://carrom.emperorsmartsolutions.com"));
            Assert.AreEqual("https://apps.apple.com/us/app/carrom-clash-club-tour/id6843290784", CarromClashApp.ResolveIosAppStoreUrl("https://apps.apple.com/us/app/carrom-clash-club-tour/id6843290784"));

            string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            Assert.IsTrue(appSrc.Contains("ForceUpdCancelBtn"), "Mandatory popup must include Cancel button.");
            Assert.IsTrue(appSrc.Contains("ExitAppFromForceUpdate"), "Cancel / Back must exit cleanly.");
            Assert.IsTrue(appSrc.Contains("StartMandatoryStoreUpdate"), "Update button must trigger Play update / store redirect.");
            Assert.IsTrue(appSrc.Contains("OnPlayUpdateAvailabilityResult"), "Must handle Play Core async update check.");
            Assert.IsTrue(appSrc.Contains("CheckIosAppStoreLookupRoutine"), "Must handle iOS App Store lookup update check.");

            string bridgePath = Path.Combine(Application.dataPath, "Plugins", "Android", "CarromAppUpdateBridge.java");
            Assert.IsTrue(File.Exists(bridgePath), $"Missing CarromAppUpdateBridge.java at {bridgePath}");
            string bridgeSrc = File.ReadAllText(bridgePath);
            Assert.IsTrue(bridgeSrc.Contains("AppUpdateManagerFactory"));
            Assert.IsTrue(bridgeSrc.Contains("AppUpdateType.IMMEDIATE"));
            Assert.IsTrue(bridgeSrc.Contains("startUpdateFlowForResult"));
            Assert.IsTrue(bridgeSrc.Contains("market://details?id="));
            Assert.IsTrue(bridgeSrc.Contains("finishAndRemoveTask"));

            string mainTpl = File.ReadAllText(Path.Combine(Application.dataPath, "Plugins", "Android", "mainTemplate.gradle"));
            Assert.IsTrue(mainTpl.Contains("com.google.android.play:app-update:2.1.0"));
            string proguard = File.ReadAllText(Path.Combine(Application.dataPath, "Plugins", "Android", "proguard-user.txt"));
            Assert.IsTrue(proguard.Contains("com.google.android.play.core.appupdate.**"));
        }

        [Test]
        public void ClubStakes_EvaluateEligibilityAndSafeOfflineClamp_BlockUnaffordableAndLockedClubs()
        {
            Assert.AreEqual(ClubGateStatus.Eligible, CarromClashApp.EvaluateClubEligibility(0, 1, 100, out int reqLvl0, out int reqCoins0));
            Assert.AreEqual(1, reqLvl0);
            Assert.AreEqual(100, reqCoins0);

            Assert.AreEqual(ClubGateStatus.InsufficientCoins, CarromClashApp.EvaluateClubEligibility(1, 1, 499, out _, out int reqJaipur));
            Assert.AreEqual(500, reqJaipur);

            Assert.AreEqual(ClubGateStatus.LockedLevel, CarromClashApp.EvaluateClubEligibility(5, 1, 500000, out int reqDubaiLvl, out int reqDubaiCoins));
            Assert.AreEqual(8, reqDubaiLvl);
            Assert.AreEqual(50000, reqDubaiCoins);

            Assert.AreEqual(0, CarromClashApp.ResolveSafeOfflineClubIndex(5, 1, 100), "Lv1 with 100 coins must clamp Dubai offline fallback to Mumbai (0).");
            Assert.AreEqual(2, CarromClashApp.ResolveSafeOfflineClubIndex(5, 1, 50000), "Lv1 with 50k coins must clamp Dubai offline fallback to Kolkata (2), not Lv3+ arenas.");
            Assert.AreEqual(5, CarromClashApp.ResolveSafeOfflineClubIndex(5, 8, 50000), "Lv8 with 50k coins may enter Dubai (5).");
            Assert.AreEqual(5, CarromClashApp.FindClubIndexById("dubai"));
            Assert.AreEqual(0, CarromClashApp.FindClubIndexById("unknown_arena"));
        }

        [Test]
        public void ClubStakes_HeroBadgeAndOfflineFallbackNotice_ClampLockedAndUnaffordableClubs()
        {
            Assert.AreEqual("MUMBAI GYMKHANA · CLASSIC", CarromClashApp.ResolveHeroClubBadgeLabel(5, 1, 100));
            Assert.AreEqual("KOLKATA PARLOUR · CLASSIC", CarromClashApp.ResolveHeroClubBadgeLabel(5, 1, 1500));
            Assert.AreEqual("JAIPUR HAVELI · CLASSIC", CarromClashApp.ResolveHeroClubBadgeLabel(1, 1, 1500));
            Assert.AreEqual("DUBAI MAJLIS · CLASSIC", CarromClashApp.ResolveHeroClubBadgeLabel(5, 8, 50000));

            string lvlNotice = CarromClashApp.BuildOfflineFallbackNotice(5, 2, 1, 1500);
            Assert.IsTrue(lvlNotice.Contains("PRACTICE BOARD (KOLKATA)"), lvlNotice);
            Assert.IsTrue(lvlNotice.Contains("DUBAI REQUIRES LV 8 ONLINE"), lvlNotice);

            string coinNotice = CarromClashApp.BuildOfflineFallbackNotice(2, 1, 1, 500);
            Assert.IsTrue(coinNotice.Contains("PRACTICE BOARD (JAIPUR)"), coinNotice);
            Assert.IsTrue(coinNotice.Contains("KOLKATA REQUIRES 1,500 COINS ONLINE"), coinNotice);

            Assert.AreEqual("", CarromClashApp.BuildOfflineFallbackNotice(0, 0, 1, 1500));
        }

        [Test]
        public void AdMobManager_RewardedPlacements_EnforceRemoteCapsAndDisable_AndZeroRawRewardedCalls()
        {
            var go = new GameObject("TestAdMobPlacements");
            try
            {
                var mgr = go.AddComponent<Emperor.Core.AdMobManager>();
                mgr.InitializeConsentAndPreload();
                mgr.ApplyRemotePolicy(new Emperor.Core.EssRemoteAdMobPolicyDto
                {
                    enabled = true,
                    adFreeFirstNGames = 2,
                    interstitialCooldownSec = 30,
                    interstitialEveryNMatches = 1,
                    maxInterstitialsPerSession = 24,
                    suppressInterstitialAfterRewardedSec = 30,
                    appOpenCooldownHours = 2,
                    skipAppOpenOnFirstLaunch = true,
                    placements = new[]
                    {
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "rewarded_daily_2x", format = "rewarded", enabled = true, dailyCap = 1 },
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "rewarded_coin_rescue", format = "rewarded", enabled = false, dailyCap = 3 },
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "rewarded_double_coins", format = "rewarded", enabled = true, dailyCap = 10 },
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "interstitial_bonus_daily_2x", format = "interstitial", enabled = true, dailyCap = 1 },
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "interstitial_bonus_coin_rescue", format = "interstitial", enabled = false, dailyCap = 3 },
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "interstitial_bonus_double_coins", format = "interstitial", enabled = true, dailyCap = 10 },
                    },
                });

                Assert.AreEqual(30f, mgr.InterstitialCooldownSec, "Remote 30s click interstitial cooldown must apply cleanly.");

                bool bonusFirst = false;
                mgr.ShowBonusInterstitialPlacement("interstitial_bonus_daily_2x", ok => bonusFirst = ok);
                Assert.IsTrue(bonusFirst, "First short bonus interstitial click should succeed.");

                bool bonusSecond = true;
                mgr.ShowBonusInterstitialPlacement("interstitial_bonus_daily_2x", ok => bonusSecond = ok);
                Assert.IsFalse(bonusSecond, "dailyCap=1 must block second interstitial_bonus_daily_2x click.");

                bool bonusDisabled = true;
                mgr.ShowBonusInterstitialPlacement("interstitial_bonus_coin_rescue", ok => bonusDisabled = ok);
                Assert.IsFalse(bonusDisabled, "Disabled bonus interstitial placement must be blocked cleanly.");

                bool first2x = false;
                mgr.ShowRewardedPlacement("rewarded_daily_2x", "user_test_1", ok => first2x = ok, "daily_2x");
                Assert.IsTrue(first2x, "First daily_2x placement watch should succeed.");

                bool second2x = true;
                mgr.ShowRewardedPlacement("rewarded_daily_2x", "user_test_1", ok => second2x = ok, "daily_2x");
                Assert.IsFalse(second2x, "dailyCap=1 must block second rewarded_daily_2x show.");

                bool disabledRescue = true;
                mgr.ShowRewardedPlacement("rewarded_coin_rescue", "user_test_1", ok => disabledRescue = ok, "coin_rescue");
                Assert.IsFalse(disabledRescue, "Disabled placement must be blocked cleanly.");

                bool match2x = false;
                mgr.ShowRewardedPlacement("rewarded_double_coins", "user_test_1", ok => match2x = ok, "match_2x");
                Assert.IsTrue(match2x, "Placement with SSV customData override must complete cleanly.");

                string appPath = Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs");
                string appSrc = File.ReadAllText(appPath);
                Assert.IsFalse(appSrc.Contains("_adMob.ShowRewardedAd("), "All rewarded CTAs in CarromClashApp must route through placed methods.");
                Assert.IsTrue(
                    appSrc.Contains("ShowRewardedPlacement(\"rewarded_daily_spin\"") &&
                    appSrc.Contains("ShowRewardedPlacement(\"rewarded_bucket_2x\"") &&
                    appSrc.Contains("ShowRewardedPlacement(\"rewarded_chest_boost\"") &&
                    appSrc.Contains("ShowBonusInterstitialPlacement(\"interstitial_bonus_coin_rescue\"") &&
                    appSrc.Contains("ShowRewardedPlacement(\"rewarded_daily_2x\"") &&
                    appSrc.Contains("ShowRewardedPlacement(\"rewarded_double_coins\"") &&
                    appSrc.Contains("ShowRewardedPlacement(\"rewarded_armory_trial\"") &&
                    !appSrc.Contains("\"interstitial_lobby_play_online\"") &&
                    appSrc.Contains("LaunchOfflineVsBotWithInterstitial") &&
                    appSrc.Contains("LaunchLobbyPlayActionWithStrictNativeAd(\"interstitial_lobby_play_offline\"") &&
                    appSrc.Contains("LaunchLobbyPlayActionWithStrictNativeAd(\"interstitial_lobby_private_table\"") &&
                    appSrc.Contains("ShowStrictNativeAdThen(placementId") &&
                    appSrc.Contains("countdownSec: 3") &&
                    appSrc.Contains("_adMob.RecordCompletedMatchAndShowInterstitialThen(playVictoryCelebration, \"post_match_interstitial\")"),
                    "CarromClashApp must keep PLAY ONLINE ad-free, trigger strict Native Advanced ONLY (3-2-1 countdown -> X, zero Interstitial fallback) on PLAY VS COMPUTER / PASS & PLAY / PRIVATE TABLE & 4 free modal actions, 1 interstitial on match finish/close, and Rewarded Ads on all 2X boosts, Extra Spin, Bonus Kit Box, and Armory 24H Trial.");
                int vicHomeIdx = appSrc.IndexOf("\"VicHomeBtn\"", System.StringComparison.Ordinal);
                int vicHomeEnd = vicHomeIdx > 0 ? appSrc.IndexOf("\"RematchInviteModal\"", vicHomeIdx, System.StringComparison.Ordinal) : -1;
                Assert.Greater(vicHomeIdx, 0, "VicHomeBtn must exist in CarromClashApp.cs.");
                Assert.Greater(vicHomeEnd, vicHomeIdx, "RematchInviteModal marker after VicHomeBtn must exist in CarromClashApp.cs.");
                string vicHomeSnippet = appSrc.Substring(vicHomeIdx, vicHomeEnd - vicHomeIdx);
                Assert.IsTrue(vicHomeSnippet.Contains("ShowScreen(\"lobby\")"), "VicHomeBtn must redirect directly to Lobby.");
                Assert.IsFalse(vicHomeSnippet.Contains("AcknowledgeMatchResultAndMaybeShowInterstitial"), "VicHomeBtn (Go Home) must NOT show an ad — redirect directly to Home.");
                Assert.IsFalse(vicHomeSnippet.Contains("RecordCompletedMatch"), "VicHomeBtn (Go Home) must NOT trigger any post-match ad.");
                Assert.IsFalse(appSrc.Contains("interstitial_city_club_play"),
                    "City Club play buttons (Mumbai, Jaipur, Kolkata, Dubai, Tokyo, Royal) must enter directly with no ad.");
                Assert.IsFalse(appSrc.Contains("QUEEN COVERED · 8 COINS WIN"), "Stale 8-coin Queen label must not reappear.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void FirebaseAnalytics_GradleTemplatesBridgeAndSanitizers_AreConsistentAndSafe()
        {
            Assert.AreEqual("ad_impression", CarromAnalytics.MapAdEventName("AD_IMPRESSION"));
            Assert.AreEqual("carrom_ad_rewarded", CarromAnalytics.MapAdEventName("AD_REWARDED_COMPLETE"));
            Assert.AreEqual("rewarded_coin_rescue", CarromAnalytics.SanitizeIdentifier("Rewarded-Coin Rescue!", "fallback"));
            Assert.IsTrue(CarromAnalytics.SanitizeIdentifier("9_starts_with_digit", "fallback").StartsWith("e"));
            Assert.LessOrEqual(CarromAnalytics.SanitizeIdentifier(new string('a', 60), "fallback").Length, 40);

            string startJson = CarromAnalytics.BuildMatchStartJson("ClassicQueen", 2, "online_club", "mumbai", false);
            Assert.IsTrue(startJson.Contains("\"mode\":\"classicqueen\""), startJson);
            Assert.IsTrue(startJson.Contains("\"player_count\":2"), startJson);
            Assert.IsTrue(startJson.Contains("\"club_id\":\"mumbai\""), startJson);
            Assert.IsTrue(startJson.Contains("\"is_private\":0"), startJson);

            string finishJson = CarromAnalytics.BuildMatchCompleteJson("ClassicQueen", 4, "private_online", "dubai", true, true, 9, 4, 24, 500, true, 12);
            Assert.IsTrue(finishJson.Contains("\"won\":1"), finishJson);
            Assert.IsTrue(finishJson.Contains("\"queen_covered\":1"), finishJson);
            Assert.IsTrue(finishJson.Contains("\"coins_won\":500"), finishJson);
            Assert.IsTrue(finishJson.Contains("\"shots\":12"), finishJson);

            string androidDir = Path.Combine(Application.dataPath, "Plugins", "Android");
            string baseTpl = File.ReadAllText(Path.Combine(androidDir, "baseProjectTemplate.gradle"));
            string launcherTpl = File.ReadAllText(Path.Combine(androidDir, "launcherTemplate.gradle"));
            string mainTpl = File.ReadAllText(Path.Combine(androidDir, "mainTemplate.gradle"));
            string bridgeJava = File.ReadAllText(Path.Combine(androidDir, "CarromFirebaseAnalyticsBridge.java"));

            Assert.IsTrue(baseTpl.Contains("com.google.gms.google-services"), "baseProjectTemplate.gradle must declare google-services plugin.");
            Assert.IsFalse(baseTpl.Contains("allprojects"), "baseProjectTemplate.gradle must not add allprojects repositories (PREFER_SETTINGS).");
            Assert.IsTrue(launcherTpl.Contains("apply plugin: 'com.google.gms.google-services'"), "launcherTemplate.gradle must apply google-services.");
            Assert.IsTrue(mainTpl.Contains("firebase-analytics"), "mainTemplate.gradle must declare firebase-analytics.");
            Assert.IsTrue(mainTpl.Contains("firebase-messaging"), "mainTemplate.gradle must declare firebase-messaging.");
            Assert.IsTrue(mainTpl.Contains("firebase-appcheck-playintegrity"), "mainTemplate.gradle must declare firebase-appcheck-playintegrity.");
            Assert.IsTrue(bridgeJava.Contains("FirebaseAnalytics.getInstance"), "CarromFirebaseAnalyticsBridge.java must resolve FirebaseAnalytics.");

            string gsPath = Path.Combine(androidDir, "google-services.json");
            Assert.IsTrue(File.Exists(gsPath), "Assets/Plugins/Android/google-services.json must exist.");
            string gsJson = File.ReadAllText(gsPath);
            Assert.IsTrue(gsJson.Contains("\"ess-multigame-notifications\""), "google-services.json must target ess-multigame-notifications.");
            Assert.IsTrue(gsJson.Contains("\"1:403886749307:android:ee1e52da3229272296d4de\""), "google-services.json must carry Carrom Clash Firebase App ID.");
            Assert.IsFalse(gsJson.Contains("BEGIN PRIVATE KEY"), "google-services.json must never contain a private key.");

            string manifest = File.ReadAllText(Path.Combine(androidDir, "AndroidManifest.xml"));
            Assert.IsTrue(manifest.Contains("android.permission.POST_NOTIFICATIONS"), "AndroidManifest.xml must declare POST_NOTIFICATIONS.");
            Assert.IsTrue(manifest.Contains("firebase_messaging_installation_id_enabled"), "AndroidManifest.xml must enable FID mode.");
            Assert.IsTrue(manifest.Contains("ess_carrom_alerts"), "AndroidManifest.xml must declare default notification channel ess_carrom_alerts.");
            Assert.IsTrue(manifest.Contains("com.ess.notifications.ESSFirebaseMessagingService"), "AndroidManifest.xml must register ESSFirebaseMessagingService.");
            Assert.IsTrue(manifest.Contains("carromclash") && manifest.Contains("oauth"), "AndroidManifest.xml must preserve OAuth deep-link filter.");

            string proguard = File.ReadAllText(Path.Combine(androidDir, "proguard-user.txt"));
            Assert.IsTrue(proguard.Contains("com.ess.notifications.ESSAndroidNotificationBridge"), "proguard-user.txt must keep ESSAndroidNotificationBridge.");
            Assert.IsTrue(proguard.Contains("PlayIntegrityAppCheckProviderFactory"), "proguard-user.txt must keep PlayIntegrityAppCheckProviderFactory.");

            string bootstrap = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Push", "ESSGamePushBootstrap.cs"));
            Assert.IsTrue(bootstrap.Contains("https://push-api.emperorsmartsolutions.com"), "Bootstrap must target production Push API URL.");
            Assert.IsTrue(bootstrap.Contains("carromclash://oauth"), "Bootstrap must preserve carromclash://oauth non-push route.");
            Assert.IsTrue(bootstrap.Contains("PromptOnceOnFirstInit"), "Bootstrap must configure one-time Android 13+ permission prompt.");

            // Native iOS Firebase Analytics (GA4 Stream 16629321366) parity checks
            string iosDir = Path.Combine(Application.dataPath, "Plugins", "iOS");
            string iosPlistPath = Path.Combine(iosDir, "GoogleService-Info.plist");
            Assert.IsTrue(File.Exists(iosPlistPath), "Assets/Plugins/iOS/GoogleService-Info.plist must exist.");
            string iosPlist = File.ReadAllText(iosPlistPath);
            Assert.IsTrue(iosPlist.Contains("ess-multigame-notifications"), "GoogleService-Info.plist must target ess-multigame-notifications.");
            Assert.IsTrue(iosPlist.Contains("1:403886749307:ios:cbd7e265a15a3f1196d4de"), "GoogleService-Info.plist must carry Carrom Clash iOS Firebase App ID.");
            Assert.IsTrue(iosPlist.Contains("com.emperorsmartsolutions.carromclash"), "GoogleService-Info.plist must match Carrom Clash bundle ID.");
            Assert.IsTrue(iosPlist.Contains("<key>IS_ANALYTICS_ENABLED</key>") && iosPlist.Contains("<true"), "GoogleService-Info.plist must enable IS_ANALYTICS_ENABLED for GA4 iOS stream.");
            Assert.IsFalse(iosPlist.Contains("BEGIN PRIVATE KEY"), "GoogleService-Info.plist must never contain a private key.");

            string iosAnalyticsBridge = File.ReadAllText(Path.Combine(iosDir, "CarromFirebaseAnalyticsBridge.mm"));
            Assert.IsTrue(iosAnalyticsBridge.Contains("CarromIosAnalytics_Initialize"), "CarromFirebaseAnalyticsBridge.mm must export CarromIosAnalytics_Initialize.");
            Assert.IsTrue(iosAnalyticsBridge.Contains("CarromIosAnalytics_SetUserId"), "CarromFirebaseAnalyticsBridge.mm must export CarromIosAnalytics_SetUserId.");
            Assert.IsTrue(iosAnalyticsBridge.Contains("CarromIosAnalytics_SetUserProperty"), "CarromFirebaseAnalyticsBridge.mm must export CarromIosAnalytics_SetUserProperty.");
            Assert.IsTrue(iosAnalyticsBridge.Contains("CarromIosAnalytics_LogEvent"), "CarromFirebaseAnalyticsBridge.mm must export CarromIosAnalytics_LogEvent.");
            Assert.IsTrue(iosAnalyticsBridge.Contains("[FIRAnalytics logEventWithName:"), "CarromFirebaseAnalyticsBridge.mm must forward events to FIRAnalytics.");
            Assert.IsTrue(iosAnalyticsBridge.Contains("[FIRApp configure]"), "CarromFirebaseAnalyticsBridge.mm must safely ensure FIRApp is configured.");

            string analyticsCs = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromAnalytics.cs"));
            Assert.IsTrue(analyticsCs.Contains("UNITY_IOS") && analyticsCs.Contains("CarromIosAnalytics_LogEvent"),
                "CarromAnalytics.cs must bridge UNITY_IOS calls to CarromIosAnalytics_LogEvent.");
            Assert.DoesNotThrow(() => Emperor.CarromClash.Editor.CarromIosBuilder.ValidateIosComplianceOrThrow(),
                "CarromIosBuilder.ValidateIosComplianceOrThrow must pass with iOS Firebase Analytics wired.");
        }

        [Test]
        public void AdMobOnly_CarromConfigAnalyticsAndNativeBridges_HaveZeroUnityAdsAndStayPolicySafe()
        {
            var cfg = Resources.Load<CarromBuildConfig>("CarromBuildConfig");
            Assert.IsNotNull(cfg, "Resources/CarromBuildConfig.asset must exist.");
            Assert.AreEqual("ca-app-pub-9242941777849545~8872725952", cfg.androidAdMobAppId);
            Assert.AreEqual("ca-app-pub-9242941777849545~2247928657", cfg.iosAdMobAppId);

            string mainTpl = File.ReadAllText(Path.Combine(Application.dataPath, "Plugins", "Android", "mainTemplate.gradle"));
            Assert.IsFalse(mainTpl.Contains("com.unity3d.ads:unity-ads", StringComparison.OrdinalIgnoreCase), "mainTemplate.gradle must NOT declare unity-ads.");
            Assert.IsFalse(mainTpl.Contains("com.google.ads.mediation:unity", StringComparison.OrdinalIgnoreCase), "mainTemplate.gradle must NOT declare Unity mediation adapter.");
            Assert.IsTrue(mainTpl.Contains("com.google.ads.mediation:facebook:6.22.1.0", StringComparison.Ordinal), "mainTemplate.gradle must declare Meta Audience Network AdMob Mediation adapter 6.22.1.0.");

            string proguard = File.ReadAllText(Path.Combine(Application.dataPath, "Plugins", "Android", "proguard-user.txt"));
            Assert.IsFalse(proguard.Contains("com.unity3d.ads", StringComparison.OrdinalIgnoreCase), "proguard-user.txt must NOT keep Unity Ads.");
            Assert.IsFalse(proguard.Contains("com.google.ads.mediation.unity", StringComparison.OrdinalIgnoreCase), "proguard-user.txt must NOT keep Unity Mediation.");
            Assert.IsTrue(proguard.Contains("com.google.ads.mediation.facebook.**", StringComparison.Ordinal) && proguard.Contains("com.facebook.ads.**", StringComparison.Ordinal),
                "proguard-user.txt must keep Meta Audience Network SDK & AdMob Mediation adapter.");

            // Verify all 14 exact Meta Audience Network Bidding Placement IDs (App 1797934894631469)
            Assert.AreEqual("1797934894631469", cfg.metaAppId);
            Assert.AreEqual("1797934894631469_1797935021298123", cfg.androidMetaBannerPlacementId);
            Assert.AreEqual("1797934894631469_1797935037964788", cfg.androidMetaInterstitialPlacementId);
            Assert.AreEqual("1797934894631469_1797935047964787", cfg.androidMetaRewardedPlacementId);
            Assert.AreEqual("1797934894631469_1797935031298122", cfg.androidMetaRewardedInterstitialPlacementId);
            Assert.AreEqual("1797934894631469_1797935044631454", cfg.androidMetaNativePlacementId);
            Assert.AreEqual("1797934894631469_1797935034631455", cfg.androidMetaNativeBannerPlacementId);
            Assert.AreEqual("1797934894631469_1797935024631456", cfg.androidMetaMediumRectanglePlacementId);
            Assert.AreEqual("1797934894631469_1797935014631457", cfg.iosMetaBannerPlacementId);
            Assert.AreEqual("1797934894631469_1797935051298120", cfg.iosMetaInterstitialPlacementId);
            Assert.AreEqual("1797934894631469_1797935041298121", cfg.iosMetaRewardedPlacementId);
            Assert.AreEqual("1797934894631469_1797935027964789", cfg.iosMetaRewardedInterstitialPlacementId);
            Assert.AreEqual("1797934894631469_1797935011298124", cfg.iosMetaNativePlacementId);
            Assert.AreEqual("1797934894631469_1797935007964791", cfg.iosMetaNativeBannerPlacementId);
            Assert.AreEqual("1797934894631469_1797935017964790", cfg.iosMetaMediumRectanglePlacementId);

            // Verify analytics logs pure AdMob events cleanly
            var analyticsSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromAnalytics.cs"));
            Assert.IsFalse(analyticsSrc.Contains("unity_ads", StringComparison.OrdinalIgnoreCase), "CarromAnalytics.cs must not reference unity_ads.");
            Assert.AreEqual("ad_impression", CarromAnalytics.MapAdEventName("AD_IMPRESSION"));
            Assert.AreEqual("carrom_ad_rewarded", CarromAnalytics.MapAdEventName("AD_REWARDED_COMPLETE"));

            var appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            Assert.IsFalse(appSrc.Contains("ConfigureUnityAdsFallback", StringComparison.OrdinalIgnoreCase), "CarromClashApp must NOT wire Unity Ads.");

            var iosBuilder = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Editor", "CarromIosBuilder.cs"));
            Assert.IsTrue(iosBuilder.Contains("\"1.0.29\""), "CarromIosBuilder must target marketing version 1.0.29.");
            Assert.IsTrue(iosBuilder.Contains("pod 'FirebaseAnalytics', '~> 12.0'"), "CarromIosBuilder must include FirebaseAnalytics ~> 12.0 for iOS GA4.");
            Assert.IsTrue(iosBuilder.Contains("FIREBASE_ANALYTICS_COLLECTION_ENABLED"), "CarromIosBuilder must enable FIREBASE_ANALYTICS_COLLECTION_ENABLED in Info.plist.");
            Assert.IsTrue(iosBuilder.Contains("pod 'Google-Mobile-Ads-SDK', '~> 13.3'"), "CarromIosBuilder must target Google-Mobile-Ads-SDK ~> 13.3.");
            Assert.IsTrue(iosBuilder.Contains("pod 'GoogleUserMessagingPlatform', '~> 3.1'"), "CarromIosBuilder must use GoogleUserMessagingPlatform ~> 3.1.");
            Assert.IsTrue(iosBuilder.Contains("pod 'GoogleMobileAdsMediationFacebook', '6.22.1.0'"), "CarromIosBuilder must include Meta Audience Network AdMob Mediation adapter 6.22.1.0.");
            Assert.IsTrue(iosBuilder.Contains("v9wttpbfk9.skadnetwork") && iosBuilder.Contains("n38lu8286q.skadnetwork"), "CarromIosBuilder must include Meta SKAdNetwork IDs.");
            Assert.IsFalse(iosBuilder.Contains("pod 'UnityAds'", StringComparison.OrdinalIgnoreCase), "CarromIosBuilder must NOT include UnityAds pod.");
            Assert.IsFalse(iosBuilder.Contains("GoogleMobileAdsMediationUnity", StringComparison.OrdinalIgnoreCase), "CarromIosBuilder must NOT include Unity Mediation adapter pod.");
            Assert.IsFalse(iosBuilder.Contains("4468km3qt4.skadnetwork", StringComparison.OrdinalIgnoreCase), "CarromIosBuilder must NOT include Unity Ads SKAdNetwork ID.");
            Assert.IsTrue(iosBuilder.Contains("Dummy.swift") && iosBuilder.Contains("[ESS] Copy Pod Resource Bundles"),
                "CarromIosBuilder must include Dummy.swift and copy pod resource bundles into the main app bundle.");
            Assert.IsTrue(iosBuilder.Contains("NSAppTransportSecurity") && iosBuilder.Contains("NSAllowsArbitraryLoadsInWebContent") && iosBuilder.Contains("NSAllowsArbitraryLoadsForMedia"),
                "CarromIosBuilder must configure ATS web content and media exceptions for fullscreen video/webview creatives.");
            Assert.IsTrue(iosBuilder.Contains("-Wl,-U,_UnityPause") && iosBuilder.Contains("-ObjC"),
                "CarromIosBuilder must add -ObjC and -Wl,-U,_UnityPause linker flags.");

            string pkgPluginsRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "packages", "com.emperorsmartsolutions.core", "Runtime", "Plugins"));
            string androidBridge = File.ReadAllText(Path.Combine(pkgPluginsRoot, "Android", "EssAdMobBridge.java"));
            Assert.IsFalse(androidBridge.Contains("configureUnityAdsFallback", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(androidBridge.Contains("com.unity3d.ads", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(androidBridge.Contains("com.google.ads.mediation.unity", StringComparison.OrdinalIgnoreCase));
            Assert.IsTrue(androidBridge.Contains("FacebookMediationAdapter") && androidBridge.Contains("hasMetaAdapter"));
            Assert.IsTrue(androidBridge.Contains("REWARDED_CALLBACK_SENT"));

            string iosBridge = File.ReadAllText(Path.Combine(pkgPluginsRoot, "iOS", "EssAdMobBridge.mm"));
            Assert.IsFalse(iosBridge.Contains("EssIosAdMob_ConfigureUnityAdsFallback", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(iosBridge.Contains("UnityAds", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(iosBridge.Contains("GADMediationAdapterUnity", StringComparison.OrdinalIgnoreCase));
            Assert.IsTrue(iosBridge.Contains("FBAdSettings setAdvertiserTrackingEnabled") && iosBridge.Contains("hasMetaAdapter"));
            Assert.IsTrue(iosBridge.Contains("[strongSelf loadInterstitial];") && iosBridge.Contains("[strongSelf loadAppOpen];"),
                "iOS EssAdMobBridge.mm must preload Interstitial and App Open alongside Rewarded on GMA init.");
            Assert.IsTrue(iosBridge.Contains("UnityPause(1)") && iosBridge.Contains("UnityPause(0)"),
                "iOS EssAdMobBridge.mm must pause/resume Unity around fullscreen ads.");
            Assert.IsTrue(iosBridge.Contains("adWillPresentFullScreenContent:") && iosBridge.Contains("canPresentFromRootViewController:vc error:"),
                "iOS EssAdMobBridge.mm must implement adWillPresentFullScreenContent and canPresentFromRootViewController precheck.");
            Assert.IsTrue(iosBridge.Contains("scheduleBlankModalWatchdogForFormat:") && iosBridge.Contains("UISceneActivationStateForegroundActive"),
                "iOS EssAdMobBridge.mm must enforce active window-scene lookup and blank-modal watchdog recovery.");
            Assert.IsTrue(iosBridge.Contains("EssIosAdMob_GetDiagnosticSummary") && iosBridge.Contains("gma_interstitial_load_fail") && iosBridge.Contains("gma_rewarded_load_fail"),
                "iOS EssAdMobBridge.mm must export live diagnostic summary and log AdMob load/show errors.");
            Assert.IsTrue(iosBridge.Contains("presentingGmaAd"),
                "iOS EssAdMobBridge.mm must retain presenting AdMob objects until dismissal/failure.");
            Assert.IsTrue(iosBridge.Contains("UnityGetGLViewController") && iosBridge.Contains("UnityGetMainWindow") && iosBridge.Contains("TextEffects") && iosBridge.Contains("GADAdSizeBanner"),
                "iOS EssAdMobBridge.mm must prioritize Unity root VC, avoid utility windows, restore main window, and use compact 320x50pt GADAdSizeBanner sizing.");

            string admobMgrSrc = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "packages", "com.emperorsmartsolutions.core", "Runtime", "AdMobManager.cs")));
            Assert.IsFalse(admobMgrSrc.Contains("ConfigureUnityAdsFallback", StringComparison.OrdinalIgnoreCase));
            Assert.IsTrue(admobMgrSrc.Contains("WaitAndShowRewardedRoutine") && admobMgrSrc.Contains("TryShowColdStartAppOpenIfReady") && admobMgrSrc.Contains("EvaluateAppOpenReadiness") && admobMgrSrc.Contains("TryShowSmokeAppOpenDiagnostic"),
                "AdMobManager must support 6.0s Rewarded load wait, 2nd+ cold-launch App Open, AppOpen readiness diagnostics, and Smoke App Open test.");
            Assert.IsTrue(admobMgrSrc.Contains("RewardedTapWaitTimeoutSec = 6.0f") && admobMgrSrc.Contains("ColdStartAppOpenWindowSec = 12.0f"),
                "AdMobManager must enforce 6.0s rewarded tap wait and 12.0s cold-start App Open window.");
            Assert.IsTrue(appSrc.Contains("SetVersionFooter") && appSrc.Contains("BuildAdSmokeDiagnosticsModal") && appSrc.Contains("SmokeAppOpenBtn"),
                "CarromClashApp must wire clean Settings version footer and 5-tap Ad Smoke Diagnostics modal with App Open test.");

            Assert.IsTrue(appSrc.Contains("awaySec >= 8f") && appSrc.Contains("TryShowColdStartAppOpenIfReady") && appSrc.Contains("matchWasStarted"),
                "CarromClashApp must enable 8s App Open resume, 2nd+ cold launch App Open, and match-close interstitial on exit.");
        }

        [Test]
        public void Localization_All8LanguagesComplete_PlaceholderParity_ZeroEmojiOrDegree()
        {
            var ta = Resources.Load<TextAsset>("Localization/carrom_i18n");
            Assert.IsNotNull(ta, "Resources/Localization/carrom_i18n.json must exist.");
            CarromLocalization.LoadFromJsonString(ta.text);

            var langs = CarromLocalization.SupportedLanguages;
            Assert.AreEqual(8, langs.Length, "Carrom Clash requires 8 supported languages (en, hi, es, pt, fr, id, tr, ar).");

            IReadOnlyList<string> enKeys = CarromLocalization.GetAllEnglishKeys();
            Assert.GreaterOrEqual(enKeys.Count, 388, "Expected full UI & gameplay localization key catalog.");

            var phRegex = new Regex(@"\{(\d+)\}");
            foreach (CarromLanguageOption lang in langs)
            {
                foreach (string key in enKeys)
                {
                    Assert.IsTrue(CarromLocalization.TryGetRaw(lang.Code, key, out string val), $"Missing key '{key}' in '{lang.Code}'.");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(val), $"Empty translation for '{key}' in '{lang.Code}'.");
                    Assert.IsFalse(val.Contains("\u00B0"), $"Translation '{key}' in '{lang.Code}' must not contain degree glyph.");
                    for (int c = 0; c < val.Length; c++)
                    {
                        Assert.IsFalse(char.IsSurrogate(val[c]), $"Translation '{key}' in '{lang.Code}' must contain zero raw Unicode emojis.");
                    }

                    Assert.IsTrue(CarromLocalization.TryGetRaw("en", key, out string enVal));
                    var enMatches = phRegex.Matches(enVal);
                    var curMatches = phRegex.Matches(val);
                    Assert.AreEqual(enMatches.Count, curMatches.Count, $"Placeholder count mismatch for '{key}' in '{lang.Code}': '{val}' vs '{enVal}'.");
                    var enIdxSet = new HashSet<string>();
                    var curIdxSet = new HashSet<string>();
                    for (int i = 0; i < enMatches.Count; i++) enIdxSet.Add(enMatches[i].Groups[1].Value);
                    for (int i = 0; i < curMatches.Count; i++) curIdxSet.Add(curMatches[i].Groups[1].Value);
                    Assert.IsTrue(enIdxSet.SetEquals(curIdxSet), $"Placeholder index mismatch for '{key}' in '{lang.Code}'.");
                }
            }
        }

        [Test]
        public void Localization_StaticFontCoverage_ZeroMissingGlyphsAcrossAll8Languages()
        {
            var ta = Resources.Load<TextAsset>("Localization/carrom_i18n");
            Assert.IsNotNull(ta);
            CarromLocalization.LoadFromJsonString(ta.text);
            CarromScriptShaper.EnsureDevanagariLoaded();
            Assert.IsNotNull(CarromScriptShaper.DevanagariEngine, "Devanagari OTF engine must load from deva_shaping_data.bytes.");
            Assert.IsTrue(CarromScriptShaper.DevanagariEngine.IsLoaded);

            var outfit = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/Outfit-Black SDF.asset");
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/PlusJakartaSans-Bold SDF.asset");
            var mono = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/JetBrainsMono-Bold SDF.asset");
            var deva = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/NotoSansDevanagari-Bold SDF.asset");
            var arab = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/NotoNaskhArabic-Bold SDF.asset");
            Assert.IsNotNull(outfit);
            Assert.IsNotNull(body);
            Assert.IsNotNull(mono);
            Assert.IsNotNull(deva);
            Assert.IsNotNull(arab);

            Assert.AreEqual(AtlasPopulationMode.Static, outfit.atlasPopulationMode);
            Assert.AreEqual(AtlasPopulationMode.Static, body.atlasPopulationMode);
            Assert.AreEqual(AtlasPopulationMode.Static, deva.atlasPopulationMode);
            Assert.AreEqual(AtlasPopulationMode.Static, arab.atlasPopulationMode);

            var richTagRegex = new Regex(@"<[^>]+>");
            var placeholderRegex = new Regex(@"\{\d+\}");
            IReadOnlyList<string> keys = CarromLocalization.GetAllEnglishKeys();
            foreach (CarromLanguageOption lang in CarromLocalization.SupportedLanguages)
            {
                string nativeSample = placeholderRegex.Replace(lang.NativeName, "1");
                string shapedNative = richTagRegex.Replace(CarromScriptShaper.ShapeForTmp(nativeSample), "");
                Assert.IsTrue(outfit.HasCharacters(shapedNative, out uint[] missNativeOut, true, false),
                    $"Outfit SDF fallback chain missing glyph in NativeName '{lang.Code}': '{string.Join(",", missNativeOut ?? System.Array.Empty<uint>())}'");

                foreach (string key in keys)
                {
                    Assert.IsTrue(CarromLocalization.TryGetRaw(lang.Code, key, out string raw));
                    string cleanRaw = placeholderRegex.Replace(raw, "12");
                    string shaped = CarromScriptShaper.ShapeForTmp(cleanRaw);
                    string plainGlyphs = richTagRegex.Replace(shaped, "");
                    if (string.IsNullOrEmpty(plainGlyphs)) continue;

                    Assert.IsTrue(outfit.HasCharacters(plainGlyphs, out uint[] missOutfit, true, false),
                        $"Outfit SDF chain missing glyph for [{lang.Code}:{key}] raw='{raw}' missingCodepoints='{string.Join(",", missOutfit ?? System.Array.Empty<uint>())}'");
                    Assert.IsTrue(body.HasCharacters(plainGlyphs, out uint[] missBody, true, false),
                        $"PlusJakartaSans SDF chain missing glyph for [{lang.Code}:{key}] raw='{raw}' missingCodepoints='{string.Join(",", missBody ?? System.Array.Empty<uint>())}'");
                }
            }
        }

        [Test]
        public void ScriptShapers_DevanagariOtfAndArabicBiDi_ProduceValidPuaAndVisualOrder()
        {
            CarromScriptShaper.EnsureDevanagariLoaded();
            var deva = CarromScriptShaper.DevanagariEngine;
            Assert.IsNotNull(deva);
            Assert.IsTrue(deva.IsLoaded);

            IReadOnlyList<ushort> boardGids = deva.ShapeToGlyphIdsForTest("\u092C\u094B\u0930\u094D\u0921"); // बोर्ड
            Assert.GreaterOrEqual(boardGids.Count, 2);
            IReadOnlyList<ushort> conjGids = deva.ShapeToGlyphIdsForTest("\u092A\u094D\u0930"); // प्र
            Assert.Less(conjGids.Count, 3, "Devanagari halant conjunct 'प्र' must ligature below 3 raw glyphs.");

            string hindiUi = CarromScriptShaper.ShapeForTmp("\u0938\u0947\u091F\u093F\u0902\u0917\u094D\u0938 +500"); // सेटिंग्स +500
            Assert.IsTrue(hindiUi.Contains("+500"));
            bool hasPua = false;
            for (int i = 0; i < hindiUi.Length; i++)
            {
                if (hindiUi[i] >= 0xE000 && hindiUi[i] <= 0xF8FF) { hasPua = true; break; }
            }
            Assert.IsTrue(hasPua, "Devanagari shaper must emit PUA glyph codepoints for TMP static font.");

            string ar = CarromScriptShaper.ShapeForTmp("\u0627\u0644\u0623\u0648\u0646\u0644\u0627\u064A\u0646 +500 1V1"); // الأونلاين +500 1V1
            Assert.IsTrue(ar.Contains("+500"), $"Arabic BiDi must keep LTR '+500' intact, got: {ar}");
            Assert.IsTrue(ar.Contains("1V1"), $"Arabic BiDi must keep LTR '1V1' intact, got: {ar}");
            string arComma = CarromScriptShaper.ShapeForTmp("\u0645\u0633\u062A\u0648\u0649 1 \u00B7 1,154 \u062A\u0635\u0646\u064A\u0641");
            Assert.IsTrue(arComma.Contains("1,154"), $"Arabic BiDi must preserve comma-separated numbers like '1,154', got: {arComma}");
            bool hasPresB = false;
            for (int i = 0; i < ar.Length; i++)
            {
                if (ar[i] >= 0xFE70 && ar[i] <= 0xFEFC) { hasPresB = true; break; }
            }
            Assert.IsTrue(hasPresB, "Arabic shaper must emit Presentation Forms-B joining glyphs.");

            // Regression: unmatched literal '<' (e.g., "< PREV" in Arabic/Hindi) must terminate immediately without hanging
            string arUnclosedLt = CarromScriptShaper.ShapeForTmp("< \u0627\u0644\u0633\u0627\u0628\u0642");
            Assert.IsFalse(string.IsNullOrEmpty(arUnclosedLt));
            string hiUnclosedLt = CarromScriptShaper.ShapeForTmp("< \u092A\u093F\u091B\u0932\u0947");
            Assert.IsFalse(string.IsNullOrEmpty(hiUnclosedLt));
        }

        [Test]
        public void Localization_LocaleResolution_AndSaveStoreLanguagePersistence()
        {
            Assert.AreEqual("hi", CarromLocalization.ResolveInitialLanguageCode("hi", SystemLanguage.Spanish, "es"));
            Assert.AreEqual("ar", CarromLocalization.ResolveInitialLanguageCode("", SystemLanguage.Arabic, "ar"));
            Assert.AreEqual("es", CarromLocalization.ResolveInitialLanguageCode("", SystemLanguage.Spanish, "es"));
            Assert.AreEqual("pt", CarromLocalization.ResolveInitialLanguageCode("", SystemLanguage.Portuguese, "pt"));
            Assert.AreEqual("fr", CarromLocalization.ResolveInitialLanguageCode("", SystemLanguage.French, "fr"));
            Assert.AreEqual("id", CarromLocalization.ResolveInitialLanguageCode("", SystemLanguage.Indonesian, "id"));
            Assert.AreEqual("tr", CarromLocalization.ResolveInitialLanguageCode("", SystemLanguage.Turkish, "tr"));
            Assert.AreEqual("hi", CarromLocalization.ResolveInitialLanguageCode("", SystemLanguage.Unknown, "hi"));
            Assert.AreEqual("en", CarromLocalization.ResolveInitialLanguageCode("", SystemLanguage.Japanese, "ja"));

            Assert.AreEqual("hi", CarromSaveStore.NormalizeLanguageCodeOrEmpty(" HI "));
            Assert.AreEqual("", CarromSaveStore.NormalizeLanguageCodeOrEmpty("xx_unknown"));

            var data = CarromSaveStore.CreateFresh();
            data.languageCode = "pt";
            string json = JsonUtility.ToJson(data);
            var roundtrip = JsonUtility.FromJson<CarromSaveData>(json);
            Assert.AreEqual("pt", roundtrip.languageCode);
        }

        [Test]
        public void ManualSignInOnly_SourceContainsZeroAutoPopupsAndZeroSignInAuto()
        {
            string appPath = Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs");
            Assert.IsTrue(File.Exists(appPath));
            string src = File.ReadAllText(appPath);

            Assert.IsFalse(src.Contains("signInAuto"), "Automatic CredentialManager signInAuto must stay permanently removed.");
            Assert.IsFalse(src.Contains("autoLaunch"), "TryStartNativeAndroidGoogleSignIn must accept zero autoLaunch mode.");

            int authStart = src.IndexOf("private void AuthenticateSilently()", System.StringComparison.Ordinal);
            Assert.Greater(authStart, 0);
            int authEnd = src.IndexOf("private void RefreshClubLiveCountsFromServer()", authStart, System.StringComparison.Ordinal);
            Assert.Greater(authEnd, authStart);
            string authBody = src.Substring(authStart, authEnd - authStart);
            Assert.IsFalse(authBody.Contains("OpenSocialConnectModal"), "AuthenticateSilently must NEVER open sign-in popup automatically.");
            Assert.IsFalse(authBody.Contains("TryStartNativeAndroidGoogleSignIn"), "AuthenticateSilently must NEVER auto-launch Google sign-in.");
        }

        [Test]
        public void HangAudit_BuildConfig_QueryParamWithEquals_ParsedCleanly()
        {
            var cfg = ScriptableObject.CreateInstance<CarromBuildConfig>();
            cfg.activeEnvironment = CarromEnvironment.Dev;
            cfg.devApiUrl = "http://127.0.0.1:4201";
            cfg.allowSameOriginPort4176InWebGl = true;

            Assert.AreEqual("https://api.carromclash.app/v1", cfg.ResolveBaseApiUrl("http://127.0.0.1:4176/?api=https://api.carromclash.app/v1?foo=bar"));
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void HangAudit_FindNearestValidStrikerSlide_CrowdedFineSweep_FindsGap()
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            // Place pucks tightly across the entire Seat 0 baseline except a single narrow 3,000-micro gap at slide=+12,500
            // (halfway between coarse step=0 and step=25,000), proving the 2,500 fine-sweep finds it cleanly.
            Vec2Micro targetGap = CarromEngine.GetStrikerBaselinePosition(0, 2, 12_500L);
            long yLine = targetGap.Y;
            var blockers = new List<long>
            {
                targetGap.X - 56_500L,
                targetGap.X + 56_500L,
                targetGap.X - 110_000L,
                targetGap.X - 165_000L,
                targetGap.X - 220_000L,
                targetGap.X - 275_000L,
                targetGap.X - 330_000L,
                targetGap.X + 110_000L,
                targetGap.X + 165_000L,
                targetGap.X + 220_000L,
                targetGap.X + 275_000L,
                targetGap.X + 330_000L
            };
            int blockerIdx = 0;
            for (int i = 0; i < st.Pieces.Count; i++)
            {
                if (st.Pieces[i].Kind == PieceKind.Striker) continue;
                if (blockerIdx < blockers.Count)
                {
                    st.Pieces[i].Pocketed = false;
                    st.Pieces[i].X = blockers[blockerIdx++];
                    st.Pieces[i].Y = yLine;
                }
                else
                {
                    st.Pieces[i].Pocketed = true;
                }
                st.Pieces[i].Vx = 0;
                st.Pieces[i].Vy = 0;
            }

            long safeSlide = CarromEngine.FindNearestValidStrikerSlide(st, 0, 0L);
            Vec2Micro safePos = CarromEngine.GetStrikerBaselinePosition(0, 2, safeSlide);
            Assert.IsTrue(CarromEngine.IsStrikerPositionClear(st, safePos.X, safePos.Y),
                $"Crowded baseline fine sweep must return a collision-free slide (got {safeSlide}).");
            Assert.IsTrue(safeSlide > 0L && safeSlide < 25_000L && (safeSlide % 25_000L) != 0L,
                $"Fine sweep must discover an off-grid window inside [0, 25000] (got {safeSlide}).");
        }

        [Test]
        public void HangAudit_StudioCardSurface_RepeatedConfigure_SkipsRedundantReapply()
        {
            var go = new GameObject("SurfaceChurnTest", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(StudioCardSurface));
            try
            {
                var surface = go.GetComponent<StudioCardSurface>();
                var img = go.GetComponent<UnityEngine.UI.Image>();
                Color expected = new Color(0.20f, 0.35f, 0.65f, 1f);
                surface.Configure(expected, expected * 0.7f, Color.white, Color.black, 0.2f, 0.01f, 0.05f, 0.16f, 0f);
                Assert.AreEqual(expected, img.color);

                // Sentinel: if Configure early-outs on identical config, our manual tint won't be reset.
                img.color = Color.magenta;
                surface.Configure(expected, expected * 0.7f, Color.white, Color.black, 0.2f, 0.01f, 0.05f, 0.16f, 0f);
                Assert.AreEqual(Color.magenta, img.color, "Identical Configure() calls must early-out cleanly.");

                // Different config MUST apply cleanly.
                surface.Configure(Color.cyan, Color.blue, Color.white, Color.black, 0.2f, 0.01f, 0.05f, 0.16f, 0f);
                Assert.AreEqual(Color.cyan, img.color);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void HangAudit_AndroidAndBridgeGuards_PresentOnDisk()
        {
            string proguardPath = Path.Combine(Application.dataPath, "Plugins", "Android", "proguard-user.txt");
            Assert.IsTrue(File.Exists(proguardPath), "proguard-user.txt must exist for release minification.");
            string proguard = File.ReadAllText(proguardPath);
            Assert.IsTrue(proguard.Contains("com.emperorsmartsolutions.**"), "proguard-user.txt must keep all ESS native bridges.");

            string builderSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Editor", "CarromAndroidBuilder.cs"));
            Assert.IsTrue(builderSrc.Contains("android:hardwareAccelerated=\\\"false\\\"") || builderSrc.Contains("hardwareAccelerated=\"false\""),
                "CarromFirebaseGradlePostProcessor must rewrite unityLibrary hardwareAccelerated=false -> true.");

            string authBridge = File.ReadAllText(Path.Combine(Application.dataPath, "Plugins", "Android", "CarromGoogleAuthBridge.java"));
            Assert.IsTrue(authBridge.Contains("IN_FLIGHT") && authBridge.Contains("cancelInFlight"),
                "CarromGoogleAuthBridge.java must enforce single-flight IN_FLIGHT and cancelInFlight.");

            string analyticsBridge = File.ReadAllText(Path.Combine(Application.dataPath, "Plugins", "Android", "CarromFirebaseAnalyticsBridge.java"));
            Assert.IsTrue(analyticsBridge.Contains("EXECUTOR"), "CarromFirebaseAnalyticsBridge.java must offload analytics calls off UI thread.");

            string socketSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromDuelSocket.cs"));
            Assert.IsTrue(socketSrc.Contains("EnqueueDropOnce") && socketSrc.Contains("ConnectTimeoutMs") && socketSrc.Contains("CloseTimeoutMs"),
                "CarromDuelSocket.cs must bound ConnectAsync/CloseAsync and invoke EnqueueDropOnce before teardown on keepalive expiry.");
        }

        [Test]
        public void OnlineTour_CityCardAndPeekSnap_AndCenteredBoardLaunch_AndDragThreshold()
        {
            Assert.GreaterOrEqual(CarromClashApp.ComputeScaledDragThresholdPx(440f), 28, "High-DPI mobile drag threshold must absorb natural thumb jitter.");
            Assert.GreaterOrEqual(CarromClashApp.ComputeScaledDragThresholdPx(0f), 24, "Fallback DPI drag threshold must stay safe >= 24px.");

            var rootGo = new GameObject("CarouselTest", typeof(RectTransform));
            try
            {
                var rt = rootGo.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(1080f, 960f);
                var carousel = rootGo.AddComponent<CarromSwipeCarousel>();
                carousel.Initialize(rt);

                var cardObjects = new List<GameObject>();
                for (int i = 0; i < 6; i++)
                {
                    var card = new GameObject($"Card_{i}", typeof(RectTransform));
                    card.transform.SetParent(rt, false);
                    carousel.RegisterCard(card.GetComponent<RectTransform>());
                    cardObjects.Add(card);
                }

                carousel.SnapTo(0, instant: true);
                Assert.IsTrue(cardObjects[0].GetComponent<CanvasGroup>().blocksRaycasts, "Centered card must receive clicks.");
                Assert.IsTrue(cardObjects[1].GetComponent<CanvasGroup>().blocksRaycasts, "Peeking neighbor card must remain clickable to snap.");

                int launchedIdx = -1;
                carousel.OnCenteredCardClicked += idx => launchedIdx = idx;

                // Tapping peeking card 1 snaps to card 1 cleanly without prematurely launching
                carousel.NotifyCardTapped(1);
                Assert.AreEqual(1, carousel.SelectedIndex, "Tapping peeking city card must focus that city.");
                Assert.AreEqual(-1, launchedIdx, "Tapping unfocused peeking card must snap rather than immediately launch.");

                // Tapping now-centered card 1 triggers match launch
                carousel.NotifyCardTapped(1);
                Assert.AreEqual(1, launchedIdx, "Tapping centered city card/board must launch match.");
            }
            finally
            {
                Object.DestroyImmediate(rootGo);
            }

            string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            Assert.IsTrue(appSrc.Contains("_tourStatusBanner") && appSrc.Contains("ShowTourStatus"), "Tour screen must surface visible status messages directly.");
            Assert.IsTrue(appSrc.Contains("_pendingAutoQueueOnConnect") && appSrc.Contains("RecoverSessionAndReconnectWs"), "Online city play must auto-refresh/connect WS and auto-queue.");
            Assert.IsTrue(appSrc.Contains("OnCenteredCardClicked") && appSrc.Contains("NotifyCardTapped"), "Tour city cards must trigger carousel tap navigation & launch.");
        }

        [Test]
        public void DuelSocket_Close4001AuthExpired_SeparatesFromFatal4002And4003()
        {
            CarromDuelSocket.ClassifyCloseReason("Closed (4001) Invalid or expired token", out bool fatal4001, out bool exp4001);
            Assert.IsFalse(fatal4001, "4001 expired JWT must NOT be permanently fatal.");
            Assert.IsTrue(exp4001, "4001 expired JWT must signal auth expiry recovery.");

            CarromDuelSocket.ClassifyCloseReason("Closed (4001) Missing access token", out bool fatalMissing, out bool expMissing);
            Assert.IsFalse(fatalMissing);
            Assert.IsTrue(expMissing);

            CarromDuelSocket.ClassifyCloseReason("Closed (4001) Account inactive or erased", out bool fatalErased, out bool expErased);
            Assert.IsTrue(fatalErased, "Erased account must remain fatal.");
            Assert.IsFalse(expErased);

            CarromDuelSocket.ClassifyCloseReason("Closed (4002) Replaced by new session", out bool fatal4002, out bool exp4002);
            Assert.IsTrue(fatal4002, "Session replacement must remain fatal.");
            Assert.IsFalse(exp4002);

            CarromDuelSocket.ClassifyCloseReason("Closed (4003) Account globally banned", out bool fatal4003, out bool exp4003);
            Assert.IsTrue(fatal4003, "Global ban must remain fatal.");
            Assert.IsFalse(exp4003);
        }

        [Test]
        public void LobbyHomepage_PlayVsComputerCard_PositionedBelowPlayOnline_WithoutTierPill()
        {
            string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            Assert.IsTrue(appSrc.Contains("\"PlayVsComputerBtn\""),
                "Homepage must include dedicated PlayVsComputerBtn.");
            Assert.IsFalse(appSrc.Contains("\"HomeBotTierBtn\""),
                "Homepage PlayVsComputerBtn must remain a clean card with no AI level pill.");
            Assert.IsTrue(appSrc.Contains("LaunchOfflineVsBotWithInterstitial"),
                "Homepage PlayVsComputerBtn must route through LaunchOfflineVsBotWithInterstitial.");
            Assert.IsTrue(appSrc.Contains("interstitial_lobby_play_computer"),
                "PlayVsComputerBtn must fire dedicated interstitial_lobby_play_computer placement.");
            Assert.IsTrue(appSrc.Contains("CycleOfflineBotDifficulty") && appSrc.Contains("RefreshOfflineBotTierUi"),
                "OfflinePickerModal difficulty selector must still share CycleOfflineBotDifficulty & RefreshOfflineBotTierUi.");
            Assert.IsTrue(appSrc.Contains("lobby_vs_computer") && appSrc.Contains("lobby_pass_play"),
                "Lobby action cards must use localized lobby_vs_computer and lobby_pass_play keys.");

            string i18nSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Localization", "carrom_i18n.json"));
            Assert.IsTrue(i18nSrc.Contains("\"lobby_vs_computer\": \"PLAY VS COMPUTER\""), "English key lobby_vs_computer missing.");
            Assert.IsTrue(i18nSrc.Contains("\"lobby_pass_play\": \"PASS & PLAY\""), "English key lobby_pass_play missing.");

            // Verify native Android & iOS bridges notify Unity when an interstitial closes or falls through
            string pkgPluginsRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "packages", "com.emperorsmartsolutions.core", "Runtime", "Plugins"));
            string androidBridge = File.ReadAllText(Path.Combine(pkgPluginsRoot, "Android", "EssAdMobBridge.java"));
            Assert.IsTrue(androidBridge.Contains("emitInterstitialClosed") && androidBridge.Contains("OnNativeInterstitialClosed"),
                "Android EssAdMobBridge must notify Unity on interstitial dismiss/failure.");

            string iosBridge = File.ReadAllText(Path.Combine(pkgPluginsRoot, "iOS", "EssAdMobBridge.mm"));
            Assert.IsTrue(iosBridge.Contains("OnNativeInterstitialClosed"),
                "iOS EssAdMobBridge.mm must notify Unity on interstitial dismiss/failure.");
        }

        [Test]
        public void AdMobManager_ShowInterstitialThen_FiresBeforeBoardStart_RespectsCooldown_AndCallsDoneCallback()
        {
            var go = new GameObject("TestAdMobInterstitialThen");
            try
            {
                var mgr = go.AddComponent<Emperor.Core.AdMobManager>();
                mgr.InitializeConsentAndPreload();
                mgr.SetScreenContext(Emperor.Core.EssAdScreen.Lobby);

                // Case 1: Not preloaded -> starts immediately without delay and fires zero impression
                int startedCount = 0;
                var firedPlacements = new List<string>();
                mgr.OnAdTelemetryEvent += (evt, detail) =>
                {
                    if (evt == "AD_IMPRESSION") firedPlacements.Add(detail);
                };

                bool asyncWait1 = mgr.ShowInterstitialThen("interstitial_lobby_play_computer", () => startedCount++);
                Assert.IsFalse(asyncWait1);
                Assert.AreEqual(1, startedCount, "When no interstitial is ready, callback must execute immediately.");
                Assert.AreEqual(0, firedPlacements.Count);

                // Case 2: Preloaded on Lobby -> fires interstitial impression BEFORE callback runs
                var preloadField = typeof(Emperor.Core.AdMobManager).GetField("_isInterstitialPreloaded", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(preloadField, "Missing _isInterstitialPreloaded field on AdMobManager.");
                preloadField.SetValue(mgr, true);

                mgr.ShowInterstitialThen("interstitial_lobby_play_computer", () => startedCount++);
                Assert.AreEqual(2, startedCount, "Editor path should execute callback right after simulated interstitial impression.");
                Assert.AreEqual(1, firedPlacements.Count);
                Assert.AreEqual("interstitial_lobby_play_computer", firedPlacements[0]);

                // Case 3: Immediately tapping again within cooldown -> respects global cooldown & still starts match immediately
                preloadField.SetValue(mgr, true);
                mgr.ShowInterstitialThen("interstitial_lobby_play_computer", () => startedCount++);
                Assert.AreEqual(3, startedCount);
                Assert.AreEqual(1, firedPlacements.Count, "Cooldown must prevent back-to-back interstitial impressions.");

                // Case 4: OnNativeInterstitialClosed safely drains pending callback if triggered asynchronously
                var cbField = typeof(Emperor.Core.AdMobManager).GetField("_pendingInterstitialClosedCallback", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var inflightField = typeof(Emperor.Core.AdMobManager).GetField("_isInterstitialInFlight", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(cbField);
                Assert.IsNotNull(inflightField);
                inflightField.SetValue(mgr, true);
                cbField.SetValue(mgr, (System.Action)(() => startedCount++));
                mgr.OnNativeInterstitialClosed("1");
                Assert.AreEqual(4, startedCount);
                Assert.IsFalse((bool)inflightField.GetValue(mgr));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ShotSyncPolicy_LongBreakShotsNeverReverseEarly_AndSettleTimeoutRespectsRtt()
        {
            // Break shot still animating at 6.5s (previously broke at 4.5s LocalShotAckTimeoutSec!) -> MUST NOT fire watchdog
            bool fireAnimating = CarromShotSyncPolicy.ShouldTriggerShotAckWatchdog(
                isOnlineMatch: true,
                localShotInFlight: true,
                isAnimating: true,
                elapsedSinceSentSec: 6.5f,
                elapsedSinceAnimDoneSec: -1f,
                avgWsRttMs: 180,
                out _);
            Assert.IsFalse(fireAnimating, "Watchdog must NEVER fire while local 240Hz break shot is still animating (<18s).");

            // Shot settled just 1.0s ago on 350ms cellular connection -> wait cleanly!
            bool fireEarlyPostSettle = CarromShotSyncPolicy.ShouldTriggerShotAckWatchdog(
                isOnlineMatch: true,
                localShotInFlight: true,
                isAnimating: false,
                elapsedSinceSentSec: 7.5f,
                elapsedSinceAnimDoneSec: 1.0f,
                avgWsRttMs: 350,
                out _);
            Assert.IsFalse(fireEarlyPostSettle, "Watchdog must wait PostAnimAckTimeoutSec + RTT slack after settle.");

            // Shot settled 3.5s ago on 350ms RTT (3.0 + 0.35 = 3.35s) -> triggers idempotent recovery cleanly
            bool fireSettled = CarromShotSyncPolicy.ShouldTriggerShotAckWatchdog(
                isOnlineMatch: true,
                localShotInFlight: true,
                isAnimating: false,
                elapsedSinceSentSec: 10.0f,
                elapsedSinceAnimDoneSec: 3.5f,
                avgWsRttMs: 350,
                out bool settledTimeout);
            Assert.IsTrue(fireSettled);
            Assert.IsTrue(settledTimeout);

            // Hard 18s ceiling handles pathological hung animation
            bool fireCeiling = CarromShotSyncPolicy.ShouldTriggerShotAckWatchdog(
                isOnlineMatch: true,
                localShotInFlight: true,
                isAnimating: true,
                elapsedSinceSentSec: 18.2f,
                elapsedSinceAnimDoneSec: -1f,
                avgWsRttMs: 120,
                out bool settledOnCeiling);
            Assert.IsTrue(fireCeiling);
            Assert.IsFalse(settledOnCeiling);
        }

        [Test]
        public void ShotSyncPolicy_OnlyShotErrorsRollback_AndLowFpsCatchupAvoidsSlowMotion()
        {
            Assert.IsTrue(CarromShotSyncPolicy.ShouldRollbackOnServerError("SHOT_REJECTED", ""));
            Assert.IsTrue(CarromShotSyncPolicy.ShouldRollbackOnServerError("ERROR", "NOT_YOUR_TURN"));
            Assert.IsTrue(CarromShotSyncPolicy.ShouldRollbackOnServerError("ERROR", "SHOT_RATE_LIMIT"));
            Assert.IsTrue(CarromShotSyncPolicy.ShouldRollbackOnServerError("ERROR", "WS_RATE_LIMITED"));

            // Unrelated chat/audio/gift errors must NEVER reverse or interrupt an in-flight shot!
            Assert.IsFalse(CarromShotSyncPolicy.ShouldRollbackOnServerError("ERROR", "CHAT_RATE_LIMITED"));
            Assert.IsFalse(CarromShotSyncPolicy.ShouldRollbackOnServerError("ERROR", "AUDIO_COOLDOWN_ACTIVE"));
            Assert.IsFalse(CarromShotSyncPolicy.ShouldRollbackOnServerError("ERROR", "GIFT_RATE_LIMITED"));
            Assert.IsFalse(CarromShotSyncPolicy.ShouldRollbackOnServerError("ERROR", "INVALID_PAYLOAD"));

            // 100ms frame drop (10 FPS hitch) must step full 24 substeps without losing wall-clock physics speed!
            int substeps = CarromShotSyncPolicy.ComputePhysicsStepBudget(0.10f, 0f, 1.0f, out float rem);
            Assert.AreEqual(24, substeps, "0.10s * 240Hz = 24 substeps must execute in a single frame without slow-motion capping.");
            Assert.Less(rem, 0.01f);
        }

        [Test]
        public void Tabletop3D_ComputeSlideMicroFromPosition_Matches2P_3P_And4P_Baselines()
        {
            long testSlide = 420_000L;
            foreach (int pCount in new[] { 2, 3, 4 })
            {
                for (int seat = 0; seat < pCount; seat++)
                {
                    Vec2Micro pos = CarromEngine.GetStrikerBaselinePosition(seat, pCount, testSlide);
                    long roundTrip = CarromTabletop3D.ComputeSlideMicroFromPosition(pos, seat, pCount);
                    Assert.IsTrue(Mathf.Abs(roundTrip - testSlide) <= 5L,
                        $"Slide round-trip mismatch for {pCount}P Seat {seat}: expected {testSlide}, got {roundTrip}");
                }
            }
        }

        [Test]
        public void MatchState_CopyFrom_AndShotTelemetry_AndOfflineFallbackGuard_Verified()
        {
            var original = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            var snapshot = original.Clone();

            // Mutate live state with a break shot, then restore cleanly via CopyFrom
            var o = CarromEngine.ExecuteShot(original, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 0L,
                AimDirXMicro = 0L,
                AimDirYMicro = 1_000_000L,
                PowerMicro = 900_000L
            });
            Assert.IsTrue(o.Accepted);
            Assert.AreEqual(1, original.ShotCount);

            original.CopyFrom(snapshot);
            Assert.AreEqual(0, original.ShotCount);
            Assert.AreEqual(snapshot.ActiveSeat, original.ActiveSeat);
            Assert.AreEqual(CarromEngine.ComputeStateHash(snapshot), CarromEngine.ComputeStateHash(original));

            // Verify telemetry tracker
            var tel = new CarromShotTelemetry();
            tel.BeginShot("CAR-TEST", "u1", 1, 1, 1000L, 45);
            tel.SampleActiveFrame(0.08f);
            tel.MarkAnimCompleted(1400);
            tel.MarkAckConfirmed(1, 120, 40);
            tel.MarkDisconnectedBlock();
            Assert.AreEqual(1, tel.TotalOnlineShots);
            Assert.AreEqual(1, tel.ConfirmedShots);
            Assert.AreEqual(1, tel.DisconnectedShotBlocks);
            Assert.AreEqual(1, tel.SlowFrameHitches);

            // Structural guards in runtime scripts
            string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            Assert.IsTrue(appSrc.Contains("Application.targetFrameRate = 60;"), "Mobile targetFrameRate must default to 60 FPS.");
            Assert.IsTrue(appSrc.Contains("RECONNECTING TO TABLE · HOLD SHOT"), "Online shots must never silently run offline when WS is disconnected.");
            Assert.IsTrue(appSrc.Contains("_pendingFocusResync = true;"), "OnApplicationFocus must defer SYNC_ROOM_STATE while a shot is in flight.");

            string wsSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromDuelSocket.cs"));
            Assert.IsTrue(wsSrc.Contains("KeepaliveTimeoutSec = 11f"), "Dead-socket watchdog must tighten to 11s.");
            Assert.IsTrue(wsSrc.Contains("public bool SendJson("), "SendJson must return bool so callers never assume dropped frames succeeded.");
        }

        [Test]
        public void AdStack_ZeroBugAudit_FixesAllLifecycleExpiryAndBonusGuards()
        {
            string pkgPlugins = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "packages", "com.emperorsmartsolutions.core", "Runtime", "Plugins"));
            string androidSrc = File.ReadAllText(Path.Combine(pkgPlugins, "Android", "EssAdMobBridge.java"));
            string iosSrc = File.ReadAllText(Path.Combine(pkgPlugins, "iOS", "EssAdMobBridge.mm"));
            string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));

            // 1. iOS dealloc must clean views synchronously (NEVER dispatch_async retaining self during dealloc!)
            int deallocStart = iosSrc.IndexOf("- (void)dealloc {", System.StringComparison.Ordinal);
            Assert.Greater(deallocStart, 0);
            int deallocEnd = iosSrc.IndexOf("}", deallocStart + 18, System.StringComparison.Ordinal);
            string deallocBody = iosSrc.Substring(deallocStart, deallocEnd - deallocStart);
            Assert.IsTrue(deallocBody.Contains("[self cleanupNativeOverlayViewsOnly]"), "iOS dealloc must call synchronous cleanupNativeOverlayViewsOnly.");
            Assert.IsFalse(deallocBody.Contains("dismissNativeAdOverlayWithReason"), "iOS dealloc must NEVER call dispatch_async dismissNativeAdOverlayWithReason.");

            // 2. iOS 3->2->1->X countdown must attach to NSRunLoopCommonModes so scrolling never stalls countdown
            Assert.IsTrue(iosSrc.Contains("forMode:NSRunLoopCommonModes"), "iOS Native countdown timer must run in NSRunLoopCommonModes.");
            Assert.IsTrue(iosSrc.Contains("videoOpts.startMuted = YES"), "iOS Native video ads must start muted.");
            Assert.IsTrue(androidSrc.Contains("setStartMuted(true)"), "Android Native video ads must start muted.");

            // 3. 55-minute Native Ad TTL expiry guard + overlay visibility watchdog parity on both platforms
            Assert.IsTrue(androidSrc.Contains("NATIVE_AD_TTL_MS") && androidSrc.Contains("isNativeAdOverlayVisible"),
                "Android bridge must enforce 55m Native Ad TTL and expose isNativeAdOverlayVisible.");
            Assert.IsTrue(iosSrc.Contains("self.nativeAdLoadedAt") && iosSrc.Contains("EssIosAdMob_IsNativeAdOverlayVisible"),
                "iOS bridge must enforce 55m Native Ad TTL and expose EssIosAdMob_IsNativeAdOverlayVisible.");

            // 4. Android onActivityDestroyed must notify Unity if Native Overlay or Interstitial was active (zero lockout!)
            Assert.IsTrue(androidSrc.Contains("emitNativeAdOverlayClosed(\"activity_destroyed\")"),
                "Android onActivityDestroyed must notify Unity when Native Overlay is torn down.");
            Assert.IsTrue(androidSrc.Contains("emitInterstitialClosed(false)"),
                "Android bridge must distinguish failed/aborted interstitials (\"0\") from actually shown ones (\"1\").");
            Assert.IsFalse(iosSrc.Contains("loadUnityInterstitial") || iosSrc.Contains("loadUnityRewarded"),
                "iOS GMA bridge must NOT contain Unity Ads fallback preloads.");

            // 5. Atomic banner state sync + Lobby Native warmup + 5-format Smoke Diagnostics
            Assert.IsTrue(appSrc.Contains("ApplyScreenBannerState("), "CarromClashApp must sync banner anchor + visibility atomically.");
            Assert.IsTrue(appSrc.Contains("WarmUpNativeAdIfEligible()"), "Returning to Lobby must warm up Native Advanced ads.");
            Assert.IsTrue(appSrc.Contains("\"SmokeNativeBtn\""), "Ad Smoke Diagnostics modal must include Native Ad test button.");

            // 6. Runtime AdMobManager behavioral assertions:
            //    - Failed bonus interstitial ("0") MUST NOT grant bonus OR burn daily cap!
            //    - Successful bonus interstitial ("1") grants bonus AND records daily cap.
            //    - ShowNativeAdOverlayThen while busy returns false (never deadlocks caller flag).
            //    - SetMasterAdsEnabled(false) immediately suppresses banner visibility.
            var go = new GameObject("TestAdAuditRuntime");
            try
            {
                var mgr = go.AddComponent<Emperor.Core.AdMobManager>();
                mgr.InitializeConsentAndPreload();
                mgr.ConfigureProductionUnitIds(
                    "ca-app-pub-9242941777849545/5076262810",
                    "ca-app-pub-9242941777849545/3383907196",
                    "ca-app-pub-9242941777849545/9994235932",
                    "ca-app-pub-9242941777849545/7731355475",
                    "ca-app-pub-9242941777849545/8401952667");
                // Cross-publisher remote bootstrap guard: old pub-9661048212416719 remote IDs must NEVER overwrite pub-9242941777849545!
                mgr.ApplyRemotePolicy(new Emperor.Core.EssRemoteAdMobPolicyDto
                {
                    enabled = true,
                    androidUnitIds = new Emperor.Core.EssRemoteAdUnitIdsDto
                    {
                        banner = "ca-app-pub-9661048212416719/3281338563",
                        interstitial = "ca-app-pub-9661048212416719/1395869265",
                        rewarded = "ca-app-pub-9661048212416719/9463603533",
                        appOpen = "ca-app-pub-9661048212416719/5918358191"
                    },
                    placements = new[]
                    {
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "interstitial_bonus_daily_2x", enabled = true, format = "interstitial", dailyCap = 1, cooldownSec = 0 }
                    }
                });
                Assert.AreEqual("ca-app-pub-9242941777849545/5076262810", mgr.ResolveRawPlacementProdId("lobby_banner", "BANNER", useIos: false), "Remote policy from a different AdMob publisher must NOT overwrite Android Banner unit.");
                Assert.AreEqual("ca-app-pub-9242941777849545/3383907196", mgr.ResolveRawPlacementProdId("post_match_interstitial", "INTERSTITIAL", useIos: false), "Remote policy from a different AdMob publisher must NOT overwrite Android Interstitial unit.");
                Assert.AreEqual("ca-app-pub-9242941777849545/9994235932", mgr.ResolveRawPlacementProdId("rewarded_double_coins", "REWARDED", useIos: false), "Remote policy from a different AdMob publisher must NOT overwrite Android Rewarded unit.");
                Assert.AreEqual("ca-app-pub-9242941777849545/7731355475", mgr.ResolveRawPlacementProdId("app_open_resume", "APP_OPEN", useIos: false), "Remote policy from a different AdMob publisher must NOT overwrite Android App Open unit.");
                Assert.AreEqual("ca-app-pub-9242941777849545/8401952667", mgr.ResolveRawPlacementProdId("interstitial_lobby_play_online", "NATIVE", useIos: false), "Android Native unit must remain intact after ApplyRemotePolicy.");

                var inflightField = typeof(Emperor.Core.AdMobManager).GetField("_isInterstitialInFlight", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var bonusCbField = typeof(Emperor.Core.AdMobManager).GetField("_pendingBonusInterstitialCallback", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var bonusPlField = typeof(Emperor.Core.AdMobManager).GetField("_pendingBonusInterstitialPlacementId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(inflightField);
                Assert.IsNotNull(bonusCbField);
                Assert.IsNotNull(bonusPlField);

                // While interstitial is in flight, ShowNativeAdOverlayThen MUST return false cleanly (not true without callback!)
                inflightField.SetValue(mgr, true);
                bool nativeWhileBusy = mgr.ShowNativeAdOverlayThen("interstitial_lobby_play_online", () => { }, countdownSec: 3);
                Assert.IsFalse(nativeWhileBusy, "ShowNativeAdOverlayThen must return false when another ad is busy so callers reset their tap lock.");
                Assert.AreEqual("ALREADY_BUSY", mgr.LastNativeOverlaySkipReason);

                // Failed bonus interstitial ("0") must return earned=false and preserve dailyCap=1
                bool? bonusResult = null;
                bonusPlField.SetValue(mgr, "interstitial_bonus_daily_2x");
                bonusCbField.SetValue(mgr, (System.Action<bool>)(ok => bonusResult = ok));
                mgr.OnNativeInterstitialClosed("0");
                Assert.AreEqual(false, bonusResult, "Failed interstitial show (\"0\") must NOT award bonus.");
                Assert.AreEqual("SHOW_FAILED", mgr.LastInterstitialSkipReason);
                Assert.IsTrue(mgr.IsPlacementEnabled("interstitial_bonus_daily_2x"), "Failed bonus show must NOT burn dailyCap=1.");

                // Successful bonus interstitial ("1") awards bonus and consumes dailyCap=1
                inflightField.SetValue(mgr, true);
                bonusResult = null;
                bonusPlField.SetValue(mgr, "interstitial_bonus_daily_2x");
                bonusCbField.SetValue(mgr, (System.Action<bool>)(ok => bonusResult = ok));
                mgr.OnNativeInterstitialClosed("1");
                Assert.AreEqual(true, bonusResult, "Dismissed shown interstitial (\"1\") must award bonus.");
                Assert.IsFalse(mgr.IsPlacementEnabled("interstitial_bonus_daily_2x"), "Awarded bonus must consume dailyCap=1.");

                // Atomic ApplyScreenBannerState toggles Lobby bottom <-> Play top cleanly
                mgr.ApplyScreenBannerState(isGameplay: true, atTop: true, allowTopInGameplay: true, modalOpen: false);
                Assert.IsTrue(mgr.IsGameplayActive && mgr.BannerAtTop && mgr.AllowTopBannerInGameplay && mgr.IsLobbyBannerVisible);
                mgr.ApplyScreenBannerState(isGameplay: false, atTop: false, allowTopInGameplay: false, modalOpen: false);
                Assert.IsTrue(!mgr.IsGameplayActive && !mgr.BannerAtTop && mgr.IsLobbyBannerVisible);

                // Master kill switch disables banner immediately
                mgr.SetMasterAdsEnabled(false);
                Assert.IsFalse(mgr.IsLobbyBannerVisible);

                // 7. Ad-Free PLAY ONLINE + Strict Native Advanced ONLY (ZERO Interstitial fallback) on PLAY VS COMPUTER / PASS & PLAY / PRIVATE TABLE!
                Assert.IsFalse(appSrc.Contains("\"interstitial_lobby_play_online\""),
                    "PLAY ONLINE hero button must be 100% ad-free and navigate directly to World Club Tour.");
                Assert.IsTrue(appSrc.Contains("ShowStrictNativeAdThen("),
                    "PLAY VS COMPUTER, PASS & PLAY, and PRIVATE TABLE must use ShowStrictNativeAdThen so iOS & Android NEVER substitute an Interstitial for a Native Ad.");
                mgr.SetMasterAdsEnabled(true);
                var impressions = new List<string>();
                mgr.OnAdTelemetryEvent += (ev, fmt) => { if (ev == "AD_IMPRESSION") impressions.Add(fmt); };
                var simNativeUnavailField = typeof(Emperor.Core.AdMobManager).GetField("_editorSimulateNativeUnavailable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var interPreloadField = typeof(Emperor.Core.AdMobManager).GetField("_isInterstitialPreloaded", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var lastInterField = typeof(Emperor.Core.AdMobManager).GetField("_lastInterstitialShownAt", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(simNativeUnavailField);
                Assert.IsNotNull(interPreloadField);
                Assert.IsNotNull(lastInterField);
                lastInterField.SetValue(mgr, -9999f);

                // Path A: Native ready -> shows Native Advanced ONLY (3-2-1 -> X)
                simNativeUnavailField.SetValue(mgr, false);
                interPreloadField.SetValue(mgr, true);
                int proceeded = 0;
                mgr.ShowStrictNativeAdThen("interstitial_lobby_play_computer", () => proceeded++, countdownSec: 3);
                Assert.AreEqual(1, proceeded);
                Assert.AreEqual(1, impressions.Count);
                Assert.AreEqual("native_advanced:interstitial_lobby_play_computer", impressions[0]);

                // Path B: Native No Fill EVEN WITH Interstitial preloaded -> proceeds cleanly with ZERO Interstitial fallback!
                simNativeUnavailField.SetValue(mgr, true);
                interPreloadField.SetValue(mgr, true);
                mgr.ShowStrictNativeAdThen("interstitial_lobby_play_offline", () => proceeded++, countdownSec: 3);
                Assert.AreEqual(2, proceeded);
                Assert.AreEqual("NATIVE_NO_FILL_NO_INTERSTITIAL_FALLBACK", mgr.LastNativeOverlaySkipReason);
                Assert.AreEqual(1, impressions.Count, "Strict Native mode must NEVER fall back to an Interstitial when Native has No Fill.");

                // Path C: Both Native and Interstitial unavailable -> never stalls navigation
                simNativeUnavailField.SetValue(mgr, true);
                interPreloadField.SetValue(mgr, false);
                mgr.ShowStrictNativeAdThen("interstitial_lobby_private_table", () => proceeded++, countdownSec: 3);
                Assert.AreEqual(3, proceeded);
                Assert.AreEqual(1, impressions.Count);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AuthDeadlock_UnauthenticatedOAuthRecovery_PersistsRefreshTokenAndReconnectsWs()
        {
            // 1. Pure behavioral routing helpers: unauthenticated state (e.g. after 403 ACCOUNT_REQUIRES_OAUTH)
            //    MUST route to unauthenticated /v1/auth/oauth/signin instead of deadlocking!
            Assert.IsTrue(CarromClashApp.ShouldUseUnauthenticatedOAuthSignIn(isOnlineAuthenticated: false),
                "Unauthenticated clients must use /v1/auth/oauth/signin rather than looping on guest auth.");
            Assert.IsFalse(CarromClashApp.ShouldUseUnauthenticatedOAuthSignIn(isOnlineAuthenticated: true),
                "Authenticated guest sessions must continue using /v1/auth/oauth/link.");

            // 2. WebSocket reconnect decision after OAuth sign-in / account merge
            Assert.IsTrue(CarromClashApp.ShouldReconnectWebSocketAfterSocialAuth("", "user-gmail-1", wsConnected: false, wsConnecting: false),
                "Signing in from an unauthenticated state must immediately connect WebSocket.");
            Assert.IsTrue(CarromClashApp.ShouldReconnectWebSocketAfterSocialAuth("guest-a", "user-gmail-1", wsConnected: true, wsConnecting: false),
                "Merging into a different cloud userId must force-reconnect WebSocket with the new JWT.");
            Assert.IsFalse(CarromClashApp.ShouldReconnectWebSocketAfterSocialAuth("user-gmail-1", "user-gmail-1", wsConnected: true, wsConnecting: false),
                "Linking onto the same already-connected userId does not need a redundant disconnect.");

            // 3. Source-level invariants preventing recurrence of the Catch-22 deadlock & refreshToken drop
            string appPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            string awsPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts", "CarromAwsClient.cs"));
            string appSrc = File.ReadAllText(appPath);
            string awsSrc = File.ReadAllText(awsPath);

            Assert.IsTrue(awsSrc.Contains("/v1/auth/oauth/signin"),
                "CarromAwsClient must expose SignInWithSocialProvider -> POST /v1/auth/oauth/signin.");
            Assert.IsTrue(awsSrc.Contains("public string pollSecret;"),
                "CarromOAuthTicketDto must capture PoP pollSecret for unauthenticated browser OAuth completion.");
            Assert.IsTrue(awsSrc.Contains("OnTokensRefreshed?.Invoke(AccessToken, RefreshToken, dto.player);"),
                "LinkSocialProvider and SignInWithSocialProvider must notify token listeners so refreshToken is persisted.");
            Assert.IsTrue(appSrc.Contains("_aws.SignInWithSocialProvider(\"google\", idToken"),
                "OnNativeGoogleIdToken must support unauthenticated OAuth recovery sign-in.");
            Assert.IsTrue(appSrc.Contains("_aws.SignInWithSocialProvider(\"apple\", idToken"),
                "OnNativeAppleSignInToken must support unauthenticated OAuth recovery sign-in.");
            Assert.IsTrue(appSrc.Contains("FinalizeVerifiedSocialLink(\"google\", res?.player, res?.accessToken, res?.refreshToken)"),
                "Native Google sign-in must pass BOTH accessToken and refreshToken into FinalizeVerifiedSocialLink.");
            Assert.IsTrue(appSrc.Contains("FinalizeVerifiedSocialLink(\"apple\", res?.player, res?.accessToken, res?.refreshToken)"),
                "Native Apple sign-in must pass BOTH accessToken and refreshToken into FinalizeVerifiedSocialLink.");
            Assert.IsFalse(appSrc.Contains("if (string.IsNullOrWhiteSpace(idToken) || _aws == null || !_aws.IsOnlineAuthenticated) return;"),
                "OnNativeGoogleIdToken must NEVER drop valid Google ID tokens just because guest auth returned 403.");
            Assert.IsTrue(appSrc.Contains("_isAuthenticatingSilently"),
                "AuthenticateSilently must enforce single-flight guarding to prevent parallel /guest and /refresh races.");
        }

        [Test]
        public void Startup_NeverAutoOpensDailyStreakRewardPopup_ManualPillPreserved()
        {
            string appPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            string appSrc = File.ReadAllText(appPath);

            Assert.IsFalse(appSrc.Contains("MaybeAutoOpenDailyStreakCalendar();"),
                "Startup authentication must NOT auto-pop the 7-Day Club Streak reward modal on launch.");
            Assert.IsTrue(appSrc.Contains("streakBtn.onClick.AddListener(OpenDailyStreakModal);"),
                "Players must still be able to open the 7-Day Club Streak modal manually via the Lobby Streak pill.");

            int methodIdx = appSrc.IndexOf("private void MaybeAutoOpenDailyStreakCalendar()", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(methodIdx, 0);
            int nextMethodIdx = appSrc.IndexOf("private void BuildDailyStreakModal()", methodIdx, System.StringComparison.Ordinal);
            Assert.Greater(nextMethodIdx, methodIdx);
            string methodBody = appSrc.Substring(methodIdx, nextMethodIdx - methodIdx);
            Assert.IsFalse(methodBody.Contains("OpenDailyStreakModal("),
                "MaybeAutoOpenDailyStreakCalendar must never invoke OpenDailyStreakModal automatically.");
        }

        [Test]
        public void ModalButtons_UseStrictNativeAds321_AndMatchCompleteOrClose_UsesInterstitial()
        {
            string appPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            string appSrc = File.ReadAllText(appPath);

            // 1. All 4 free-action modal buttons strictly route to 3-2-1 Native Advanced Ads (ZERO Interstitial fallback)
            Assert.IsTrue(appSrc.Contains("TryShowActionNativeAd(\"interstitial_lucky_wheel_free\")"),
                "Lucky Wheel Free SPIN must use Strict Native Advanced Ad (3-2-1 -> X).");
            Assert.IsTrue(appSrc.Contains("TryShowActionNativeAd(\"interstitial_coin_bucket_collect\")"),
                "Coin Bucket COLLECT must use Strict Native Advanced Ad (3-2-1 -> X).");
            Assert.IsTrue(appSrc.Contains("TryShowActionNativeAd(\"interstitial_daily_streak_claim\")"),
                "Daily Streak CLAIM must use Strict Native Advanced Ad (3-2-1 -> X).");
            Assert.IsTrue(appSrc.Contains("TryShowActionNativeAd(\"interstitial_golden_key_vault\")"),
                "Golden Key Vault OPEN VAULT must use Strict Native Advanced Ad (3-2-1 -> X).");
            Assert.IsFalse(appSrc.Contains("TryShowActionInterstitial("),
                "Action buttons must no longer invoke TryShowActionInterstitial.");

            // 2. Match complete & Match close/exit trigger Interstitial ads
            Assert.IsTrue(appSrc.Contains("RecordCompletedMatchAndShowInterstitialThen(playVictoryCelebration, \"post_match_interstitial\")"),
                "Match complete must trigger post_match_interstitial Interstitial.");
            Assert.IsTrue(appSrc.Contains("_adMob?.ShowInterstitialThen(\"post_match_interstitial\""),
                "Match close/exit must trigger post_match_interstitial Interstitial.");

            // 3. Runtime AdMobManager verification for ShowBonusStrictNativeAdPlacement:
            //    - Native available -> earned=true, Native impression fired, zero Interstitial
            //    - Native unavailable EVEN WITH Interstitial preloaded -> earned=false, ZERO Interstitial fallback, dailyCap preserved
            var go = new GameObject("TestBonusStrictNative");
            try
            {
                var mgr = go.AddComponent<Emperor.Core.AdMobManager>();
                mgr.InitializeConsentAndPreload();
                mgr.ConfigureProductionUnitIds(
                    "ca-app-pub-9242941777849545/5076262810",
                    "ca-app-pub-9242941777849545/3383907196",
                    "ca-app-pub-9242941777849545/9994235932",
                    "ca-app-pub-9242941777849545/7731355475",
                    "ca-app-pub-9242941777849545/8401952667");
                mgr.ApplyRemotePolicy(new Emperor.Core.EssRemoteAdMobPolicyDto
                {
                    enabled = true,
                    placements = new[]
                    {
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "interstitial_bonus_chest_boost", enabled = true, format = "interstitial", dailyCap = 1, cooldownSec = 0 }
                    }
                });
                var impressions = new List<string>();
                mgr.OnAdTelemetryEvent += (ev, fmt) => { if (ev == "AD_IMPRESSION") impressions.Add(fmt); };
                var simNativeUnavailField = typeof(Emperor.Core.AdMobManager).GetField("_editorSimulateNativeUnavailable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var interPreloadField = typeof(Emperor.Core.AdMobManager).GetField("_isInterstitialPreloaded", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(simNativeUnavailField);
                Assert.IsNotNull(interPreloadField);

                // Path A: Native unavailable even with Interstitial preloaded -> earned=false, ZERO interstitial, dailyCap=1 preserved
                simNativeUnavailField.SetValue(mgr, true);
                interPreloadField.SetValue(mgr, true);
                bool? resA = null;
                mgr.ShowBonusStrictNativeAdPlacement("interstitial_bonus_chest_boost", ok => resA = ok, countdownSec: 3);
                Assert.AreEqual(false, resA, "No-Fill Strict Native bonus must return earned=false.");
                Assert.AreEqual(0, impressions.Count, "Strict Native bonus must NEVER fall back to Interstitial.");
                Assert.IsTrue(mgr.IsPlacementEnabled("interstitial_bonus_chest_boost"), "Failed Native bonus must preserve dailyCap=1.");

                // Path B: Native ready -> earned=true, Native impression recorded, dailyCap=1 consumed
                simNativeUnavailField.SetValue(mgr, false);
                bool? resB = null;
                mgr.ShowBonusStrictNativeAdPlacement("interstitial_bonus_chest_boost", ok => resB = ok, countdownSec: 3);
                Assert.AreEqual(true, resB, "Completed Strict Native bonus must return earned=true.");
                Assert.AreEqual(1, impressions.Count);
                Assert.AreEqual("native_advanced:interstitial_bonus_chest_boost", impressions[0]);
                Assert.IsFalse(mgr.IsPlacementEnabled("interstitial_bonus_chest_boost"), "Awarded Native bonus must consume dailyCap=1.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void BonusButtons_UseRewardedAds_WithExactBackendSsvCustomData()
        {
            string appPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            string appSrc = File.ReadAllText(appPath);

            // 1. All 6 bonus buttons (all 2X boosts, Extra Spin, Bonus Kit Box, Armory Trial) strictly route through ShowRewardedPlacement with _save?.userId + backend-matching SSV customData
            Assert.IsTrue(appSrc.Contains("ShowRewardedPlacement(\"rewarded_daily_spin\", _save?.userId, earned =>") && appSrc.Contains("}, \"lucky_spin\");"),
                "Lucky Wheel EXTRA SPIN (AD) must use Rewarded Ad placement rewarded_daily_spin with SSV customData 'lucky_spin'.");
            Assert.IsTrue(appSrc.Contains("ShowRewardedPlacement(\"rewarded_bucket_2x\", _save?.userId, earned =>") && appSrc.Contains("}, \"coin_bucket_2x\");"),
                "Coin Bucket 2X COLLECT must use Rewarded Ad placement rewarded_bucket_2x with SSV customData 'coin_bucket_2x'.");
            Assert.IsTrue(appSrc.Contains("ShowRewardedPlacement(\"rewarded_daily_2x\", _save?.userId, earned =>") && appSrc.Contains("}, \"daily_2x\");"),
                "Daily Streak 2X CLAIM must use Rewarded Ad placement rewarded_daily_2x with SSV customData 'daily_2x'.");
            Assert.IsTrue(appSrc.Contains("ShowRewardedPlacement(\"rewarded_armory_trial\", _save?.userId, earned =>") && appSrc.Contains("}, \"armory_trial\");"),
                "Armory 24H FREE TRIAL must use Rewarded Ad placement rewarded_armory_trial with SSV customData 'armory_trial'.");
            Assert.IsTrue(appSrc.Contains("ShowRewardedPlacement(\"rewarded_chest_boost\", _save?.userId, earned =>") && appSrc.Contains("}, \"chest_boost\");"),
                "Bonus Kit Box WATCH AD must use Rewarded Ad placement rewarded_chest_boost with SSV customData 'chest_boost'.");
            Assert.IsTrue(appSrc.Contains("ShowRewardedPlacement(\"rewarded_double_coins\", _save?.userId, earned =>") && appSrc.Contains("isWinDouble ? \"match_2x\" : \"match_consolation\");"),
                "Victory 2X Coins / Loss Rebate must use Rewarded Ad placement rewarded_double_coins with SSV customData 'match_2x' / 'match_consolation'.");

            Assert.IsFalse(appSrc.Contains("ShowBonusInterstitialPlacement(\"interstitial_bonus_daily_spin\""),
                "Lucky Wheel EXTRA SPIN must no longer use Short Interstitial.");
            Assert.IsFalse(appSrc.Contains("ShowBonusInterstitialPlacement(\"interstitial_bonus_bucket_2x\""),
                "Coin Bucket 2X COLLECT must no longer use Short Interstitial.");
            Assert.IsFalse(appSrc.Contains("ShowBonusInterstitialPlacement(\"interstitial_bonus_daily_2x\""),
                "Daily Streak 2X CLAIM must no longer use Short Interstitial.");
            Assert.IsFalse(appSrc.Contains("ShowBonusInterstitialPlacement(\"interstitial_bonus_armory_trial\""),
                "Armory 24H FREE TRIAL must no longer use Short Interstitial.");
            Assert.IsFalse(appSrc.Contains("ShowBonusStrictNativeAdPlacement(\"interstitial_bonus_chest_boost\""),
                "Bonus Kit Box must use Rewarded Ad, not Native Ad.");
            Assert.IsFalse(appSrc.Contains("ShowBonusInterstitialPlacement(\"interstitial_bonus_double_coins\""),
                "Victory 2X Coins must use Rewarded Ad, not Short Interstitial.");

            // 2. Runtime AdMobManager verification across all 6 rewarded placements & daily caps
            var go = new GameObject("TestSixRewardedButtons");
            try
            {
                var mgr = go.AddComponent<Emperor.Core.AdMobManager>();
                mgr.InitializeConsentAndPreload();
                mgr.ApplyRemotePolicy(new Emperor.Core.EssRemoteAdMobPolicyDto
                {
                    enabled = true,
                    placements = new[]
                    {
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "rewarded_daily_spin", enabled = true, format = "rewarded", dailyCap = 2, cooldownSec = 0 },
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "rewarded_bucket_2x", enabled = true, format = "rewarded", dailyCap = 1, cooldownSec = 0 },
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "rewarded_daily_2x", enabled = true, format = "rewarded", dailyCap = 1, cooldownSec = 0 },
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "rewarded_armory_trial", enabled = true, format = "rewarded", dailyCap = 1, cooldownSec = 0 },
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "rewarded_chest_boost", enabled = true, format = "rewarded", dailyCap = 1, cooldownSec = 0 },
                        new Emperor.Core.EssRemoteAdPlacementDto { id = "rewarded_double_coins", enabled = true, format = "rewarded", dailyCap = 2, cooldownSec = 0 }
                    }
                });

                var completed = new List<string>();
                mgr.OnAdTelemetryEvent += (ev, detail) => { if (ev == "AD_REWARDED_COMPLETE") completed.Add(detail); };

                bool spin1 = false, spin2 = false, spin3 = true;
                mgr.ShowRewardedPlacement("rewarded_daily_spin", "usr_1", ok => spin1 = ok, "lucky_spin");
                mgr.ShowRewardedPlacement("rewarded_daily_spin", "usr_1", ok => spin2 = ok, "lucky_spin");
                mgr.ShowRewardedPlacement("rewarded_daily_spin", "usr_1", ok => spin3 = ok, "lucky_spin");
                Assert.IsTrue(spin1 && spin2, "First 2 rewarded_daily_spin watches must succeed.");
                Assert.IsFalse(spin3, "3rd rewarded_daily_spin must be blocked by dailyCap=2.");

                bool bucket = false, daily = false, trial = false, chest = false, chest2 = true, win2x = false, rebate = false;
                mgr.ShowRewardedPlacement("rewarded_bucket_2x", "usr_1", ok => bucket = ok, "coin_bucket_2x");
                mgr.ShowRewardedPlacement("rewarded_daily_2x", "usr_1", ok => daily = ok, "daily_2x");
                mgr.ShowRewardedPlacement("rewarded_armory_trial", "usr_1", ok => trial = ok, "armory_trial");
                mgr.ShowRewardedPlacement("rewarded_chest_boost", "usr_1", ok => chest = ok, "chest_boost");
                mgr.ShowRewardedPlacement("rewarded_chest_boost", "usr_1", ok => chest2 = ok, "chest_boost");
                mgr.ShowRewardedPlacement("rewarded_double_coins", "usr_1", ok => win2x = ok, "match_2x");
                mgr.ShowRewardedPlacement("rewarded_double_coins", "usr_1", ok => rebate = ok, "match_consolation");
                Assert.IsTrue(bucket && daily && trial && chest && win2x && rebate, "All 6 Rewarded placements must complete cleanly.");
                Assert.IsFalse(chest2, "2nd rewarded_chest_boost must be blocked by dailyCap=1.");
                Assert.AreEqual(8, completed.Count, "Expected 8 AD_REWARDED_COMPLETE telemetry events.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void FirstLaunchRegisterPrompt_ShowsAgainAfterX_NeverAfterRegisterOrContinueAsGuest()
        {
            var fresh = CarromSaveStore.CreateFresh();
            Assert.IsTrue(CarromClashApp.ShouldShowFirstLaunchRegisterPrompt(fresh, prefAlreadySeen: false, isQaRun: false, forceUpdateActive: false),
                "Brand-new first install must show the Club Register prompt.");

            // If user tapped X on launch #1 (even if they played a match), it must still show again on next app open until they register or tap Continue as Guest
            var dismissedViaXAndPlayed = CarromSaveStore.CreateFresh();
            dismissedViaXAndPlayed.totalMatches = 2;
            Assert.IsTrue(CarromClashApp.ShouldShowFirstLaunchRegisterPrompt(dismissedViaXAndPlayed, prefAlreadySeen: false, isQaRun: false, forceUpdateActive: false),
                "Unregistered user who only tapped X must see the register prompt again on next app launch.");

            // Never show a 2nd time once Continue as Guest / Registered marks it seen (via either PlayerPrefs or save flag)
            Assert.IsFalse(CarromClashApp.ShouldShowFirstLaunchRegisterPrompt(fresh, prefAlreadySeen: true, isQaRun: false, forceUpdateActive: false),
                "Must NEVER show again once PlayerPrefs seen/guest-accepted flag is set.");
            var guestAcceptedSave = CarromSaveStore.CreateFresh();
            guestAcceptedSave.hasSeenFirstLaunchRegisterPrompt = true;
            Assert.IsFalse(CarromClashApp.ShouldShowFirstLaunchRegisterPrompt(guestAcceptedSave, prefAlreadySeen: false, isQaRun: false, forceUpdateActive: false),
                "Must NEVER show again once save.hasSeenFirstLaunchRegisterPrompt is true.");

            // Never show if user already registered (linkedProviders / non-guest provider / bonus claimed)
            var linkedGoogle = CarromSaveStore.CreateFresh();
            linkedGoogle.linkedProviders.Add("google");
            Assert.IsFalse(CarromClashApp.ShouldShowFirstLaunchRegisterPrompt(linkedGoogle, prefAlreadySeen: false, isQaRun: false, forceUpdateActive: false),
                "Already-registered Google user must NEVER see register prompt again.");

            var linkedApple = CarromSaveStore.CreateFresh();
            linkedApple.provider = "apple";
            Assert.IsFalse(CarromClashApp.ShouldShowFirstLaunchRegisterPrompt(linkedApple, prefAlreadySeen: false, isQaRun: false, forceUpdateActive: false),
                "Already-registered Apple user must NEVER see register prompt again.");

            Assert.IsFalse(CarromClashApp.ShouldShowFirstLaunchRegisterPrompt(fresh, prefAlreadySeen: false, isQaRun: true, forceUpdateActive: false),
                "QA capture mode must suppress register modal.");
            Assert.IsFalse(CarromClashApp.ShouldShowFirstLaunchRegisterPrompt(fresh, prefAlreadySeen: false, isQaRun: false, forceUpdateActive: true),
                "Force Update blocking modal must suppress register modal.");

            // Verify X closes WITHOUT marking seen, while CloseSocialBtn (CONTINUE AS GUEST) marks seen!
            string appPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            string appSrc = File.ReadAllText(appPath);
            Assert.IsTrue(appSrc.Contains("CONTINUE AS GUEST"), "Register prompt must provide a clear CONTINUE AS GUEST option.");
            Assert.IsTrue(appSrc.Contains("CreateModalCloseButton(\"CloseSocialXBtn\", card.transform, () => SetModalVisible(_socialConnectModal, false));"),
                "Tapping X must close the modal without permanently suppressing next-launch prompt.");
            Assert.IsTrue(appSrc.Contains("CreateTactileButton(\"CloseSocialBtn\"") && appSrc.Contains("MarkFirstLaunchRegisterPromptSeen(); SetModalVisible(_socialConnectModal, false);"),
                "Tapping CONTINUE AS GUEST must mark prompt done so it does not show on future launches.");
            Assert.IsTrue(appSrc.Contains("StartCoroutine(FirstLaunchRegisterPromptRoutine())"), "Start() must schedule first-launch register prompt outside QA mode.");
        }

        [Test]
        public void LastCoinPlusStrikerFoul_WaitsForPocketDrop_ReturnsCoinAndPassesTurn_AcrossAllModesAndTrickShots()
        {
            // Helper: striker at South right corner (285k, -345k) fires straight through a single White coin
            // placed right in front of Top-Right pocket (456k, 456k) -> coin drops FIRST, heavier striker follows in (FOUL!).
            ShotCommand followInShot = new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 1_000_000L,
                AimDirXMicro = 171_000L,
                AimDirYMicro = 801_000L,
                PowerMicro = 780_000L
            };

            // 1. TRICK SHOTS (Level 1: 1 White coin, MaxShots=2)
            //    Shot 1: Last coin + striker foul -> NO WIN, 1 coin returned to center (0,0), shots=1 < 2 -> stays alive!
            var ts = CarromEngine.CreateTrickShotMatch(CarromTrickShotCatalog.GetById(1));
            ts.Pieces[0].X = 410_000L;
            ts.Pieces[0].Y = 240_000L;
            ShotOutcome tsOut1 = CarromEngine.ExecuteShot(ts, followInShot);
            Assert.IsTrue(tsOut1.Accepted);
            Assert.IsTrue(tsOut1.PocketEvents.Exists(e => e.Kind == PieceKind.White), "Last coin must pocket during Trick Shot.");
            Assert.IsTrue(tsOut1.StrikerFouled, "Striker must follow into pocket and foul.");
            Assert.AreEqual(1, tsOut1.PenaltyPiecesReturned, "Foul must return 1 coin back to board center.");
            Assert.IsFalse(ts.IsFinished, "Trick Shot Shot 1 foul must NEVER falsely mark the puzzle won.");
            Assert.IsFalse(ts.Pieces[0].Pocketed, "Returned last coin must be unpocketed on the board.");
            Assert.AreEqual(0L, ts.Pieces[0].X, "Returned last coin must be placed at board center X.");
            Assert.AreEqual(0L, ts.Pieces[0].Y, "Returned last coin must be placed at board center Y.");

            //    Shot 2 (last allowed shot): Last coin + striker foul -> coin returned, out of shots -> LOSS (WinnerTeam=2), NEVER win!
            ts.Pieces[0].X = 410_000L;
            ts.Pieces[0].Y = 240_000L;
            ShotOutcome tsOut2 = CarromEngine.ExecuteShot(ts, followInShot);
            Assert.IsTrue(tsOut2.StrikerFouled);
            Assert.AreEqual(1, tsOut2.PenaltyPiecesReturned);
            Assert.IsTrue(ts.IsFinished);
            Assert.AreEqual(2, ts.WinnerTeam, "Final Trick Shot with last-coin + striker foul must fail (WinnerTeam=2), NEVER win!");

            //    Queen Trick Shot (Level 9: Queen + 1 White): pocketing last White BEFORE Queen returns 1 cover coin so puzzle stays winnable!
            var tsQ = CarromEngine.CreateTrickShotMatch(CarromTrickShotCatalog.GetById(9));
            var tsQWhite = tsQ.Pieces.Find(p => p.Kind == PieceKind.White);
            var tsQRed = tsQ.Pieces.Find(p => p.Kind == PieceKind.Queen);
            tsQRed.X = -350_000L; tsQRed.Y = 250_000L;
            tsQWhite.X = 410_000L; tsQWhite.Y = 240_000L;
            ShotOutcome tsQOut = CarromEngine.ExecuteShot(tsQ, new ShotCommand
            {
                Seat = 0, StrikerSlideMicro = 1_000_000L, AimDirXMicro = 171_000L, AimDirYMicro = 801_000L, PowerMicro = 360_000L
            });
            Assert.IsFalse(tsQOut.StrikerFouled);
            Assert.IsFalse(tsQ.IsFinished);
            Assert.IsFalse(tsQWhite.Pocketed, "Queen Trick Shot must return last White coin when Queen is still OnBoard.");

            // 2. CLASSIC QUEEN 1v1, DISC POOL 1v1, FREESTYLE 1v1:
            //    Last coin + striker foul -> NO win, 1 coin returned to center, ExtraTurnAwarded=false, turn passes to opponent (Seat 1)!
            CarromMode[] pvpModes = { CarromMode.ClassicQueen, CarromMode.DiscPool, CarromMode.Freestyle };
            for (int m = 0; m < pvpModes.Length; m++)
            {
                var st = CarromEngine.CreateStandardMatch(pvpModes[m], 2);
                for (int i = 0; i < st.Pieces.Count; i++)
                {
                    PieceState p = st.Pieces[i];
                    if (p.Kind == PieceKind.Striker) continue;
                    if (p.Id == 1) { p.Pocketed = false; p.X = 410_000L; p.Y = 240_000L; } // Seat 0's final White coin
                    else if (p.Id == 2) { p.Pocketed = false; p.X = -320_000L; p.Y = -200_000L; } // Opponent Black still on board
                    else { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
                }
                if (pvpModes[m] == CarromMode.ClassicQueen) st.QueenState = QueenState.CoveredTeam0;
                st.ActiveSeat = 0;
                if (pvpModes[m] == CarromMode.Freestyle) st.Team0Score = 100;

                ShotOutcome pvpOut = CarromEngine.ExecuteShot(st, followInShot);
                Assert.IsTrue(pvpOut.Accepted, $"{pvpModes[m]}: shot must be accepted.");
                Assert.IsTrue(pvpOut.PocketEvents.Exists(e => e.Kind == PieceKind.White), $"{pvpModes[m]}: last White coin must drop.");
                Assert.IsTrue(pvpOut.StrikerFouled, $"{pvpModes[m]}: striker must follow in and foul.");
                Assert.AreEqual(1, pvpOut.PenaltyPiecesReturned, $"{pvpModes[m]}: foul must return 1 coin.");
                Assert.IsFalse(pvpOut.ExtraTurnAwarded, $"{pvpModes[m]}: foul must NEVER grant extra turn.");
                Assert.IsFalse(st.IsFinished, $"{pvpModes[m]}: last-coin + striker foul must NEVER award a win.");
                Assert.AreEqual(1, st.ActiveSeat, $"{pvpModes[m]}: turn must immediately pass to opponent (Seat 1).");
                if (pvpModes[m] == CarromMode.Freestyle)
                {
                    Assert.AreEqual(90, st.Team0Score, "Freestyle striker foul must deduct 10 points.");
                }
            }

            // 3. Tabletop3D MUST wait for all active 280ms pocket drops AND foul settle beat before finalizing rules!
            Assert.IsTrue(CarromTabletop3D.ShouldWaitBeforeFinalizingShot(activePocketDropCount: 2, postDropSettleRemainingSec: 0f));
            Assert.IsTrue(CarromTabletop3D.ShouldWaitBeforeFinalizingShot(activePocketDropCount: 1, postDropSettleRemainingSec: 0f));
            Assert.IsTrue(CarromTabletop3D.ShouldWaitBeforeFinalizingShot(activePocketDropCount: 0, postDropSettleRemainingSec: 0.15f));
            Assert.IsFalse(CarromTabletop3D.ShouldWaitBeforeFinalizingShot(activePocketDropCount: 0, postDropSettleRemainingSec: 0f));

            // 4. CarromClashApp TrickShot guards: _isPassAndPlay reset + foul transition banner on last-shot foul
            string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            int tsStart = appSrc.IndexOf("private void StartTrickShotLevel(int levelId)", System.StringComparison.Ordinal);
            int tsEnd = appSrc.IndexOf("private void StartGameplayView(", tsStart, System.StringComparison.Ordinal);
            string tsBody = appSrc.Substring(tsStart, tsEnd - tsStart);
            Assert.IsTrue(tsBody.Contains("_isPassAndPlay = false;"), "StartTrickShotLevel must reset _isPassAndPlay=false.");
            Assert.IsTrue(appSrc.Contains("LAST COIN RETURNED TO CENTER · OUT OF SHOTS"), "Trick Shot final-shot foul must show crimson STRIKER FOUL hold before podium.");
        }

        [Test]
        public void MaintenanceMode_AndPushTokenSync_AreWiredEndToEnd()
        {
            Assert.IsTrue(CarromClashApp.ShouldShowMaintenanceOverlay(true), "maintenanceMode=true must show Maintenance overlay.");
            Assert.IsFalse(CarromClashApp.ShouldShowMaintenanceOverlay(false), "maintenanceMode=false must hide Maintenance overlay.");

            string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs"));
            Assert.IsTrue(appSrc.Contains("BuildMaintenanceModal()"), "CarromClashApp must build _maintenanceModal.");
            Assert.IsTrue(appSrc.Contains("type == \"MAINTENANCE_MODE\""), "CarromClashApp must react to live WS MAINTENANCE_MODE broadcasts.");
            Assert.IsTrue(appSrc.Contains("ApplyLobbyAnnouncementBanner(dto.lobbyAnnouncementBanner)"), "CarromClashApp must render Lobby Announcement Banner from /v1/config/version.");

            string awsSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "CarromAwsClient.cs"));
            Assert.IsTrue(awsSrc.Contains("/v1/push/register"), "CarromAwsClient must sync push device tokens to /v1/push/register.");
        }
    }
}
