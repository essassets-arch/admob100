using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Emperor.Core;
using Emperor.NonogramDuel.Editor;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Emperor.NonogramDuel.Tests
{
    public class NonogramDuelTests
    {
        [Test]
        public void SameSeedDuelPuzzle_IsDeterministicAndZeroGuessSolvable()
        {
            var a = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-unit-01", 5);
            var b = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-unit-01", 5);
            Assert.AreEqual(a.TotalInkCells, b.TotalInkCells);
            Assert.IsTrue(NonogramSolver.IsZeroGuessSolvable(a.RowClues, a.ColClues));

            var ranked10 = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-ranked-10", 10);
            Assert.AreEqual(10, ranked10.Size);
            Assert.IsTrue(NonogramSolver.IsZeroGuessSolvable(ranked10.RowClues, ranked10.ColClues));
        }

        [Test]
        public void CharacterRoster_HasAll20InkMastersAndReelEndsOnTarget()
        {
            var roster = new CharacterRosterManager();
            Assert.AreEqual(20, roster.Roster.Count);
            Assert.IsTrue(roster.IsUnlocked("char_01_kitsune_hiro"));
            Assert.IsTrue(roster.Unlock("char_18_emperor_ryu"));
            Assert.IsTrue(roster.Equip("char_18_emperor_ryu"));

            var reel = roster.BuildReelSequence("char_08_sakura_yuki", 42);
            Assert.AreEqual(8, reel.Count);
            Assert.AreEqual("char_08_sakura_yuki", reel[7]);
        }

        [Test]
        public void DualReelAnimator_ScrollsOppositeDirectionsAndSettlesAtTarget()
        {
            float leftMid = DualReelMatchmakingAnimator.ComputeCounterDirectionalOffset(0.5f, 1260f, scrollDown: true);
            float rightMid = DualReelMatchmakingAnimator.ComputeCounterDirectionalOffset(0.5f, 1260f, scrollDown: false);
            Assert.Less(leftMid, 0f);
            Assert.Greater(rightMid, 0f);

            float leftEnd = DualReelMatchmakingAnimator.ComputeCounterDirectionalOffset(1f, 1260f, scrollDown: true);
            float rightEnd = DualReelMatchmakingAnimator.ComputeCounterDirectionalOffset(1f, 1260f, scrollDown: false);
            Assert.AreEqual(-1260f, leftEnd, 0.01f);
            Assert.AreEqual(1260f, rightEnd, 0.01f);
        }

        [Test]
        public void CompletingFullBoard_Triggers100PercentAndCrossClear()
        {
            var p = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-cross-test", 5);
            var board = new CellMark[25];
            var rows = new HashSet<int>();
            var cols = new HashSet<int>();
            CellMoveOutcome last = default;
            bool sawCrossSplash = false;

            for (int r = 0; r < 5; r++)
            {
                for (int c = 0; c < 5; c++)
                {
                    if (p.Solution[r, c] == 1)
                    {
                        last = NonogramSolver.ApplyMove(p, board, rows, cols, r, c, true);
                        if (last.TriggeredCrossClearInkSplash) sawCrossSplash = true;
                    }
                }
            }

            Assert.IsTrue(last.CompletedBoard);
            Assert.AreEqual(100, last.ProgressPct);
            Assert.IsTrue(sawCrossSplash);
        }

        [Test]
        public void SharedWinChestsAndSeasonTrack_IntegrateCleanly()
        {
            var chests = new ChestSlotManager();
            var c1 = chests.AwardWinChest(totalWins: 12, startReady: true);
            Assert.AreEqual("emperor", c1.rarity);
            var reward = chests.OpenChest(0);
            Assert.IsTrue(reward.opened);
            Assert.GreaterOrEqual(reward.coinsAwarded, 340);

            var season = new SeasonTrackManager(seasonXp: 360);
            Assert.IsTrue(season.TryClaimNextTier(out var tier1));
            Assert.AreEqual(1, tier1.Tier);
        }

        [Test]
        public void MeritCharacterUnlock_BlocksLowLevelEvenWithInfiniteCoins_ZeroPayToWin()
        {
            var roster = new CharacterRosterManager();
            int whaleCoins = 99999;

            // Level 5 player CANNOT buy Level 100 Emperor Ryu even with 99,999 coins!
            var blockedLevel = roster.TryUnlockWithLevelAndCoins("char_18_emperor_ryu", playerLevel: 5, ref whaleCoins);
            Assert.IsFalse(blockedLevel.Success);
            Assert.IsTrue(blockedLevel.BlockedByLevel);
            Assert.AreEqual(99999, whaleCoins);

            // Level 100 player with too few coins is blocked cleanly
            int brokeCoins = 500;
            var blockedCoins = roster.TryUnlockWithLevelAndCoins("char_18_emperor_ryu", playerLevel: 100, ref brokeCoins);
            Assert.IsFalse(blockedCoins.Success);
            Assert.IsTrue(blockedCoins.BlockedByCoins);

            // Level 100 player with earned coins unlocks cleanly!
            int earnedCoins = 3000;
            var ok = roster.TryUnlockWithLevelAndCoins("char_18_emperor_ryu", playerLevel: 100, ref earnedCoins);
            Assert.IsTrue(ok.Success);
            Assert.IsTrue(roster.IsUnlocked("char_18_emperor_ryu"));
            Assert.Less(earnedCoins, 3000);
        }

        [Test]
        public void DailyRewardCalendar_IsUtcIdempotentAndAdvancesStreak()
        {
            var daily = new DailyRewardManager();
            var day1 = new System.DateTime(2026, 11, 26, 10, 0, 0, System.DateTimeKind.Utc);
            Assert.IsTrue(daily.CanClaimToday(day1));

            var claim1 = daily.ClaimToday(day1, doubledViaRewardedAd: false);
            Assert.IsTrue(claim1.Claimed);
            Assert.AreEqual(1, claim1.DayClaimed);
            Assert.AreEqual(120, claim1.CoinsAwarded);

            // Duplicate claim on the same UTC date is strictly blocked!
            var dup = daily.ClaimToday(day1.AddHours(3), doubledViaRewardedAd: true);
            Assert.IsFalse(dup.Claimed);

            // Next UTC day advances cleanly to Day 2 with 2x multiplier
            var claim2 = daily.ClaimToday(day1.AddDays(1), doubledViaRewardedAd: true);
            Assert.IsTrue(claim2.Claimed);
            Assert.AreEqual(2, claim2.DayClaimed);
            Assert.AreEqual(4, claim2.HintsAwarded);
        }

        [Test]
        public void BrainSpeedIndex_RewardsFasterAccurateSolversWithHigherGlobalPercentile()
        {
            var fast = BrainSpeedCalculator.EvaluateMatch(boardSize: 5, difficultyScore: 30, solveTimeSeconds: 12f, mistakes: 0, totalInkCells: 16, crossClears: 2);
            var slow = BrainSpeedCalculator.EvaluateMatch(boardSize: 5, difficultyScore: 30, solveTimeSeconds: 58f, mistakes: 4, totalInkCells: 16, crossClears: 0);

            Assert.Greater(fast.BsiScore, slow.BsiScore);
            Assert.Less(fast.GlobalTopPercent, slow.GlobalTopPercent);
            Assert.Less(fast.EstimatedGlobalRank, slow.EstimatedGlobalRank);
        }

        [Test]
        public void CuratedPixelArtLibrary_GeneratesValidZeroGuessSagaLevels()
        {
            var uniquePatterns = new HashSet<string>();
            for (int lv = 1; lv <= CuratedArtLibrary.StarterArtworks.Length; lv++)
            {
                var p = NonogramSolver.GenerateKyotoSagaLevel(lv);
                Assert.AreEqual(5, p.Size);
                Assert.Greater(p.TotalInkCells, 0);
                Assert.Greater(p.DifficultyScore, 0);
                Assert.IsFalse(string.IsNullOrEmpty(p.DifficultyTier));
                Assert.IsFalse(string.IsNullOrEmpty(p.RevealAccentHex));
                Assert.IsTrue(NonogramSolver.IsZeroGuessSolvable(p.RowClues, p.ColClues), $"Artwork level {lv} ({p.Title}) must be zero-guess solvable");
                string key = string.Join("/", CuratedArtLibrary.StarterArtworks[lv - 1].Rows);
                Assert.IsTrue(uniquePatterns.Add(key), $"Artwork level {lv} ({p.Title}) must not duplicate another starter artwork");
            }
        }

        [Test]
        public void DifficultyDirectorAndSagaChapters_ScaleMonotonicallyAcrossTiers()
        {
            var p5 = NonogramSolver.GenerateDeterministicDuelPuzzle("tier-check-5", 5);
            var p10 = NonogramSolver.GenerateDeterministicDuelPuzzle("tier-check-10", 10);
            var p15 = NonogramSolver.GenerateDeterministicDuelPuzzle("tier-check-15", 15);

            Assert.IsFalse(string.IsNullOrEmpty(p5.DifficultyTier));
            Assert.IsFalse(string.IsNullOrEmpty(p10.DifficultyTier));
            Assert.IsFalse(string.IsNullOrEmpty(p15.DifficultyTier));
            Assert.Less(p5.DifficultyScore, p10.DifficultyScore);
            Assert.Less(p10.DifficultyScore, p15.DifficultyScore);

            var ch1 = NonogramSolver.GetSagaChapterInfo(5);
            Assert.AreEqual(1, ch1.ChapterIndex);
            Assert.IsTrue(ch1.IsBossLevel);
            Assert.AreEqual(-1, NonogramSolver.ComputeAdaptiveDifficultyOffset(6, 25f, 0.02f), "Post-boss stage should be a breather");

            var ch6 = NonogramSolver.GetSagaChapterInfo(500);
            Assert.AreEqual(6, ch6.ChapterIndex);
            Assert.AreEqual("char_20_grandmaster_sumi", ch6.BossCharacterId);
        }

        [Test]
        public void OtaLiveOpsSemVerGate_AllowsEqualOrNewerAndBlocksOlderBinaries()
        {
            Assert.IsTrue(OtaLiveOpsManager.IsVersionSupported("2.1.0", "2.0.0"));
            Assert.IsTrue(OtaLiveOpsManager.IsVersionSupported("2.1.0", "2.1.0"));
            Assert.IsTrue(OtaLiveOpsManager.IsVersionSupported("3.0.0", "2.9.9"));
            Assert.IsFalse(OtaLiveOpsManager.IsVersionSupported("1.9.9", "2.0.0"));
            Assert.IsFalse(OtaLiveOpsManager.IsVersionSupported("2.0.9", "2.1.0"));
        }

        [Test]
        public void FlagshipResources_HaveTmpSdfFontsMaterials20Cutouts30AudioAndZeroLegacyFont()
        {
            string[] fonts = { "Fonts/Outfit-Black SDF", "Fonts/PlusJakartaSans-Bold SDF", "Fonts/JetBrainsMono-Bold SDF" };
            foreach (string f in fonts)
            {
                var fa = Resources.Load<TMP_FontAsset>(f);
                Assert.IsNotNull(fa, $"Missing baked TMP SDF font asset: Resources/{f}");
                Assert.IsNotNull(fa.atlasTexture, $"Missing baked atlas texture on {f}");
                Assert.GreaterOrEqual(fa.characterTable.Count, 90, $"Expected baked ASCII+punctuation glyphs in {f}");
            }

            Assert.IsNotNull(Resources.Load<Material>("Materials/EmperorStudioCardBase"), "Missing URP StudioGradientCard material");
            Assert.IsNotNull(Resources.Load<Material>("Materials/EmperorAuraGold"), "Missing URP RadialAuraRays gold material");
            Assert.IsNotNull(Resources.Load<Material>("Materials/EmperorAuraBlue"), "Missing URP RadialAuraRays blue material");

            var roster = new CharacterRosterManager();
            Assert.AreEqual(20, roster.Roster.Count);
            foreach (var ch in roster.Roster)
            {
                Assert.IsNotNull(Resources.Load<Sprite>($"Art/Characters/{ch.id}"), $"Missing 3D cutout sprite for {ch.id}");
            }

            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/sfx_brand_chime"), "Missing signature InkClash brand chime");
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/brand_notify"), "Missing push notification brand chime");

            // Enforce ZERO LegacyRuntime.ttf anywhere in runtime scripts
            string scriptsDir = Path.Combine(Application.dataPath, "Scripts");
            foreach (string cs in Directory.GetFiles(scriptsDir, "*.cs", SearchOption.AllDirectories))
            {
                if (cs.Contains("Tests")) continue;
                string src = File.ReadAllText(cs);
                Assert.IsFalse(src.Contains("LegacyRuntime.ttf"), $"Forbidden LegacyRuntime.ttf found in {cs}");
            }
        }

        [Test]
        public void ApplyMove_RejectsOutOfBoundsAndBlocksCrossToggleScoreFarming()
        {
            var p = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-exploit-guard", 5);
            var board = new CellMark[25];
            var rows = new HashSet<int>();
            var cols = new HashSet<int>();
            var scoredCross = new HashSet<int>();

            Assert.IsFalse(NonogramSolver.ApplyMove(p, board, rows, cols, -1, 0, true, scoredCross).Accepted);
            Assert.IsFalse(NonogramSolver.ApplyMove(p, board, rows, cols, 5, 2, true, scoredCross).Accepted);

            int er = -1, ec = -1;
            for (int r = 0; r < 5 && er < 0; r++)
                for (int c = 0; c < 5 && ec < 0; c++)
                    if (p.Solution[r, c] == 0) { er = r; ec = c; }

            var first = NonogramSolver.ApplyMove(p, board, rows, cols, er, ec, false, scoredCross);
            Assert.AreEqual(5, first.PointsEarned);

            var untoggle = NonogramSolver.ApplyMove(p, board, rows, cols, er, ec, false, scoredCross);
            Assert.AreEqual(0, untoggle.PointsEarned);

            var retoggle = NonogramSolver.ApplyMove(p, board, rows, cols, er, ec, false, scoredCross);
            Assert.AreEqual(0, retoggle.PointsEarned, "Repeated CrossOut toggle must NOT award extra score!");
        }

        [Test]
        public void CluesOnlyAuthoritativePuzzle_DeducesHintWithoutSolutionInClientMemory()
        {
            var full = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-clues-only", 5);
            var cluesOnly = NonogramSolver.BuildPublicCluesOnlyPuzzle(
                full.PuzzleId, full.Title, full.Size, full.TotalInkCells, full.LogicPasses,
                full.DifficultyScore, full.DifficultyTier, full.RevealAccentHex, full.RowClues, full.ColClues);

            Assert.IsNull(cluesOnly.Solution, "Authoritative PvP client puzzle must NEVER hold Solution in memory!");
            var board = new CellMark[25];
            bool found = NonogramSolver.TryDeduceNextHintCell(cluesOnly, board, out int hr, out int hc);
            Assert.IsTrue(found, "Zero-guess solver must deduce a forced Ink cell purely from Row/Col clues!");
            Assert.AreEqual(1, full.Solution[hr, hc], "Deduced hint cell must match the real server solution!");
        }

        [Test]
        public void SaveStoreAndViralSharePng_RoundTripAndGenerateValidPngBytes()
        {
            var state = InkClashSaveStore.CreateDefault();
            state.playerLevel = 18;
            state.coins = 1420;
            state.hintsOwned = 7;
            state.elo = 1680;
            state.dailyStreakDay = 4;
            state.lastDailyUtcDate = "2026-11-26";
            state.unlockedCharIds.Add("char_07_koi_ren");
            state.equippedCharId = "char_07_koi_ren";

            string env = InkClashSaveStore.SerializeEnvelope(state);
            var restored = InkClashSaveStore.DeserializeEnvelope(env);
            Assert.AreEqual(18, restored.playerLevel);
            Assert.AreEqual(1420, restored.coins);
            Assert.AreEqual(7, restored.hintsOwned);
            Assert.AreEqual("char_07_koi_ren", restored.equippedCharId);
            Assert.AreEqual("2026-11-26", restored.lastDailyUtcDate);

            // Real PNG story poster bytes check (PNG header: 0x89 0x50 0x4E 0x47)
            var p = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-png", 5);
            var board = new CellMark[25];
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 5; c++)
                    if (p.Solution[r, c] == 1) board[r * 5 + c] = CellMark.InkFill;

            byte[] png = ViralShareCardRenderer.RenderPosterPng(152, board, 5, "#2563EB");
            Assert.IsNotNull(png);
            Assert.Greater(png.Length, 1000);
            Assert.AreEqual(0x89, png[0]);
            Assert.AreEqual(0x50, png[1]);
            Assert.AreEqual(0x4E, png[2]);
            Assert.AreEqual(0x47, png[3]);

            Assert.AreEqual("INK-48K9", NonogramStudioApp.NormalizeRoomCode("48k9"));
            Assert.AreEqual("INK-XFSV", NonogramStudioApp.NormalizeRoomCode(" ink-xfsv "));
            Assert.AreEqual("", NonogramStudioApp.NormalizeRoomCode("   "));
        }

        [Test]
        public void WebGlEndpointResolution_UsesSameOriginOnPort4175AndHonorsApiOverride()
        {
            const string fallback = "http://127.0.0.1:4200";
            Assert.AreEqual("http://192.168.1.3:4175", AwsLiveClient.ResolveEndpointFromPageUrl("http://192.168.1.3:4175/", fallback));
            Assert.AreEqual("http://127.0.0.1:4175", AwsLiveClient.ResolveEndpointFromPageUrl("http://127.0.0.1:4175/index.html", fallback));
            Assert.AreEqual("http://[::1]:4175", AwsLiveClient.ResolveEndpointFromPageUrl("http://[::1]:4175/", fallback));
            Assert.AreEqual("https://api.inkclash.app", AwsLiveClient.ResolveEndpointFromPageUrl("http://192.168.1.3:4175/?api=https%3A%2F%2Fapi.inkclash.app%2F", fallback));
            Assert.AreEqual("https://staging.inkclash.app?region=ap", AwsLiveClient.ResolveEndpointFromPageUrl("http://192.168.1.3:4175/?foo=1&api=https%3A%2F%2Fstaging.inkclash.app%3Fregion%3Dap", fallback));
            // Unsafe schemes in ?api= MUST be rejected and fall back safely!
            Assert.AreEqual("http://192.168.1.3:4175", AwsLiveClient.ResolveEndpointFromPageUrl("http://192.168.1.3:4175/?api=javascript%3Aalert(1)", fallback));
            Assert.AreEqual("http://192.168.1.3:4175", AwsLiveClient.ResolveEndpointFromPageUrl("http://192.168.1.3:4175/?api=file%3A%2F%2F%2Fetc%2Fpasswd", fallback));
            Assert.AreEqual(fallback, AwsLiveClient.ResolveEndpointFromPageUrl("https://play.inkclash.app/", fallback));
            Assert.AreEqual(fallback, AwsLiveClient.ResolveEndpointFromPageUrl("", fallback));
            Assert.AreEqual(fallback, AwsLiveClient.ResolveEndpointFromPageUrl("not-a-valid-url", fallback));
        }

        [Test]
        public void FreshSaveDefaultsAndSagaNodeLabels_MatchServerProfileAndBanAsciiStars()
        {
            var fresh = InkClashSaveStore.CreateDefault();
            Assert.AreEqual(1, fresh.playerLevel);
            Assert.AreEqual(0, fresh.playerXp);
            Assert.AreEqual(1200, fresh.elo);
            Assert.AreEqual(480, fresh.coins);
            Assert.AreEqual(0, fresh.winStreak);
            Assert.AreEqual(false, fresh.welcomeChestClaimed);
            Assert.AreEqual(0, fresh.claimedWinChests);
            Assert.AreEqual(1, fresh.unlockedCharIds.Count);
            Assert.AreEqual("char_01_kitsune_hiro", fresh.unlockedCharIds[0]);

            string mastered = NonogramStudioApp.FormatSagaNodeSubtitle(3, isCurrent: false, isBoss: false, unlocked: true);
            string cleared = NonogramStudioApp.FormatSagaNodeSubtitle(2, isCurrent: false, isBoss: false, unlocked: true);
            string current = NonogramStudioApp.FormatSagaNodeSubtitle(0, isCurrent: true, isBoss: false, unlocked: true);
            string bossLocked = NonogramStudioApp.FormatSagaNodeSubtitle(0, isCurrent: false, isBoss: true, unlocked: false);
            string locked = NonogramStudioApp.FormatSagaNodeSubtitle(0, isCurrent: false, isBoss: false, unlocked: false);

            Assert.AreEqual("3/3 STARS · MASTERED", mastered);
            Assert.AreEqual("2/3 STARS · CLEARED", cleared);
            Assert.AreEqual("NEXT STAGE · PLAY", current);
            Assert.AreEqual("BOSS · LOCKED", bossLocked);
            Assert.AreEqual("LOCKED", locked);
            Assert.IsFalse(mastered.Contains("*"), "Saga node labels must never contain raw ASCII stars");
            Assert.IsFalse(cleared.Contains("*"), "Saga node labels must never contain raw ASCII stars");
        }

        [Test]
        public void UniqueDuelReelAndCircleDotSprite_HaveZeroDuplicateCharactersAndSmoothPearlAsset()
        {
            var roster = new CharacterRosterManager();
            var seq = NonogramStudioApp.BuildUniqueReelSequence(roster.Roster, "char_01_kitsune_hiro", 12345, 15, out int targetIdx);
            Assert.AreEqual(15, seq.Count);
            Assert.AreEqual(7, targetIdx);
            Assert.AreEqual("char_01_kitsune_hiro", seq[targetIdx]);
            Assert.AreEqual(15, new HashSet<string>(seq).Count, "VS reel must contain 15 distinct characters with zero duplicates!");

            Assert.IsNotNull(Resources.Load<Sprite>("Art/UI/CircleDot"), "Missing anti-aliased CircleDot sprite for Saga Map stepping-stone pearls");
        }

        [Test]
        public void DeepLinkRoomCodeParser_ParsesUniversalCustomSchemeAndWebGlQueryAndBlocksInvalid()
        {
            Assert.IsTrue(InkClashPushAndDeepLink.TryExtractRoomCodeFromUrl("https://play.inkclash.app/r/INK-48K9", out string c1));
            Assert.AreEqual("INK-48K9", c1);

            Assert.IsTrue(InkClashPushAndDeepLink.TryExtractRoomCodeFromUrl("inkclash://room/ink-7p3m", out string c2));
            Assert.AreEqual("INK-7P3M", c2);

            Assert.IsTrue(InkClashPushAndDeepLink.TryExtractRoomCodeFromUrl("http://127.0.0.1:4175/?foo=1&room=INK-XFSV", out string c3));
            Assert.AreEqual("INK-XFSV", c3);

            Assert.IsTrue(InkClashPushAndDeepLink.TryExtractRoomCodeFromUrl("http://192.168.1.3:4175/?room=48k9", out string c4));
            Assert.AreEqual("INK-48K9", c4);

            Assert.IsFalse(InkClashPushAndDeepLink.TryExtractRoomCodeFromUrl("javascript:alert('INK-48K9')", out _));
            Assert.IsFalse(InkClashPushAndDeepLink.TryExtractRoomCodeFromUrl("https://play.inkclash.app/r/INVALID-99999", out _));
            Assert.IsFalse(InkClashPushAndDeepLink.TryExtractRoomCodeFromUrl("http://127.0.0.1:4175/", out _));

            Assert.AreEqual(
                "android.resource://com.emperorsmartsolutions.nonogramduelstudio/raw/brand_notify",
                InkClashPushAndDeepLink.BuildAndroidBrandSoundUri("com.emperorsmartsolutions.nonogramduelstudio"));
        }

        [Test]
        public void StoryPosterPng_OutputsTrue1080x1920DimensionsAndValidIhdr()
        {
            var p = NonogramSolver.GenerateDeterministicDuelPuzzle("nseed-story-1080", 5);
            var board = new CellMark[25];
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 5; c++)
                    if (p.Solution[r, c] == 1) board[r * 5 + c] = CellMark.InkFill;

            byte[] png = ViralShareCardRenderer.RenderPosterPng(156, board, 5, "#2563EB");
            Assert.IsNotNull(png);
            Assert.Greater(png.Length, 4000);
            Assert.AreEqual(0x89, png[0]);
            Assert.AreEqual(0x50, png[1]);
            Assert.AreEqual(0x4E, png[2]);
            Assert.AreEqual(0x47, png[3]);

            // Parse big-endian PNG IHDR width (bytes 16..19) & height (bytes 20..23)
            int w = (png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19];
            int h = (png[20] << 24) | (png[21] << 16) | (png[22] << 8) | png[23];
            Assert.AreEqual(1080, w, "Story Share Card PNG width must be 1080px");
            Assert.AreEqual(1920, h, "Story Share Card PNG height must be 1920px");
        }

        [Test]
        public void BuildConfigProductionUrlGuard_NeverReturnsLoopbackInReleaseNativeBuilds()
        {
            var cfg = Resources.Load<InkClashBuildConfig>("InkClashBuildConfig");
            Assert.IsNotNull(cfg, "Missing serialized Assets/Resources/InkClashBuildConfig.asset");

            // Even if activeEnvironment is Dev, native Release builds MUST promote to Prod HTTPS (never 127.0.0.1!)
            string releaseNative = cfg.ResolveEffectiveApiUrl(isReleaseBuild: true, isWebGl: false);
            Assert.IsFalse(InkClashBuildConfig.IsLoopbackUrl(releaseNative), $"Release native build must never use loopback: {releaseNative}");
            Assert.IsTrue(releaseNative.StartsWith("https://", StringComparison.OrdinalIgnoreCase));

            // Dev builds retain local dev API URL
            string devNative = cfg.ResolveEffectiveApiUrl(isReleaseBuild: false, isWebGl: false);
            Assert.AreEqual("http://127.0.0.1:4200", devNative);

            // WebGL port 4175 uses same-origin proxy cleanly
            string webGlLan = cfg.ResolveEffectiveApiUrl(isReleaseBuild: true, isWebGl: true, pageUrl: "http://192.168.1.3:4175/?room=INK-48K9");
            Assert.AreEqual("http://192.168.1.3:4175", webGlLan);
        }

        [Test]
        public void BrandNotifyCafNativeShareAndStudioAudioMixer_ExistAndAreValid()
        {
            // 1. Validate iOS brand_notify.caf container & < 5s duration
            string cafPath = Path.Combine(Application.dataPath, "Plugins", "iOS", "brand_notify.caf");
            Assert.IsTrue(File.Exists(cafPath), "Missing iOS Assets/Plugins/iOS/brand_notify.caf");
            byte[] caf = File.ReadAllBytes(cafPath);
            Assert.Greater(caf.Length, 100);
            Assert.AreEqual("caff", Encoding.ASCII.GetString(caf, 0, 4));
            Assert.AreEqual("desc", Encoding.ASCII.GetString(caf, 8, 4));
            Assert.AreEqual("lpcm", Encoding.ASCII.GetString(caf, 28, 4));
            // 44.1kHz 16-bit mono -> 88200 bytes/sec; < 5s means < 441000 PCM bytes
            Assert.Less(caf.Length, 441500, "brand_notify.caf must be strictly under 5 seconds");

            // 2. Validate iOS native share bridge & Android FileProvider manifest/paths
            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Plugins", "iOS", "InkClashNativeShare.mm")));
            string androidManifest = File.ReadAllText(Path.Combine(Application.dataPath, "Plugins", "Android", "InkClashBrandAudio.androidlib", "AndroidManifest.xml"));
            Assert.IsTrue(androidManifest.Contains("androidx.core.content.FileProvider"));
            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Plugins", "Android", "InkClashBrandAudio.androidlib", "res", "xml", "inkclash_file_paths.xml")));
            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Plugins", "Android", "InkClashBrandAudio.androidlib", "res", "raw", "brand_notify.wav")));

            // 3. Validate StudioAudioMixer.mixer with all 4 routed groups under Master
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/StudioAudioMixer.mixer");
            Assert.IsNotNull(mixer, "Missing Assets/Audio/StudioAudioMixer.mixer");
            Assert.Greater(mixer.FindMatchingGroups("BrandAndUI").Length, 0, "Missing BrandAndUI mixer group");
            Assert.Greater(mixer.FindMatchingGroups("GameplayFoley").Length, 0, "Missing GameplayFoley mixer group");
            Assert.Greater(mixer.FindMatchingGroups("CharacterVoice").Length, 0, "Missing CharacterVoice mixer group");
            Assert.Greater(mixer.FindMatchingGroups("AmbientMusic").Length, 0, "Missing AmbientMusic mixer group");
        }

        [Test]
        public void OtaSha256IntegrityVerification_AcceptsValidDigestAndRejectsTamperedPayload()
        {
            byte[] payload = Encoding.UTF8.GetBytes("{\"season\":\"Kyoto Dawn\",\"version\":2}");
            string expected = OtaLiveOpsManager.ComputeSha256Hex(payload);
            Assert.AreEqual(64, expected.Length);
            Assert.IsTrue(OtaLiveOpsManager.VerifyPayloadSha256(payload, expected));
            Assert.IsTrue(OtaLiveOpsManager.VerifyPayloadSha256(payload, expected.ToUpperInvariant()));

            byte[] tampered = Encoding.UTF8.GetBytes("{\"season\":\"Kyoto Dawn\",\"version\":9}");
            Assert.IsFalse(OtaLiveOpsManager.VerifyPayloadSha256(tampered, expected));
            Assert.IsFalse(OtaLiveOpsManager.VerifyPayloadSha256(payload, "not-a-valid-sha256"));
            Assert.IsTrue(OtaLiveOpsManager.IsVersionSupported("2.1.0-rc1", "2.1.0"));
        }

        [Test]
        public void UaTelemetryZeroBannerGuardAndNativeAuthBridge_EnforceStoreCompliance()
        {
            // Zero-Banner Gameplay Rule: strictly banned on battle board & whenever gameplay active
            Assert.IsFalse(UaTelemetryAdapter.IsBannerAllowedOnScreen("03_Live_1v1_Battle_Board", isActiveGameplay: false));
            Assert.IsFalse(UaTelemetryAdapter.IsBannerAllowedOnScreen("03_Live_1v1_Nonogram_Board", isActiveGameplay: false));
            Assert.IsFalse(UaTelemetryAdapter.IsBannerAllowedOnScreen("02_BothWay_VS_Clash_Stage", isActiveGameplay: false));
            Assert.IsFalse(UaTelemetryAdapter.IsBannerAllowedOnScreen("01_Home_Battle_Hub", isActiveGameplay: true));
            Assert.IsTrue(UaTelemetryAdapter.IsBannerAllowedOnScreen("01_Home_Battle_Hub", isActiveGameplay: false));

            // SKAdNetwork 4.0 conversion math
            var lowConv = UaTelemetryAdapter.ComputeSkAdNetwork4Conversion(0, 1, false, false, false);
            var highConv = UaTelemetryAdapter.ComputeSkAdNetwork4Conversion(8, 12, true, true, true);
            Assert.AreEqual("low", lowConv.CoarseValue);
            Assert.AreEqual("high", highConv.CoarseValue);
            Assert.IsTrue(highConv.LockWindow);
            Assert.LessOrEqual(highConv.FineValue, 63);

            // Production NativeGoogleAppleAuthBridge MUST NEVER mint dev-* tokens!
            var prodBridge = new NativeGoogleAppleAuthBridge();
            Assert.IsFalse(prodBridge.SupportsDevFallbackTokens);
            bool called = false;
            prodBridge.RequestGoogleIdToken("dev-123", "Tester", res =>
            {
                called = true;
                Assert.IsFalse(res.Success);
                Assert.IsTrue(string.IsNullOrEmpty(res.IdToken));
            });
            Assert.IsTrue(called);

            // Fresh guest save aligns 1:1 with server sagaNodes (Stage 1, 0 phantom stars) + persists audio settings
            var fresh = InkClashSaveStore.CreateDefault();
            Assert.AreEqual(1, fresh.highestSagaLevel);
            Assert.AreEqual(0, fresh.sagaStars.Count);
            fresh.masterVolume = 0.45f;
            fresh.audioMuted = true;
            var restored = InkClashSaveStore.DeserializeEnvelope(InkClashSaveStore.SerializeEnvelope(fresh));
            Assert.AreEqual(0.45f, restored.masterVolume, 0.001f);
            Assert.IsTrue(restored.audioMuted);
        }

        [Test]
        public void ArchitectureCompliance_AtMostOneMonoBehaviourPerFileAndZeroBannedUiEmojis()
        {
            string scriptsDir = Path.Combine(Application.dataPath, "Scripts");
            var mbRegex = new Regex(@"\bclass\s+\w+\s*:\s*[^{]*\bMonoBehaviour\b", RegexOptions.Compiled);
            string[] bannedEmojis = { "\U0001FA99", "\u265B", "\U0001F525", "\U0001F381", "\u2699", "\u2694", "\U0001F48E", "\U0001F3C6", "\u2728" };

            foreach (string cs in Directory.GetFiles(scriptsDir, "*.cs", SearchOption.AllDirectories))
            {
                if (cs.Contains("Tests")) continue;
                string src = File.ReadAllText(cs);
                int mbCount = mbRegex.Matches(src).Count;
                Assert.LessOrEqual(mbCount, 1, $"File {cs} declares {mbCount} MonoBehaviours (strictly <= 1 allowed)");
                foreach (string emoji in bannedEmojis)
                {
                    Assert.IsFalse(src.Contains(emoji), $"Banned raw Unicode emoji found in runtime script {cs}");
                }
            }
        }

        [Test]
        public void OfflineCoinVaultCalculator_Decays500To100FloorAndHonorsCharacterSpecialtyGrace()
        {
            // 0-3m: 500 coins, 3-4m: 400, 4-5m: 300, 5-7m: 200, 7m+: 100 permanent floor (zero time-limit game-over!)
            var q1 = OfflineCoinVaultCalculator.Evaluate(120f, boardSize: 5, mistakes: 0);
            Assert.AreEqual(500, q1.Coins);
            Assert.AreEqual(3, q1.Stars);

            var q2 = OfflineCoinVaultCalculator.Evaluate(210f, boardSize: 5, mistakes: 0);
            Assert.AreEqual(400, q2.Coins);
            Assert.AreEqual(2, q2.Stars);

            var q3 = OfflineCoinVaultCalculator.Evaluate(275f, boardSize: 5, mistakes: 0);
            Assert.AreEqual(300, q3.Coins);

            var q4 = OfflineCoinVaultCalculator.Evaluate(360f, boardSize: 5, mistakes: 0);
            Assert.AreEqual(200, q4.Coins);

            var qFloor = OfflineCoinVaultCalculator.Evaluate(900f, boardSize: 5, mistakes: 5);
            Assert.AreEqual(100, qFloor.Coins);
            Assert.IsTrue(qFloor.IsAtFloor);

            // Kitsune Hiro Specialty (+20s Master Vault Grace): 195s STILL earns full 500 coins!
            var qGrace = OfflineCoinVaultCalculator.Evaluate(195f, boardSize: 5, mistakes: 0, specialtyGraceSeconds: 20);
            Assert.AreEqual(500, qGrace.Coins);
            Assert.AreEqual(3, qGrace.Stars);

            // No unbaked Unicode star glyph in TMP labels
            Assert.IsFalse(q1.TierLabel.Contains("\u2605"));
        }

        [Test]
        public void AdPolicyControllerAndCatalogV3_Enforce4GameHoneymoonAnd20NamedSpecialties()
        {
            // AdMob New-User Honeymoon Shield: Games 1-4 strictly ad-free; Game 5 unlocks Lobby/post-match eligibility
            var go = new GameObject("TempAdPolicyTest");
            try
            {
                var policy = go.AddComponent<InkClashAdPolicyController>();
                policy.ApplyRemotePolicy(new RemoteAdMobPolicy { adFreeFirstNGames = 4, bannerInGameplay = true });
                Assert.IsFalse(policy.Policy.bannerInGameplay, "bannerInGameplay must stay locked false even if remote sends true");

                for (int g = 0; g < 4; g++)
                {
                    policy.SetGamesCompleted(g);
                    Assert.IsTrue(policy.IsInAdFreeHoneymoon);
                    Assert.IsFalse(policy.ShouldAllowLobbyBanner());
                    Assert.IsFalse(policy.CanShowPostMatchInterstitial());
                }

                policy.SetGamesCompleted(4);
                Assert.IsFalse(policy.IsInAdFreeHoneymoon);
                Assert.IsTrue(policy.ShouldAllowLobbyBanner());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }

            // All 20 Ink Masters have Theme Worlds + Named Specialties + Adaptive BGM tracks present in Resources
            var roster = new CharacterRosterManager();
            Assert.AreEqual(20, roster.Roster.Count);
            foreach (var ch in roster.Roster)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(ch.themeWorld), $"Missing themeWorld on {ch.id}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(ch.specialtyName), $"Missing specialtyName on {ch.id}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(ch.specialtyCode), $"Missing specialtyCode on {ch.id}");
                Assert.Greater(ch.specialtyValue, 0, $"specialtyValue must be > 0 on {ch.id}");
            }

            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/bgm_lobby_kyoto"), "Missing bgm_lobby_kyoto.wav");
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/bgm_saga_focus"), "Missing bgm_saga_focus.wav");
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/bgm_duel_live"), "Missing bgm_duel_live.wav");
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/bgm_duel_climax"), "Missing bgm_duel_climax.wav");

            // Facebook & Snapchat Release Auth Guard never mints dev-* tokens
            var prodBridge = new NativeGoogleAppleAuthBridge();
            bool fbChecked = false, snapChecked = false;
            prodBridge.RequestFacebookIdToken("dev-1", "Tester", r => { fbChecked = true; Assert.IsFalse(r.Success); });
            prodBridge.RequestSnapchatAuthToken("dev-1", "Tester", r => { snapChecked = true; Assert.IsFalse(r.Success); });
            Assert.IsTrue(fbChecked && snapChecked);
        }

        [Test]
        public void NativePlatformPostProcessors_InjectAndroidDeepLinksAndPreserveIosEntitlements()
        {
            // 1. Android Gradle post-processor must inject both App Links & inkclash:// idempotently
            const string sampleManifest =
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
                "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\" package=\"com.emperorsmartsolutions.nonogramduelstudio\">" +
                "<application><activity android:name=\"com.unity3d.player.UnityPlayerGameActivity\">" +
                "<intent-filter><action android:name=\"android.intent.action.MAIN\" /><category android:name=\"android.intent.category.LAUNCHER\" /></intent-filter>" +
                "</activity></application></manifest>";

            string once = InkClashAndroidPostProcess.InjectDeepLinkIntentFilters(sampleManifest);
            Assert.IsTrue(once.Contains("android:autoVerify=\"true\""), "Android App Links autoVerify must be injected");
            Assert.IsTrue(once.Contains("android:host=\"nonogram.emperorsmartsolutions.com\""), "Android App Links host nonogram.emperorsmartsolutions.com must be injected");
            Assert.IsTrue(once.Contains("android:pathPrefix=\"/r\""), "Android App Links /r prefix must be injected");
            Assert.IsTrue(once.Contains("android:scheme=\"inkclash\""), "Android custom scheme inkclash:// must be injected");

            // Idempotent: running twice must not duplicate intent-filters
            string twice = InkClashAndroidPostProcess.InjectDeepLinkIntentFilters(once);
            Assert.AreEqual(once, twice, "Android deep-link injection must be strictly idempotent");

            // 2. iOS PostProcess must persist pbx.WriteToFile BEFORE ProjectCapabilityManager writes entitlements
            string iosPostSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Editor", "InkClashIosPostProcess.cs"));
            int pbxWriteIdx = iosPostSrc.IndexOf("pbx.WriteToFile(projectPath)", StringComparison.Ordinal);
            int capCreateIdx = iosPostSrc.IndexOf("new ProjectCapabilityManager(", StringComparison.Ordinal);
            Assert.Greater(pbxWriteIdx, 0, "Expected pbx.WriteToFile(projectPath) in InkClashIosPostProcess.cs");
            Assert.Greater(capCreateIdx, pbxWriteIdx, "pbx.WriteToFile MUST run BEFORE ProjectCapabilityManager so entitlements are not overwritten!");

            // 3. AdaptiveMusicDirector routes cleanly to StudioAudioMixer AmbientMusic group
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/StudioAudioMixer.mixer");
            Assert.IsNotNull(mixer);
            var ambientGroups = mixer.FindMatchingGroups("AmbientMusic");
            Assert.Greater(ambientGroups.Length, 0);
            var go = new GameObject("TempMusicMixerTest");
            try
            {
                var dir = go.AddComponent<AdaptiveMusicDirector>();
                dir.SetMixerGroup(ambientGroups[0]);
                Assert.AreEqual(ambientGroups[0], dir.OutputMixerGroup);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PixarHeroStagesAndSagaMap_ReplacePrimitivesAndEliminateDuplicateRosterSelectors()
        {
            NonogramStudioSceneBuilder.BuildFullGameScene();
            var app = UnityEngine.Object.FindFirstObjectByType<NonogramStudioApp>();
            Assert.IsNotNull(app, "NonogramStudioApp missing in built scene!");

            // Pixar 3D Figurine Stage Actors & Illustrated Diorama Saga Map MUST be wired
            Assert.IsNotNull(app.lobbyHeroActor, "Lobby must use Pixar CharacterStageActor!");
            Assert.IsNotNull(app.rosterHeroActor, "Heroes Showcase must use Pixar CharacterStageActor!");
            Assert.IsNotNull(app.victoryHeroActor, "Victory Podium must use Pixar CharacterStageActor!");
            Assert.IsNotNull(app.sagaMapContent, "Saga Map must use Illustrated Kyoto Diorama ScrollRect!");
            Assert.IsNotNull(app.rosterStageTouchZone, "Heroes Showcase must wire interactive drag-tilt/swipe touch zone!");

            // Primitive 3D sphere viewports & duplicate selector buttons MUST be absent
            Assert.IsNull(app.homeWorld3DViewport, "Primitive 3D Home courtyard viewport must be disabled!");
            Assert.IsNull(app.rosterViewportImage, "Primitive 3D Roster turntable viewport must be disabled!");
            Assert.IsNull(app.victoryHero3DViewport, "Primitive 3D Victory viewport must be disabled!");
            Assert.IsNull(app.sagaWorld3D, "Primitive 3D Saga sphere world must be disabled!");
            Assert.IsNull(app.rosterPrevButton, "Duplicate < arrow button must be removed from Heroes Showcase!");
            Assert.IsNull(app.rosterNextButton, "Duplicate > arrow button must be removed from Heroes Showcase!");
            Assert.IsNull(app.rosterSpin360Button, "Obsolete 360 button must be removed from Heroes Showcase!");

            // Illustrated backdrops & Kyoto diorama maps must all load cleanly as Sprites
            Assert.IsNotNull(Resources.Load<Sprite>("Art/Stages/stage_home_hub_bg"), "Missing stage_home_hub_bg Sprite");
            Assert.IsNotNull(Resources.Load<Sprite>("Art/Stages/stage_hero_dojo_bg"), "Missing stage_hero_dojo_bg Sprite");
            Assert.IsNotNull(Resources.Load<Sprite>("Art/Maps/map_ch1_kyoto_bamboo"), "Missing map_ch1_kyoto_bamboo Sprite");
            Assert.IsNotNull(Resources.Load<Sprite>("Art/Maps/map_ch2_sakura_river"), "Missing map_ch2_sakura_river Sprite");
            Assert.IsNotNull(Resources.Load<Sprite>("Art/Maps/map_ch3_golden_temple"), "Missing map_ch3_golden_temple Sprite");
        }

        [Test]
        public void AndroidReleaseV227_ManifestGameActivity_ProductionAdMob_UnityFallback_MandatoryUpdate_AndIconsPresent()
        {
            Assert.AreEqual("2.2.8", InkClashBuildConfig.AndroidVersionName);
            Assert.AreEqual(13, InkClashBuildConfig.CurrentAndroidVersionCode);
            Assert.AreEqual("inkclash_001", InkClashBuildConfig.PlatformGameId);
            Assert.IsTrue(InkClashBuildConfig.AdsEnabledInRelease, "v2.2.7 ships with UX-safe Play-linked production AdMob + Unity Ads fallback enabled.");
            Assert.AreEqual("ca-app-pub-9661048212416719~1335674414", InkClashBuildConfig.AndroidAdMobAppId);
            Assert.AreEqual("ca-app-pub-9661048212416719/2075703147", InkClashBuildConfig.AndroidBannerUnitId);
            Assert.AreEqual("ca-app-pub-9661048212416719/8462303044", InkClashBuildConfig.AndroidInterstitialUnitId);
            Assert.AreEqual("ca-app-pub-9661048212416719/6957649683", InkClashBuildConfig.AndroidRewardedUnitId);
            Assert.AreEqual("ca-app-pub-9661048212416719/5644568015", InkClashBuildConfig.AndroidAppOpenUnitId);
            Assert.AreEqual("800543724", InkClashBuildConfig.AndroidUnityAdsGameId);
            Assert.AreEqual("BP_Banner_Android", InkClashBuildConfig.AndroidUnityAdsBannerPlacement);
            Assert.AreEqual("BP_Interstitial_Android", InkClashBuildConfig.AndroidUnityAdsInterstitialPlacement);
            Assert.AreEqual("BP_Rewarded_Android", InkClashBuildConfig.AndroidUnityAdsRewardedPlacement);
            Assert.AreEqual("https://nonogram.emperorsmartsolutions.com", InkClashBuildConfig.ProductionApiHost);
            Assert.IsFalse(InkClashBuildConfig.AndroidBannerUnitId.Contains("3940256099942544"));
            Assert.IsFalse(InkClashBuildConfig.AndroidInterstitialUnitId.Contains("3940256099942544"));
            Assert.IsFalse(InkClashBuildConfig.AndroidRewardedUnitId.Contains("3940256099942544"));
            Assert.IsFalse(InkClashBuildConfig.AndroidAppOpenUnitId.Contains("3940256099942544"));

            // Verify AdMobManager accepts InkClash AdMob + Unity Ads fallback configuration cleanly
            var adGo = new GameObject("InkClashAdMobTest");
            try
            {
                var adMob = adGo.AddComponent<Emperor.Core.AdMobManager>();
                adMob.ConfigureProductionUnitIds(
                    InkClashBuildConfig.AndroidBannerUnitId,
                    InkClashBuildConfig.AndroidInterstitialUnitId,
                    InkClashBuildConfig.AndroidRewardedUnitId,
                    InkClashBuildConfig.AndroidAppOpenUnitId);
                adMob.ConfigureUnityAdsFallback(
                    InkClashBuildConfig.AndroidUnityAdsGameId,
                    InkClashBuildConfig.AndroidUnityAdsBannerPlacement,
                    InkClashBuildConfig.AndroidUnityAdsInterstitialPlacement,
                    InkClashBuildConfig.AndroidUnityAdsRewardedPlacement);
                Assert.IsTrue(adMob.HasUnityAdsFallbackConfigured);
                Assert.AreEqual("800543724", adMob.UnityGameId);
                Assert.AreEqual("BP_Banner_Android", adMob.UnityBannerPlacement);
                Assert.AreEqual("BP_Interstitial_Android", adMob.UnityInterstitialPlacement);
                Assert.AreEqual("BP_Rewarded_Android", adMob.UnityRewardedPlacement);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(adGo);
            }

            // Pre-build hard guards must pass cleanly
            NonogramAndroidBuilder.ValidateAndroidManifestOrThrow();
            NonogramAndroidBuilder.ValidateShadersNotUrpLockedOrThrow();

            string manifestPath = Path.Combine(Application.dataPath, "Plugins", "Android", "AndroidManifest.xml");
            string xml = File.ReadAllText(manifestPath);
            Assert.IsTrue(xml.Contains("android:theme=\"@style/BaseUnityGameActivityTheme\""), "Unity 6 GameActivity theme required");
            Assert.IsTrue(xml.Contains("android:value=\"game\""), "Unity 6 lib_name=game required");
            Assert.IsTrue(xml.Contains(InkClashBuildConfig.AndroidAdMobAppId), "Production AdMob APPLICATION_ID required");
            Assert.IsTrue(xml.Contains("com.google.android.gms.permission.AD_ID"), "AD_ID permission required for AdMob");
            Assert.IsTrue(xml.Contains("android.permission.POST_NOTIFICATIONS"), "POST_NOTIFICATIONS permission required");
            Assert.IsTrue(xml.Contains("firebase_messaging_installation_id_enabled"), "Firebase FID mode required");
            Assert.IsTrue(xml.Contains("emperor_duel_alerts"), "Branded InkClash notification channel must stay preserved");
            Assert.IsTrue(xml.Contains("com.ess.notifications.ESSFirebaseMessagingService"), "ESSFirebaseMessagingService required");
            Assert.IsFalse(xml.Contains("tools:node=\"remove\""), "v2.2.7 with Ads ON must not strip AD_ID or MobileAdsInitProvider");
            Assert.IsFalse(xml.Contains("ca-app-pub-3940256099942544"), "Google Test AdMob ID must never appear in AndroidManifest.xml");

            string mainGradlePath = Path.Combine(Application.dataPath, "Plugins", "Android", "mainTemplate.gradle");
            string gradle = File.ReadAllText(mainGradlePath);
            Assert.IsTrue(gradle.Contains("com.google.android.gms:play-services-ads:25.5.0"), "AdMob SDK 25.5.0 required for Unity Mediation 4.22.0.0 parity");
            Assert.IsTrue(gradle.Contains("com.google.android.ump:user-messaging-platform:3.1.0"), "UMP SDK 3.1.0 required");
            Assert.IsTrue(gradle.Contains("com.unity3d.ads:unity-ads:4.22.0"), "Unity Ads SDK 4.22.0 required for fallback waterfall & bidding");
            Assert.IsTrue(gradle.Contains("com.google.ads.mediation:unity:4.22.0.0"), "Google AdMob Unity Mediation Adapter 4.22.0.0 required");
            Assert.IsTrue(gradle.Contains("com.google.android.play:app-update:2.1.0"), "Google Play In-App Updates SDK 2.1.0 required for mandatory updates");
            Assert.IsTrue(gradle.Contains("com.google.firebase:firebase-bom:35.3.0"), "Firebase BoM 35.3.0 required");
            Assert.IsTrue(gradle.Contains("com.google.firebase:firebase-messaging"), "Firebase Messaging required");
            Assert.IsTrue(gradle.Contains("com.google.firebase:firebase-analytics"), "Firebase Google Analytics required");
            Assert.IsTrue(gradle.Contains("com.google.firebase:firebase-appcheck-playintegrity"), "Play Integrity App Check required");

            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Plugins", "Android", "InkClashPlayUpdateBridge.java")), "Native Play update bridge required");
            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Art", "AppIcon", "inkclash_launcher_icon_512.png")));
            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Art", "AppIcon", "inkclash_adaptive_bg_432.png")));
            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Art", "AppIcon", "inkclash_adaptive_fg_432.png")));
        }

        [Test]
        public void FirebaseAnalytics_BridgeGradleAndSanitizers_AreConsistentAndPiiSafe()
        {
            // Ad event mapping distinguishes AdMob vs Unity Ads cleanly
            Assert.AreEqual("ad_impression", InkClashAnalytics.MapAdEventName("AD_IMPRESSION"));
            Assert.AreEqual("inkclash_ad_rewarded", InkClashAnalytics.MapAdEventName("AD_REWARDED_COMPLETE"));
            Assert.AreEqual("{\"ad_platform\":\"unity_ads\",\"placement\":\"daily_2x_claim\"}",
                InkClashAnalytics.BuildAdEventJson("AD_REWARDED_COMPLETE", "unity_ads:daily_2x_claim"));
            Assert.AreEqual("{\"ad_platform\":\"admob\",\"ad_format\":\"interstitial\"}",
                InkClashAnalytics.BuildAdEventJson("AD_IMPRESSION", "interstitial"));

            // Firebase name rules: lowercase, [a-z0-9_], <= 40 chars, must not start with a digit
            Assert.AreEqual("rewarded_coin_rescue", InkClashAnalytics.SanitizeIdentifier("Rewarded-Coin Rescue!", "fallback"));
            Assert.IsTrue(InkClashAnalytics.SanitizeIdentifier("9_starts_with_digit", "fallback").StartsWith("e"));
            Assert.LessOrEqual(InkClashAnalytics.SanitizeIdentifier(new string('a', 60), "fallback").Length, 40);
            Assert.AreEqual("fallback", InkClashAnalytics.SanitizeIdentifier("   ", "fallback"));
            Assert.AreEqual("drop", InkClashAnalytics.SanitizeIdentifier("\"};drop", "guest"), "JSON-breaking characters must be stripped");

            string start = InkClashAnalytics.BuildMatchStartJson("Online Ranked", 10);
            Assert.AreEqual("{\"mode\":\"online_ranked\",\"puzzle_size\":10}", start);
            string done = InkClashAnalytics.BuildMatchCompleteJson("saga", 5, true, 18, -5, float.NaN, 2);
            StringAssert.Contains("\"won\":1", done);
            StringAssert.Contains("\"coins_won\":0", done);
            StringAssert.Contains("\"solve_sec\":0", done);
            StringAssert.Contains("\"elo_delta\":18", done);

            // Native bridge, Gradle templates, and C# bridge class name stay in sync
            string androidDir = Path.Combine(Application.dataPath, "Plugins", "Android");
            string bridgeJava = File.ReadAllText(Path.Combine(androidDir, "InkClashFirebaseAnalyticsBridge.java"));
            Assert.IsTrue(bridgeJava.Contains("package com.emperorsmartsolutions.nonogramduelstudio;"));
            Assert.IsTrue(bridgeJava.Contains("FirebaseAnalytics.getInstance"));
            Assert.IsTrue(bridgeJava.Contains("EXECUTOR"), "Analytics calls must run off the UI/Unity thread.");
            Assert.AreEqual("com.emperorsmartsolutions.nonogramduelstudio.InkClashFirebaseAnalyticsBridge", InkClashAnalytics.BridgeClass);
            Assert.IsTrue(File.ReadAllText(Path.Combine(androidDir, "launcherTemplate.gradle")).Contains("com.google.gms.google-services"));
            NonogramAndroidBuilder.ValidateSdkStackGradleOrThrow();

            // App hooks wired (session, ads, match, login)
            string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "NonogramStudioApp.cs"));
            StringAssert.Contains("InkClashAnalytics.LogSessionStart(", appSrc);
            StringAssert.Contains("InkClashAnalytics.LogAdEvent(evType, fmt)", appSrc);
            StringAssert.Contains("InkClashAnalytics.LogMatchStart(", appSrc);
            StringAssert.Contains("InkClashAnalytics.LogMatchComplete(", appSrc);
            StringAssert.Contains("InkClashAnalytics.LogSocialLogin(", appSrc);
        }

        [Test]
        public void MandatoryUpdateController_DualTrigger_DecisionAndJsonParsing_WorksCleanly()
        {
            Assert.IsFalse(InkClashMandatoryUpdateController.ShouldEnforceMandatoryUpdate(false, 12, 0, false));
            Assert.IsFalse(InkClashMandatoryUpdateController.ShouldEnforceMandatoryUpdate(true, 12, 12, false));
            Assert.IsTrue(InkClashMandatoryUpdateController.ShouldEnforceMandatoryUpdate(true, 12, 13, false));
            Assert.IsTrue(InkClashMandatoryUpdateController.ShouldEnforceMandatoryUpdate(false, 12, 0, true));
            Assert.AreEqual(
                "https://play.google.com/store/apps/details?id=com.emperorsmartsolutions.nonogramduelstudio",
                InkClashMandatoryUpdateController.BuildAndroidStoreFallbackUrl("com.emperorsmartsolutions.nonogramduelstudio"));

            var go = new GameObject("MandatoryUpdateUnitTest");
            try
            {
                var ctrl = go.AddComponent<InkClashMandatoryUpdateController>();
                string observedLabel = null;
                ctrl.OnMandatoryUpdateRequired += lbl => observedLabel = lbl;

                // Same version code must NOT block
                ctrl.ApplyNativeCheckJson("{\"updateAvailable\":true,\"availableVersionCode\":12,\"immediateAllowed\":true,\"inProgress\":false}", 12);
                Assert.IsFalse(ctrl.IsMandatoryUpdateRequired);
                Assert.IsNull(observedLabel);

                // Higher Play Store versionCode MUST trigger mandatory update
                ctrl.ApplyNativeCheckJson("{\"updateAvailable\":true,\"availableVersionCode\":13,\"immediateAllowed\":true,\"inProgress\":false}", 12);
                Assert.IsTrue(ctrl.IsMandatoryUpdateRequired);
                Assert.AreEqual(13, ctrl.AvailablePlayVersionCode);
                Assert.IsTrue(ctrl.PlayImmediateUpdateAllowed);
                Assert.AreEqual("Build 13", observedLabel);

                // Malformed JSON must not throw or crash
                ctrl.ApplyNativeCheckJson("{invalid-json", 12);
                Assert.IsTrue(ctrl.IsMandatoryUpdateRequired);

                // Offline/API error MUST NEVER clear an active mandatory update (no airplane-mode bypass)
                int clearedCount = 0;
                ctrl.OnMandatoryUpdateCleared += () => clearedCount++;
                ctrl.ApplyNativeCheckJson("{\"status\":\"error\",\"installedVersionCode\":12,\"updateAvailable\":false,\"availableVersionCode\":0}", 12);
                Assert.IsTrue(ctrl.IsMandatoryUpdateRequired);
                Assert.AreEqual(0, clearedCount);

                // Runtime installedVersionCode from PackageManager overrides stale compile-time fallback
                ctrl.ApplyNativeCheckJson("{\"status\":\"available\",\"installedVersionCode\":11,\"updateAvailable\":true,\"availableVersionCode\":12,\"immediateAllowed\":true,\"inProgress\":false}", 12);
                Assert.IsTrue(ctrl.IsMandatoryUpdateRequired);
                Assert.AreEqual(11, ctrl.InstalledPlayVersionCode);
                Assert.AreEqual(12, ctrl.AvailablePlayVersionCode);

                // Explicit Play Store UPDATE_NOT_AVAILABLE ("none") unlocks a Play-only block cleanly
                ctrl.ApplyNativeCheckJson("{\"status\":\"none\",\"installedVersionCode\":12,\"updateAvailable\":false,\"availableVersionCode\":0}", 12);
                Assert.IsFalse(ctrl.IsMandatoryUpdateRequired);
                Assert.AreEqual(1, clearedCount);

                // Native bridge & app UI lock invariants
                string bridgeJava = File.ReadAllText(Path.Combine(Application.dataPath, "Plugins", "Android", "InkClashPlayUpdateBridge.java"));
                StringAssert.Contains("getLongVersionCode", bridgeJava);
                StringAssert.Contains("\"installedVersionCode\"", bridgeJava);
                StringAssert.Contains("\"status\"", bridgeJava);
                StringAssert.Contains("sLatestUpdateInfo = null;", bridgeJava);
                StringAssert.Contains("market://details?id=", bridgeJava);
                StringAssert.Contains("https://play.google.com/store/apps/details?id=", bridgeJava);
                StringAssert.Contains("finishAndRemoveTask", bridgeJava);

                string appSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "NonogramStudioApp.cs"));
                StringAssert.Contains("\"UPDATE NOW\"", appSrc);
                StringAssert.Contains("\"CANCEL / EXIT\"", appSrc);
                StringAssert.Contains("OnMandatoryUpdateCleared", appSrc);
                StringAssert.Contains("KeyCode.Escape", appSrc);
                StringAssert.Contains("IsMandatoryUpdateBlocking", appSrc);

                // Server minBinaryVersion trigger must stay blocked even if Play reports "none"
                var go2 = new GameObject("MandatoryUpdateServerTest");
                try
                {
                    var ctrl2 = go2.AddComponent<InkClashMandatoryUpdateController>();
                    string srvLabel = null;
                    ctrl2.OnMandatoryUpdateRequired += lbl => srvLabel = lbl;
                    ctrl2.NotifyServerUpdateRequired("2.3.0");
                    Assert.IsTrue(ctrl2.IsMandatoryUpdateRequired);
                    Assert.AreEqual("v2.3.0", srvLabel);
                    ctrl2.ApplyNativeCheckJson("{\"status\":\"none\",\"installedVersionCode\":12,\"updateAvailable\":false,\"availableVersionCode\":0}", 12);
                    Assert.IsTrue(ctrl2.IsMandatoryUpdateRequired, "Play 'none' must not clear a server-enforced minBinaryVersion gate.");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go2);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void IosAppStoreV10_Compliance_PrivacyInfo_AdMob_UnityFallback_AndOpaqueIcon()
        {
            Assert.AreEqual("1.0", InkClashBuildConfig.IosVersionName);
            Assert.AreEqual(1, InkClashBuildConfig.CurrentIosBuildNumber);
            Assert.AreEqual("6849505401", InkClashBuildConfig.IosAppStoreId);
            Assert.AreEqual("ca-app-pub-9661048212416719~3290244711", InkClashBuildConfig.IosAdMobAppId);
            Assert.AreEqual("ca-app-pub-9661048212416719/8350999701", InkClashBuildConfig.IosBannerUnitId);
            Assert.AreEqual("ca-app-pub-9661048212416719/1569968934", InkClashBuildConfig.IosInterstitialUnitId);
            Assert.AreEqual("ca-app-pub-9661048212416719/9014857456", InkClashBuildConfig.IosRewardedUnitId);
            Assert.AreEqual("ca-app-pub-9661048212416719/4004560581", InkClashBuildConfig.IosAppOpenUnitId);
            Assert.AreEqual("800543768", InkClashBuildConfig.IosUnityAdsGameId);
            Assert.AreEqual("BP_Banner_iOS", InkClashBuildConfig.IosUnityAdsBannerPlacement);
            Assert.AreEqual("BP_Interstitial_iOS", InkClashBuildConfig.IosUnityAdsInterstitialPlacement);
            Assert.AreEqual("BP_Rewarded_iOS", InkClashBuildConfig.IosUnityAdsRewardedPlacement);

            InkClashIosPostProcess.ValidateIosComplianceOrThrow();
        }
    }
}
