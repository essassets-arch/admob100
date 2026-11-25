using System;
using System.Collections;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Counter-Directional Both-Way Vertical Scrolling Matchmaking Reel Animator (60 FPS).
    /// - Left Reel scrolls DOWNWARD (-Y) and locks Player's equipped Ink Master first (`sfx_reel_lock_left.wav`).
    /// - Right Reel simultaneously scrolls UPWARD (+Y) cycling rival Ink Masters synced to pitch-ramped
    ///   `sfx_reel_tick.wav`, ending with spring overshoot Slam Lock (`sfx_reel_slam_right.wav`) ->
    ///   3D VS Crest clash + camera shake (`sfx_vs_clash_gong.wav`) -> `sfx_countdown_go.wav`.
    /// </summary>
    public class DualReelMatchmakingAnimator : MonoBehaviour
    {
        [Header("Reel RectTransforms (uGUI)")]
        [SerializeField] private RectTransform leftReelTrack;
        [SerializeField] private RectTransform rightReelTrack;
        [SerializeField] private RectTransform vsCrestBadge;
        [SerializeField] private RectTransform cameraShakeRoot;

        [Header("Audio Clips (Assets/Audio/)")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip sfxReelTick;
        [SerializeField] private AudioClip sfxReelWhoosh;
        [SerializeField] private AudioClip sfxReelLockLeft;
        [SerializeField] private AudioClip sfxReelSlamRight;
        [SerializeField] private AudioClip sfxVsClashGong;
        [SerializeField] private AudioClip sfxCountdownGo;

        [Header("Timing & Motion Curves")]
        [SerializeField] private float cardStridePx = 180f;
        [SerializeField] private float leftLockDurationSec = 1.45f;
        [SerializeField] private float rightSlamDurationSec = 2.15f;
        [SerializeField] private float vsClashHoldSec = 0.95f;

        public event Action OnClashCompleted;

        /// <summary>
        /// Deterministic cubic-out + damped spring overshoot curve (unit-testable outside Play Mode).
        /// </summary>
        public static float EvaluateReelEasing(float tNorm)
        {
            float t = Math.Clamp(tNorm, 0f, 1f);
            if (t < 0.85f)
            {
                float u = t / 0.85f;
                float ease = 1f - (1f - u) * (1f - u) * (1f - u);
                return ease * 1.045f; // subtle magnetic overshoot past center scanline
            }
            float settle = (t - 0.85f) / 0.15f;
            return 1.045f - 0.045f * (settle * settle * (3f - 2f * settle));
        }

        public static float ComputeCounterDirectionalOffset(float progress, float totalTravelPx, bool scrollDown)
        {
            float eased = EvaluateReelEasing(progress);
            return scrollDown ? -eased * totalTravelPx : eased * totalTravelPx;
        }

        public void PlayBothWayMatchClash(int reelCardCount = 8)
        {
            StopAllCoroutines();
            StartCoroutine(RunBothWaySequence(Math.Max(4, reelCardCount)));
        }

        private IEnumerator RunBothWaySequence(int cardCount)
        {
            float travelPx = (cardCount - 1) * cardStridePx;
            PlayClip(sfxReelWhoosh, 1.0f);

            float elapsed = 0f;
            bool leftLocked = false;
            int lastTickSlot = -1;

            if (vsCrestBadge != null) vsCrestBadge.localScale = Vector3.zero;

            while (elapsed < rightSlamDurationSec)
            {
                elapsed += Time.deltaTime;
                float tLeft = Math.Clamp(elapsed / leftLockDurationSec, 0f, 1f);
                float tRight = Math.Clamp(elapsed / rightSlamDurationSec, 0f, 1f);

                // Left scrolls DOWNWARD (-Y), Right scrolls UPWARD (+Y) simultaneously!
                float leftY = ComputeCounterDirectionalOffset(tLeft, travelPx, scrollDown: true);
                float rightY = ComputeCounterDirectionalOffset(tRight, travelPx, scrollDown: false);

                if (leftReelTrack != null) leftReelTrack.anchoredPosition = new Vector2(leftReelTrack.anchoredPosition.x, leftY);
                if (rightReelTrack != null) rightReelTrack.anchoredPosition = new Vector2(rightReelTrack.anchoredPosition.x, rightY);

                // Fire pitch-ramped ratchet click every time a rival card crosses the scanline
                int currentSlot = Mathf.FloorToInt(Mathf.Abs(rightY) / Math.Max(1f, cardStridePx));
                if (currentSlot > lastTickSlot && currentSlot < cardCount - 1)
                {
                    lastTickSlot = currentSlot;
                    float pitch = Mathf.Lerp(0.92f, 1.28f, tRight);
                    PlayClip(sfxReelTick, pitch);
                }

                if (!leftLocked && tLeft >= 1f)
                {
                    leftLocked = true;
                    PlayClip(sfxReelLockLeft, 1.0f);
                }
                yield return null;
            }

            // Right Rival SLAM LOCK + VS Clash Gong + Damped Camera Shake
            PlayClip(sfxReelSlamRight, 1.0f);
            yield return new WaitForSeconds(0.14f);
            PlayClip(sfxVsClashGong, 1.0f);

            float shakeTime = 0f;
            while (shakeTime < 0.35f)
            {
                shakeTime += Time.deltaTime;
                float decay = 1f - (shakeTime / 0.35f);
                if (vsCrestBadge != null)
                {
                    float pop = Mathf.Lerp(0.2f, 1.18f, Mathf.Min(1f, shakeTime / 0.14f));
                    vsCrestBadge.localScale = Vector3.one * (shakeTime > 0.14f ? Mathf.Lerp(1.18f, 1f, (shakeTime - 0.14f) / 0.21f) : pop);
                }
                if (cameraShakeRoot != null)
                {
                    float mag = 12f * decay;
                    cameraShakeRoot.anchoredPosition = new Vector2(Mathf.Sin(shakeTime * 85f) * mag, Mathf.Cos(shakeTime * 72f) * mag);
                }
                yield return null;
            }

            if (cameraShakeRoot != null) cameraShakeRoot.anchoredPosition = Vector2.zero;
            if (vsCrestBadge != null) vsCrestBadge.localScale = Vector3.one;

            yield return new WaitForSeconds(vsClashHoldSec);
            PlayClip(sfxCountdownGo, 1.0f);
            OnClashCompleted?.Invoke();
        }

        private void PlayClip(AudioClip clip, float pitch)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip);
        }
    }
}
