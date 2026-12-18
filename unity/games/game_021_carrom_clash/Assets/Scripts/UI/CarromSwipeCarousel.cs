using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Full-Width Horizontal Touch-Swipe Carousel (8 Ball Pool / Carrom Pool gold standard).
    /// Displays ONE giant centered City Club Card with soft left/right edge peek of neighboring cards,
    /// velocity-aware momentum snap-to-center spring, dynamic center emphasis scale (0.88 -> 1.00),
    /// and tappable gold pagination dots below — ZERO cluttered multi-table thumbnail strips!
    /// </summary>
    public class CarromSwipeCarousel : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform _viewport;
        private readonly List<RectTransform> _cards = new List<RectTransform>();
        private readonly List<CanvasGroup> _cardGroups = new List<CanvasGroup>();
        private readonly List<Image> _dots = new List<Image>();

        private float _scrollPos = 0f;
        private float _targetIndex = 0f;
        private int _selectedIndex = 0;
        private bool _isDragging = false;
        private bool _layoutDirty = true;
        private float _lastViewportWidth = -1f;
        private float _lastViewportHeight = -1f;
        private float _dragStartScroll = 0f;
        private float _dragStartLocalX = 0f;
        private float _lastDragDeltaX = 0f;
        private float _lastDragEndUnscaledTime = -10f;

        private const float CardWidthFraction = 0.76f;
        private const float CardGapFraction = 0.032f;

        public int SelectedIndex => _selectedIndex;
        public int Count => _cards.Count;
        public bool IsDragging => _isDragging;

        public event Action<int> OnSelectedIndexChanged;
        public event Action<int> OnCenteredCardClicked;

        public void Initialize(RectTransform viewport)
        {
            _viewport = viewport != null ? viewport : GetComponent<RectTransform>();
            _cards.Clear();
            _cardGroups.Clear();
            _dots.Clear();
            _scrollPos = 0f;
            _targetIndex = 0f;
            _selectedIndex = 0;
        }

        public void RegisterCard(RectTransform cardRt)
        {
            if (cardRt == null) return;
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            var cg = cardRt.GetComponent<CanvasGroup>();
            if (cg == null) cg = cardRt.gameObject.AddComponent<CanvasGroup>();
            _cards.Add(cardRt);
            _cardGroups.Add(cg);
            _layoutDirty = true;
        }

        public void RegisterPaginationDot(Image dotImg)
        {
            if (dotImg != null) _dots.Add(dotImg);
        }

        public void SnapTo(int index, bool instant = false)
        {
            if (_cards.Count == 0) return;
            int clamped = Mathf.Clamp(index, 0, _cards.Count - 1);
            bool changed = clamped != _selectedIndex;
            _selectedIndex = clamped;
            _targetIndex = clamped;
            if (instant) _scrollPos = clamped;
            UpdateVisualLayout();
            UpdateDotIndicators();
            if (changed) OnSelectedIndexChanged?.Invoke(_selectedIndex);
        }

        public bool ShouldIgnoreTap()
        {
            return _isDragging || (Time.unscaledTime - _lastDragEndUnscaledTime) < 0.14f;
        }

        public void NotifyCardTapped(int index)
        {
            if (_cards.Count == 0 || ShouldIgnoreTap()) return;
            int clamped = Mathf.Clamp(index, 0, _cards.Count - 1);
            if (clamped != _selectedIndex)
            {
                SnapTo(clamped, instant: false);
                return;
            }
            OnCenteredCardClicked?.Invoke(clamped);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_cards.Count <= 1 || _viewport == null) return;
            _isDragging = true;
            _dragStartScroll = _scrollPos;
            _lastDragDeltaX = 0f;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_viewport, eventData.position, eventData.pressEventCamera, out Vector2 pt);
            _dragStartLocalX = pt.x;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || _viewport == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_viewport, eventData.position, eventData.pressEventCamera, out Vector2 pt);
            float stepPx = Mathf.Max(220f, _viewport.rect.width * (CardWidthFraction + CardGapFraction));
            float deltaCards = (_dragStartLocalX - pt.x) / stepPx;
            _lastDragDeltaX = eventData.delta.x;
            _scrollPos = Mathf.Clamp(_dragStartScroll + deltaCards, -0.28f, (_cards.Count - 1) + 0.28f);
            UpdateVisualLayout();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging) return;
            _isDragging = false;
            _lastDragEndUnscaledTime = Time.unscaledTime;
            float bias = 0f;
            if (_lastDragDeltaX < -10f) bias = 0.36f;
            else if (_lastDragDeltaX > 10f) bias = -0.36f;
            int nextIdx = Mathf.Clamp(Mathf.RoundToInt(_scrollPos + bias), 0, _cards.Count - 1);
            SnapTo(nextIdx, instant: false);
        }

        private void Update()
        {
            if (_cards.Count == 0 || _viewport == null) return;
            float vw = _viewport.rect.width;
            float vh = _viewport.rect.height;
            if (!Mathf.Approximately(vw, _lastViewportWidth) || !Mathf.Approximately(vh, _lastViewportHeight))
            {
                _lastViewportWidth = vw;
                _lastViewportHeight = vh;
                _layoutDirty = true;
            }
            if (!_isDragging && !Mathf.Approximately(_scrollPos, _targetIndex))
            {
                float next = Mathf.Lerp(_scrollPos, _targetIndex, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
                if (Mathf.Abs(next - _targetIndex) < 0.0008f) next = _targetIndex;
                _scrollPos = next;
                _layoutDirty = true;
            }
            if (_isDragging || _layoutDirty)
            {
                _layoutDirty = false;
                UpdateVisualLayout();
            }
        }

        public void UpdateVisualLayout()
        {
            if (_viewport == null || _cards.Count == 0) return;
            float vw = _viewport.rect.width > 50f ? _viewport.rect.width : 980f;
            float vh = _viewport.rect.height > 50f ? _viewport.rect.height : 960f;
            float cardW = vw * CardWidthFraction;
            float cardH = vh * 0.94f;
            float stepX = vw * (CardWidthFraction + CardGapFraction);

            for (int i = 0; i < _cards.Count; i++)
            {
                RectTransform rt = _cards[i];
                if (rt == null) continue;
                float dist = i - _scrollPos;
                float absDist = Mathf.Abs(dist);
                rt.sizeDelta = new Vector2(cardW, cardH);
                rt.anchoredPosition = new Vector2(dist * stepX, 0f);
                float scale = Mathf.Lerp(1.0f, 0.88f, Mathf.Clamp01(absDist));
                rt.localScale = new Vector3(scale, scale, 1f);
                if (i < _cardGroups.Count && _cardGroups[i] != null)
                {
                    _cardGroups[i].alpha = Mathf.Lerp(1.0f, 0.62f, Mathf.Clamp01(absDist));
                    _cardGroups[i].blocksRaycasts = absDist < 1.35f;
                }
            }
        }

        private void UpdateDotIndicators()
        {
            Color activeCol = new Color(0.988f, 0.827f, 0.302f, 1f); // #FCD34D Royal Gold
            Color idleCol = new Color(0.576f, 0.773f, 0.992f, 0.34f); // Soft Sapphire Mist
            for (int i = 0; i < _dots.Count; i++)
            {
                if (_dots[i] == null) continue;
                bool active = i == _selectedIndex;
                _dots[i].color = active ? activeCol : idleCol;
                _dots[i].rectTransform.localScale = active ? new Vector3(1.55f, 1.12f, 1f) : Vector3.one;
            }
        }
    }
}
