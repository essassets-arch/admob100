using System.Collections.Generic;
using UnityEngine;

namespace Emperor.CarromClash.Core
{
    public struct CarromStrikerStyleDef
    {
        public string Id;
        public string DisplayName;
        public Color RimLight;
        public Color RimDark;
        public Color BodyLight;
        public Color BodyDark;
        public Color InlayRing;
        public Color GemLight;
        public Color GemDark;
    }

    /// <summary>
    /// 100% Procedural Lathe-Turned 3D Carrom Coins, Sculpted Acrylic/Jewel Strikers,
    /// Palette A Royal Sapphire Stadium Backdrop, Brushed Metallic Carrom Pool Slider Track,
    /// and Frosted Compass Pro Aiming Reticle — ZERO AI PNGs, ZERO cartoon wagon-wheels!
    /// </summary>
    public static class ProceduralCarromPieces3D
    {
        private static readonly Dictionary<string, Texture2D> StrikerTexCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> StrikerSpriteCache = new Dictionary<string, Sprite>();
        private static Texture2D _whiteCoinTex;
        private static Texture2D _blackCoinTex;
        private static Texture2D _queenTex;
        private static Sprite _whiteCoinSprite;
        private static Sprite _blackCoinSprite;
        private static Sprite _queenSprite;
        private static Texture2D _sapphireBgTex;
        private static Sprite _sapphireBgSprite;
        private static Sprite _metallicRailSprite;
        private static Texture2D _frostedAimRingTex;
        private static Texture2D _dashedGhostRingTex;
        private static Texture2D _pullArrowTex;

        public static readonly CarromStrikerStyleDef[] AllStrikers =
        {
            new CarromStrikerStyleDef
            {
                Id = "striker_cobalt_comet", DisplayName = "Pearl Sovereign",
                RimLight = Hex(0xE2E8F0), RimDark = Hex(0x64748B),
                BodyLight = Hex(0xFFFFFF), BodyDark = Hex(0xCBD5E1),
                InlayRing = Hex(0xF59E0B), GemLight = Hex(0x60A5FA), GemDark = Hex(0x1E3A8A)
            },
            new CarromStrikerStyleDef
            {
                Id = "striker_kyoto_jade", DisplayName = "Emerald Viper",
                RimLight = Hex(0xFDE68A), RimDark = Hex(0xB45309),
                BodyLight = Hex(0x34D399), BodyDark = Hex(0x065F46),
                InlayRing = Hex(0xFCD34D), GemLight = Hex(0xA7F3D0), GemDark = Hex(0x047857)
            },
            new CarromStrikerStyleDef
            {
                Id = "striker_crimson_lotus", DisplayName = "Ruby Emperor",
                RimLight = Hex(0xFEF08A), RimDark = Hex(0xCA8A04),
                BodyLight = Hex(0xFB7185), BodyDark = Hex(0x881337),
                InlayRing = Hex(0xFDE047), GemLight = Hex(0xFFE4E6), GemDark = Hex(0xBE123C)
            },
            new CarromStrikerStyleDef
            {
                Id = "striker_hinoki_brass", DisplayName = "Cobalt Glacier",
                RimLight = Hex(0xE2E8F0), RimDark = Hex(0x475569),
                BodyLight = Hex(0x38BDF8), BodyDark = Hex(0x1E3A8A),
                InlayRing = Hex(0xE0F2FE), GemLight = Hex(0xBAE6FD), GemDark = Hex(0x0284C7)
            },
            new CarromStrikerStyleDef
            {
                Id = "striker_kintsugi_sovereign", DisplayName = "Obsidian Phantom",
                RimLight = Hex(0xFCD34D), RimDark = Hex(0x92400E),
                BodyLight = Hex(0x334155), BodyDark = Hex(0x090D16),
                InlayRing = Hex(0xF59E0B), GemLight = Hex(0xFDE047), GemDark = Hex(0xB45309)
            },
            new CarromStrikerStyleDef
            {
                Id = "striker_obsidian_crown", DisplayName = "Solaris 24K",
                RimLight = Hex(0xFFFBEB), RimDark = Hex(0xD97706),
                BodyLight = Hex(0xFDE047), BodyDark = Hex(0x92400E),
                InlayRing = Hex(0xFFFFFF), GemLight = Hex(0xFEF9C3), GemDark = Hex(0xE11D48)
            }
        };

        public static CarromStrikerStyleDef GetStrikerStyle(string strikerId)
        {
            if (!string.IsNullOrEmpty(strikerId))
            {
                for (int i = 0; i < AllStrikers.Length; i++)
                {
                    if (AllStrikers[i].Id == strikerId) return AllStrikers[i];
                }
            }
            return AllStrikers[0];
        }

        public static Texture2D GetWhiteCoinTexture()
        {
            if (_whiteCoinTex != null) return _whiteCoinTex;
            // High-gloss lacquered pearl-ivory face + warm turned walnut rings + espresso bevel rim
            _whiteCoinTex = BuildLatheCoinTexture(256, Hex(0xFFFFFF), Hex(0xF7EFE0), Hex(0xB38C56), new Color(0.36f, 0.22f, 0.09f, 0.62f), Hex(0x3B2312), false);
            return _whiteCoinTex;
        }

        public static Texture2D GetBlackCoinTexture()
        {
            if (_blackCoinTex != null) return _blackCoinTex;
            // Refined satin-ebony obsidian face + subtle brushed rim (gloss activates dynamically in motion!)
            _blackCoinTex = BuildLatheCoinTexture(256, Hex(0x3B4657), Hex(0x181F2A), Hex(0x070A10), new Color(0.80f, 0.84f, 0.90f, 0.30f), Hex(0x6E7D92), false);
            return _blackCoinTex;
        }

        public static Texture2D GetQueenTexture()
        {
            if (_queenTex != null) return _queenTex;
            _queenTex = BuildLatheCoinTexture(256, Hex(0xFF7B9C), Hex(0xDE1B46), Hex(0x780D29), new Color(1.00f, 0.92f, 0.56f, 0.76f), Hex(0x4F0618), true);
            return _queenTex;
        }

        public static Sprite GetWhiteCoinSprite()
        {
            if (_whiteCoinSprite != null) return _whiteCoinSprite;
            Texture2D tex = GetWhiteCoinTexture();
            _whiteCoinSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            return _whiteCoinSprite;
        }

        public static Sprite GetBlackCoinSprite()
        {
            if (_blackCoinSprite != null) return _blackCoinSprite;
            Texture2D tex = GetBlackCoinTexture();
            _blackCoinSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            return _blackCoinSprite;
        }

        public static Sprite GetQueenSprite()
        {
            if (_queenSprite != null) return _queenSprite;
            Texture2D tex = GetQueenTexture();
            _queenSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            return _queenSprite;
        }

        public static Texture2D GetStrikerTexture(string strikerId)
        {
            CarromStrikerStyleDef style = GetStrikerStyle(strikerId);
            if (StrikerTexCache.TryGetValue(style.Id, out Texture2D cached) && cached != null) return cached;
            Texture2D tex = BuildSculptedStrikerTexture(256, style);
            StrikerTexCache[style.Id] = tex;
            return tex;
        }

        public static Sprite GetStrikerSprite(string strikerId)
        {
            CarromStrikerStyleDef style = GetStrikerStyle(strikerId);
            if (StrikerSpriteCache.TryGetValue(style.Id, out Sprite cached) && cached != null) return cached;
            Texture2D tex = GetStrikerTexture(style.Id);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            StrikerSpriteCache[style.Id] = sp;
            return sp;
        }

        public static Texture2D GetRoyalSapphireBackdropTexture()
        {
            if (_sapphireBgTex != null) return _sapphireBgTex;
            const int w = 256, h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[w * h];
            // Luxury Dark Walnut & Obsidian Club Spotlight (warm espresso pool-lamp glow, ZERO childish blue sunburst!)
            Color cSpot = Hex(0x211A16);
            Color cMid = Hex(0x110F11);
            Color cDeep = Hex(0x07080B);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    float dx = (u - 0.5f) * 1.15f;
                    float dy = (v - 0.56f) * 1.38f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = r < 0.55f
                        ? Color.Lerp(cSpot, cMid, r / 0.55f)
                        : Color.Lerp(cMid, cDeep, Mathf.Clamp01((r - 0.55f) / 0.65f));

                    // Ultra-subtle warm champagne table-lamp warmth near center
                    float lampGlow = Mathf.Exp(-r * r * 3.4f);
                    c = Color.Lerp(c, Hex(0x382A1E), lampGlow * 0.22f);
                    cols[y * w + x] = c;
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            _sapphireBgTex = tex;
            return tex;
        }

        public static Sprite GetRoyalSapphireBackdropSprite()
        {
            if (_sapphireBgSprite != null) return _sapphireBgSprite;
            Texture2D t = GetRoyalSapphireBackdropTexture();
            _sapphireBgSprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            return _sapphireBgSprite;
        }

        /// <summary>
        /// Machined Brushed-Steel Carrom Pool Slider Rail matching v4_ui_09_strikers_and_controls.png!
        /// </summary>
        public static Sprite GetBrushedMetallicRailSprite()
        {
            if (_metallicRailSprite != null) return _metallicRailSprite;
            const int w = 512, h = 96;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[w * h];
            float halfH = h * 0.5f;
            float rOuter = halfH - 2f;
            float rInner = rOuter - 7f;

            for (int y = 0; y < h; y++)
            {
                float dy = y - halfH;
                float vNorm = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    // Capsule SDF
                    float clampedX = Mathf.Clamp(x, halfH, w - halfH);
                    float dx = x - clampedX;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > rOuter + 1.5f)
                    {
                        cols[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float alpha = Mathf.Clamp01(rOuter + 0.5f - dist);
                    Color c;
                    if (dist > rInner)
                    {
                        // Luxury brushed satin champagne-bronze bezel
                        float sheen = Mathf.Sin(vNorm * Mathf.PI * 2.1f) * 0.5f + 0.5f;
                        float brushed = Mathf.Sin(x * 0.45f) * 0.025f;
                        c = Color.Lerp(Hex(0x524432), Hex(0xD8BC84), Mathf.Clamp01(sheen * 0.80f + 0.16f + brushed));
                    }
                    else
                    {
                        // Deep smoked obsidian-espresso metallic channel
                        c = Color.Lerp(Hex(0x1E1A18), Hex(0x0D0C0D), vNorm);
                        // Center slim recessed track groove
                        if (Mathf.Abs(dy) < 6f && x > 64 && x < w - 64)
                        {
                            float grooveT = Mathf.Clamp01(1f - Mathf.Abs(dy) / 6f);
                            c = Color.Lerp(c, Hex(0x050506), grooveT * 0.85f);
                        }
                        // Crisp champagne directional chevrons `<` on left and `>` on right
                        float chevL = Mathf.Abs(Mathf.Abs(dy) - (x - 30f));
                        float chevR = Mathf.Abs(Mathf.Abs(dy) - ((w - 30f) - x));
                        if ((x >= 28 && x <= 44 && Mathf.Abs(dy) <= 13f && chevL < 2.6f) ||
                            (x >= w - 44 && x <= w - 28 && Mathf.Abs(dy) <= 13f && chevR < 2.6f))
                        {
                            c = Color.Lerp(c, Hex(0xDFC48B), 0.72f);
                        }
                    }

                    c.a = alpha;
                    cols[y * w + x] = c;
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            _metallicRailSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return _metallicRailSprite;
        }

        /// <summary>
        /// Pre-built GPU Texture for the Frosted White-Gold Pro Compass Aiming Dial (0 per-frame LineRenderer rebuilds!).
        /// </summary>
        public static Texture2D GetFrostedAimRingTexture()
        {
            if (_frostedAimRingTex != null) return _frostedAimRingTex;
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.99f) { cols[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                    float ang = Mathf.Atan2(dy, dx);
                    if (ang < 0f) ang += Mathf.PI * 2f;

                    Color darkRim = new Color(0.04f, 0.06f, 0.11f, 0.94f);
                    Color col = Color.clear;
                    // Subtle dark-tinted calibration disc so bright power-ramp ring pops >10:1 on honey birch
                    if (r > 0.34f && r < 0.85f)
                    {
                        float lens = Mathf.Pow((r - 0.34f) / 0.51f, 1.6f);
                        col = new Color(0.04f, 0.06f, 0.11f, lens * 0.22f);
                    }

                    // Dual-layer outer dark obsidian halo + crisp white power-tintable dashed ring at r = 0.84
                    float ringD = Mathf.Abs(r - 0.84f);
                    float dash = Mathf.Sin(ang * 24f);
                    if (ringD < 0.065f)
                    {
                        float haloA = Mathf.Clamp01(1f - ringD / 0.065f) * 0.92f;
                        col = AlphaOver(col, new Color(darkRim.r, darkRim.g, darkRim.b, haloA));
                    }
                    if (ringD < 0.032f && dash > -0.22f)
                    {
                        float a = Mathf.Clamp01(1f - ringD / 0.032f);
                        col = AlphaOver(col, new Color(1f, 1f, 1f, a * 0.98f));
                    }

                    // 4 Precision Cardinal Compass Ticks (dark outline + crisp white core)
                    bool onTickOutline = (Mathf.Abs(dx) < 0.046f && Mathf.Abs(dy) > 0.70f && Mathf.Abs(dy) < 0.97f) ||
                                         (Mathf.Abs(dy) < 0.046f && Mathf.Abs(dx) > 0.70f && Mathf.Abs(dx) < 0.97f);
                    if (onTickOutline)
                    {
                        col = AlphaOver(col, darkRim);
                    }
                    bool onTick = (Mathf.Abs(dx) < 0.024f && Mathf.Abs(dy) > 0.73f && Mathf.Abs(dy) < 0.94f) ||
                                  (Mathf.Abs(dy) < 0.024f && Mathf.Abs(dx) > 0.73f && Mathf.Abs(dx) < 0.94f);
                    if (onTick)
                    {
                        col = AlphaOver(col, new Color(1f, 1f, 1f, 0.99f));
                    }

                    cols[y * size + x] = col;
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            _frostedAimRingTex = tex;
            return tex;
        }

        private static Texture2D _highContrastDotTex;

        public static Texture2D GetHighContrastSightDotTexture()
        {
            if (_highContrastDotTex != null) return _highContrastDotTex;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.96f) { cols[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    float outerA = Mathf.Clamp01((0.96f - r) * 14f);
                    // Bold dark obsidian border (0.56..0.96) + crisp luminous core (0..0.56)
                    Color c = r > 0.56f
                        ? new Color(0.04f, 0.06f, 0.11f, outerA * 0.96f)
                        : new Color(1f, 1f, 1f, 0.99f);
                    cols[y * size + x] = c;
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            _highContrastDotTex = tex;
            return tex;
        }

        public static Texture2D GetDashedGhostRingTexture()
        {
            if (_dashedGhostRingTex != null) return _dashedGhostRingTex;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float ringD = Mathf.Abs(r - 0.84f);
                    Color c = Color.clear;
                    if (ringD < 0.13f)
                    {
                        float bgA = Mathf.Clamp01(1f - ringD / 0.13f) * 0.90f;
                        c = new Color(0.04f, 0.06f, 0.11f, bgA);
                    }
                    if (ringD < 0.068f && Mathf.Sin(ang * 12f) > -0.15f)
                    {
                        float fgA = Mathf.Clamp01(1f - ringD / 0.068f) * 0.98f;
                        c = AlphaOver(c, new Color(1f, 1f, 1f, fgA));
                    }
                    cols[y * size + x] = c;
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            _dashedGhostRingTex = tex;
            return tex;
        }

        /// <summary>
        /// High-Contrast Dual-Layer Dark-Outlined Power Pull Arrow with Vivid Grip Ring!
        /// </summary>
        public static Texture2D GetTaperedPullArrowTexture()
        {
            if (_pullArrowTex != null) return _pullArrowTex;
            const int w = 64, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1); // 0 = striker center, 1 = pull handle tip
                for (int x = 0; x < w; x++)
                {
                    float u = ((float)x / (w - 1)) * 2f - 1f;
                    Color c = Color.clear;
                    // Bold dark obsidian border + crisp white-core tintable shaft from v = 0.04 to v = 0.88
                    if (v >= 0.03f && v <= 0.90f)
                    {
                        float outerW = Mathf.Lerp(0.24f, 0.58f, v);
                        float innerW = Mathf.Lerp(0.11f, 0.39f, v);
                        float au = Mathf.Abs(u);
                        if (au <= outerW)
                        {
                            float edge = Mathf.Clamp01((outerW - au) * 12f);
                            c = new Color(0.04f, 0.06f, 0.11f, 0.92f * edge);
                            if (au <= innerW)
                            {
                                float inEdge = Mathf.Clamp01((innerW - au) * 14f);
                                Color core = Color.Lerp(new Color(0.95f, 0.98f, 1f, 0.86f), new Color(1f, 1f, 1f, 0.99f), v);
                                c = AlphaOver(c, new Color(core.r, core.g, core.b, core.a * inEdge));
                            }
                        }
                    }
                    // High-contrast obsidian + white thumb-grip ring near tip (v = 0.88)
                    float gdx = u;
                    float gdy = (v - 0.88f) * 4f;
                    float gd = Mathf.Sqrt(gdx * gdx + gdy * gdy);
                    if (gd < 0.50f)
                    {
                        Color tip = gd > 0.36f ? new Color(0.04f, 0.06f, 0.11f, 0.96f) : new Color(1f, 1f, 1f, 0.99f);
                        float ta = Mathf.Clamp01((0.50f - gd) * 14f);
                        c = AlphaOver(c, new Color(tip.r, tip.g, tip.b, ta));
                    }
                    cols[y * w + x] = c;
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            _pullArrowTex = tex;
            return tex;
        }

        private static Texture2D BuildLatheCoinTexture(int size, Color hi, Color mid, Color edge, Color groove, Color outerRim, bool isQueen)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.985f) { cols[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                    float lt = Mathf.Sqrt((dx + 0.30f) * (dx + 0.30f) + (dy - 0.30f) * (dy - 0.30f)) / 1.32f;
                    Color c = lt < 0.58f ? Color.Lerp(hi, mid, lt / 0.58f) : Color.Lerp(mid, edge, Mathf.Clamp01((lt - 0.58f) / 0.42f));

                    // Turned-wood concentric lathe grooves
                    float g1 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.72f) / 0.048f);
                    float g2 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.43f) / 0.042f);
                    float g3 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.85f) / 0.036f) * 0.55f;
                    float g = Mathf.Max(g1, Mathf.Max(g2, g3));
                    c = Color.Lerp(c, new Color(groove.r, groove.g, groove.b, 1f), g * groove.a);

                    if (isQueen && r < 0.32f)
                    {
                        float ang = Mathf.Atan2(dy, dx);
                        float star = Mathf.Cos(ang * 6f) * 0.5f + 0.5f;
                        if (r < 0.14f + star * 0.13f) c = Color.Lerp(c, Hex(0xFEF08A), 0.75f);
                    }

                    // Gentle natural wood-satin lighting falloff at rest (dynamic shine driven by shader ONLY during play/motion!)
                    float sp = Mathf.Sqrt((dx + 0.28f) * (dx + 0.28f) + (dy - 0.30f) * (dy - 0.30f));
                    if (sp < 0.38f) c = Color.Lerp(c, Color.white, Mathf.Pow(1f - sp / 0.38f, 2.2f) * 0.12f);

                    // Crisp machined high-contrast outer bevel rim (prevents white coins blending into pale wood beds!)
                    if (r > 0.865f)
                    {
                        float rimT = Mathf.SmoothStep(0.865f, 0.945f, r);
                        c = Color.Lerp(c, outerRim, rimT * 0.90f);
                    }

                    c.a = Mathf.Clamp01((0.985f - r) * 32f);
                    cols[y * size + x] = c;
                }
            }
            tex.SetPixels32(cols);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D BuildSculptedStrikerTexture(int size, CarromStrikerStyleDef s)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var cols = new Color32[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.985f) { cols[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                    Color c;
                    if (r > 0.85f)
                    {
                        // Machined metallic outer bevel rim
                        float rt = Mathf.Clamp01((dx - dy + 1.4f) / 2.8f);
                        c = Color.Lerp(s.RimLight, s.RimDark, rt);
                    }
                    else
                    {
                        // Acrylic glossy dome body
                        float lt = Mathf.Sqrt((dx + 0.26f) * (dx + 0.26f) + (dy - 0.28f) * (dy - 0.28f)) / 1.15f;
                        c = Color.Lerp(s.BodyLight, s.BodyDark, Mathf.Clamp01(lt));

                        // Outer & inner engraved metallic rings
                        float outerRing = Mathf.Clamp01(1f - Mathf.Abs(r - 0.69f) / 0.042f);
                        float innerRing = Mathf.Clamp01(1f - Mathf.Abs(r - 0.50f) / 0.022f);
                        c = Color.Lerp(c, s.InlayRing, outerRing * 0.92f);
                        c = Color.Lerp(c, Color.white, innerRing * 0.35f);

                        // Subtle 6-sided diamond geometric hex engraving
                        float hexR = HexDistance(dx, dy);
                        float hexLine = Mathf.Clamp01(1f - Mathf.Abs(hexR - 0.50f) / 0.028f);
                        c = Color.Lerp(c, s.InlayRing, hexLine * 0.62f);

                        // Faceted Center Jewel Cabochon
                        if (r <= 0.30f)
                        {
                            float gLt = Mathf.Sqrt((dx + 0.10f) * (dx + 0.10f) + (dy - 0.12f) * (dy - 0.12f)) / 0.34f;
                            Color gem = gLt < 0.25f ? Color.Lerp(Color.white, s.GemLight, gLt / 0.25f) : Color.Lerp(s.GemLight, s.GemDark, Mathf.Clamp01((gLt - 0.25f) / 0.75f));
                            float gMask = Mathf.Clamp01((0.285f - r) * 24f);
                            c = Color.Lerp(c, gem, gMask);
                            float gRim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.29f) / 0.028f);
                            c = Color.Lerp(c, s.InlayRing, gRim * 0.92f);
                        }

                        // Subtle brushed satin acrylic reflection at rest (bright dynamic shine triggers ONLY during motion!)
                        float rotX = dx * 0.84f - dy * 0.54f;
                        float rotY = dx * 0.54f + dy * 0.84f;
                        float specD = Mathf.Sqrt(((rotX + 0.05f) / 0.46f) * ((rotX + 0.05f) / 0.46f) + ((rotY - 0.38f) / 0.19f) * ((rotY - 0.38f) / 0.19f));
                        if (specD < 1f)
                        {
                            c = Color.Lerp(c, Color.white, (1f - specD * specD) * 0.14f);
                        }
                    }

                    c.a = Mathf.Clamp01((0.985f - r) * 30f);
                    cols[y * size + x] = c;
                }
            }

            tex.SetPixels32(cols);
            tex.Apply(false, false);
            return tex;
        }

        private static float HexDistance(float x, float y)
        {
            float ax = Mathf.Abs(x);
            float ay = Mathf.Abs(y);
            return Mathf.Max(ax * 0.8660254f + ay * 0.5f, ay);
        }

        private static Color AlphaOver(Color dst, Color src)
        {
            float outA = src.a + dst.a * (1f - src.a);
            if (outA < 0.0001f) return Color.clear;
            return new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA,
                outA);
        }

        private static Color Hex(uint rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }
    }
}
