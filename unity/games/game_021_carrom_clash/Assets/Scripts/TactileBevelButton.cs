using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Tactile 3D beveled button press physics (physical Y depression, 0.96 micro-squash, OutBack spring release).
    /// </summary>
    public class TactileBevelButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float pressOffsetY = -5f;
        [SerializeField] private float pressScale = 0.96f;

        private RectTransform _rt;
        private Vector2 _restPos;
        private Vector3 _restScale = Vector3.one;
        private bool _initialized;
        private bool _pressed;
        private bool _inLayoutGroup;
        private CarromSoundStudio _sound;

        private void CaptureRest()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_rt != null && (!_initialized || (_restScale.x < 0.99f && _rt.localScale.x >= 0.99f)))
            {
                _restPos = _rt.anchoredPosition;
                // Guard against capturing a transient modal pop-in / carousel scale (< 0.98) permanently
                _restScale = _rt.localScale.x < 0.98f ? Vector3.one : _rt.localScale;
                _inLayoutGroup = _rt.parent != null && _rt.parent.GetComponent<UnityEngine.UI.LayoutGroup>() != null;
                _initialized = true;
            }
            if (_sound == null && !_soundSearched)
            {
                _soundSearched = true;
                _sound = FindFirstObjectByType<CarromSoundStudio>();
            }
        }

        private bool _soundSearched;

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
            CaptureRest();
            if (!_initialized) return;
            _pressed = true;
            if (!_inLayoutGroup) _rt.anchoredPosition = _restPos + new Vector2(0f, pressOffsetY);
            _rt.localScale = _restScale * pressScale;
            _sound?.UnlockAudio();
            _sound?.PlayTap();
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
            const float duration = 0.14f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float e = OutBack(t);
                if (!_inLayoutGroup) _rt.anchoredPosition = Vector2.LerpUnclamped(startPos, _restPos, e);
                _rt.localScale = Vector3.LerpUnclamped(startScale, _restScale, e);
                yield return null;
            }
            if (!_inLayoutGroup) _rt.anchoredPosition = _restPos;
            _rt.localScale = _restScale;
        }

        private static float OutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
