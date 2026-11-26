using System;
using System.Collections;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Zero-dependency studio easing & unscaled-time tween library (per Unity craft-game-floors game-feel floor).
    /// </summary>
    public static class StudioEase
    {
        public static float OutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease, bool unscaled = true)
        {
            float d = Mathf.Max(0.001f, duration);
            for (float t = 0f; t < 1f; t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) / d)
            {
                apply(ease(t));
                yield return null;
            }
            apply(1f);
        }
    }
}
