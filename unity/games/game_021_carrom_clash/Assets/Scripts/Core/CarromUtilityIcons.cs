using System.Collections.Generic;
using UnityEngine;

namespace Emperor.CarromClash
{
    public enum CarromUtilityIconKind
    {
        Gear,
        SoundOn,
        SoundOff,
        MusicOn,
        MusicOff,
        VibrateOn,
        VibrateOff,
        BackArrow,
        CloseX,
        ExitDoor,
        Rotate180,
        Copy,
        Share,
        Lock,
        RewardVideo,
        ClubHome,
        TargetCrosshair,
        KitBriefcase,
        RankPodium,
        OnlineGlobe,
        FriendsPeople,
        DragGrip
    }

    /// <summary>
    /// Crisp anti-aliased SDF monochrome stroke utility icon generator strictly for system chrome
    /// (Settings Gear, Sound, Music, Vibration, Back, Close, Exit, Share, Copy, Lock, Nav outlines).
    /// Zero raw Unicode emojis; game items use studio-lit 3D PNGs in Resources/Art/Icons3D/.
    /// </summary>
    public static class CarromUtilityIcons
    {
        private static readonly Dictionary<CarromUtilityIconKind, Sprite> Cache = new Dictionary<CarromUtilityIconKind, Sprite>();

        public static Sprite Get(CarromUtilityIconKind kind)
        {
            if (Cache.TryGetValue(kind, out Sprite cached) && cached != null) return cached;
            const int S = 96;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[S * S];
            float aa = 1.6f / S;

            for (int y = 0; y < S; y++)
            {
                float ny = ((y + 0.5f) / S) * 2f - 1f;
                for (int x = 0; x < S; x++)
                {
                    float nx = ((x + 0.5f) / S) * 2f - 1f;
                    float d = EvalIconSdf(kind, nx, ny);
                    float a = Mathf.Clamp01(0.5f - d / (aa * 2f));
                    byte ab = (byte)Mathf.RoundToInt(a * 255f);
                    px[y * S + x] = new Color32(255, 255, 255, ab);
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            Cache[kind] = sp;
            return sp;
        }

        private static float EvalIconSdf(CarromUtilityIconKind k, float x, float y)
        {
            const float sw = 0.082f; // crisp uniform stroke half-width
            switch (k)
            {
                case CarromUtilityIconKind.Gear:
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float ang = Mathf.Atan2(y, x);
                    float tooth = 0.55f + 0.14f * Mathf.Clamp(Mathf.Cos(ang * 8f) * 2.2f, -1f, 1f);
                    float outer = r - tooth;
                    float hole = 0.24f - r;
                    return Mathf.Max(outer, hole);
                }
                case CarromUtilityIconKind.SoundOn:
                {
                    float body = SdBox(x + 0.42f, y, 0.14f, 0.18f);
                    float cone = SdTrapezoidSpeaker(x + 0.16f, y);
                    float r = Mathf.Sqrt((x + 0.06f) * (x + 0.06f) + y * y);
                    float wave1 = x > 0.05f && Mathf.Abs(y) < x * 1.15f ? Mathf.Abs(r - 0.42f) - 0.065f : 1f;
                    float wave2 = x > 0.10f && Mathf.Abs(y) < x * 1.15f ? Mathf.Abs(r - 0.66f) - 0.065f : 1f;
                    return Mathf.Min(Mathf.Min(body, cone), Mathf.Min(wave1, wave2));
                }
                case CarromUtilityIconKind.SoundOff:
                {
                    float body = SdBox(x + 0.44f, y, 0.13f, 0.17f);
                    float cone = SdTrapezoidSpeaker(x + 0.18f, y);
                    float x1 = SdSegment(x, y, 0.18f, -0.24f, 0.66f, 0.24f) - 0.072f;
                    float x2 = SdSegment(x, y, 0.18f, 0.24f, 0.66f, -0.24f) - 0.072f;
                    return Mathf.Min(Mathf.Min(body, cone), Mathf.Min(x1, x2));
                }
                case CarromUtilityIconKind.MusicOn:
                {
                    float head1 = Mathf.Sqrt((x + 0.34f) * (x + 0.34f) + (y + 0.38f) * (y + 0.38f)) - 0.17f;
                    float head2 = Mathf.Sqrt((x - 0.30f) * (x - 0.30f) + (y + 0.28f) * (y + 0.28f)) - 0.17f;
                    float stem1 = SdSegment(x, y, -0.20f, -0.34f, -0.20f, 0.48f) - 0.068f;
                    float stem2 = SdSegment(x, y, 0.44f, -0.24f, 0.44f, 0.58f) - 0.068f;
                    float bar = SdSegment(x, y, -0.20f, 0.48f, 0.44f, 0.58f) - 0.088f;
                    return Mathf.Min(Mathf.Min(head1, head2), Mathf.Min(Mathf.Min(stem1, stem2), bar));
                }
                case CarromUtilityIconKind.MusicOff:
                {
                    float baseNote = EvalIconSdf(CarromUtilityIconKind.MusicOn, x, y);
                    float slash = SdSegment(x, y, -0.66f, 0.66f, 0.66f, -0.66f) - 0.075f;
                    return Mathf.Min(baseNote, slash);
                }
                case CarromUtilityIconKind.VibrateOn:
                {
                    float phoneOuter = SdRoundedBox(x, y, 0.28f, 0.50f, 0.10f);
                    float phoneInner = SdRoundedBox(x, y, 0.17f, 0.38f, 0.04f);
                    float phone = Mathf.Max(phoneOuter, -phoneInner);
                    float l1 = SdSegment(x, y, -0.48f, -0.28f, -0.48f, 0.28f) - 0.055f;
                    float l2 = SdSegment(x, y, -0.68f, -0.16f, -0.68f, 0.16f) - 0.055f;
                    float r1 = SdSegment(x, y, 0.48f, -0.28f, 0.48f, 0.28f) - 0.055f;
                    float r2 = SdSegment(x, y, 0.68f, -0.16f, 0.68f, 0.16f) - 0.055f;
                    return Mathf.Min(phone, Mathf.Min(Mathf.Min(l1, l2), Mathf.Min(r1, r2)));
                }
                case CarromUtilityIconKind.VibrateOff:
                {
                    float phoneOuter = SdRoundedBox(x, y, 0.28f, 0.50f, 0.10f);
                    float phoneInner = SdRoundedBox(x, y, 0.17f, 0.38f, 0.04f);
                    float phone = Mathf.Max(phoneOuter, -phoneInner);
                    float slash = SdSegment(x, y, -0.62f, 0.62f, 0.62f, -0.62f) - 0.075f;
                    return Mathf.Min(phone, slash);
                }
                case CarromUtilityIconKind.BackArrow:
                {
                    float shaft = SdSegment(x, y, -0.46f, 0f, 0.52f, 0f) - sw;
                    float top = SdSegment(x, y, -0.50f, 0f, -0.02f, 0.46f) - sw;
                    float bot = SdSegment(x, y, -0.50f, 0f, -0.02f, -0.46f) - sw;
                    return Mathf.Min(shaft, Mathf.Min(top, bot));
                }
                case CarromUtilityIconKind.CloseX:
                {
                    float d1 = SdSegment(x, y, -0.46f, -0.46f, 0.46f, 0.46f) - 0.092f;
                    float d2 = SdSegment(x, y, -0.46f, 0.46f, 0.46f, -0.46f) - 0.092f;
                    return Mathf.Min(d1, d2);
                }
                case CarromUtilityIconKind.ExitDoor:
                {
                    float frameTop = SdSegment(x, y, -0.54f, 0.52f, 0.06f, 0.52f) - 0.072f;
                    float frameBot = SdSegment(x, y, -0.54f, -0.52f, 0.06f, -0.52f) - 0.072f;
                    float frameLeft = SdSegment(x, y, -0.54f, -0.52f, -0.54f, 0.52f) - 0.072f;
                    float arrowShaft = SdSegment(x, y, -0.14f, 0f, 0.58f, 0f) - 0.072f;
                    float arrowTop = SdSegment(x, y, 0.58f, 0f, 0.24f, 0.30f) - 0.072f;
                    float arrowBot = SdSegment(x, y, 0.58f, 0f, 0.24f, -0.30f) - 0.072f;
                    return Mathf.Min(Mathf.Min(frameTop, frameBot), Mathf.Min(frameLeft, Mathf.Min(arrowShaft, Mathf.Min(arrowTop, arrowBot))));
                }
                case CarromUtilityIconKind.Rotate180:
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float ang = Mathf.Atan2(y, x);
                    float arc = (ang > -2.4f && ang < 2.1f) ? Mathf.Abs(r - 0.48f) - 0.075f : 1f;
                    float h1 = SdSegment(x, y, -0.25f, 0.41f, -0.52f, 0.42f) - 0.068f;
                    float h2 = SdSegment(x, y, -0.25f, 0.41f, -0.32f, 0.66f) - 0.068f;
                    return Mathf.Min(arc, Mathf.Min(h1, h2));
                }
                case CarromUtilityIconKind.Copy:
                {
                    float front = Mathf.Max(SdRoundedBox(x - 0.14f, y + 0.12f, 0.34f, 0.42f, 0.08f), -SdRoundedBox(x - 0.14f, y + 0.12f, 0.22f, 0.30f, 0.03f));
                    float backTop = SdSegment(x, y, -0.46f, 0.52f, 0.16f, 0.52f) - 0.065f;
                    float backLeft = SdSegment(x, y, -0.46f, -0.22f, -0.46f, 0.52f) - 0.065f;
                    return Mathf.Min(front, Mathf.Min(backTop, backLeft));
                }
                case CarromUtilityIconKind.Share:
                {
                    float n1 = Mathf.Sqrt((x + 0.42f) * (x + 0.42f) + y * y) - 0.15f;
                    float n2 = Mathf.Sqrt((x - 0.38f) * (x - 0.38f) + (y - 0.42f) * (y - 0.42f)) - 0.15f;
                    float n3 = Mathf.Sqrt((x - 0.38f) * (x - 0.38f) + (y + 0.42f) * (y + 0.42f)) - 0.15f;
                    float e1 = SdSegment(x, y, -0.34f, 0.05f, 0.30f, 0.38f) - 0.062f;
                    float e2 = SdSegment(x, y, -0.34f, -0.05f, 0.30f, -0.38f) - 0.062f;
                    return Mathf.Min(Mathf.Min(n1, Mathf.Min(n2, n3)), Mathf.Min(e1, e2));
                }
                case CarromUtilityIconKind.Lock:
                {
                    float body = SdRoundedBox(x, y + 0.22f, 0.44f, 0.34f, 0.10f);
                    float r = Mathf.Sqrt(x * x + (y - 0.18f) * (y - 0.18f));
                    float shackle = y >= 0.14f ? Mathf.Abs(r - 0.28f) - 0.075f : 1f;
                    float keyHole = Mathf.Sqrt(x * x + (y + 0.20f) * (y + 0.20f)) - 0.09f;
                    return Mathf.Min(Mathf.Max(body, -keyHole), shackle);
                }
                case CarromUtilityIconKind.RewardVideo:
                {
                    float frame = Mathf.Max(SdRoundedBox(x, y, 0.62f, 0.46f, 0.14f), -SdRoundedBox(x, y, 0.50f, 0.34f, 0.06f));
                    // Play triangle pointing right
                    float tri = SdTrianglePlay(x, y, 0.24f);
                    return Mathf.Min(frame, tri);
                }
                case CarromUtilityIconKind.ClubHome:
                {
                    float roofL = SdSegment(x, y, -0.58f, 0.04f, 0f, 0.56f) - sw;
                    float roofR = SdSegment(x, y, 0.58f, 0.04f, 0f, 0.56f) - sw;
                    float wallL = SdSegment(x, y, -0.40f, 0.12f, -0.40f, -0.50f) - sw;
                    float wallR = SdSegment(x, y, 0.40f, 0.12f, 0.40f, -0.50f) - sw;
                    float floor = SdSegment(x, y, -0.40f, -0.50f, 0.40f, -0.50f) - sw;
                    return Mathf.Min(Mathf.Min(roofL, roofR), Mathf.Min(Mathf.Min(wallL, wallR), floor));
                }
                case CarromUtilityIconKind.TargetCrosshair:
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float ring = Mathf.Abs(r - 0.46f) - 0.07f;
                    float dot = r - 0.13f;
                    float hL = SdSegment(x, y, -0.68f, 0f, -0.32f, 0f) - 0.06f;
                    float hR = SdSegment(x, y, 0.32f, 0f, 0.68f, 0f) - 0.06f;
                    float vT = SdSegment(x, y, 0f, 0.32f, 0f, 0.68f) - 0.06f;
                    float vB = SdSegment(x, y, 0f, -0.68f, 0f, -0.32f) - 0.06f;
                    return Mathf.Min(Mathf.Min(ring, dot), Mathf.Min(Mathf.Min(hL, hR), Mathf.Min(vT, vB)));
                }
                case CarromUtilityIconKind.KitBriefcase:
                {
                    float bag = Mathf.Max(SdRoundedBox(x, y + 0.08f, 0.54f, 0.38f, 0.10f), -SdRoundedBox(x, y + 0.08f, 0.42f, 0.26f, 0.04f));
                    float handle = Mathf.Max(SdRoundedBox(x, y - 0.38f, 0.24f, 0.14f, 0.06f), -SdRoundedBox(x, y - 0.38f, 0.14f, 0.06f, 0.02f));
                    float clasp = SdBox(x, y + 0.02f, 0.12f, 0.08f);
                    return Mathf.Min(Mathf.Min(bag, handle), clasp);
                }
                case CarromUtilityIconKind.RankPodium:
                {
                    float mid = SdRoundedBox(x, y + 0.04f, 0.18f, 0.46f, 0.05f);
                    float left = SdRoundedBox(x + 0.42f, y + 0.20f, 0.17f, 0.30f, 0.05f);
                    float right = SdRoundedBox(x - 0.42f, y + 0.28f, 0.17f, 0.22f, 0.05f);
                    return Mathf.Min(mid, Mathf.Min(left, right));
                }
                case CarromUtilityIconKind.OnlineGlobe:
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float outer = Mathf.Abs(r - 0.56f) - 0.068f;
                    float eq = r <= 0.56f ? Mathf.Abs(y) - 0.052f : 1f;
                    float mer = r <= 0.56f ? Mathf.Abs(Mathf.Abs(x) - 0.26f * Mathf.Sqrt(Mathf.Max(0f, 1f - (y / 0.56f) * (y / 0.56f)))) - 0.052f : 1f;
                    return Mathf.Min(outer, Mathf.Min(eq, mer));
                }
                case CarromUtilityIconKind.DragGrip:
                {
                    float d = 1f;
                    for (int row = -1; row <= 1; row++)
                    {
                        float cy = row * 0.36f;
                        for (int col = -1; col <= 1; col += 2)
                        {
                            float cx = col * 0.24f;
                            float dot = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - 0.115f;
                            if (dot < d) d = dot;
                        }
                    }
                    return d;
                }
                case CarromUtilityIconKind.FriendsPeople:
                default:
                {
                    float h1 = Mathf.Sqrt((x + 0.24f) * (x + 0.24f) + (y - 0.26f) * (y - 0.26f)) - 0.18f;
                    float h2 = Mathf.Sqrt((x - 0.28f) * (x - 0.28f) + (y - 0.20f) * (y - 0.20f)) - 0.15f;
                    float b1 = SdRoundedBox(x + 0.24f, y + 0.30f, 0.28f, 0.20f, 0.14f);
                    float b2 = SdRoundedBox(x - 0.28f, y + 0.32f, 0.22f, 0.17f, 0.12f);
                    return Mathf.Min(Mathf.Min(h1, h2), Mathf.Min(b1, b2));
                }
            }
        }

        private static float SdBox(float x, float y, float bx, float by)
        {
            float dx = Mathf.Abs(x) - bx;
            float dy = Mathf.Abs(y) - by;
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f)) + Mathf.Min(Mathf.Max(dx, dy), 0f);
        }

        private static float SdRoundedBox(float x, float y, float bx, float by, float r)
        {
            return SdBox(x, y, bx - r, by - r) - r;
        }

        private static float SdSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float pax = px - ax, pay = py - ay;
            float bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(0.0001f, bax * bax + bay * bay));
            float dx = pax - bax * h;
            float dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float SdTrapezoidSpeaker(float x, float y)
        {
            // Cone from x=-0.16 (half-h 0.18) to x=+0.14 (half-h 0.44)
            float t = Mathf.Clamp01((x + 0.16f) / 0.30f);
            float halfH = Mathf.Lerp(0.18f, 0.44f, t);
            float dx = Mathf.Abs(x + 0.01f) - 0.15f;
            float dy = Mathf.Abs(y) - halfH;
            return Mathf.Max(dx, dy);
        }

        private static float SdTrianglePlay(float x, float y, float s)
        {
            float px = x + s * 0.15f;
            float dLeft = -s * 0.65f - px;
            float dTop = (px + s * 0.65f) * 0.56f + y - s * 0.85f;
            float dBot = (px + s * 0.65f) * 0.56f - y - s * 0.85f;
            return Mathf.Max(dLeft, Mathf.Max(dTop, dBot));
        }
    }
}
