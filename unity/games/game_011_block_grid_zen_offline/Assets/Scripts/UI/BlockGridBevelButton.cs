using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emperor.BlockGridZen
{
    /// <summary>
    /// Tactile physical spring press feel for buttons in Block Grid Zen.
    /// </summary>
    public class BlockGridBevelButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float pressOffsetY = -4f;
        [SerializeField] private float pressScale = 0.96f;

        private RectTransform _rt;
        private Vector2 _restPos;
        private Vector3 _restScale = Vector3.one;
        private bool _initialized;
        private bool _pressed;
        private bool _inLayoutGroup;

        private void CaptureRest()
        {
            if (_initialized) return;
            _rt = GetComponent<RectTransform>();
            if (_rt != null)
            {
                _restPos = _rt.anchoredPosition;
                _restScale = _rt.localScale;
                _inLayoutGroup = _rt.parent != null && _rt.parent.GetComponent<LayoutGroup>() != null;
                _initialized = true;
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (_initialized && _rt != null)
            {
                if (!_inLayoutGroup) _rt.anchoredPosition = _restPos;
                _rt.localScale = _restScale;
            }
            _pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            var btn = GetComponent<Button>();
            if (btn != null && !btn.interactable) return;

            CaptureRest();
            if (!_initialized) return;
            _pressed = true;
            if (!_inLayoutGroup) _rt.anchoredPosition = _restPos + new Vector2(0f, pressOffsetY);
            _rt.localScale = _restScale * pressScale;
            BlockGridSoundStudio.Instance?.PlayUiTap();
        }

        public void OnPointerUp(PointerEventData eventData) => Release();
        public void OnPointerExit(PointerEventData eventData) => Release();

        private void Release()
        {
            if (!_pressed || !_initialized) return;
            _pressed = false;
            StopAllCoroutines();
            if (isActiveAndEnabled)
            {
                StartCoroutine(SpringBack());
            }
            else if (_rt != null)
            {
                if (!_inLayoutGroup) _rt.anchoredPosition = _restPos;
                _rt.localScale = _restScale;
            }
        }

        private IEnumerator SpringBack()
        {
            Vector2 startPos = _rt.anchoredPosition;
            Vector3 startScale = _rt.localScale;
            float elapsed = 0f;
            const float duration = 0.14f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float c1 = 1.70158f;
                float c3 = c1 + 1f;
                float e = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                if (!_inLayoutGroup) _rt.anchoredPosition = Vector2.LerpUnclamped(startPos, _restPos, e);
                _rt.localScale = Vector3.LerpUnclamped(startScale, _restScale, e);
                yield return null;
            }
            if (!_inLayoutGroup) _rt.anchoredPosition = _restPos;
            _rt.localScale = _restScale;
        }
    }
}
