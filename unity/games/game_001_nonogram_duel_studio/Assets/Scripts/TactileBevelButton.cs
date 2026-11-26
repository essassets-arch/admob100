using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Tactile 3D beveled button press feel (Royal Match / Apple Arcade physical spring feedback).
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

        private void CaptureRest()
        {
            if (_initialized) return;
            _rt = GetComponent<RectTransform>();
            if (_rt != null)
            {
                _restPos = _rt.anchoredPosition;
                _restScale = _rt.localScale;
                _inLayoutGroup = _rt.parent != null && _rt.parent.GetComponent<UnityEngine.UI.LayoutGroup>() != null;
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
            CaptureRest();
            if (!_initialized) return;
            _pressed = true;
            if (!_inLayoutGroup) _rt.anchoredPosition = _restPos + new Vector2(0f, pressOffsetY);
            _rt.localScale = _restScale * pressScale;
            NonogramSoundStudio.Instance?.PlayUiPop(1.0f);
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
            yield return StudioEase.Tween(0.14f, e =>
            {
                if (!_inLayoutGroup) _rt.anchoredPosition = Vector2.LerpUnclamped(startPos, _restPos, e);
                _rt.localScale = Vector3.LerpUnclamped(startScale, _restScale, e);
            }, StudioEase.OutBack);
            if (!_inLayoutGroup) _rt.anchoredPosition = _restPos;
            _rt.localScale = _restScale;
        }
    }
}
