using System;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    public enum BiomePropStyle
    {
        KyotoBamboo = 0,
        SakuraRiver = 1,
        GoldenTemple = 2,
        JadeObservatory = 3,
        ImperialCitadel = 4,
        EmperorPeak = 5
    }

    [Serializable]
    public struct ChapterBiomeConfig
    {
        public int BiomeIndex;
        public string DisplayName;
        public string AccentHex;
        public BiomePropStyle PropStyle;
        public Color SkyColor;
        public Color GroundLight;
        public Color GroundDark;
        public Color CliffColor;
        public Color PathStoneColor;
        public Color WaterShallow;
        public Color WaterDeep;
        public Color FoliagePrimary;
        public Color FoliageSecondary;
        public Color ArchitecturePrimary;
        public Color ArchitectureTrim;
        public Color PetalParticleColor;
        public Color RimLightColor;
    }

    /// <summary>
    /// Data-Driven Biome Catalog driving the Real Interactive 3D Saga World Map across all 1,050+ stages.
    /// Zero static JPG world backdrops required — every chapter dynamically re-themes 3D terrain gradients,
    /// animated river water shaders, bamboo/sakura/pagoda foliage, bridges, lanterns, and petal particles!
    /// </summary>
    public static class ChapterBiomeCatalog
    {
        private static readonly ChapterBiomeConfig[] Biomes =
        {
            new ChapterBiomeConfig
            {
                BiomeIndex = 0,
                DisplayName = "KYOTO BAMBOO VILLAGE",
                AccentHex = "#059669",
                PropStyle = BiomePropStyle.KyotoBamboo,
                SkyColor = new Color(0.45f, 0.78f, 0.99f),
                GroundLight = new Color(0.42f, 0.80f, 0.34f),
                GroundDark = new Color(0.18f, 0.54f, 0.26f),
                CliffColor = new Color(0.42f, 0.33f, 0.25f),
                PathStoneColor = new Color(0.96f, 0.91f, 0.78f),
                WaterShallow = new Color(0.18f, 0.86f, 0.88f),
                WaterDeep = new Color(0.05f, 0.50f, 0.74f),
                FoliagePrimary = new Color(0.18f, 0.70f, 0.24f),
                FoliageSecondary = new Color(1.0f, 0.68f, 0.82f),
                ArchitecturePrimary = new Color(0.84f, 0.20f, 0.16f),
                ArchitectureTrim = new Color(0.98f, 0.80f, 0.26f),
                PetalParticleColor = new Color(1.0f, 0.82f, 0.90f),
                RimLightColor = new Color(1.0f, 0.96f, 0.78f)
            },
            new ChapterBiomeConfig
            {
                BiomeIndex = 1,
                DisplayName = "SAKURA RIVER CROSSING",
                AccentHex = "#DB2777",
                PropStyle = BiomePropStyle.SakuraRiver,
                SkyColor = new Color(0.62f, 0.82f, 1.0f),
                GroundLight = new Color(0.54f, 0.82f, 0.40f),
                GroundDark = new Color(0.28f, 0.60f, 0.34f),
                CliffColor = new Color(0.50f, 0.38f, 0.34f),
                PathStoneColor = new Color(0.98f, 0.93f, 0.86f),
                WaterShallow = new Color(0.28f, 0.84f, 0.96f),
                WaterDeep = new Color(0.10f, 0.48f, 0.82f),
                FoliagePrimary = new Color(1.0f, 0.60f, 0.76f),
                FoliageSecondary = new Color(1.0f, 0.78f, 0.88f),
                ArchitecturePrimary = new Color(0.76f, 0.24f, 0.32f),
                ArchitectureTrim = new Color(1.0f, 0.86f, 0.38f),
                PetalParticleColor = new Color(1.0f, 0.72f, 0.85f),
                RimLightColor = new Color(1.0f, 0.88f, 0.92f)
            },
            new ChapterBiomeConfig
            {
                BiomeIndex = 2,
                DisplayName = "GOLDEN TEMPLE CLOUDS",
                AccentHex = "#D97706",
                PropStyle = BiomePropStyle.GoldenTemple,
                SkyColor = new Color(0.54f, 0.78f, 0.98f),
                GroundLight = new Color(0.48f, 0.78f, 0.42f),
                GroundDark = new Color(0.22f, 0.52f, 0.34f),
                CliffColor = new Color(0.58f, 0.50f, 0.40f),
                PathStoneColor = new Color(0.99f, 0.94f, 0.80f),
                WaterShallow = new Color(0.16f, 0.82f, 0.76f),
                WaterDeep = new Color(0.06f, 0.46f, 0.58f),
                FoliagePrimary = new Color(0.96f, 0.68f, 0.16f),
                FoliageSecondary = new Color(0.96f, 0.42f, 0.20f),
                ArchitecturePrimary = new Color(0.96f, 0.74f, 0.16f),
                ArchitectureTrim = new Color(0.16f, 0.32f, 0.68f),
                PetalParticleColor = new Color(1.0f, 0.88f, 0.44f),
                RimLightColor = new Color(1.0f, 0.92f, 0.64f)
            },
            new ChapterBiomeConfig
            {
                BiomeIndex = 3,
                DisplayName = "JADE OBSERVATORY",
                AccentHex = "#0284C7",
                PropStyle = BiomePropStyle.JadeObservatory,
                SkyColor = new Color(0.32f, 0.68f, 0.96f),
                GroundLight = new Color(0.26f, 0.76f, 0.56f),
                GroundDark = new Color(0.10f, 0.48f, 0.42f),
                CliffColor = new Color(0.32f, 0.40f, 0.48f),
                PathStoneColor = new Color(0.90f, 0.96f, 0.98f),
                WaterShallow = new Color(0.20f, 0.88f, 0.94f),
                WaterDeep = new Color(0.06f, 0.42f, 0.74f),
                FoliagePrimary = new Color(0.12f, 0.74f, 0.58f),
                FoliageSecondary = new Color(0.40f, 0.88f, 0.98f),
                ArchitecturePrimary = new Color(0.12f, 0.44f, 0.78f),
                ArchitectureTrim = new Color(0.98f, 0.84f, 0.34f),
                PetalParticleColor = new Color(0.70f, 0.96f, 1.0f),
                RimLightColor = new Color(0.78f, 0.94f, 1.0f)
            },
            new ChapterBiomeConfig
            {
                BiomeIndex = 4,
                DisplayName = "IMPERIAL CLOUD CITADEL",
                AccentHex = "#7C3AED",
                PropStyle = BiomePropStyle.ImperialCitadel,
                SkyColor = new Color(0.46f, 0.54f, 0.94f),
                GroundLight = new Color(0.48f, 0.68f, 0.92f),
                GroundDark = new Color(0.28f, 0.40f, 0.74f),
                CliffColor = new Color(0.36f, 0.34f, 0.52f),
                PathStoneColor = new Color(0.96f, 0.94f, 1.0f),
                WaterShallow = new Color(0.56f, 0.68f, 1.0f),
                WaterDeep = new Color(0.24f, 0.28f, 0.70f),
                FoliagePrimary = new Color(0.68f, 0.46f, 0.98f),
                FoliageSecondary = new Color(0.98f, 0.64f, 0.90f),
                ArchitecturePrimary = new Color(0.44f, 0.22f, 0.78f),
                ArchitectureTrim = new Color(1.0f, 0.84f, 0.30f),
                PetalParticleColor = new Color(0.92f, 0.82f, 1.0f),
                RimLightColor = new Color(0.96f, 0.88f, 1.0f)
            },
            new ChapterBiomeConfig
            {
                BiomeIndex = 5,
                DisplayName = "EMPEROR CROWN PEAK",
                AccentHex = "#2563EB",
                PropStyle = BiomePropStyle.EmperorPeak,
                SkyColor = new Color(0.36f, 0.64f, 0.98f),
                GroundLight = new Color(0.44f, 0.78f, 0.52f),
                GroundDark = new Color(0.18f, 0.46f, 0.42f),
                CliffColor = new Color(0.40f, 0.44f, 0.54f),
                PathStoneColor = new Color(1.0f, 0.96f, 0.84f),
                WaterShallow = new Color(0.24f, 0.86f, 0.98f),
                WaterDeep = new Color(0.08f, 0.34f, 0.76f),
                FoliagePrimary = new Color(0.98f, 0.78f, 0.22f),
                FoliageSecondary = new Color(0.22f, 0.62f, 0.98f),
                ArchitecturePrimary = new Color(0.14f, 0.32f, 0.76f),
                ArchitectureTrim = new Color(1.0f, 0.86f, 0.28f),
                PetalParticleColor = new Color(1.0f, 0.92f, 0.56f),
                RimLightColor = new Color(1.0f, 0.94f, 0.70f)
            }
        };

        public static int BiomeCount => Biomes.Length;

        public static ChapterBiomeConfig GetBiomeForChapterIndex(int chapterIndex)
        {
            int idx = Math.Abs(chapterIndex) % Biomes.Length;
            return Biomes[idx];
        }

        public static ChapterBiomeConfig GetBiomeForStage(int stageNumber, int stagesPerChapter = 5)
        {
            int clamped = Math.Clamp(stageNumber, 1, 1050);
            int chap = (clamped - 1) / Math.Max(1, stagesPerChapter);
            return GetBiomeForChapterIndex(chap);
        }

        public static string GetChapterBannerTitle(int chapterIndex)
        {
            var b = GetBiomeForChapterIndex(chapterIndex);
            return chapterIndex < Biomes.Length ? $"{b.DisplayName}!" : $"CH {chapterIndex + 1} · {b.DisplayName}!";
        }
    }
}
