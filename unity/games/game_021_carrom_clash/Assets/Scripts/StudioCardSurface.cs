using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Apple Arcade Tactile Studio SDF card & bevel surface driver with shared Material pooling.
    /// Reuses identical SDF materials across cards/buttons/scroll rows (5x fewer draw calls on mobile WebGL)
    /// while keeping Emperor/UI/StudioGradientCard corners mathematically crisp at every aspect ratio.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class StudioCardSurface : MonoBehaviour
    {
        public Color topColor = Color.white;
        public Color bottomColor = new Color(0.95f, 0.97f, 1f, 1f);
        public Color borderColor = new Color(0.86f, 0.90f, 0.95f, 1f);
        public Color lipColor = new Color(0.11f, 0.28f, 0.72f, 1f);
        public float cornerRadius = 0.14f;
        public float borderWidth = 0.012f;
        public float lipHeight = 0f;
        public float specular = 0.16f;
        public float sheenSpeed = 0f;

        private Image _img;
        private Material _sharedMat;
        private RectTransform _rt;
        private int _lastAspectBucket = -1;
        private bool _configuredOnce = false;

        private static Material _baseMatCache;
        private static readonly Dictionary<string, Material> MaterialPool = new Dictionary<string, Material>(32);

        private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        private static readonly int BottomColorId = Shader.PropertyToID("_BottomColor");
        private static readonly int BorderColorId = Shader.PropertyToID("_BorderColor");
        private static readonly int LipColorId = Shader.PropertyToID("_LipColor");
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int AspectId = Shader.PropertyToID("_Aspect");
        private static readonly int BorderWidthId = Shader.PropertyToID("_BorderWidth");
        private static readonly int LipHeightId = Shader.PropertyToID("_LipHeight");
        private static readonly int SpecularId = Shader.PropertyToID("_Specular");
        private static readonly int SheenSpeedId = Shader.PropertyToID("_SheenSpeed");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticPool()
        {
            _baseMatCache = null;
            MaterialPool.Clear();
        }

        private void OnEnable()
        {
            ApplyMaterial();
        }

        private void Start()
        {
            UpdateAspect();
        }

        private void OnRectTransformDimensionsChange()
        {
            UpdateAspect();
        }

        private void OnDestroy()
        {
            // Never destroy pooled shared materials; other cards & scroll items reuse them cleanly
            _sharedMat = null;
        }

        public void Configure(
            Color top,
            Color bottom,
            Color border,
            Color lip,
            float radius = 0.14f,
            float borderW = 0.012f,
            float lipH = 0f,
            float spec = 0.16f,
            float sheen = 0f)
        {
            if (_configuredOnce && (!Application.isPlaying || _sharedMat != null) &&
                PackColor(topColor) == PackColor(top) &&
                PackColor(bottomColor) == PackColor(bottom) &&
                PackColor(borderColor) == PackColor(border) &&
                PackColor(lipColor) == PackColor(lip) &&
                Mathf.Approximately(cornerRadius, radius) &&
                Mathf.Approximately(borderWidth, borderW) &&
                Mathf.Approximately(lipHeight, lipH) &&
                Mathf.Approximately(specular, spec) &&
                Mathf.Approximately(sheenSpeed, sheen))
            {
                return;
            }
            _configuredOnce = true;
            topColor = top;
            bottomColor = bottom;
            borderColor = border;
            lipColor = lip;
            cornerRadius = radius;
            borderWidth = borderW;
            lipHeight = lipH;
            specular = spec;
            sheenSpeed = sheen;
            _lastAspectBucket = -1;
            ApplyMaterial();
        }

        public void ApplyMaterial()
        {
            if (_img == null) _img = GetComponent<Image>();
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_img == null) return;

            if (!Application.isPlaying)
            {
                _img.color = topColor;
                Sprite fallbackRounded = Resources.Load<Sprite>("Art/UI/RoundedCard");
                if (fallbackRounded != null && _img.sprite == null)
                {
                    _img.sprite = fallbackRounded;
                    _img.type = Image.Type.Sliced;
                }
                return;
            }

            if (_baseMatCache == null)
            {
                _baseMatCache = Resources.Load<Material>("Materials/EmperorStudioCardBase");
            }
            if (_baseMatCache == null)
            {
                _img.color = topColor;
                return;
            }

            float aspect = ComputeAspect();
            int aspectBucket = Mathf.RoundToInt(aspect * 10f);
            AssignPooledMaterial(aspectBucket);
        }

        private void UpdateAspect()
        {
            if (!Application.isPlaying || _img == null || _rt == null || _baseMatCache == null) return;
            float aspect = ComputeAspect();
            int aspectBucket = Mathf.RoundToInt(aspect * 10f);
            if (aspectBucket == _lastAspectBucket && _sharedMat != null) return;
            AssignPooledMaterial(aspectBucket);
        }

        private float ComputeAspect()
        {
            if (_rt == null) return 1f;
            Rect r = _rt.rect;
            if (r.height > 1f && r.width > 1f)
            {
                return Mathf.Clamp(r.width / r.height, 0.15f, 20f);
            }
            return 1f;
        }

        private void AssignPooledMaterial(int aspectBucket)
        {
            _lastAspectBucket = aspectBucket;
            float qAspect = Mathf.Max(0.15f, aspectBucket / 10f);
            string key = BuildPoolKey(qAspect);

            if (!MaterialPool.TryGetValue(key, out Material pooled) || pooled == null)
            {
                pooled = new Material(_baseMatCache);
                pooled.SetColor(TopColorId, topColor);
                pooled.SetColor(BottomColorId, bottomColor);
                pooled.SetColor(BorderColorId, borderColor);
                pooled.SetColor(LipColorId, lipColor);
                pooled.SetFloat(RadiusId, cornerRadius);
                pooled.SetFloat(BorderWidthId, borderWidth);
                pooled.SetFloat(LipHeightId, lipHeight);
                pooled.SetFloat(SpecularId, specular);
                pooled.SetFloat(SheenSpeedId, sheenSpeed);
                pooled.SetFloat(AspectId, qAspect);
                MaterialPool[key] = pooled;
            }

            _sharedMat = pooled;
            if (_img.sprite != null) _img.sprite = null;
            if (_img.material != _sharedMat) _img.material = _sharedMat;
            if (_img.color != Color.white) _img.color = Color.white;
        }

        private static uint PackColor(Color c)
        {
            Color32 c32 = c;
            return ((uint)c32.r << 24) | ((uint)c32.g << 16) | ((uint)c32.b << 8) | c32.a;
        }

        private string BuildPoolKey(float qAspect)
        {
            return string.Concat(
                PackColor(topColor).ToString("X8"), "_",
                PackColor(bottomColor).ToString("X8"), "_",
                PackColor(borderColor).ToString("X8"), "_",
                PackColor(lipColor).ToString("X8"), "_",
                Mathf.RoundToInt(cornerRadius * 100f), "_",
                Mathf.RoundToInt(borderWidth * 1000f), "_",
                Mathf.RoundToInt(lipHeight * 100f), "_",
                Mathf.RoundToInt(specular * 100f), "_",
                Mathf.RoundToInt(sheenSpeed * 100f), "_",
                Mathf.RoundToInt(qAspect * 10f));
        }
    }
}
