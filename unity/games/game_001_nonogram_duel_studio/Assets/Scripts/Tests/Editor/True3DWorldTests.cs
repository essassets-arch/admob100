using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Emperor.NonogramDuel.Tests
{
    public class True3DWorldTests
    {
        [Test]
        public void ChapterBiomeCatalog_CoversAll1050StagesWithValidPalettes()
        {
            var seenNames = new HashSet<string>();
            for (int lv = 1; lv <= 1050; lv += 5)
            {
                var biome = ChapterBiomeCatalog.GetBiomeForStage(lv);
                Assert.IsFalse(string.IsNullOrEmpty(biome.DisplayName), $"Missing DisplayName for level {lv}");
                Assert.IsFalse(string.IsNullOrEmpty(biome.AccentHex), $"Missing AccentHex for level {lv}");
                Assert.Greater(biome.SkyColor.a, 0.9f);
                seenNames.Add(biome.DisplayName);
            }
            Assert.AreEqual(6, seenNames.Count, "Expected 6 distinct 3D world biomes cycling across all 1,050 levels.");
            Assert.AreEqual("KYOTO BAMBOO VILLAGE!", ChapterBiomeCatalog.GetChapterBannerTitle(0));
            Assert.AreEqual("SAKURA RIVER CROSSING!", ChapterBiomeCatalog.GetChapterBannerTitle(1));
            Assert.IsTrue(ChapterBiomeCatalog.GetChapterBannerTitle(12).StartsWith("CH 13 · "));
        }

        [Test]
        public void VolumetricHeroBuilder3D_BuildsAll20InkMastersWithTrue3DVolumeAndCleanDispose()
        {
            var roster = new CharacterRosterManager();
            Assert.AreEqual(20, roster.Roster.Count);

            var archetypesSeen = new HashSet<HeroArchetype3D>();
            var parentGo = new GameObject("TestVolumetricParent");
            try
            {
                foreach (var ch in roster.Roster)
                {
                    var arch = VolumetricHeroBuilder3D.ResolveArchetype(ch.id);
                    archetypesSeen.Add(arch);

                    var rig = VolumetricHeroBuilder3D.BuildHero(ch, parentGo.transform, layer: 0, isLocked: false);
                    Assert.IsNotNull(rig.Root, $"Root null for {ch.id}");
                    Assert.IsNotNull(rig.BodyPivot, $"BodyPivot null for {ch.id}");
                    Assert.IsNotNull(rig.HeadPivot, $"HeadPivot null for {ch.id}");
                    Assert.IsNotNull(rig.LeftArmPivot, $"LeftArmPivot null for {ch.id}");
                    Assert.IsNotNull(rig.RightArmPivot, $"RightArmPivot null for {ch.id}");
                    Assert.IsNotNull(rig.TailOrCapePivot, $"TailOrCapePivot null for {ch.id}");

                    var renderers = rig.Root.GetComponentsInChildren<MeshRenderer>(true);
                    Assert.GreaterOrEqual(renderers.Length, 15, $"Expected rich volumetric 3D parts for {ch.id}");

                    // Confirm zero Physics 3D colliders (WebGL stripEngineCode safety)
                    var allComps = rig.Root.GetComponentsInChildren<Component>(true);
                    foreach (var comp in allComps)
                    {
                        Assert.IsFalse(comp.GetType().Name.Contains("Collider"), $"Hero {ch.id} must not attach 3D Colliders ({comp.GetType().Name}).");
                    }

                    // Exercise animation curves (Idle, Jump, Victory, Map-Hop) without throwing
                    VolumetricHeroBuilder3D.AnimateRig(rig, 1.25f, jumpEnergy: 0.5f, victoryDance: false, mapHop: false);
                    VolumetricHeroBuilder3D.AnimateRig(rig, 2.50f, jumpEnergy: 0f, victoryDance: true, mapHop: false);
                    VolumetricHeroBuilder3D.AnimateRig(rig, 3.75f, jumpEnergy: 0f, victoryDance: false, mapHop: true);

                    rig.DisposeResources();
                    Object.DestroyImmediate(rig.Root);
                }

                Assert.GreaterOrEqual(archetypesSeen.Count, 18, "Expected at least 18 distinct 3D hero archetypes across the 20 Ink Masters.");
            }
            finally
            {
                Object.DestroyImmediate(parentGo);
            }
        }

        [Test]
        public void HeroModel3DLoader_SmartStreamingPolicyMatchesApprovedPlan()
        {
            // Starter trio (#1-#3) bundled in StreamingAssets; #4-#20 smart-streamed on demand
            Assert.IsTrue(HeroModel3DLoader.IsStarterBundledHero("char_01_kitsune_hiro"));
            Assert.IsTrue(HeroModel3DLoader.IsStarterBundledHero("char_02_mochi_tanuki"));
            Assert.IsTrue(HeroModel3DLoader.IsStarterBundledHero("char_03_sora_crane"));
            Assert.IsFalse(HeroModel3DLoader.IsStarterBundledHero("char_04_bento_shiba"));
            Assert.IsFalse(HeroModel3DLoader.IsStarterBundledHero("char_20_grandmaster_sumi"));

            Assert.AreEqual(
                "/models/characters/char_10_panda_bao.glb",
                HeroModel3DLoader.GetStreamingModelUrl("", "char_10_panda_bao"));
            Assert.AreEqual(
                "https://cdn.inkclash.app/models/characters/char_18_emperor_ryu.glb",
                HeroModel3DLoader.GetStreamingModelUrl("https://cdn.inkclash.app/", "char_18_emperor_ryu"));

            string cachePath = HeroModel3DLoader.GetLocalCachePath("char_18_emperor_ryu");
            Assert.IsTrue(cachePath.EndsWith("char_18_emperor_ryu.glb"));
        }

        [Test]
        public void ProceduralMeshKit_ProvidesValidColliderFree3DPrimitives()
        {
            Assert.Greater(ProceduralMeshKit.Sphere.vertexCount, 100);
            Assert.Greater(ProceduralMeshKit.Capsule.vertexCount, 100);
            Assert.Greater(ProceduralMeshKit.Cylinder.vertexCount, 30);
            Assert.Greater(ProceduralMeshKit.Cube.vertexCount, 20);
            Assert.GreaterOrEqual(ProceduralMeshKit.Cone.vertexCount, 16);
        }
    }
}
