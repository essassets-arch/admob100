using UnityEngine;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Keeps custom SDF UI shaders' `_Aspect` property synced with live RectTransform dimensions
    /// across every iPhone, iPad, Android, and WebGL aspect ratio so rounded corners never stretch!
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Graphic))]
    public class UiShaderAspectBinder : MonoBehaviour
    {
        private static readonly int AspectProp = Shader.PropertyToID("_Aspect");
        private Graphic _graphic;
        private RectTransform _rt;
        private Material _runtimeMat;
        private float _lastAspect = -1f;

        private void OnEnable()
        {
            SyncAspect(force: true);
        }

        private void OnRectTransformDimensionsChange()
        {
            SyncAspect(force: false);
        }

        private void OnDestroy()
        {
            if (_runtimeMat != null && Application.isPlaying)
            {
                Destroy(_runtimeMat);
            }
        }

        public void SyncAspect(bool force = false)
        {
            if (_graphic == null) _graphic = GetComponent<Graphic>();
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_graphic == null || _rt == null || _graphic.material == null) return;
            if (!_graphic.material.HasProperty(AspectProp)) return;

            var r = _rt.rect;
            if (r.height <= 1f || r.width <= 1f) return;
            float aspect = Mathf.Clamp(r.width / r.height, 0.15f, 20f);
            if (!force && Mathf.Abs(aspect - _lastAspect) < 0.01f) return;

            _lastAspect = aspect;
            if (Application.isPlaying)
            {
                if (_runtimeMat == null)
                {
                    _runtimeMat = new Material(_graphic.material);
                    _graphic.material = _runtimeMat;
                }
                _runtimeMat.SetFloat(AspectProp, aspect);
            }
        }
    }
}
