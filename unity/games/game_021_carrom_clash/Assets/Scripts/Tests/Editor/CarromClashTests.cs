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
    }
}
