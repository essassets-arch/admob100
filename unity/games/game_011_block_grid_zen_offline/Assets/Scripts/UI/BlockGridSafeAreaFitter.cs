using UnityEngine;

namespace Emperor.BlockGridZen
{
    /// <summary>
    /// Keeps UI panels comfortably inside display cutouts and gesture navigation bars on Android/iOS.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class BlockGridSafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rt;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;
        private int _extraBottomPx = 0;

        public void SetExtraBottomPx(int bottomPx)
        {
            int clamped = Mathf.Max(0, bottomPx);
            if (_extraBottomPx == clamped) return;
            _extraBottomPx = clamped;
            Apply();
        }

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea ||
                _lastScreenSize.x != Screen.width ||
                _lastScreenSize.y != Screen.height)
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.y = Mathf.Min(anchorMax.y - 100f, anchorMin.y + _extraBottomPx);
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            _rt.anchorMin = anchorMin;
            _rt.anchorMax = anchorMax;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
