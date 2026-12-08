using System;
using System.IO;
using System.Reflection;
using Emperor.Core;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Emperor.NonogramDuel.Editor
{
    /// <summary>
    /// Flagship One-Click & CLI Scene + TMP SDF + Custom URP Shader Material Builder for InkClash (Unity 6.3 LTS).
    /// Bakes genuine Outfit-Black, PlusJakartaSans-Bold, and JetBrainsMono-Bold TMP SDF font assets,
    /// builds serialized Emperor/UI/StudioGradientCard & RadialAuraRays materials, imports all 20 neural-cutout
    /// transparent 3D Ink Masters + 10 3D icons + 4 3D tiles + 30 mastered WAV cues, and constructs all 10
    /// Apple Arcade screens in `Assets/Scenes/NonogramDuelStudio.unity` with StandaloneInputModule + serialized Buttons.
    /// </summary>
    public static class NonogramStudioSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/NonogramDuelStudio.unity";
        private const string RoundedSpritePath = "Assets/Resources/Art/UI/RoundedCard.png";
        private const string SoftShadowPath = "Assets/Resources/Art/UI/SoftOvalShadow.png";
        private const string CircleDotPath = "Assets/Resources/Art/UI/CircleDot.png";
        private const string BuildConfigPath = "Assets/Resources/InkClashBuildConfig.asset";
        private const string StudioMixerPath = "Assets/Audio/StudioAudioMixer.mixer";

        private static Sprite _roundedSprite;
        private static Sprite _softShadowSprite;
        private static Material _auraGoldMat;
        private static Material _auraBlueMat;
        private static TMP_FontAsset _fontDisplay;
        private static TMP_FontAsset _fontBody;
        private static TMP_FontAsset _fontMono;

        [MenuItem("Emperor/Build InkClash 10-Screen Flagship Scene")]
        public static void BuildFullGameScene()
        {
            SyncArtAndAudioIntoResources();
            GenerateUiHelperSprites();
            ConfigureSpriteAndAudioImporters();
            BuildCustomUiMaterials();
            BakeStudioTmpFonts();
            var buildConfig = EnsureBuildConfigAsset();
            var studioMixer = EnsureStudioAudioMixerAsset();
            ConfigureAndroidPlayerSettings();

            _roundedSprite = Resources.Load<Sprite>("Art/UI/RoundedCard");
            _softShadowSprite = Resources.Load<Sprite>("Art/UI/SoftOvalShadow");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera (Sunlit Kyoto Kinari Washi Paper #F5EFE2 — ZERO Porcelain sameness!) + AudioListener
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.961f, 0.937f, 0.886f, 1f);
            cam.orthographic = true;
            camGo.tag = "MainCamera";

            // 2. EventSystem with StandaloneInputModule (bulletproof WebGL iPhone Safari touch + Desktop + Android)
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            esGo.GetComponent<EventSystem>().sendNavigationEvents = false;

            // 3. Systems (Brand Sound Studio + StudioAudioMixer, Adaptive BGM Director, AWS LiveOps Client, ESS Platform Core, OTA Update Manager, Viral 1080x1920 Share Card, Cross-Platform Duel WebSocket, Push & Deep-Link, $1M UA Telemetry, Zero-Banner AdMob + Honeymoon Policy)
            var sysGo = new GameObject("EmperorSystems",
                typeof(NonogramSoundStudio),
                typeof(AdaptiveMusicDirector),
                typeof(AwsLiveClient),
                typeof(EssPlatformCoreClient),
                typeof(OtaLiveOpsManager),
                typeof(ViralShareCardRenderer),
                typeof(InkClashDuelSocket),
                typeof(InkClashPushAndDeepLink),
                typeof(UaTelemetryAdapter),
                typeof(AdMobManager),
                typeof(InkClashAdPolicyController),
                typeof(HeroModel3DLoader),
                typeof(CharacterTurntable3D));

            WireSystemSerializedAssets(sysGo, studioMixer, buildConfig);

            // 4. Portrait 1080x1920 Studio Canvas
            var canvasGo = new GameObject("InkClashCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var app = canvasGo.AddComponent<NonogramStudioApp>();
            app.rosterTurntable3D = null; // Pixar 3D Figurine Studio Stages replace primitive 3D sphere fallback

            EnsureCharacterSpriteMipmaps();

            // Build all 11 flagship Apple Arcade screens
            BuildLobbyScreen(canvasGo.transform, app);
            BuildGameplayScreen(canvasGo.transform, app);
            BuildSagaMapScreen(canvasGo.transform, app);
            BuildRosterScreen(canvasGo.transform, app);
            BuildLeaderboardScreen(canvasGo.transform, app);
            BuildFriendRoomScreen(canvasGo.transform, app);
            BuildChatLoungeScreen(canvasGo.transform, app);
            BuildClashOverlay(canvasGo.transform, app);
            BuildVictoryOverlay(canvasGo.transform, app);
            BuildDailyRewardsModal(canvasGo.transform, app);
            BuildProfileAuthModal(canvasGo.transform, app);
            BuildOtaProgressOverlay(canvasGo.transform, sysGo.GetComponent<OtaLiveOpsManager>());

            // Pooled VFX Overlay on top of all screens
            var vfxGo = new GameObject("VfxParticleOverlay", typeof(RectTransform), typeof(PooledUiParticleSystem));
            vfxGo.transform.SetParent(canvasGo.transform, false);
            Stretch(vfxGo.GetComponent<RectTransform>());

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[InkClash] Built 10-Screen Apple Arcade Unity 6.3 Scene at {ScenePath} with StudioAudioMixer, InkClashBuildConfig, Push/DeepLink, UA Telemetry, TMP SDF fonts, URP shaders, 20 cutouts & 30 SFX!");
        }

        private static InkClashBuildConfig EnsureBuildConfigAsset()
        {
            Directory.CreateDirectory("Assets/Resources");
            var cfg = AssetDatabase.LoadAssetAtPath<InkClashBuildConfig>(BuildConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<InkClashBuildConfig>();
                cfg.activeEnvironment = InkClashEnvironment.Dev;
                cfg.devApiUrl = "http://127.0.0.1:4200";
                cfg.stagingApiUrl = InkClashBuildConfig.ProductionApiHost;
                cfg.prodApiUrl = InkClashBuildConfig.ProductionApiHost;
                cfg.deepLinkBaseUrl = InkClashBuildConfig.ProductionApiHost;
                cfg.allowSameOriginPort4175InWebGl = true;
                AssetDatabase.CreateAsset(cfg, BuildConfigPath);
                EditorUtility.SetDirty(cfg);
                AssetDatabase.SaveAssets();
            }
            return cfg;
        }

        private static AudioMixer EnsureStudioAudioMixerAsset()
        {
            Directory.CreateDirectory("Assets/Audio");
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(StudioMixerPath);
            if (existing != null &&
                existing.FindMatchingGroups("BrandAndUI").Length > 0 &&
                existing.FindMatchingGroups("GameplayFoley").Length > 0 &&
                existing.FindMatchingGroups("CharacterVoice").Length > 0 &&
                existing.FindMatchingGroups("AmbientMusic").Length > 0 &&
                existing.GetFloat("MasterVol", out _))
            {
                return existing;
            }

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(StudioMixerPath);
            }

            try
            {
                var editorAsm = typeof(EditorWindow).Assembly;
                var ctrlType = editorAsm.GetType("UnityEditor.Audio.AudioMixerController");
                if (ctrlType != null)
                {
                    var createMethod = ctrlType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    var mixerObj = createMethod?.Invoke(null, new object[] { StudioMixerPath });
                    if (mixerObj != null)
                    {
                        var masterProp = ctrlType.GetProperty("masterGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        var masterGroup = masterProp?.GetValue(mixerObj);
                        var createChild = ctrlType.GetMethod("CreateNewGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(string), typeof(bool) }, null);
                        var addChild = ctrlType.GetMethod("AddChildToParent", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                        string[] busNames = { "BrandAndUI", "GameplayFoley", "CharacterVoice", "AmbientMusic" };
                        var groupObjects = new System.Collections.Generic.List<(string param, object grp)>();
                        if (masterGroup != null) groupObjects.Add(("MasterVol", masterGroup));

                        if (masterGroup != null && createChild != null && addChild != null)
                        {
                            foreach (string bus in busNames)
                            {
                                var child = createChild.Invoke(mixerObj, new object[] { bus, false });
                                if (child != null)
                                {
                                    addChild.Invoke(mixerObj, new object[] { child, masterGroup });
                                    groupObjects.Add(($"{bus}Vol", child));
                                }
                            }
                        }

                        // Expose attenuation volume parameter for each bus via AudioGroupParameterPath + rename via exposedParameters
                        var exposeMethod = ctrlType.GetMethod("AddExposedParameter", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        var groupPathType = editorAsm.GetType("UnityEditor.Audio.AudioGroupParameterPath");
                        var grpType = masterGroup?.GetType();
                        var getGuidVol = grpType?.GetMethod("GetGUIDForVolume", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                        if (exposeMethod != null && groupPathType != null && getGuidVol != null)
                        {
                            foreach (var item in groupObjects)
                            {
                                object volGuid = getGuidVol.Invoke(item.grp, null);
                                if (volGuid != null)
                                {
                                    object paramPath = Activator.CreateInstance(groupPathType, new[] { item.grp, volGuid });
                                    exposeMethod.Invoke(mixerObj, new[] { paramPath });
                                }
                            }
                            var mixerSo = new SerializedObject((UnityEngine.Object)mixerObj);
                            var exposedArr = mixerSo.FindProperty("m_ExposedParameters");
                            if (exposedArr != null && exposedArr.isArray)
                            {
                                for (int i = 0; i < groupObjects.Count && i < exposedArr.arraySize; i++)
                                {
                                    var elem = exposedArr.GetArrayElementAtIndex(i);
                                    var nameProp = elem.FindPropertyRelative("name");
                                    if (nameProp != null) nameProp.stringValue = groupObjects[i].param;
                                }
                                mixerSo.ApplyModifiedPropertiesWithoutUndo();
                            }
                        }

                        EditorUtility.SetDirty((UnityEngine.Object)mixerObj);
                        AssetDatabase.SaveAssets();
                        AssetDatabase.ImportAsset(StudioMixerPath, ImportAssetOptions.ForceSynchronousImport);
                        var loaded = AssetDatabase.LoadAssetAtPath<AudioMixer>(StudioMixerPath);
                        if (loaded != null)
                        {
                            Debug.Log($"[InkClash] Created StudioAudioMixer at {StudioMixerPath} (Master -> BrandAndUI, GameplayFoley, CharacterVoice, AmbientMusic + 5 exposed Vol params).");
                            return loaded;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InkClash] StudioAudioMixer creation warning: {ex.Message}");
            }
            return AssetDatabase.LoadAssetAtPath<AudioMixer>(StudioMixerPath);
        }

        private static void WireSystemSerializedAssets(GameObject sysGo, AudioMixer studioMixer, InkClashBuildConfig buildConfig)
        {
            var sound = sysGo.GetComponent<NonogramSoundStudio>();
            if (sound != null && studioMixer != null)
            {
                var so = new SerializedObject(sound);
                var prop = so.FindProperty("studioMixer");
                if (prop != null)
                {
                    prop.objectReferenceValue = studioMixer;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var aws = sysGo.GetComponent<AwsLiveClient>();
            if (aws != null && buildConfig != null)
            {
                var so = new SerializedObject(aws);
                var prop = so.FindProperty("buildConfig");
                if (prop != null)
                {
                    prop.objectReferenceValue = buildConfig;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var share = sysGo.GetComponent<ViralShareCardRenderer>();
            if (share != null)
            {
                var so = new SerializedObject(share);
                var f1 = so.FindProperty("displayFont"); if (f1 != null) f1.objectReferenceValue = _fontDisplay;
                var f2 = so.FindProperty("bodyFont"); if (f2 != null) f2.objectReferenceValue = _fontBody;
                var f3 = so.FindProperty("monoFont"); if (f3 != null) f3.objectReferenceValue = _fontMono;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildCustomUiMaterials()
        {
            Directory.CreateDirectory("Assets/Resources/Materials");

            Shader cardShader = Shader.Find("Emperor/UI/StudioGradientCard");
            if (cardShader != null)
            {
                const string matPath = "Assets/Resources/Materials/EmperorStudioCardBase.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath) ?? new Material(cardShader);
                mat.shader = cardShader;
                if (AssetDatabase.LoadAssetAtPath<Material>(matPath) == null) AssetDatabase.CreateAsset(mat, matPath);
                EditorUtility.SetDirty(mat);
            }

            Shader auraShader = Shader.Find("Emperor/UI/RadialAuraRays");
            if (auraShader != null)
            {
                const string goldPath = "Assets/Resources/Materials/EmperorAuraGold.mat";
                _auraGoldMat = AssetDatabase.LoadAssetAtPath<Material>(goldPath) ?? new Material(auraShader);
                _auraGoldMat.shader = auraShader;
                _auraGoldMat.SetColor("_Color", new Color(0.98f, 0.78f, 0.24f, 0.65f));
                _auraGoldMat.SetFloat("_RayCount", 14f);
                _auraGoldMat.SetFloat("_SpinSpeed", 0.35f);
                if (AssetDatabase.LoadAssetAtPath<Material>(goldPath) == null) AssetDatabase.CreateAsset(_auraGoldMat, goldPath);
                EditorUtility.SetDirty(_auraGoldMat);

                const string bluePath = "Assets/Resources/Materials/EmperorAuraBlue.mat";
                _auraBlueMat = AssetDatabase.LoadAssetAtPath<Material>(bluePath) ?? new Material(auraShader);
                _auraBlueMat.shader = auraShader;
                _auraBlueMat.SetColor("_Color", new Color(0.28f, 0.56f, 1.0f, 0.55f));
                _auraBlueMat.SetFloat("_RayCount", 12f);
                _auraBlueMat.SetFloat("_SpinSpeed", 0.28f);
                if (AssetDatabase.LoadAssetAtPath<Material>(bluePath) == null) AssetDatabase.CreateAsset(_auraBlueMat, bluePath);
                EditorUtility.SetDirty(_auraBlueMat);
            }

            // Pre-bake 3D Turntable base materials using our 1-variant Studio shader (fast WebGL/IL2CPP builds & zero variant bloat!)
            Shader litShader = Shader.Find("Emperor/3D/StudioTurntableLit") ?? Shader.Find("Sprites/Default");
            if (litShader != null)
            {
                const string litPath = "Assets/Resources/Materials/TurntableLitBase.mat";
                var litMat = AssetDatabase.LoadAssetAtPath<Material>(litPath) ?? new Material(litShader);
                litMat.shader = litShader;
                if (AssetDatabase.LoadAssetAtPath<Material>(litPath) == null) AssetDatabase.CreateAsset(litMat, litPath);
                EditorUtility.SetDirty(litMat);
            }

            Shader figShader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
            if (figShader != null)
            {
                const string figPath = "Assets/Resources/Materials/TurntableFigurineBase.mat";
                var figMat = AssetDatabase.LoadAssetAtPath<Material>(figPath) ?? new Material(figShader);
                figMat.shader = figShader;
                if (AssetDatabase.LoadAssetAtPath<Material>(figPath) == null) AssetDatabase.CreateAsset(figMat, figPath);
                EditorUtility.SetDirty(figMat);
            }

            // Pre-bake 1-variant True 3D World & Animated River materials inside Resources/Materials so WebGL/IL2CPP NEVER strips them!
            Shader worldShader = Shader.Find("Emperor/3D/WorldStylized") ?? litShader;
            if (worldShader != null)
            {
                const string worldPath = "Assets/Resources/Materials/WorldStylizedBase.mat";
                var worldMat = AssetDatabase.LoadAssetAtPath<Material>(worldPath) ?? new Material(worldShader);
                worldMat.shader = worldShader;
                if (AssetDatabase.LoadAssetAtPath<Material>(worldPath) == null) AssetDatabase.CreateAsset(worldMat, worldPath);
                EditorUtility.SetDirty(worldMat);
            }

            Shader waterShader = Shader.Find("Emperor/3D/AnimatedWater") ?? worldShader;
            if (waterShader != null)
            {
                const string waterPath = "Assets/Resources/Materials/AnimatedWaterBase.mat";
                var waterMat = AssetDatabase.LoadAssetAtPath<Material>(waterPath) ?? new Material(waterShader);
                waterMat.shader = waterShader;
                if (AssetDatabase.LoadAssetAtPath<Material>(waterPath) == null) AssetDatabase.CreateAsset(waterMat, waterPath);
                EditorUtility.SetDirty(waterMat);
            }

            AssetDatabase.SaveAssets();
        }

        private static void BakeStudioTmpFonts()
        {
            EnsureTmpSettingsAsset();
            Directory.CreateDirectory("Assets/Resources/Fonts");
            _fontDisplay = BakeSingleTmpFont("Assets/Fonts/Outfit-Black.ttf", "Assets/Resources/Fonts/Outfit-Black SDF.asset");
            _fontBody = BakeSingleTmpFont("Assets/Fonts/PlusJakartaSans-Bold.ttf", "Assets/Resources/Fonts/PlusJakartaSans-Bold SDF.asset");
            _fontMono = BakeSingleTmpFont("Assets/Fonts/JetBrainsMono-Bold.ttf", "Assets/Resources/Fonts/JetBrainsMono-Bold SDF.asset");

            // Bind our crisp studio font as TMP default fallback so no text ever drops to missing default
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            if (settings != null && _fontBody != null)
            {
                var so = new SerializedObject(settings);
                var prop = so.FindProperty("m_defaultFontAsset");
                if (prop != null)
                {
                    prop.objectReferenceValue = _fontBody;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                }
            }
        }

        private static void EnsureTmpSettingsAsset()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null) return;
            Directory.CreateDirectory("Assets/TextMesh Pro/Resources");
            var settings = ScriptableObject.CreateInstance<TMP_Settings>();
            AssetDatabase.CreateAsset(settings, "Assets/TextMesh Pro/Resources/TMP Settings.asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static TMP_FontAsset BakeSingleTmpFont(string ttfPath, string outAssetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outAssetPath);
            if (existing != null && existing.material != null && existing.atlasTexture != null &&
                existing.atlasPopulationMode == AtlasPopulationMode.Static &&
                existing.characterTable != null && existing.characterTable.Count >= 90)
            {
                return existing;
            }

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogWarning($"[InkClash] Source TTF not found at {ttfPath}, falling back.");
                return TMP_Settings.defaultFontAsset;
            }

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(outAssetPath);
            }

            // Sampling 80 / Padding 8 => exact 10% SDF ratio per Unity TMP optimization standard, Scale = 1.0
            var fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont, 80, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            const string ascii = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !@#$%^&*()-_=+[]{}|;:'\",.<>?/\\~`—·×•…";
            fontAsset.TryAddCharacters(ascii, out _);

            var fi = fontAsset.faceInfo;
            fi.scale = 1.0f;
            fontAsset.faceInfo = fi;
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            fontAsset.ReadFontAssetDefinition();

            AssetDatabase.CreateAsset(fontAsset, outAssetPath);
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = Path.GetFileNameWithoutExtension(outAssetPath) + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = Path.GetFileNameWithoutExtension(outAssetPath) + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outAssetPath);
        }

        private static void GenerateUiHelperSprites()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RoundedSpritePath)!);

            // 1. 9-slice Rounded Card fallback sprite
            const int size = 128;
            const float radius = 28f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (size - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (size - radius)));
                    float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            File.WriteAllBytes(RoundedSpritePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(RoundedSpritePath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(RoundedSpritePath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100f;
                ti.spriteBorder = new Vector4(30f, 30f, 30f, 30f);
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }

            // 2. Soft Elliptical Ground Shadow Sprite (placed under jumping characters!)
            var shTex = new Texture2D(128, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    float nx = (x + 0.5f - 64f) / 60f;
                    float ny = (y + 0.5f - 32f) / 28f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d) * 0.42f;
                    shTex.SetPixel(x, y, new Color(0.06f, 0.10f, 0.22f, a));
                }
            }
            shTex.Apply();
            File.WriteAllBytes(SoftShadowPath, shTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(shTex);
            AssetDatabase.ImportAsset(SoftShadowPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(SoftShadowPath) is TextureImporter sti)
            {
                sti.textureType = TextureImporterType.Sprite;
                sti.spriteImportMode = SpriteImportMode.Single;
                sti.mipmapEnabled = false;
                sti.alphaIsTransparency = true;
                sti.SaveAndReimport();
            }

            // 3. Crisp Anti-Aliased Circular Pearl Sprite (for Apple Arcade Saga Roadmap stepping stones)
            const int dotSz = 64;
            var dotTex = new Texture2D(dotSz, dotSz, TextureFormat.RGBA32, false);
            float center = (dotSz - 1) * 0.5f;
            float maxR = dotSz * 0.5f - 2f;
            for (int y = 0; y < dotSz; y++)
            {
                for (int x = 0; x < dotSz; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((maxR - dist) * 0.85f + 0.5f);
                    dotTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            dotTex.Apply();
            File.WriteAllBytes(CircleDotPath, dotTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(dotTex);
            AssetDatabase.ImportAsset(CircleDotPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(CircleDotPath) is TextureImporter dti)
            {
                dti.textureType = TextureImporterType.Sprite;
                dti.spriteImportMode = SpriteImportMode.Single;
                dti.mipmapEnabled = false;
                dti.alphaIsTransparency = true;
                dti.SaveAndReimport();
            }
        }

        private static void SyncArtAndAudioIntoResources()
        {
            CopyFolder("Assets/Art/Icons", "Assets/Resources/Art/Icons", "*.png");
            CopyFolder("Assets/Art/Tiles", "Assets/Resources/Art/Tiles", "*.png");
            CopyFolder("Assets/Art/Characters", "Assets/Resources/Art/Characters", "*.png");
            CopyFolder("Assets/Audio", "Assets/Resources/Audio", "*.wav");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void CopyFolder(string srcRel, string dstRel, string pattern)
        {
            if (!Directory.Exists(srcRel)) return;
            Directory.CreateDirectory(dstRel);
            foreach (string file in Directory.GetFiles(srcRel, pattern))
            {
                File.Copy(file, Path.Combine(dstRel, Path.GetFileName(file)), overwrite: true);
            }
        }

        private static void ConfigureSpriteAndAudioImporters()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("RoundedCard.png") || path.EndsWith("SoftOvalShadow.png") || path.EndsWith("CircleDot.png")) continue;
                if (AssetImporter.GetAtPath(path) is TextureImporter ti)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.maxTextureSize = (path.Contains("/Maps/") || path.Contains("/Stages/")) ? 1024 : 512;
                    ti.SaveAndReimport();
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is AudioImporter ai)
                {
                    ai.forceToMono = true;
                    var s = ai.defaultSampleSettings;
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.ADPCM;
                    ai.defaultSampleSettings = s;
                    ai.SaveAndReimport();
                }
            }
        }

        private static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = "InkClash";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.emperorsmartsolutions.nonogramduelstudio");
            PlayerSettings.bundleVersion = "2.1.0";
            PlayerSettings.Android.bundleVersionCode = 3;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
        }

        // =========================================================================
        // 01. ICON-FIRST FULL-BLEED GAMING HOME BATTLE HUB (ZERO CORPORATE TEXT WALLS!)
        // =========================================================================
        private static void BuildLobbyScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "01_Home_Battle_Hub", new Color(0.16f, 0.45f, 0.82f));
            app.lobbyScreen = root;

            // 100% Edge-to-Edge Illustrated Sunlit Kyoto Courtyard Backdrop (Pixar Studio Art!)
            var homeBgGo = new GameObject("HomeKyotoStageBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            homeBgGo.transform.SetParent(root.transform, false);
            Stretch(homeBgGo.GetComponent<RectTransform>());
            var homeBgImg = homeBgGo.GetComponent<Image>();
            homeBgImg.sprite = Resources.Load<Sprite>("Art/Stages/stage_home_hub_bg");
            homeBgImg.color = Color.white;
            homeBgImg.preserveAspect = false;
            homeBgImg.raycastTarget = false;
            app.homeWorld3DViewport = null;

            // TOP CLUSTER 1 (LEFT): Profile 3D Shield Orb + Level + Auth Badge (Opens Profile & Cloud Sync!)
            var profBtnGo = CreateStudioCard(root.transform, "AuthPill", new Vector2(0.032f, 0.916f), new Vector2(0.320f, 0.974f),
                new Color(0.08f, 0.14f, 0.28f, 0.88f), new Color(0.04f, 0.08f, 0.18f, 0.94f), new Color(0.99f, 0.80f, 0.24f, 0.94f), 0.44f, 0f, Color.clear);
            profBtnGo.GetComponent<StudioCardSurface>().specular = 0f;
            var profImg = profBtnGo.GetComponent<Image>();
            profImg.raycastTarget = true;
            app.profileAuthButton = profBtnGo.AddComponent<Button>();
            app.profileAuthButton.targetGraphic = profImg;
            profBtnGo.AddComponent<TactileBevelButton>();
            AddIcon(profBtnGo.transform, "ProfileShield3D", "Art/Icons/icon_profile_badge", new Vector2(0.04f, 0.06f), new Vector2(0.38f, 0.94f));
            app.lobbyLevelText = CreateTmp(profBtnGo.transform, "Lv", "LV 1", 25, _fontDisplay, new Color(1f, 0.86f, 0.30f), TextAlignmentOptions.MidlineLeft, new Vector2(0.41f, 0.44f), new Vector2(0.96f, 0.96f));
            app.lobbyAuthBadgeText = CreateTmp(profBtnGo.transform, "AuthTag", "SIGN IN", 14, _fontDisplay, new Color(0.68f, 0.88f, 1f), TextAlignmentOptions.MidlineLeft, new Vector2(0.41f, 0.06f), new Vector2(0.96f, 0.48f));

            // TOP CLUSTER 2 (RIGHT): Compact 3D Icon Stats Capsule (Trophy ELO · Streak Flame · Gold Coins)
            var topStats = CreateStudioCard(root.transform, "TopStatsHud", new Vector2(0.340f, 0.916f), new Vector2(0.968f, 0.974f),
                new Color(0.08f, 0.14f, 0.28f, 0.88f), new Color(0.04f, 0.08f, 0.18f, 0.94f), new Color(0.46f, 0.76f, 1f, 0.85f), 0.44f, 0f, Color.clear);
            topStats.GetComponent<StudioCardSurface>().specular = 0f;

            AddIcon(topStats.transform, "Trophy", "Art/Icons/icon_trophy_arena", new Vector2(0.03f, 0.10f), new Vector2(0.15f, 0.90f));
            app.lobbyEloText = CreateTmp(topStats.transform, "Elo", "1,200", 23, _fontDisplay, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0.16f, 0f), new Vector2(0.41f, 1f));

            AddIcon(topStats.transform, "Flame", "Art/Icons/icon_flame_aura", new Vector2(0.42f, 0.10f), new Vector2(0.53f, 0.90f));
            app.lobbyStreakText = CreateTmp(topStats.transform, "Streak", "0", 23, _fontDisplay, new Color(1f, 0.60f, 0.36f), TextAlignmentOptions.MidlineLeft, new Vector2(0.54f, 0f), new Vector2(0.65f, 1f));

            AddIcon(topStats.transform, "Coin", "Art/Icons/icon_coin_gold", new Vector2(0.66f, 0.10f), new Vector2(0.78f, 0.90f));
            app.lobbyCoinsText = CreateTmp(topStats.transform, "Coins", "480", 23, _fontDisplay, new Color(1f, 0.86f, 0.30f), TextAlignmentOptions.MidlineLeft, new Vector2(0.79f, 0f), new Vector2(0.98f, 1f));

            // Floating Bold Arcade Game Title in Sunlit Sky (Zero corporate subtitle!)
            var brandTmp = CreateTmp(root.transform, "BrandLogo", "INKCLASH", 58, _fontDisplay, Color.white, TextAlignmentOptions.Center, new Vector2(0.12f, 0.838f), new Vector2(0.88f, 0.906f));
            var brandShadow = brandTmp.gameObject.AddComponent<Shadow>();
            brandShadow.effectColor = new Color(0.04f, 0.10f, 0.26f, 0.92f);
            brandShadow.effectDistance = new Vector2(0f, -5f);

            // LIVING PIXAR 3D FIGURINE HERO STANDING ON THE SUNLIT KYOTO JADE PLAZA!
            app.lobbyHeroActor = CreatePixarHeroStage(
                root.transform,
                "LobbyPixarHeroStage",
                new Vector2(0.17f, 0.376f),
                new Vector2(0.83f, 0.788f),
                withAura: true,
                "Art/Characters/char_01_kitsune_hiro");

            var heroHitGo = CreateRect(root.transform, "HomeHeroTapHitbox", new Vector2(0.22f, 0.380f), new Vector2(0.78f, 0.780f), new Color(1f, 1f, 1f, 0.002f));
            var heroHitImg = heroHitGo.GetComponent<Image>();
            heroHitImg.raycastTarget = true;
            var heroTapBtn = heroHitGo.AddComponent<Button>();
            heroTapBtn.targetGraphic = heroHitImg;
            heroTapBtn.transition = Selectable.Transition.None;
            app.lobbyHeroTapButton = heroTapBtn;

            // Sleek Compact Floating Home Speech Pill (positioned high above Hero ears even mid-jump!)
            var homeSpeechGo = CreateStudioCard(root.transform, "HomeHeroSpeechBubble", new Vector2(0.16f, 0.788f), new Vector2(0.84f, 0.840f),
                Color.white, new Color(0.95f, 0.98f, 1f), new Color(0.98f, 0.72f, 0.14f), 0.44f, 0f, Color.clear);
            homeSpeechGo.GetComponent<StudioCardSurface>().specular = 0f;
            homeSpeechGo.GetComponent<Image>().raycastTarget = false;
            app.lobbyHeroSpeechText = CreateTmp(homeSpeechGo.transform, "SpeechTxt", "Let's crush the grid!", 21, _fontDisplay, new Color(0.06f, 0.10f, 0.22f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            app.lobbyHeroSpeechRoot = homeSpeechGo;
            homeSpeechGo.SetActive(false);

            // Sleek Compact Hero Name Pill floating on the plaza rim (Zero 3-line stat walls!)
            var namePill = CreateStudioCard(root.transform, "HeroNamePill", new Vector2(0.24f, 0.326f), new Vector2(0.76f, 0.376f),
                new Color(0.08f, 0.14f, 0.28f, 0.86f), new Color(0.04f, 0.08f, 0.18f, 0.92f), new Color(1f, 0.84f, 0.30f, 0.94f), 0.46f, 0f, Color.clear);
            namePill.GetComponent<StudioCardSurface>().specular = 0f;
            namePill.GetComponent<Image>().raycastTarget = false;
            app.lobbyHeroName = CreateTmp(namePill.transform, "HeroName", "KITSUNE HIRO!", 29, _fontDisplay, Color.white, TextAlignmentOptions.Center, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.96f));
            app.lobbyHeroTitle = null;
            app.lobbySpecialtyBadgeText = null;

            // LEFT FLOATING 3D ICON RAIL: Daily Gift · Kyoto Lucky Spinner · Lacquer Coin Bucket!
            app.dailyGiftButton = CreateFloatingIconMedallion(root.transform, "DailyGiftBtn", "Art/Icons/icon_daily_gift", "DAY 1!",
                new Color(0.839f, 0.200f, 0.267f), new Color(0.620f, 0.110f, 0.170f), new Color(0.420f, 0.060f, 0.100f),
                new Color(0.961f, 0.937f, 0.886f), new Color(0.086f, 0.106f, 0.149f),
                new Vector2(0.028f, 0.710f), new Vector2(0.202f, 0.796f), 1.0f, out TMP_Text dailyTag);
            app.lobbyDailyBadgeText = dailyTag;

            app.luckySpinButton = CreateFloatingIconMedallion(root.transform, "LuckySpinBtn", "Art/Icons/icon_lucky_spinner_kyoto", "SPIN!",
                new Color(0.855f, 0.690f, 0.440f), new Color(0.640f, 0.455f, 0.235f), new Color(0.420f, 0.285f, 0.130f),
                new Color(0.118f, 0.251f, 0.686f), Color.white,
                new Vector2(0.028f, 0.598f), new Vector2(0.202f, 0.684f), 0.95f, out TMP_Text spinTag);
            app.lobbySpinBadgeText = spinTag;

            app.coinBucketButton = CreateFloatingIconMedallion(root.transform, "CoinBucketBtn", "Art/Icons/icon_coin_bucket_lacquer", "BUCKET",
                new Color(0.165f, 0.195f, 0.260f), new Color(0.086f, 0.106f, 0.149f), new Color(0.045f, 0.055f, 0.080f),
                new Color(0.980f, 0.800f, 0.240f), new Color(0.160f, 0.080f, 0.015f),
                new Vector2(0.028f, 0.486f), new Vector2(0.202f, 0.572f), 0f, out TMP_Text bucketTag);
            app.lobbyBucketBadgeText = bucketTag;

            // RIGHT FLOATING 3D ICON RAIL: Global Ranks · Live Chat · 4-Slot Win Chests & Golden Key!
            app.leaderboardButton = CreateFloatingIconMedallion(root.transform, "GlobalLbBtn", "Art/Icons/icon_trophy_arena", "RANKS",
                new Color(0.960f, 0.720f, 0.180f), new Color(0.820f, 0.460f, 0.060f), new Color(0.560f, 0.280f, 0.025f),
                new Color(0.086f, 0.106f, 0.149f), new Color(0.980f, 0.860f, 0.380f),
                new Vector2(0.798f, 0.710f), new Vector2(0.972f, 0.796f), 0f, out _);

            app.globalChatButton = CreateFloatingIconMedallion(root.transform, "GlobalChatBtn", "Art/Icons/icon_chat_bubble", "CHAT",
                new Color(0.118f, 0.345f, 0.790f), new Color(0.075f, 0.215f, 0.560f), new Color(0.045f, 0.130f, 0.380f),
                new Color(0.961f, 0.937f, 0.886f), new Color(0.086f, 0.106f, 0.149f),
                new Vector2(0.798f, 0.598f), new Vector2(0.972f, 0.684f), 0f, out _);

            app.winChestButton = CreateFloatingIconMedallion(root.transform, "WinChestBtn", "Art/Icons/icon_chest_emperor", "CHESTS",
                new Color(0.990f, 0.800f, 0.240f), new Color(0.880f, 0.500f, 0.050f), new Color(0.580f, 0.290f, 0.020f),
                new Color(0.080f, 0.640f, 0.440f), Color.white,
                new Vector2(0.798f, 0.486f), new Vector2(0.972f, 0.572f), 0.85f, out TMP_Text chestTag);
            app.lobbyChestStatusText = chestTag;

            // ONE DOMINANT HERO CTA: PLAY ONLINE (Indigo Aizome 1v1 / 2v2 Team Relay / Private Room!)
            app.play5x5Button = CreateStudioButton(root.transform, "Play1v1Btn", "PLAY ONLINE",
                new Color(0.180f, 0.390f, 0.860f), new Color(0.118f, 0.251f, 0.686f), new Color(0.065f, 0.145f, 0.460f),
                Color.white, 44, _fontDisplay, new Vector2(0.055f, 0.236f), new Vector2(0.945f, 0.320f), 0.30f, 0.18f, 1.15f, "Art/Icons/icon_duel_crest");
            var playShadow = app.play5x5Button.GetComponentInChildren<TMP_Text>().gameObject.AddComponent<Shadow>();
            playShadow.effectColor = new Color(0.04f, 0.10f, 0.28f, 0.75f);
            playShadow.effectDistance = new Vector2(0f, -3f);

            // CLEAR SECONDARY ENTRY: PLAY OFFLINE (Pass & Play 1v1/2v2 + vs AI Bot + 1,050 Saga — Kyoto Washi & Hinoki!)
            app.playOfflineButton = CreateStudioButton(root.transform, "PlayOfflineBtn", "PLAY OFFLINE · PASS & PLAY · BOT",
                new Color(0.961f, 0.937f, 0.886f), new Color(0.902f, 0.855f, 0.769f), new Color(0.769f, 0.604f, 0.424f),
                new Color(0.086f, 0.106f, 0.149f), 25, _fontDisplay, new Vector2(0.055f, 0.168f), new Vector2(0.945f, 0.228f), 0.28f, 0.14f, 0f, "Art/Icons/icon_offline_dojo");

            // SLEEK 3-TILE ICON-FIRST BOTTOM GAMING DOCK (MAP · ROOM · HEROES) — SUNLIT SUMI & HINOKI!
            var bottomDock = CreateStudioCard(root.transform, "BottomIconDock", new Vector2(0.032f, 0.022f), new Vector2(0.968f, 0.156f),
                new Color(0.086f, 0.106f, 0.149f, 0.86f), new Color(0.045f, 0.058f, 0.095f, 0.94f), new Color(0.769f, 0.604f, 0.424f, 0.72f), 0.24f, 0f, Color.clear);
            bottomDock.GetComponent<StudioCardSurface>().specular = 0f;

            app.sagaMapButton = CreateIconDockTile(bottomDock.transform, "SagaMapBtn", "Art/Icons/icon_world_map", "MAP",
                new Color(0.12f, 0.78f, 0.56f), new Color(0.02f, 0.56f, 0.38f), new Color(0.01f, 0.36f, 0.24f),
                Color.white, new Vector2(0.025f, 0.09f), new Vector2(0.335f, 0.91f));

            app.friendRoomButton = CreateIconDockTile(bottomDock.transform, "FriendRoomBtn", "Art/Icons/icon_room_key", "ROOM",
                new Color(0.58f, 0.36f, 0.98f), new Color(0.40f, 0.18f, 0.84f), new Color(0.24f, 0.09f, 0.58f),
                Color.white, new Vector2(0.345f, 0.09f), new Vector2(0.655f, 0.91f));

            app.rosterButton = CreateIconDockTile(bottomDock.transform, "RosterBtn", "Art/Icons/icon_crown_kintsugi", "HEROES",
                new Color(1.0f, 0.78f, 0.22f), new Color(0.92f, 0.52f, 0.04f), new Color(0.64f, 0.30f, 0.02f),
                new Color(0.22f, 0.08f, 0.01f), new Vector2(0.665f, 0.09f), new Vector2(0.975f, 0.91f));

            // Temporary Auto-Hiding Toast Pill (hidden by default — zero permanent text bar on Home!)
            var toastCard = CreateStudioCard(root.transform, "LobbyToast", new Vector2(0.08f, 0.790f), new Vector2(0.92f, 0.842f),
                new Color(0.06f, 0.11f, 0.22f, 0.94f), new Color(0.03f, 0.07f, 0.16f, 0.96f), new Color(0.99f, 0.82f, 0.26f, 0.95f), 0.44f, 0f, Color.clear);
            toastCard.GetComponent<StudioCardSurface>().specular = 0f;
            toastCard.GetComponent<Image>().raycastTarget = false;
            app.lobbyToastText = CreateTmp(toastCard.transform, "ToastTxt", "", 20, _fontDisplay, Color.white, TextAlignmentOptions.Center, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
            toastCard.SetActive(false);
        }

        private static Button CreateFloatingIconMedallion(Transform parent, string name, string iconPath, string tagLabel,
            Color top, Color bottom, Color lip, Color tagBg, Color tagFg, Vector2 min, Vector2 max, float sheenSpeed, out TMP_Text tagTmp)
        {
            var go = CreateStudioCard(parent, name, min, max, top, bottom, new Color(1f, 1f, 1f, 0.48f), 0.34f, 0.14f, lip, sheenSpeed);
            var img = go.GetComponent<Image>();
            img.raycastTarget = true;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            go.AddComponent<TactileBevelButton>();

            AddIcon(go.transform, "Icon3D", iconPath, new Vector2(0.09f, 0.20f), new Vector2(0.91f, 0.96f));

            var tagPill = CreateStudioCard(go.transform, "TagPill", new Vector2(0.06f, -0.10f), new Vector2(0.94f, 0.24f),
                tagBg, Color.Lerp(tagBg, Color.black, 0.18f), Color.white, 0.46f, 0f, Color.clear);
            tagPill.GetComponent<StudioCardSurface>().specular = 0f;
            tagPill.GetComponent<Image>().raycastTarget = false;
            tagTmp = CreateTmp(tagPill.transform, "TagTxt", tagLabel, 18, _fontDisplay, tagFg, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            return btn;
        }

        private static Button CreateIconDockTile(Transform parent, string name, string iconPath, string label,
            Color top, Color bottom, Color lip, Color fg, Vector2 min, Vector2 max)
        {
            var go = CreateStudioCard(parent, name, min, max, top, bottom, new Color(1f, 1f, 1f, 0.35f), 0.24f, 0.14f, lip, 0f);
            var img = go.GetComponent<Image>();
            img.raycastTarget = true;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            go.AddComponent<TactileBevelButton>();

            AddIcon(go.transform, "Icon3D", iconPath, new Vector2(0.14f, 0.32f), new Vector2(0.86f, 0.96f));
            var txt = CreateTmp(go.transform, "Label", label, 23, _fontDisplay, fg, TextAlignmentOptions.Center, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.36f));
            var sh = txt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.35f);
            sh.effectDistance = new Vector2(0f, -2f);
            return btn;
        }

        // =========================================================================
        // 02. FIXED FULL-BLEED CENTERED BOTH-WAY COUNTER-SCROLLING VS CLASH STAGE
        // =========================================================================
        private static void BuildClashOverlay(Transform parent, NonogramStudioApp app)
        {
            var root = CreateStudioCard(parent, "02_BothWay_VS_Clash_Stage", Vector2.zero, Vector2.one,
                new Color(0.11f, 0.20f, 0.44f), new Color(0.04f, 0.06f, 0.12f), Color.clear, 0f, 0f, Color.clear);
            app.duelClashOverlay = root;
            app.clashShakeRoot = root.GetComponent<RectTransform>();

            // Rotating Golden Esports Spotlight behind Center
            var auraGo = CreateRect(root.transform, "ClashAura", new Vector2(0.05f, 0.20f), new Vector2(0.95f, 0.80f), Color.white);
            var auraImg = auraGo.GetComponent<Image>();
            auraImg.material = _auraGoldMat;
            auraImg.raycastTarget = false;

            app.clashTitleText = CreateTmp(root.transform, "ClashTitle", "LOCKING INK MASTERS...", 44, _fontDisplay, Color.white, TextAlignmentOptions.Center, new Vector2(0.04f, 0.875f), new Vector2(0.96f, 0.955f));
            app.clashSubTitleText = CreateTmp(root.transform, "ClashSub", "FIRST TO SOLVE WINS · LIVE GLOBAL SKILL MATCH", 22, _fontMono, new Color(0.98f, 0.80f, 0.26f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.875f));

            // Full-Height Left & Right Frosted Esports Reels (Zero dead space!)
            var leftWin = CreateStudioCard(root.transform, "LeftReelWindow", new Vector2(0.035f, 0.12f), new Vector2(0.485f, 0.81f),
                new Color(0.09f, 0.17f, 0.36f, 0.90f), new Color(0.05f, 0.09f, 0.20f, 0.96f), new Color(0.24f, 0.52f, 0.98f, 0.85f), 0.06f, 0f, Color.clear);
            leftWin.AddComponent<RectMask2D>();
            var lTrack = new GameObject("LeftTrack", typeof(RectTransform));
            lTrack.transform.SetParent(leftWin.transform, false);
            var lrt = lTrack.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.5f, 0.5f); lrt.anchorMax = new Vector2(0.5f, 0.5f);
            app.leftReelTrack = lrt;

            var rightWin = CreateStudioCard(root.transform, "RightReelWindow", new Vector2(0.515f, 0.12f), new Vector2(0.965f, 0.81f),
                new Color(0.32f, 0.08f, 0.16f, 0.90f), new Color(0.14f, 0.04f, 0.09f, 0.96f), new Color(0.96f, 0.25f, 0.38f, 0.85f), 0.06f, 0f, Color.clear);
            rightWin.AddComponent<RectMask2D>();
            var rTrack = new GameObject("RightTrack", typeof(RectTransform));
            rTrack.transform.SetParent(rightWin.transform, false);
            var rrt = rTrack.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.5f, 0.5f); rrt.anchorMax = new Vector2(0.5f, 0.5f);
            app.rightReelTrack = rrt;

            // Center Target Lock Highlight Bar
            var lockBar = CreateStudioCard(root.transform, "CenterLockFrame", new Vector2(0.02f, 0.38f), new Vector2(0.98f, 0.55f),
                new Color(1f, 1f, 1f, 0.04f), new Color(1f, 1f, 1f, 0.01f), new Color(0.98f, 0.80f, 0.24f, 0.85f), 0.14f, 0f, Color.clear);
            lockBar.GetComponent<Image>().raycastTarget = false;

            CreateTmp(root.transform, "FooterHint", "YOU (BLUE)  vs  LIVE CHALLENGER (CORAL)", 22, _fontMono, new Color(0.75f, 0.83f, 0.96f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.10f));

            // Iconic Centered VS Medallion Badge rendered strictly on top of both reels & lock frame
            var vsGo = CreateStudioCard(root.transform, "VSCrestBadge", new Vector2(0.37f, 0.39f), new Vector2(0.63f, 0.54f),
                new Color(0.10f, 0.16f, 0.34f, 0.98f), new Color(0.04f, 0.07f, 0.16f, 0.99f), new Color(0.99f, 0.80f, 0.24f, 1f),
                0.48f, 0f, Color.clear, 1.1f);
            vsGo.GetComponent<StudioCardSurface>().borderWidth = 0.022f;
            vsGo.GetComponent<Image>().raycastTarget = false;

            var vsIconGo = CreateRect(vsGo.transform, "VSCrestIcon", new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.94f), Color.white);
            var vsIconImg = vsIconGo.GetComponent<Image>();
            vsIconImg.sprite = Resources.Load<Sprite>("Art/Icons/icon_duel_crest");
            vsIconImg.preserveAspect = true;
            vsIconImg.raycastTarget = false;

            var vsPill = CreateStudioCard(vsGo.transform, "VSPill", new Vector2(0.20f, 0.03f), new Vector2(0.80f, 0.34f),
                new Color(1f, 0.86f, 0.30f), new Color(0.94f, 0.60f, 0.06f), new Color(0.45f, 0.22f, 0.02f),
                0.38f, 0f, Color.clear);
            vsPill.GetComponent<Image>().raycastTarget = false;
            CreateTmp(vsPill.transform, "VSText", "VS", 36, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            vsGo.transform.SetAsLastSibling();
            app.vsCrestBadge = vsGo.GetComponent<RectTransform>();
        }

        // =========================================================================
        // 03. SUNLIT KYOTO SUMI & WASHI ATELIER BOARD (ZERO PORCELAIN SAMENESS · ZERO BANNER AD)
        // =========================================================================
        private static void BuildGameplayScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "03_Live_1v1_Nonogram_Board", new Color(0.961f, 0.937f, 0.886f)); // #F5EFE2 Kinari Washi
            app.gameplayScreen = root;

            var hud = CreateStudioCard(root.transform, "DuelHud", new Vector2(0.04f, 0.845f), new Vector2(0.96f, 0.965f),
                new Color(0.984f, 0.969f, 0.933f), new Color(0.929f, 0.890f, 0.816f), new Color(0.769f, 0.604f, 0.424f), 0.16f, 0f, Color.clear);

            var pAv = CreateRect(hud.transform, "PlayerAv", new Vector2(0.02f, 0.28f), new Vector2(0.15f, 0.94f), Color.white);
            app.hudPlayerAvatar = pAv.GetComponent<Image>(); app.hudPlayerAvatar.preserveAspect = true; app.hudPlayerAvatar.raycastTarget = false;
            app.hudPlayerPctText = CreateTmp(hud.transform, "PlayerPct", "0%", 34, _fontMono, new Color(0.145f, 0.388f, 0.922f), TextAlignmentOptions.MidlineLeft, new Vector2(0.16f, 0.38f), new Vector2(0.32f, 0.92f));

            app.hudTimerText = CreateTmp(hud.transform, "Timer", "01:15", 40, _fontMono, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.33f, 0.44f), new Vector2(0.67f, 0.95f));
            app.hudDifficultyBadgeText = CreateTmp(hud.transform, "DiffBadge", "KYOTO LANTERN · NOVICE", 15, _fontMono, new Color(0.32f, 0.40f, 0.54f), TextAlignmentOptions.Center, new Vector2(0.15f, 0.21f), new Vector2(0.85f, 0.40f));
            app.hudDifficultyBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            app.hudDifficultyBadgeText.overflowMode = TextOverflowModes.Ellipsis;

            // Live Opponent Mini-Grid Silhouette (renders real-time RIVAL_UPDATE bitmask!)
            var miniGridGo = CreateStudioCard(hud.transform, "RivalMiniGrid", new Vector2(0.66f, 0.38f), new Vector2(0.76f, 0.92f),
                new Color(0.93f, 0.95f, 0.98f), new Color(0.88f, 0.91f, 0.96f), new Color(0.82f, 0.86f, 0.92f), 0.16f, 0f, Color.clear);
            miniGridGo.GetComponent<StudioCardSurface>().specular = 0f;
            miniGridGo.GetComponent<Image>().raycastTarget = false;
            var mglg = miniGridGo.AddComponent<GridLayoutGroup>();
            mglg.childAlignment = TextAnchor.MiddleCenter;
            mglg.spacing = new Vector2(2f, 2f);
            mglg.padding = new RectOffset(5, 5, 5, 5);
            app.rivalMiniGridContainer = miniGridGo.GetComponent<RectTransform>();

            var rAv = CreateRect(hud.transform, "RivalAv", new Vector2(0.86f, 0.28f), new Vector2(0.98f, 0.94f), Color.white);
            app.hudRivalAvatar = rAv.GetComponent<Image>(); app.hudRivalAvatar.preserveAspect = true; app.hudRivalAvatar.raycastTarget = false;
            app.rivalHudTarget = rAv.GetComponent<RectTransform>();
            app.hudRivalPctText = CreateTmp(hud.transform, "RivalPct", "0%", 30, _fontMono, new Color(0.94f, 0.25f, 0.37f), TextAlignmentOptions.MidlineRight, new Vector2(0.76f, 0.38f), new Vector2(0.855f, 0.92f));

            // Offline Saga Live Decaying Golden Coin Vault Badge (replaces Rival HUD in zero-time-limit Offline Saga!)
            var vaultGo = CreateStudioCard(hud.transform, "OfflineCoinVaultBadge", new Vector2(0.64f, 0.36f), new Vector2(0.98f, 0.94f),
                new Color(1f, 0.96f, 0.78f), new Color(0.99f, 0.87f, 0.45f), new Color(0.92f, 0.56f, 0.04f), 0.20f, 0f, Color.clear);
            vaultGo.GetComponent<StudioCardSurface>().specular = 0f;
            vaultGo.GetComponent<Image>().raycastTarget = false;
            AddIcon(vaultGo.transform, "VaultCoinIcon", "Art/Icons/icon_coin_gold", new Vector2(0.04f, 0.16f), new Vector2(0.24f, 0.84f));
            app.offlineVaultCoinsText = CreateTmp(vaultGo.transform, "VaultCoins", "500 COINS", 23, _fontDisplay, new Color(0.45f, 0.18f, 0.02f), TextAlignmentOptions.MidlineLeft, new Vector2(0.26f, 0.42f), new Vector2(0.96f, 0.94f));
            app.offlineVaultTierText = CreateTmp(vaultGo.transform, "VaultTier", "MASTER · NO LIMIT", 13, _fontMono, new Color(0.58f, 0.28f, 0.02f), TextAlignmentOptions.MidlineLeft, new Vector2(0.26f, 0.06f), new Vector2(0.96f, 0.46f));
            app.offlineVaultTierText.textWrappingMode = TextWrappingModes.NoWrap;
            app.offlineVaultTierText.overflowMode = TextOverflowModes.Ellipsis;
            app.offlineVaultBadgeRoot = vaultGo;
            vaultGo.SetActive(false);

            var tugTrack = CreateStudioCard(hud.transform, "TugTrack", new Vector2(0.03f, 0.07f), new Vector2(0.97f, 0.19f),
                new Color(0.96f, 0.25f, 0.37f), new Color(0.82f, 0.14f, 0.28f), Color.clear, 0.45f, 0f, Color.clear);
            tugTrack.AddComponent<RectMask2D>();
            var tugFill = CreateRect(tugTrack.transform, "TugPlayerFill", Vector2.zero, new Vector2(0.5f, 1f), new Color(0.145f, 0.388f, 0.922f));
            tugFill.GetComponent<Image>().raycastTarget = false;
            app.tugFillPlayer = tugFill.GetComponent<Image>();

            // Recessed Warm Hinoki & Washi Atelier Board Tray (Distinct Kyoto Sumi & Washi Aesthetic!)
            var tray = CreateStudioCard(root.transform, "RecessedCeramicTray", new Vector2(0.04f, 0.295f), new Vector2(0.96f, 0.830f),
                new Color(0.918f, 0.878f, 0.800f), new Color(0.875f, 0.820f, 0.722f), new Color(0.769f, 0.604f, 0.424f), 0.05f, 0f, Color.clear);

            // Living Character Sidekick perched in the top-left corner of the tray!
            app.boardSidekickActor = CreateLivingCharacterStage(tray.transform, "SidekickActor", new Vector2(0.01f, 0.81f), new Vector2(0.20f, 0.99f), _auraBlueMat, out _);
            if (app.boardSidekickActor != null && app.boardSidekickActor.speechBubbleRoot != null)
            {
                var brt = app.boardSidekickActor.speechBubbleRoot.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.02f, 0.88f);
                brt.anchorMax = new Vector2(2.55f, 1.15f);
                if (app.boardSidekickActor.speechBubbleText != null) app.boardSidekickActor.speechBubbleText.fontSize = 17;
            }

            var colClues = CreateRect(tray.transform, "ColClues", new Vector2(0.20f, 0.82f), new Vector2(0.96f, 0.97f), Color.clear);
            colClues.GetComponent<Image>().raycastTarget = false;
            var hlg = colClues.AddComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;
            hlg.childAlignment = TextAnchor.LowerCenter;
            app.colCluesContainer = colClues.GetComponent<RectTransform>();

            var rowClues = CreateRect(tray.transform, "RowClues", new Vector2(0.02f, 0.04f), new Vector2(0.19f, 0.80f), Color.clear);
            rowClues.GetComponent<Image>().raycastTarget = false;
            var vlg = rowClues.AddComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = true;
            vlg.childAlignment = TextAnchor.MiddleRight;
            app.rowCluesContainer = rowClues.GetComponent<RectTransform>();

            var cells = CreateStudioCard(tray.transform, "BoardCells", new Vector2(0.20f, 0.04f), new Vector2(0.96f, 0.80f),
                new Color(0.785f, 0.715f, 0.605f), new Color(0.735f, 0.658f, 0.545f), new Color(0.610f, 0.510f, 0.380f), 0.04f, 0f, Color.clear);
            cells.GetComponent<StudioCardSurface>().specular = 0f;
            cells.AddComponent<GridLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            app.boardCellsContainer = cells.GetComponent<RectTransform>();

            // Quick Live Battle Emote Bar
            app.emoteGgButton = CreateStudioButton(root.transform, "EmoteGG", "GG!", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.06f, 0.09f, 0.16f), 22, _fontDisplay, new Vector2(0.04f, 0.220f), new Vector2(0.25f, 0.278f), 0.30f, 0.14f, 0f);
            app.emoteFastButton = CreateStudioButton(root.transform, "EmoteFast", "FAST!", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.145f, 0.388f, 0.922f), 22, _fontDisplay, new Vector2(0.27f, 0.220f), new Vector2(0.49f, 0.278f), 0.30f, 0.14f, 0f);
            app.emoteWowButton = CreateStudioButton(root.transform, "EmoteWow", "WOW!", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.02f, 0.59f, 0.41f), 22, _fontDisplay, new Vector2(0.51f, 0.220f), new Vector2(0.73f, 0.278f), 0.30f, 0.14f, 0f);
            app.emoteSplashButton = CreateStudioButton(root.transform, "EmoteSplash", "SPLASH!", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.94f, 0.25f, 0.37f), 22, _fontDisplay, new Vector2(0.75f, 0.220f), new Vector2(0.96f, 0.278f), 0.30f, 0.14f, 0f);

            // Tactile Bottom Tool Dock (ZERO BANNER AD)
            app.toolToggleButton = CreateStudioButton(root.transform, "ToolToggle", "INK STAMP",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 24, _fontDisplay, new Vector2(0.04f, 0.125f), new Vector2(0.37f, 0.205f), 0.22f, 0.15f, 0f, "Art/Icons/icon_stamp_brush", out Image tIcon);
            app.modeIndicatorText = app.toolToggleButton.GetComponentInChildren<TMP_Text>();
            app.toolToggleIcon = tIcon;

            app.hintButton = CreateStudioButton(root.transform, "HintBtn", "HINT (3)",
                new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f),
                Color.white, 23, _fontDisplay, new Vector2(0.39f, 0.125f), new Vector2(0.67f, 0.205f), 0.22f, 0.15f, 0f, "Art/Icons/icon_hint_crystal");
            app.hintButtonText = app.hintButton.GetComponentInChildren<TMP_Text>();

            app.skinButton = CreateStudioButton(root.transform, "SkinBtn", "3D SKIN",
                new Color(0.99f, 0.74f, 0.16f), new Color(0.94f, 0.54f, 0.04f), new Color(0.68f, 0.32f, 0.02f),
                new Color(0.24f, 0.09f, 0.01f), 24, _fontDisplay, new Vector2(0.69f, 0.125f), new Vector2(0.96f, 0.205f), 0.22f, 0.15f, 0f);

            app.backLobbyButton = CreateStudioButton(root.transform, "BackLobby", "BACK TO BATTLE HUB",
                Color.white, new Color(0.93f, 0.95f, 0.99f), new Color(0.76f, 0.82f, 0.91f),
                new Color(0.06f, 0.09f, 0.16f), 24, _fontDisplay, new Vector2(0.04f, 0.035f), new Vector2(0.96f, 0.105f), 0.26f, 0.14f, 0f);
        }

        // =========================================================================
        // 04. VICTORY PODIUM + BRAIN SPEED + VIRAL SHARE CARD
        // =========================================================================
        private static void BuildVictoryOverlay(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "04_Victory_Podium", new Color(0.05f, 0.08f, 0.15f, 0.88f));
            app.victoryOverlay = root;

            var card = CreateStudioCard(root.transform, "VictoryCard", new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.88f),
                Color.white, new Color(0.95f, 0.97f, 1f), new Color(0.96f, 0.72f, 0.16f), 0.06f, 0f, Color.clear);
            card.GetComponent<StudioCardSurface>().specular = 0f;

            app.victoryHeadline = CreateTmp(card.transform, "Headline", "VICTORY!", 52, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.96f));
            app.victoryQuote = CreateTmp(card.transform, "Quote", "\"Folded to perfection!\"", 24, _fontBody, new Color(0.02f, 0.59f, 0.41f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.87f));

            // Illustrated Kyoto Sunburst Victory Showcase Window + Dancing Pixar 3D Figurine!
            var vicFrame = CreateStudioCard(card.transform, "Victory3DFrame", new Vector2(0.14f, 0.442f), new Vector2(0.86f, 0.792f),
                new Color(0.14f, 0.32f, 0.68f), new Color(0.08f, 0.18f, 0.42f), new Color(0.98f, 0.78f, 0.22f), 0.12f, 0f, Color.clear);
            vicFrame.GetComponent<StudioCardSurface>().specular = 0f;
            vicFrame.GetComponent<Image>().raycastTarget = false;
            vicFrame.AddComponent<RectMask2D>();

            var vicBgGo = new GameObject("VictoryKyotoBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            vicBgGo.transform.SetParent(vicFrame.transform, false);
            var vicBgRt = vicBgGo.GetComponent<RectTransform>();
            vicBgRt.anchorMin = new Vector2(0.015f, 0.015f);
            vicBgRt.anchorMax = new Vector2(0.985f, 0.985f);
            vicBgRt.offsetMin = Vector2.zero;
            vicBgRt.offsetMax = Vector2.zero;
            var vicBgImg = vicBgGo.GetComponent<Image>();
            vicBgImg.sprite = Resources.Load<Sprite>("Art/Stages/stage_hero_dojo_bg");
            vicBgImg.color = Color.white;
            vicBgImg.preserveAspect = false;
            vicBgImg.raycastTarget = false;

            app.victoryHero3DViewport = null;
            app.victoryHeroActor = CreatePixarHeroStage(
                vicFrame.transform,
                "VictoryPixarHero",
                new Vector2(0.14f, 0.06f),
                new Vector2(0.86f, 0.94f),
                withAura: true,
                "Art/Characters/char_01_kitsune_hiro");

            var bsiPill = CreateStudioCard(card.transform, "BsiPill", new Vector2(0.06f, 0.345f), new Vector2(0.94f, 0.430f),
                new Color(0.08f, 0.14f, 0.28f), new Color(0.05f, 0.09f, 0.19f), new Color(0.24f, 0.52f, 0.98f), 0.28f, 0f, Color.clear);
            app.victoryBsiHeadline = CreateTmp(bsiPill.transform, "Bsi", "BRAIN SPEED 146 · TOP 2.8% WORLDWIDE", 23, _fontMono, new Color(0.99f, 0.82f, 0.28f), TextAlignmentOptions.Center, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f));

            app.victoryStats = CreateTmp(card.transform, "Stats", "+26 ELO | +140 COINS", 24, _fontMono, new Color(0.145f, 0.388f, 0.922f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.275f), new Vector2(0.95f, 0.340f));

            app.rematchButton = CreateStudioButton(card.transform, "RematchBtn", "1-TAP REMATCH",
                new Color(0.26f, 0.55f, 0.99f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 30, _fontDisplay, new Vector2(0.07f, 0.180f), new Vector2(0.93f, 0.265f), 0.24f, 0.16f, 1.0f, "Art/Icons/icon_duel_crest");

            app.shareRankButton = CreateStudioButton(card.transform, "ShareRankBtn", "SHARE GLOBAL BRAIN SPEED CARD",
                new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f),
                Color.white, 24, _fontDisplay, new Vector2(0.07f, 0.095f), new Vector2(0.93f, 0.168f), 0.24f, 0.15f, 0.6f);

            app.victoryShareFeedbackText = CreateTmp(card.transform, "ShareNote", "Export your 1080x1920 Brain Speed Story Card!", 18, _fontMono, new Color(0.38f, 0.45f, 0.58f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.062f), new Vector2(0.95f, 0.094f));

            app.victoryHomeButton = CreateStudioButton(card.transform, "HomeBtn", "BACK TO HUB",
                new Color(0.93f, 0.95f, 0.98f), new Color(0.86f, 0.90f, 0.95f), new Color(0.74f, 0.80f, 0.89f),
                new Color(0.06f, 0.09f, 0.16f), 22, _fontDisplay, new Vector2(0.24f, 0.012f), new Vector2(0.76f, 0.060f), 0.28f, 0.14f, 0f);
        }

        // =========================================================================
        // 05. ILLUSTRATED KYOTO DIORAMA SAGA WORLD MAP (BAMBOO, SAKURA & GOLDEN TEMPLE!)
        // =========================================================================
        private static void BuildSagaMapScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "05_CandyCrush_Saga_WorldMap", new Color(0.14f, 0.38f, 0.28f));
            app.sagaMapScreen = root;

            var scrollGo = new GameObject("SagaMapScroll", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(root.transform, false);
            Stretch(scrollGo.GetComponent<RectTransform>());
            scrollGo.GetComponent<Image>().color = new Color(0.12f, 0.34f, 0.26f, 1f);

            var contentGo = new GameObject("SagaMapContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 0f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = contentRt;
            sr.viewport = scrollGo.GetComponent<RectTransform>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 36f;
            sr.movementType = ScrollRect.MovementType.Elastic;

            app.sagaWorld3D = null;
            app.sagaMapContent = contentRt;

            // Floating Glossy Circular Top-Left Back Pill (<) — Zero bulky bottom bar!
            app.sagaBackButton = CreateStudioButton(root.transform, "SagaBack", "<",
                Color.white, new Color(0.90f, 0.94f, 1f), new Color(0.66f, 0.74f, 0.88f),
                new Color(0.06f, 0.12f, 0.24f), 40, _fontDisplay, new Vector2(0.035f, 0.918f), new Vector2(0.158f, 0.973f), 0.50f, 0.14f, 0f);

            // Floating Translucent Gaming HUD Capsule (Icons + Punchy Stage/Vault Counter!)
            var hudPill = CreateStudioCard(root.transform, "SagaTopHudPill", new Vector2(0.182f, 0.918f), new Vector2(0.965f, 0.973f),
                new Color(0.08f, 0.14f, 0.26f, 0.88f), new Color(0.04f, 0.08f, 0.16f, 0.92f), new Color(0.98f, 0.78f, 0.24f, 0.92f), 0.44f, 0f, Color.clear);
            hudPill.GetComponent<StudioCardSurface>().specular = 0f;

            AddIcon(hudPill.transform, "StageTrophy", "Art/Icons/icon_trophy_arena", new Vector2(0.03f, 0.12f), new Vector2(0.13f, 0.88f));
            app.sagaHeaderSubtitle = CreateTmp(hudPill.transform, "Sub", "STAGE 1  ·  LV 1", 22, _fontDisplay, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0.14f, 0f), new Vector2(0.56f, 1f));

            AddIcon(hudPill.transform, "VaultCoin", "Art/Icons/icon_coin_gold", new Vector2(0.57f, 0.12f), new Vector2(0.67f, 0.88f));
            app.sagaCoinsHudText = CreateTmp(hudPill.transform, "VaultMax", "500 VAULT!", 21, _fontDisplay, new Color(0.99f, 0.84f, 0.26f), TextAlignmentOptions.MidlineLeft, new Vector2(0.68f, 0f), new Vector2(0.97f, 1f));
        }

        // =========================================================================
        // 06. 7-DAY ESCALATING DAILY REWARDS MODAL
        // =========================================================================
        private static void BuildDailyRewardsModal(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "06_Daily_Rewards_Modal", new Color(0.05f, 0.08f, 0.15f, 0.85f));
            app.dailyModalOverlay = root;

            var card = CreateStudioCard(root.transform, "DailyCard", new Vector2(0.06f, 0.15f), new Vector2(0.94f, 0.85f),
                Color.white, new Color(0.99f, 0.98f, 0.95f), new Color(0.95f, 0.65f, 0.10f), 0.06f, 0f, Color.clear);
            card.GetComponent<StudioCardSurface>().specular = 0f;

            CreateTmp(card.transform, "Title", "7-DAY DAILY REWARDS", 38, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.955f));
            app.dailyStatusText = CreateTmp(card.transform, "Status", "DAY 1 GIFT READY!", 21, _fontBody, new Color(0.76f, 0.38f, 0.02f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.87f));

            var gridGo = CreateRect(card.transform, "DailyGrid", new Vector2(0.06f, 0.43f), new Vector2(0.94f, 0.78f), Color.clear);
            gridGo.GetComponent<Image>().raycastTarget = false;
            var glg = gridGo.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(246f, 195f); glg.spacing = new Vector2(14f, 14f); glg.childAlignment = TextAnchor.MiddleCenter;
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; glg.constraintCount = 3;
            app.dailyCardsContainer = gridGo.GetComponent<RectTransform>();

            // Grand Day 7 Vault Banner spanning cleanly across the bottom row!
            var day7Card = CreateStudioCard(card.transform, "DailyDay7Grand", new Vector2(0.06f, 0.305f), new Vector2(0.94f, 0.415f),
                new Color(1f, 0.96f, 0.82f), new Color(0.99f, 0.88f, 0.54f), new Color(0.95f, 0.62f, 0.04f), 0.18f, 0f, Color.clear);
            app.dailyDay7Surface = day7Card.GetComponent<StudioCardSurface>();
            app.dailyDay7Text = CreateTmp(day7Card.transform, "Day7Txt", "DAY 7 GRAND VAULT  ·  750 COINS + 3 HINTS + FREEZE SHIELD", 22, _fontDisplay, new Color(0.45f, 0.18f, 0.02f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));

            app.dailyClaimButton = CreateStudioButton(card.transform, "ClaimBtn", "CLAIM DAILY REWARD",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 28, _fontDisplay, new Vector2(0.07f, 0.18f), new Vector2(0.93f, 0.27f), 0.24f, 0.15f, 0.9f);

            app.dailyDoubleClaimButton = CreateStudioButton(card.transform, "DoubleBtn", "2x BONUS CLAIM (OPT-IN AD)",
                new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f),
                Color.white, 24, _fontDisplay, new Vector2(0.07f, 0.09f), new Vector2(0.93f, 0.165f), 0.24f, 0.15f, 0f);

            app.dailyCloseButton = CreateStudioButton(card.transform, "CloseBtn", "CLOSE",
                new Color(0.93f, 0.95f, 0.98f), new Color(0.86f, 0.90f, 0.95f), new Color(0.74f, 0.80f, 0.89f),
                new Color(0.06f, 0.09f, 0.16f), 22, _fontDisplay, new Vector2(0.30f, 0.02f), new Vector2(0.70f, 0.075f), 0.28f, 0.12f, 0f);
        }

        // =========================================================================
        // 07. FULL-BLEED BRAWL STARS / SUBWAY SURFERS 3D HERO ARENA (20 INK MASTERS)
        // =========================================================================
        private static void BuildRosterScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "07_InkMasters_Gallery", new Color(0.14f, 0.36f, 0.78f));
            app.rosterScreen = root;

            // 100% Full-Bleed Kyoto Festival Shrine Showcase Backdrop + Sculpted Pixar 3D Figurine Stage!
            var bgGo = new GameObject("RosterDojoBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgGo.transform.SetParent(root.transform, false);
            Stretch(bgGo.GetComponent<RectTransform>());
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = Resources.Load<Sprite>("Art/Stages/stage_hero_dojo_bg");
            bgImg.color = Color.white;
            bgImg.preserveAspect = false;
            bgImg.raycastTarget = false;
            app.rosterViewportImage = null;
            app.rosterBackdropImage = bgImg;

            app.rosterHeroActor = CreatePixarHeroStage(
                root.transform,
                "RosterPixarHeroStage",
                new Vector2(0.13f, 0.352f),
                new Vector2(0.87f, 0.835f),
                withAura: true,
                "Art/Characters/char_01_kitsune_hiro");

            // Direct Drag-to-Tilt / Swipe-to-Switch / Tap-to-Flourish Gesture Zone (Zero duplicate arrows or 360 button!)
            var touchGo = CreateRect(root.transform, "RosterStageTouchZone", new Vector2(0.06f, 0.355f), new Vector2(0.94f, 0.840f), new Color(1f, 1f, 1f, 0.002f));
            touchGo.GetComponent<Image>().raycastTarget = true;
            touchGo.AddComponent<EventTrigger>();
            app.rosterStageTouchZone = touchGo;

            // Floating Top Gaming Bar (True-Circle Back < + Rarity Counter + Compact Icon Wallet HUD!)
            app.rosterBackButton = CreateStudioButton(root.transform, "BackBtn", "<",
                Color.white, new Color(0.90f, 0.94f, 1f), new Color(0.66f, 0.74f, 0.88f),
                new Color(0.06f, 0.12f, 0.24f), 40, _fontDisplay, new Vector2(0.035f, 0.918f), new Vector2(0.158f, 0.973f), 0.50f, 0.14f, 0f);

            var counterPill = CreateStudioCard(root.transform, "CounterPill", new Vector2(0.180f, 0.918f), new Vector2(0.515f, 0.973f),
                new Color(0.08f, 0.14f, 0.28f, 0.88f), new Color(0.04f, 0.08f, 0.18f, 0.94f), new Color(0.99f, 0.80f, 0.24f, 0.95f), 0.44f, 0f, Color.clear);
            counterPill.GetComponent<StudioCardSurface>().specular = 0f;
            app.rosterCounterRarityText = CreateTmp(counterPill.transform, "CounterTxt", "1/20  ·  STARTER", 19, _fontDisplay, new Color(0.99f, 0.84f, 0.28f), TextAlignmentOptions.Center, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));

            var walletPill = CreateStudioCard(root.transform, "WalletHudPill", new Vector2(0.535f, 0.918f), new Vector2(0.965f, 0.973f),
                new Color(0.08f, 0.14f, 0.28f, 0.88f), new Color(0.04f, 0.08f, 0.18f, 0.94f), new Color(0.45f, 0.74f, 1f, 0.85f), 0.44f, 0f, Color.clear);
            walletPill.GetComponent<StudioCardSurface>().specular = 0f;
            AddIcon(walletPill.transform, "LvCrown", "Art/Icons/icon_crown_kintsugi", new Vector2(0.04f, 0.14f), new Vector2(0.19f, 0.86f));
            app.rosterHeaderSubtitle = CreateTmp(walletPill.transform, "Sub", "LV 1", 21, _fontMono, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0.21f, 0f), new Vector2(0.50f, 1f));
            AddIcon(walletPill.transform, "CoinIcon", "Art/Icons/icon_coin_gold", new Vector2(0.51f, 0.14f), new Vector2(0.66f, 0.86f));
            app.rosterCoinsHudText = CreateTmp(walletPill.transform, "Coins", "480", 21, _fontMono, new Color(1f, 0.86f, 0.30f), TextAlignmentOptions.MidlineLeft, new Vector2(0.68f, 0f), new Vector2(0.96f, 1f));

            // Sleek Compact Floating Speech Bubble strictly above hero's head when swiped/tapped!
            var bubGo = CreateStudioCard(root.transform, "RosterSpeechBubble", new Vector2(0.11f, 0.844f), new Vector2(0.89f, 0.898f),
                Color.white, new Color(0.96f, 0.98f, 1f), new Color(0.98f, 0.72f, 0.14f), 0.42f, 0f, Color.clear);
            bubGo.GetComponent<StudioCardSurface>().specular = 0f;
            bubGo.GetComponent<Image>().raycastTarget = false;
            app.rosterSpeechBubbleText = CreateTmp(bubGo.transform, "BubTxt", "Let's crush the grid!", 24, _fontDisplay, new Color(0.06f, 0.10f, 0.20f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f));
            app.rosterSpeechBubbleRoot = bubGo;
            bubGo.SetActive(false);

            // Zero Duplicate Selectors: players browse cleanly via the horizontal figurine rail or direct swipe on the shrine stage!
            app.rosterPrevButton = null;
            app.rosterNextButton = null;
            app.rosterSpin360Button = null;

            // High-Contrast Arcade Hero Name Ribbon Plate (12:1 contrast over bright sunlit plaza!)
            var namePlate = CreateStudioCard(root.transform, "HeroNamePlate", new Vector2(0.12f, 0.278f), new Vector2(0.88f, 0.342f),
                new Color(0.09f, 0.17f, 0.36f, 0.90f), new Color(0.04f, 0.09f, 0.22f, 0.95f), new Color(0.99f, 0.82f, 0.24f, 0.98f), 0.44f, 0f, Color.clear);
            namePlate.GetComponent<StudioCardSurface>().specular = 0f;
            app.rosterCharNameText = CreateTmp(namePlate.transform, "CharNameTitle", "KITSUNE HIRO!", 40, _fontDisplay, Color.white, TextAlignmentOptions.Center, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            var nameShadow = app.rosterCharNameText.gameObject.AddComponent<Shadow>();
            nameShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            nameShadow.effectDistance = new Vector2(0f, -3f);

            // Icon-First Ultra-Short Cheerful Power Perk Pill (Zero walls of text!)
            var perkPill = CreateStudioCard(root.transform, "PerkPowerPill", new Vector2(0.11f, 0.212f), new Vector2(0.89f, 0.268f),
                new Color(0.08f, 0.14f, 0.28f, 0.88f), new Color(0.04f, 0.08f, 0.18f, 0.94f), new Color(0.99f, 0.80f, 0.22f, 0.96f), 0.42f, 0f, Color.clear);
            perkPill.GetComponent<StudioCardSurface>().specular = 0f;
            app.rosterPerkIconImage = AddIcon(perkPill.transform, "PerkIcon3D", "Art/Icons/icon_coin_gold", new Vector2(0.04f, 0.10f), new Vector2(0.16f, 0.90f));
            app.rosterSpecialtySpotlightText = CreateTmp(perkPill.transform, "PerkLabel", "+15s GOLD VAULT!", 24, _fontDisplay, new Color(0.99f, 0.88f, 0.36f), TextAlignmentOptions.MidlineLeft, new Vector2(0.18f, 0f), new Vector2(0.96f, 1f));

            // Floating Glass Horizontal 20-Hero Avatar Rail
            var stripDock = CreateStudioCard(root.transform, "HeroStripDock", new Vector2(0.025f, 0.114f), new Vector2(0.975f, 0.198f),
                new Color(0.06f, 0.11f, 0.22f, 0.56f), new Color(0.04f, 0.07f, 0.15f, 0.68f), new Color(1f, 1f, 1f, 0.32f), 0.24f, 0f, Color.clear);
            stripDock.GetComponent<StudioCardSurface>().specular = 0f;

            var stripScrollGo = CreateRect(stripDock.transform, "CharacterStripScroll", new Vector2(0.015f, 0.06f), new Vector2(0.985f, 0.94f), new Color(1f, 1f, 1f, 0.005f));
            stripScrollGo.AddComponent<RectMask2D>();
            var stripSr = stripScrollGo.AddComponent<ScrollRect>();
            stripSr.horizontal = true;
            stripSr.vertical = false;
            stripSr.scrollSensitivity = 40f;

            var stripContentGo = new GameObject("StripContent", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            stripContentGo.transform.SetParent(stripScrollGo.transform, false);
            var scrt = stripContentGo.GetComponent<RectTransform>();
            scrt.anchorMin = new Vector2(0f, 0f); scrt.anchorMax = new Vector2(0f, 1f); scrt.pivot = new Vector2(0f, 0.5f);
            scrt.offsetMin = Vector2.zero; scrt.offsetMax = Vector2.zero;
            var shlg = stripContentGo.GetComponent<HorizontalLayoutGroup>();
            shlg.spacing = 12f;
            shlg.padding = new RectOffset(8, 8, 4, 4);
            shlg.childControlWidth = false;
            shlg.childControlHeight = true;
            shlg.childForceExpandWidth = false;
            shlg.childForceExpandHeight = true;
            shlg.childAlignment = TextAnchor.MiddleLeft;
            stripContentGo.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            stripSr.content = scrt;
            app.rosterGridContent = scrt;

            // ONE GIANT JUICY GAME CTA AT THE BOTTOM (With 3D Icon!)
            app.rosterActionButton = CreateStudioButton(root.transform, "RosterActionBtn", "READY TO PLAY!",
                new Color(0.10f, 0.80f, 0.54f), new Color(0.02f, 0.60f, 0.38f), new Color(0.01f, 0.40f, 0.24f),
                Color.white, 32, _fontDisplay, new Vector2(0.08f, 0.024f), new Vector2(0.92f, 0.102f), 0.28f, 0.18f, 1.0f, "Art/Icons/icon_crown_kintsugi", out Image actionIcon);
            app.rosterActionButtonText = app.rosterActionButton.GetComponentInChildren<TMP_Text>();
            app.rosterActionButtonSurface = app.rosterActionButton.GetComponent<StudioCardSurface>();
            app.rosterActionIconImage = actionIcon;
        }

        // =========================================================================
        // 08. GLOBAL LEADERBOARDS (WORLD ELO / BRAIN SPEED BSI / COUNTRY)
        // =========================================================================
        private static void BuildLeaderboardScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "08_Global_Leaderboards", new Color(0.961f, 0.937f, 0.886f));
            app.leaderboardScreen = root;

            CreateTmp(root.transform, "Title", "GLOBAL RANKINGS", 42, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.915f), new Vector2(0.95f, 0.968f));
            app.leaderboardTabTitle = CreateTmp(root.transform, "Sub", "GLOBAL COMPETITIVE ELO RANKINGS", 20, _fontMono, new Color(0.145f, 0.388f, 0.922f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.875f), new Vector2(0.95f, 0.915f));

            app.lbTabEloButton = CreateStudioButton(root.transform, "TabElo", "WORLD ELO", new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f), Color.white, 22, _fontDisplay, new Vector2(0.04f, 0.805f), new Vector2(0.34f, 0.865f), 0.24f, 0.14f, 0f);
            app.lbTabBsiButton = CreateStudioButton(root.transform, "TabBsi", "BRAIN SPEED", new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f), Color.white, 22, _fontDisplay, new Vector2(0.355f, 0.805f), new Vector2(0.655f, 0.865f), 0.24f, 0.14f, 0f);
            app.lbTabCountryButton = CreateStudioButton(root.transform, "TabCountry", "COUNTRY", new Color(0.99f, 0.74f, 0.16f), new Color(0.94f, 0.54f, 0.04f), new Color(0.68f, 0.32f, 0.02f), new Color(0.24f, 0.09f, 0.01f), 22, _fontDisplay, new Vector2(0.67f, 0.805f), new Vector2(0.96f, 0.865f), 0.24f, 0.14f, 0f);

            var scrollGo = CreateRect(root.transform, "LbScroll", new Vector2(0.04f, 0.13f), new Vector2(0.96f, 0.79f), new Color(1f, 1f, 1f, 0.005f));
            scrollGo.AddComponent<RectMask2D>();
            var sr = scrollGo.AddComponent<ScrollRect>(); sr.horizontal = false;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f); crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f; vlg.padding = new RectOffset(8, 8, 8, 20); vlg.childControlWidth = true; vlg.childForceExpandWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = false;
            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = crt;
            app.leaderboardListContent = crt;

            app.lbBackButton = CreateStudioButton(root.transform, "LbBack", "BACK TO BATTLE HUB",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 28, _fontDisplay, new Vector2(0.05f, 0.035f), new Vector2(0.95f, 0.11f), 0.24f, 0.15f, 0f);
        }

        // =========================================================================
        // 09. FRIEND ROOM CODE LOBBY (`INK-XXXX` "WHO SOLVES FIRST" RACE)
        // =========================================================================
        private static void BuildFriendRoomScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "09_Friend_Room_Lobby", new Color(0.961f, 0.937f, 0.886f));
            app.friendRoomScreen = root;

            CreateTmp(root.transform, "Title", "PRIVATE FRIEND ROOM", 42, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.96f));
            CreateTmp(root.transform, "Sub", "SAME PUZZLE SEED · FIRST TO SOLVE WINS LIVE!", 21, _fontMono, new Color(0.42f, 0.19f, 0.85f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.85f), new Vector2(0.95f, 0.90f));

            var codeCard = CreateStudioCard(root.transform, "RoomCodeCard", new Vector2(0.06f, 0.60f), new Vector2(0.94f, 0.83f),
                new Color(0.10f, 0.16f, 0.32f), new Color(0.05f, 0.09f, 0.19f), new Color(0.55f, 0.36f, 0.96f), 0.10f, 0f, Color.clear);
            CreateTmp(codeCard.transform, "CodeLbl", "HOST LIVE ROOM — SHARE CODE WITH FRIEND", 20, _fontMono, new Color(0.74f, 0.82f, 0.96f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.92f));
            app.friendRoomCodeText = CreateTmp(codeCard.transform, "CodeVal", "---", 68, _fontMono, new Color(0.99f, 0.82f, 0.24f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.74f));
            app.friendRoomStatusText = CreateTmp(codeCard.transform, "RoomStatus", "Tap CREATE LIVE ROOM to get a verified server room code!", 19, _fontBody, new Color(0.52f, 0.94f, 0.76f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.28f));

            app.roomNewCodeButton = CreateStudioButton(root.transform, "NewCodeBtn", "CREATE LIVE ROOM", new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f), Color.white, 21, _fontDisplay, new Vector2(0.06f, 0.495f), new Vector2(0.44f, 0.580f), 0.24f, 0.15f, 0.7f);
            app.roomCopyInviteButton = CreateStudioButton(root.transform, "CopyLinkBtn", "COPY LINK", new Color(0.55f, 0.36f, 0.96f), new Color(0.42f, 0.19f, 0.85f), new Color(0.28f, 0.11f, 0.62f), Color.white, 20, _fontDisplay, new Vector2(0.455f, 0.495f), new Vector2(0.695f, 0.580f), 0.24f, 0.15f, 0f);
            app.roomPostChatInviteButton = CreateStudioButton(root.transform, "PostChatInviteBtn", "POST CHAT", new Color(0.08f, 0.72f, 0.65f), new Color(0.03f, 0.52f, 0.48f), new Color(0.02f, 0.34f, 0.32f), Color.white, 20, _fontDisplay, new Vector2(0.71f, 0.495f), new Vector2(0.94f, 0.580f), 0.24f, 0.15f, 0f);

            // Join Friend's Room Code Input Field + Join CTA (Real 2-Player Live Race!)
            var joinCard = CreateStudioCard(root.transform, "JoinRoomCard", new Vector2(0.06f, 0.375f), new Vector2(0.94f, 0.475f),
                Color.white, new Color(0.95f, 0.97f, 1f), new Color(0.76f, 0.82f, 0.92f), 0.18f, 0f, Color.clear);
            joinCard.GetComponent<StudioCardSurface>().specular = 0f;

            var inputArea = new GameObject("CodeInputField", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
            inputArea.transform.SetParent(joinCard.transform, false);
            var irt = inputArea.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.03f, 0.14f); irt.anchorMax = new Vector2(0.60f, 0.86f);
            irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
            var iImg = inputArea.GetComponent<Image>();
            iImg.color = new Color(0.92f, 0.95f, 0.99f, 1f);
            if (_roundedSprite != null) { iImg.sprite = _roundedSprite; iImg.type = Image.Type.Sliced; }

            var textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(inputArea.transform, false);
            var tart = textArea.GetComponent<RectTransform>();
            tart.anchorMin = Vector2.zero; tart.anchorMax = Vector2.one;
            tart.offsetMin = new Vector2(16f, 6f); tart.offsetMax = new Vector2(-16f, -6f);

            var placeholder = CreateTmp(textArea.transform, "Placeholder", "ENTER CODE: INK-XXXX", 22, _fontMono, new Color(0.48f, 0.55f, 0.66f), TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one);
            var inputTxt = CreateTmp(textArea.transform, "Text", "", 26, _fontMono, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one);

            var tmpInput = inputArea.GetComponent<TMP_InputField>();
            tmpInput.textViewport = tart;
            tmpInput.textComponent = inputTxt;
            tmpInput.placeholder = placeholder;
            tmpInput.characterLimit = 12;
            tmpInput.characterValidation = TMP_InputField.CharacterValidation.None;
            tmpInput.contentType = TMP_InputField.ContentType.Standard;
            tmpInput.lineType = TMP_InputField.LineType.SingleLine;
            tmpInput.targetGraphic = iImg;
            app.roomJoinCodeInput = tmpInput;

            app.roomJoinCodeButton = CreateStudioButton(joinCard.transform, "JoinRoomBtn", "JOIN LIVE",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 24, _fontDisplay, new Vector2(0.62f, 0.12f), new Vector2(0.97f, 0.88f), 0.24f, 0.14f, 0f);

            app.roomToggleSizeButton = CreateStudioButton(root.transform, "ToggleSizeBtn", "BOARD: 5x5  (TAP TO SWITCH)",
                new Color(0.99f, 0.74f, 0.16f), new Color(0.94f, 0.54f, 0.04f), new Color(0.68f, 0.32f, 0.02f),
                new Color(0.24f, 0.09f, 0.01f), 25, _fontDisplay, new Vector2(0.06f, 0.265f), new Vector2(0.94f, 0.355f), 0.24f, 0.15f, 0f);
            app.friendRoomSizeText = app.roomToggleSizeButton.GetComponentInChildren<TMP_Text>();

            app.roomStartRaceButton = CreateStudioButton(root.transform, "StartRaceBtn", "INSTANT SPEED GHOST PRACTICE",
                new Color(0.15f, 0.22f, 0.38f), new Color(0.08f, 0.13f, 0.26f), new Color(0.04f, 0.07f, 0.15f),
                Color.white, 25, _fontDisplay, new Vector2(0.06f, 0.145f), new Vector2(0.94f, 0.245f), 0.22f, 0.15f, 0f, "Art/Icons/icon_duel_crest");

            app.roomBackButton = CreateStudioButton(root.transform, "RoomBack", "BACK TO BATTLE HUB",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 28, _fontDisplay, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.12f), 0.24f, 0.15f, 0f);
        }

        // =========================================================================
        // 10. PROFILE, GOOGLE / APPLE SIGN-IN & STUDIO AUDIO MIXER SETTINGS MODAL
        // =========================================================================
        private static void BuildProfileAuthModal(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "10_Profile_Auth_Modal", new Color(0.05f, 0.08f, 0.15f, 0.85f));
            app.profileAuthOverlay = root;

            var card = CreateStudioCard(root.transform, "AuthCard", new Vector2(0.05f, 0.09f), new Vector2(0.95f, 0.91f),
                Color.white, new Color(0.95f, 0.97f, 1f), new Color(0.24f, 0.52f, 0.98f), 0.05f, 0f, Color.clear);
            card.GetComponent<StudioCardSurface>().specular = 0f;

            CreateTmp(card.transform, "Title", "ACCOUNT, CLOUD SYNC & AUDIO", 31, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.91f), new Vector2(0.96f, 0.97f));
            app.profileBsiCardText = CreateTmp(card.transform, "BsiInfo", "Master Player (GUEST)\nLV 1 · 1,200 ELO · BRAIN SPEED BSI 100", 20, _fontMono, new Color(0.145f, 0.388f, 0.922f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.815f), new Vector2(0.95f, 0.905f));
            app.profileAwsSyncText = CreateTmp(card.transform, "AwsSync", "Cloud Sync Ready · Season 1: Kyoto Dawn", 17, _fontBody, new Color(0.02f, 0.59f, 0.41f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.768f), new Vector2(0.95f, 0.815f));

            var adPill = CreateStudioCard(card.transform, "AdHoneymoonPill", new Vector2(0.06f, 0.705f), new Vector2(0.94f, 0.762f),
                new Color(0.89f, 0.98f, 0.94f), new Color(0.82f, 0.96f, 0.90f), new Color(0.05f, 0.65f, 0.45f), 0.30f, 0f, Color.clear);
            adPill.GetComponent<StudioCardSurface>().specular = 0f;
            app.profileAdHoneymoonText = CreateTmp(adPill.transform, "AdHoneymoonTxt", "AD-FREE HONEYMOON (0/4 GAMES)", 18, _fontMono, new Color(0.01f, 0.45f, 0.32f), TextAlignmentOptions.Center, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));

            // 2x2 Global Social Cloud Sync Buttons (Google, Apple, Facebook Limited Login, Snapchat OAuth 2.0)
            app.authGoogleButton = CreateStudioButton(card.transform, "GoogleBtn", "GOOGLE",
                new Color(0.26f, 0.55f, 0.99f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 22, _fontDisplay, new Vector2(0.06f, 0.595f), new Vector2(0.485f, 0.688f), 0.24f, 0.15f, 0.6f);

            app.authAppleButton = CreateStudioButton(card.transform, "AppleBtn", "APPLE",
                new Color(0.14f, 0.17f, 0.25f), new Color(0.06f, 0.08f, 0.14f), new Color(0.02f, 0.03f, 0.06f),
                Color.white, 22, _fontDisplay, new Vector2(0.515f, 0.595f), new Vector2(0.94f, 0.688f), 0.24f, 0.15f, 0f);

            app.authFacebookButton = CreateStudioButton(card.transform, "FacebookBtn", "FACEBOOK",
                new Color(0.16f, 0.44f, 0.94f), new Color(0.09f, 0.30f, 0.76f), new Color(0.05f, 0.19f, 0.52f),
                Color.white, 22, _fontDisplay, new Vector2(0.06f, 0.488f), new Vector2(0.485f, 0.580f), 0.24f, 0.15f, 0f);

            app.authSnapchatButton = CreateStudioButton(card.transform, "SnapchatBtn", "SNAPCHAT",
                new Color(1f, 0.95f, 0.16f), new Color(0.97f, 0.84f, 0.04f), new Color(0.78f, 0.62f, 0.02f),
                new Color(0.10f, 0.08f, 0.02f), 22, _fontDisplay, new Vector2(0.515f, 0.488f), new Vector2(0.94f, 0.580f), 0.24f, 0.15f, 0f);

            // Persistent Studio Audio + Adaptive BGM Controls
            app.audioMuteToggleButton = CreateStudioButton(card.transform, "AudioMuteBtn", "SOUND: ON",
                new Color(0.08f, 0.74f, 0.53f), new Color(0.02f, 0.56f, 0.39f), new Color(0.01f, 0.38f, 0.26f),
                Color.white, 19, _fontDisplay, new Vector2(0.06f, 0.378f), new Vector2(0.34f, 0.468f), 0.24f, 0.15f, 0f);
            app.audioMuteButtonText = app.audioMuteToggleButton.GetComponentInChildren<TMP_Text>();

            app.audioVolumeCycleButton = CreateStudioButton(card.transform, "AudioVolBtn", "SFX: 92%",
                new Color(0.55f, 0.36f, 0.96f), new Color(0.42f, 0.19f, 0.85f), new Color(0.28f, 0.11f, 0.62f),
                Color.white, 19, _fontDisplay, new Vector2(0.355f, 0.378f), new Vector2(0.645f, 0.468f), 0.24f, 0.15f, 0f);
            app.audioVolumeButtonText = app.audioVolumeCycleButton.GetComponentInChildren<TMP_Text>();

            app.musicVolumeCycleButton = CreateStudioButton(card.transform, "MusicVolBtn", "MUSIC: 42%",
                new Color(0.08f, 0.72f, 0.65f), new Color(0.03f, 0.52f, 0.48f), new Color(0.02f, 0.34f, 0.32f),
                Color.white, 19, _fontDisplay, new Vector2(0.66f, 0.378f), new Vector2(0.94f, 0.468f), 0.24f, 0.15f, 0f);
            app.musicVolumeButtonText = app.musicVolumeCycleButton.GetComponentInChildren<TMP_Text>();

            app.authTestChimeButton = CreateStudioButton(card.transform, "TestChimeBtn", "PLAY SIGNATURE INKCLASH SOUND",
                new Color(0.99f, 0.74f, 0.16f), new Color(0.94f, 0.54f, 0.04f), new Color(0.68f, 0.32f, 0.02f),
                new Color(0.24f, 0.09f, 0.01f), 20, _fontDisplay, new Vector2(0.06f, 0.272f), new Vector2(0.94f, 0.358f), 0.24f, 0.15f, 0f);

            app.profileStatusText = CreateTmp(card.transform, "Status", "Link Google, Apple, Facebook, or Snapchat to sync globally!", 18, _fontBody, new Color(0.32f, 0.40f, 0.54f), TextAlignmentOptions.Center, new Vector2(0.05f, 0.135f), new Vector2(0.95f, 0.260f));
            app.profileStatusText.textWrappingMode = TextWrappingModes.Normal;

            app.authCloseButton = CreateStudioButton(card.transform, "CloseBtn", "DONE",
                new Color(0.93f, 0.95f, 0.98f), new Color(0.86f, 0.90f, 0.95f), new Color(0.74f, 0.80f, 0.89f),
                new Color(0.06f, 0.09f, 0.16f), 24, _fontDisplay, new Vector2(0.26f, 0.025f), new Vector2(0.74f, 0.112f), 0.28f, 0.14f, 0f);
        }

        // =========================================================================
        // 11. STORE-COMPLIANT REAL-TIME GLOBAL CHAT & ROOM INVITE LOUNGE
        // =========================================================================
        private static void BuildChatLoungeScreen(Transform parent, NonogramStudioApp app)
        {
            var root = CreatePanel(parent, "11_Global_Chat_Lounge", new Color(0.961f, 0.937f, 0.886f));
            app.chatLoungeScreen = root;

            CreateTmp(root.transform, "Title", "GLOBAL CHAT LOUNGE", 38, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.925f), new Vector2(0.96f, 0.972f));
            app.chatHeaderSubtitle = CreateTmp(root.transform, "Sub", "LIVE SAFE CHAT  ·  TAP ROOM INVITES TO RACE INSTANTLY", 18, _fontMono, new Color(0.03f, 0.52f, 0.48f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.885f), new Vector2(0.96f, 0.925f));

            app.chatTabGlobalButton = CreateStudioButton(root.transform, "TabGlobal", "GLOBAL",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 20, _fontDisplay, new Vector2(0.04f, 0.818f), new Vector2(0.34f, 0.878f), 0.24f, 0.14f, 0f);
            app.chatTabInvitesButton = CreateStudioButton(root.transform, "TabInvites", "ROOM INVITES",
                new Color(0.55f, 0.36f, 0.96f), new Color(0.42f, 0.19f, 0.85f), new Color(0.28f, 0.11f, 0.62f),
                Color.white, 19, _fontDisplay, new Vector2(0.355f, 0.818f), new Vector2(0.655f, 0.878f), 0.24f, 0.14f, 0f);
            app.chatSafeModeToggleButton = CreateStudioButton(root.transform, "SafeModeBtn", "SAFE: OFF",
                new Color(0.99f, 0.74f, 0.16f), new Color(0.94f, 0.54f, 0.04f), new Color(0.68f, 0.32f, 0.02f),
                new Color(0.24f, 0.09f, 0.01f), 18, _fontDisplay, new Vector2(0.67f, 0.818f), new Vector2(0.96f, 0.878f), 0.24f, 0.14f, 0f);
            app.chatSafeModeButtonText = app.chatSafeModeToggleButton.GetComponentInChildren<TMP_Text>();

            var feedCard = CreateStudioCard(root.transform, "ChatFeedFrame", new Vector2(0.04f, 0.322f), new Vector2(0.96f, 0.806f),
                Color.white, new Color(0.96f, 0.98f, 1f), new Color(0.82f, 0.87f, 0.95f), 0.05f, 0f, Color.clear);
            feedCard.GetComponent<StudioCardSurface>().specular = 0f;

            var scrollGo = CreateRect(feedCard.transform, "ChatScroll", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.98f), new Color(1f, 1f, 1f, 0.005f));
            scrollGo.AddComponent<RectMask2D>();
            var sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.scrollSensitivity = 40f;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f); crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f; vlg.padding = new RectOffset(10, 10, 10, 16);
            vlg.childControlWidth = true; vlg.childForceExpandWidth = true;
            vlg.childControlHeight = true; vlg.childForceExpandHeight = false;
            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = crt;
            app.chatMessagesContent = crt;

            app.chatStatusText = CreateTmp(root.transform, "ChatStatus", "Connected · Profanity & PII Filter Active · 1-Tap Report", 17, _fontMono, new Color(0.32f, 0.40f, 0.54f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.286f), new Vector2(0.96f, 0.320f));

            // 4 Quick-Chat Safe Preset Chips (Always active, even in Under-13 Safe Chat Mode!)
            app.chatQuickGgButton = CreateStudioButton(root.transform, "QuickGG", "GG!", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.06f, 0.09f, 0.16f), 19, _fontDisplay, new Vector2(0.04f, 0.224f), new Vector2(0.24f, 0.280f), 0.28f, 0.14f, 0f);
            app.chatQuick5x5Button = CreateStudioButton(root.transform, "Quick5x5", "5x5 DUEL?", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.145f, 0.388f, 0.922f), 18, _fontDisplay, new Vector2(0.255f, 0.224f), new Vector2(0.495f, 0.280f), 0.28f, 0.14f, 0f);
            app.chatQuickRematchButton = CreateStudioButton(root.transform, "QuickRematch", "REMATCH?", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.02f, 0.59f, 0.41f), 18, _fontDisplay, new Vector2(0.51f, 0.224f), new Vector2(0.745f, 0.280f), 0.28f, 0.14f, 0f);
            app.chatQuickSpeedButton = CreateStudioButton(root.transform, "QuickSpeed", "FAST!", Color.white, new Color(0.94f, 0.96f, 1f), new Color(0.78f, 0.84f, 0.92f), new Color(0.94f, 0.25f, 0.37f), 19, _fontDisplay, new Vector2(0.76f, 0.224f), new Vector2(0.96f, 0.280f), 0.28f, 0.14f, 0f);

            // Message Input + Send + Instant Drop Live Room Invite
            var composeCard = CreateStudioCard(root.transform, "ComposeBar", new Vector2(0.04f, 0.128f), new Vector2(0.96f, 0.212f),
                Color.white, new Color(0.95f, 0.97f, 1f), new Color(0.78f, 0.84f, 0.93f), 0.18f, 0f, Color.clear);
            composeCard.GetComponent<StudioCardSurface>().specular = 0f;

            var inputArea = new GameObject("ChatInputField", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
            inputArea.transform.SetParent(composeCard.transform, false);
            var irt = inputArea.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.02f, 0.14f); irt.anchorMax = new Vector2(0.57f, 0.86f);
            irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
            var iImg = inputArea.GetComponent<Image>();
            iImg.color = new Color(0.92f, 0.95f, 0.99f, 1f);
            if (_roundedSprite != null) { iImg.sprite = _roundedSprite; iImg.type = Image.Type.Sliced; }

            var textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(inputArea.transform, false);
            var tart = textArea.GetComponent<RectTransform>();
            tart.anchorMin = Vector2.zero; tart.anchorMax = Vector2.one;
            tart.offsetMin = new Vector2(14f, 6f); tart.offsetMax = new Vector2(-14f, -6f);

            var placeholder = CreateTmp(textArea.transform, "Placeholder", "Say hello or challenge...", 20, _fontBody, new Color(0.48f, 0.55f, 0.66f), TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one);
            var inputTxt = CreateTmp(textArea.transform, "Text", "", 22, _fontBody, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one);

            var tmpInput = inputArea.GetComponent<TMP_InputField>();
            tmpInput.textViewport = tart;
            tmpInput.textComponent = inputTxt;
            tmpInput.placeholder = placeholder;
            tmpInput.characterLimit = 140;
            tmpInput.lineType = TMP_InputField.LineType.SingleLine;
            tmpInput.targetGraphic = iImg;
            app.chatMessageInput = tmpInput;

            app.chatSendButton = CreateStudioButton(composeCard.transform, "ChatSendBtn", "SEND",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 20, _fontDisplay, new Vector2(0.585f, 0.12f), new Vector2(0.765f, 0.88f), 0.24f, 0.14f, 0f);

            app.chatPostRoomButton = CreateStudioButton(composeCard.transform, "ChatPostRoomBtn", "DROP ROOM",
                new Color(0.55f, 0.36f, 0.96f), new Color(0.42f, 0.19f, 0.85f), new Color(0.28f, 0.11f, 0.62f),
                Color.white, 17, _fontDisplay, new Vector2(0.78f, 0.12f), new Vector2(0.98f, 0.88f), 0.24f, 0.14f, 0f);

            app.chatBackButton = CreateStudioButton(root.transform, "ChatBack", "BACK TO BATTLE HUB",
                new Color(0.24f, 0.53f, 0.98f), new Color(0.13f, 0.36f, 0.91f), new Color(0.09f, 0.23f, 0.68f),
                Color.white, 28, _fontDisplay, new Vector2(0.05f, 0.035f), new Vector2(0.95f, 0.11f), 0.24f, 0.15f, 0f);
        }

        private static void BuildOtaProgressOverlay(Transform parent, OtaLiveOpsManager ota)
        {
            if (ota == null) return;
            var root = CreatePanel(parent, "OtaLiveOpsOverlay", new Color(0.04f, 0.07f, 0.14f, 0.86f));
            var card = CreateStudioCard(root.transform, "OtaCard", new Vector2(0.10f, 0.38f), new Vector2(0.90f, 0.62f),
                Color.white, new Color(0.95f, 0.97f, 1f), new Color(0.24f, 0.52f, 0.98f), 0.08f, 0f, Color.clear);
            card.GetComponent<StudioCardSurface>().specular = 0f;

            var title = CreateTmp(card.transform, "OtaTitle", "SYNCING LIVEOPS PACK", 32, _fontDisplay, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.88f));
            var status = CreateTmp(card.transform, "OtaStatus", "Verifying SHA-256 LiveOps catalog...", 20, _fontBody, new Color(0.32f, 0.40f, 0.54f), TextAlignmentOptions.Center, new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.64f));

            var barTrack = CreateStudioCard(card.transform, "BarTrack", new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.34f),
                new Color(0.84f, 0.88f, 0.94f), new Color(0.78f, 0.83f, 0.90f), Color.clear, 0.45f, 0f, Color.clear);
            barTrack.AddComponent<RectMask2D>();
            var barFill = CreateRect(barTrack.transform, "BarFill", Vector2.zero, new Vector2(0.15f, 1f), new Color(0.08f, 0.74f, 0.53f));
            barFill.GetComponent<Image>().raycastTarget = false;

            ota.progressOverlayRoot = root;
            ota.progressTitleText = title;
            ota.progressStatusText = status;
            ota.progressFillImage = barFill.GetComponent<Image>();
            root.SetActive(false);
        }

        // =========================================================================
        // SHARED APPLE ARCADE FACTORY HELPERS
        // =========================================================================
        private static CharacterStageActor CreateLivingCharacterStage(Transform parent, string name, Vector2 min, Vector2 max, Material auraMat, out Button tapButton)
        {
            var stageGo = new GameObject(name, typeof(RectTransform), typeof(CharacterStageActor));
            stageGo.transform.SetParent(parent, false);
            var srt = stageGo.GetComponent<RectTransform>();
            srt.anchorMin = min; srt.anchorMax = max; srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;

            var actor = stageGo.GetComponent<CharacterStageActor>();

            // Rotating Golden/Cobalt Aura Rays behind character
            var auraGo = CreateRect(stageGo.transform, "AuraRays", new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Color.white);
            var auraImg = auraGo.GetComponent<Image>();
            auraImg.material = auraMat;
            auraImg.raycastTarget = false;
            actor.auraImage = auraImg;

            // Soft Elliptical Ground Floor Shadow (shrinks dynamically when character jumps!)
            var shGo = CreateRect(stageGo.transform, "GroundShadow", new Vector2(0.22f, 0.02f), new Vector2(0.78f, 0.16f), Color.white);
            var shImg = shGo.GetComponent<Image>();
            shImg.sprite = _softShadowSprite;
            shImg.raycastTarget = false;
            actor.shadowRect = shGo.GetComponent<RectTransform>();

            // Transparent Neural 3D Cutout Character Image (clickable to trigger jump & speech!)
            var chGo = CreateRect(stageGo.transform, "CutoutCharacter", new Vector2(0.08f, 0.05f), new Vector2(0.92f, 0.84f), Color.white);
            var chImg = chGo.GetComponent<Image>();
            chImg.sprite = Resources.Load<Sprite>("Art/Characters/char_01_kitsune_hiro");
            chImg.preserveAspect = true;
            chImg.raycastTarget = true;
            tapButton = chGo.AddComponent<Button>();
            tapButton.transition = Selectable.Transition.None;
            actor.characterImage = chImg;
            actor.characterRect = chGo.GetComponent<RectTransform>();

            // Animated Comic Speech Bubble floating cleanly above the hero's ears and strictly below the header!
            var bubGo = CreateStudioCard(stageGo.transform, "SpeechBubble", new Vector2(-0.04f, 0.86f), new Vector2(1.04f, 1.10f),
                Color.white, new Color(0.96f, 0.98f, 1f), new Color(0.145f, 0.388f, 0.922f), 0.30f, 0f, Color.clear);
            bubGo.GetComponent<StudioCardSurface>().specular = 0f;
            bubGo.GetComponent<Image>().raycastTarget = false;
            var bubTxt = CreateTmp(bubGo.transform, "BubbleTxt", "Ready to test your brain speed?", 23, _fontBody, new Color(0.06f, 0.09f, 0.16f), TextAlignmentOptions.Center, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
            bubTxt.textWrappingMode = TextWrappingModes.Normal;
            bubTxt.overflowMode = TextOverflowModes.Overflow;
            actor.speechBubbleRoot = bubGo;
            actor.speechBubbleText = bubTxt;
            bubGo.SetActive(false);

            return actor;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return go;
        }

        private static GameObject CreateRect(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static GameObject CreateStudioCard(Transform parent, string name, Vector2 min, Vector2 max, Color top, Color bottom, Color border, float radius, float lipHeight, Color lipColor, float sheenSpeed = 0f)
        {
            var go = CreateRect(parent, name, min, max, Color.white);
            var surf = go.AddComponent<StudioCardSurface>();
            surf.topColor = top;
            surf.bottomColor = bottom;
            surf.borderColor = border;
            surf.cornerRadius = radius;
            surf.lipHeight = lipHeight;
            surf.lipColor = lipColor;
            surf.sheenSpeed = sheenSpeed;
            // Scale border hairline inversely with vertical height so tall modals & small pills share identical crisp 3px borders!
            float anchorH = Mathf.Max(0.06f, max.y - min.y);
            surf.borderWidth = border.a > 0.01f ? Mathf.Clamp(0.0022f / anchorH, 0.0025f, 0.012f) : 0f;
            surf.ApplyMaterial();
            return go;
        }

        private static Image AddIcon(Transform parent, string name, string resourcePath, Vector2 min, Vector2 max)
        {
            var go = CreateRect(parent, name, min, max, Color.white);
            var img = go.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>(resourcePath);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateTmp(Transform parent, string name, string content, float size, TMP_FontAsset font, Color color, TextAlignmentOptions align, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = content;
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.enableAutoSizing = false;
            t.raycastTarget = false;
            return t;
        }

        private static Button CreateStudioButton(Transform parent, string name, string label, Color top, Color bottom, Color lip, Color fg, float fontSize, TMP_FontAsset font, Vector2 min, Vector2 max, float radius, float lipHeight, float sheenSpeed, string iconResourcePath = null)
        {
            return CreateStudioButton(parent, name, label, top, bottom, lip, fg, fontSize, font, min, max, radius, lipHeight, sheenSpeed, iconResourcePath, out _);
        }

        private static Button CreateStudioButton(Transform parent, string name, string label, Color top, Color bottom, Color lip, Color fg, float fontSize, TMP_FontAsset font, Vector2 min, Vector2 max, float radius, float lipHeight, float sheenSpeed, string iconResourcePath, out Image createdIcon)
        {
            var go = CreateStudioCard(parent, name, min, max, top, bottom, new Color(1f, 1f, 1f, 0.25f), radius, lipHeight, lip, sheenSpeed);
            var img = go.GetComponent<Image>();
            img.raycastTarget = true;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.96f, 0.98f, 1f, 1f);
            colors.pressedColor = new Color(0.86f, 0.89f, 0.95f, 1f);
            btn.colors = colors;

            go.AddComponent<TactileBevelButton>();

            createdIcon = null;
            if (!string.IsNullOrEmpty(iconResourcePath))
            {
                createdIcon = AddIcon(go.transform, "Icon3D", iconResourcePath, new Vector2(0.04f, 0.18f), new Vector2(0.18f, 0.88f));
                CreateTmp(go.transform, "Label", label, fontSize, font, fg, TextAlignmentOptions.Center, new Vector2(0.18f, 0.14f), new Vector2(0.95f, 0.94f));
            }
            else
            {
                CreateTmp(go.transform, "Label", label, fontSize, font, fg, TextAlignmentOptions.Center, new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.94f));
            }
            return btn;
        }

        private static CharacterStageActor CreatePixarHeroStage(Transform parent, string name, Vector2 min, Vector2 max, bool withAura, string defaultHeroSpritePath)
        {
            var stageGo = new GameObject(name, typeof(RectTransform), typeof(CharacterStageActor));
            stageGo.transform.SetParent(parent, false);
            var srt = stageGo.GetComponent<RectTransform>();
            srt.anchorMin = min;
            srt.anchorMax = max;
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            var actor = stageGo.GetComponent<CharacterStageActor>();

            // Soft golden studio aura rays behind figurine
            if (withAura)
            {
                var auraGo = new GameObject("HeroAura", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                auraGo.transform.SetParent(stageGo.transform, false);
                var art = auraGo.GetComponent<RectTransform>();
                art.anchorMin = new Vector2(-0.08f, -0.02f);
                art.anchorMax = new Vector2(1.08f, 1.06f);
                art.offsetMin = Vector2.zero;
                art.offsetMax = Vector2.zero;
                var auraImg = auraGo.GetComponent<Image>();
                var auraMat = Resources.Load<Material>("Materials/EmperorAuraGold");
                if (auraMat != null) auraImg.material = auraMat;
                auraImg.color = new Color(1f, 0.88f, 0.45f, 0.34f);
                auraImg.raycastTarget = false;
                actor.auraImage = auraImg;
            }

            // Grounded soft studio contact shadow tucked flush under ceramic base
            var shadowGo = new GameObject("ContactShadow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            shadowGo.transform.SetParent(stageGo.transform, false);
            var shRt = shadowGo.GetComponent<RectTransform>();
            shRt.anchorMin = new Vector2(0.25f, 0.068f);
            shRt.anchorMax = new Vector2(0.75f, 0.132f);
            shRt.offsetMin = Vector2.zero;
            shRt.offsetMax = Vector2.zero;
            var shImg = shadowGo.GetComponent<Image>();
            shImg.sprite = Resources.Load<Sprite>("Art/UI/CircleDot");
            shImg.color = new Color(0.05f, 0.08f, 0.16f, 0.28f);
            shImg.raycastTarget = false;
            actor.shadowRect = shRt;

            // Crisp sculpted Pixar 3D figurine sprite
            var charGo = new GameObject("PixarFigurine", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            charGo.transform.SetParent(stageGo.transform, false);
            var crt = charGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.02f, 0.045f);
            crt.anchorMax = new Vector2(0.98f, 0.99f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;
            var charImg = charGo.GetComponent<Image>();
            charImg.sprite = Resources.Load<Sprite>(defaultHeroSpritePath);
            charImg.preserveAspect = true;
            charImg.color = Color.white;
            charImg.raycastTarget = false;

            actor.characterImage = charImg;
            actor.characterRect = crt;
            return actor;
        }

        private static void EnsureCharacterSpriteMipmaps()
        {
            string[] dirs = { "Assets/Resources/Art/Characters", "Assets/Resources/Art/Icons" };
            foreach (string dir in dirs)
            {
                string fullDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", dir));
                if (!Directory.Exists(fullDir)) continue;
                foreach (string file in Directory.GetFiles(fullDir, "*.png", SearchOption.TopDirectoryOnly))
                {
                    string assetPath = dir + "/" + Path.GetFileName(file);
                    var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer != null && (importer.textureType != TextureImporterType.Sprite || !importer.mipmapEnabled || importer.filterMode != FilterMode.Trilinear))
                    {
                        importer.textureType = TextureImporterType.Sprite;
                        importer.spriteImportMode = SpriteImportMode.Single;
                        importer.alphaIsTransparency = true;
                        importer.mipmapEnabled = true;
                        importer.filterMode = FilterMode.Trilinear;
                        importer.SaveAndReimport();
                    }
                }
            }
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }
}
