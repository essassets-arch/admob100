using System;
using System.Collections;
using Emperor.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Carrom Clash v4.0 — Physical 8-Wedge Royal Sapphire Casino Lucky Wheel.
    /// - 3 Ways to Spin: tap the raised 3D golden center `SPIN` hub (raycastTarget = true!),
    ///   flick-drag directly on the wheel with your thumb, OR tap the `SPIN FREE` CTA button!
    /// - 16 warm chasing perimeter LEDs, 8 brass divider pins, spring-loaded top ruby/gold flapper
    ///   needle with pitch-mapped wooden pin clacks & haptic ticks, and tangential upright reward labels.
    /// - Strictly synchronized 1:1 with `EssDailyHooksController.DefaultWheelSegments`.
    /// </summary>
    public class CarromLuckyWheelView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform _wheelRotator;
        private RectTransform _pointerFlapper;
        private Image _winFlashGlow;
        private Button _centerSpinBtn;
        private CarromSoundStudio _sound;

        private bool _isSpinning;
        private readonly TMP_Text[] _wedgeMainLabels = new TMP_Text[8];
        private readonly TMP_Text[] _wedgeSubLabels = new TMP_Text[8];
        private readonly EssSpinnerSegment[] _wedgeSegments = new EssSpinnerSegment[8];
        private TMP_Text _hubSpinLabel;
        private float _currentWheelAngle = 0f;
        private float _flapperAngle = 0f;
        private float _flapperVel = 0f;
        private float _dragAccumulatedPx = 0f;
        private Texture2D _wheelTex;
        private Sprite _wheelSprite;
        private Texture2D _pointerTex;
        private Sprite _pointerSprite;

        public bool IsSpinning => _isSpinning;

        public void ApplyLocalization(string spinLabel, string jackpotLabel, string chestLabel, string coinsLabel, string oneKeyLabel, string keysFormat, ITextPreprocessor preprocessor = null)
        {
            if (_hubSpinLabel != null)
            {
                if (preprocessor != null) _hubSpinLabel.textPreprocessor = preprocessor;
                _hubSpinLabel.text = spinLabel;
            }
            for (int i = 0; i < _wedgeSegments.Length; i++)
            {
                var seg = _wedgeSegments[i];
                if (string.IsNullOrEmpty(seg.Id) && seg.Coins == 0 && seg.GoldenKeys == 0) continue;
                bool isJackpot = seg.Coins >= 1000;
                bool isKey = seg.GoldenKeys > 0 && !isJackpot;
                if (_wedgeMainLabels[i] != null)
                {
                    if (preprocessor != null) _wedgeMainLabels[i].textPreprocessor = preprocessor;
                    _wedgeMainLabels[i].text = isJackpot ? "1,500" : isKey ? (seg.GoldenKeys == 1 ? oneKeyLabel : string.Format(keysFormat, seg.GoldenKeys)) : $"+{seg.Coins}";
                }
                if (_wedgeSubLabels[i] != null)
                {
                    if (preprocessor != null) _wedgeSubLabels[i].textPreprocessor = preprocessor;
                    _wedgeSubLabels[i].text = isJackpot ? jackpotLabel : isKey ? chestLabel : coinsLabel;
                }
            }
        }
        public RectTransform WheelRect => _wheelRotator;
        public Button CenterSpinButton => _centerSpinBtn;

        public event Action OnSpinRequested;

        public void BuildWheel(
            Transform parent,
            CarromSoundStudio sound,
            TMP_FontAsset fontDisplay,
            TMP_FontAsset fontMono,
            Sprite coinSprite,
            Sprite keySprite)
        {
            _sound = sound;

            // Ensure wheel container receives thumb flick gestures directly!
            var hitArea = parent.GetComponent<Image>() ?? parent.gameObject.AddComponent<Image>();
            hitArea.color = new Color(0f, 0f, 0f, 0.001f);
            hitArea.raycastTarget = true;

            // Soft golden radial aura behind wheel
            var glowGo = new GameObject("WheelWinGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(parent, false);
            var grt = glowGo.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.03f, 0.01f);
            grt.anchorMax = new Vector2(0.97f, 0.95f);
            grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
            _winFlashGlow = glowGo.GetComponent<Image>();
            _winFlashGlow.sprite = BuildRadialGlowSprite(128);
            _winFlashGlow.color = new Color(0.99f, 0.83f, 0.30f, 0.24f);
            _winFlashGlow.preserveAspect = true;
            _winFlashGlow.raycastTarget = false;

            // Main Rotating 8-Wedge Sculpted Wheel
            var wheelGo = new GameObject("PhysicalWheel8Wedge", typeof(RectTransform), typeof(Image));
            wheelGo.transform.SetParent(parent, false);
            _wheelRotator = wheelGo.GetComponent<RectTransform>();
            _wheelRotator.anchorMin = new Vector2(0.07f, 0.03f);
            _wheelRotator.anchorMax = new Vector2(0.93f, 0.89f);
            _wheelRotator.offsetMin = Vector2.zero; _wheelRotator.offsetMax = Vector2.zero;

            _wheelTex = BuildSculpted8WedgeWheelTexture(512);
            _wheelSprite = Sprite.Create(_wheelTex, new Rect(0, 0, _wheelTex.width, _wheelTex.height), new Vector2(0.5f, 0.5f), 100f);
            var wheelImg = wheelGo.GetComponent<Image>();
            wheelImg.sprite = _wheelSprite;
            wheelImg.preserveAspect = true;
            wheelImg.raycastTarget = false;

            // Mount 8 Tangential Upright Reward Labels synced 1:1 with EssDailyHooksController.DefaultWheelSegments
            var segs = EssDailyHooksController.DefaultWheelSegments;
            for (int i = 0; i < segs.Length; i++)
            {
                var seg = segs[i];
                float degClockwise = i * 45f;
                var slotGo = new GameObject($"WedgeLabel_{i}", typeof(RectTransform));
                slotGo.transform.SetParent(_wheelRotator, false);
                var srt = slotGo.GetComponent<RectTransform>();
                srt.anchorMin = Vector2.zero;
                srt.anchorMax = Vector2.one;
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.offsetMin = Vector2.zero;
                srt.offsetMax = Vector2.zero;
                srt.localRotation = Quaternion.Euler(0f, 0f, -degClockwise);

                bool isJackpot = seg.Coins >= 1000;
                bool isKey = seg.GoldenKeys > 0 && !isJackpot;
                string mainLbl = isJackpot ? "1,500" : isKey ? (seg.GoldenKeys == 1 ? "1 KEY" : $"{seg.GoldenKeys} KEYS") : $"+{seg.Coins}";
                string subLbl = isJackpot ? "JACKPOT" : isKey ? "CHEST" : "COINS";

                var txtGo = new GameObject("PrizeTxt", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(slotGo.transform, false);
                var trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0.32f, 0.74f);
                trt.anchorMax = new Vector2(0.68f, 0.87f);
                trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                var tmp = txtGo.GetComponent<TextMeshProUGUI>();
                tmp.font = fontDisplay != null ? fontDisplay : fontMono;
                tmp.text = mainLbl;
                tmp.fontSize = isJackpot ? 31f : 27f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = isJackpot ? new Color(0.17f, 0.08f, 0.00f, 1f) : Color.white;
                tmp.raycastTarget = false;
                if (i < _wedgeMainLabels.Length) _wedgeMainLabels[i] = tmp;
                if (i < _wedgeSegments.Length) _wedgeSegments[i] = seg;

                var subGo = new GameObject("PrizeSub", typeof(RectTransform), typeof(TextMeshProUGUI));
                subGo.transform.SetParent(slotGo.transform, false);
                var subRt = subGo.GetComponent<RectTransform>();
                subRt.anchorMin = new Vector2(0.34f, 0.65f);
                subRt.anchorMax = new Vector2(0.66f, 0.75f);
                subRt.offsetMin = Vector2.zero; subRt.offsetMax = Vector2.zero;
                var stmp = subGo.GetComponent<TextMeshProUGUI>();
                stmp.font = fontDisplay != null ? fontDisplay : fontMono;
                stmp.text = subLbl;
                stmp.fontSize = 14f;
                stmp.fontStyle = FontStyles.Bold;
                stmp.alignment = TextAlignmentOptions.Center;
                stmp.color = isJackpot ? new Color(0.24f, 0.11f, 0.01f, 0.90f) : new Color(0.95f, 0.98f, 1f, 0.86f);
                stmp.raycastTarget = false;
                if (i < _wedgeSubLabels.Length) _wedgeSubLabels[i] = stmp;
            }

            // CLICKABLE 3D Sculpted Golden Center SPIN Button (Fixes non-rolling hub bug!)
            var hubGo = new GameObject("WheelCenterSpinButton", typeof(RectTransform), typeof(Image), typeof(Button));
            hubGo.transform.SetParent(parent, false);
            var hrt = hubGo.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.39f, 0.35f);
            hrt.anchorMax = new Vector2(0.61f, 0.57f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            var hubImg = hubGo.GetComponent<Image>();
            hubImg.sprite = BuildBrassHubSprite(160);
            hubImg.preserveAspect = true;
            hubImg.raycastTarget = true;
            _centerSpinBtn = hubGo.GetComponent<Button>();
            _centerSpinBtn.targetGraphic = hubImg;
            _centerSpinBtn.onClick.AddListener(() =>
            {
                if (!_isSpinning) OnSpinRequested?.Invoke();
            });

            var hubTxtGo = new GameObject("HubTxt", typeof(RectTransform), typeof(TextMeshProUGUI));
            hubTxtGo.transform.SetParent(hubGo.transform, false);
            var htrt = hubTxtGo.GetComponent<RectTransform>();
            htrt.anchorMin = Vector2.zero; htrt.anchorMax = Vector2.one;
            htrt.offsetMin = Vector2.zero; htrt.offsetMax = Vector2.zero;
            var htmp = hubTxtGo.GetComponent<TextMeshProUGUI>();
            htmp.font = fontDisplay;
            htmp.text = "SPIN";
            htmp.fontSize = 24f;
            htmp.fontStyle = FontStyles.Bold;
            htmp.alignment = TextAlignmentOptions.Center;
            htmp.color = new Color(0.17f, 0.08f, 0.00f, 1f);
            htmp.raycastTarget = false;
            _hubSpinLabel = htmp;

            // Articulated Spring-Loaded Ruby & Gold Top Flapper Pointer (pivots from top brass hinge!)
            var ptrGo = new GameObject("TopFlapperPointer", typeof(RectTransform), typeof(Image));
            ptrGo.transform.SetParent(parent, false);
            _pointerFlapper = ptrGo.GetComponent<RectTransform>();
            _pointerFlapper.anchorMin = new Vector2(0.435f, 0.81f);
            _pointerFlapper.anchorMax = new Vector2(0.565f, 0.995f);
            _pointerFlapper.pivot = new Vector2(0.5f, 0.86f);
            _pointerFlapper.offsetMin = Vector2.zero; _pointerFlapper.offsetMax = Vector2.zero;
            _pointerTex = BuildBrassPointerTexture(96, 128);
            _pointerSprite = Sprite.Create(_pointerTex, new Rect(0, 0, _pointerTex.width, _pointerTex.height), new Vector2(0.5f, 0.86f), 100f);
            var ptrImg = ptrGo.GetComponent<Image>();
            ptrImg.sprite = _pointerSprite;
            ptrImg.preserveAspect = true;
            ptrImg.raycastTarget = false;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragAccumulatedPx = 0f;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isSpinning) return;
            _dragAccumulatedPx += eventData.delta.magnitude;
            if (_wheelRotator != null)
            {
                _currentWheelAngle += eventData.delta.x * 0.25f;
                _wheelRotator.localRotation = Quaternion.Euler(0f, 0f, _currentWheelAngle);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_isSpinning) return;
            if (_dragAccumulatedPx >= 26f)
            {
                OnSpinRequested?.Invoke();
            }
        }

        public void SpinToOutcome(EssSpinnerOutcome outcome, Action<EssSpinnerOutcome, Vector3> onComplete)
        {
            if (_isSpinning || _wheelRotator == null) return;
            StartCoroutine(SpinRoutine(outcome, onComplete));
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _isSpinning = false;
            _flapperVel = 0f;
            _flapperAngle = 0f;
        }

        private void OnDestroy()
        {
            if (_wheelTex != null) { Destroy(_wheelTex); _wheelTex = null; }
            if (_pointerTex != null) { Destroy(_pointerTex); _pointerTex = null; }
        }

        private void Update()
        {
            if (_pointerFlapper != null)
            {
                float dt = Mathf.Min(0.033f, Time.unscaledDeltaTime);
                const float stiffness = 360f;
                const float damping = 18f;
                float accel = -stiffness * _flapperAngle - damping * _flapperVel;
                _flapperVel += accel * dt;
                _flapperAngle = Mathf.Clamp(_flapperAngle + _flapperVel * dt, -38f, 18f);
                _pointerFlapper.localRotation = Quaternion.Euler(0f, 0f, _flapperAngle);
            }
        }

        private IEnumerator SpinRoutine(EssSpinnerOutcome outcome, Action<EssSpinnerOutcome, Vector3> onComplete)
        {
            _isSpinning = true;
            _sound?.PlayStrikerFlick(0.75f);

            float startAngle = _currentWheelAngle;
            float desiredMod = Mathf.Repeat(outcome.SegmentIndex * 45f, 360f);
            float currentMod = Mathf.Repeat(startAngle, 360f);
            float deltaToTarget = Mathf.Repeat(desiredMod - currentMod, 360f);
            float organicOffset = UnityEngine.Random.Range(-6.5f, 6.5f);
            float totalDelta = 360f * 6f + deltaToTarget + organicOffset;
            float endAngle = startAngle + totalDelta;

            int lastPinBucket = Mathf.FloorToInt((startAngle + 22.5f) / 45f);
            const float spinDur = 3.75f;
            float elapsed = 0f;

            while (elapsed < spinDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / spinDur);

                float eased = u < 0.94f
                    ? 1f - Mathf.Pow(1f - (u / 0.94f), 4.2f) * 0.992f
                    : 0.992f + 0.008f * Mathf.Sin(((u - 0.94f) / 0.06f) * Mathf.PI * 0.5f);

                _currentWheelAngle = Mathf.LerpUnclamped(startAngle, endAngle, eased);
                _wheelRotator.localRotation = Quaternion.Euler(0f, 0f, _currentWheelAngle);

                int pinBucket = Mathf.FloorToInt((_currentWheelAngle + 22.5f) / 45f);
                if (pinBucket > lastPinBucket)
                {
                    lastPinBucket = pinBucket;
                    _flapperVel = -Mathf.Lerp(640f, 310f, u);
                    _flapperAngle = Mathf.Min(_flapperAngle, -14f);
                    _sound?.PlayWheelTick(Mathf.Lerp(1.26f, 0.86f, u));
                    _sound?.TriggerHaptic(0);
                }

                if (_winFlashGlow != null)
                {
                    _winFlashGlow.color = new Color(0.99f, 0.83f, 0.30f, Mathf.Lerp(0.18f, 0.44f, u));
                }
                yield return null;
            }

            _currentWheelAngle = endAngle;
            _wheelRotator.localRotation = Quaternion.Euler(0f, 0f, _currentWheelAngle);

            float pulseT = 0f;
            while (pulseT < 0.42f)
            {
                pulseT += Time.unscaledDeltaTime;
                float a = 0.25f + 0.55f * Mathf.Sin((pulseT / 0.42f) * Mathf.PI);
                if (_winFlashGlow != null) _winFlashGlow.color = new Color(0.99f, 0.88f, 0.38f, a);
                yield return null;
            }
            if (_winFlashGlow != null) _winFlashGlow.color = new Color(0.99f, 0.83f, 0.30f, 0.24f);

            _isSpinning = false;
            onComplete?.Invoke(outcome, _wheelRotator.position);
        }

        private static Texture2D BuildSculpted8WedgeWheelTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var cols = new Color32[size * size];
            float half = (size - 1) * 0.5f;

            // Luxury Private-Club Casino Jewel Wedges synced 1:1 with EssDailyHooksController.DefaultWheelSegments:
            // 0:+100 Obsidian Slate, 1:+150 Roasted Espresso, 2:+250 Club Emerald, 3:1 KEY Royal Plum,
            // 4:+400 Deep Petrol Teal, 5:+600 Velvet Burgundy, 6:2 KEYS Smoked Charcoal, 7:1,500 JACKPOT Brushed 24k Gold!
            Color[] wedgeOuter =
            {
                new Color(0.145f, 0.169f, 0.216f, 1f), // +100 Obsidian Slate
                new Color(0.243f, 0.173f, 0.133f, 1f), // +150 Roasted Walnut
                new Color(0.067f, 0.412f, 0.278f, 1f), // +250 Club Emerald
                new Color(0.267f, 0.149f, 0.349f, 1f), // 1 KEY Royal Plum
                new Color(0.075f, 0.314f, 0.341f, 1f), // +400 Deep Petrol Teal
                new Color(0.565f, 0.114f, 0.196f, 1f), // +600 Velvet Burgundy
                new Color(0.165f, 0.153f, 0.165f, 1f), // 2 KEYS Smoked Charcoal
                new Color(0.859f, 0.678f, 0.318f, 1f)  // 1,500 JACKPOT Brushed 24k Champagne Gold
            };

            Color goldHi = new Color(0.957f, 0.867f, 0.631f, 1f);
            Color goldMid = new Color(0.757f, 0.565f, 0.251f, 1f);
            Color goldDark = new Color(0.376f, 0.251f, 0.106f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.995f) { cols[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                    // Polished Gold Outer Bezel (0.89..0.995) + 16 Glowing Perimeter LEDs
                    if (r >= 0.89f)
                    {
                        float rimU = (r - 0.89f) / 0.105f;
                        float sheen = Mathf.Clamp01(1f - Mathf.Abs(rimU - 0.38f) * 2.2f);
                        float light = 0.72f + 0.28f * (-dx * 0.45f + dy * 0.85f);
                        Color c = Color.Lerp(goldDark, Color.Lerp(goldMid, goldHi, sheen), Mathf.Clamp01(light));

                        float cw = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, 360f);
                        float bulbAng = Mathf.Round(cw / 22.5f) * 22.5f * Mathf.Deg2Rad;
                        float bx = Mathf.Sin(bulbAng) * 0.942f;
                        float by = Mathf.Cos(bulbAng) * 0.942f;
                        float bd = Mathf.Sqrt((dx - bx) * (dx - bx) + (dy - by) * (dy - by));
                        if (bd < 0.032f)
                        {
                            float bt = bd / 0.032f;
                            c = bt < 0.52f ? Color.white : Color.Lerp(goldHi, c, (bt - 0.52f) / 0.48f);
                        }

                        c.a = Mathf.Clamp01((0.995f - r) * 45f);
                        cols[y * size + x] = c;
                        continue;
                    }

                    float cwDeg = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, 360f);
                    int segIdx = Mathf.FloorToInt(Mathf.Repeat(cwDeg + 22.5f, 360f) / 45f) % 8;
                    float distFromBoundary = Mathf.Abs(Mathf.Repeat(cwDeg + 22.5f, 45f) - 22.5f);
                    float boundaryDeg = 22.5f - distFromBoundary;

                    Color baseC = wedgeOuter[segIdx];
                    float radialShade = Mathf.Lerp(0.58f, 1.08f, r / 0.89f);
                    Color pixel = new Color(
                        Mathf.Clamp01(baseC.r * radialShade),
                        Mathf.Clamp01(baseC.g * radialShade),
                        Mathf.Clamp01(baseC.b * radialShade),
                        1f);

                    // Crisp champagne-gold divider spokes
                    float spokeHalfDeg = Mathf.Max(0.75f, 1.55f / Mathf.Max(0.28f, r));
                    if (boundaryDeg < spokeHalfDeg)
                    {
                        pixel = Color.Lerp(goldHi, goldMid, boundaryDeg / spokeHalfDeg);
                    }

                    // 8 Raised Brass Perimeter Divider Pins at r = 0.865
                    float pinAng = (Mathf.Round((cwDeg - 22.5f) / 45f) * 45f + 22.5f) * Mathf.Deg2Rad;
                    float px = Mathf.Sin(pinAng) * 0.865f;
                    float py = Mathf.Cos(pinAng) * 0.865f;
                    float pd = Mathf.Sqrt((dx - px) * (dx - px) + (dy - py) * (dy - py));
                    if (pd < 0.032f)
                    {
                        float pu = pd / 0.032f;
                        pixel = pu < 0.48f ? Color.white : Color.Lerp(goldHi, goldDark, (pu - 0.48f) / 0.52f);
                    }

                    cols[y * size + x] = pixel;
                }
            }

            tex.SetPixels32(cols);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D BuildBrassPointerTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var cols = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float u = ((float)x / (w - 1)) * 2f - 1f;
                    float halfW = v < 0.72f ? Mathf.Lerp(0.04f, 0.74f, v / 0.72f) : Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((v - 0.72f) / 0.28f, 2f))) * 0.74f;
                    if (Mathf.Abs(u) > halfW) { cols[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    bool border = Mathf.Abs(u) > halfW - 0.14f || v < 0.12f;
                    Color body = Color.Lerp(new Color(0.88f, 0.11f, 0.28f, 1f), new Color(0.62f, 0.06f, 0.18f, 1f), Mathf.Abs(u));
                    Color rim = Color.Lerp(new Color(0.996f, 0.94f, 0.54f, 1f), new Color(0.85f, 0.47f, 0.02f, 1f), (u + 1f) * 0.5f);
                    cols[y * w + x] = border ? rim : body;
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            return tex;
        }

        private static Sprite BuildBrassHubSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var cols = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.97f) { cols[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    Color c;
                    if (r > 0.86f)
                    {
                        c = Color.white;
                    }
                    else
                    {
                        float lt = Mathf.Sqrt((dx + 0.26f) * (dx + 0.26f) + (dy - 0.28f) * (dy - 0.28f)) / 1.15f;
                        c = lt < 0.35f
                            ? Color.Lerp(new Color(1f, 0.98f, 0.88f, 1f), new Color(0.99f, 0.88f, 0.28f, 1f), lt / 0.35f)
                            : Color.Lerp(new Color(0.99f, 0.88f, 0.28f, 1f), new Color(0.80f, 0.42f, 0.02f, 1f), Mathf.Clamp01((lt - 0.35f) / 0.65f));
                    }
                    c.a = Mathf.Clamp01((0.97f - r) * 30f);
                    cols[y * size + x] = c;
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildRadialGlowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var cols = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    cols[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
