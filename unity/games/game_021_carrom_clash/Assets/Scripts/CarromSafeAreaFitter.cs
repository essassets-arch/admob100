using System.Runtime.InteropServices;
using UnityEngine;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Responsive Safe-Area fitter combining Unity Screen.safeArea (Native iOS/Android)
    /// and live CSS env(safe-area-inset-*) bridged from CarromMobile/index.html on WebGL.
    /// Prevents headers, bottom tab bars, and gameplay emotes from hiding behind Dynamic Island,
    /// Safari toolbars, or Android gesture bars while keeping the full-bleed #FAF6F0 canvas behind them.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CarromSafeAreaFitter : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern float CarromGetSafeInsetTop();
        [DllImport("__Internal")] private static extern float CarromGetSafeInsetBottom();
        [DllImport("__Internal")] private static extern float CarromGetSafeInsetLeft();
        [DllImport("__Internal")] private static extern float CarromGetSafeInsetRight();
#endif

        [SerializeField] private float minTopNormalized = 0.012f;
        [SerializeField] private float minBottomNormalized = 0.014f;

        private RectTransform _rt;
        private int _lastWidth = -1;
        private int _lastHeight = -1;
        private Rect _lastSafeArea = Rect.zero;
        private float _lastWebTop = -1f;
        private float _lastWebBottom = -1f;
        private float _lastWebLeft = -1f;
        private float _lastWebRight = -1f;
        private int _extraBottomPx = 0;
        private int _lastExtraBottomPx = -1;
        private int _extraTopPx = 0;
        private int _lastExtraTopPx = -1;
        public float ComputedTopNorm { get; private set; } = 1f;
        public float ComputedBottomNorm { get; private set; } = 0f;
#if UNITY_WEBGL && !UNITY_EDITOR
        private float _nextWebPollAt = -1f;
#endif

        public void SetExtraBottomPx(int px)
        {
            int clamped = Mathf.Max(0, px);
            if (clamped == _extraBottomPx) return;
            _extraBottomPx = clamped;
            ApplySafeArea(force: true);
        }

        public void SetExtraTopPx(int px)
        {
            int clamped = Mathf.Max(0, px);
            if (clamped == _extraTopPx) return;
            _extraTopPx = clamped;
            ApplySafeArea(force: true);
        }

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            ApplySafeArea(force: true);
        }

        private void OnEnable()
        {
            ApplySafeArea(force: true);
        }

        private void Update()
        {
            ApplySafeArea(force: false);
        }

        public void ApplySafeArea(bool force)
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            int w = Screen.width;
            int h = Screen.height;
            if (w <= 0 || h <= 0) return;

            Rect sa = Screen.safeArea;
            float webTop = _lastWebTop < 0f ? 0f : _lastWebTop;
            float webBottom = _lastWebBottom < 0f ? 0f : _lastWebBottom;
            float webLeft = _lastWebLeft < 0f ? 0f : _lastWebLeft;
            float webRight = _lastWebRight < 0f ? 0f : _lastWebRight;

#if UNITY_WEBGL && !UNITY_EDITOR
            float now = Time.unscaledTime;
            if (force || w != _lastWidth || h != _lastHeight || now >= _nextWebPollAt)
            {
                _nextWebPollAt = now + 0.25f;
                webTop = Mathf.Max(0f, CarromGetSafeInsetTop());
                webBottom = Mathf.Max(0f, CarromGetSafeInsetBottom());
                webLeft = Mathf.Max(0f, CarromGetSafeInsetLeft());
                webRight = Mathf.Max(0f, CarromGetSafeInsetRight());
            }
#endif

            if (!force &&
                w == _lastWidth &&
                h == _lastHeight &&
                sa == _lastSafeArea &&
                Mathf.Approximately(webTop, _lastWebTop) &&
                Mathf.Approximately(webBottom, _lastWebBottom) &&
                Mathf.Approximately(webLeft, _lastWebLeft) &&
                Mathf.Approximately(webRight, _lastWebRight) &&
                _extraBottomPx == _lastExtraBottomPx &&
                _extraTopPx == _lastExtraTopPx)
            {
                return;
            }

            _lastWidth = w;
            _lastHeight = h;
            _lastSafeArea = sa;
            _lastWebTop = webTop;
            _lastWebBottom = webBottom;
            _lastWebLeft = webLeft;
            _lastWebRight = webRight;
            _lastExtraBottomPx = _extraBottomPx;
            _lastExtraTopPx = _extraTopPx;

            float insetLeft = Mathf.Max(sa.xMin, webLeft);
            float insetBottom = Mathf.Max(sa.yMin, webBottom) + _extraBottomPx;
            float insetRight = Mathf.Max(w - sa.xMax, webRight);
            float insetTop = Mathf.Max(h - sa.yMax, webTop) + _extraTopPx;

            float minX = Mathf.Clamp(insetLeft / w, 0f, 0.12f);
            float maxX = Mathf.Clamp(1f - (insetRight / w), 0.88f, 1f);
            float minY = Mathf.Clamp(Mathf.Max(insetBottom / h, minBottomNormalized), 0f, 0.24f);
            float maxY = Mathf.Clamp(1f - Mathf.Max(insetTop / h, minTopNormalized), 0.70f, 1f);
            ComputedTopNorm = maxY;
            ComputedBottomNorm = minY;

            _rt.anchorMin = new Vector2(minX, minY);
            _rt.anchorMax = new Vector2(maxX, maxY);
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
