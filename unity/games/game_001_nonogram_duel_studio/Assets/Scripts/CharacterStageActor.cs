using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Living 3D Ink Master Character Stage Controller (Phase 2 Multi-Part Procedural Spring Upgrade — Option A).
    /// Drives silky damped-spring breathing & ear/body sway, periodic eye-glint/blink shimmer overlay,
    /// parabolic jump arcs with ceramic takeoff dust + tinted ink splash landing bursts,
    /// voice-lip speech cadence pulses, hit recoil, victory dance, comic speech bubbles, and voice barks!
    /// Keeps total APK size strictly under 40 MB with zero skeletal rig regression risk.
    /// </summary>
    public class CharacterStageActor : MonoBehaviour
    {
        public Image characterImage;
        public RectTransform characterRect;
        public RectTransform shadowRect;
        public Image auraImage;
        public Image eyeGlintOverlay;
        public GameObject speechBubbleRoot;
        public TMP_Text speechBubbleText;

        [SerializeField] private float idleBreathSpeed = 2.6f;
        [SerializeField] private float idleBobAmplitude = 7.5f;
        [SerializeField] private float idleSquashAmount = 0.034f;
        [SerializeField] private float earSwayAmplitudeDeg = 2.8f;

        private Vector2 _basePos;
        private Vector3 _baseShadowScale = Vector3.one;
        private Color _activeAuraTint = new Color(0.145f, 0.388f, 0.922f, 1f);
        private bool _captured;
        private bool _actionPlaying;
        private bool _isSpeaking;
        private float _nextBlinkAt;
        private float _blinkTimer;
        private Vector2 _springPosVel;
        private Vector3 _springScaleVel;
        private float _targetTiltX;
        private float _currentTiltX;
        private Color _baseTintColor = Color.white;
        private Coroutine _actionCo;
        private Coroutine _speechCo;

        private void Awake()
        {
            CaptureBase();
            EnsureEyeGlintOverlay();
            if (speechBubbleRoot != null) speechBubbleRoot.SetActive(false);
            _nextBlinkAt = Time.unscaledTime + UnityEngine.Random.Range(2.4f, 4.6f);
        }

        private void OnEnable()
        {
            CaptureBase();
            EnsureEyeGlintOverlay();
            _actionPlaying = false;
            _isSpeaking = false;
            _nextBlinkAt = Time.unscaledTime + UnityEngine.Random.Range(2.0f, 4.2f);
        }

        private void CaptureBase()
        {
            if (_captured) return;
            if (characterRect == null && characterImage != null) characterRect = characterImage.rectTransform;
            if (characterRect != null)
            {
                _basePos = characterRect.anchoredPosition;
                _captured = true;
            }
            if (shadowRect != null) _baseShadowScale = shadowRect.localScale;
        }

        private void EnsureEyeGlintOverlay()
        {
            if (eyeGlintOverlay != null || characterRect == null) return;
            var existing = characterRect.Find("EyeGlintOverlay");
            if (existing != null)
            {
                eyeGlintOverlay = existing.GetComponent<Image>();
                return;
            }

            var glintGo = new GameObject("EyeGlintOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            glintGo.transform.SetParent(characterRect, false);
            var grt = glintGo.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.42f, 0.56f);
            grt.anchorMax = new Vector2(0.58f, 0.68f);
            grt.offsetMin = Vector2.zero;
            grt.offsetMax = Vector2.zero;
            eyeGlintOverlay = glintGo.GetComponent<Image>();
            var circleSprite = Resources.Load<Sprite>("Art/UI/CircleDot");
            if (circleSprite != null) eyeGlintOverlay.sprite = circleSprite;
            eyeGlintOverlay.color = new Color(1f, 0.98f, 0.88f, 0f);
            eyeGlintOverlay.raycastTarget = false;
        }

        private void Update()
        {
            if (!_captured || characterRect == null) return;

            UpdatePeriodicEyeGlint();

            if (_actionPlaying) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (dt <= 0.0001f) return;
            float t = Time.unscaledTime * idleBreathSpeed;
            float s = Mathf.Sin(t);
            float sway = Mathf.Sin(t * 0.52f) + 0.35f * Mathf.Cos(t * 1.15f);

            // Subtle rhythmic voice-lip micro-pulse while the Ink Master speaks!
            float lipPulse = _isSpeaking ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 15.5f)) * 0.042f : 0f;

            _currentTiltX = Mathf.Lerp(_currentTiltX, _targetTiltX, 1f - Mathf.Exp(-14f * dt));

            Vector2 targetPos = _basePos + new Vector2(sway * 4.5f + _currentTiltX * 18f, s * idleBobAmplitude + lipPulse * 48f);
            Vector3 targetScale = new Vector3(
                1f - s * idleSquashAmount + lipPulse * 0.55f,
                1f + s * idleSquashAmount + lipPulse,
                1f);

            characterRect.anchoredPosition = Vector2.SmoothDamp(characterRect.anchoredPosition, targetPos, ref _springPosVel, 0.08f, Mathf.Infinity, dt);
            characterRect.localScale = Vector3.SmoothDamp(characterRect.localScale, targetScale, ref _springScaleVel, 0.08f, Mathf.Infinity, dt);
            characterRect.localRotation = Quaternion.Euler(0f, -_currentTiltX * 18f, sway * earSwayAmplitudeDeg - _currentTiltX * 4.5f);

            if (shadowRect != null)
            {
                float sh = 1f - Mathf.Max(0f, s) * 0.13f;
                shadowRect.localScale = _baseShadowScale * sh;
            }
        }

        private void UpdatePeriodicEyeGlint()
        {
            if (eyeGlintOverlay == null) return;
            float now = Time.unscaledTime;
            if (_blinkTimer > 0f)
            {
                _blinkTimer -= Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(1f - (_blinkTimer / 0.26f));
                float alpha = Mathf.Sin(u * Mathf.PI) * 0.62f;
                eyeGlintOverlay.color = new Color(1f, 0.98f, 0.86f, alpha);
                float scale = Mathf.Lerp(0.45f, 1.15f, Mathf.Sin(u * Mathf.PI));
                eyeGlintOverlay.rectTransform.localScale = new Vector3(scale, scale * (1f - 0.55f * Mathf.Sin(u * Mathf.PI)), 1f);
                if (_blinkTimer <= 0f)
                {
                    eyeGlintOverlay.color = new Color(1f, 0.98f, 0.86f, 0f);
                }
            }
            else if (now >= _nextBlinkAt)
            {
                _blinkTimer = 0.26f;
                _nextBlinkAt = now + UnityEngine.Random.Range(3.2f, 5.8f);
            }
        }

        public void SetCharacterVisual(Sprite cutoutSprite, Color auraTint, bool showFireAura = false)
        {
            _activeAuraTint = auraTint;
            if (characterImage != null && cutoutSprite != null)
            {
                characterImage.sprite = cutoutSprite;
                characterImage.preserveAspect = true;
                characterImage.color = _baseTintColor;
            }
            if (auraImage != null)
            {
                auraImage.color = showFireAura
                    ? new Color(0.98f, 0.52f, 0.16f, 0.72f)
                    : new Color(auraTint.r, auraTint.g, auraTint.b, 0.45f);
            }
        }

        public void SetLockedTint(bool isLocked)
        {
            _baseTintColor = isLocked ? new Color(0.72f, 0.76f, 0.84f, 0.94f) : Color.white;
            if (characterImage != null)
            {
                characterImage.color = _baseTintColor;
            }
        }

        public void ApplyInteractiveTilt(float normalizedX)
        {
            _targetTiltX = Mathf.Clamp(normalizedX, -1f, 1f);
        }

        public void ClearInteractiveTilt()
        {
            _targetTiltX = 0f;
        }

        public void PlayEntrancePop(int slideDir)
        {
            if (!isActiveAndEnabled) return;
            CaptureBase();
            if (_actionCo != null) StopCoroutine(_actionCo);
            _actionCo = StartCoroutine(EntrancePopRoutine(slideDir));
        }

        private IEnumerator EntrancePopRoutine(int slideDir)
        {
            _actionPlaying = true;
            float offset = slideDir == 0 ? 0f : Mathf.Sign(slideDir) * 90f;
            yield return StudioEase.Tween(0.24f, e =>
            {
                characterRect.anchoredPosition = _basePos + new Vector2(Mathf.Lerp(offset, 0f, e), Mathf.Sin(e * Mathf.PI) * 18f);
                float sc = Mathf.Lerp(0.84f, 1f, e);
                characterRect.localScale = new Vector3(sc, sc, 1f);
                characterRect.localRotation = Quaternion.Euler(0f, Mathf.Lerp(slideDir * -16f, 0f, e), 0f);
            }, StudioEase.OutBack);
            characterRect.anchoredPosition = _basePos;
            characterRect.localScale = Vector3.one;
            characterRect.localRotation = Quaternion.identity;
            _springPosVel = Vector2.zero;
            _springScaleVel = Vector3.zero;
            _actionPlaying = false;
        }

        public void PlayJumpCelebrate(float jumpHeight = 76f, bool playSound = true)
        {
            if (!isActiveAndEnabled) return;
            CaptureBase();
            if (_actionCo != null) StopCoroutine(_actionCo);
            _actionCo = StartCoroutine(JumpArcRoutine(jumpHeight, playSound));
        }

        public void PlayVictoryDance()
        {
            if (!isActiveAndEnabled) return;
            CaptureBase();
            if (_actionCo != null) StopCoroutine(_actionCo);
            _actionCo = StartCoroutine(VictoryDanceRoutine());
        }

        public void PlayHitRecoil()
        {
            if (!isActiveAndEnabled) return;
            CaptureBase();
            if (_actionCo != null) StopCoroutine(_actionCo);
            _actionCo = StartCoroutine(HitRecoilRoutine());
        }

        public void Speak(string line, string voiceCue = "sfx_voice_playful", float holdSeconds = 2.8f)
        {
            if (!isActiveAndEnabled || speechBubbleRoot == null || speechBubbleText == null) return;
            if (!string.IsNullOrEmpty(voiceCue)) NonogramSoundStudio.Instance?.PlayVoiceBark(voiceCue);
            if (_speechCo != null) StopCoroutine(_speechCo);
            _speechCo = StartCoroutine(SpeechBubbleRoutine(line, holdSeconds));
        }

        private IEnumerator JumpArcRoutine(float height, bool playSound)
        {
            _actionPlaying = true;
            // Anticipation crouch
            yield return StudioEase.Tween(0.08f, e =>
            {
                characterRect.anchoredPosition = _basePos + new Vector2(0f, -11f * e);
                characterRect.localScale = new Vector3(1f + 0.15f * e, 1f - 0.16f * e, 1f);
            }, StudioEase.OutCubic);

            if (playSound) NonogramSoundStudio.Instance?.PlayCharacterJump();
            // Takeoff ceramic dust puff at feet
            RectTransform feetTarget = shadowRect != null ? shadowRect : characterRect;
            PooledUiParticleSystem.Instance?.BurstAtRect(feetTarget, new Color(0.84f, 0.88f, 0.96f, 0.9f), count: 8, speed: 170f, lifetime: 0.36f, sizePx: 11f);

            // Parabolic airtime with stretch & playful mid-air tilt
            const float airDur = 0.42f;
            float t = 0f;
            while (t < airDur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / airDur);
                float arc = 4f * u * (1f - u);
                characterRect.anchoredPosition = _basePos + new Vector2(0f, arc * height);
                float stretch = Mathf.Sin(u * Mathf.PI);
                characterRect.localScale = new Vector3(1f - stretch * 0.09f, 1f + stretch * 0.13f, 1f);
                characterRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * Mathf.PI * 2f) * 7f);
                if (shadowRect != null) shadowRect.localScale = _baseShadowScale * Mathf.Lerp(1f, 0.48f, arc);
                yield return null;
            }

            // Landing ink splash burst matching mascot's signature ink color!
            PooledUiParticleSystem.Instance?.BurstAtRect(feetTarget, _activeAuraTint, count: 10, speed: 220f, lifetime: 0.40f, sizePx: 12f);

            // Landing spring settle
            yield return StudioEase.Tween(0.16f, e =>
            {
                float bounce = Mathf.Sin(e * Mathf.PI);
                characterRect.anchoredPosition = _basePos + new Vector2(0f, -8f * bounce);
                characterRect.localScale = new Vector3(1f + 0.12f * bounce, 1f - 0.11f * bounce, 1f);
                characterRect.localRotation = Quaternion.identity;
                if (shadowRect != null) shadowRect.localScale = _baseShadowScale;
            }, StudioEase.OutBack);

            characterRect.anchoredPosition = _basePos;
            characterRect.localScale = Vector3.one;
            characterRect.localRotation = Quaternion.identity;
            _springPosVel = Vector2.zero;
            _springScaleVel = Vector3.zero;
            _actionPlaying = false;
        }

        private IEnumerator VictoryDanceRoutine()
        {
            for (int hop = 0; hop < 3; hop++)
            {
                yield return JumpArcRoutine(hop == 2 ? 96f : 62f, playSound: hop == 0);
                yield return new WaitForSecondsRealtime(0.08f);
            }
        }

        private IEnumerator HitRecoilRoutine()
        {
            _actionPlaying = true;
            Color orig = characterImage != null ? characterImage.color : Color.white;
            const float dur = 0.34f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float decay = 1f - u;
                characterRect.anchoredPosition = _basePos + new Vector2(Mathf.Sin(u * 38f) * 18f * decay, -6f * decay);
                characterRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * 38f) * 9f * decay);
                if (characterImage != null) characterImage.color = Color.Lerp(new Color(1f, 0.58f, 0.64f, 1f), orig, u);
                yield return null;
            }
            if (characterImage != null) characterImage.color = orig;
            characterRect.anchoredPosition = _basePos;
            characterRect.localRotation = Quaternion.identity;
            _springPosVel = Vector2.zero;
            _actionPlaying = false;
        }

        private IEnumerator SpeechBubbleRoutine(string fullLine, float holdSeconds)
        {
            if (string.IsNullOrEmpty(fullLine)) yield break;
            _isSpeaking = true;
            speechBubbleRoot.SetActive(true);
            var brt = speechBubbleRoot.GetComponent<RectTransform>();
            if (brt != null) brt.SetAsLastSibling();
            speechBubbleText.textWrappingMode = TextWrappingModes.Normal;
            speechBubbleText.overflowMode = TextOverflowModes.Overflow;
            speechBubbleText.text = "";

            yield return StudioEase.Tween(0.10f, e =>
            {
                if (brt != null) brt.localScale = Vector3.one * e;
            }, StudioEase.OutBack);

            if (brt != null) brt.localScale = Vector3.one;

            const float typeDuration = 0.16f;
            float elapsed = 0f;
            while (elapsed < typeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                int shown = Mathf.Clamp(Mathf.CeilToInt((elapsed / typeDuration) * fullLine.Length), 1, fullLine.Length);
                speechBubbleText.text = fullLine.Substring(0, shown);
                yield return null;
            }
            speechBubbleText.text = fullLine;

            // Keep lip pulse animated for initial voice delivery, then settle calmly while player reads
            yield return new WaitForSecondsRealtime(Mathf.Min(0.75f, holdSeconds));
            _isSpeaking = false;
            float remainingHold = Mathf.Max(0.2f, holdSeconds - 0.75f);
            yield return new WaitForSecondsRealtime(remainingHold);

            yield return StudioEase.Tween(0.14f, e =>
            {
                if (brt != null) brt.localScale = Vector3.one * (1f - e);
            }, StudioEase.OutCubic);
            speechBubbleRoot.SetActive(false);
        }
    }
}
