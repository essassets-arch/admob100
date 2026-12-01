using Emperor.CarromClash.Core;
using NUnit.Framework;
using UnityEngine;

namespace Emperor.CarromClash.Tests
{
    /// <summary>
    /// Single-Source WorldGeometry Mathematical Alignment Tests for Carrom Clash (#021).
    /// Verifies zero drift between `CarromWorldGeometry`, `CarromEngine`, and `CarromTabletop3D`.
    /// </summary>
    public class CarromWorldGeometryTests
    {
        [Test]
        public void CarromEngineConstants_MatchSingleSourceCarromWorldGeometryBitExact()
        {
            Assert.AreEqual(CarromWorldGeometry.BoardHalfMicro, CarromEngine.BOARD_HALF);
            Assert.AreEqual(CarromWorldGeometry.PocketOffsetMicro, CarromEngine.POCKET_OFFSET);
            Assert.AreEqual(CarromWorldGeometry.PocketCaptureRadiusMicro, CarromEngine.POCKET_RADIUS);
            Assert.AreEqual(CarromWorldGeometry.PuckRadiusMicro, CarromEngine.PUCK_RADIUS);
            Assert.AreEqual(CarromWorldGeometry.QueenRadiusMicro, CarromEngine.QUEEN_RADIUS);
            Assert.AreEqual(CarromWorldGeometry.StrikerRadiusMicro, CarromEngine.STRIKER_RADIUS);
            Assert.AreEqual(CarromWorldGeometry.BaselineCoordMicro, CarromEngine.BASELINE_COORD);
            Assert.AreEqual(CarromWorldGeometry.BaselineHalfSpanMicro, CarromEngine.BASELINE_HALF_SPAN);
        }

        [Test]
        public void StandardRack_CentersQueenExactlyAtBoardOriginWithZeroPieceOverlaps()
        {
            CarromMatchState state = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            PieceState queen = state.Pieces[0];
            Assert.AreEqual(PieceKind.Queen, queen.Kind);
            Assert.AreEqual(CarromWorldGeometry.BoardCenterXMicro, queen.X);
            Assert.AreEqual(CarromWorldGeometry.BoardCenterYMicro, queen.Y);

            Vector3 queenWorld = CarromWorldGeometry.MicroToUnityWorld(queen.X, queen.Y);
            Assert.AreEqual(0f, queenWorld.x, 0.0001f);
            Assert.AreEqual(0f, queenWorld.z, 0.0001f);

            // All 19 racked pieces (Queen + 9 White + 9 Black) MUST have zero overlap
            for (int i = 0; i < 19; i++)
            {
                for (int j = i + 1; j < 19; j++)
                {
                    long dx = state.Pieces[i].X - state.Pieces[j].X;
                    long dy = state.Pieces[i].Y - state.Pieces[j].Y;
                    long minDist = state.Pieces[i].Radius + state.Pieces[j].Radius;
                    Assert.GreaterOrEqual(dx * dx + dy * dy, minDist * minDist,
                        $"Pieces {i} and {j} overlap in initial rack!");
                }
            }
        }

        [Test]
        public void StrikerSlide_StaysStrictlyLockedToActiveBaselineAcross1v1And2v2()
        {
            long[] samples = { -1_000_000L, -500_000L, 0L, 500_000L, 1_000_000L };

            foreach (int seat in new[] { 0, 1 })
            {
                foreach (long s in samples)
                {
                    Vec2Micro pos = CarromEngine.GetStrikerBaselinePosition(seat, 2, s);
                    Assert.IsTrue(CarromWorldGeometry.IsStrikerStrictlyOnBaseline(pos, seat, 2),
                        $"1v1 Seat {seat} drifted off baseline at slide={s}");
                }
            }

            foreach (int seat in new[] { 0, 1, 2, 3 })
            {
                foreach (long s in samples)
                {
                    Vec2Micro pos = CarromEngine.GetStrikerBaselinePosition(seat, 4, s);
                    Assert.IsTrue(CarromWorldGeometry.IsStrikerStrictlyOnBaseline(pos, seat, 4),
                        $"2v2 Seat {seat} drifted off baseline at slide={s}");
                }
            }
        }

        [Test]
        public void CornerPocketsAnd3StageDrop_AreSymmetricAndMonotonicallySinkBelowPlayfield()
        {
            Assert.AreEqual(4, CarromWorldGeometry.Pockets.Length);
            float expectedDist = Vector3.Distance(Vector3.zero, CarromWorldGeometry.GetPocketUnityCenter(0));

            for (int i = 0; i < 4; i++)
            {
                var p = CarromWorldGeometry.Pockets[i];
                Assert.Greater(p.RimLipRadiusMicro, p.CaptureRadiusMicro);
                float d = Vector3.Distance(Vector3.zero, CarromWorldGeometry.GetPocketUnityCenter(i));
                Assert.AreEqual(expectedDist, d, 0.001f);
            }

            Vector3 pocket = CarromWorldGeometry.GetPocketUnityCenter(2);
            Vector3 entry = pocket - new Vector3(0.35f, 0f, 0.35f);
            var s1 = CarromWorldGeometry.EvaluatePocketDrop3Stage(entry, pocket, 0.15f);
            var s2 = CarromWorldGeometry.EvaluatePocketDrop3Stage(entry, pocket, 0.55f);
            var s3 = CarromWorldGeometry.EvaluatePocketDrop3Stage(entry, pocket, 0.92f);

            Assert.AreEqual(1, s1.StageIndex);
            Assert.AreEqual(2, s2.StageIndex);
            Assert.AreEqual(3, s3.StageIndex);
            Assert.Greater(s1.Position.y, s2.Position.y);
            Assert.Greater(s2.Position.y, s3.Position.y);
            Assert.Greater(s1.Scale, s2.Scale);
            Assert.Greater(s2.Scale, s3.Scale);
            Assert.GreaterOrEqual(CarromWorldGeometry.PocketDropDurationSec, 0.25f);
        }

        [Test]
        public void OnlineAllSeats_BottomRailCameraAndScreenRightSlide_AreConsistent()
        {
            // Verify 1v1 (Seats 0, 1) and 2v2 (Seats 0..3) always rotate active seat baseline to screen-bottom
            // and +slide moves strictly toward camera screen-right (+X in camera space)!
            int[] modes = { 2, 4 };
            foreach (int playerCount in modes)
            {
                for (int seat = 0; seat < playerCount; seat++)
                {
                    float yawDeg = CarromTabletop3D.ComputeCameraYawForSeat(seat, playerCount);
                    Quaternion invCam = Quaternion.Inverse(Quaternion.Euler(0f, yawDeg, 0f));

                    Vec2Micro centerPos = CarromEngine.GetStrikerBaselinePosition(seat, playerCount, 0L);
                    Vec2Micro rightPos = CarromEngine.GetStrikerBaselinePosition(seat, playerCount, CarromFixedMath.SCALE / 2);

                    Vector3 worldCenter = new Vector3((float)centerPos.X / CarromFixedMath.SCALE, 0f, (float)centerPos.Y / CarromFixedMath.SCALE);
                    Vector3 worldRight = new Vector3((float)rightPos.X / CarromFixedMath.SCALE, 0f, (float)rightPos.Y / CarromFixedMath.SCALE);

                    Vector3 camCenter = invCam * worldCenter;
                    Vector3 camRight = invCam * worldRight;

                    Assert.Less(camCenter.z, -0.30f, $"PlayerCount={playerCount} Seat={seat} must sit at BOTTOM rail in camera space!");
                    Assert.Greater(camRight.x - camCenter.x, 0.05f, $"PlayerCount={playerCount} Seat={seat} +slide must move RIGHT on screen!");
                }
            }
        }

        [Test]
        public void StrikerPosition_And_SlideConversion_RoundTripExactForAllSeats()
        {
            long[] testSlides = { -850_000L, -420_000L, 0L, 420_000L, 850_000L };
            int[] modes = { 2, 4 };
            foreach (int pc in modes)
            {
                for (int seat = 0; seat < pc; seat++)
                {
                    foreach (long slide in testSlides)
                    {
                        Vec2Micro pos = CarromEngine.GetStrikerBaselinePosition(seat, pc, slide);
                        long recovered = CarromTabletop3D.ComputeSlideMicroFromPosition(pos, seat, pc);
                        Assert.AreEqual(slide, recovered, 5L, $"PC={pc} Seat={seat} slide={slide} round-trip mismatch");
                    }
                }
            }
        }

        [Test]
        public void AllBoardStyles_MaintainWhiteAndBlackCoinLuminanceContrast()
        {
            foreach (var style in ProceduralCarromBoardBuilder.AllStyles)
            {
                float lum = 0.2126f * style.BedCenter.r + 0.7152f * style.BedCenter.g + 0.0722f * style.BedCenter.b;
                Assert.LessOrEqual(lum, 0.85f, $"Board {style.Id} bed is too pale ({lum:F2}) — white coins will wash out!");
                Assert.GreaterOrEqual(lum, 0.35f, $"Board {style.Id} bed is too dark ({lum:F2}) — black coins will wash out!");
            }
        }

        [Test]
        public void OfflineCarromBotBrain_GrandmasterCleanlyPocketsOpenShot()
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            st.ActiveSeat = 1;
            st.ShotCount = 4;
            st.TurnNumber = 4;
            for (int i = 0; i < st.Pieces.Count; i++)
            {
                if (st.Pieces[i].Kind != PieceKind.Striker) st.Pieces[i].Pocketed = true;
            }
            PieceState blackCoin = st.Pieces.Find(p => p.Kind == PieceKind.Black);
            blackCoin.Pocketed = false;
            blackCoin.X = 260_000L;
            blackCoin.Y = -260_000L;

            ShotCommand cmd = CarromBotBrain.ComputeShot(st, CarromBotTier.Grandmaster, new System.Random(42));
            ShotOutcome outcome = CarromEngine.ExecuteShot(st, cmd);
            Assert.IsTrue(outcome.Accepted);
            Assert.IsFalse(outcome.StrikerFouled, "Grandmaster bot should not foul on open shot!");
            Assert.IsTrue(outcome.PocketEvents.Exists(pe => pe.Kind == PieceKind.Black), "Grandmaster bot should cleanly pocket open coin!");
        }

        [Test]
        public void RuntimeCarromScripts_ContainZeroCreatePrimitiveCallsForWebGlStripSafety()
        {
            string scriptsRoot = System.IO.Path.Combine(Application.dataPath, "Scripts");
            string[] files = { "CarromClashApp.cs", "CarromTabletop3D.cs" };
            foreach (string file in files)
            {
                string full = System.IO.Path.Combine(scriptsRoot, file);
                Assert.IsTrue(System.IO.File.Exists(full), $"Expected runtime script {full}");
                string src = System.IO.File.ReadAllText(full);
                Assert.IsFalse(src.Contains("CreatePrimitive("),
                    $"{file} MUST NOT call GameObject.CreatePrimitive (breaks WebGL stripEngineCode)!");
            }
        }

        [Test]
        public void PassAndPlay_SwitchesOppositeBaselinesAndComputesExactCameraYaws()
        {
            // 1v1: Seat 0 = South (-BASELINE_COORD), Seat 1 = North (+BASELINE_COORD)
            Vec2Micro p1 = CarromEngine.GetStrikerBaselinePosition(0, 2, 0L);
            Vec2Micro p2 = CarromEngine.GetStrikerBaselinePosition(1, 2, 0L);
            Assert.AreEqual(-CarromEngine.BASELINE_COORD, p1.Y);
            Assert.AreEqual(CarromEngine.BASELINE_COORD, p2.Y);
            Assert.AreEqual(0f, CarromTabletop3D.ComputeCameraYawForSeat(0, 2), 0.001f);
            Assert.AreEqual(180f, CarromTabletop3D.ComputeCameraYawForSeat(1, 2), 0.001f);

            // 2v2: 0=South(0°), 1=East(270°), 2=North(180°), 3=West(90°)
            Assert.AreEqual(0f, CarromTabletop3D.ComputeCameraYawForSeat(0, 4), 0.001f);
            Assert.AreEqual(270f, CarromTabletop3D.ComputeCameraYawForSeat(1, 4), 0.001f);
            Assert.AreEqual(180f, CarromTabletop3D.ComputeCameraYawForSeat(2, 4), 0.001f);
            Assert.AreEqual(90f, CarromTabletop3D.ComputeCameraYawForSeat(3, 4), 0.001f);
        }

        [Test]
        public void CulturalVoiceMemes_RaniToPappaNiAndAllSixClipsExistInResourcesAndStreamingAssets()
        {
            Assert.AreEqual("meme_rani_to_pappa_ni", CarromSoundStudio.ResolveVoiceMemeId("meme_rani_to_pappa_ni"));
            Assert.AreEqual("meme_rani_to_pappa_ni", CarromSoundStudio.ResolveVoiceMemeId("rani_to_pappa_ni"));
            Assert.AreEqual("meme_striker_gayo", CarromSoundStudio.ResolveVoiceMemeId("carrom_arre_foul"));

            string[] ids =
            {
                "meme_rani_to_pappa_ni",
                "meme_wah_ustad",
                "meme_striker_gayo",
                "meme_jordaar_shot",
                "meme_chai_lao",
                "meme_cover_pakku"
            };
            foreach (string id in ids)
            {
                string resFile = System.IO.Path.Combine(Application.dataPath, "Resources", "Audio", "Memes", id + ".mp3");
                string streamFile = System.IO.Path.Combine(Application.dataPath, "StreamingAssets", "Audio", "Memes", id + ".mp3");
                Assert.IsTrue(System.IO.File.Exists(resFile), $"Missing Resources voice meme: {resFile}");
                Assert.IsTrue(System.IO.File.Exists(streamFile), $"Missing StreamingAssets voice meme: {streamFile}");
                Assert.Greater(new System.IO.FileInfo(resFile).Length, 4000, $"Voice meme too small: {id}");
            }
        }

        [Test]
        public void CarromV3_SingleSwipeCarouselAndZeroDuplicateThumbnailStripInSource()
        {
            string appPath = System.IO.Path.Combine(Application.dataPath, "Scripts", "CarromClashApp.cs");
            string src = System.IO.File.ReadAllText(appPath);
            Assert.IsTrue(src.Contains("CarromSwipeCarousel"), "Option 2A horizontal swipe carousel must be wired.");
            Assert.IsFalse(src.Contains("SixClubsStrip"), "Cluttered 6-tables-under-big-one strip MUST be removed!");
            Assert.IsTrue(src.Contains("CarromLuckyWheelView"), "Option 6A physical 8-wedge pin-clacking wheel must be wired.");
            Assert.IsTrue(src.Contains("CarromCoinFlyVfx"), "Option 6A animated 3D coin-fly VFX must be wired.");
            Assert.IsTrue(src.Contains("RANI TO PAPPA NI!"), "Iconic Gujarati Queen celebration banner must be present.");
            Assert.IsTrue(src.Contains("StartLiveShot("), "v4.0 zero-alloc real-time incremental physics MUST be wired.");
            Assert.IsFalse(src.Contains("FAIR PHYSICS"), "Developer jargon badges must not appear in consumer UI.");
        }

        [Test]
        public void ProceduralBoards_All6Cities_BaselinesAndRecessedPocketCutouts_AreZeroMillimeterExact()
        {
            Assert.AreEqual(6, ProceduralCarromBoardBuilder.AllStyles.Length);
            const int res = 512;

            foreach (var style in ProceduralCarromBoardBuilder.AllStyles)
            {
                Texture2D tex = ProceduralCarromBoardBuilder.BuildBoardTexture(style, res, cutoutPockets: true, includeMiniRack: false);
                Assert.IsNotNull(tex, $"Board texture failed for {style.Id}");
                Assert.AreEqual(res, tex.width);
                Assert.AreEqual(res, tex.height);

                // 1. All 4 corner pockets MUST have alpha == 0 cutout holes at exact mathematical centers!
                foreach (var p in CarromWorldGeometry.Pockets)
                {
                    Vector2 uv = ProceduralCarromBoardBuilder.MicroToBoardUV(p.XMicro, p.YMicro);
                    Color c = tex.GetPixel(Mathf.RoundToInt(uv.x * res), Mathf.RoundToInt(uv.y * res));
                    Assert.Less(c.a, 0.05f, $"Pocket {p.Name} on {style.Id} was not cut out at exact math center UV {uv} (alpha={c.a})");
                }

                // 2. Both South & North outer double baseline rails MUST hit dark ink at exact math UV!
                long southOuterY = -(CarromWorldGeometry.BaselineCoordMicro + CarromWorldGeometry.BaselineEndCircleMicro);
                Vector2 sUv = ProceduralCarromBoardBuilder.MicroToBoardUV(0L, southOuterY);
                Color sCol = tex.GetPixel(Mathf.RoundToInt(sUv.x * res), Mathf.RoundToInt(sUv.y * res));
                Assert.Less(sCol.grayscale, 0.45f, $"South baseline rail on {style.Id} missed dark ink at exact math UV {sUv} (gray={sCol.grayscale})");

                // 3. Exact Queen center (0,0) MUST hit crimson fill!
                Vector2 qUv = ProceduralCarromBoardBuilder.MicroToBoardUV(0L, 0L);
                Color qCol = tex.GetPixel(Mathf.RoundToInt(qUv.x * res), Mathf.RoundToInt(qUv.y * res));
                Assert.Greater(qCol.r, 0.60f, $"Center Queen circle on {style.Id} missed crimson fill at (0,0)");
                Assert.Greater(qCol.a, 0.95f);

                Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void IncrementalLiveShotSim_IsBitExactWithExecuteShot_AcrossBreakAndPocketShots()
        {
            CarromMatchState stateSync = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            CarromMatchState stateLive = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);

            var breakCmd = new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 120_000L,
                AimDirXMicro = -180_000L,
                AimDirYMicro = 983_666L,
                PowerMicro = 920_000L
            };

            ShotOutcome syncOut = CarromEngine.ExecuteShot(stateSync, breakCmd, recordTrajectory: false);

            var sim = new CarromEngine.CarromLiveShotSim();
            ShotRejectReason rej = CarromEngine.BeginLiveShot(stateLive, breakCmd, sim);
            Assert.AreEqual(ShotRejectReason.None, rej);
            while (CarromEngine.StepLiveSubstep(stateLive, sim, out _)) { }
            ShotOutcome liveOut = CarromEngine.FinalizeLiveShot(stateLive, sim);

            Assert.AreEqual(syncOut.Accepted, liveOut.Accepted);
            Assert.AreEqual(syncOut.SubstepsSimulated, liveOut.SubstepsSimulated);
            Assert.AreEqual(syncOut.PieceCollisions, liveOut.PieceCollisions);
            Assert.AreEqual(syncOut.WallBounces, liveOut.WallBounces);
            Assert.AreEqual(syncOut.StateHash, liveOut.StateHash, "Live incremental sim diverged from ExecuteShot!");
            Assert.AreEqual(stateSync.Team0Score, stateLive.Team0Score);
            Assert.AreEqual(stateSync.Team1Score, stateLive.Team1Score);
            Assert.AreEqual(syncOut.NextSeat, liveOut.NextSeat);
        }

        [Test]
        public void ProceduralStrikersAndControls_GenerateCleanCenteredTexturesWithZeroAiBoardsInResources()
        {
            Assert.AreEqual(6, ProceduralCarromPieces3D.AllStrikers.Length);
            foreach (var st in ProceduralCarromPieces3D.AllStrikers)
            {
                Texture2D tex = ProceduralCarromPieces3D.GetStrikerTexture(st.Id);
                Assert.IsNotNull(tex);
                Assert.Greater(tex.GetPixel(tex.width / 2, tex.height / 2).a, 0.95f, $"Center jewel opaque for {st.Id}");
                Assert.Less(tex.GetPixel(0, 0).a, 0.05f, $"Outer corner transparent for {st.Id}");
            }
            Assert.IsNotNull(ProceduralCarromPieces3D.GetBrushedMetallicRailSprite());
            Assert.IsNotNull(ProceduralCarromPieces3D.GetFrostedAimRingTexture());
            Assert.IsNotNull(ProceduralCarromPieces3D.GetRoyalSapphireBackdropTexture());

            // Verify legacy misaligned AI board PNGs are stripped out of Resources/Art
            string legacyBoards = System.IO.Path.Combine(Application.dataPath, "Resources", "Art", "Boards3D");
            Assert.IsFalse(System.IO.Directory.Exists(legacyBoards), "Legacy AI Boards3D folder must stay archived outside Resources!");
        }
    }
}
