using UnityEngine;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Keeps our custom Emperor/UI/StudioGradientCard SDF rounded corners razor-sharp
    /// at every phone/tablet aspect ratio by syncing `_Aspect` cleanly on rect resize.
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

        private void OnRectTransformDimensionsChange()
        {
            UpdateAspect();
        }

        private void OnDestroy()
        {
            if (_matInstance != null) Destroy(_matInstance);
        }

        public void ApplyMaterial()
        {
            if (_img == null) _img = GetComponent<Image>();
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_img == null) return;

            if (_matInstance == null)
            {
                Material baseMat = Resources.Load<Material>("Materials/EmperorStudioCardBase");
                if (baseMat != null)
                {
                    _matInstance = new Material(baseMat);
                    _img.material = _matInstance;
                    _img.color = Color.white;
                }
            }

            if (_matInstance == null) return;

            _matInstance.SetColor(TopColorId, topColor);
            _matInstance.SetColor(BottomColorId, bottomColor);
            _matInstance.SetColor(BorderColorId, borderColor);
            _matInstance.SetColor(LipColorId, lipColor);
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
                _matInstance.SetFloat(AspectId, r.width / r.height);
            }
        }
    }
}
