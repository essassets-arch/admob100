using System;
using System.Collections.Generic;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    public enum HeroArchetype3D
    {
        KitsuneFox,
        TanukiBear,
        OrigamiCrane,
        ShibaPup,
        RiverKappa,
        LuckyCat,
        GoldenKoi,
        SakuraMaiden,
        DarumaChampion,
        ZenPanda,
        TwilightOwl,
        NinjaFrog,
        ThunderTengu,
        ShogunKnight,
        MoonRabbit,
        ImperialDragon,
        WaveSpirit,
        GrandmasterInkstone
    }

    public sealed class VolumetricHeroRig
    {
        public GameObject Root;
        public Transform BodyPivot;
        public Transform HeadPivot;
        public Transform LeftArmPivot;
        public Transform RightArmPivot;
        public Transform TailOrCapePivot;
        public Transform PropPivot;
        public HeroArchetype3D Archetype;
        public readonly List<Material> OwnedMaterials = new List<Material>();
        public readonly List<Mesh> OwnedMeshes = new List<Mesh>();

        public void DisposeResources()
        {
            for (int i = 0; i < OwnedMaterials.Count; i++)
            {
                if (OwnedMaterials[i] != null)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(OwnedMaterials[i]);
                    else UnityEngine.Object.DestroyImmediate(OwnedMaterials[i]);
                }
            }
            for (int i = 0; i < OwnedMeshes.Count; i++)
            {
                if (OwnedMeshes[i] != null)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(OwnedMeshes[i]);
                    else UnityEngine.Object.DestroyImmediate(OwnedMeshes[i]);
                }
            }
            OwnedMaterials.Clear();
            OwnedMeshes.Clear();
        }
    }

    /// <summary>
    /// True 360-Degree Volumetric Articulated 3D Hero Figurine Builder (All 20 Ink Masters).
    /// Constructs genuine sculpted front, side, and back 3D anatomy (head, species ears/horns/beaks,
    /// glossy eyes + catchlights, snout/muzzle, kimono/armor torso, swinging articulated arms + brush/staff,
    /// curved 3D tail/cape/obi knot on the back, and Hinoki wood collectible base) — giving true 360° depth
    /// and skeletal-like Idle, Wave, Jump-Flip, Map-Hop, and Victory Dance motion today while remaining
    /// 100% drop-in replaceable by Tripo3D/Meshy rigged .glb models via HeroModel3DLoader!
    /// </summary>
    public static class VolumetricHeroBuilder3D
    {
        private static Mesh _sphereMesh;
        private static Mesh _capsuleMesh;
        private static Mesh _cylinderMesh;
        private static Mesh _cubeMesh;
        private static Mesh _coneMesh;

        public static HeroArchetype3D ResolveArchetype(string characterId)
        {
            switch (characterId)
            {
                case "char_01_kitsune_hiro":
                case "char_14_kintsugi_fox": return HeroArchetype3D.KitsuneFox;
                case "char_02_mochi_tanuki": return HeroArchetype3D.TanukiBear;
                case "char_03_sora_crane": return HeroArchetype3D.OrigamiCrane;
                case "char_04_bento_shiba": return HeroArchetype3D.ShibaPup;
                case "char_05_pebble_kappa": return HeroArchetype3D.RiverKappa;
                case "char_06_nori_cat": return HeroArchetype3D.LuckyCat;
                case "char_07_koi_ren":
                case "char_17_obsidian_kuro": return HeroArchetype3D.GoldenKoi;
                case "char_08_sakura_yuki": return HeroArchetype3D.SakuraMaiden;
                case "char_09_daruma_ken": return HeroArchetype3D.DarumaChampion;
                case "char_10_panda_bao": return HeroArchetype3D.ZenPanda;
                case "char_11_lantern_owl": return HeroArchetype3D.TwilightOwl;
                case "char_12_frog_kero": return HeroArchetype3D.NinjaFrog;
                case "char_13_tengu_raijin": return HeroArchetype3D.ThunderTengu;
                case "char_15_shogun_beetle": return HeroArchetype3D.ShogunKnight;
                case "char_16_moon_usagi": return HeroArchetype3D.MoonRabbit;
                case "char_18_emperor_ryu": return HeroArchetype3D.ImperialDragon;
                case "char_19_wave_spirit": return HeroArchetype3D.WaveSpirit;
                case "char_20_grandmaster_sumi": return HeroArchetype3D.GrandmasterInkstone;
                default: return HeroArchetype3D.KitsuneFox;
            }
        }

        public static VolumetricHeroRig BuildHero(InkMasterCharacter ch, Transform parent, int layer = 0, bool isLocked = false)
        {
            EnsurePrimitives();
            string id = ch != null ? ch.id : "char_01_kitsune_hiro";
            var archetype = ResolveArchetype(id);

            Color primary = ParseHex(ch?.inkColorHex, new Color(0.15f, 0.39f, 0.92f));
            Color accent = ParseHex(ch?.accentHex, new Color(0.98f, 0.52f, 0.14f));
            if (isLocked)
            {
                primary = Color.Lerp(primary, new Color(0.45f, 0.50f, 0.60f), 0.45f);
                accent = Color.Lerp(accent, new Color(0.55f, 0.60f, 0.68f), 0.42f);
            }

            var rig = new VolumetricHeroRig { Archetype = archetype };
            var root = new GameObject($"VolumetricHero3D_{id}");
            root.layer = layer;
            if (parent != null) root.transform.SetParent(parent, false);
            rig.Root = root;

            Shader shader = ResolveStudioShader();
            Material MakeMat(Color col, Color rim, float gloss = 0.48f)
            {
                var m = new Material(shader);
                m.color = col;
                if (m.HasProperty("_Color")) m.SetColor("_Color", col);
                if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", rim);
                if (m.HasProperty("_Gloss")) m.SetFloat("_Gloss", gloss);
                rig.OwnedMaterials.Add(m);
                return m;
            }

            // Shared designer-toy palette materials
            Material woodMat = MakeMat(new Color(0.76f, 0.56f, 0.38f), new Color(1f, 0.90f, 0.74f), 0.35f);
            Material woodDarkMat = MakeMat(new Color(0.46f, 0.30f, 0.18f), new Color(0.92f, 0.78f, 0.56f), 0.28f);
            Material goldMat = MakeMat(new Color(0.98f, 0.78f, 0.22f), new Color(1f, 0.96f, 0.72f), 0.85f);
            Material robeMat = MakeMat(primary, Color.Lerp(accent, Color.white, 0.45f), 0.42f);
            Material trimMat = MakeMat(accent, Color.white, 0.62f);
            Material creamMat = MakeMat(new Color(0.98f, 0.95f, 0.89f), Color.white, 0.44f);
            Material eyeDarkMat = MakeMat(new Color(0.08f, 0.06f, 0.08f), new Color(0.55f, 0.68f, 0.95f), 0.92f);
            Material eyeShineMat = MakeMat(Color.white, Color.white, 0.98f);
            Material cheekMat = MakeMat(new Color(0.98f, 0.58f, 0.56f), Color.white, 0.30f);

            // Resolve distinct fur/skin/porcelain color per character
            Color furCol = ResolveFurColor(id, archetype, primary, accent);
            if (isLocked) furCol = Color.Lerp(furCol, new Color(0.56f, 0.60f, 0.68f), 0.38f);
            Material furMat = MakeMat(furCol, Color.Lerp(accent, Color.white, 0.55f), 0.50f);
            Material earInnerMat = MakeMat(Color.Lerp(furCol, new Color(1f, 0.78f, 0.76f), 0.55f), Color.white, 0.25f);

            // 1. Sculpted Round Hinoki Wood Collectible Figurine Pedestal Base
            AddPart(root.transform, "WoodBaseBottom", _cylinderMesh, woodDarkMat, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.68f, 0.06f, 0.68f), layer);
            AddPart(root.transform, "WoodBaseTop", _cylinderMesh, woodMat, new Vector3(0f, 0.13f, 0f), Vector3.zero, new Vector3(0.60f, 0.05f, 0.60f), layer);
            AddPart(root.transform, "WoodBaseGoldRing", _cylinderMesh, goldMat, new Vector3(0f, 0.165f, 0f), Vector3.zero, new Vector3(0.62f, 0.014f, 0.62f), layer);

            // 2. Articulated Body Pivot (seated snugly on top of the Hinoki wood base!)
            var bodyPivot = new GameObject("BodyPivot").transform;
            bodyPivot.SetParent(root.transform, false);
            bodyPivot.localPosition = new Vector3(0f, 0.165f, 0f);
            rig.BodyPivot = bodyPivot;

            // Grounded Boots seated flush on top of the Hinoki pedestal
            AddPart(bodyPivot, "LeftFoot", _sphereMesh, woodDarkMat, new Vector3(-0.13f, 0.055f, 0.04f), Vector3.zero, new Vector3(0.17f, 0.11f, 0.23f), layer);
            AddPart(bodyPivot, "RightFoot", _sphereMesh, woodDarkMat, new Vector3(0.13f, 0.055f, 0.04f), Vector3.zero, new Vector3(0.17f, 0.11f, 0.23f), layer);

            // Sculpted Kimono / Armor Torso + Clean Skirt Flare + Seam-Free Wide Obi Waist Sash!
            bool isRoundBody = archetype == HeroArchetype3D.DarumaChampion || archetype == HeroArchetype3D.TanukiBear || archetype == HeroArchetype3D.ZenPanda;
            Vector3 torsoScale = isRoundBody ? new Vector3(0.58f, 0.50f, 0.52f) : new Vector3(0.48f, 0.46f, 0.42f);
            AddPart(bodyPivot, "TorsoSkirt", _cylinderMesh, robeMat, new Vector3(0f, 0.19f, 0f), Vector3.zero, new Vector3(torsoScale.x * 0.94f, 0.13f, torsoScale.z * 0.94f), layer);
            AddPart(bodyPivot, "TorsoKimono", _sphereMesh, robeMat, new Vector3(0f, 0.39f, 0f), Vector3.zero, torsoScale, layer);

            // Sleek Flush Kimono Collar V-Lapels (hugging chest cleanly, zero sticking out!)
            AddPart(bodyPivot, "CollarLeft", _sphereMesh, creamMat, new Vector3(-0.07f, 0.51f, 0.155f), new Vector3(14f, 0f, -24f), new Vector3(0.12f, 0.18f, 0.07f), layer);
            AddPart(bodyPivot, "CollarRight", _sphereMesh, trimMat, new Vector3(0.07f, 0.51f, 0.165f), new Vector3(14f, 0f, 24f), new Vector3(0.12f, 0.18f, 0.07f), layer);

            // 360° Obi Waist Sash (proudly wider than robe -> ZERO Z-fighting!) + Sculpted Back Obi Bow Knot!
            AddPart(bodyPivot, "ObiSash", _cylinderMesh, trimMat, new Vector3(0f, 0.26f, 0f), Vector3.zero, new Vector3(torsoScale.x * 1.03f, 0.068f, torsoScale.z * 1.04f), layer);
            AddPart(bodyPivot, "ObiGoldTrim", _cylinderMesh, goldMat, new Vector3(0f, 0.26f, 0f), Vector3.zero, new Vector3(torsoScale.x * 1.055f, 0.018f, torsoScale.z * 1.065f), layer);
            AddPart(bodyPivot, "BackObiKnotCenter", _sphereMesh, goldMat, new Vector3(0f, 0.27f, -torsoScale.z * 0.54f), Vector3.zero, new Vector3(0.14f, 0.13f, 0.12f), layer);
            AddPart(bodyPivot, "BackObiWingL", _sphereMesh, trimMat, new Vector3(-0.13f, 0.28f, -torsoScale.z * 0.56f), new Vector3(0f, 18f, 16f), new Vector3(0.18f, 0.12f, 0.08f), layer);
            AddPart(bodyPivot, "BackObiWingR", _sphereMesh, trimMat, new Vector3(0.13f, 0.28f, -torsoScale.z * 0.56f), new Vector3(0f, -18f, -16f), new Vector3(0.18f, 0.12f, 0.08f), layer);

            // 3. Seamless Articulated Shoulders + Snug Sleeves + Paws + Signature 3D Ink Brush!
            var leftArm = new GameObject("LeftArmPivot").transform;
            leftArm.SetParent(bodyPivot, false);
            leftArm.localPosition = new Vector3(-torsoScale.x * 0.44f, 0.47f, 0.01f);
            rig.LeftArmPivot = leftArm;
            AddPart(leftArm, "ShoulderL", _sphereMesh, robeMat, Vector3.zero, Vector3.zero, new Vector3(0.17f, 0.17f, 0.17f), layer);
            AddPart(leftArm, "SleeveL", _capsuleMesh, robeMat, new Vector3(-0.06f, -0.09f, 0.03f), new Vector3(-12f, 0f, 24f), new Vector3(0.135f, 0.095f, 0.135f), layer);
            AddPart(leftArm, "PawL", _sphereMesh, furMat, new Vector3(-0.11f, -0.18f, 0.07f), Vector3.zero, new Vector3(0.12f, 0.11f, 0.12f), layer);

            var rightArm = new GameObject("RightArmPivot").transform;
            rightArm.SetParent(bodyPivot, false);
            rightArm.localPosition = new Vector3(torsoScale.x * 0.44f, 0.47f, 0.01f);
            rig.RightArmPivot = rightArm;
            AddPart(rightArm, "ShoulderR", _sphereMesh, robeMat, Vector3.zero, Vector3.zero, new Vector3(0.17f, 0.17f, 0.17f), layer);
            AddPart(rightArm, "SleeveR", _capsuleMesh, robeMat, new Vector3(0.06f, -0.06f, 0.06f), new Vector3(-34f, 0f, -24f), new Vector3(0.135f, 0.095f, 0.135f), layer);
            AddPart(rightArm, "PawR", _sphereMesh, furMat, new Vector3(0.11f, -0.11f, 0.14f), Vector3.zero, new Vector3(0.12f, 0.11f, 0.12f), layer);

            // Signature 3D Calligraphy Ink Brush seated cleanly inside right paw!
            var propPivot = new GameObject("SignatureBrushProp").transform;
            propPivot.SetParent(rightArm, false);
            propPivot.localPosition = new Vector3(0.12f, -0.08f, 0.17f);
            propPivot.localRotation = Quaternion.Euler(14f, 0f, -18f);
            rig.PropPivot = propPivot;
            AddPart(propPivot, "BrushHandle", _cylinderMesh, woodDarkMat, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(0.042f, 0.26f, 0.042f), layer);
            AddPart(propPivot, "BrushFerrule", _cylinderMesh, goldMat, new Vector3(0f, 0.32f, 0f), Vector3.zero, new Vector3(0.060f, 0.042f, 0.060f), layer);
            AddPart(propPivot, "BrushTip", _coneMesh, robeMat, new Vector3(0f, 0.44f, 0f), Vector3.zero, new Vector3(0.092f, 0.15f, 0.092f), layer);

            // 4. Sculpted 360° Tail / Shell / Cape / Thunder-Drums on the BACK!
            var tailPivot = new GameObject("TailOrBackPivot").transform;
            tailPivot.SetParent(bodyPivot, false);
            tailPivot.localPosition = new Vector3(0f, 0.24f, -torsoScale.z * 0.46f);
            rig.TailOrCapePivot = tailPivot;
            BuildBackAttachment(tailPivot, archetype, furMat, creamMat, trimMat, goldMat, robeMat, layer);

            // 5. Snug Neck Collar + Articulated Head Pivot seated seamlessly onto kimono (zero chin gap!)
            AddPart(bodyPivot, "NeckBridge", _cylinderMesh, furMat, new Vector3(0f, 0.60f, 0.01f), Vector3.zero, new Vector3(0.24f, 0.12f, 0.22f), layer);

            var headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(bodyPivot, false);
            headPivot.localPosition = new Vector3(0f, 0.65f, 0.02f);
            rig.HeadPivot = headPivot;

            // Main sculpted head cranium + plush cheek puff
            AddPart(headPivot, "HeadBase", _sphereMesh, furMat, new Vector3(0f, 0.20f, 0f), Vector3.zero, new Vector3(0.66f, 0.58f, 0.58f), layer);
            AddPart(headPivot, "LowerCheeks", _sphereMesh, creamMat, new Vector3(0f, 0.10f, 0.10f), Vector3.zero, new Vector3(0.56f, 0.32f, 0.44f), layer);

            // Glossy expressive 3D eyes + dual catchlights + rosy cheeks (facing +Z, camera looks from +Z -> origin!)
            BuildFaceFeatures(headPivot, archetype, furMat, creamMat, trimMat, goldMat, eyeDarkMat, eyeShineMat, cheekMat, layer);

            // Distinct Species Crown / Ears / Horns / Beak / Hat / Halo
            BuildHeadSpeciesFeatures(headPivot, archetype, id, furMat, earInnerMat, creamMat, robeMat, trimMat, goldMat, woodMat, layer);

            // Rarity floating gold/crystal crest for Epic & Legendary masters
            if (ch != null && (ch.rarity == "epic" || ch.rarity == "legendary"))
            {
                AddPart(headPivot, "RarityHaloCrown", _cylinderMesh, goldMat, new Vector3(0f, 0.56f, 0f), new Vector3(8f, 0f, 0f), new Vector3(0.32f, 0.03f, 0.32f), layer);
            }

            return rig;
        }

        /// <summary>
        /// Drives smooth alive 3D animation (Idle breathing, Wave, Jump-Spin Flip, Victory Dance, Map-Hop)
        /// on any procedural VolumetricHeroRig at 60 FPS with zero Animator Controller bloat!
        /// </summary>
        public static void AnimateRig(VolumetricHeroRig rig, float timeSec, float jumpEnergy = 0f, bool victoryDance = false, bool mapHop = false)
        {
            if (rig == null || rig.BodyPivot == null) return;

            float breath = Mathf.Sin(timeSec * 2.8f);
            float sway = Mathf.Sin(timeSec * 1.6f);

            float hopY = 0f;
            if (victoryDance)
            {
                hopY = Mathf.Abs(Mathf.Sin(timeSec * 5.2f)) * 0.24f;
            }
            else if (mapHop)
            {
                hopY = Mathf.Abs(Mathf.Sin(timeSec * 4.0f)) * 0.14f;
            }
            else if (jumpEnergy > 0.001f)
            {
                hopY = jumpEnergy * 0.20f;
            }

            rig.BodyPivot.localPosition = new Vector3(0f, 0.165f + hopY + breath * 0.012f, 0f);
            float stretch = 1f + breath * 0.018f + jumpEnergy * 0.08f;
            float squash = 1f / Mathf.Sqrt(stretch);
            rig.BodyPivot.localScale = new Vector3(squash, stretch, squash);
            rig.BodyPivot.localRotation = Quaternion.Euler(0f, victoryDance ? Mathf.Sin(timeSec * 5.2f) * 18f : sway * 4f, victoryDance ? Mathf.Sin(timeSec * 5.2f) * 6f : sway * 1.8f);

            if (rig.HeadPivot != null)
            {
                float headNod = Mathf.Sin(timeSec * 2.8f - 0.5f) * 4.5f;
                float headTilt = Mathf.Sin(timeSec * 1.4f) * 5.0f;
                rig.HeadPivot.localRotation = Quaternion.Euler(headNod - jumpEnergy * 12f, sway * 7f, headTilt);
            }

            if (rig.LeftArmPivot != null)
            {
                float armWave = victoryDance ? -65f + Mathf.Sin(timeSec * 9f) * 28f : Mathf.Sin(timeSec * 2.6f) * 10f - jumpEnergy * 48f;
                rig.LeftArmPivot.localRotation = Quaternion.Euler(armWave, 0f, victoryDance ? 30f : 0f);
            }

            if (rig.RightArmPivot != null)
            {
                float brushWave = victoryDance
                    ? -72f + Mathf.Cos(timeSec * 9f) * 26f
                    : Mathf.Sin(timeSec * 3.1f + 0.8f) * 14f - jumpEnergy * 55f;
                rig.RightArmPivot.localRotation = Quaternion.Euler(brushWave, 0f, 0f);
            }

            if (rig.TailOrCapePivot != null)
            {
                float wag = Mathf.Sin(timeSec * (victoryDance ? 9.5f : 3.6f)) * (victoryDance ? 24f : 12f);
                rig.TailOrCapePivot.localRotation = Quaternion.Euler(0f, wag, wag * 0.25f);
            }
        }

        private static void BuildFaceFeatures(
            Transform head, HeroArchetype3D arch,
            Material furMat, Material creamMat, Material trimMat, Material goldMat,
            Material eyeDarkMat, Material eyeShineMat, Material cheekMat, int layer)
        {
            // Expressive 3D protruding eyes facing +Z
            AddPart(head, "EyeWhiteL", _sphereMesh, eyeShineMat, new Vector3(-0.145f, 0.22f, 0.255f), Vector3.zero, new Vector3(0.14f, 0.15f, 0.08f), layer);
            AddPart(head, "EyeWhiteR", _sphereMesh, eyeShineMat, new Vector3(0.145f, 0.22f, 0.255f), Vector3.zero, new Vector3(0.14f, 0.15f, 0.08f), layer);
            AddPart(head, "PupilL", _sphereMesh, eyeDarkMat, new Vector3(-0.140f, 0.22f, 0.285f), Vector3.zero, new Vector3(0.095f, 0.105f, 0.055f), layer);
            AddPart(head, "PupilR", _sphereMesh, eyeDarkMat, new Vector3(0.140f, 0.22f, 0.285f), Vector3.zero, new Vector3(0.095f, 0.105f, 0.055f), layer);
            AddPart(head, "CatchlightL", _sphereMesh, eyeShineMat, new Vector3(-0.118f, 0.245f, 0.308f), Vector3.zero, new Vector3(0.035f, 0.035f, 0.025f), layer);
            AddPart(head, "CatchlightR", _sphereMesh, eyeShineMat, new Vector3(0.162f, 0.245f, 0.308f), Vector3.zero, new Vector3(0.035f, 0.035f, 0.025f), layer);

            // Soft sculpted eyebrow accents tucked snugly on forehead
            AddPart(head, "BrowL", _sphereMesh, creamMat, new Vector3(-0.145f, 0.335f, 0.240f), new Vector3(0f, 0f, 12f), new Vector3(0.105f, 0.036f, 0.035f), layer);
            AddPart(head, "BrowR", _sphereMesh, creamMat, new Vector3(0.145f, 0.335f, 0.240f), new Vector3(0f, 0f, -12f), new Vector3(0.105f, 0.036f, 0.035f), layer);

            // Rosy ceramic cheeks
            AddPart(head, "CheekL", _sphereMesh, cheekMat, new Vector3(-0.22f, 0.12f, 0.21f), Vector3.zero, new Vector3(0.09f, 0.055f, 0.05f), layer);
            AddPart(head, "CheekR", _sphereMesh, cheekMat, new Vector3(0.22f, 0.12f, 0.21f), Vector3.zero, new Vector3(0.09f, 0.055f, 0.05f), layer);

            // Species snout / beak / nose + cheerful smile accent
            if (arch == HeroArchetype3D.OrigamiCrane || arch == HeroArchetype3D.RiverKappa || arch == HeroArchetype3D.TwilightOwl)
            {
                AddPart(head, "Beak", _coneMesh, goldMat, new Vector3(0f, 0.13f, 0.33f), new Vector3(95f, 0f, 0f), new Vector3(0.16f, 0.18f, 0.13f), layer);
            }
            else if (arch == HeroArchetype3D.ThunderTengu)
            {
                AddPart(head, "TenguNose", _capsuleMesh, trimMat, new Vector3(0f, 0.16f, 0.35f), new Vector3(88f, 0f, 0f), new Vector3(0.08f, 0.15f, 0.08f), layer);
            }
            else
            {
                AddPart(head, "Snout", _sphereMesh, creamMat, new Vector3(0f, 0.115f, 0.275f), Vector3.zero, new Vector3(0.22f, 0.14f, 0.16f), layer);
                AddPart(head, "NoseTip", _sphereMesh, eyeDarkMat, new Vector3(0f, 0.158f, 0.350f), Vector3.zero, new Vector3(0.072f, 0.052f, 0.052f), layer);
                AddPart(head, "SmileAccent", _sphereMesh, cheekMat, new Vector3(0f, 0.078f, 0.328f), Vector3.zero, new Vector3(0.075f, 0.032f, 0.035f), layer);
            }
        }

        private static void BuildHeadSpeciesFeatures(
            Transform head, HeroArchetype3D arch, string id,
            Material furMat, Material earInnerMat, Material creamMat, Material robeMat, Material trimMat, Material goldMat, Material woodMat, int layer)
        {
            switch (arch)
            {
                case HeroArchetype3D.KitsuneFox:
                case HeroArchetype3D.ShibaPup:
                case HeroArchetype3D.LuckyCat:
                    float earH = arch == HeroArchetype3D.KitsuneFox ? 0.34f : 0.24f;
                    AddPart(head, "EarL", _coneMesh, furMat, new Vector3(-0.22f, 0.50f, -0.02f), new Vector3(4f, 0f, 18f), new Vector3(0.22f, earH, 0.16f), layer);
                    AddPart(head, "EarR", _coneMesh, furMat, new Vector3(0.22f, 0.50f, -0.02f), new Vector3(4f, 0f, -18f), new Vector3(0.22f, earH, 0.16f), layer);
                    AddPart(head, "EarInL", _coneMesh, earInnerMat, new Vector3(-0.21f, 0.48f, 0.04f), new Vector3(4f, 0f, 18f), new Vector3(0.12f, earH * 0.65f, 0.08f), layer);
                    AddPart(head, "EarInR", _coneMesh, earInnerMat, new Vector3(0.21f, 0.48f, 0.04f), new Vector3(4f, 0f, -18f), new Vector3(0.12f, earH * 0.65f, 0.08f), layer);
                    if (arch == HeroArchetype3D.ShibaPup)
                        AddPart(head, "ArtisanHeadband", _cylinderMesh, robeMat, new Vector3(0f, 0.34f, 0f), Vector3.zero, new Vector3(0.64f, 0.06f, 0.58f), layer);
                    if (arch == HeroArchetype3D.LuckyCat)
                        AddPart(head, "GoldenNeckBell", _sphereMesh, goldMat, new Vector3(0f, -0.08f, 0.26f), Vector3.zero, new Vector3(0.12f, 0.12f, 0.12f), layer);
                    break;

                case HeroArchetype3D.TanukiBear:
                case HeroArchetype3D.ZenPanda:
                    AddPart(head, "RoundEarL", _sphereMesh, arch == HeroArchetype3D.ZenPanda ? robeMat : furMat, new Vector3(-0.24f, 0.45f, -0.02f), Vector3.zero, new Vector3(0.20f, 0.20f, 0.14f), layer);
                    AddPart(head, "RoundEarR", _sphereMesh, arch == HeroArchetype3D.ZenPanda ? robeMat : furMat, new Vector3(0.24f, 0.45f, -0.02f), Vector3.zero, new Vector3(0.20f, 0.20f, 0.14f), layer);
                    if (arch == HeroArchetype3D.TanukiBear)
                    {
                        AddPart(head, "TeaPotHat", _cylinderMesh, woodMat, new Vector3(0f, 0.52f, 0f), Vector3.zero, new Vector3(0.26f, 0.10f, 0.26f), layer);
                        AddPart(head, "MatchaScarf", _cylinderMesh, trimMat, new Vector3(0f, -0.05f, 0.02f), Vector3.zero, new Vector3(0.54f, 0.08f, 0.48f), layer);
                    }
                    break;

                case HeroArchetype3D.MoonRabbit:
                    AddPart(head, "BunnyEarL", _capsuleMesh, furMat, new Vector3(-0.15f, 0.64f, -0.02f), new Vector3(-6f, 0f, 10f), new Vector3(0.14f, 0.36f, 0.10f), layer);
                    AddPart(head, "BunnyEarR", _capsuleMesh, furMat, new Vector3(0.15f, 0.64f, -0.02f), new Vector3(-6f, 0f, -10f), new Vector3(0.14f, 0.36f, 0.10f), layer);
                    AddPart(head, "MoonCrest", _sphereMesh, goldMat, new Vector3(0f, 0.44f, 0.22f), Vector3.zero, new Vector3(0.11f, 0.11f, 0.06f), layer);
                    break;

                case HeroArchetype3D.ShogunKnight:
                case HeroArchetype3D.ImperialDragon:
                case HeroArchetype3D.GrandmasterInkstone:
                    AddPart(head, "HelmetDome", _sphereMesh, robeMat, new Vector3(0f, 0.34f, -0.02f), Vector3.zero, new Vector3(0.72f, 0.42f, 0.66f), layer);
                    AddPart(head, "HornL", _coneMesh, goldMat, new Vector3(-0.22f, 0.56f, 0.16f), new Vector3(14f, 0f, 32f), new Vector3(0.10f, 0.32f, 0.10f), layer);
                    AddPart(head, "HornR", _coneMesh, goldMat, new Vector3(0.22f, 0.56f, 0.16f), new Vector3(14f, 0f, -32f), new Vector3(0.10f, 0.32f, 0.10f), layer);
                    AddPart(head, "CrestGem", _sphereMesh, trimMat, new Vector3(0f, 0.46f, 0.30f), Vector3.zero, new Vector3(0.14f, 0.14f, 0.09f), layer);
                    break;

                case HeroArchetype3D.OrigamiCrane:
                case HeroArchetype3D.TwilightOwl:
                    AddPart(head, "CrestPlume", _coneMesh, robeMat, new Vector3(0f, 0.52f, -0.04f), new Vector3(-18f, 0f, 0f), new Vector3(0.16f, 0.24f, 0.20f), layer);
                    AddPart(head, "FeatherTuftL", _coneMesh, trimMat, new Vector3(-0.24f, 0.44f, 0f), new Vector3(0f, 0f, 28f), new Vector3(0.14f, 0.20f, 0.12f), layer);
                    AddPart(head, "FeatherTuftR", _coneMesh, trimMat, new Vector3(0.24f, 0.44f, 0f), new Vector3(0f, 0f, -28f), new Vector3(0.14f, 0.20f, 0.12f), layer);
                    break;

                case HeroArchetype3D.RiverKappa:
                    AddPart(head, "WaterDishRim", _cylinderMesh, furMat, new Vector3(0f, 0.48f, 0f), Vector3.zero, new Vector3(0.42f, 0.04f, 0.42f), layer);
                    AddPart(head, "WaterDishPool", _cylinderMesh, trimMat, new Vector3(0f, 0.505f, 0f), Vector3.zero, new Vector3(0.32f, 0.02f, 0.32f), layer);
                    break;

                case HeroArchetype3D.NinjaFrog:
                    AddPart(head, "FrogBumpL", _sphereMesh, furMat, new Vector3(-0.20f, 0.44f, 0.10f), Vector3.zero, new Vector3(0.22f, 0.20f, 0.20f), layer);
                    AddPart(head, "FrogBumpR", _sphereMesh, furMat, new Vector3(0.20f, 0.44f, 0.10f), Vector3.zero, new Vector3(0.22f, 0.20f, 0.20f), layer);
                    AddPart(head, "NinjaBand", _cylinderMesh, robeMat, new Vector3(0f, 0.34f, 0f), Vector3.zero, new Vector3(0.65f, 0.06f, 0.60f), layer);
                    break;

                default: // SakuraMaiden, GoldenKoi, DarumaChampion, ThunderTengu, WaveSpirit
                    AddPart(head, "TopKnotHair", _sphereMesh, robeMat, new Vector3(0f, 0.48f, -0.04f), Vector3.zero, new Vector3(0.34f, 0.26f, 0.32f), layer);
                    AddPart(head, "BlossomPinL", _sphereMesh, trimMat, new Vector3(-0.24f, 0.42f, 0.12f), Vector3.zero, new Vector3(0.18f, 0.18f, 0.12f), layer);
                    AddPart(head, "BlossomPinR", _sphereMesh, goldMat, new Vector3(0.22f, 0.44f, 0.08f), Vector3.zero, new Vector3(0.14f, 0.14f, 0.10f), layer);
                    break;
            }
        }

        private static void BuildBackAttachment(
            Transform tailPivot, HeroArchetype3D arch,
            Material furMat, Material creamMat, Material trimMat, Material goldMat, Material robeMat, int layer)
        {
            switch (arch)
            {
                case HeroArchetype3D.KitsuneFox:
                case HeroArchetype3D.ShibaPup:
                case HeroArchetype3D.TanukiBear:
                case HeroArchetype3D.LuckyCat:
                    // Big fluffy curved 3D tail sweeping up the back with bright tip!
                    AddPart(tailPivot, "TailRoot", _capsuleMesh, furMat, new Vector3(0f, 0.10f, -0.14f), new Vector3(-42f, 0f, 0f), new Vector3(0.22f, 0.24f, 0.22f), layer);
                    AddPart(tailPivot, "TailTip", _sphereMesh, creamMat, new Vector3(0f, 0.28f, -0.26f), Vector3.zero, new Vector3(0.24f, 0.26f, 0.22f), layer);
                    break;

                case HeroArchetype3D.RiverKappa:
                    AddPart(tailPivot, "TurtleShell", _sphereMesh, trimMat, new Vector3(0f, 0.14f, -0.08f), Vector3.zero, new Vector3(0.46f, 0.50f, 0.24f), layer);
                    break;

                case HeroArchetype3D.OrigamiCrane:
                case HeroArchetype3D.TwilightOwl:
                    AddPart(tailPivot, "WingBackL", _coneMesh, creamMat, new Vector3(-0.22f, 0.20f, -0.10f), new Vector3(-24f, 18f, 52f), new Vector3(0.16f, 0.38f, 0.12f), layer);
                    AddPart(tailPivot, "WingBackR", _coneMesh, creamMat, new Vector3(0.22f, 0.20f, -0.10f), new Vector3(-24f, -18f, -52f), new Vector3(0.16f, 0.38f, 0.12f), layer);
                    break;

                case HeroArchetype3D.ThunderTengu:
                case HeroArchetype3D.GrandmasterInkstone:
                    // Iconic Japanese Raijin floating golden drum halo ring on the back!
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (-60f + i * 30f) * Mathf.Deg2Rad;
                        Vector3 p = new Vector3(Mathf.Sin(a) * 0.44f, 0.36f + Mathf.Cos(a) * 0.36f, -0.16f);
                        AddPart(tailPivot, $"RaijinDrum_{i}", _cylinderMesh, goldMat, p, new Vector3(90f, 0f, 0f), new Vector3(0.13f, 0.05f, 0.13f), layer);
                    }
                    break;

                default:
                    // Sculpted Samurai/Dragon Hero Cape + Tail Fin!
                    AddPart(tailPivot, "HeroCape", _capsuleMesh, robeMat, new Vector3(0f, 0.12f, -0.12f), new Vector3(24f, 0f, 0f), new Vector3(0.44f, 0.34f, 0.12f), layer);
                    AddPart(tailPivot, "CapeTrim", _sphereMesh, goldMat, new Vector3(0f, -0.04f, -0.20f), Vector3.zero, new Vector3(0.32f, 0.14f, 0.12f), layer);
                    break;
            }
        }

        private static Color ResolveFurColor(string id, HeroArchetype3D arch, Color primary, Color accent)
        {
            if (id == "char_14_kintsugi_fox") return new Color(0.98f, 0.96f, 0.92f);
            if (id == "char_17_obsidian_kuro") return new Color(0.14f, 0.18f, 0.28f);
            switch (arch)
            {
                case HeroArchetype3D.KitsuneFox: return new Color(0.95f, 0.46f, 0.16f);
                case HeroArchetype3D.TanukiBear: return new Color(0.60f, 0.48f, 0.38f);
                case HeroArchetype3D.OrigamiCrane: return new Color(0.95f, 0.97f, 1.0f);
                case HeroArchetype3D.ShibaPup: return new Color(0.86f, 0.62f, 0.36f);
                case HeroArchetype3D.RiverKappa: return new Color(0.34f, 0.68f, 0.56f);
                case HeroArchetype3D.LuckyCat: return new Color(0.32f, 0.36f, 0.42f);
                case HeroArchetype3D.GoldenKoi: return new Color(0.96f, 0.64f, 0.28f);
                case HeroArchetype3D.SakuraMaiden: return new Color(1.0f, 0.88f, 0.84f);
                case HeroArchetype3D.DarumaChampion: return new Color(0.90f, 0.18f, 0.22f);
                case HeroArchetype3D.ZenPanda: return new Color(0.97f, 0.97f, 0.97f);
                case HeroArchetype3D.TwilightOwl: return new Color(0.46f, 0.48f, 0.72f);
                case HeroArchetype3D.NinjaFrog: return new Color(0.24f, 0.72f, 0.42f);
                case HeroArchetype3D.ThunderTengu: return new Color(0.30f, 0.62f, 0.84f);
                case HeroArchetype3D.ShogunKnight: return new Color(0.24f, 0.32f, 0.58f);
                case HeroArchetype3D.MoonRabbit: return new Color(0.97f, 0.96f, 1.0f);
                case HeroArchetype3D.ImperialDragon: return new Color(0.18f, 0.66f, 0.46f);
                case HeroArchetype3D.WaveSpirit: return new Color(0.22f, 0.58f, 0.92f);
                case HeroArchetype3D.GrandmasterInkstone: return new Color(0.22f, 0.26f, 0.34f);
                default: return Color.Lerp(primary, accent, 0.4f);
            }
        }

        private static GameObject AddPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 euler, Vector3 scale, int layer)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static Shader ResolveStudioShader()
        {
            var baseMat = Resources.Load<Material>("Materials/TurntableLitBase");
            if (baseMat != null && baseMat.shader != null) return baseMat.shader;
            return Shader.Find("Emperor/3D/StudioTurntableLit")
                ?? Shader.Find("Emperor/3D/WorldStylized")
                ?? Shader.Find("Sprites/Default");
        }

        private static void EnsurePrimitives()
        {
            _sphereMesh = ProceduralMeshKit.Sphere;
            _capsuleMesh = ProceduralMeshKit.Capsule;
            _cylinderMesh = ProceduralMeshKit.Cylinder;
            _cubeMesh = ProceduralMeshKit.Cube;
            _coneMesh = ProceduralMeshKit.Cone;
        }

        private static Color ParseHex(string hex, Color fallback)
        {
            return !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
        }
    }
}
