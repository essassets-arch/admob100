using System;
using UnityEngine;

namespace Emperor.BlockGridZen
{
    [Serializable]
    public struct ZenThemeSpec
    {
        public string Id;
        public string DisplayName;
        public string Subtitle;
        public string SfxProfile;
        public int CostCoins;
        public Color CanvasBg;
        public Color CardSurface;
        public Color BoardRecessedTray;
        public Color BlockTop;
        public Color BlockBottom;
        public Color BlockPressLip;
        public Color PrimaryCobaltCta;
        public Color AccentGold;
    }

    /// <summary>
    /// Approved Phase 0 Figma Apple Arcade Tactile Studio Design Tokens.
    /// Typography: Outfit (Display) + Plus Jakarta Sans (UI) + JetBrains Mono (Tabular Telemetry).
    /// Zero curly serifs, zero raw Unicode emojis in UI chrome.
    /// </summary>
    public static class ZenThemeCatalog
    {
        public const string DisplayFontName = "Outfit";
        public const string UiFontName = "Plus Jakarta Sans";
        public const string TelemetryFontName = "JetBrains Mono";

        public static readonly Color PorcelainCanvas = new Color(0.965f, 0.969f, 0.980f); // #F6F7FA
        public static readonly Color CeramicSurface = Color.white;                        // #FFFFFF
        public static readonly Color DeepSlateInk = new Color(0.059f, 0.090f, 0.165f);    // #0F172A
        public static readonly Color RoyalCobaltTop = new Color(0.231f, 0.510f, 0.965f);  // #3B82F6
        public static readonly Color RoyalCobaltBot = new Color(0.145f, 0.388f, 0.922f);  // #2563EB
        public static readonly Color RoyalCobaltLip = new Color(0.118f, 0.251f, 0.686f);  // #1E40AF

        public static readonly ZenThemeSpec[] Themes =
        {
            new ZenThemeSpec
            {
                Id = "hinoki_alabaster",
                DisplayName = "Hinoki Alabaster",
                Subtitle = "Warm cedar blocks on porcelain ceramic tray with crisp specular light",
                SfxProfile = "Warm Marimba",
                CostCoins = 0,
                CanvasBg = PorcelainCanvas,
                CardSurface = CeramicSurface,
                BoardRecessedTray = new Color(0.875f, 0.902f, 0.945f), // #DFE6F1
                BlockTop = new Color(0.941f, 0.812f, 0.627f),          // #F0CFA0
                BlockBottom = new Color(0.839f, 0.631f, 0.361f),       // #D6A15C
                BlockPressLip = new Color(0.659f, 0.455f, 0.200f),     // #A87433
                PrimaryCobaltCta = RoyalCobaltBot,
                AccentGold = new Color(0.961f, 0.620f, 0.043f)         // #F59E0B
            },
            new ZenThemeSpec
            {
                Id = "kyoto_jade",
                DisplayName = "Kyoto Jade Ceramic",
                Subtitle = "Hand-glazed emerald ceramic tiles with cool studio light reflections",
                SfxProfile = "Glass Chime",
                CostCoins = 320,
                CanvasBg = PorcelainCanvas,
                CardSurface = CeramicSurface,
                BoardRecessedTray = new Color(0.867f, 0.914f, 0.902f),
                BlockTop = new Color(0.204f, 0.827f, 0.600f),          // #34D399
                BlockBottom = new Color(0.020f, 0.588f, 0.412f),       // #059669
                BlockPressLip = new Color(0.024f, 0.373f, 0.275f),     // #065F46
                PrimaryCobaltCta = RoyalCobaltBot,
                AccentGold = new Color(0.961f, 0.620f, 0.043f)
            },
            new ZenThemeSpec
            {
                Id = "gold_kintsugi",
                DisplayName = "Gold Kintsugi Ivory",
                Subtitle = "Matte bone-ivory stone inlaid with luminous 24k brushed gold seams",
                SfxProfile = "Porcelain Bell",
                CostCoins = 540,
                CanvasBg = PorcelainCanvas,
                CardSurface = CeramicSurface,
                BoardRecessedTray = new Color(0.910f, 0.894f, 0.863f),
                BlockTop = new Color(1.000f, 0.984f, 0.922f),          // #FFFBEB
                BlockBottom = new Color(0.953f, 0.910f, 0.824f),       // #F3E8D2
                BlockPressLip = new Color(0.851f, 0.467f, 0.024f),     // #D97706
                PrimaryCobaltCta = RoyalCobaltBot,
                AccentGold = new Color(0.851f, 0.467f, 0.024f)
            },
            new ZenThemeSpec
            {
                Id = "obsidian_gem",
                DisplayName = "Obsidian Sapphire Gem",
                Subtitle = "Velvet midnight slate tray paired with electric beveled sapphire gems",
                SfxProfile = "Deep Crystal",
                CostCoins = 720,
                CanvasBg = PorcelainCanvas,
                CardSurface = CeramicSurface,
                BoardRecessedTray = new Color(0.118f, 0.161f, 0.231f), // #1E293B
                BlockTop = new Color(0.376f, 0.647f, 0.980f),          // #60A5FA
                BlockBottom = new Color(0.118f, 0.227f, 0.541f),       // #1E3A8A
                BlockPressLip = new Color(0.059f, 0.090f, 0.165f),     // #0F172A
                PrimaryCobaltCta = RoyalCobaltBot,
                AccentGold = new Color(0.961f, 0.620f, 0.043f)
            },
            new ZenThemeSpec
            {
                Id = "sakura_porcelain",
                DisplayName = "Sakura Porcelain",
                Subtitle = "Blush-ivory Kyoto ceramic tiles with soft rose-gold glaze sheen",
                SfxProfile = "Sakura Chime",
                CostCoins = 420,
                CanvasBg = new Color(0.985f, 0.955f, 0.962f),
                CardSurface = CeramicSurface,
                BoardRecessedTray = new Color(0.925f, 0.875f, 0.890f),
                BlockTop = new Color(0.988f, 0.906f, 0.925f),
                BlockBottom = new Color(0.953f, 0.776f, 0.827f),
                BlockPressLip = new Color(0.761f, 0.451f, 0.545f),
                PrimaryCobaltCta = RoyalCobaltBot,
                AccentGold = new Color(0.925f, 0.431f, 0.569f)
            },
            new ZenThemeSpec
            {
                Id = "walnut_brass",
                DisplayName = "Walnut & Brass",
                Subtitle = "Hand-rubbed espresso walnut hardwood framed in inlaid antique brass",
                SfxProfile = "Warm Bass Wood",
                CostCoins = 640,
                CanvasBg = new Color(0.955f, 0.935f, 0.905f),
                CardSurface = CeramicSurface,
                BoardRecessedTray = new Color(0.840f, 0.790f, 0.725f),
                BlockTop = new Color(0.357f, 0.227f, 0.141f),
                BlockBottom = new Color(0.227f, 0.133f, 0.078f),
                BlockPressLip = new Color(0.145f, 0.082f, 0.043f),
                PrimaryCobaltCta = RoyalCobaltBot,
                AccentGold = new Color(0.831f, 0.627f, 0.251f)
            }
        };

        public static ZenThemeSpec FindById(string themeId)
        {
            for (int i = 0; i < Themes.Length; i++)
            {
                if (string.Equals(Themes[i].Id, themeId, StringComparison.OrdinalIgnoreCase))
                    return Themes[i];
            }
            return Themes[0];
        }
    }
}
