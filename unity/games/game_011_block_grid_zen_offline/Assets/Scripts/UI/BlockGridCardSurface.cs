using UnityEngine;
using UnityEngine.UI;

namespace Emperor.BlockGridZen
{
    /// <summary>
    /// Tactile SDF rounded card surface using Emperor/UI/StudioGradientCard.
    /// Guarantees opaque derived bottom bevel lips (no white edge artifacts on dark buttons)
    /// and crisp anti-aliased corners at every phone and tablet aspect ratio.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class BlockGridCardSurface : MonoBehaviour
    {
        public Color topColor = Color.white;
        public Color bottomColor = new Color(0.96f, 0.95f, 0.92f, 1f);
        public Color borderColor = new Color(0.86f, 0.83f, 0.77f, 1f);
        public Color lipColor = new Color(0.76f, 0.72f, 0.65f, 1f);
        public float cornerRadius = 0.14f;
        public float borderWidth = 0.012f;
        public float lipHeight = 0f;
        public float specular = 0.16f;
        public float sheenSpeed = 0f;

        private Image _img;
        private Material _matInstance;
        private RectTransform _rt;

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
            if (_matInstance != null)
            {
                if (Application.isPlaying) Destroy(_matInstance);
                else DestroyImmediate(_matInstance);
                _matInstance = null;
            }
        }

        public static Color DeriveOpaqueLip(Color bottom)
        {
            return new Color(bottom.r * 0.56f, bottom.g * 0.56f, bottom.b * 0.56f, 1f);
        }

        public void Configure(
            Color top,
            Color bottom,
            Color border,
            float radius = 0.14f,
            float borderW = 0.012f,
            float lipH = 0f,
            Color? customLip = null,
            float spec = 0.14f,
            float sheen = 0f)
        {
            topColor = top;
            bottomColor = bottom;
            borderColor = border;
            cornerRadius = radius;
            borderWidth = borderW;
            lipHeight = lipH;
            Color resolvedLip = customLip ?? DeriveOpaqueLip(bottom);
            if (resolvedLip.a < 0.95f) resolvedLip = DeriveOpaqueLip(bottom);
            lipColor = new Color(resolvedLip.r, resolvedLip.g, resolvedLip.b, 1f);
            specular = spec;
            sheenSpeed = sheen;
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

            if (_matInstance == null)
            {
                Material baseMat = Resources.Load<Material>("Materials/EmperorStudioCardBase");
                if (baseMat != null)
                {
                    _matInstance = new Material(baseMat);
                }
                else
                {
                    Shader shader = Shader.Find("Emperor/UI/StudioGradientCard");
                    if (shader != null) _matInstance = new Material(shader);
                }

                if (_matInstance != null)
                {
                    _img.sprite = null;
                    _img.material = _matInstance;
                    _img.color = Color.white;
                }
                else
                {
                    _img.color = topColor;
                    return;
                }
            }

            Color safeLip = lipColor.a < 0.95f ? DeriveOpaqueLip(bottomColor) : lipColor;
            _matInstance.SetColor(TopColorId, topColor);
            _matInstance.SetColor(BottomColorId, bottomColor);
            _matInstance.SetColor(BorderColorId, borderColor);
            _matInstance.SetColor(LipColorId, safeLip);
            _matInstance.SetFloat(RadiusId, cornerRadius);
            _matInstance.SetFloat(BorderWidthId, borderWidth);
            _matInstance.SetFloat(LipHeightId, lipHeight);
            _matInstance.SetFloat(SpecularId, specular);
            _matInstance.SetFloat(SheenSpeedId, sheenSpeed);
            UpdateAspect();
        }

        private void UpdateAspect()
        {
            if (_matInstance == null || _rt == null) return;
            Rect r = _rt.rect;
            if (r.height > 1f && r.width > 1f)
            {
                _matInstance.SetFloat(AspectId, Mathf.Clamp(r.width / r.height, 0.15f, 20f));
            }
        }
    }
}
