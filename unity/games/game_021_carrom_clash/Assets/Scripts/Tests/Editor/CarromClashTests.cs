using System.IO;
using Emperor.CarromClash.Core;
using NUnit.Framework;
using UnityEngine;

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
            Assert.IsTrue(xml.Contains("ca-app-pub-9661048212416719~5335114277"),
                "Missing official Carrom Clash AdMob APPLICATION_ID!");
        }

        [Test]
        public void AdMobManager_BalancedMiniclipPolicy_HidesBannerInModalsAndSkipsMatch1Interstitial()
        {
            var go = new GameObject("TestAdMobBalanced");
            try
            {
                var mgr = go.AddComponent<Emperor.Core.AdMobManager>();
                mgr.InitializeConsentAndPreload();
                Assert.GreaterOrEqual(mgr.InterstitialCooldownSec, 180f, "Miniclip standard requires >= 180s interstitial cooldown.");
                Assert.GreaterOrEqual(mgr.PostRewardedSuppressionSec, 120f, "Miniclip standard requires >= 120s post-rewarded suppression.");

                // Lobby visible when idle; strictly hidden in gameplay OR whenever any modal is open!
                Assert.IsTrue(mgr.IsLobbyBannerVisible);
                mgr.SetModalOverlayOpen(true);
                Assert.IsFalse(mgr.IsLobbyBannerVisible, "Banner MUST hide while Lucky Spin / Coin Bucket / Settings modal is open!");
                mgr.SetModalOverlayOpen(false);
                Assert.IsTrue(mgr.IsLobbyBannerVisible);
                mgr.SetGameplayActive(true);
                Assert.IsFalse(mgr.IsLobbyBannerVisible, "Banner MUST NEVER show during active gameplay!");
                mgr.SetGameplayActive(false);

                // Match 1 NEVER shows an interstitial
                Assert.IsFalse(mgr.RecordCompletedMatchAndTryShowInterstitial(), "Match 1 must NEVER fire an interstitial.");
                Assert.AreEqual(1, mgr.CompletedMatchesThisSession);
            }
            finally
            {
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
        public void CarromEngine_ClassicQueenIllegalClear_AwardsOpponentWinner()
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
            Assert.IsTrue(outc.MatchFinished, "Clearing opponent's last coin while Queen is on board must finish match.");
            Assert.AreEqual(1, outc.WinnerTeam, "Team 0 illegally clearing Team 1's last coin while Queen is on board must forfeit to Team 1 (1 - activeTeam).");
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
        public void ReleaseV107_VersionCode8_AndRefreshTokenStrippedFromBackup()
        {
            Assert.AreEqual(8, CarromBuildConfig.CurrentAndroidVersionCode, "v1.0.7 release requires Android versionCode 8.");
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
    }
}
