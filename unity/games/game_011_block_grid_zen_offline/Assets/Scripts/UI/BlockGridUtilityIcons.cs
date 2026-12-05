using System.Collections.Generic;
using UnityEngine;

namespace Emperor.BlockGridZen
{
    public enum BlockGridIconKind
    {
        Home,
        Journey,
        Calendar,
        Studio,
        Gear,
        StarFilled,
        StarOutline,
        Check
    }

    /// <summary>
    /// Crisp anti-aliased SDF monochrome utility icons strictly for system chrome and bottom navigation.
    /// Zero raw Unicode emojis; all game art & rewards use 512px 3D studio renders in Resources/Art/Icons/.
    /// </summary>
    public static class BlockGridUtilityIcons
    {
        private static readonly Dictionary<BlockGridIconKind, Sprite> Cache = new Dictionary<BlockGridIconKind, Sprite>();

        public static Sprite Get(BlockGridIconKind kind)
        {
            if (Cache.TryGetValue(kind, out Sprite cached) && cached != null) return cached;
            const int S = 96;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[S * S];
            float aa = 2.0f / S;

            for (int y = 0; y < S; y++)
            {
                float ny = ((y + 0.5f) / S) * 2f - 1f;
                for (int x = 0; x < S; x++)
                {
                    float nx = ((x + 0.5f) / S) * 2f - 1f;
                    float d = EvalSdf(kind, nx, ny);
                    float a = Mathf.Clamp01(0.5f - d / (aa * 2f));
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            Cache[kind] = sp;
            return sp;
        }

        private static float EvalSdf(BlockGridIconKind k, float x, float y)
        {
            const float sw = 0.085f;
            switch (k)
            {
                case BlockGridIconKind.Home:
                {
                    float roofL = SdSeg(x, y, -0.66f, 0.06f, 0f, 0.68f) - sw;
                    float roofR = SdSeg(x, y, 0.66f, 0.06f, 0f, 0.68f) - sw;
                    float leftW = SdSeg(x, y, -0.46f, 0.14f, -0.46f, -0.60f) - sw;
                    float rightW = SdSeg(x, y, 0.46f, 0.14f, 0.46f, -0.60f) - sw;
                    float baseW = SdSeg(x, y, -0.46f, -0.60f, 0.46f, -0.60f) - sw;
                    float door = Mathf.Abs(SdBox(x, y + 0.36f, 0.16f, 0.24f)) - sw * 0.78f;
                    return Mathf.Min(Mathf.Min(Mathf.Min(roofL, roofR), Mathf.Min(leftW, rightW)), Mathf.Min(baseW, door));
                }
                case BlockGridIconKind.Journey:
                {
                    // Winding stepped path with 3 milestone rings
                    float s1 = SdSeg(x, y, -0.52f, -0.52f, 0.32f, -0.18f) - sw * 0.85f;
                    float s2 = SdSeg(x, y, 0.32f, -0.18f, -0.26f, 0.24f) - sw * 0.85f;
                    float s3 = SdSeg(x, y, -0.26f, 0.24f, 0.44f, 0.56f) - sw * 0.85f;
                    float d1 = Vector2.Distance(new Vector2(x, y), new Vector2(-0.52f, -0.52f)) - 0.17f;
                    float d2 = Vector2.Distance(new Vector2(x, y), new Vector2(0.32f, -0.18f)) - 0.16f;
                    float d3 = Vector2.Distance(new Vector2(x, y), new Vector2(0.44f, 0.56f)) - 0.19f;
                    return Mathf.Min(Mathf.Min(s1, Mathf.Min(s2, s3)), Mathf.Min(d1, Mathf.Min(d2, d3)));
                }
                case BlockGridIconKind.Calendar:
                {
                    float frame = Mathf.Abs(SdRoundBox(x, y + 0.06f, 0.62f, 0.54f, 0.14f)) - sw * 0.88f;
                    float headerBar = SdSeg(x, y, -0.60f, 0.22f, 0.60f, 0.22f) - sw * 0.80f;
                    float pinL = SdSeg(x, y, -0.32f, 0.44f, -0.32f, 0.68f) - sw * 0.85f;
                    float pinR = SdSeg(x, y, 0.32f, 0.44f, 0.32f, 0.68f) - sw * 0.85f;
                    float dot1 = SdBox(x + 0.28f, y + 0.18f, 0.09f, 0.09f);
                    float dot2 = SdBox(x, y + 0.18f, 0.09f, 0.09f);
                    float dot3 = SdBox(x - 0.28f, y + 0.18f, 0.09f, 0.09f);
                    return Mathf.Min(Mathf.Min(frame, headerBar), Mathf.Min(Mathf.Min(pinL, pinR), Mathf.Min(dot1, Mathf.Min(dot2, dot3))));
                }
                case BlockGridIconKind.Studio:
                {
                    // 2x2 Tactile tile studio grid
                    float b1 = SdRoundBox(x + 0.32f, y - 0.32f, 0.24f, 0.24f, 0.08f);
                    float b2 = SdRoundBox(x - 0.32f, y - 0.32f, 0.24f, 0.24f, 0.08f);
                    float b3 = SdRoundBox(x + 0.32f, y + 0.32f, 0.24f, 0.24f, 0.08f);
                    float b4 = Mathf.Abs(SdRoundBox(x - 0.32f, y + 0.32f, 0.24f, 0.24f, 0.08f)) - sw * 0.82f;
                    return Mathf.Min(Mathf.Min(b1, b2), Mathf.Min(b3, b4));
                }
                case BlockGridIconKind.Gear:
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float ang = Mathf.Atan2(y, x);
                    float tooth = 0.56f + 0.14f * Mathf.Clamp(Mathf.Cos(ang * 8f) * 2.2f, -1f, 1f);
                    return Mathf.Max(r - tooth, 0.24f - r);
                }
                case BlockGridIconKind.StarFilled:
                    return SdStar5(x, y, 0.72f, 0.44f);
                case BlockGridIconKind.StarOutline:
                    return Mathf.Abs(SdStar5(x, y, 0.72f, 0.44f)) - sw * 0.88f;
                case BlockGridIconKind.Check:
                {
                    float c1 = SdSeg(x, y, -0.52f, -0.02f, -0.14f, -0.42f) - sw * 1.15f;
                    float c2 = SdSeg(x, y, -0.14f, -0.42f, 0.56f, 0.42f) - sw * 1.15f;
                    return Mathf.Min(c1, c2);
                }
                default:
                    return 1f;
            }
        }

        private static float SdBox(float x, float y, float bx, float by)
        {
            float dx = Mathf.Abs(x) - bx;
            float dy = Mathf.Abs(y) - by;
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f)) + Mathf.Min(Mathf.Max(dx, dy), 0f);
        }

        private static float SdRoundBox(float x, float y, float bx, float by, float r)
        {
            return SdBox(x, y, bx - r, by - r) - r;
        }

        private static float SdSeg(float px, float py, float ax, float ay, float bx, float by)
        {
            float pax = px - ax, pay = py - ay;
            float bax = bx - ax, bay = by - ay;
            float denom = bax * bax + bay * bay;
            float h = denom > 1e-6f ? Mathf.Clamp01((pax * bax + pay * bay) / denom) : 0f;
            float dx = pax - bax * h;
            float dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float SdStar5(float x, float y, float r, float rf)
        {
            Vector2 p = new Vector2(Mathf.Abs(x), y);
            Vector2 k1 = new Vector2(0.809016994375f, -0.587785252292f);
            Vector2 k2 = new Vector2(-k1.x, k1.y);
            p -= 2f * Mathf.Max(Vector2.Dot(k1, p), 0f) * k1;
            p -= 2f * Mathf.Max(Vector2.Dot(k2, p), 0f) * k2;
            p.x = Mathf.Abs(p.x);
            p.y -= r;
            Vector2 ba = rf * new Vector2(-k1.y, k1.x) - new Vector2(0f, 1f);
            float h = Mathf.Clamp(Vector2.Dot(p, ba) / Vector2.Dot(ba, ba), 0f, r);
            return (p - ba * h).magnitude * Mathf.Sign(p.y * ba.x - p.x * ba.y);
        }
    }
}
