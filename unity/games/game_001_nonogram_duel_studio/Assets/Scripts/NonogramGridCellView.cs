using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Tactile Ceramic Nonogram Cell supporting single-tap AND smooth Apple Arcade slide-across painting!
    /// Uses crisp TextMeshPro SDF for cross marks.
    /// </summary>
    public class NonogramGridCellView : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerUpHandler
    {
        public int Row { get; private set; }
        public int Col { get; private set; }

        private Image _bgImage;
        private Image _tileImage;
        private TMP_Text _crossLabel;
        private Action<int, int, bool> _onInteract; // (row, col, isDragContinuation)
        private Action _onRelease;

        private static bool _isDragging;

        public static void ResetDragState() => _isDragging = false;

        private void OnDisable()
        {
            _isDragging = false;
        }

        public void Initialize(int row, int col, Image bgImage, Image tileImage, TMP_Text crossLabel, Action<int, int, bool> onInteract, Action onRelease)
        {
            Row = row;
            Col = col;
            _bgImage = bgImage;
            _tileImage = tileImage;
            _crossLabel = crossLabel;
            _onInteract = onInteract;
            _onRelease = onRelease;
        }

        public void ApplyVisual(CellMark mark, Sprite activeTileSprite, bool animatePop = false)
        {
            if (_tileImage != null)
            {
                bool filled = mark == CellMark.InkFill;
                _tileImage.enabled = filled;
                if (filled && activeTileSprite != null) _tileImage.sprite = activeTileSprite;
            }
            if (_crossLabel != null)
            {
                _crossLabel.enabled = mark == CellMark.CrossOut;
            }
            if (_bgImage != null)
            {
                _bgImage.color = mark == CellMark.CrossOut
                    ? new Color(1f, 0.945f, 0.955f, 1f)
                    : Color.white;
            }
            if (animatePop && isActiveAndEnabled)
            {
                StopAllCoroutines();
                StartCoroutine(PopScaleRoutine());
            }
        }

        public void PlayLineWaveFlash(float delaySec)
        {
            if (!isActiveAndEnabled) return;
            StartCoroutine(WaveRoutine(delaySec));
        }

        public void PlayMistakeFlash()
        {
            if (!isActiveAndEnabled || _bgImage == null) return;
            StartCoroutine(MistakeRoutine());
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isDragging = true;
            _onInteract?.Invoke(Row, Col, false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_isDragging)
            {
                _onInteract?.Invoke(Row, Col, true);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isDragging = false;
            _onRelease?.Invoke();
        }

        private IEnumerator PopScaleRoutine()
        {
            RectTransform rt = _tileImage != null ? _tileImage.rectTransform : GetComponent<RectTransform>();
            yield return StudioEase.Tween(0.16f, e =>
            {
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.68f, 1f, e);
            }, StudioEase.OutBack);
            rt.localScale = Vector3.one;
        }

        private IEnumerator WaveRoutine(float delaySec)
        {
            if (delaySec > 0f) yield return new WaitForSecondsRealtime(delaySec);
            RectTransform rt = GetComponent<RectTransform>();
            yield return StudioEase.Tween(0.22f, e =>
            {
                float bump = 1f + Mathf.Sin(e * Mathf.PI) * 0.16f;
                rt.localScale = Vector3.one * bump;
            }, StudioEase.OutCubic);
            rt.localScale = Vector3.one;
        }

        private IEnumerator MistakeRoutine()
        {
            Color flash = new Color(0.98f, 0.45f, 0.55f, 1f);
            Color rest = new Color(1f, 0.945f, 0.955f, 1f);
            yield return StudioEase.Tween(0.28f, e =>
            {
                _bgImage.color = Color.Lerp(flash, rest, e);
            }, StudioEase.OutCubic);
        }
    }
}
