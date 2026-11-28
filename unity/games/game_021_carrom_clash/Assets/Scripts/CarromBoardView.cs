using System;
using System.Collections.Generic;
using Emperor.CarromClash.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Interactive Heritage Carrom Club Board Renderer & Slingshot Input Controller.
    /// Renders photorealistic 3D studio-lit Carrom boards, turned 3D boxwood/ebony/ruby Queen coins
    /// & precision strikers with directional contact shadows, isolated AimOverlay sub-Canvas,
    /// sub-frame 240Hz->60/120Hz Vector2.Lerp interpolation, exact-millisecond impact/pocket foley,
    /// smooth pocket-drop shrink animations, and automatic mobile viewport resize recovery.
    /// </summary>
    public class CarromBoardView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private enum CueKind
        {
            Clack,
            Cushion,
            Pocket,
            Queen,
            Foul
        }

        private struct ScheduledAudioCue
        {
            public float Substep;
            public CueKind Kind;
            public float Intensity;
        }

        private struct PocketDropAnim
        {
            public int PieceId;
            public float Elapsed;
            public Vector2 TargetPos;
        }

        private RectTransform _boardRect;
        private RectTransform _playAreaRect;
        private Image _boardImg;
        private readonly Dictionary<int, RectTransform> _pieceRects = new Dictionary<int, RectTransform>();
        private readonly Dictionary<int, Image> _pieceImages = new Dictionary<int, Image>();

        private RectTransform _aimContainer;
        private readonly List<Image> _aimDots = new List<Image>();
        private Image _powerRing;
        private Image _pullLine;

        private Sprite _circleSprite;
        private Sprite _roundedSprite;
        private Sprite _whitePuckSprite;
        private Sprite _blackPuckSprite;
        private Sprite _queenSprite;
        private readonly Dictionary<string, Sprite> _boardSprites = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite> _strikerSprites = new Dictionary<string, Sprite>();

        private CarromSoundStudio _sound;
        private CarromMatchState _boundState;
        private int _localSeat = 0;
        private bool _canShoot = false;
        private long _currentSlideMicro = 0L;
        private string _equippedBoardId = "board_hinoki_maple";
        private string _equippedStrikerId = "striker_cobalt_comet";

        private bool _isDraggingAim = false;
        private Vector2 _dragAimDir = Vector2.up;
        private float _dragPower01 = 0f;
        private float _lastAimEmitTime = -10f;

        private List<TrajectoryFrame> _activeTrajectory;
        private ShotOutcome _pendingOutcome;
        private float _playbackTimer = 0f;
        private int _playbackCursor = 0;
        private bool _isAnimating = false;
        private float _lastKnownBoardWidth = -1f;

        private readonly List<ScheduledAudioCue> _scheduledCues = new List<ScheduledAudioCue>(32);
        private int _nextCueIdx = 0;
        private readonly List<PocketDropAnim> _pocketDropAnims = new List<PocketDropAnim>(8);
        private readonly HashSet<int> _pocketedDuringPlayback = new HashSet<int>();

        public bool IsAnimating => _isAnimating;

        public event Action<ShotCommand> OnLocalShotCommitted;
        public event Action<long, long, long, long> OnAimPreviewChanged;
        public event Action<ShotOutcome> OnShotAnimationCompleted;

        public void Initialize(
            RectTransform boardRect,
            Sprite roundedSprite,
            Sprite circleSprite,
            CarromSoundStudio sound)
        {
            _boardRect = boardRect;
            _roundedSprite = roundedSprite;
            _circleSprite = circleSprite;
            _sound = sound;

            LoadPhotorealisticSprites();
            BuildBoardHierarchy();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_playAreaRect == null || _boundState == null) return;
            float w = _playAreaRect.rect.width;
            if (w > 1f && Mathf.Abs(w - _lastKnownBoardWidth) > 0.5f)
            {
                _lastKnownBoardWidth = w;
                if (!_isAnimating)
                {
                    SyncVisualPositionsFromState();
                }
                else
                {
                    ResizeAllPiecesOnly();
                }
            }
        }

        private void LoadPhotorealisticSprites()
        {
            _whitePuckSprite = Resources.Load<Sprite>("Art/Pieces3D/piece_puck_white");
            _blackPuckSprite = Resources.Load<Sprite>("Art/Pieces3D/piece_puck_black");
            _queenSprite = Resources.Load<Sprite>("Art/Pieces3D/piece_queen_crimson");

            string[] boardIds = { "board_hinoki_maple", "board_kyoto_bamboo", "board_porcelain_studio" };
            foreach (string id in boardIds)
            {
                Sprite sp = Resources.Load<Sprite>($"Art/Boards3D/{id}");
                if (sp != null) _boardSprites[id] = sp;
            }

            string[] strikerIds =
            {
                "striker_cobalt_comet",
                "striker_kyoto_jade",
                "striker_crimson_lotus",
                "striker_hinoki_brass",
                "striker_kintsugi_sovereign",
                "striker_obsidian_crown"
            };
            foreach (string id in strikerIds)
            {
                Sprite sp = Resources.Load<Sprite>($"Art/Pieces3D/{id}");
                if (sp != null) _strikerSprites[id] = sp;
            }
        }

        private void BuildBoardHierarchy()
        {
            _boardImg = _boardRect.GetComponent<Image>();
            if (_boardImg == null) _boardImg = _boardRect.gameObject.AddComponent<Image>();
            _boardImg.preserveAspect = true;

            var shadow = _boardRect.gameObject.GetComponent<Shadow>() ?? _boardRect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.165f, 0.090f, 0.051f, 0.24f);
            shadow.effectDistance = new Vector2(0f, -12f);

            var surfaceGo = new GameObject("PlayAreaCoordinateStage", typeof(RectTransform));
            surfaceGo.transform.SetParent(_boardRect, false);
            _playAreaRect = surfaceGo.GetComponent<RectTransform>();
            _playAreaRect.anchorMin = new Vector2(0.078f, 0.078f);
            _playAreaRect.anchorMax = new Vector2(0.922f, 0.922f);
            _playAreaRect.offsetMin = Vector2.zero;
            _playAreaRect.offsetMax = Vector2.zero;

            ApplyBoardVisual();

            // Isolated AimOverlay sub-Canvas so drag aim telemetry never rebuilds pieces or HUD!
            var aimGo = new GameObject("AimOverlay", typeof(RectTransform), typeof(Canvas));
            aimGo.transform.SetParent(_playAreaRect, false);
            aimGo.GetComponent<Canvas>().overrideSorting = false;
            _aimContainer = aimGo.GetComponent<RectTransform>();
            _aimContainer.anchorMin = Vector2.zero;
            _aimContainer.anchorMax = Vector2.one;
            _aimContainer.offsetMin = Vector2.zero;
            _aimContainer.offsetMax = Vector2.zero;

            var ringGo = new GameObject("PowerRing", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(_aimContainer, false);
            _powerRing = ringGo.GetComponent<Image>();
            _powerRing.sprite = _circleSprite;
            _powerRing.color = new Color(0.851f, 0.467f, 0.024f, 0.26f);
            _powerRing.raycastTarget = false;
            ringGo.SetActive(false);

            var lineGo = new GameObject("PullLine", typeof(RectTransform), typeof(Image));
            lineGo.transform.SetParent(_aimContainer, false);
            _pullLine = lineGo.GetComponent<Image>();
            _pullLine.color = new Color(0.784f, 0.118f, 0.227f, 0.94f);
            _pullLine.raycastTarget = false;
            lineGo.SetActive(false);

            for (int i = 0; i < 16; i++)
            {
                var dotGo = new GameObject($"AimDot_{i}", typeof(RectTransform), typeof(Image));
                dotGo.transform.SetParent(_aimContainer, false);
                var dotImg = dotGo.GetComponent<Image>();
                dotImg.sprite = _circleSprite;
                dotImg.color = new Color(0.059f, 0.318f, 0.196f, 0.88f);
                dotImg.raycastTarget = false;
                dotGo.GetComponent<RectTransform>().sizeDelta = new Vector2(12f, 12f);
                dotGo.SetActive(false);
                _aimDots.Add(dotImg);
            }
        }

        private void ApplyBoardVisual()
        {
            if (_boardImg == null) return;
            if (_boardSprites.TryGetValue(_equippedBoardId, out Sprite sp) ||
                _boardSprites.TryGetValue("board_hinoki_maple", out sp))
            {
                _boardImg.sprite = sp;
                _boardImg.type = Image.Type.Simple;
                _boardImg.color = Color.white;
            }
            else
            {
                _boardImg.sprite = _roundedSprite;
                _boardImg.type = Image.Type.Sliced;
                _boardImg.color = new Color(0.95f, 0.85f, 0.68f, 1f);
            }
        }

        public void ApplyBoardTheme(string boardCosmeticId, string strikerCosmeticId)
        {
            if (!string.IsNullOrEmpty(boardCosmeticId)) _equippedBoardId = boardCosmeticId;
            if (!string.IsNullOrEmpty(strikerCosmeticId)) _equippedStrikerId = strikerCosmeticId;

            ApplyBoardVisual();

            if (_pieceImages.TryGetValue(99, out Image strikerImg))
            {
                Sprite sSprite = GetStrikerSprite(_equippedStrikerId);
                if (sSprite != null)
                {
                    strikerImg.sprite = sSprite;
                    strikerImg.color = Color.white;
                }
                else
                {
                    strikerImg.sprite = _circleSprite;
                    strikerImg.color = GetStrikerFallbackColor(_equippedStrikerId);
                }
            }
        }

        public void BindMatchState(CarromMatchState state, int localSeat, bool canShoot, string strikerCosmeticId = "striker_cobalt_comet")
        {
            _boundState = state;
            _localSeat = localSeat;
            _canShoot = canShoot;
            _equippedStrikerId = string.IsNullOrEmpty(strikerCosmeticId) ? "striker_cobalt_comet" : strikerCosmeticId;
            _isAnimating = false;
            _activeTrajectory = null;
            _pocketDropAnims.Clear();
            _pocketedDuringPlayback.Clear();
            _scheduledCues.Clear();
            _currentSlideMicro = CarromEngine.FindNearestValidStrikerSlide(state, state.ActiveSeat, 0L);

            foreach (var kv in _pieceRects)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _pieceRects.Clear();
            _pieceImages.Clear();

            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                var container = new GameObject($"Piece_{p.Id}_{p.Kind}", typeof(RectTransform));
                container.transform.SetParent(_playAreaRect, false);
                var rt = container.GetComponent<RectTransform>();

                var shadowGo = new GameObject("ContactShadow", typeof(RectTransform), typeof(Image));
                shadowGo.transform.SetParent(container.transform, false);
                var srt = shadowGo.GetComponent<RectTransform>();
                srt.anchorMin = new Vector2(-0.04f, -0.08f);
                srt.anchorMax = new Vector2(1.08f, 1.04f);
                srt.offsetMin = Vector2.zero;
                srt.offsetMax = Vector2.zero;
                var simg = shadowGo.GetComponent<Image>();
                simg.sprite = _circleSprite;
                simg.color = new Color(0.08f, 0.04f, 0.02f, p.Kind == PieceKind.Striker ? 0.36f : 0.28f);
                simg.raycastTarget = false;

                var artGo = new GameObject("Art3D", typeof(RectTransform), typeof(Image));
                artGo.transform.SetParent(container.transform, false);
                var artRt = artGo.GetComponent<RectTransform>();
                artRt.anchorMin = Vector2.zero;
                artRt.anchorMax = Vector2.one;
                artRt.offsetMin = Vector2.zero;
                artRt.offsetMax = Vector2.zero;
                var img = artGo.GetComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;

                Sprite pieceSprite = p.Kind switch
                {
                    PieceKind.White => _whitePuckSprite,
                    PieceKind.Black => _blackPuckSprite,
                    PieceKind.Queen => _queenSprite,
                    _ => GetStrikerSprite(_equippedStrikerId)
                };

                if (pieceSprite != null)
                {
                    img.sprite = pieceSprite;
                    img.color = Color.white;
                }
                else
                {
                    img.sprite = _circleSprite;
                    img.color = p.Kind switch
                    {
                        PieceKind.White => new Color(0.99f, 0.98f, 0.95f, 1f),
                        PieceKind.Black => new Color(0.12f, 0.16f, 0.23f, 1f),
                        PieceKind.Queen => new Color(0.86f, 0.15f, 0.15f, 1f),
                        _ => GetStrikerFallbackColor(_equippedStrikerId)
                    };
                }

                _pieceRects[p.Id] = rt;
                _pieceImages[p.Id] = img;
            }

            if (_aimContainer != null) _aimContainer.SetAsLastSibling();

            SyncVisualPositionsFromState();
        }

        public void SetCanShoot(bool canShoot)
        {
            _canShoot = canShoot;
            if (!canShoot) HideAimOverlay();
        }

        public void SetStrikerSlideNormalized(float slideMinus1ToPlus1)
        {
            if (_boundState == null || _isAnimating || !_canShoot) return;
            _sound?.UnlockAudio();
            long desired = CarromFixedMath.ToMicro(Mathf.Clamp(slideMinus1ToPlus1, -1f, 1f));
            long nextSlide = CarromEngine.FindNearestValidStrikerSlide(_boundState, _boundState.ActiveSeat, desired);
            if (Math.Abs(nextSlide - _currentSlideMicro) > 14_000L)
            {
                _sound?.PlaySlidePowder();
            }
            _currentSlideMicro = nextSlide;
            Vec2Micro pos = CarromEngine.GetStrikerBaselinePosition(_boundState.ActiveSeat, _boundState.PlayerCount, _currentSlideMicro);
            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            striker.X = pos.X;
            striker.Y = pos.Y;
            SyncVisualPositionsFromState();
        }

        public void PlayTrajectory(ShotOutcome outcome)
        {
            HideAimOverlay();
            if (outcome == null || outcome.Trajectory == null || outcome.Trajectory.Count == 0)
            {
                SyncVisualPositionsFromState();
                OnShotAnimationCompleted?.Invoke(outcome);
                return;
            }

            _pendingOutcome = outcome;
            _activeTrajectory = outcome.Trajectory;
            _playbackTimer = 0f;
            _playbackCursor = 0;
            _pocketDropAnims.Clear();
            _pocketedDuringPlayback.Clear();
            BuildExactSubstepAudioTimeline(outcome);
            _isAnimating = true;
        }

        /// <summary>
        /// Pre-scans recorded deterministic trajectory frames + PocketEvents so every clack, rosewood
        /// cushion knock, cotton-net pocket rattle, and Queen chime plays on the EXACT millisecond of impact
        /// without modifying CarromEngine.cs deterministic simulation.
        /// </summary>
        private void BuildExactSubstepAudioTimeline(ShotOutcome outcome)
        {
            _scheduledCues.Clear();
            _nextCueIdx = 0;

            if (outcome.PocketEvents != null)
            {
                for (int i = 0; i < outcome.PocketEvents.Count; i++)
                {
                    PocketEvent pe = outcome.PocketEvents[i];
                    CueKind k = pe.Kind == PieceKind.Striker
                        ? CueKind.Foul
                        : pe.Kind == PieceKind.Queen
                            ? CueKind.Queen
                            : CueKind.Pocket;
                    _scheduledCues.Add(new ScheduledAudioCue
                    {
                        Substep = pe.Substep,
                        Kind = k,
                        Intensity = 0.95f
                    });
                }
            }

            List<TrajectoryFrame> traj = outcome.Trajectory;
            if (traj != null && traj.Count >= 3)
            {
                int lastClackStep = -12;
                int lastWallStep = -14;

                for (int f = 1; f < traj.Count - 1; f++)
                {
                    TrajectoryFrame prev = traj[f - 1];
                    TrajectoryFrame curr = traj[f];
                    TrajectoryFrame next = traj[f + 1];
                    int dt1 = Math.Max(1, curr.Substep - prev.Substep);
                    int dt2 = Math.Max(1, next.Substep - curr.Substep);

                    int count = Math.Min(curr.Positions.Length, Math.Min(prev.Positions.Length, next.Positions.Length));
                    float maxCoinImpulse = 0f;
                    float maxWallImpulse = 0f;

                    for (int p = 0; p < count; p++)
                    {
                        var a = prev.Positions[p];
                        var b = curr.Positions[p];
                        var c = next.Positions[p];
                        if (a.Pocketed || b.Pocketed || c.Pocketed) continue;

                        float v1x = (float)(b.X - a.X) / dt1;
                        float v1y = (float)(b.Y - a.Y) / dt1;
                        float v2x = (float)(c.X - b.X) / dt2;
                        float v2y = (float)(c.Y - b.Y) / dt2;

                        float dvx = v2x - v1x;
                        float dvy = v2y - v1y;
                        float dvMag = Mathf.Sqrt(dvx * dvx + dvy * dvy);
                        if (dvMag < 1450f) continue; // Ignore gentle boric-powder friction decel

                        bool nearRail = Math.Abs(b.X) > 410_000L || Math.Abs(b.Y) > 410_000L;
                        bool bouncedWall = nearRail && ((v1x * v2x < -50000f) || (v1y * v2y < -50000f));
                        if (bouncedWall)
                        {
                            if (dvMag > maxWallImpulse) maxWallImpulse = dvMag;
                        }
                        else
                        {
                            if (dvMag > maxCoinImpulse) maxCoinImpulse = dvMag;
                        }
                    }

                    if (maxCoinImpulse >= 1450f && curr.Substep - lastClackStep >= 8)
                    {
                        lastClackStep = curr.Substep;
                        _scheduledCues.Add(new ScheduledAudioCue
                        {
                            Substep = curr.Substep,
                            Kind = CueKind.Clack,
                            Intensity = Mathf.Clamp01(maxCoinImpulse / 7500f)
                        });
                    }
                    else if (maxWallImpulse >= 1450f && curr.Substep - lastWallStep >= 10)
                    {
                        lastWallStep = curr.Substep;
                        _scheduledCues.Add(new ScheduledAudioCue
                        {
                            Substep = curr.Substep,
                            Kind = CueKind.Cushion,
                            Intensity = Mathf.Clamp01(maxWallImpulse / 7500f)
                        });
                    }
                }
            }

            _scheduledCues.Sort((a, b) => a.Substep.CompareTo(b.Substep));
        }

        private void Update()
        {
            UpdatePocketDropAnimations();

            if (!_isAnimating || _activeTrajectory == null) return;

            _playbackTimer += Time.deltaTime;
            float currentSubstep = _playbackTimer * CarromEngine.SUBSTEPS_PER_SEC;

            // Fire exact-millisecond clack / rosewood cushion / pocket / Queen audio cues
            while (_nextCueIdx < _scheduledCues.Count && currentSubstep >= _scheduledCues[_nextCueIdx].Substep)
            {
                ScheduledAudioCue cue = _scheduledCues[_nextCueIdx++];
                switch (cue.Kind)
                {
                    case CueKind.Clack: _sound?.PlayClack(cue.Intensity); break;
                    case CueKind.Cushion: _sound?.PlayCushion(cue.Intensity); break;
                    case CueKind.Pocket: _sound?.PlayPocket(); break;
                    case CueKind.Queen: _sound?.PlayQueenChime(); break;
                    case CueKind.Foul: _sound?.PlayFoul(); break;
                }
            }

            int lastIdx = _activeTrajectory.Count - 1;
            int finalSubstep = _activeTrajectory[lastIdx].Substep;

            if (currentSubstep >= finalSubstep)
            {
                _isAnimating = false;
                _pocketDropAnims.Clear();
                SyncVisualPositionsFromState();

                // Play Queen cover flourish if Queen was covered on this shot
                if (_pendingOutcome != null && _pendingOutcome.QueenCoveredThisShot)
                {
                    _sound?.PlayQueenChime();
                }

                var done = _pendingOutcome;
                _pendingOutcome = null;
                _activeTrajectory = null;
                OnShotAnimationCompleted?.Invoke(done);
                return;
            }

            // O(1) cursor advance to bracket currentSubstep between frameA and frameB
            while (_playbackCursor < lastIdx - 1 && _activeTrajectory[_playbackCursor + 1].Substep <= currentSubstep)
            {
                _playbackCursor++;
            }

            TrajectoryFrame frameA = _activeTrajectory[_playbackCursor];
            TrajectoryFrame frameB = _activeTrajectory[Math.Min(_playbackCursor + 1, lastIdx)];
            float span = Math.Max(1, frameB.Substep - frameA.Substep);
            float t = Mathf.Clamp01((currentSubstep - frameA.Substep) / span);
            ApplyInterpolatedPositions(frameA, frameB, t);
        }

        private void UpdatePocketDropAnimations()
        {
            if (_pocketDropAnims.Count == 0) return;
            const float dropDur = 0.13f;
            for (int i = _pocketDropAnims.Count - 1; i >= 0; i--)
            {
                var anim = _pocketDropAnims[i];
                anim.Elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(anim.Elapsed / dropDur);
                if (_pieceRects.TryGetValue(anim.PieceId, out var rt) && rt != null)
                {
                    float sc = Mathf.Lerp(1f, 0.22f, u * u);
                    rt.localScale = new Vector3(sc, sc, 1f);
                    rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, anim.TargetPos, u * 0.55f);
                    if (u >= 1f)
                    {
                        rt.gameObject.SetActive(false);
                        rt.localScale = Vector3.one;
                    }
                }
                if (u >= 1f) _pocketDropAnims.RemoveAt(i);
                else _pocketDropAnims[i] = anim;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _sound?.UnlockAudio();
            if (!_canShoot || _isAnimating || _boundState == null || _boundState.IsFinished) return;
            _isDraggingAim = true;
            UpdateDragAim(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDraggingAim) return;
            UpdateDragAim(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isDraggingAim) return;
            _isDraggingAim = false;
            HideAimOverlay();

            if (_dragPower01 < 0.08f || _boundState == null) return;

            _sound?.PlayStrikerFlick(_dragPower01);

            var cmd = new ShotCommand
            {
                Seat = _boundState.ActiveSeat,
                StrikerSlideMicro = _currentSlideMicro,
                AimDirXMicro = CarromFixedMath.ToMicro(_dragAimDir.x),
                AimDirYMicro = CarromFixedMath.ToMicro(_dragAimDir.y),
                PowerMicro = CarromFixedMath.ToMicro(_dragPower01)
            };
            OnLocalShotCommitted?.Invoke(cmd);
        }

        private void UpdateDragAim(PointerEventData eventData)
        {
            if (_boundState == null || _playAreaRect == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_playAreaRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
                return;

            PieceState striker = _boundState.Pieces[_boundState.Pieces.Count - 1];
            Vector2 strikerLocal = MicroToLocal(striker.X, striker.Y);
            Vector2 pull = strikerLocal - localPt;
            float maxPull = _playAreaRect.rect.width * 0.28f;
            float mag = pull.magnitude;
            if (mag < 6f)
            {
                _dragPower01 = 0f;
                HideAimOverlay();
                return;
            }

            _dragAimDir = pull / mag;
            float nextPower = Mathf.Clamp01(mag / maxPull);
            if (Mathf.Abs(nextPower - _dragPower01) > 0.06f)
            {
                _sound?.PlayAimTension(nextPower);
            }
            _dragPower01 = nextPower;
            RenderAimOverlay(strikerLocal, _dragAimDir, _dragPower01);

            if (Time.unscaledTime - _lastAimEmitTime >= 0.066f)
            {
                _lastAimEmitTime = Time.unscaledTime;
                OnAimPreviewChanged?.Invoke(
                    _currentSlideMicro,
                    CarromFixedMath.ToMicro(_dragAimDir.x),
                    CarromFixedMath.ToMicro(_dragAimDir.y),
                    CarromFixedMath.ToMicro(_dragPower01));
            }
        }

        private void RenderAimOverlay(Vector2 strikerLocal, Vector2 dir, float power01)
        {
            float w = _playAreaRect.rect.width;
            float ringSize = Mathf.Lerp(w * 0.11f, w * 0.24f, power01);
            if (!_powerRing.gameObject.activeSelf) _powerRing.gameObject.SetActive(true);
            _powerRing.rectTransform.anchoredPosition = strikerLocal;
            _powerRing.rectTransform.sizeDelta = new Vector2(ringSize, ringSize);
            _powerRing.color = Color.Lerp(new Color(0.851f, 0.467f, 0.024f, 0.24f), new Color(0.784f, 0.118f, 0.227f, 0.36f), power01);

            float pullLen = power01 * (w * 0.22f);
            if (!_pullLine.gameObject.activeSelf) _pullLine.gameObject.SetActive(true);
            _pullLine.rectTransform.anchoredPosition = strikerLocal - dir * (pullLen * 0.5f);
            _pullLine.rectTransform.sizeDelta = new Vector2(pullLen, 7f);
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            _pullLine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

            float half = w * 0.46f;
            Vector2 pos = strikerLocal;
            Vector2 vel = dir;
            float stepDist = w * 0.048f;
            for (int i = 0; i < _aimDots.Count; i++)
            {
                pos += vel * stepDist;
                if (pos.x < -half) { pos.x = -half - (pos.x + half); vel.x = -vel.x; }
                else if (pos.x > half) { pos.x = half - (pos.x - half); vel.x = -vel.x; }
                if (pos.y < -half) { pos.y = -half - (pos.y + half); vel.y = -vel.y; }
                else if (pos.y > half) { pos.y = half - (pos.y - half); vel.y = -vel.y; }

                var dot = _aimDots[i];
                if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                dot.rectTransform.anchoredPosition = pos;
                float alpha = Mathf.Lerp(0.92f, 0.22f, (float)i / _aimDots.Count);
                dot.color = new Color(0.059f, 0.318f, 0.196f, alpha);
            }
        }

        private void HideAimOverlay()
        {
            if (_powerRing != null && _powerRing.gameObject.activeSelf) _powerRing.gameObject.SetActive(false);
            if (_pullLine != null && _pullLine.gameObject.activeSelf) _pullLine.gameObject.SetActive(false);
            for (int i = 0; i < _aimDots.Count; i++)
            {
                if (_aimDots[i] != null && _aimDots[i].gameObject.activeSelf) _aimDots[i].gameObject.SetActive(false);
            }
        }

        private void ResizeAllPiecesOnly()
        {
            if (_boundState == null || _playAreaRect == null) return;
            float w = _playAreaRect.rect.width;
            if (w <= 1f) return;
            for (int i = 0; i < _boundState.Pieces.Count; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (!_pieceRects.TryGetValue(p.Id, out var rt)) continue;
                float dia = (float)(p.Radius * 2L) / 1_000_000f * w;
                rt.sizeDelta = new Vector2(dia, dia);
            }
        }

        public void SyncVisualPositionsFromState()
        {
            if (_boundState == null || _playAreaRect == null) return;
            float w = _playAreaRect.rect.width;
            if (w <= 1f) w = 800f;
            _lastKnownBoardWidth = w;

            for (int i = 0; i < _boundState.Pieces.Count; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (!_pieceRects.TryGetValue(p.Id, out var rt)) continue;
                rt.localScale = Vector3.one;
                rt.gameObject.SetActive(!p.Pocketed);
                if (!p.Pocketed)
                {
                    float dia = (float)(p.Radius * 2L) / 1_000_000f * w;
                    rt.sizeDelta = new Vector2(dia, dia);
                    rt.anchoredPosition = MicroToLocal(p.X, p.Y);
                }
            }
        }

        private void ApplyInterpolatedPositions(TrajectoryFrame frameA, TrajectoryFrame frameB, float t)
        {
            int count = Math.Min(frameA.Positions.Length, frameB.Positions.Length);
            for (int i = 0; i < count; i++)
            {
                var a = frameA.Positions[i];
                var b = frameB.Positions[i];
                if (!_pieceRects.TryGetValue(a.Id, out var rt)) continue;

                if (b.Pocketed && !a.Pocketed && !_pocketedDuringPlayback.Contains(a.Id))
                {
                    _pocketedDuringPlayback.Add(a.Id);
                    _pocketDropAnims.Add(new PocketDropAnim
                    {
                        PieceId = a.Id,
                        Elapsed = 0f,
                        TargetPos = MicroToLocal(b.X, b.Y)
                    });
                    continue;
                }

                if (_pocketedDuringPlayback.Contains(a.Id)) continue;

                if (a.Pocketed)
                {
                    if (rt.gameObject.activeSelf) rt.gameObject.SetActive(false);
                    continue;
                }

                if (!rt.gameObject.activeSelf) rt.gameObject.SetActive(true);
                Vector2 posA = MicroToLocal(a.X, a.Y);
                Vector2 posB = MicroToLocal(b.X, b.Y);
                rt.anchoredPosition = Vector2.LerpUnclamped(posA, posB, t);
            }
        }

        private Vector2 MicroToLocal(long xMicro, long yMicro)
        {
            float w = _playAreaRect != null && _playAreaRect.rect.width > 1f ? _playAreaRect.rect.width : 800f;
            float h = _playAreaRect != null && _playAreaRect.rect.height > 1f ? _playAreaRect.rect.height : 800f;
            return new Vector2((float)xMicro / 1_000_000f * w, (float)yMicro / 1_000_000f * h);
        }

        private Sprite GetStrikerSprite(string strikerId)
        {
            if (!string.IsNullOrEmpty(strikerId) && _strikerSprites.TryGetValue(strikerId, out Sprite sp))
                return sp;
            return _strikerSprites.TryGetValue("striker_cobalt_comet", out Sprite fallback) ? fallback : null;
        }

        private static Color GetStrikerFallbackColor(string strikerId)
        {
            return strikerId switch
            {
                "striker_kyoto_jade" => new Color(0.02f, 0.59f, 0.41f, 1f),
                "striker_crimson_lotus" => new Color(0.88f, 0.11f, 0.28f, 1f),
                "striker_hinoki_brass" => new Color(0.85f, 0.47f, 0.02f, 1f),
                "striker_kintsugi_sovereign" => new Color(0.99f, 0.98f, 0.95f, 1f),
                "striker_obsidian_crown" => new Color(0.08f, 0.11f, 0.17f, 1f),
                _ => new Color(0.15f, 0.39f, 0.92f, 1f)
            };
        }
    }
}
