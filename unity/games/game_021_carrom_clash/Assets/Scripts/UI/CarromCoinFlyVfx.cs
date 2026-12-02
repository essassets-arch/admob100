using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Royal-Match Grade 3D Coin-Fly VFX & Rolling Wallet Counter.
    /// Spawns 12-18 3D gold coin tokens from any reward origin (Lucky Wheel, Coin Bucket,
    /// Victory Pot, Tutorial), pops them radially, arcs them along quadratic Bezier curves
    /// directly into the HUD wallet counter, bounces the counter pill, and ticks digits up live!
    /// </summary>
    public class CarromCoinFlyVfx : MonoBehaviour
    {
        private RectTransform _layerRoot;
        private Sprite _coinSprite;
        private CarromSoundStudio _sound;

        public void Initialize(RectTransform overlayLayer, Sprite coinSprite, CarromSoundStudio sound)
        {
            _layerRoot = overlayLayer != null ? overlayLayer : GetComponent<RectTransform>();
            _coinSprite = coinSprite;
            _sound = sound;
        }

        public void PlayCoinBurst(
            Vector3 startWorldPos,
            RectTransform targetCoinPill,
            TMP_Text targetWalletLabel,
            int fromBalance,
            int toBalance,
            int coinCount = 14)
        {
            if (_layerRoot == null || _coinSprite == null || targetCoinPill == null)
            {
                if (targetWalletLabel != null) targetWalletLabel.text = toBalance.ToString("N0");
                return;
            }
            StartCoroutine(CoinBurstRoutine(startWorldPos, targetCoinPill, targetWalletLabel, fromBalance, toBalance, Mathf.Clamp(coinCount, 6, 20)));
        }

        /// <summary>
        /// Flies a single pocketed White, Black, or Queen carrom coin smoothly along a parabolic arc
        /// from the projected 3D corner pocket position right into the scoring player's top HUD card.
        /// </summary>
        public void PlaySingleTokenFly(Vector3 startScreenPos, RectTransform targetRect, Sprite customSprite = null, Action onLand = null)
        {
            Sprite sp = customSprite != null ? customSprite : _coinSprite;
            if (_layerRoot == null || sp == null || targetRect == null || !isActiveAndEnabled)
            {
                onLand?.Invoke();
                return;
            }
            StartCoroutine(SingleTokenArcRoutine(startScreenPos, targetRect, sp, onLand));
        }

        private IEnumerator SingleTokenArcRoutine(Vector3 origin, RectTransform targetRect, Sprite sprite, Action onLand)
        {
            var go = new GameObject("PocketedTokenFly", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_layerRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(44f, 44f);
            rt.position = origin;
            rt.localScale = Vector3.one * 0.45f;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            Vector3 dest = targetRect != null ? targetRect.position : origin;
            Vector3 ctrl = (origin + dest) * 0.5f + new Vector3((dest.x >= origin.x ? 1f : -1f) * 65f, 110f, 0f);
            const float flyDur = 0.42f;
            float t = 0f;
            while (t < flyDur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / flyDur);
                float ease = u * u * (3f - 2f * u);
                float inv = 1f - ease;
                if (targetRect != null) dest = targetRect.position;
                rt.position = (inv * inv * origin) + (2f * inv * ease * ctrl) + (ease * ease * dest);
                float sc = u < 0.25f ? Mathf.Lerp(0.45f, 1.08f, u / 0.25f) : Mathf.Lerp(1.08f, 0.52f, (u - 0.25f) / 0.75f);
                rt.localScale = Vector3.one * sc;
                yield return null;
            }

            Destroy(go);
            if (targetRect != null) StartCoroutine(PunchCardSubtle(targetRect));
            onLand?.Invoke();
        }

        private IEnumerator PunchCardSubtle(RectTransform card)
        {
            if (card == null) yield break;
            card.localScale = new Vector3(1.045f, 1.045f, 1f);
            yield return new WaitForSecondsRealtime(0.065f);
            if (card != null) card.localScale = Vector3.one;
        }

        private IEnumerator CoinBurstRoutine(
            Vector3 startWorldPos,
            RectTransform targetPill,
            TMP_Text targetLabel,
            int fromBal,
            int toBal,
            int count)
        {
            Vector3 endPos = targetPill.position;
            int landed = 0;

            for (int i = 0; i < count; i++)
            {
                int idx = i;
                StartCoroutine(SingleCoinRoutine(startWorldPos, endPos, idx * 0.042f, () =>
                {
                    landed++;
                    _sound?.PlayCoinClink(0.96f + landed * 0.024f);
                    if (targetLabel != null)
                    {
                        float frac = (float)landed / count;
                        int display = Mathf.RoundToInt(Mathf.Lerp(fromBal, toBal, frac));
                        targetLabel.text = display.ToString("N0");
                    }
                    StartCoroutine(PunchPillScale(targetPill));
                }));
            }

            yield return new WaitForSecondsRealtime(count * 0.042f + 0.72f);
            if (targetLabel != null) targetLabel.text = toBal.ToString("N0");
        }

        private IEnumerator SingleCoinRoutine(Vector3 origin, Vector3 dest, float delay, Action onLand)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

            var go = new GameObject("FlyCoin3D", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_layerRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(54f, 54f);
            rt.position = origin;
            rt.localScale = Vector3.zero;
            var img = go.GetComponent<Image>();
            img.sprite = _coinSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            // Phase 1: Radial burst pop out (0.16s)
            Vector3 scatter = origin + new Vector3(UnityEngine.Random.Range(-115f, 115f), UnityEngine.Random.Range(-85f, 95f), 0f);
            float t = 0f;
            const float popDur = 0.16f;
            while (t < popDur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / popDur);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                rt.position = Vector3.Lerp(origin, scatter, ease);
                rt.localScale = Vector3.one * Mathf.Lerp(0.25f, 1.08f, ease);
                yield return null;
            }

            // Phase 2: Curved Quadratic Bezier arc into wallet counter (0.48s)
            Vector3 ctrl = (scatter + dest) * 0.5f + new Vector3(UnityEngine.Random.Range(-160f, 160f), 110f, 0f);
            t = 0f;
            const float flyDur = 0.48f;
            while (t < flyDur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / flyDur);
                float ease = u * u * (3f - 2f * u);
                float inv = 1f - ease;
                rt.position = (inv * inv * scatter) + (2f * inv * ease * ctrl) + (ease * ease * dest);
                rt.localScale = Vector3.one * Mathf.Lerp(1.05f, 0.58f, ease);
                rt.localRotation = Quaternion.Euler(0f, 0f, ease * 360f);
                yield return null;
            }

            Destroy(go);
            onLand?.Invoke();
        }

        private IEnumerator PunchPillScale(RectTransform pill)
        {
            if (pill == null) yield break;
            pill.localScale = new Vector3(1.10f, 1.10f, 1f);
            yield return new WaitForSecondsRealtime(0.055f);
            if (pill != null) pill.localScale = Vector3.one;
        }
    }
}
