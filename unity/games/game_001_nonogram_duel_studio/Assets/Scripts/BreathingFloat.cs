using UnityEngine;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Subtle alive breathing float for Hero Ink Master portraits & Ready Win Chests (nothing is statuary).
    /// </summary>
    public class BreathingFloat : MonoBehaviour
    {
        [SerializeField] private float amplitudePx = 6f;
        [SerializeField] private float periodSec = 2.2f;
        [SerializeField] private float scalePulse = 0.025f;

        private RectTransform _rt;
        private Vector2 _basePos;
        private Vector3 _baseScale;
        private bool _captured;

        private void OnEnable()
        {
            _rt = GetComponent<RectTransform>();
            if (_rt != null && !_captured)
            {
                _basePos = _rt.anchoredPosition;
                _baseScale = _rt.localScale;
                _captured = true;
            }
        }

        private void Update()
        {
            if (!_captured || _rt == null) return;
            float phase = Time.unscaledTime * (Mathf.PI * 2f / Mathf.Max(0.2f, periodSec));
            float s = Mathf.Sin(phase);
            _rt.anchoredPosition = _basePos + new Vector2(0f, s * amplitudePx);
            _rt.localScale = _baseScale * (1f + s * scalePulse);
        }
    }
}
