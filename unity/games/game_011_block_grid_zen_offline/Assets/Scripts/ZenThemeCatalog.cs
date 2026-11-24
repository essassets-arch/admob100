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
        public int CostCoins;
        public Color CanvasBg;
        public Color BoardSurface;
        public Color BlockPrimary;
        public Color BlockHighlight;
        public Color AccentGold;
    }

    /// <summary>
    /// Crisp White-First Hinoki Wood default + 3 earnable Design Customize Studio palettes.
    /// </summary>
    public static class ZenThemeCatalog
    {
        public static readonly ZenThemeSpec[] Themes =
        {
            new ZenThemeSpec
            {
                Id = "hinoki_light",
                DisplayName = "Hinoki Alabaster",
                Subtitle = "Crisp white editorial tray & Japanese cypress blocks",
                CostCoins = 0,
                CanvasBg = new Color(0.961f, 0.961f, 0.949f),
                BoardSurface = Color.white,
                BlockPrimary = new Color(0.753f, 0.494f, 0.239f),
                BlockHighlight = new Color(0.890f, 0.686f, 0.427f),
                AccentGold = new Color(0.706f, 0.325f, 0.035f)
            },
            new ZenThemeSpec
            {
                Id = "smoked_walnut",
                DisplayName = "Smoked Walnut",
                Subtitle = "Warm craft walnut woodblocks on ivory parchment",
                CostCoins = 200,
                CanvasBg = new Color(0.953f, 0.918f, 0.878f),
                BoardSurface = new Color(1f, 0.984f, 0.961f),
                BlockPrimary = new Color(0.471f, 0.208f, 0.059f),
                BlockHighlight = new Color(0.659f, 0.341f, 0.149f),
                AccentGold = new Color(0.851f, 0.467f, 0.024f)
            },
            new ZenThemeSpec
            {
                Id = "matcha_ceramic",
                DisplayName = "Matcha Ceramic",
                Subtitle = "Porcelain surface & glazed Kyoto emerald tiles",
                CostCoins = 320,
                CanvasBg = new Color(0.949f, 0.965f, 0.949f),
                BoardSurface = Color.white,
                BlockPrimary = new Color(0.016f, 0.471f, 0.341f),
                BlockHighlight = new Color(0.063f, 0.725f, 0.506f),
                AccentGold = new Color(0.706f, 0.325f, 0.035f)
            },
            new ZenThemeSpec
            {
                Id = "kyoto_slate",
                DisplayName = "Kyoto Slate OLED",
                Subtitle = "Deep nocturnal slate & luminous cyan glass tiles",
                CostCoins = 420,
                CanvasBg = new Color(0.043f, 0.059f, 0.090f),
                BoardSurface = new Color(0.078f, 0.106f, 0.153f),
                BlockPrimary = new Color(0.220f, 0.741f, 0.973f),
                BlockHighlight = new Color(0.490f, 0.827f, 0.988f),
                AccentGold = new Color(0.961f, 0.620f, 0.043f)
            }
        };
    }
}
