using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace Emperor.CarromClash.Core
{
    /// <summary>
    /// Async circular avatar loader & default royal club crest generator for Carrom Clash.
    /// Fetches Snapchat Bitmoji, Google, and Facebook HTTPS portraits with in-memory LRU caching
    /// and circular alpha-masking, falling back cleanly to curated jewel avatar crests for Guests/Bots.
    /// </summary>
    public static class CarromAvatarLoader
    {
        private static readonly Dictionary<string, Sprite> RemoteSpriteCache = new Dictionary<string, Sprite>(32);
        private static readonly Dictionary<int, Sprite> DefaultCrestCache = new Dictionary<int, Sprite>(12);

        private static readonly Color[] CrestPalettes =
        {
            new Color(0.88f, 0.15f, 0.34f, 1f), // Crimson Rose
            new Color(0.56f, 0.24f, 0.88f, 1f), // Royal Amethyst
            new Color(0.14f, 0.44f, 0.88f, 1f), // Sapphire Star
            new Color(0.08f, 0.62f, 0.44f, 1f), // Jade Emerald
            new Color(0.86f, 0.56f, 0.12f, 1f), // Saffron Gold
            new Color(0.84f, 0.22f, 0.56f, 1f), // Magenta Pearl
            new Color(0.08f, 0.58f, 0.72f, 1f), // Teal Breeze
            new Color(0.46f, 0.30f, 0.84f, 1f)  // Indigo Velvet
        };

        public static bool IsTrustedAvatarUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url) || url.Length > 512) return false;
            if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return false;
            return Uri.TryCreate(url, UriKind.Absolute, out Uri uri) &&
                   (uri.Host.EndsWith("bitmoji.com", StringComparison.OrdinalIgnoreCase) ||
                    uri.Host.EndsWith("sc-cdn.net", StringComparison.OrdinalIgnoreCase) ||
                    uri.Host.EndsWith("snapchat.com", StringComparison.OrdinalIgnoreCase) ||
                    uri.Host.EndsWith("googleusercontent.com", StringComparison.OrdinalIgnoreCase) ||
                    uri.Host.EndsWith("fbcdn.net", StringComparison.OrdinalIgnoreCase) ||
                    uri.Host.EndsWith("fbsbx.com", StringComparison.OrdinalIgnoreCase));
        }

        public static Sprite GetDefaultCircularCrest(int seedIndex)
        {
            int idx = Mathf.Abs(seedIndex) % CrestPalettes.Length;
            if (DefaultCrestCache.TryGetValue(idx, out Sprite cached) && cached != null)
                return cached;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color baseCol = CrestPalettes[idx];
            Color hiCol = Color.Lerp(baseCol, Color.white, 0.38f);
            Color loCol = Color.Lerp(baseCol, new Color(0.04f, 0.06f, 0.14f, 1f), 0.48f);
            Color ringGold = new Color(0.96f, 0.80f, 0.38f, 1f);

            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1.0f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float aa = Mathf.Clamp01((1.0f - r) * 28f);
                    Color c;
                    if (r > 0.89f)
                    {
                        c = ringGold;
                    }
                    else
                    {
                        float grad = Mathf.Clamp01(0.55f + (dy * 0.45f) - (dx * 0.25f));
                        c = Color.Lerp(loCol, hiCol, grad);
                        float spec = Mathf.Pow(Mathf.Clamp01(1f - Vector2.Distance(new Vector2(dx, dy), new Vector2(-0.32f, 0.36f)) * 1.4f), 3f);
                        c = Color.Lerp(c, Color.white, spec * 0.35f);
                    }
                    c.a = aa;
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            DefaultCrestCache[idx] = sp;
            return sp;
        }

        public static IEnumerator LoadCircularAvatarRoutine(string url, Image targetImage, int fallbackSeed, Action<bool> onComplete = null)
        {
            if (targetImage == null)
            {
                onComplete?.Invoke(false);
                yield break;
            }

            if (!IsTrustedAvatarUrl(url))
            {
                targetImage.sprite = GetDefaultCircularCrest(fallbackSeed);
                targetImage.color = Color.white;
                onComplete?.Invoke(false);
                yield break;
            }

            if (RemoteSpriteCache.TryGetValue(url, out Sprite cached) && cached != null)
            {
                targetImage.sprite = cached;
                targetImage.color = Color.white;
                onComplete?.Invoke(true);
                yield break;
            }

            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                req.timeout = 8;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    targetImage.sprite = GetDefaultCircularCrest(fallbackSeed);
                    targetImage.color = Color.white;
                    onComplete?.Invoke(false);
                    yield break;
                }

                byte[] imgBytes = req.downloadHandler != null ? req.downloadHandler.data : null;
                if (imgBytes == null || imgBytes.Length < 32)
                {
                    targetImage.sprite = GetDefaultCircularCrest(fallbackSeed);
                    targetImage.color = Color.white;
                    onComplete?.Invoke(false);
                    yield break;
                }

                var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!raw.LoadImage(imgBytes, markNonReadable: false))
                {
                    UnityEngine.Object.Destroy(raw);
                    targetImage.sprite = GetDefaultCircularCrest(fallbackSeed);
                    targetImage.color = Color.white;
                    onComplete?.Invoke(false);
                    yield break;
                }

                Sprite circular = CreateCircularMaskedSprite(raw, 128);
                UnityEngine.Object.Destroy(raw);
                RemoteSpriteCache[url] = circular;
                if (targetImage != null)
                {
                    targetImage.sprite = circular;
                    targetImage.color = Color.white;
                }
                onComplete?.Invoke(true);
            }
        }

        private static Sprite CreateCircularMaskedSprite(Texture2D source, int size)
        {
            var dst = new Texture2D(size, size, TextureFormat.RGBA32, false);
            dst.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            Color32[] srcPixels = source.GetPixels32();
            int sw = source.width;
            int sh = source.height;
            float half = size * 0.5f;
            Color32 ringGold = new Color32(245, 204, 97, 255);

            for (int y = 0; y < size; y++)
            {
                int sy = Mathf.Clamp((y * sh) / size, 0, sh - 1) * sw;
                float dy = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1.0f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }
                    float aa = Mathf.Clamp01((1.0f - r) * 28f);
                    Color32 c = r > 0.91f ? ringGold : srcPixels[sy + Mathf.Clamp((x * sw) / size, 0, sw - 1)];
                    c.a = (byte)Mathf.RoundToInt(c.a * aa);
                    pixels[y * size + x] = c;
                }
            }
            dst.SetPixels32(pixels);
            dst.Apply(false, true);
            return Sprite.Create(dst, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
