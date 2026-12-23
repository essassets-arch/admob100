#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Emperor.CarromClash.Core;
using Emperor.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Emperor.CarromClash
{
    public partial class CarromClashApp
    {
        private void ApplyPromoProfile()
        {
            _save.displayName = "Aarav_Pro";
            _save.playerLevel = 12;
            _save.coins = 75400;
            _save.eloRating = 1485;
            _save.completedFirstBreak = true;
            if (_save.ownedCosmetics == null) _save.ownedCosmetics = new System.Collections.Generic.List<string>();
            string[] showcaseOwned =
            {
                "striker_cobalt_comet", "striker_kyoto_jade", "striker_crimson_lotus",
                "striker_hinoki_brass", "striker_kintsugi_sovereign", "striker_obsidian_crown",
                "board_hinoki_maple", "board_kyoto_bamboo", "board_dubai_majlis"
            };
            for (int i = 0; i < showcaseOwned.Length; i++)
            {
                if (!_save.ownedCosmetics.Contains(showcaseOwned[i])) _save.ownedCosmetics.Add(showcaseOwned[i]);
            }
            RefreshAllHudLabels();
        }

        private IEnumerator RunPromoVideoCaptureSequence(string outDir)
        {
            _isQaCaptureActive = true;
            Application.runInBackground = true;
            Screen.SetResolution(540, 960, FullScreenMode.Windowed);
            Time.captureFramerate = 60;
            Directory.CreateDirectory(outDir);

            yield return new WaitForSecondsRealtime(0.45f);
            HandleBannerHeightPxChanged(0);
            ApplyLanguageToEntireUi("en");
            ApplyPromoProfile();

            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);

            // =========================================================================
            // CLIP 01: Hook Break Shot (~3.30s @ 60fps = 198 frames)
            // Snappy pull back -> BOOM! Power Break scatter & pocket drops
            // =========================================================================
            string clip1Dir = Path.Combine(outDir, "clip_01_break");
            Directory.CreateDirectory(clip1Dir);

            _isOnlineMatch = true;
            _isPassAndPlay = false;
            _activeMatchClubIndex = 0; // Mumbai Gymkhana
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            StartGameplayView("Aarav_Pro", "Ananya_Club", CityClubs[0].BoardId, runIntroCountdown: false);
            _turnClockSec = 20f;
            if (_firstBreakCoachCard != null) _firstBreakCoachCard.SetActive(false);

            int f1 = 0;
            // Tight 0.25s aim pull-back on frame 0 so frame 1 is immediately kinetic
            Vector2 breakDir = new Vector2(-0.075f, 0.997f).normalized;
            for (int k = 0; k < 15; k++)
            {
                float t = k / 14f;
                float slide = Mathf.Lerp(0.0f, 0.14f, t);
                _tabletop3D.SetStrikerSlideNormalized(slide);
                HandleStrikerSlideSynced(slide);
                _tabletop3D.PreviewHighContrastAimForQa(Mathf.Lerp(0.45f, 0.98f, t), breakDir);
                yield return CaptureSequentialFrame(tex, clip1Dir, f1++);
            }

            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 140_000L,
                AimDirXMicro = -75_000L,
                AimDirYMicro = 997_180L,
                PowerMicro = 980_000L,
                UsePowerShot = true
            });

            for (int k = 0; k < 185; k++)
            {
                yield return CaptureSequentialFrame(tex, clip1Dir, f1++);
            }

            // =========================================================================
            // CLIP 02: How It Works — Slide, Aim, Queen Pocket & Cover (~7.80s = 468 frames)
            // =========================================================================
            string clip2Dir = Path.Combine(outDir, "clip_02_queen_cover");
            Directory.CreateDirectory(clip2Dir);

            ApplyPromoProfile();
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            for (int i = 0; i < _matchState.Pieces.Count; i++)
            {
                PieceState p = _matchState.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                p.Pocketed = true;
                p.Vx = 0;
                p.Vy = 0;
            }
            // Piece 0: Red Queen set cleanly at (300_000, 300_000) for a pure 22-deg cut into Top-Right Pocket (ZERO striker scratch!)
            _matchState.Pieces[0].Pocketed = false;
            _matchState.Pieces[0].X = 300_000L;
            _matchState.Pieces[0].Y = 300_000L;
            // Piece 1: White Cover coin at (-300_000, 300_000) for a pure 24-deg cut into Top-Left Pocket (ZERO striker scratch!)
            _matchState.Pieces[1].Pocketed = false;
            _matchState.Pieces[1].X = -300_000L;
            _matchState.Pieces[1].Y = 300_000L;
            // Decorative coins well outside both cut-shot corridors
            _matchState.Pieces[2].Pocketed = false; _matchState.Pieces[2].X = -355_000L; _matchState.Pieces[2].Y = -140_000L;
            _matchState.Pieces[3].Pocketed = false; _matchState.Pieces[3].X = 355_000L;  _matchState.Pieces[3].Y = -120_000L;
            _matchState.Pieces[4].Pocketed = false; _matchState.Pieces[4].X = -30_000L;  _matchState.Pieces[4].Y = 120_000L;
            _matchState.Pieces[5].Pocketed = false; _matchState.Pieces[5].X = 240_000L;  _matchState.Pieces[5].Y = -215_000L;

            _activeMatchClubIndex = 0;
            StartGameplayView("Aarav_Pro", "Ananya_Club", CityClubs[0].BoardId, runIntroCountdown: false);
            if (_firstBreakCoachCard != null) _firstBreakCoachCard.SetActive(false);

            int f2 = 0;
            // Phase A (1.20s = 72 frames): Smooth striker slide left->right->center
            for (int k = 0; k < 72; k++)
            {
                float u = k / 71f;
                float slide = u < 0.5f
                    ? Mathf.SmoothStep(-0.72f, 0.35f, u * 2f)
                    : Mathf.SmoothStep(0.35f, 0.0f, (u - 0.5f) * 2f);
                _tabletop3D.SetStrikerSlideNormalized(slide);
                HandleStrikerSlideSynced(slide);
                yield return CaptureSequentialFrame(tex, clip2Dir, f2++);
            }

            // Phase B (1.05s = 63 frames): Smooth aiming sweep locking onto Queen ghost ball (261_110, 261_110)
            Vector2 queenAimDir = new Vector2(261_110f, 606_110f).normalized;
            Vector2 startSweepDir = new Vector2(60_000f, 606_110f).normalized;
            for (int k = 0; k < 63; k++)
            {
                float u = Mathf.SmoothStep(0f, 1f, k / 62f);
                Vector2 dir = Vector2.Lerp(startSweepDir, queenAimDir, u).normalized;
                float pwr = Mathf.Lerp(0.24f, 0.50f, u);
                _tabletop3D.PreviewHighContrastAimForQa(pwr, dir);
                yield return CaptureSequentialFrame(tex, clip2Dir, f2++);
            }

            // Phase C (2.10s = 126 frames): Fire cut shot -> Queen pockets cleanly, Striker deflects safely into top rail!
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 0L,
                AimDirXMicro = 395_620L,
                AimDirYMicro = 918_410L,
                PowerMicro = 490_000L
            });
            for (int k = 0; k < 126; k++)
            {
                yield return CaptureSequentialFrame(tex, clip2Dir, f2++);
            }

            // Ensure turn stays seat 0 for immediate Cover shot
            _matchState.ActiveSeat = 0;
            _tabletop3D.SetCanShoot(true);
            _tabletop3D.RestoreStrikerToPreferredBaseline(false);

            // Phase D (0.85s = 51 frames): Slide slightly left (-0.10 -> X=-28_500) & aim onto White Cover ghost ball (-261_110, 261_110)
            Vector2 coverAimDir = new Vector2(-232_610f, 606_110f).normalized;
            for (int k = 0; k < 51; k++)
            {
                float u = Mathf.SmoothStep(0f, 1f, k / 50f);
                float slide = Mathf.Lerp(0.0f, -0.10f, Mathf.Min(1f, u * 1.4f));
                _tabletop3D.SetStrikerSlideNormalized(slide);
                HandleStrikerSlideSynced(slide);
                if (u > 0.30f)
                {
                    float au = (u - 0.30f) / 0.70f;
                    _tabletop3D.PreviewHighContrastAimForQa(Mathf.Lerp(0.26f, 0.48f, au), coverAimDir);
                }
                yield return CaptureSequentialFrame(tex, clip2Dir, f2++);
            }

            // Phase E (2.60s = 156 frames): Fire Cover Cut Shot -> "QUEEN COVERED! +3 BONUS"
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = -100_000L,
                AimDirXMicro = -358_290L,
                AimDirYMicro = 933_610L,
                PowerMicro = 480_000L
            });
            for (int k = 0; k < 156; k++)
            {
                yield return CaptureSequentialFrame(tex, clip2Dir, f2++);
            }

            // =========================================================================
            // CLIP 03: Online 1v1/2v2 Clubs, Play vs Computer & 20 Trick Shots (~6.40s = 384 frames)
            // =========================================================================
            string clip3Dir = Path.Combine(outDir, "clip_03_modes_tour");
            Directory.CreateDirectory(clip3Dir);
            int f3 = 0;

            // Show World Club Tour with real momentum swipes (Mumbai -> Jaipur -> Dubai Majlis)
            ApplyPromoProfile();
            ShowScreen("tour");
            if (_citySwipeCarousel != null) _citySwipeCarousel.SnapTo(0, instant: true);
            for (int k = 0; k < 30; k++) yield return CaptureSequentialFrame(tex, clip3Dir, f3++);
            if (_citySwipeCarousel != null) _citySwipeCarousel.SnapTo(1, instant: false);
            for (int k = 0; k < 42; k++) yield return CaptureSequentialFrame(tex, clip3Dir, f3++);
            if (_citySwipeCarousel != null) _citySwipeCarousel.SnapTo(5, instant: false);
            for (int k = 0; k < 54; k++) yield return CaptureSequentialFrame(tex, clip3Dir, f3++);

            // Lobby spotlighting PLAY ONLINE, PLAY VS COMPUTER, PASS & PLAY, PRIVATE TABLE
            ShowScreen("lobby");
            for (int k = 0; k < 66; k++) yield return CaptureSequentialFrame(tex, clip3Dir, f3++);

            // VS Bot Clash flash -> Live Board on Dubai Majlis
            _vsIsPublicSearch = false;
            _vsMatchLocked = true;
            if (_vsHeaderText != null) _vsHeaderText.text = "DUBAI MAJLIS · VS COMPUTER";
            if (_vsPlayer1Text != null) _vsPlayer1Text.text = "Aarav_Pro";
            if (_vsP1MetaText != null) _vsP1MetaText.text = "LV 8 · 1,480 ELO · YOU";
            if (_vsPlayer2Text != null) _vsPlayer2Text.text = "Riya_Striker";
            if (_vsP2MetaText != null) _vsP2MetaText.text = "CLUB AI · OFFLINE";
            if (_vsPotAmountText != null) _vsPotAmountText.text = "FREE";
            ShowScreen("vs");
            for (int k = 0; k < 42; k++) yield return CaptureSequentialFrame(tex, clip3Dir, f3++);

            // 20 Trick Shots list + smooth scroll
            CarromSaveStore.UpsertSagaProgress(_save, 1, 3, 1);
            CarromSaveStore.UpsertSagaProgress(_save, 2, 2, 2);
            CarromSaveStore.UpsertSagaProgress(_save, 3, 3, 1);
            ShowScreen("tricks");
            var tricksSr = _tricksScreen != null ? _tricksScreen.GetComponentInChildren<ScrollRect>() : null;
            if (tricksSr != null) tricksSr.verticalNormalizedPosition = 1f;
            for (int k = 0; k < 66; k++)
            {
                if (tricksSr != null)
                {
                    tricksSr.verticalNormalizedPosition = Mathf.Lerp(1f, 0.52f, Mathf.SmoothStep(0f, 1f, k / 65f));
                }
                yield return CaptureSequentialFrame(tex, clip3Dir, f3++);
            }

            // Live Trick Shot Level 1 Shot (ghost-ball cut straight into Top-Right pocket)
            StartTrickShotLevel(1);
            Vector2 trickDir = new Vector2(0.35492f, 0.93489f).normalized;
            for (int k = 0; k < 24; k++)
            {
                _tabletop3D.PreviewHighContrastAimForQa(Mathf.Lerp(0.3f, 0.78f, k / 23f), trickDir);
                yield return CaptureSequentialFrame(tex, clip3Dir, f3++);
            }
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 0L,
                AimDirXMicro = 354_920L,
                AimDirYMicro = 934_890L,
                PowerMicro = 780_000L
            });
            for (int k = 0; k < 60; k++) yield return CaptureSequentialFrame(tex, clip3Dir, f3++);

            // =========================================================================
            // CLIP 04: Lucky Wheel, Armory, Live Chat & Victory (~4.60s = 276 frames)
            // =========================================================================
            string clip4Dir = Path.Combine(outDir, "clip_04_rewards_victory");
            Directory.CreateDirectory(clip4Dir);
            int f4 = 0;

            // Lucky Wheel live spin
            ShowScreen("lobby");
            OpenDailySpinnerModal();
            if (_luckyWheelView != null)
            {
                _luckyWheelView.SpinToOutcome(new EssSpinnerOutcome
                {
                    Spun = true,
                    SegmentIndex = 0,
                    SegmentLabel = "1,500 COINS",
                    CoinsAwarded = 1500,
                    GoldenKeysAwarded = 0,
                    UsedRewardedAd = false
                }, (_, __) => { });
            }
            for (int k = 0; k < 78; k++) yield return CaptureSequentialFrame(tex, clip4Dir, f4++);
            SetModalVisible(_spinnerModal, false);

            // Armory Strikers & Boards
            ShowScreen("kitbag");
            var kitSr = _kitBagScreen != null ? _kitBagScreen.GetComponentInChildren<ScrollRect>() : null;
            if (kitSr != null) kitSr.verticalNormalizedPosition = 1f;
            for (int k = 0; k < 66; k++)
            {
                if (kitSr != null)
                {
                    kitSr.verticalNormalizedPosition = Mathf.Lerp(1f, 0.45f, Mathf.SmoothStep(0f, 1f, k / 65f));
                }
                yield return CaptureSequentialFrame(tex, clip4Dir, f4++);
            }

            // Live Club Chat over Dubai board
            _activeMatchClubIndex = 5;
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            StartGameplayView("Aarav_Pro", "Ananya_Club", CityClubs[5].BoardId, runIntroCountdown: false);
            _socialHud?.ReceiveRemoteChat("rival_1", "Ananya_Club", "Jordaar shot! GG!", "quick");
            _socialHud?.SetDrawerOpenForQa(true, 1);
            for (int k = 0; k < 48; k++) yield return CaptureSequentialFrame(tex, clip4Dir, f4++);
            _socialHud?.SetDrawerOpenForQa(false, 0);

            // Victory Podium + Coin Roll-Up
            ApplyPromoProfile();
            _lastMatchCoinsWon = 2000;
            _isOnlineMatch = true;
            _activeMatchClubIndex = 5;
            _matchState.ShotCount = 7;
            _matchState.QueenState = QueenState.CoveredTeam0;
            ShowVictoryPodium(true, 29, 12, 24, 2000);
            _pendingPostMatchInterstitial = false;
            for (int k = 0; k < 84; k++) yield return CaptureSequentialFrame(tex, clip4Dir, f4++);

            Destroy(tex);
            Time.captureFramerate = 0;
            Application.Quit(0);
        }

        private IEnumerator CaptureSequentialFrame(Texture2D tex, string dir, int frameIndex)
        {
            yield return new WaitForEndOfFrame();
            if (tex.width != Screen.width || tex.height != Screen.height)
            {
                tex.Reinitialize(Screen.width, Screen.height);
            }
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply(false, false);
            File.WriteAllBytes(Path.Combine(dir, $"frame_{frameIndex:D4}.png"), tex.EncodeToPNG());
        }

        private void SetPlayScreenOpacityForCinema(float alpha)
        {
            if (_playScreen == null) return;
            var cg = _playScreen.GetComponent<CanvasGroup>();
            if (cg == null) cg = _playScreen.AddComponent<CanvasGroup>();
            cg.alpha = Mathf.Clamp01(alpha);
        }

        private IEnumerator RunTrailer16x9CaptureSequence(string outDir)
        {
            _isQaCaptureActive = true;
            Application.runInBackground = true;
            Time.captureFramerate = 60;
            Directory.CreateDirectory(outDir);

            // =========================================================================
            // PART A: NATIVE 1920x1080 (60fps) PURE 3D TABLETOP WIDESCREEN MACRO SHOTS
            // =========================================================================
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.45f);
            HandleBannerHeightPxChanged(0);
            ApplyLanguageToEntireUi("en");
            ApplyPromoProfile();
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);

            // PART A: Reuse existing macro_01..03 if already captured cleanly to iterate fast!
            if (!File.Exists(Path.Combine(outDir, "macro_01_power_break", "frame_0215.png"))
                || !File.Exists(Path.Combine(outDir, "macro_02_cut_queen_cover", "frame_0335.png"))
                || !File.Exists(Path.Combine(outDir, "macro_03_trickshot_solo", "frame_0179.png")))
            {
            // 1. macro_01_power_break (~3.60s = 216 frames) — Mumbai Gymkhana angled hero Break Shot
            string macro1Dir = Path.Combine(outDir, "macro_01_power_break");
            Directory.CreateDirectory(macro1Dir);
            _isOnlineMatch = true;
            _isPassAndPlay = false;
            _activeMatchClubIndex = 0;
            _save.equippedBoardId = "board_hinoki_maple";
            _save.equippedStrikerId = "striker_crimson_lotus";
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            StartGameplayView("Aarav_Pro", "Ananya_Club", CityClubs[0].BoardId, runIntroCountdown: false);
            if (_firstBreakCoachCard != null) _firstBreakCoachCard.SetActive(false);
            SetPlayScreenOpacityForCinema(0f);

            int m1 = 0;
            Vector2 breakDir = new Vector2(-0.075f, 0.997f).normalized;
            for (int k = 0; k < 42; k++)
            {
                float u = k / 41f;
                float s = Mathf.SmoothStep(0f, 0.14f, u);
                _tabletop3D.SetPromoCinemaCameraPose(true, 26f, Mathf.Lerp(32f, 27f, u), Mathf.Lerp(-16f, -6f, u), Mathf.Lerp(14.2f, 13.6f, u), new Vector3(0f, 0f, 0.15f));
                _tabletop3D.SetStrikerSlideNormalized(s);
                HandleStrikerSlideSynced(s);
                _tabletop3D.PreviewHighContrastAimForQa(Mathf.Lerp(0.35f, 0.98f, u), breakDir);
                yield return CaptureSequentialFrame(tex, macro1Dir, m1++);
            }
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 140_000L,
                AimDirXMicro = -75_000L,
                AimDirYMicro = 997_180L,
                PowerMicro = 980_000L,
                UsePowerShot = true
            });
            for (int k = 0; k < 174; k++)
            {
                float u = k / 173f;
                _tabletop3D.SetPromoCinemaCameraPose(true, 26f, Mathf.Lerp(27f, 20f, u), Mathf.Lerp(-6f, 8f, u), Mathf.Lerp(13.6f, 15.6f, u), new Vector3(0f, 0f, 0.05f));
                yield return CaptureSequentialFrame(tex, macro1Dir, m1++);
            }

            // 2. macro_02_cut_queen_cover (~5.60s = 336 frames) — Dubai Majlis Black Walnut & 24K Gold
            string macro2Dir = Path.Combine(outDir, "macro_02_cut_queen_cover");
            Directory.CreateDirectory(macro2Dir);
            _save.equippedBoardId = "board_dubai_majlis";
            _save.equippedStrikerId = "striker_obsidian_crown";
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            for (int i = 0; i < _matchState.Pieces.Count; i++)
            {
                PieceState p = _matchState.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                p.Pocketed = true;
                p.Vx = 0; p.Vy = 0;
            }
            _matchState.Pieces[0].Pocketed = false; _matchState.Pieces[0].X = 300_000L; _matchState.Pieces[0].Y = 300_000L; // Red Queen
            _matchState.Pieces[1].Pocketed = false; _matchState.Pieces[1].X = -300_000L; _matchState.Pieces[1].Y = 300_000L; // White Cover
            _matchState.Pieces[2].Pocketed = false; _matchState.Pieces[2].X = -355_000L; _matchState.Pieces[2].Y = -140_000L;
            _matchState.Pieces[3].Pocketed = false; _matchState.Pieces[3].X = 355_000L; _matchState.Pieces[3].Y = -120_000L;
            _matchState.Pieces[4].Pocketed = false; _matchState.Pieces[4].X = -30_000L; _matchState.Pieces[4].Y = 120_000L;
            _matchState.Pieces[5].Pocketed = false; _matchState.Pieces[5].X = 240_000L; _matchState.Pieces[5].Y = -215_000L;
            _activeMatchClubIndex = 5;
            StartGameplayView("Aarav_Pro", "Riya_Queen", CityClubs[5].BoardId, runIntroCountdown: false);
            if (_firstBreakCoachCard != null) _firstBreakCoachCard.SetActive(false);
            SetPlayScreenOpacityForCinema(0f);

            int m2 = 0;
            Vector2 qDir = new Vector2(261_110f, 606_110f).normalized;
            Vector2 qStart = new Vector2(40_000f, 606_110f).normalized;
            for (int k = 0; k < 66; k++)
            {
                float u = Mathf.SmoothStep(0f, 1f, k / 65f);
                float slide = Mathf.Lerp(-0.55f, 0.0f, u);
                _tabletop3D.SetPromoCinemaCameraPose(true, 26f, Mathf.Lerp(31f, 27f, u), Mathf.Lerp(14f, 6f, u), Mathf.Lerp(14.8f, 13.4f, u), new Vector3(0.25f, 0f, 0.35f));
                _tabletop3D.SetStrikerSlideNormalized(slide);
                HandleStrikerSlideSynced(slide);
                if (u > 0.25f)
                {
                    float au = (u - 0.25f) / 0.75f;
                    _tabletop3D.PreviewHighContrastAimForQa(Mathf.Lerp(0.25f, 0.50f, au), Vector2.Lerp(qStart, qDir, au).normalized);
                }
                yield return CaptureSequentialFrame(tex, macro2Dir, m2++);
            }
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0, StrikerSlideMicro = 0L, AimDirXMicro = 395_620L, AimDirYMicro = 918_410L, PowerMicro = 490_000L
            });
            for (int k = 0; k < 105; k++)
            {
                float u = k / 104f;
                _tabletop3D.SetPromoCinemaCameraPose(true, 26f, Mathf.Lerp(27f, 25f, u), Mathf.Lerp(6f, 0f, u), Mathf.Lerp(13.4f, 12.8f, u), new Vector3(0.15f, 0f, 0.45f));
                yield return CaptureSequentialFrame(tex, macro2Dir, m2++);
            }
            _matchState.ActiveSeat = 0;
            _tabletop3D.SetCanShoot(true);
            _tabletop3D.RestoreStrikerToPreferredBaseline(false);
            Vector2 cDir = new Vector2(-232_610f, 606_110f).normalized;
            for (int k = 0; k < 45; k++)
            {
                float u = Mathf.SmoothStep(0f, 1f, k / 44f);
                float slide = Mathf.Lerp(0.0f, -0.10f, Mathf.Min(1f, u * 1.4f));
                _tabletop3D.SetPromoCinemaCameraPose(true, 26f, 26f, Mathf.Lerp(0f, -8f, u), 13.0f, new Vector3(-0.15f, 0f, 0.35f));
                _tabletop3D.SetStrikerSlideNormalized(slide);
                HandleStrikerSlideSynced(slide);
                if (u > 0.25f)
                {
                    _tabletop3D.PreviewHighContrastAimForQa(Mathf.Lerp(0.28f, 0.48f, (u - 0.25f) / 0.75f), cDir);
                }
                yield return CaptureSequentialFrame(tex, macro2Dir, m2++);
            }
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0, StrikerSlideMicro = -100_000L, AimDirXMicro = -358_290L, AimDirYMicro = 933_610L, PowerMicro = 480_000L
            });
            for (int k = 0; k < 120; k++)
            {
                float u = k / 119f;
                _tabletop3D.SetPromoCinemaCameraPose(true, 26f, Mathf.Lerp(26f, 22f, u), Mathf.Lerp(-8f, -14f, u), Mathf.Lerp(13.0f, 14.2f, u), Vector3.zero);
                yield return CaptureSequentialFrame(tex, macro2Dir, m2++);
            }

            // 3. macro_03_trickshot_solo (~3.00s = 180 frames) — London Club Smoked Mahogany & Mother-of-Pearl
            string macro3Dir = Path.Combine(outDir, "macro_03_trickshot_solo");
            Directory.CreateDirectory(macro3Dir);
            _save.equippedBoardId = "board_porcelain_studio";
            _save.equippedStrikerId = "striker_kintsugi_sovereign";
            StartTrickShotLevel(1);
            SetPlayScreenOpacityForCinema(0f);
            int m3 = 0;
            Vector2 tsDir = new Vector2(0.35492f, 0.93489f).normalized;
            for (int k = 0; k < 48; k++)
            {
                float u = Mathf.SmoothStep(0f, 1f, k / 47f);
                _tabletop3D.SetPromoCinemaCameraPose(true, 26f, Mathf.Lerp(29f, 24f, u), Mathf.Lerp(-12f, 4f, u), Mathf.Lerp(13.6f, 12.8f, u), new Vector3(0.2f, 0f, 0.3f));
                _tabletop3D.PreviewHighContrastAimForQa(Mathf.Lerp(0.28f, 0.78f, u), tsDir);
                yield return CaptureSequentialFrame(tex, macro3Dir, m3++);
            }
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0, StrikerSlideMicro = 0L, AimDirXMicro = 354_920L, AimDirYMicro = 934_890L, PowerMicro = 780_000L
            });
            for (int k = 0; k < 132; k++)
            {
                float u = k / 131f;
                _tabletop3D.SetPromoCinemaCameraPose(true, 26f, Mathf.Lerp(24f, 19f, u), Mathf.Lerp(4f, 12f, u), Mathf.Lerp(12.8f, 14.4f, u), Vector3.zero);
                yield return CaptureSequentialFrame(tex, macro3Dir, m3++);
            }
            } // end PART A reuse guard

            // =========================================================================
            // PART B: CRISP NATIVE 720x1280 (60fps) PORTRAIT UI SHOWCASE SEQUENCES
            // =========================================================================
            _tabletop3D.SetPromoCinemaCameraPose(false);
            SetPlayScreenOpacityForCinema(1f);
            Screen.SetResolution(720, 1280, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.45f);
            HandleBannerHeightPxChanged(0);
            ApplyLanguageToEntireUi("en");
            ApplyPromoProfile();
            _activeMatchClubIndex = 0;
            tex.Reinitialize(720, 1280);

            // 4. ui_01_lobby_modes (~4.20s = 252 frames) — Lobby, Offline Mode Picker & Private Room
            string ui1Dir = Path.Combine(outDir, "ui_01_lobby_modes");
            Directory.CreateDirectory(ui1Dir);
            int u1 = 0;
            _save.equippedBoardId = "board_hinoki_maple";
            _save.equippedStrikerId = "striker_cobalt_comet";
            ApplyPromoProfile();
            _activeMatchClubIndex = 0;
            ShowScreen("lobby");
            for (int k = 0; k < 72; k++) yield return CaptureSequentialFrame(tex, ui1Dir, u1++);
            OpenOfflinePickerModal();
            for (int k = 0; k < 96; k++) yield return CaptureSequentialFrame(tex, ui1Dir, u1++);
            SetModalVisible(_offlinePickerModal, false);
            OpenPrivateRoomModal();
            for (int k = 0; k < 84; k++) yield return CaptureSequentialFrame(tex, ui1Dir, u1++);
            SetModalVisible(_privateRoomModal, false);

            // 5. ui_02_world_tour (~4.20s = 252 frames) — 6 World City Clubs Sweep
            ApplyPromoProfile();
            string ui2Dir = Path.Combine(outDir, "ui_02_world_tour");
            Directory.CreateDirectory(ui2Dir);
            int u2 = 0;
            ShowScreen("tour");
            if (_citySwipeCarousel != null) _citySwipeCarousel.SnapTo(0, instant: true);
            for (int k = 0; k < 42; k++) yield return CaptureSequentialFrame(tex, ui2Dir, u2++);
            if (_citySwipeCarousel != null) _citySwipeCarousel.SnapTo(1, instant: false);
            for (int k = 0; k < 54; k++) yield return CaptureSequentialFrame(tex, ui2Dir, u2++);
            if (_citySwipeCarousel != null) _citySwipeCarousel.SnapTo(3, instant: false);
            for (int k = 0; k < 54; k++) yield return CaptureSequentialFrame(tex, ui2Dir, u2++);
            if (_citySwipeCarousel != null) _citySwipeCarousel.SnapTo(5, instant: false);
            for (int k = 0; k < 102; k++) yield return CaptureSequentialFrame(tex, ui2Dir, u2++);

            // 6. ui_03_armory_equal (~4.20s = 252 frames) — Equal-Weight Strikers & Heritage Boards
            ApplyPromoProfile();
            _save.equippedStrikerId = "striker_obsidian_crown";
            string ui3Dir = Path.Combine(outDir, "ui_03_armory_equal");
            Directory.CreateDirectory(ui3Dir);
            int u3 = 0;
            ShowScreen("kitbag");
            SelectKitCategory("striker", 1);
            var kitSr = _kitBagScreen != null ? _kitBagScreen.GetComponentInChildren<ScrollRect>() : null;
            if (kitSr != null) kitSr.verticalNormalizedPosition = 1f;
            for (int k = 0; k < 126; k++)
            {
                if (kitSr != null) kitSr.verticalNormalizedPosition = Mathf.Lerp(1f, 0.25f, Mathf.SmoothStep(0f, 1f, k / 125f));
                yield return CaptureSequentialFrame(tex, ui3Dir, u3++);
            }
            SelectKitCategory("board", 2);
            if (kitSr != null) kitSr.verticalNormalizedPosition = 1f;
            for (int k = 0; k < 126; k++)
            {
                if (kitSr != null) kitSr.verticalNormalizedPosition = Mathf.Lerp(1f, 0.30f, Mathf.SmoothStep(0f, 1f, k / 125f));
                yield return CaptureSequentialFrame(tex, ui3Dir, u3++);
            }

            // 7. ui_04_tricks_and_passplay (~4.20s = 252 frames) — 20 Trick Shots + Pass & Play Dual Rail
            ApplyPromoProfile();
            _activeMatchClubIndex = 0;
            _save.equippedBoardId = "board_hinoki_maple";
            _save.equippedStrikerId = "striker_cobalt_comet";
            string ui4Dir = Path.Combine(outDir, "ui_04_tricks_and_passplay");
            Directory.CreateDirectory(ui4Dir);
            int u4 = 0;
            CarromSaveStore.UpsertSagaProgress(_save, 1, 3, 1);
            CarromSaveStore.UpsertSagaProgress(_save, 2, 2, 2);
            CarromSaveStore.UpsertSagaProgress(_save, 3, 3, 1);
            ShowScreen("tricks");
            var trSr = _tricksScreen != null ? _tricksScreen.GetComponentInChildren<ScrollRect>() : null;
            if (trSr != null) trSr.verticalNormalizedPosition = 1f;
            for (int k = 0; k < 132; k++)
            {
                if (trSr != null) trSr.verticalNormalizedPosition = Mathf.Lerp(1f, 0.15f, Mathf.SmoothStep(0f, 1f, k / 131f));
                yield return CaptureSequentialFrame(tex, ui4Dir, u4++);
            }
            StartOfflinePassAndPlay(2);
            for (int k = 0; k < 120; k++)
            {
                float s = Mathf.Sin(k * 0.055f) * 0.55f;
                _tabletop3D.SetStrikerSlideNormalized(s);
                HandleStrikerSlideSynced(s);
                yield return CaptureSequentialFrame(tex, ui4Dir, u4++);
            }

            // 8. ui_05_social_wheel_victory (~4.80s = 288 frames) — Club Chat + Wheel + Victory Podium
            string ui5Dir = Path.Combine(outDir, "ui_05_social_wheel_victory");
            Directory.CreateDirectory(ui5Dir);
            int u5 = 0;
            _isPassAndPlay = false;
            _isOnlineMatch = true;
            _activeMatchClubIndex = 5;
            _save.equippedBoardId = "board_dubai_majlis";
            _save.equippedStrikerId = "striker_obsidian_crown";
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            StartGameplayView("Aarav_Pro", "Ananya_Club", CityClubs[5].BoardId, runIntroCountdown: false);
            _socialHud?.ReceiveRemoteChat("rival_1", "Ananya_Club", "Jordaar shot! GG!", "quick");
            _socialHud?.SetDrawerOpenForQa(true, 1);
            for (int k = 0; k < 42; k++) yield return CaptureSequentialFrame(tex, ui5Dir, u5++);
            _socialHud?.SetDrawerOpenForQa(true, 2);
            for (int k = 0; k < 42; k++) yield return CaptureSequentialFrame(tex, ui5Dir, u5++);
            _socialHud?.SetDrawerOpenForQa(false, 0);

            ShowScreen("lobby");
            OpenDailySpinnerModal();
            if (_luckyWheelView != null)
            {
                _luckyWheelView.SpinToOutcome(new EssSpinnerOutcome
                {
                    Spun = true,
                    SegmentIndex = 0,
                    SegmentLabel = "1,500 COINS",
                    CoinsAwarded = 1500,
                    GoldenKeysAwarded = 0,
                    UsedRewardedAd = false
                }, (_, __) => { });
            }
            for (int k = 0; k < 96; k++) yield return CaptureSequentialFrame(tex, ui5Dir, u5++);
            SetModalVisible(_spinnerModal, false);

            ApplyPromoProfile();
            _lastMatchCoinsWon = 2000;
            _isOnlineMatch = true;
            _activeMatchClubIndex = 5;
            _matchState.ShotCount = 7;
            _matchState.QueenState = QueenState.CoveredTeam0;
            ShowVictoryPodium(true, 29, 12, 24, 2000);
            _pendingPostMatchInterstitial = false;
            for (int k = 0; k < 108; k++) yield return CaptureSequentialFrame(tex, ui5Dir, u5++);

            Destroy(tex);
            Time.captureFramerate = 0;
            Application.Quit(0);
        }

        private IEnumerator RunMobile9x16GameplayCaptureSequence(string outDir)
        {
            _isQaCaptureActive = true;
            Application.runInBackground = true;
            Time.captureFramerate = 60;
            Directory.CreateDirectory(outDir);

            // Native Mobile Portrait Gameplay Resolution (720x1280 sharp 9:16 matching UI captures cleanly!)
            Screen.SetResolution(720, 1280, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.45f);
            HandleBannerHeightPxChanged(0);
            ApplyLanguageToEntireUi("en");
            ApplyPromoProfile();
            _tabletop3D.SetPromoCinemaCameraPose(false);
            SetPlayScreenOpacityForCinema(1f);

            var tex = new Texture2D(720, 1280, TextureFormat.RGB24, false);

            // 1. v_01_power_break (216 frames = 3.60s, matches SFX mix Beat 1 exact frame timing!)
            string v1Dir = Path.Combine(outDir, "v_01_power_break");
            Directory.CreateDirectory(v1Dir);
            _isOnlineMatch = true;
            _isPassAndPlay = false;
            _activeMatchClubIndex = 0;
            _save.equippedBoardId = "board_hinoki_maple";
            _save.equippedStrikerId = "striker_crimson_lotus";
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            StartGameplayView("Aarav_Pro", "Ananya_Club", CityClubs[0].BoardId, runIntroCountdown: false);
            if (_firstBreakCoachCard != null) _firstBreakCoachCard.SetActive(false);

            int f1 = 0;
            Vector2 breakDir = new Vector2(-0.075f, 0.997f).normalized;
            for (int k = 0; k < 42; k++)
            {
                float u = Mathf.SmoothStep(0f, 1f, k / 41f);
                float slide = Mathf.Lerp(0f, 0.14f, u);
                _tabletop3D.SetStrikerSlideNormalized(slide);
                HandleStrikerSlideSynced(slide);
                _tabletop3D.PreviewHighContrastAimForQa(Mathf.Lerp(0.32f, 0.98f, u), breakDir);
                yield return CaptureSequentialFrame(tex, v1Dir, f1++);
            }
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 140_000L,
                AimDirXMicro = -75_000L,
                AimDirYMicro = 997_180L,
                PowerMicro = 980_000L,
                UsePowerShot = true
            });
            for (int k = 0; k < 174; k++)
            {
                yield return CaptureSequentialFrame(tex, v1Dir, f1++);
            }

            // 2. v_02_cut_queen_cover (336 frames = 5.60s, matches SFX mix Beat 2!)
            string v2Dir = Path.Combine(outDir, "v_02_cut_queen_cover");
            Directory.CreateDirectory(v2Dir);
            ApplyPromoProfile();
            _save.equippedBoardId = "board_dubai_majlis";
            _save.equippedStrikerId = "striker_obsidian_crown";
            _matchState = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            _localSeat = 0;
            for (int i = 0; i < _matchState.Pieces.Count; i++)
            {
                PieceState p = _matchState.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                p.Pocketed = true;
                p.Vx = 0; p.Vy = 0;
            }
            _matchState.Pieces[0].Pocketed = false; _matchState.Pieces[0].X = 300_000L; _matchState.Pieces[0].Y = 300_000L;
            _matchState.Pieces[1].Pocketed = false; _matchState.Pieces[1].X = -300_000L; _matchState.Pieces[1].Y = 300_000L;
            _matchState.Pieces[2].Pocketed = false; _matchState.Pieces[2].X = -355_000L; _matchState.Pieces[2].Y = -140_000L;
            _matchState.Pieces[3].Pocketed = false; _matchState.Pieces[3].X = 355_000L; _matchState.Pieces[3].Y = -120_000L;
            _matchState.Pieces[4].Pocketed = false; _matchState.Pieces[4].X = -30_000L; _matchState.Pieces[4].Y = 120_000L;
            _matchState.Pieces[5].Pocketed = false; _matchState.Pieces[5].X = 240_000L; _matchState.Pieces[5].Y = -215_000L;
            _activeMatchClubIndex = 5;
            StartGameplayView("Aarav_Pro", "Riya_Queen", CityClubs[5].BoardId, runIntroCountdown: false);
            if (_firstBreakCoachCard != null) _firstBreakCoachCard.SetActive(false);

            int f2 = 0;
            Vector2 qDir = new Vector2(261_110f, 606_110f).normalized;
            Vector2 qStart = new Vector2(40_000f, 606_110f).normalized;
            for (int k = 0; k < 66; k++)
            {
                float u = Mathf.SmoothStep(0f, 1f, k / 65f);
                float slide = Mathf.Lerp(-0.55f, 0.0f, u);
                _tabletop3D.SetStrikerSlideNormalized(slide);
                HandleStrikerSlideSynced(slide);
                if (u > 0.25f)
                {
                    float au = (u - 0.25f) / 0.75f;
                    _tabletop3D.PreviewHighContrastAimForQa(Mathf.Lerp(0.25f, 0.50f, au), Vector2.Lerp(qStart, qDir, au).normalized);
                }
                yield return CaptureSequentialFrame(tex, v2Dir, f2++);
            }
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0, StrikerSlideMicro = 0L, AimDirXMicro = 395_620L, AimDirYMicro = 918_410L, PowerMicro = 490_000L
            });
            for (int k = 0; k < 105; k++) yield return CaptureSequentialFrame(tex, v2Dir, f2++);
            _matchState.ActiveSeat = 0;
            _tabletop3D.SetCanShoot(true);
            _tabletop3D.RestoreStrikerToPreferredBaseline(false);
            Vector2 cDir = new Vector2(-232_610f, 606_110f).normalized;
            for (int k = 0; k < 45; k++)
            {
                float u = Mathf.SmoothStep(0f, 1f, k / 44f);
                float slide = Mathf.Lerp(0.0f, -0.10f, Mathf.Min(1f, u * 1.4f));
                _tabletop3D.SetStrikerSlideNormalized(slide);
                HandleStrikerSlideSynced(slide);
                if (u > 0.25f) _tabletop3D.PreviewHighContrastAimForQa(Mathf.Lerp(0.28f, 0.48f, (u - 0.25f) / 0.75f), cDir);
                yield return CaptureSequentialFrame(tex, v2Dir, f2++);
            }
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0, StrikerSlideMicro = -100_000L, AimDirXMicro = -358_290L, AimDirYMicro = 933_610L, PowerMicro = 480_000L
            });
            for (int k = 0; k < 120; k++) yield return CaptureSequentialFrame(tex, v2Dir, f2++);

            // 3. v_03_trickshot_solo (180 frames = 3.00s, matches SFX mix Beat 6!)
            string v3Dir = Path.Combine(outDir, "v_03_trickshot_solo");
            Directory.CreateDirectory(v3Dir);
            ApplyPromoProfile();
            _save.equippedBoardId = "board_porcelain_studio";
            _save.equippedStrikerId = "striker_kintsugi_sovereign";
            StartTrickShotLevel(1);
            int f3 = 0;
            Vector2 tsDir = new Vector2(0.35492f, 0.93489f).normalized;
            for (int k = 0; k < 48; k++)
            {
                float u = Mathf.SmoothStep(0f, 1f, k / 47f);
                _tabletop3D.PreviewHighContrastAimForQa(Mathf.Lerp(0.28f, 0.78f, u), tsDir);
                yield return CaptureSequentialFrame(tex, v3Dir, f3++);
            }
            _tabletop3D.HideAimOverlay();
            HandleAimInteractionChanged(false, false);
            _tabletop3D.StartLiveShot(_matchState, new ShotCommand
            {
                Seat = 0, StrikerSlideMicro = 0L, AimDirXMicro = 354_920L, AimDirYMicro = 934_890L, PowerMicro = 780_000L
            });
            for (int k = 0; k < 132; k++) yield return CaptureSequentialFrame(tex, v3Dir, f3++);

            Destroy(tex);
            Time.captureFramerate = 0;
            Application.Quit(0);
        }
    }
}
#endif
