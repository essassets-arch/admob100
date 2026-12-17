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
        private const int MaxRemoteSpriteCacheEntries = 48;
        private static readonly Dictionary<string, Sprite> RemoteSpriteCache = new Dictionary<string, Sprite>(32);
        private static readonly Queue<string> RemoteSpriteFifo = new Queue<string>(48);
        private static readonly Dictionary<int, Sprite> DefaultCrestCache = new Dictionary<int, Sprite>(12);
        private static readonly Dictionary<int, Sprite> HollowRingCache = new Dictionary<int, Sprite>(4);

        // Adult Luxury Private-Club Jewel & Walnut Crest Palette (zero bright hyper-casual neon)
        private static readonly Color[] CrestPalettes =
        {
            new Color(0.48f, 0.11f, 0.18f, 1f), // Deep Burgundy
            new Color(0.09f, 0.38f, 0.27f, 1f), // Forest Emerald
            new Color(0.19f, 0.25f, 0.34f, 1f), // Smoked Slate
            new Color(0.52f, 0.34f, 0.14f, 1f), // Antique Bronze
            new Color(0.34f, 0.16f, 0.42f, 1f), // Royal Plum
            new Color(0.10f, 0.33f, 0.38f, 1f), // Midnight Teal
            new Color(0.42f, 0.20f, 0.12f, 1f), // Roasted Mahogany
            new Color(0.24f, 0.21f, 0.16f, 1f)  // Charcoal Gold
        };

        /// <summary>
        /// Returns a cached crisp anti-aliased hollow ring sprite (center alpha == 0, stroke alpha == 255)
        /// for radar pulses and subtle double-bezel halos.
        /// </summary>
        public static Sprite GetHollowRingSprite(int size = 192, float thickness = 0.055f)
        {
            size = Mathf.Clamp(size, 64, 512);
            thickness = Mathf.Clamp(thickness, 0.015f, 0.25f);
            int key = (size * 1000) + Mathf.RoundToInt(thickness * 1000f);
            if (HollowRingCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float outerR = 0.96f;
            float innerR = Mathf.Max(0.05f, outerR - thickness);
            float aaStep = 2.2f / half;

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < innerR - aaStep || r > outerR + aaStep)
                    {
                        pixels[y * size + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }
                    float inEdge = Mathf.Clamp01((r - (innerR - aaStep)) / (aaStep * 1.8f));
                    float outEdge = Mathf.Clamp01(((outerR + aaStep) - r) / (aaStep * 1.8f));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Min(inEdge, outEdge) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            HollowRingCache[key] = sp;
            return sp;
        }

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
            Color hiCol = Color.Lerp(baseCol, new Color(0.95f, 0.89f, 0.78f, 1f), 0.22f);
            Color loCol = Color.Lerp(baseCol, new Color(0.05f, 0.04f, 0.04f, 1f), 0.56f);
            Color brassHi = new Color(0.96f, 0.86f, 0.62f, 1f);
            Color brassMid = new Color(0.84f, 0.68f, 0.36f, 1f);
            Color brassDark = new Color(0.42f, 0.30f, 0.12f, 1f);
            Color grooveCol = new Color(0.09f, 0.07f, 0.05f, 1f);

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

                    float aa = Mathf.Clamp01((1.0f - r) * 30f);
                    Color c;
                    if (r > 0.86f)
                    {
                        // Sculpted brushed-champagne outer bezel ring
                        float sheen = Mathf.Clamp01(0.52f + (dy * 0.44f) - (dx * 0.36f));
                        c = sheen < 0.5f
                            ? Color.Lerp(brassDark, brassMid, sheen * 2f)
                            : Color.Lerp(brassMid, brassHi, (sheen - 0.5f) * 2f);
                    }
                    else if (r > 0.815f)
                    {
                        // Recessed dark obsidian inner bevel groove
                        c = grooveCol;
                    }
                    else if (r > 0.785f)
                    {
                        // Fine inner champagne hairline pinstripe
                        c = Color.Lerp(brassMid, brassDark, 0.32f);
                    }
                    else
                    {
                        // Calm matte-satin radial club enamel (zero plastic ball glare)
                        float radial = Mathf.Clamp01(r / 0.785f);
                        float grad = Mathf.Clamp01(0.56f + (dy * 0.32f) - (dx * 0.18f) - radial * 0.24f);
                        c = Color.Lerp(loCol, hiCol, grad);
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
                    if (targetImage != null)
                    {
                        targetImage.sprite = GetDefaultCircularCrest(fallbackSeed);
                        targetImage.color = Color.white;
                    }
                    onComplete?.Invoke(false);
                    yield break;
                }

                byte[] imgBytes = req.downloadHandler != null ? req.downloadHandler.data : null;
                if (imgBytes == null || imgBytes.Length < 32)
                {
                    if (targetImage != null)
                    {
                        targetImage.sprite = GetDefaultCircularCrest(fallbackSeed);
                        targetImage.color = Color.white;
                    }
                    onComplete?.Invoke(false);
                    yield break;
                }

                var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!raw.LoadImage(imgBytes, markNonReadable: false))
                {
                    UnityEngine.Object.Destroy(raw);
                    if (targetImage != null)
                    {
                        targetImage.sprite = GetDefaultCircularCrest(fallbackSeed);
                        targetImage.color = Color.white;
                    }
                    onComplete?.Invoke(false);
                    yield break;
                }

                Sprite circular = CreateCircularMaskedSprite(raw, 128);
                UnityEngine.Object.Destroy(raw);
                if (!RemoteSpriteCache.ContainsKey(url))
                {
                    while (RemoteSpriteCache.Count >= MaxRemoteSpriteCacheEntries && RemoteSpriteFifo.Count > 0)
                    {
                        string evictKey = RemoteSpriteFifo.Dequeue();
                        if (RemoteSpriteCache.TryGetValue(evictKey, out Sprite oldSp))
                        {
                            RemoteSpriteCache.Remove(evictKey);
                            if (oldSp != null)
                            {
                                var oldTex = oldSp.texture;
                                UnityEngine.Object.Destroy(oldSp);
                                if (oldTex != null) UnityEngine.Object.Destroy(oldTex);
                            }
                        }
                    }
                    RemoteSpriteFifo.Enqueue(url);
                }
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
            Color brassHi = new Color(0.96f, 0.86f, 0.62f, 1f);
            Color brassMid = new Color(0.84f, 0.68f, 0.36f, 1f);
            Color brassDark = new Color(0.42f, 0.30f, 0.12f, 1f);
            Color32 grooveCol = new Color32(23, 18, 13, 255);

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
                    float aa = Mathf.Clamp01((1.0f - r) * 30f);
                    Color32 c;
                    if (r > 0.88f)
                    {
                        float sheen = Mathf.Clamp01(0.52f + (dy * 0.44f) - (dx * 0.36f));
                        Color ringCol = sheen < 0.5f
                            ? Color.Lerp(brassDark, brassMid, sheen * 2f)
                            : Color.Lerp(brassMid, brassHi, (sheen - 0.5f) * 2f);
                        c = ringCol;
                    }
                    else if (r > 0.85f)
                    {
                        c = grooveCol;
                    }
                    else
                    {
                        c = srcPixels[sy + Mathf.Clamp((x * sw) / size, 0, sw - 1)];
                    }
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
