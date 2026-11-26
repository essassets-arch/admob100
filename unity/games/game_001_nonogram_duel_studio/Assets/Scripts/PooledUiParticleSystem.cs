using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// Zero-GC Pooled UI Particle VFX System (per craft-game-floors VFX floor: palette-only, short-lived, ObjectPool backed).
    /// Powers ink stamp splashes, golden line-clear sparkles, Cross-Clear Ink Splash arcs, and Victory / Chest confetti!
    /// </summary>
    public class PooledUiParticleSystem : MonoBehaviour
    {
        public static PooledUiParticleSystem Instance { get; private set; }

        [SerializeField] private RectTransform particleRoot;
        private ObjectPool<Image> _pool;
        private Sprite _softDotSprite;

        private static readonly Color[] PaletteConfetti =
        {
            new Color(0.145f, 0.388f, 0.922f, 1f), // Royal Cobalt #2563EB
            new Color(0.020f, 0.588f, 0.412f, 1f), // Kyoto Emerald #059669
            new Color(0.961f, 0.620f, 0.043f, 1f), // Kintsugi Gold #F59E0B
            new Color(0.957f, 0.247f, 0.369f, 1f), // Rival Coral #F43F5E
        };

        private void Awake()
        {
            Instance = this;
            if (particleRoot == null) particleRoot = GetComponent<RectTransform>();
            _softDotSprite = CreateSoftCircleSprite(32);
            _pool = new ObjectPool<Image>(
                createFunc: CreateParticleImage,
                actionOnGet: img => img.gameObject.SetActive(true),
                actionOnRelease: img => img.gameObject.SetActive(false),
                actionOnDestroy: img => { if (img != null) Destroy(img.gameObject); },
                collectionCheck: false,
                defaultCapacity: 64,
                maxSize: 180
            );
        }

        private Image CreateParticleImage()
        {
            var go = new GameObject("VfxParticle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(particleRoot, false);
            var img = go.GetComponent<Image>();
            img.sprite = _softDotSprite;
            img.raycastTarget = false;
            return img;
        }

        public void BurstAtScreenPoint(Vector2 screenPos, Color color, int count = 12, float speed = 280f, float lifetime = 0.48f, float sizePx = 16f)
        {
            if (particleRoot == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(particleRoot, screenPos, null, out Vector2 localPos);
            BurstLocal(localPos, color, count, speed, lifetime, sizePx, 520f);
        }

        public void BurstAtRect(RectTransform target, Color color, int count = 12, float speed = 260f, float lifetime = 0.46f, float sizePx = 16f)
        {
            if (target == null || particleRoot == null) return;
            Vector2 localPos = particleRoot.InverseTransformPoint(target.position);
            BurstLocal(localPos, color, count, speed, lifetime, sizePx, 480f);
        }

        public void PlayMilestoneConfetti(int count = 44)
        {
            if (particleRoot == null) return;
            for (int i = 0; i < count; i++)
            {
                Color c = PaletteConfetti[i % PaletteConfetti.Length];
                Vector2 origin = new Vector2(UnityEngine.Random.Range(-240f, 240f), 140f);
                Vector2 vel = new Vector2(UnityEngine.Random.Range(-320f, 320f), UnityEngine.Random.Range(240f, 640f));
                StartCoroutine(AnimateParticle(origin, vel, c, UnityEngine.Random.Range(14f, 24f), UnityEngine.Random.Range(0.75f, 1.25f), 980f));
            }
        }

        public void FireInkSplashArc(RectTransform fromRect, RectTransform toRect, Color color, Action onImpact = null)
        {
            if (fromRect == null || toRect == null || particleRoot == null)
            {
                onImpact?.Invoke();
                return;
            }
            Vector2 p0 = particleRoot.InverseTransformPoint(fromRect.position);
            Vector2 p2 = particleRoot.InverseTransformPoint(toRect.position);
            StartCoroutine(AnimateArcOrb(p0, p2, color, onImpact));
        }

        private void BurstLocal(Vector2 origin, Color color, int count, float speed, float lifetime, float sizePx, float gravity)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (Mathf.PI * 2f * i / Mathf.Max(1, count)) + UnityEngine.Random.Range(-0.22f, 0.22f);
                float mag = speed * UnityEngine.Random.Range(0.55f, 1.15f);
                Vector2 vel = new Vector2(Mathf.Cos(angle) * mag, Mathf.Sin(angle) * mag);
                StartCoroutine(AnimateParticle(origin, vel, color, sizePx * UnityEngine.Random.Range(0.7f, 1.25f), lifetime * UnityEngine.Random.Range(0.8f, 1.15f), gravity));
            }
        }

        private IEnumerator AnimateParticle(Vector2 startPos, Vector2 vel, Color color, float sizePx, float duration, float gravity)
        {
            Image img = _pool.Get();
            RectTransform rt = img.rectTransform;
            rt.sizeDelta = new Vector2(sizePx, sizePx);
            rt.anchoredPosition = startPos;
            rt.localScale = Vector3.one;
            img.color = color;

            float t = 0f;
            while (t < duration)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                float u = Mathf.Clamp01(t / duration);
                vel.y -= gravity * dt;
                rt.anchoredPosition += vel * dt;
                rt.localScale = Vector3.one * (1f - u * u);
                img.color = new Color(color.r, color.g, color.b, 1f - u);
                yield return null;
            }
            _pool.Release(img);
        }

        private IEnumerator AnimateArcOrb(Vector2 p0, Vector2 p2, Color color, Action onImpact)
        {
            Image orb = _pool.Get();
            RectTransform rt = orb.rectTransform;
            rt.sizeDelta = new Vector2(36f, 36f);
            orb.color = color;

            Vector2 p1 = (p0 + p2) * 0.5f + new Vector2(UnityEngine.Random.Range(-120f, 120f), 220f);
            const float dur = 0.42f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = StudioEase.OutCubic(t / dur);
                float inv = 1f - u;
                Vector2 pos = inv * inv * p0 + 2f * inv * u * p1 + u * u * p2;
                rt.anchoredPosition = pos;
                rt.localScale = Vector3.one * (1f + Mathf.Sin(u * Mathf.PI) * 0.45f);
                yield return null;
            }
            _pool.Release(orb);
            BurstLocal(p2, color, 18, 340f, 0.55f, 20f, 520f);
            onImpact?.Invoke();
        }

        private static Sprite CreateSoftCircleSprite(int res)
        {
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            float half = res * 0.5f;
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.62f, 1f, d));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
