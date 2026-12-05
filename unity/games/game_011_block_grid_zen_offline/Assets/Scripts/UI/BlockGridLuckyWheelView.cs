using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Emperor.BlockGridZen
{
    /// <summary>
    /// Interactive physical 8-wedge Kyoto Lucky Zen Wheel for Block Grid Zen DAILY tab.
    /// Zero flat clipart: radial sculpted gold/emerald/cream segments with decelerating spin choreography.
    /// </summary>
    public sealed class BlockGridLuckyWheelView : MonoBehaviour
    {
        private RectTransform _rotor;
        private bool _spinning;
        private float _currentAngleDeg;

        public bool IsSpinning => _spinning;

        private static readonly string[] WedgeLabels = { "120", "250", "500", "150", "350", "1.5K", "200", "400" };
        private static readonly Color[] WedgeColors =
        {
            new Color(0.11f, 0.56f, 0.34f, 1f), // Kyoto Emerald
            new Color(0.95f, 0.92f, 0.85f, 1f), // Washi Cream
            new Color(0.91f, 0.62f, 0.12f, 1f), // Amber Gold
            new Color(0.95f, 0.92f, 0.85f, 1f),
            new Color(0.14f, 0.44f, 0.72f, 1f), // Indigo Slate
            new Color(0.76f, 0.16f, 0.24f, 1f), // Crimson Jackpot
            new Color(0.95f, 0.92f, 0.85f, 1f),
            new Color(0.24f, 0.36f, 0.29f, 1f)  // Bamboo Moss
        };

        public void Build(TMP_FontAsset fontDisplay, Sprite circleSprite, Action onCenterTap)
        {
            // Outer brass-trimmed ring
            var outer = new GameObject("WheelOuterRing", typeof(RectTransform), typeof(Image));
            outer.transform.SetParent(transform, false);
            var ort = outer.GetComponent<RectTransform>();
            ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one;
            ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;
            var oImg = outer.GetComponent<Image>();
            oImg.sprite = circleSprite;
            oImg.color = new Color(0.78f, 0.60f, 0.24f, 1f);
            oImg.raycastTarget = false;

            var rotorGo = new GameObject("WheelRotor", typeof(RectTransform));
            rotorGo.transform.SetParent(transform, false);
            _rotor = rotorGo.GetComponent<RectTransform>();
            _rotor.anchorMin = new Vector2(0.055f, 0.055f);
            _rotor.anchorMax = new Vector2(0.945f, 0.945f);
            _rotor.offsetMin = Vector2.zero; _rotor.offsetMax = Vector2.zero;

            // 8 radial filled wedges + perimeter labels
            for (int i = 0; i < 8; i++)
            {
                var segGo = new GameObject($"Wedge_{i}", typeof(RectTransform), typeof(Image));
                segGo.transform.SetParent(_rotor, false);
                var srt = segGo.GetComponent<RectTransform>();
                srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
                srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
                srt.localRotation = Quaternion.Euler(0f, 0f, -i * 45f);
                var sImg = segGo.GetComponent<Image>();
                sImg.sprite = circleSprite;
                sImg.type = Image.Type.Filled;
                sImg.fillMethod = Image.FillMethod.Radial360;
                sImg.fillOrigin = (int)Image.Origin360.Top;
                sImg.fillClockwise = true;
                sImg.fillAmount = 1f / 8f;
                sImg.color = WedgeColors[i];
                sImg.raycastTarget = false;

                var lblPivot = new GameObject($"LblPivot_{i}", typeof(RectTransform));
                lblPivot.transform.SetParent(_rotor, false);
                var lprt = lblPivot.GetComponent<RectTransform>();
                lprt.anchorMin = Vector2.zero; lprt.anchorMax = Vector2.one;
                lprt.offsetMin = Vector2.zero; lprt.offsetMax = Vector2.zero;
                lprt.localRotation = Quaternion.Euler(0f, 0f, -(i * 45f + 22.5f));

                var lblGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
                lblGo.transform.SetParent(lblPivot.transform, false);
                var lrt = lblGo.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.30f, 0.64f);
                lrt.anchorMax = new Vector2(0.70f, 0.88f);
                lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
                var tmp = lblGo.GetComponent<TextMeshProUGUI>();
                tmp.text = WedgeLabels[i];
                if (fontDisplay != null) tmp.font = fontDisplay;
                tmp.fontSize = 22f;
                tmp.alignment = TextAlignmentOptions.Center;
                bool lightWedge = WedgeColors[i].r > 0.85f && WedgeColors[i].g > 0.85f;
                tmp.color = lightWedge ? new Color(0.12f, 0.16f, 0.22f, 1f) : Color.white;
                tmp.raycastTarget = false;
            }

            // Center SPIN Hub Button
            var hubGo = new GameObject("SpinHubBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            hubGo.transform.SetParent(transform, false);
            var hrt = hubGo.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.35f, 0.35f);
            hrt.anchorMax = new Vector2(0.65f, 0.65f);
            hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;
            var hImg = hubGo.GetComponent<Image>();
            hImg.sprite = circleSprite;
            hImg.color = new Color(0.95f, 0.68f, 0.14f, 1f);
            var hBtn = hubGo.GetComponent<Button>();
            hBtn.onClick.AddListener(() => onCenterTap?.Invoke());

            var hubTxtGo = new GameObject("HubLbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            hubTxtGo.transform.SetParent(hubGo.transform, false);
            var htrt = hubTxtGo.GetComponent<RectTransform>();
            htrt.anchorMin = Vector2.zero; htrt.anchorMax = Vector2.one;
            htrt.offsetMin = Vector2.zero; htrt.offsetMax = Vector2.zero;
            var hTmp = hubTxtGo.GetComponent<TextMeshProUGUI>();
            hTmp.text = "SPIN";
            if (fontDisplay != null) hTmp.font = fontDisplay;
            hTmp.fontSize = 24f;
            hTmp.alignment = TextAlignmentOptions.Center;
            hTmp.color = new Color(0.18f, 0.09f, 0.01f, 1f);
            hTmp.raycastTarget = false;

            // Top brass pointer notch
            var ptrGo = new GameObject("TopPointer", typeof(RectTransform), typeof(Image));
            ptrGo.transform.SetParent(transform, false);
            var prt = ptrGo.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 1f); prt.anchorMax = new Vector2(0.5f, 1f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(28f, 34f);
            prt.anchoredPosition = new Vector2(0f, -6f);
            var pImg = ptrGo.GetComponent<Image>();
            pImg.color = new Color(0.84f, 0.15f, 0.24f, 1f);
            pImg.raycastTarget = false;
        }

        public void SpinToSegment(int targetSegmentIndex, Action onTick, Action onComplete)
        {
            if (_spinning || _rotor == null) return;
            StartCoroutine(SpinRoutine(targetSegmentIndex % 8, onTick, onComplete));
        }

        private IEnumerator SpinRoutine(int segIdx, Action onTick, Action onComplete)
        {
            _spinning = true;
            float targetMod = segIdx * 45f + 22.5f;
            float startDeg = _currentAngleDeg;
            float endDeg = startDeg + 360f * 4f + Mathf.Repeat(targetMod - startDeg, 360f);
            const float dur = 2.4f;
            float elapsed = 0f;
            int lastTickStep = Mathf.FloorToInt(startDeg / 45f);

            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - Mathf.Pow(1f - u, 4f);
                _currentAngleDeg = Mathf.Lerp(startDeg, endDeg, ease);
                _rotor.localRotation = Quaternion.Euler(0f, 0f, _currentAngleDeg);

                int step = Mathf.FloorToInt(_currentAngleDeg / 45f);
                if (step != lastTickStep)
                {
                    lastTickStep = step;
                    onTick?.Invoke();
                }
                yield return null;
            }

            _currentAngleDeg = Mathf.Repeat(endDeg, 360f);
            _rotor.localRotation = Quaternion.Euler(0f, 0f, _currentAngleDeg);
            _spinning = false;
            onComplete?.Invoke();
        }
    }
}
