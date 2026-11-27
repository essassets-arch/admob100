using System;
using System.Collections.Generic;
using Emperor.CarromClash.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Interactive Apple Arcade Tactile Carrom Board Renderer & Slingshot Input Controller.
    /// Renders sculpted Hinoki Maple playing surface, Walnut cushions, 4 Obsidian corner pockets,
    /// all 19 pucks + Queen + Cobalt-Gold Striker, live pull-back slingshot power ring & dotted
    /// cushion-ricochet aim line, and smooth 120Hz deterministic trajectory playback!
    /// </summary>
    public class CarromBoardView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private RectTransform _boardRect;
        private RectTransform _playAreaRect;
        private Image _frameImg;
        private Image _surfaceImg;
        private readonly Dictionary<int, RectTransform> _pieceRects = new Dictionary<int, RectTransform>();
        private readonly Dictionary<int, Image> _pieceImages = new Dictionary<int, Image>();

        private RectTransform _aimContainer;
        private readonly List<Image> _aimDots = new List<Image>();
        private Image _powerRing;
        private Image _pullLine;

        private Sprite _circleSprite;
        private Sprite _roundedSprite;
        private CarromSoundStudio _sound;

        private CarromMatchState _boundState;
        private int _localSeat = 0;
        private bool _canShoot = false;
        private long _currentSlideMicro = 0L;

        private bool _isDraggingAim = false;
        private Vector2 _dragAimDir = Vector2.up;
        private float _dragPower01 = 0f;

        // Smooth 120Hz trajectory playback
        private List<TrajectoryFrame> _activeTrajectory;
        private ShotOutcome _pendingOutcome;
        private float _playbackTimer = 0f;
        private int _lastPlayedFrame = -1;
        private bool _isAnimating = false;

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

            BuildBoardHierarchy();
        }

        private void BuildBoardHierarchy()
        {
            // Outer sculpted walnut cushion frame
            _frameImg = _boardRect.GetComponent<Image>();
            if (_frameImg == null) _frameImg = _boardRect.gameObject.AddComponent<Image>();
            _frameImg.sprite = _roundedSprite;
            _frameImg.type = Image.Type.Sliced;
            _frameImg.color = new Color(0.23f, 0.14f, 0.10f, 1f);

            // Inner Hinoki maple playing area (84% of board frame)
            var surfaceGo = new GameObject("MaplePlayArea", typeof(RectTransform), typeof(Image));
            surfaceGo.transform.SetParent(_boardRect, false);
            _playAreaRect = surfaceGo.GetComponent<RectTransform>();
            _playAreaRect.anchorMin = new Vector2(0.08f, 0.08f);
            _playAreaRect.anchorMax = new Vector2(0.92f, 0.92f);
            _playAreaRect.offsetMin = Vector2.zero;
            _playAreaRect.offsetMax = Vector2.zero;
            _surfaceImg = surfaceGo.GetComponent<Image>();
            _surfaceImg.sprite = _roundedSprite;
            _surfaceImg.type = Image.Type.Sliced;
            _surfaceImg.color = new Color(0.95f, 0.85f, 0.68f, 1f);
            _surfaceImg.raycastTarget = false;

            // Center Lotus Ring
            CreateBoardGraphic("CenterOuterRing", Vector2.zero, 0.24f, new Color(0.55f, 0.23f, 0.13f, 0.26f));
            CreateBoardGraphic("CenterInnerLotus", Vector2.zero, 0.085f, new Color(0.86f, 0.15f, 0.15f, 0.22f));

            // 4 Baselines (Bottom, Top, Left, Right)
            CreateBaselineBar("BaselineBottom", new Vector2(0f, -0.345f), new Vector2(0.57f, 0.012f), new Color(0.15f, 0.39f, 0.92f, 0.48f));
            CreateBaselineBar("BaselineTop", new Vector2(0f, 0.345f), new Vector2(0.57f, 0.010f), new Color(0.45f, 0.18f, 0.11f, 0.35f));
            CreateBaselineBar("BaselineLeft", new Vector2(-0.345f, 0f), new Vector2(0.010f, 0.57f), new Color(0.45f, 0.18f, 0.11f, 0.35f));
            CreateBaselineBar("BaselineRight", new Vector2(0.345f, 0f), new Vector2(0.010f, 0.57f), new Color(0.45f, 0.18f, 0.11f, 0.35f));

            // 4 Obsidian Corner Pockets
            for (int k = 0; k < 4; k++)
            {
                Vector2 norm = MicroToNorm(CarromEngine.Pockets[k].X, CarromEngine.Pockets[k].Y);
                CreateBoardGraphic($"Pocket_{k}", norm, 0.095f, new Color(0.043f, 0.059f, 0.090f, 1f));
            }

            // Aiming Overlay Layer
            var aimGo = new GameObject("AimOverlay", typeof(RectTransform));
            aimGo.transform.SetParent(_playAreaRect, false);
            _aimContainer = aimGo.GetComponent<RectTransform>();
            _aimContainer.anchorMin = Vector2.zero;
            _aimContainer.anchorMax = Vector2.one;
            _aimContainer.offsetMin = Vector2.zero;
            _aimContainer.offsetMax = Vector2.zero;

            var ringGo = new GameObject("PowerRing", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(_aimContainer, false);
            _powerRing = ringGo.GetComponent<Image>();
            _powerRing.sprite = _circleSprite;
            _powerRing.color = new Color(0.15f, 0.39f, 0.92f, 0.28f);
            _powerRing.raycastTarget = false;
            ringGo.SetActive(false);

            var lineGo = new GameObject("PullLine", typeof(RectTransform), typeof(Image));
            lineGo.transform.SetParent(_aimContainer, false);
            _pullLine = lineGo.GetComponent<Image>();
            _pullLine.color = new Color(0.98f, 0.45f, 0.09f, 0.92f);
            _pullLine.raycastTarget = false;
            lineGo.SetActive(false);

            for (int i = 0; i < 16; i++)
            {
                var dotGo = new GameObject($"AimDot_{i}", typeof(RectTransform), typeof(Image));
                dotGo.transform.SetParent(_aimContainer, false);
                var dotImg = dotGo.GetComponent<Image>();
                dotImg.sprite = _circleSprite;
                dotImg.color = new Color(0.15f, 0.39f, 0.92f, 0.85f);
                dotImg.raycastTarget = false;
                dotGo.GetComponent<RectTransform>().sizeDelta = new Vector2(11f, 11f);
                dotGo.SetActive(false);
                _aimDots.Add(dotImg);
            }
        }

        public void ApplyBoardTheme(string boardCosmeticId, string strikerCosmeticId)
        {
            if (_surfaceImg != null && _frameImg != null)
            {
                if (boardCosmeticId == "board_porcelain_studio")
                {
                    _surfaceImg.color = new Color(0.95f, 0.96f, 0.98f, 1f);
                    _frameImg.color = new Color(0.12f, 0.23f, 0.54f, 1f);
                }
                else if (boardCosmeticId == "board_kyoto_bamboo")
                {
                    _surfaceImg.color = new Color(0.94f, 0.90f, 0.78f, 1f);
                    _frameImg.color = new Color(0.02f, 0.37f, 0.27f, 1f);
                }
                else
                {
                    _surfaceImg.color = new Color(0.95f, 0.85f, 0.68f, 1f);
                    _frameImg.color = new Color(0.23f, 0.14f, 0.10f, 1f);
                }
            }

            if (_pieceImages.TryGetValue(99, out var strikerImg))
            {
                strikerImg.color = GetStrikerColor(strikerCosmeticId);
            }
        }

        public void BindMatchState(CarromMatchState state, int localSeat, bool canShoot, string strikerCosmeticId = "striker_cobalt_comet")
        {
            _boundState = state;
            _localSeat = localSeat;
            _canShoot = canShoot;
            _isAnimating = false;
            _activeTrajectory = null;
            _currentSlideMicro = CarromEngine.FindNearestValidStrikerSlide(state, state.ActiveSeat, 0L);

            // Rebuild piece visuals cleanly
            foreach (var kv in _pieceRects)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _pieceRects.Clear();
            _pieceImages.Clear();

            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                var go = new GameObject($"Piece_{p.Id}_{p.Kind}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_playAreaRect, false);
                var rt = go.GetComponent<RectTransform>();
                var img = go.GetComponent<Image>();
                img.sprite = _circleSprite;
                img.raycastTarget = false;
                img.color = p.Kind switch
                {
                    PieceKind.White => new Color(0.99f, 0.98f, 0.95f, 1f),
                    PieceKind.Black => new Color(0.12f, 0.16f, 0.23f, 1f),
                    PieceKind.Queen => new Color(0.86f, 0.15f, 0.15f, 1f),
                    _ => GetStrikerColor(strikerCosmeticId)
                };

                // Sculpted inner decorative ring on every puck & striker
                var innerGo = new GameObject("Ring", typeof(RectTransform), typeof(Image));
                innerGo.transform.SetParent(go.transform, false);
                var irt = innerGo.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0.26f, 0.26f);
                irt.anchorMax = new Vector2(0.74f, 0.74f);
                irt.offsetMin = Vector2.zero;
                irt.offsetMax = Vector2.zero;
                var innerImg = innerGo.GetComponent<Image>();
                innerImg.sprite = _circleSprite;
                innerImg.raycastTarget = false;
                innerImg.color = p.Kind switch
                {
                    PieceKind.White => new Color(0.83f, 0.78f, 0.68f, 0.7f),
                    PieceKind.Black => new Color(0.32f, 0.40f, 0.52f, 0.65f),
                    PieceKind.Queen => new Color(0.99f, 0.88f, 0.40f, 0.85f),
                    _ => new Color(0.99f, 0.83f, 0.30f, 0.92f)
                };

                _pieceRects[p.Id] = rt;
                _pieceImages[p.Id] = img;
            }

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
            long desired = CarromFixedMath.ToMicro(Mathf.Clamp(slideMinus1ToPlus1, -1f, 1f));
            _currentSlideMicro = CarromEngine.FindNearestValidStrikerSlide(_boundState, _boundState.ActiveSeat, desired);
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
            _lastPlayedFrame = -1;
            _isAnimating = true;

            if (outcome.PieceCollisions > 0)
            {
                float intensity = Mathf.Clamp01((float)outcome.MaxImpactSpeed / 2_000_000f);
                _sound?.PlayClack(intensity);
            }
            else if (outcome.WallBounces > 0)
            {
                _sound?.PlayCushion(0.65f);
            }
        }

        private void Update()
        {
            if (!_isAnimating || _activeTrajectory == null) return;

            _playbackTimer += Time.deltaTime;
            int targetIdx = Mathf.FloorToInt(_playbackTimer * 120f);
            if (targetIdx >= _activeTrajectory.Count)
            {
                _isAnimating = false;
                SyncVisualPositionsFromState();

                if (_pendingOutcome != null)
                {
                    if (_pendingOutcome.StrikerFouled) _sound?.PlayFoul();
                    else if (_pendingOutcome.QueenCoveredThisShot || _pendingOutcome.QueenPocketedThisShot) _sound?.PlayQueenChime();
                    else if (_pendingOutcome.PocketEvents != null && _pendingOutcome.PocketEvents.Count > 0) _sound?.PlayPocket();
                }

                var done = _pendingOutcome;
                _pendingOutcome = null;
                _activeTrajectory = null;
                OnShotAnimationCompleted?.Invoke(done);
                return;
            }

            if (targetIdx != _lastPlayedFrame)
            {
                _lastPlayedFrame = targetIdx;
                TrajectoryFrame frame = _activeTrajectory[targetIdx];
                ApplyFramePositions(frame);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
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
            Vector2 pull = strikerLocal - localPt; // Slingshot pull-back fires forward!
            float maxPull = _playAreaRect.rect.width * 0.28f;
            float mag = pull.magnitude;
            if (mag < 6f)
            {
                _dragPower01 = 0f;
                HideAimOverlay();
                return;
            }

            _dragAimDir = pull / mag;
            _dragPower01 = Mathf.Clamp01(mag / maxPull);
            RenderAimOverlay(strikerLocal, _dragAimDir, _dragPower01);

            OnAimPreviewChanged?.Invoke(
                _currentSlideMicro,
                CarromFixedMath.ToMicro(_dragAimDir.x),
                CarromFixedMath.ToMicro(_dragAimDir.y),
                CarromFixedMath.ToMicro(_dragPower01));
        }

        private void RenderAimOverlay(Vector2 strikerLocal, Vector2 dir, float power01)
        {
            float w = _playAreaRect.rect.width;
            float ringSize = Mathf.Lerp(w * 0.10f, w * 0.22f, power01);
            _powerRing.gameObject.SetActive(true);
            _powerRing.rectTransform.anchoredPosition = strikerLocal;
            _powerRing.rectTransform.sizeDelta = new Vector2(ringSize, ringSize);
            _powerRing.color = Color.Lerp(new Color(0.15f, 0.39f, 0.92f, 0.25f), new Color(0.98f, 0.45f, 0.09f, 0.36f), power01);

            // Pull handle indicator behind striker
            float pullLen = power01 * (w * 0.22f);
            _pullLine.gameObject.SetActive(true);
            _pullLine.rectTransform.anchoredPosition = strikerLocal - dir * (pullLen * 0.5f);
            _pullLine.rectTransform.sizeDelta = new Vector2(pullLen, 7f);
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            _pullLine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

            // Dotted forward trajectory with single walnut cushion reflection preview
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
                dot.gameObject.SetActive(true);
                dot.rectTransform.anchoredPosition = pos;
                float alpha = Mathf.Lerp(0.9f, 0.22f, (float)i / _aimDots.Count);
                dot.color = new Color(0.15f, 0.39f, 0.92f, alpha);
            }
        }

        private void HideAimOverlay()
        {
            if (_powerRing != null) _powerRing.gameObject.SetActive(false);
            if (_pullLine != null) _pullLine.gameObject.SetActive(false);
            for (int i = 0; i < _aimDots.Count; i++)
            {
                if (_aimDots[i] != null) _aimDots[i].gameObject.SetActive(false);
            }
        }

        public void SyncVisualPositionsFromState()
        {
            if (_boundState == null || _playAreaRect == null) return;
            float w = _playAreaRect.rect.width;
            if (w <= 1f) w = 800f;

            for (int i = 0; i < _boundState.Pieces.Count; i++)
            {
                PieceState p = _boundState.Pieces[i];
                if (!_pieceRects.TryGetValue(p.Id, out var rt)) continue;
                rt.gameObject.SetActive(!p.Pocketed);
                if (!p.Pocketed)
                {
                    float dia = (float)(p.Radius * 2L) / 1_000_000f * w;
                    rt.sizeDelta = new Vector2(dia, dia);
                    rt.anchoredPosition = MicroToLocal(p.X, p.Y);
                }
            }
        }

        private void ApplyFramePositions(TrajectoryFrame frame)
        {
            float w = _playAreaRect.rect.width;
            if (w <= 1f) w = 800f;

            for (int i = 0; i < frame.Positions.Length; i++)
            {
                var fp = frame.Positions[i];
                if (!_pieceRects.TryGetValue(fp.Id, out var rt)) continue;
                rt.gameObject.SetActive(!fp.Pocketed);
                if (!fp.Pocketed)
                {
                    rt.anchoredPosition = MicroToLocal(fp.X, fp.Y);
                }
            }
        }

        private Vector2 MicroToLocal(long xMicro, long yMicro)
        {
            float w = _playAreaRect != null && _playAreaRect.rect.width > 1f ? _playAreaRect.rect.width : 800f;
            float h = _playAreaRect != null && _playAreaRect.rect.height > 1f ? _playAreaRect.rect.height : 800f;
            return new Vector2((float)xMicro / 1_000_000f * w, (float)yMicro / 1_000_000f * h);
        }

        private static Vector2 MicroToNorm(long xMicro, long yMicro)
        {
            return new Vector2((float)xMicro / 1_000_000f, (float)yMicro / 1_000_000f);
        }

        private void CreateBoardGraphic(string name, Vector2 normCenter, float normDiameter, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_playAreaRect, false);
            var rt = go.GetComponent<RectTransform>();
            float half = normDiameter * 0.5f;
            Vector2 c = new Vector2(0.5f + normCenter.x, 0.5f + normCenter.y);
            rt.anchorMin = c - new Vector2(half, half);
            rt.anchorMax = c + new Vector2(half, half);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = _circleSprite;
            img.color = color;
            img.raycastTarget = false;
        }

        private void CreateBaselineBar(string name, Vector2 normCenter, Vector2 normSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_playAreaRect, false);
            var rt = go.GetComponent<RectTransform>();
            Vector2 c = new Vector2(0.5f + normCenter.x, 0.5f + normCenter.y);
            rt.anchorMin = c - normSize * 0.5f;
            rt.anchorMax = c + normSize * 0.5f;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static Color GetStrikerColor(string strikerId)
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
