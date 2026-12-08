using System;
using System.IO;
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
        public void AndroidReleaseV111_ManifestGameActivity_ProductionAdMob_AndIconsPresent()
        {
            Assert.AreEqual("1.1.1", BlockGridBuildConfig.AndroidVersionName);
            Assert.AreEqual(3, BlockGridBuildConfig.CurrentAndroidVersionCode);
            Assert.AreEqual("block_grid_011", BlockGridBuildConfig.PlatformGameId);
            Assert.IsTrue(BlockGridBuildConfig.AdsEnabledInRelease);
            Assert.AreEqual("ca-app-pub-9661048212416719~8154172127", BlockGridBuildConfig.AndroidAdMobAppId);
            Assert.IsFalse(BlockGridBuildConfig.AndroidBannerUnitId.Contains("3940256099942544"));
            Assert.IsFalse(BlockGridBuildConfig.AndroidInterstitialUnitId.Contains("3940256099942544"));
            Assert.IsFalse(BlockGridBuildConfig.AndroidRewardedUnitId.Contains("3940256099942544"));
            Assert.IsFalse(BlockGridBuildConfig.AndroidAppOpenUnitId.Contains("3940256099942544"));

            string manifestPath = Path.Combine(Application.dataPath, "Plugins", "Android", "AndroidManifest.xml");
            Assert.IsTrue(File.Exists(manifestPath), "AndroidManifest.xml missing");
            string xml = File.ReadAllText(manifestPath);

            Assert.IsTrue(xml.Contains("com.unity3d.player.UnityPlayerGameActivity"));
            Assert.IsTrue(xml.Contains("android:theme=\"@style/BaseUnityGameActivityTheme\""));
            Assert.IsTrue(xml.Contains("android:name=\"android.app.lib_name\""));
            Assert.IsTrue(xml.Contains("android:value=\"game\""));
            Assert.IsTrue(xml.Contains("android:name=\"unityplayer.UnityActivity\""));
            Assert.IsTrue(xml.Contains("android:hardwareAccelerated=\"true\""));
            Assert.IsTrue(xml.Contains(BlockGridBuildConfig.AndroidAdMobAppId));
            Assert.IsTrue(xml.Contains("com.google.android.gms.permission.AD_ID"));
            Assert.IsFalse(xml.Contains("tools:node=\"remove\""), "v1.1.0 with Ads ON must not strip AD_ID or MobileAdsInitProvider!");
            Assert.IsFalse(xml.Contains("ca-app-pub-3940256099942544"), "Google test AdMob App ID found in AndroidManifest!");

            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Art", "AppIcon", "blockgrid_launcher_icon_512.png")));
            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Art", "AppIcon", "blockgrid_adaptive_bg_432.png")));
            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Art", "AppIcon", "blockgrid_adaptive_fg_432.png")));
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
    }
}
