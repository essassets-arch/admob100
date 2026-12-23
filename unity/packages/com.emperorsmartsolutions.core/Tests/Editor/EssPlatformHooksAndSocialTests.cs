using System;
using NUnit.Framework;
using UnityEngine;

namespace Emperor.Core.Tests
{
    public class EssPlatformHooksAndSocialTests
    {
        [Test]
        public void DailyLuckySpinner_HonorsFreeAndRewardedDailyCaps()
        {
            var now = new DateTime(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc);
            var hooks = new EssDailyHooksController(null, now);

            Assert.IsTrue(hooks.CanSpinFreeToday(now));
            var free1 = hooks.SpinLuckyWheel(now, viaRewardedAd: false, deterministicRoll: 5);
            Assert.IsTrue(free1.Spun);
            Assert.IsFalse(hooks.CanSpinFreeToday(now));
            Assert.Greater(free1.CoinsAwarded, 0);

            var free2 = hooks.SpinLuckyWheel(now.AddMinutes(5), viaRewardedAd: false, deterministicRoll: 15);
            Assert.IsFalse(free2.Spun);
            Assert.AreEqual("FREE_SPIN_ALREADY_USED_TODAY", free2.RejectReason);

            var ad1 = hooks.SpinLuckyWheel(now.AddMinutes(10), viaRewardedAd: true, deterministicRoll: 99);
            Assert.IsTrue(ad1.Spun);
            Assert.AreEqual(1500, ad1.CoinsAwarded);
            Assert.AreEqual(1, ad1.GoldenKeysAwarded);
            Assert.AreEqual(1, hooks.State.goldenKeys);

            var ad2 = hooks.SpinLuckyWheel(now.AddMinutes(15), viaRewardedAd: true, deterministicRoll: 40);
            Assert.IsTrue(ad2.Spun);
            Assert.AreEqual(0, hooks.RemainingRewardedSpinsToday(now.AddMinutes(15)));

            var ad3 = hooks.SpinLuckyWheel(now.AddMinutes(20), viaRewardedAd: true, deterministicRoll: 40);
            Assert.IsFalse(ad3.Spun);
            Assert.AreEqual("DAILY_REWARDED_SPIN_LIMIT_REACHED", ad3.RejectReason);
        }

        [Test]
        public void TimedCoinBucket_AccruesOver3Point5HoursAndSupports2xRewardedBoost()
        {
            var start = new DateTime(2026, 11, 29, 6, 0, 0, DateTimeKind.Utc);
            var save = new EssDailyHooksSaveData { coinBucketStartedUtc = start.ToString("O") };
            var hooks = new EssDailyHooksController(save, start) { BucketCapacityCoins = 600 };

            var half = hooks.GetCoinBucketSnapshot(start.AddSeconds(EssDailyHooksController.DefaultBucketFillDurationSec / 2));
            Assert.AreEqual(0.5f, half.FillRatio, 0.01f);
            Assert.AreEqual(300, half.AccumulatedCoins);
            Assert.IsFalse(half.IsFull);

            var fullAt = start.AddSeconds(EssDailyHooksController.DefaultBucketFillDurationSec);
            var full = hooks.GetCoinBucketSnapshot(fullAt);
            Assert.IsTrue(full.IsFull);
            Assert.AreEqual(600, full.AccumulatedCoins);

            var claim2x = hooks.ClaimCoinBucket(fullAt, doubledViaRewardedAd: true);
            Assert.IsTrue(claim2x.Claimed);
            Assert.AreEqual(1200, claim2x.CoinsAwarded);
            Assert.IsTrue(claim2x.DoubledViaRewardedAd);

            var immediateRetry = hooks.ClaimCoinBucket(fullAt.AddSeconds(30), doubledViaRewardedAd: false);
            Assert.IsFalse(immediateRetry.Claimed);
            Assert.AreEqual("BUCKET_MIN_25_COINS_REQUIRED", immediateRetry.RejectReason);
        }

        [Test]
        public void OfflineVsOnlineAntiCheatSplit_AwardsZeroCoinsKeysTrophiesOfflineAndCapsPracticeXp()
        {
            var now = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);
            var hooks = new EssDailyHooksController(null, now) { DailyOfflineXpCap = 100 };

            var r1 = hooks.RecordOfflinePracticeMatch(now, requestedXp: 60);
            Assert.AreEqual(60, r1.AwardedXp);
            Assert.AreEqual(0, r1.CoinsAwarded);
            Assert.AreEqual(0, r1.TrophiesAwarded);
            Assert.AreEqual(0, r1.GoldenKeysAwarded);
            Assert.IsFalse(r1.CapReached);

            var r2 = hooks.RecordOfflinePracticeMatch(now.AddMinutes(5), requestedXp: 60);
            Assert.AreEqual(40, r2.AwardedXp);
            Assert.IsTrue(r2.CapReached);

            var r3 = hooks.RecordOfflinePracticeMatch(now.AddMinutes(10), requestedXp: 60);
            Assert.AreEqual(0, r3.AwardedXp);

            // Online matches ONLY earn Golden Keys toward the 10-Key Golden Vault Chest
            for (int k = 1; k < EssDailyHooksController.GoldenKeysPerVaultChest; k++)
            {
                Assert.IsFalse(hooks.AwardOnlineMatchGoldenKey(out int count));
                Assert.AreEqual(k, count);
            }
            Assert.IsTrue(hooks.AwardOnlineMatchGoldenKey(out int fullCount));
            Assert.AreEqual(EssDailyHooksController.GoldenKeysPerVaultChest, fullCount);

            Assert.IsTrue(hooks.TryOpenGoldenKeyVault(out int coins, out int xp));
            Assert.AreEqual(850, coins);
            Assert.AreEqual(220, xp);
            Assert.AreEqual(0, hooks.State.goldenKeys);
        }

        [Test]
        public void UniversalSocialChatEngine_BlocksMultiLangAbuseUpiEnforcesRateLimitsAndKillSwitch()
        {
            var social = new EssSocialChatEngine("carrom_clash_021");

            Assert.AreEqual(EssChatModerationDecision.Block, EssSocialChatEngine.ModerateMessage("pay 500 to scammer@okaxis").Decision);
            Assert.AreEqual(EssChatModerationDecision.Block, EssSocialChatEngine.ModerateMessage("whatsapp me +91 9876543210").Decision);
            Assert.AreEqual(EssChatModerationDecision.Block, EssSocialChatEngine.ModerateMessage("abe chutiya bot").Decision);
            Assert.AreEqual(EssChatModerationDecision.Block, EssSocialChatEngine.ModerateMessage("visit https://bad-cheat.xyz").Decision);
            Assert.AreEqual(EssChatModerationDecision.Allow, EssSocialChatEngine.ModerateMessage("Nice rebound shot!").Decision);

            // 4 msgs / 10s rate limit
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(social.TryPrepareChatSend($"Shot {i}", isQuickPreset: false, 100.0 + i * 0.5, out _, out _));
            }
            Assert.IsFalse(social.TryPrepareChatSend("Spam 5", false, 103.0, out _, out string rlReason));
            Assert.AreEqual("RATE_LIMITED_4_PER_10S", rlReason);

            // Audio 4s cooldown + Admin Global Kill-Switch
            Assert.IsTrue(social.TryTriggerAudioMeme("meme_rani_to_pappa_ni", 200.0, out var slot, out _));
            Assert.AreEqual("Rani to Pappa ni!", slot.title);
            Assert.IsFalse(social.TryTriggerAudioMeme("meme_jordaar_shot", 202.0, out _, out string cdReason));
            Assert.AreEqual("AUDIO_COOLDOWN_4S", cdReason);

            social.GlobalAudioKillSwitch = true;
            Assert.IsFalse(social.TryTriggerAudioMeme("meme_jordaar_shot", 210.0, out _, out string ksReason));
            Assert.AreEqual("GLOBAL_AUDIO_KILL_SWITCH_ACTIVE", ksReason);

            // Under-13 Safe Chat blocks free text, permits quick presets
            social.IsUnder13SafeChat = true;
            Assert.IsFalse(social.TryPrepareChatSend("Hello free text", false, 300.0, out _, out string u13Reason));
            Assert.AreEqual("UNDER_13_QUICK_CHAT_ONLY", u13Reason);
            Assert.IsTrue(social.TryPrepareChatSend("Nice Cut!", true, 301.0, out _, out _));

            // 1-tap Mute + 15-msg Report Snapshot
            social.RecordEntry("u1", "Rohan", "Good shot", "chat");
            Assert.IsTrue(social.ToggleMuteSender("u2"));
            social.RecordEntry("u2", "MutedRival", "Should be hidden", "chat");
            var report = social.BuildReportSnapshot("CAR-9K4P", "u2", "harassment");
            Assert.AreEqual(1, report.last15Messages.Count);
        }

        [Test]
        public void AdMobManager_RemotePlacementMatrix_EnforcesKillSwitchCapsAndBannerLock()
        {
            var go = new GameObject("TestAdMobMatrix");
            try
            {
                var mgr = go.AddComponent<AdMobManager>();
                mgr.InitializeConsentAndPreload();

                var policy = new EssRemoteAdMobPolicyDto
                {
                    enabled = true,
                    adFreeFirstNGames = 3,
                    interstitialCooldownSec = 180,
                    interstitialEveryNMatches = 2,
                    maxInterstitialsPerSession = 5,
                    suppressInterstitialAfterRewardedSec = 120,
                    bannerInGameplay = true, // Must be forcibly ignored and kept FALSE!
                    bannerAllowedScreens = new[] { "LOBBY" },
                    appOpenCooldownHours = 4,
                    skipAppOpenOnFirstLaunch = true,
                    placements = new[]
                    {
                        new EssRemoteAdPlacementDto { id = "lobby_banner", enabled = true, format = "banner" },
                        new EssRemoteAdPlacementDto { id = "rewarded_double_coins", enabled = false, format = "rewarded", dailyCap = 2 },
                        new EssRemoteAdPlacementDto { id = "rewarded_daily_spin", enabled = true, format = "rewarded", dailyCap = 1 }
                    }
                };
                mgr.ApplyRemotePolicy(policy);

                Assert.IsTrue(mgr.IsLobbyBannerVisible, "Lobby banner should show on LOBBY screen.");
                mgr.SetScreenContext(EssAdScreen.Shop);
                Assert.IsFalse(mgr.IsLobbyBannerVisible, "SHOP is not in bannerAllowedScreens.");
                mgr.SetScreenContext(EssAdScreen.Gameplay);
                Assert.IsFalse(mgr.IsLobbyBannerVisible, "Gameplay banner MUST remain hard-locked false.");
                mgr.SetBannerAtTop(true);
                Assert.IsTrue(mgr.BannerAtTop);
                Assert.IsFalse(mgr.IsLobbyBannerVisible, "Gameplay banner MUST stay false even when BannerAtTop is true.");
                mgr.SetBannerAtTop(false);
                mgr.SetScreenContext(EssAdScreen.Lobby);
                Assert.IsTrue(mgr.IsLobbyBannerVisible);

                // Per-placement ON/OFF & daily cap enforcement
                Assert.IsFalse(mgr.IsPlacementEnabled("rewarded_double_coins"), "Disabled placement must stay off.");
                Assert.IsTrue(mgr.IsPlacementEnabled("rewarded_daily_spin"));
                bool rewardedEarned = false;
                mgr.ShowRewardedPlacement("rewarded_daily_spin", "u1", ok => rewardedEarned = ok);
                Assert.IsTrue(rewardedEarned, "Editor dev mode should simulate enabled rewarded placement.");
                Assert.IsFalse(mgr.IsPlacementEnabled("rewarded_daily_spin"), "Daily cap of 1 must block second spin.");

                // Master emergency kill-switch disables ALL placements & banners immediately
                policy.enabled = false;
                mgr.ApplyRemotePolicy(policy);
                Assert.IsFalse(mgr.AdsEnabled);
                Assert.IsFalse(mgr.IsLobbyBannerVisible);
                Assert.IsFalse(mgr.IsPlacementEnabled("lobby_banner"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PublisherControlCenterEnvelope_VerifiesSignatureResolvesPlatformIdsAndLocksGameplayBanner()
        {
            const string pubKeyRawBase64 = "iZaXKGEwWTRbQHKRHYHlpPz/qYuPU8G8R04uB4YEu6o=";
            const string signedEnvelope = @"{""gameId"":""5b1dbf90-f238-422f-86b2-fcbed9546926"",""gameKey"":""flipora-classic-card-game"",""versionNumber"":""4"",""payloadSha256"":""628a76aa2ede146da1c9ffba43a54e8dcf6d333b59c16069d0a6184716d630a6"",""signingKeyId"":""test-key-1"",""signatureEd25519"":""KBHA4rjC62CcE288J2HAcRShu3iVx5dII7dfcayWLTkcbEtsnUTDZvCZPk8vYfUnRpqU3hZanmjIvKHgFStODA=="",""expiresAt"":""2030-01-01T00:00:00.000Z"",""canonicalPayload"":""{\""schemaVersion\"":1,\""gameKey\"":\""flipora-classic-card-game\"",\""gameId\"":\""5b1dbf90-f238-422f-86b2-fcbed9546926\"",\""adsEnabled\"":true,\""killSwitchActive\"":false,\""policy\"":{\""cooldownSeconds\"":150,\""interstitialIntervalRounds\"":4,\""sessionCap\"":6,\""gameplayBannerLocked\"":true},\""placements\"":{\""reward_double_coins\"":{\""format\"":\""REWARDED\"",\""enabled\"":true,\""gameplayBannerLocked\"":false,\""adUnitId\"":\""ca-app-pub-9661048212416719/1111111111\"",\""androidAdUnitId\"":\""ca-app-pub-9661048212416719/1111111111\"",\""iosAdUnitId\"":\""ca-app-pub-9661048212416719/2222222222\"",\""rewardItem\"":\""coins\"",\""rewardAmount\"":50,\""cooldownSeconds\"":60,\""maxPerSession\"":5,\""dailyCap\"":5},\""gameplay_banner\"":{\""format\"":\""BANNER\"",\""enabled\"":true,\""gameplayBannerLocked\"":true,\""androidAdUnitId\"":\""ca-app-pub-9661048212416719/3333333333\"",\""iosAdUnitId\"":\""ca-app-pub-9661048212416719/4444444444\"",\""cooldownSeconds\"":60,\""maxPerSession\"":5,\""dailyCap\"":5}},\""liveOps\"":{\""maintenanceMode\"":false,\""coinMultiplier\"":1.5,\""botWaitSeconds\"":6,\""inGameAnnouncement\"":\""Flipora Live!\""}}""}";

            // Valid Ed25519 signature + SHA-256 + gameKey succeeds
            bool ok = EssPublisherBootstrapParser.TryParseSignedBootstrap(
                signedEnvelope,
                "flipora-classic-card-game",
                pubKeyRawBase64,
                minAcceptedVersion: 1,
                utcNow: new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc),
                out EssRemoteBootstrapDto dto,
                out string ackStatus,
                out string errorReason);
            Assert.IsTrue(ok, $"Expected valid bootstrap parse, got {ackStatus}:{errorReason}");
            Assert.AreEqual("APPLIED", ackStatus);
            Assert.AreEqual(4L, dto.versionNumber);

            // Monotonic downgrade attack must be rejected
            bool downgraded = EssPublisherBootstrapParser.TryParseSignedBootstrap(
                signedEnvelope,
                "flipora-classic-card-game",
                pubKeyRawBase64,
                minAcceptedVersion: 5,
                utcNow: new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc),
                out _,
                out string dgAck,
                out string dgErr);
            Assert.IsFalse(downgraded);
            Assert.AreEqual("REJECTED_SCHEMA", dgAck);
            Assert.AreEqual("DOWNGRADE_REJECTED", dgErr);

            // Wrong public key / signature mismatch must be rejected
            bool badSig = EssPublisherBootstrapParser.TryParseSignedBootstrap(
                signedEnvelope,
                "flipora-classic-card-game",
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=",
                minAcceptedVersion: 1,
                utcNow: new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc),
                out _,
                out string sigAck,
                out _);
            Assert.IsFalse(badSig);
            Assert.AreEqual("REJECTED_SIGNATURE", sigAck);

            var go = new GameObject("TestPublisherAdMobMgr");
            try
            {
                var mgr = go.AddComponent<AdMobManager>();
                mgr.ApplyRemotePolicy(dto.admob);

                Assert.IsTrue(mgr.IsPlacementEnabled("reward_double_coins"));
                Assert.AreEqual("ca-app-pub-9661048212416719/1111111111", mgr.ResolveRawPlacementProdId("reward_double_coins", "REWARDED", useIos: false));
                Assert.AreEqual("ca-app-pub-9661048212416719/2222222222", mgr.ResolveRawPlacementProdId("reward_double_coins", "REWARDED", useIos: true));

                // Tampered gameplay_banner (enabled: true in JSON) MUST remain blocked
                Assert.IsFalse(mgr.IsPlacementEnabled("gameplay_banner"));
                mgr.SetScreenContext(EssAdScreen.Gameplay);
                Assert.IsFalse(mgr.IsLobbyBannerVisible);

                // In Editor/Debug, safe test unit ID is always enforced even when production ID is loaded
                Assert.AreEqual(AdMobManager.AndroidTestRewardedId, mgr.ResolvePlacementUnitId("reward_double_coins", "REWARDED", forceIosPlatform: false));
                Assert.AreEqual(AdMobManager.IosTestRewardedId, mgr.ResolvePlacementUnitId("reward_double_coins", "REWARDED", forceIosPlatform: true));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AdMobManager_UnityAdsFallbackConfig_ValidatesIdsTestModeAndNativeImpressionRouting()
        {
            var go = new GameObject("TestUnityFallbackMgr");
            try
            {
                var mgr = go.AddComponent<AdMobManager>();
                var events = new System.Collections.Generic.List<(string ev, string detail)>();
                mgr.OnAdTelemetryEvent += (ev, detail) => events.Add((ev, detail));

                mgr.ConfigureUnityAdsFallback("800536583", "Banner_Android", "Interstitial_Android", "Rewarded_Android");
                Assert.IsTrue(mgr.HasUnityAdsFallbackConfigured);
                Assert.AreEqual("800536583", mgr.UnityGameId);
                Assert.AreEqual("Banner_Android", mgr.UnityBannerPlacement);
                Assert.AreEqual("Interstitial_Android", mgr.UnityInterstitialPlacement);
                Assert.AreEqual("Rewarded_Android", mgr.UnityRewardedPlacement);
                Assert.IsTrue(mgr.ResolveEffectiveUnityTestMode(), "Editor/Debug must enforce Unity Ads testMode=true.");

                mgr.InitializeConsentAndPreload();
                mgr.OnNativeAdImpression("unity_ads:rewarded");
                Assert.AreEqual("unity_ads:rewarded", mgr.LastImpressionFormat);
                Assert.Contains(("AD_IMPRESSION", "unity_ads:rewarded"), events);

                mgr.OnNativeRewardedResult("1");
                Assert.AreEqual("unity_ads", mgr.LastRewardedProvider);
                Assert.Contains(("AD_REWARDED_COMPLETE", "unity_ads:rewarded"), events);

                mgr.OnNativeAdImpression("rewarded");
                mgr.OnNativeRewardedResult("1");
                Assert.AreEqual("admob", mgr.LastRewardedProvider);

                // Kill-switch must disable both AdMob and Unity Ads fallback placements cleanly
                mgr.ApplyRemotePolicy(new EssRemoteAdMobPolicyDto { enabled = false });
                Assert.IsFalse(mgr.AdsEnabled);
                Assert.IsFalse(mgr.CanShowInterstitialNow());
                bool blockedEarned = true;
                mgr.ShowRewardedPlacement("rewarded_double_coins", "u1", ok => blockedEarned = ok);
                Assert.IsFalse(blockedEarned);

                // Post-rewarded App Open suppression + privacy closed callback parity check
                mgr.ApplyRemotePolicy(new EssRemoteAdMobPolicyDto { enabled = true });
                mgr.InitializeConsentAndPreload();
                bool privacyClosed = false;
                mgr.OpenPrivacyOptionsForm(() => privacyClosed = true);
                Assert.IsTrue(privacyClosed, "Editor OpenPrivacyOptionsForm must invoke callback cleanly.");

                // Simulate rewarded completion -> App Open MUST remain suppressed right after rewarded
                bool rewardedOk = false;
                mgr.ShowRewardedPlacement("reward_double_coins", "u_sup", ok => rewardedOk = ok);
                Assert.IsTrue(rewardedOk);
                Assert.AreEqual("READY", mgr.LastRewardedSkipReason);
                Assert.IsFalse(mgr.TryShowAppOpen("app_open_resume"), "TryShowAppOpen must stay suppressed during post-rewarded cooldown.");

                // Post-rewarded suppression & diagnostics snapshot verification
                Assert.IsFalse(mgr.EvaluateInterstitialReadiness("interstitial_lobby_play_computer"));
                Assert.IsTrue(mgr.LastInterstitialSkipReason.StartsWith("POST_REWARDED_WAIT_", StringComparison.Ordinal));
                mgr.OnNativeAdDiagnostic("unity_rewarded_load_fail:10:NO_FILL");
                Assert.AreEqual(1, mgr.RecentDiagnostics.Count);
                mgr.WarmUpAllEligibleAds();
                string snapshot = mgr.GetDiagnosticSnapshot("interstitial_lobby_play_computer");
                Assert.IsTrue(snapshot.Contains("POST_REWARDED_WAIT_") && snapshot.Contains("unity_rewarded_load_fail:10:NO_FILL"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
