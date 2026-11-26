using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Living 3D Ink Master Character Stage Controller.
    /// Drives lively idle breathing squash-and-stretch, parabolic jump arcs with shrinking floor shadows,
    /// combo celebration double-hops, Ink Splash hit recoil, victory dance, comic speech bubbles, and voice barks!
    /// </summary>
    public class CharacterStageActor : MonoBehaviour
    {
        public Image characterImage;
        public RectTransform characterRect;
        public RectTransform shadowRect;
        public Image auraImage;
        public GameObject speechBubbleRoot;
        public TMP_Text speechBubbleText;

        [SerializeField] private float idleBreathSpeed = 2.6f;
        [SerializeField] private float idleBobAmplitude = 7f;
        [SerializeField] private float idleSquashAmount = 0.032f;

        private Vector2 _basePos;
        private Vector3 _baseShadowScale = Vector3.one;
        private bool _captured;
        private bool _actionPlaying;
        private Coroutine _actionCo;
        private Coroutine _speechCo;

        private void Awake()
        {
            CaptureBase();
            if (speechBubbleRoot != null) speechBubbleRoot.SetActive(false);
        }

        private void OnEnable()
        {
            CaptureBase();
            _actionPlaying = false;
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

        private void Update()
        {
            if (!_captured || _actionPlaying || characterRect == null) return;
            float t = Time.unscaledTime * idleBreathSpeed;
            float s = Mathf.Sin(t);
            float c = Mathf.Cos(t * 0.5f);

            characterRect.anchoredPosition = _basePos + new Vector2(0f, s * idleBobAmplitude);
            characterRect.localScale = new Vector3(1f - s * idleSquashAmount, 1f + s * idleSquashAmount, 1f);
            characterRect.localRotation = Quaternion.Euler(0f, 0f, c * 2.2f);

            if (shadowRect != null)
            {
                float sh = 1f - Mathf.Max(0f, s) * 0.12f;
                shadowRect.localScale = _baseShadowScale * sh;
            }
        }

        public void SetCharacterVisual(Sprite cutoutSprite, Color auraTint, bool showFireAura = false)
        {
            if (characterImage != null && cutoutSprite != null)
            {
                characterImage.sprite = cutoutSprite;
                characterImage.preserveAspect = true;
            }
            if (auraImage != null)
            {
                auraImage.color = showFireAura
                    ? new Color(0.98f, 0.52f, 0.16f, 0.72f)
                    : new Color(auraTint.r, auraTint.g, auraTint.b, 0.45f);
            }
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
            // Anticipation squash
            yield return StudioEase.Tween(0.08f, e =>
            {
                characterRect.anchoredPosition = _basePos + new Vector2(0f, -10f * e);
                characterRect.localScale = new Vector3(1f + 0.14f * e, 1f - 0.15f * e, 1f);
            }, StudioEase.OutCubic);

            if (playSound) NonogramSoundStudio.Instance?.PlayCharacterJump();

            // Parabolic airtime with stretch
            const float airDur = 0.42f;
            float t = 0f;
            while (t < airDur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / airDur);
                float arc = 4f * u * (1f - u); // 0 -> 1 -> 0
                characterRect.anchoredPosition = _basePos + new Vector2(0f, arc * height);
                float stretch = Mathf.Sin(u * Mathf.PI);
                characterRect.localScale = new Vector3(1f - stretch * 0.08f, 1f + stretch * 0.12f, 1f);
                characterRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * Mathf.PI * 2f) * 6f);
                if (shadowRect != null) shadowRect.localScale = _baseShadowScale * Mathf.Lerp(1f, 0.52f, arc);
                yield return null;
            }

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
            _actionPlaying = false;
        }

        private IEnumerator SpeechBubbleRoutine(string fullLine, float holdSeconds)
        {
            speechBubbleRoot.SetActive(true);
            var brt = speechBubbleRoot.GetComponent<RectTransform>();
            speechBubbleText.text = "";

            yield return StudioEase.Tween(0.18f, e =>
            {
                if (brt != null) brt.localScale = Vector3.one * e;
            }, StudioEase.OutBack);

            if (brt != null) brt.localScale = Vector3.one;
            for (int i = 1; i <= fullLine.Length; i++)
            {
                speechBubbleText.text = fullLine.Substring(0, i);
                yield return new WaitForSecondsRealtime(0.018f);
            }

            yield return new WaitForSecondsRealtime(holdSeconds);

            yield return StudioEase.Tween(0.14f, e =>
            {
                if (brt != null) brt.localScale = Vector3.one * (1f - e);
            }, StudioEase.OutCubic);
            speechBubbleRoot.SetActive(false);
        }
    }
}
