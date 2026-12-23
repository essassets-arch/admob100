using System;
using System.IO;
using ESS.MultiGameNotifications.Core;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Emperor.BlockGridZen.Tests
{
    public class BlockGridEngineTests
    {
        [Test]
        public void NineByNineMode_ClearsCompleted3x3Subgrid_AndAwardsComboScore()
        {
            var engine = new BlockGridEngine(9, sagaTargetScore: 500);
            var bar3 = BlockGridEngine.PieceLibrary[2]; // 1x3 horizontal

            engine.PlacePiece(bar3, 0, 0);
            engine.PlacePiece(bar3, 1, 0);
            var res = engine.PlacePiece(bar3, 2, 0);

            Assert.IsTrue(res.Placed);
            Assert.AreEqual(1, res.SubgridsCleared);
            Assert.AreEqual(1, res.ComboStreak);
            Assert.AreEqual(0, engine.GetCell(0, 0));
            Assert.Greater(engine.Score, 70);
        }

        [Test]
        public void DeterministicSameSeedTray_ProducesIdenticalPiecesForBothPlayers()
        {
            int[] p1Tray0 = BlockGridEngine.GenerateDeterministicTray("zen-seed-beta-1050", 0);
            int[] p2Tray0 = BlockGridEngine.GenerateDeterministicTray("zen-seed-beta-1050", 0);
            int[] tray1 = BlockGridEngine.GenerateDeterministicTray("zen-seed-beta-1050", 1);

            CollectionAssert.AreEqual(p1Tray0, p2Tray0);
            Assert.AreEqual(3, p1Tray0.Length);
            Assert.AreEqual(3, tray1.Length);
            foreach (int idx in p1Tray0)
            {
                Assert.GreaterOrEqual(idx, 0);
                Assert.Less(idx, BlockGridEngine.PieceLibrary.Length);
            }
        }

        [Test]
        public void CrackedStoneInjection_ClearsWithLineAndAwardsBonus()
        {
            var engine = new BlockGridEngine(9, sagaTargetScore: 0);
            var injected = engine.InjectCrackedStones(2, "seed-atk-1");
            Assert.AreEqual(2, injected.Count);
            Assert.AreEqual(BlockGridEngine.CellCrackedStone, engine.GetCell(injected[0].Row, injected[0].Col));

            var dot = BlockGridEngine.PieceLibrary[0];
            PlacementOutcome last = default;
            for (int c = 0; c < 9; c++)
            {
                if (engine.GetCell(injected[0].Row, c) == BlockGridEngine.CellEmpty)
                {
                    last = engine.PlacePiece(dot, injected[0].Row, c);
                    if (last.LinesCleared > 0) break;
                }
            }

            Assert.IsTrue(last.Placed);
            Assert.GreaterOrEqual(last.LinesCleared, 1);
            Assert.GreaterOrEqual(last.CrackedStonesCleared, 1);
            Assert.AreEqual(BlockGridEngine.CellEmpty, engine.GetCell(injected[0].Row, injected[0].Col));
        }

        [Test]
        public void TwoUnitClear_TriggersCrackedStoneAttack_AndEncodes81BitMiniGrid()
        {
            var engine = new BlockGridEngine(9, sagaTargetScore: 0);
            var dot = BlockGridEngine.PieceLibrary[0];

            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                    if (!(r == 0 && c == 2))
                        engine.PlacePiece(dot, r, c);

            for (int c = 3; c < 9; c++)
                engine.PlacePiece(dot, 0, c);

            var res = engine.PlacePiece(dot, 0, 2);
            Assert.IsTrue(res.Placed);
            Assert.AreEqual(1, res.LinesCleared);
            Assert.AreEqual(1, res.SubgridsCleared);
            Assert.AreEqual(2, res.TotalClears);
            Assert.AreEqual(1, res.AttackStonesTriggered);

            engine.PlacePiece(BlockGridEngine.PieceLibrary[5], 4, 4);
            string hex = engine.EncodeMiniGridHex();
            Assert.AreEqual(21, hex.Length);
            int[] decoded = BlockGridEngine.DecodeMiniGridHex(hex, 9);
            Assert.AreEqual(1, decoded[4 * 9 + 4]);
            Assert.AreEqual(1, decoded[5 * 9 + 5]);
            Assert.AreEqual(0, decoded[0]);
        }

        [Test]
        public void ReviveCenterBlast_ClearsCenterCells()
        {
            var engine = new BlockGridEngine(9);
            var sq3 = BlockGridEngine.PieceLibrary[10];
            engine.PlacePiece(sq3, 3, 3);
            Assert.AreEqual(0, engine.GetCell(4, 4));

            var sq2 = BlockGridEngine.PieceLibrary[5];
            engine.PlacePiece(sq2, 3, 3);
            int blasted = engine.TriggerCenterReviveBlast();
            Assert.AreEqual(4, blasted);
        }

        [Test]
        public void JourneyCatalog_25Levels5Chapters_AmberGems_AndPowerUpsWork()
        {
            Assert.AreEqual(5, BlockGridEngine.Chapters.Length);
            for (int lv = 1; lv <= 25; lv++)
            {
                var def = BlockGridEngine.GetLevelDef(lv);
                Assert.AreEqual(lv, def.LevelNumber);
                Assert.IsFalse(string.IsNullOrEmpty(def.Title));
                Assert.Greater(def.Star3Score, def.Star2Score);
            }

            // Verify Amber Gem objective level (Chapter 3, Level 11) clears gems cleanly
            var gemDef = BlockGridEngine.GetLevelDef(11);
            Assert.AreEqual(ZenLevelObjectiveType.CollectGems, gemDef.ObjectiveType);
            var engine = new BlockGridEngine(9, gemDef.TargetScore);
            engine.ApplyLevelSetup(gemDef);
            int placedGems = 0;
            for (int r = 0; r < 9; r++)
                for (int c = 0; c < 9; c++)
                    if (engine.GetCell(r, c) == BlockGridEngine.CellAmberGem) placedGems++;
            Assert.GreaterOrEqual(placedGems, gemDef.TargetGems);

            // Verify 3x3 Zen Blast booster clears cells cleanly
            var cleared = engine.ApplyZenBlast3x3(4, 4, out _, out _);
            Assert.IsNotNull(cleared);

            // Verify RotateTrayPieces mutates tray in-place cleanly
            var tray = new[] { BlockGridEngine.PieceLibrary[1], BlockGridEngine.PieceLibrary[2], BlockGridEngine.PieceLibrary[3] };
            bool rotated = BlockGridEngine.RotateTrayPieces(tray);
            Assert.IsTrue(rotated);
            Assert.AreEqual(3, tray.Length);
            Assert.AreEqual(6, ZenThemeCatalog.Themes.Length);
        }

        [Test]
        public void AndroidReleaseV113_ManifestGameActivity_ProductionAdMob_PushNotifications_AndIconsPresent()
        {
            Assert.AreEqual("1.1.3", BlockGridBuildConfig.AndroidVersionName);
            Assert.AreEqual(5, BlockGridBuildConfig.CurrentAndroidVersionCode);
            Assert.AreEqual("block_grid_011", BlockGridBuildConfig.PlatformGameId);
            Assert.IsTrue(BlockGridBuildConfig.AdsEnabledInRelease);
            Assert.AreEqual("ca-app-pub-9661048212416719~8154172127", BlockGridBuildConfig.AndroidAdMobAppId);
            Assert.AreEqual("ca-app-pub-9661048212416719/2750811360", BlockGridBuildConfig.AndroidBannerUnitId);
            Assert.AreEqual("ca-app-pub-9661048212416719/1073225625", BlockGridBuildConfig.AndroidInterstitialUnitId);
            Assert.AreEqual("ca-app-pub-9661048212416719/5447971944", BlockGridBuildConfig.AndroidRewardedUnitId);
            Assert.AreEqual("ca-app-pub-9661048212416719/7962067605", BlockGridBuildConfig.AndroidAppOpenUnitId);
            Assert.AreEqual("800543800", BlockGridBuildConfig.AndroidUnityAdsGameId);
            Assert.AreEqual("BP_Banner_Android", BlockGridBuildConfig.AndroidUnityAdsBannerPlacement);
            Assert.AreEqual("BP_Interstitial_Android", BlockGridBuildConfig.AndroidUnityAdsInterstitialPlacement);
            Assert.AreEqual("BP_Rewarded_Android", BlockGridBuildConfig.AndroidUnityAdsRewardedPlacement);
            Assert.IsFalse(BlockGridBuildConfig.AndroidBannerUnitId.Contains("3940256099942544"));
            Assert.IsFalse(BlockGridBuildConfig.AndroidInterstitialUnitId.Contains("3940256099942544"));
            Assert.IsFalse(BlockGridBuildConfig.AndroidRewardedUnitId.Contains("3940256099942544"));
            Assert.IsFalse(BlockGridBuildConfig.AndroidAppOpenUnitId.Contains("3940256099942544"));

            string mainGradlePath = Path.Combine(Application.dataPath, "Plugins", "Android", "mainTemplate.gradle");
            Assert.IsTrue(File.Exists(mainGradlePath), "mainTemplate.gradle missing");
            string gradle = File.ReadAllText(mainGradlePath);
            Assert.IsTrue(gradle.Contains("com.google.android.gms:play-services-ads:25.5.0"), "AdMob SDK 25.5.0 required");
            Assert.IsTrue(gradle.Contains("com.google.android.ump:user-messaging-platform:3.1.0"), "UMP SDK 3.1.0 required");
            Assert.IsTrue(gradle.Contains("com.unity3d.ads:unity-ads:4.22.0"), "Unity Ads SDK 4.22.0 required for AdMob fallback");
            Assert.IsTrue(gradle.Contains("com.google.ads.mediation:unity:4.22.0.0"), "Google AdMob Unity Mediation Adapter 4.22.0.0 required");
            Assert.IsTrue(gradle.Contains("com.google.android.play:app-update:2.1.0"), "Google Play In-App Updates SDK 2.1.0 required for mandatory updates");
            Assert.IsTrue(gradle.Contains("com.google.firebase:firebase-bom:35.3.0"), "Firebase BoM 35.3.0 required");
            Assert.IsTrue(gradle.Contains("com.google.firebase:firebase-messaging"), "Firebase Messaging required");
            Assert.IsTrue(gradle.Contains("com.google.firebase:firebase-appcheck-playintegrity"), "Play Integrity App Check required");

            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Plugins", "Android", "BlockGridPlayUpdateBridge.java")), "BlockGridPlayUpdateBridge.java required");

            // Ensure zero server-side keys/credentials ever enter BlockGridBuildConfig
            string buildCfgPath = Path.Combine(Application.dataPath, "Scripts", "BlockGridBuildConfig.cs");
            string buildCfgSrc = File.ReadAllText(buildCfgPath);
            Assert.IsFalse(buildCfgSrc.Contains("StatsApiKey", StringComparison.OrdinalIgnoreCase), "Unity Ads Stats API Key must never appear in BlockGridBuildConfig!");
            Assert.IsFalse(buildCfgSrc.Contains("BEGIN PRIVATE KEY", StringComparison.OrdinalIgnoreCase), "Private keys must never appear in BlockGridBuildConfig!");

            string manifestPath = Path.Combine(Application.dataPath, "Plugins", "Android", "AndroidManifest.xml");
            Assert.IsTrue(File.Exists(manifestPath), "AndroidManifest.xml missing");
            string xml = File.ReadAllText(manifestPath);

            Assert.IsTrue(xml.Contains("com.unity3d.player.UnityPlayerGameActivity"));
            Assert.IsTrue(xml.Contains("android:theme=\"@style/BaseUnityGameActivityTheme\""));
            Assert.IsTrue(xml.Contains("android:name=\"android.app.lib_name\""));
            Assert.IsTrue(xml.Contains("android:value=\"game\""));
            Assert.IsTrue(xml.Contains("android:name=\"unityplayer.UnityActivity\""));
            Assert.IsTrue(xml.Contains("android:hardwareAccelerated=\"true\""));
            Assert.IsTrue(xml.Contains("android:usesCleartextTraffic=\"false\""));
            Assert.IsTrue(xml.Contains(BlockGridBuildConfig.AndroidAdMobAppId));
            Assert.IsTrue(xml.Contains("com.google.android.gms.permission.AD_ID"));
            Assert.IsTrue(xml.Contains("android.permission.POST_NOTIFICATIONS"));
            Assert.IsTrue(xml.Contains("firebase_messaging_installation_id_enabled"));
            Assert.IsTrue(xml.Contains("com.google.firebase.messaging.default_notification_channel_id"));
            Assert.IsTrue(xml.Contains("ess_block_grid_alerts"));
            Assert.IsTrue(xml.Contains("com.ess.notifications.ESSFirebaseMessagingService"));
            Assert.IsFalse(xml.Contains("tools:node=\"remove\""), "v1.1.3 with Ads ON must not strip AD_ID or MobileAdsInitProvider!");
            Assert.IsFalse(xml.Contains("ca-app-pub-3940256099942544"), "Google test AdMob App ID found in AndroidManifest!");

            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Art", "AppIcon", "blockgrid_launcher_icon_512.png")));
            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Art", "AppIcon", "blockgrid_adaptive_bg_432.png")));
            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Art", "AppIcon", "blockgrid_adaptive_fg_432.png")));
        }

        [Test]
        public void FirebasePushIntegration_ProductionSettings_AndZeroDevOverrides()
        {
            ESSNotificationSettings settings = Resources.Load<ESSNotificationSettings>("ESSNotificationSettings");
            Assert.IsNotNull(settings, "Assets/Resources/ESSNotificationSettings.asset is missing.");
            Assert.AreEqual("Block Grid Zen", settings.GameDisplayName);
            Assert.AreEqual("com.emperorsmartsolutions.block_grid_zen_offline", settings.ExpectedPackageName);
            Assert.AreEqual("ess-multigame-notifications", settings.ExpectedFirebaseProjectId);
            Assert.AreEqual("1:403886749307:android:84e86a26eebf5b0a96d4de", settings.ExpectedFirebaseAppId);
            Assert.AreEqual("https://push-api.emperorsmartsolutions.com", settings.BackendBaseUrl);
            Assert.AreEqual("ess_block_grid_alerts", settings.DefaultChannelId);
            Assert.AreEqual(ESSPushProviderPreference.NativeAndroidFidBridge, settings.ProviderPreference);
            Assert.AreEqual(ESSPermissionPromptMode.PromptOnceOnFirstInit, settings.PermissionPromptMode);
            Assert.IsTrue(settings.EnableNotifications);
            Assert.IsTrue(settings.EnableBackendRegistration);
            Assert.IsTrue(settings.EnableTelemetryReporting);
            Assert.IsTrue(settings.EnablePlayIntegrityAppCheck);
            Assert.IsFalse(settings.EnableDebugLogging);
            Assert.IsFalse(settings.AllowCleartextHttpInDevBuilds);
            Assert.IsFalse(settings.AllowDebugAppCheckInDevBuilds);

            string resourcesDir = Path.Combine(Application.dataPath, "Resources");
            string[] leakedOverrides = Directory.GetFiles(resourcesDir, "ess_pilot_dev_override*", SearchOption.AllDirectories);
            Assert.AreEqual(0, leakedOverrides.Length, "Ephemeral ess_pilot_dev_override file must never exist in Assets/Resources/!");
        }

        [Test]
        public void StudioAssets_All3DTiles_Icons_AndAudioStemsPresent()
        {
            string[] tiles = { "Tile_Hinoki", "Tile_KyotoJade", "Tile_GoldKintsugi", "Tile_ObsidianGem", "Tile_SakuraPorcelain", "Tile_WalnutBrass", "Tile_CrackedStone" };
            foreach (string t in tiles)
            {
                Assert.IsNotNull(Resources.Load<Texture2D>($"Art/Tiles/{t}"), $"Missing tile texture: {t}");
            }

            Assert.IsNotNull(Resources.Load<Texture2D>("Art/bg_zen_atelier"), "Missing Kyoto atelier studio backdrop!");

            string[] icons =
            {
                "icon_coin_gold", "icon_trophy_arena", "icon_flame_aura", "icon_daily_gift",
                "icon_lucky_spinner", "icon_coin_bucket", "icon_crown_kintsugi",
                "icon_gem_amber", "icon_boost_rotate", "icon_boost_blast", "icon_boost_swap"
            };
            foreach (string ic in icons)
            {
                Assert.IsNotNull(Resources.Load<Texture2D>($"Art/Icons/{ic}"), $"Missing 3D icon texture: {ic}");
            }

            string[] clips =
            {
                "sfx_ui_tap", "sfx_wood_pickup", "sfx_wood_place", "sfx_wood_reject",
                "sfx_clear_1", "sfx_clear_2", "sfx_clear_3", "sfx_combo_chime",
                "sfx_coin_clink", "sfx_victory_zen", "sfx_gameover_soft"
            };
            foreach (string clip in clips)
            {
                Assert.IsNotNull(Resources.Load<AudioClip>($"Audio/{clip}"), $"Missing audio clip: {clip}");
            }
        }

        [Test]
        public void TypographyAndUiHygiene_AsciiTelemetryAndZeroUnicodeEmojis()
        {
            var monoFont = Resources.Load<TMP_FontAsset>("Fonts/JetBrainsMono-Bold SDF");
            Assert.IsNotNull(monoFont, "JetBrainsMono-Bold SDF font missing!");

            string telemetrySample = "0123456789+-x|/,.:SCOREBESTGOAL";
            foreach (char ch in telemetrySample)
            {
                Assert.IsTrue(monoFont.HasCharacter(ch, searchFallbacks: true), $"Missing glyph '{ch}' in JetBrainsMono-Bold SDF");
            }

            string appSourcePath = Path.Combine(Application.dataPath, "Scripts", "BlockGridZenApp.cs");
            Assert.IsTrue(File.Exists(appSourcePath));
            string src = File.ReadAllText(appSourcePath);
            Assert.IsFalse(src.Contains("AES-256"), "Internal security jargon must never appear in consumer UI script");
            Assert.IsFalse(src.Contains("Prisma"), "Internal database jargon must never appear in consumer UI script");
            for (int i = 0; i < src.Length; i++)
            {
                Assert.IsFalse(char.IsHighSurrogate(src[i]), $"Raw Unicode emoji/surrogate found in BlockGridZenApp.cs at offset {i}");
            }
        }

        [Test]
        public void MandatoryUpdateGate_EnforcesNewerPlayOrServerVersion_AndBuildsStoreUrl()
        {
            Assert.IsTrue(BlockGridMandatoryUpdateController.ShouldEnforceMandatoryUpdate(
                playUpdateReported: true, installedVersionCode: 4, playAvailableVersionCode: 5, serverMinVersionFailed: false));
            Assert.IsFalse(BlockGridMandatoryUpdateController.ShouldEnforceMandatoryUpdate(
                playUpdateReported: true, installedVersionCode: 4, playAvailableVersionCode: 4, serverMinVersionFailed: false));
            Assert.IsFalse(BlockGridMandatoryUpdateController.ShouldEnforceMandatoryUpdate(
                playUpdateReported: false, installedVersionCode: 4, playAvailableVersionCode: 0, serverMinVersionFailed: false));
            Assert.IsTrue(BlockGridMandatoryUpdateController.ShouldEnforceMandatoryUpdate(
                playUpdateReported: true, installedVersionCode: 4, playAvailableVersionCode: 0, serverMinVersionFailed: false));
            Assert.IsTrue(BlockGridMandatoryUpdateController.ShouldEnforceMandatoryUpdate(
                playUpdateReported: false, installedVersionCode: 4, playAvailableVersionCode: 0, serverMinVersionFailed: true));

            Assert.AreEqual(
                "https://play.google.com/store/apps/details?id=com.emperorsmartsolutions.block_grid_zen_offline",
                BlockGridMandatoryUpdateController.BuildAndroidStoreFallbackUrl(BlockGridBuildConfig.AndroidPackageId));

            var go = new GameObject("MandatoryUpdateTestGo");
            try
            {
                var ctrl = go.AddComponent<BlockGridMandatoryUpdateController>();
                string raisedLabel = null;
                ctrl.OnMandatoryUpdateRequired += lbl => raisedLabel = lbl;

                ctrl.ApplyNativeCheckJson("{\"updateAvailable\":true,\"availableVersionCode\":5,\"immediateAllowed\":true,\"inProgress\":false}", 4);
                Assert.IsTrue(ctrl.IsMandatoryUpdateRequired);
                Assert.AreEqual(5, ctrl.AvailablePlayVersionCode);
                Assert.IsTrue(ctrl.PlayImmediateUpdateAllowed);
                Assert.AreEqual("Build 5", raisedLabel);

                ctrl.NotifyServerUpdateRequired(6);
                Assert.IsTrue(ctrl.IsMandatoryUpdateRequired);
                Assert.AreEqual("Version 6", raisedLabel);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
